param([Parameter(Mandatory)][string]$Dotnet)

$ErrorActionPreference = 'Stop'
$Dotnet = (Resolve-Path $Dotnet).Path
$env:DOTNET_ROOT = Split-Path $Dotnet
$root = Split-Path $PSScriptRoot
$scratchRoot = Join-Path $root '.scratch'
$scratch = Join-Path $scratchRoot 'app-valorant-smoke'
$appProject = Join-Path $root 'src/PTViewScale/PTViewScale.csproj'
$pocProject = Join-Path $root 'src/PTViewScale.POC/PTViewScale.POC.csproj'

New-Item -ItemType Directory -Force -Path $scratch | Out-Null
& $Dotnet build $appProject -c Debug -p:UseViewportFixture=true -o "$scratch/app" --nologo --disable-build-servers
if ($LASTEXITCODE -ne 0) { throw 'PTViewScale app build failed' }
& $Dotnet build $pocProject -c Debug -o "$scratch/poc" --nologo --disable-build-servers
if ($LASTEXITCODE -ne 0) { throw 'PTViewScale.POC build failed' }

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing
Add-Type -ReferencedAssemblies System.Drawing @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class ValorantSmokeNative {
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    public struct BITMAPINFOHEADER {
        public uint biSize;
        public int biWidth;
        public int biHeight;
        public ushort biPlanes;
        public ushort biBitCount;
        public uint biCompression;
        public uint biSizeImage;
        public int biXPelsPerMeter;
        public int biYPelsPerMeter;
        public uint biClrUsed;
        public uint biClrImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct BITMAPINFO {
        public BITMAPINFOHEADER bmiHeader;
        public uint bmiColors;
    }

    [DllImport("user32.dll")] public static extern IntPtr SetThreadDpiAwarenessContext(IntPtr dpiContext);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hwnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);
    [DllImport("gdi32.dll", SetLastError = true)] public static extern IntPtr CreateCompatibleDC(IntPtr hdc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hdc);
    [DllImport("gdi32.dll", SetLastError = true)] public static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int cx, int cy);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hdc, IntPtr h);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr ho);
    [DllImport("gdi32.dll", SetLastError = true)] public static extern int GetDIBits(IntPtr hdc, IntPtr hbm, uint start, uint cLines, [Out] byte[] lpvBits, ref BITMAPINFO lpbmi, uint usage);

    public static void CaptureClientPng(IntPtr hwnd, string outputPath) {
        IntPtr prevCtx = SetThreadDpiAwarenessContext(new IntPtr(-4)); // PerMonitorV2
        try {
            RECT rc;
            if (!GetClientRect(hwnd, out rc)) throw new InvalidOperationException("GetClientRect failed");
            int w = rc.Right - rc.Left;
            int h = rc.Bottom - rc.Top;
            if (w <= 0 || h <= 0) throw new InvalidOperationException("Invalid client size: " + w + "x" + h);

            IntPtr screenDc = IntPtr.Zero, memDc = IntPtr.Zero, bmp = IntPtr.Zero, oldObj = IntPtr.Zero;
            byte[] bgra = new byte[w * h * 4];
            try {
                screenDc = GetDC(IntPtr.Zero);
                if (screenDc == IntPtr.Zero) throw new InvalidOperationException("GetDC(0) failed");
                memDc = CreateCompatibleDC(screenDc);
                if (memDc == IntPtr.Zero) throw new InvalidOperationException("CreateCompatibleDC failed");
                bmp = CreateCompatibleBitmap(screenDc, w, h);
                if (bmp == IntPtr.Zero) throw new InvalidOperationException("CreateCompatibleBitmap failed");
                oldObj = SelectObject(memDc, bmp);
                if (!PrintWindow(hwnd, memDc, 3)) throw new InvalidOperationException("PrintWindow failed");
                SelectObject(memDc, oldObj);
                oldObj = IntPtr.Zero;

                var bmi = new BITMAPINFO();
                bmi.bmiHeader.biSize = (uint)Marshal.SizeOf(typeof(BITMAPINFOHEADER));
                bmi.bmiHeader.biWidth = w;
                bmi.bmiHeader.biHeight = -h;
                bmi.bmiHeader.biPlanes = 1;
                bmi.bmiHeader.biBitCount = 32;
                bmi.bmiHeader.biCompression = 0;
                if (GetDIBits(screenDc, bmp, 0, (uint)h, bgra, ref bmi, 0) != h)
                    throw new InvalidOperationException("GetDIBits failed");
            } finally {
                if (oldObj != IntPtr.Zero && memDc != IntPtr.Zero) SelectObject(memDc, oldObj);
                if (bmp != IntPtr.Zero) DeleteObject(bmp);
                if (memDc != IntPtr.Zero) DeleteDC(memDc);
                if (screenDc != IntPtr.Zero) ReleaseDC(IntPtr.Zero, screenDc);
            }

            for (int i = 3; i < bgra.Length; i += 4) bgra[i] = 255;
            using (var outBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb)) {
                var data = outBmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                try {
                    Marshal.Copy(bgra, 0, data.Scan0, bgra.Length);
                } finally {
                    outBmp.UnlockBits(data);
                }
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath)));
                outBmp.Save(outputPath, ImageFormat.Png);
            }
        } finally {
            if (prevCtx != IntPtr.Zero) SetThreadDpiAwarenessContext(prevCtx);
        }
    }
}
'@

function Wait-Until([scriptblock]$Predicate, [string]$Description, [int]$TimeoutSeconds = 10) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    do {
        $value = & $Predicate
        if ($value) { return $value }
        Start-Sleep -Milliseconds 100
    } while ($watch.Elapsed.TotalSeconds -lt $TimeoutSeconds)
    throw "Timed out after ${TimeoutSeconds}s: $Description"
}

function Start-Panel([string]$ValProcessName = $null) {
    $prevValProc = $env:PTVIEWSCALE_VAL_PROCESS
    if ($null -ne $ValProcessName) { $env:PTVIEWSCALE_VAL_PROCESS = $ValProcessName }
    else { Remove-Item Env:PTVIEWSCALE_VAL_PROCESS -ErrorAction SilentlyContinue }
    try {
        $process = Start-Process -FilePath "$scratch/app/PTViewScale.exe" -PassThru
    } finally {
        if ($null -ne $prevValProc) { $env:PTVIEWSCALE_VAL_PROCESS = $prevValProc }
        else { Remove-Item Env:PTVIEWSCALE_VAL_PROCESS -ErrorAction SilentlyContinue }
    }
    try {
        $handle = Wait-Until { $process.Refresh(); if ($process.MainWindowHandle -ne [IntPtr]::Zero) { $process.MainWindowHandle } } 'WPF panel'
        return @{ Process = $process; Handle = $handle; Element = [Windows.Automation.AutomationElement]::FromHandle($handle) }
    } catch {
        if (!$process.HasExited) { $process.Kill() }
        throw
    }
}

function Find-Control($Panel, [string]$Id, [int]$TimeoutSeconds = 10) {
    $condition = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::AutomationIdProperty, $Id)
    Wait-Until { $Panel.Element.FindFirst([Windows.Automation.TreeScope]::Descendants, $condition) } "control '$Id'" $TimeoutSeconds
}

function Invoke-Button($Panel, [string]$Id) {
    $control = Find-Control $Panel $Id
    $null = Wait-Until { $control.Current.IsEnabled } "$Id enabled"
    $control.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
}

function Select-Tab($Panel, [string]$TabId) {
    $tab = Find-Control $Panel $TabId
    $pattern = $tab.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern)
    $pattern.Select()
    $null = Wait-Until { $pattern.Current.IsSelected } "tab '$TabId' selected"
}

function Set-CheckBox($Panel, [string]$Id, [bool]$Checked) {
    $control = Find-Control $Panel $Id
    $null = Wait-Until { $control.Current.IsEnabled } "$Id enabled"
    $pattern = $control.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern)
    $want = if ($Checked) { [Windows.Automation.ToggleState]::On } else { [Windows.Automation.ToggleState]::Off }
    if ($pattern.Current.ToggleState -ne $want) { $pattern.Toggle() }
}

function Get-ComboItemText($Item) {
    $name = $Item.Current.Name
    if (![string]::IsNullOrWhiteSpace($name) -and $name -notmatch '^(PTViewScale|System)\.') { return $name.Trim() }
    $textCond = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Text)
    $textEl = $Item.FindFirst([Windows.Automation.TreeScope]::Descendants, $textCond)
    if ($textEl -and ![string]::IsNullOrWhiteSpace($textEl.Current.Name)) { return $textEl.Current.Name.Trim() }
    return $name
}

function Get-ComboItems($Panel, [string]$ComboId) {
    $combo = Find-Control $Panel $ComboId
    $null = Wait-Until { $combo.Current.IsEnabled } "$ComboId enabled"
    $expand = $combo.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)
    $expand.Expand()
    try {
        $itemCond = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::ListItem)
        $items = Wait-Until {
            $found = $combo.FindAll([Windows.Automation.TreeScope]::Descendants, $itemCond)
            if ($found.Count -gt 0) { $found }
        } "$ComboId items"
        $result = @()
        foreach ($item in $items) {
            $sel = $item.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern)
            $result += [pscustomobject]@{
                Element    = $item
                Text       = Get-ComboItemText $item
                IsSelected = $sel.Current.IsSelected
            }
        }
        return $result
    } finally {
        if ($expand.Current.ExpandCollapseState -eq [Windows.Automation.ExpandCollapseState]::Expanded) {
            $expand.Collapse()
        }
    }
}

function Select-ComboItemByText($Panel, [string]$ComboId, [string]$TargetText) {
    $combo = Find-Control $Panel $ComboId
    $null = Wait-Until { $combo.Current.IsEnabled } "$ComboId enabled"
    $expand = $combo.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)
    $expand.Expand()
    try {
        $itemCond = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::ListItem)
        $items = Wait-Until {
            $found = $combo.FindAll([Windows.Automation.TreeScope]::Descendants, $itemCond)
            if ($found.Count -gt 0) { $found }
        } "$ComboId items for selection"
        foreach ($item in $items) {
            if ((Get-ComboItemText $item) -eq $TargetText) {
                $item.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select()
                return
            }
        }
        throw "Item '$TargetText' not found in $ComboId"
    } finally {
        if ($expand.Current.ExpandCollapseState -eq [Windows.Automation.ExpandCollapseState]::Expanded) {
            $expand.Collapse()
        }
    }
}

function Get-SelectedComboText($Panel, [string]$ComboId) {
    $combo = Find-Control $Panel $ComboId
    $selPattern = $combo.GetCurrentPattern([Windows.Automation.SelectionPattern]::Pattern)
    $selected = $selPattern.Current.GetSelection()
    if ($selected.Count -gt 0) { return Get-ComboItemText $selected[0] }
    $items = Get-ComboItems $Panel $ComboId
    $hit = $items | Where-Object { $_.IsSelected } | Select-Object -First 1
    if ($hit) { return $hit.Text }
    return $null
}

function Read-DisplayState {
    $raw = & "$scratch/poc/PTViewScale.POC.exe" list-modes
    if ($LASTEXITCODE -ne 0) { throw 'PTViewScale.POC.exe list-modes failed' }
    $parsed = $raw | ConvertFrom-Json
    if ($parsed.Count -ne 1) { throw "Expected single active display source, got $($parsed.Count)" }
    return $parsed[0]
}

function Assert-DisplayMatches([int]$Width, [int]$Height, [int]$RefreshHz, [string]$ExpectedRegistryJson, [string]$Context) {
    $state = Read-DisplayState
    $regJson = $state.registry | ConvertTo-Json -Depth 6 -Compress
    if ($regJson -cne $ExpectedRegistryJson) {
        throw "Registry display mode mutated during ${Context}: expected $ExpectedRegistryJson, got $regJson"
    }
    if ($state.current.width -ne $Width -or $state.current.height -ne $Height -or $state.current.refreshHz -ne $RefreshHz) {
        throw "Display mode mismatch during ${Context}: expected ${Width}x${Height}@${RefreshHz}Hz, got $($state.current.width)x$($state.current.height)@$($state.current.refreshHz)Hz"
    }
}

function Wait-DisplayMatches([int]$Width, [int]$Height, [int]$RefreshHz, [string]$ExpectedRegistryJson, [string]$Description, [int]$TimeoutSeconds = 10) {
    $null = Wait-Until {
        $state = Read-DisplayState
        $regJson = $state.registry | ConvertTo-Json -Depth 6 -Compress
        if ($regJson -cne $ExpectedRegistryJson) {
            throw "Registry display mode mutated while waiting for ${Description}: $regJson"
        }
        $state.current.width -eq $Width -and $state.current.height -eq $Height -and $state.current.refreshHz -eq $RefreshHz
    } $Description $TimeoutSeconds
}

function Parse-Resolution([string]$Text) {
    if ($Text -match '(\d+)\s*[\u00D7x]\s*(\d+)') {
        return [pscustomobject]@{ Width = [int]$Matches[1]; Height = [int]$Matches[2]; Text = $Text }
    }
    return $null
}

function Parse-Hz([string]$Text) {
    if ($Text -match '(\d+)\s*Hz') { return [int]$Matches[1] }
    return $null
}

$fixtureSettings = Join-Path $env:LOCALAPPDATA 'PTViewScale/settings.Fixture.json'
$fixtureSettingsBackup = $null
if (Test-Path -LiteralPath $fixtureSettings) {
    $fixtureSettingsBackup = [System.IO.File]::ReadAllBytes($fixtureSettings)
    Remove-Item -LiteralPath $fixtureSettings -Force
}

$baselineState = Read-DisplayState
$baseW = [int]$baselineState.current.width
$baseH = [int]$baselineState.current.height
$baseHz = [int]$baselineState.current.refreshHz
$baselineRegistryJson = $baselineState.registry | ConvertTo-Json -Depth 6 -Compress
"Baseline: $($baselineState.device) ${baseW}x${baseH}@${baseHz}Hz"

# 0. ScanAllDisplays & multi-monitor fail-closed contract check
$contractDir = Join-Path $scratch 'display-contract'
New-Item -ItemType Directory -Force -Path $contractDir | Out-Null
Set-Content -LiteralPath (Join-Path $contractDir 'DisplayContract.csproj') -Value @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <UseWindowsForms>true</UseWindowsForms>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="$scratch/app/PTViewScale.dll" />
    <Reference Include="$scratch/app/PTViewScale.POC.dll" />
  </ItemGroup>
</Project>
"@
Set-Content -LiteralPath (Join-Path $contractDir 'Program.cs') -Value @'
using System.Reflection;

static T Prop<T>(object obj, string name) => (T)obj.GetType().GetProperty(name)!.GetValue(obj)!;

var asm = Assembly.Load("PTViewScale");
var dms = asm.GetType("DisplayModeSession", throwOnError: true)!;
var scanMethod = dms.GetMethod("ScanAllDisplays", BindingFlags.NonPublic | BindingFlags.Static)!;
object scan = scanMethod.Invoke(null, null)!;
if (!Prop<bool>(scan, "Ok")) throw new Exception($"ScanAllDisplays failed: {Prop<string?>(scan, "Error")}");
Array monitors = Prop<Array>(scan, "Monitors");
if (monitors.Length < 1) throw new Exception("ScanAllDisplays returned 0 monitors");

bool hasPrimary = false;
foreach (object m in monitors)
{
    string dev = Prop<string>(m, "DeviceName");
    string friendly = Prop<string>(m, "FriendlyName");
    if (string.IsNullOrWhiteSpace(dev)) throw new Exception("Empty DeviceName");
    if (string.IsNullOrWhiteSpace(friendly)) throw new Exception("Empty FriendlyName");
    if (Prop<int>(m, "CurrentWidth") <= 0 || Prop<int>(m, "CurrentHeight") <= 0 || Prop<int>(m, "CurrentHz") <= 1)
        throw new Exception($"Invalid current mode on {dev}");
    if (Prop<bool>(m, "IsPrimary")) hasPrimary = true;
    Array modes = Prop<Array>(m, "Modes");
    if (modes.Length == 0) throw new Exception($"No CDS_TEST modes on {dev}");
    foreach (object opt in modes)
    {
        if (Prop<int>(opt, "Width") < Prop<int>(opt, "Height")) throw new Exception($"Portrait mode leaked on {dev}");
        if (Prop<int[]>(opt, "RefreshRatesHz").Length == 0) throw new Exception($"Empty RefreshRatesHz on {dev}");
    }
}
if (!hasPrimary) throw new Exception("No primary monitor flagged in ScanAllDisplays");
Console.WriteLine($"PASS [0/7]: ScanAllDisplays contract verified ({monitors.Length} active monitor(s), primary present)");
'@
& $Dotnet run --project $contractDir --nologo
if ($LASTEXITCODE -ne 0) { throw 'ScanAllDisplays contract check failed' }

# Verify --display-watchdog fails closed on missing targetDeviceName without touching display/registry
$wdPsi = [System.Diagnostics.ProcessStartInfo]::new("$scratch/app/PTViewScale.exe", '--display-watchdog')
$wdPsi.UseShellExecute = $false
$wdPsi.RedirectStandardInput = $true
$wdPsi.RedirectStandardOutput = $true
$wdPsi.StandardOutputEncoding = [System.Text.Encoding]::UTF8
$wdPsi.CreateNoWindow = $true
$wdProc = [System.Diagnostics.Process]::Start($wdPsi)
try {
    $wdProc.StandardInput.WriteLine("apply 1600 1200 60 \\.\DISPLAY99")
    $wdProc.StandardInput.Flush()
    $wdLine = $wdProc.StandardOutput.ReadLine()
    if ([string]::IsNullOrWhiteSpace($wdLine)) { throw 'Watchdog returned empty reply for missing targetDeviceName' }
    $wdReply = $wdLine | ConvertFrom-Json
    if ($wdReply.Active -ne $false -or [string]::IsNullOrWhiteSpace($wdReply.Error)) {
        throw "Expected fail-closed reply for missing targetDeviceName, got: $wdLine"
    }
    if (!$wdProc.WaitForExit(5000)) { $wdProc.Kill() }
    Assert-DisplayMatches $baseW $baseH $baseHz $baselineRegistryJson 'missing targetDeviceName refusal'
    "PASS [0b/7]: --display-watchdog fail-closed on missing targetDeviceName ($($wdReply.Error))"
} finally {
    if ($wdProc -and !$wdProc.HasExited) { $wdProc.Kill() }
}

$panel = $null
$valFixtureProc = $null
$valFixtureName = 'PTViewScaleValFixture'
$valFixtureExe = Join-Path $scratch "$valFixtureName.exe"
Get-Process -Name $valFixtureName -ErrorAction SilentlyContinue | Stop-Process -Force
Add-Type -OutputAssembly $valFixtureExe -OutputType WindowsApplication -TypeDefinition @'
using System.Threading;
public static class ValFixtureProgram {
    public static void Main() {
        Thread.Sleep(Timeout.Infinite);
    }
}
'@
try {
    # 1. Scan & UI state
    $panel = Start-Panel
    Select-Tab $panel 'TabValorant'
    Invoke-Button $panel 'ScanDisplay'

    $monInfo = Wait-Until {
        $el = Find-Control $panel 'ValMonitorInfo'
        if (![string]::IsNullOrWhiteSpace($el.Current.Name)) { $el.Current.Name }
    } 'ValMonitorInfo populated'

    $monComboCond = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::AutomationIdProperty, 'ValMonitorCombo')
    $monComboEl = $panel.Element.FindFirst([Windows.Automation.TreeScope]::Descendants, $monComboCond)
    if ($null -ne $monComboEl -and !$monComboEl.Current.IsOffscreen) {
        throw 'ValMonitorCombo should stay hidden when only 1 monitor is active'
    }

    $resItems = Wait-Until {
        $items = Get-ComboItems $panel 'ValResCombo'
        if ($items.Count -gt 0) { $items }
    } 'ValResCombo populated'

    $parsedRes = @()
    foreach ($item in $resItems) {
        $r = Parse-Resolution $item.Text
        if ($r) { $parsedRes += $r }
    }
    $stretchedCandidates = $parsedRes | Where-Object {
        ($_.Width -ne $baseW -or $_.Height -ne $baseH) -and (
            [Math]::Abs(($_.Width / [double]$_.Height) - (4.0 / 3.0)) -lt 0.02 -or
            [Math]::Abs(($_.Width / [double]$_.Height) - (5.0 / 4.0)) -lt 0.02
        )
    }
    if ($stretchedCandidates.Count -lt 1) {
        throw "Expected at least 1 4:3 or 5:4 mode different from ${baseW}x${baseH} in ValResCombo"
    }

    $initialHzText = Get-SelectedComboText $panel 'ValHzCombo'
    $initialHz = Parse-Hz $initialHzText
    if ($null -eq $initialHz -or $initialHz -le 0) {
        throw "ValHzCombo did not auto-select a valid Hz after scan (got '$initialHzText')"
    }
    "PASS [1/7]: Scan & UI state (monitor='$monInfo', stretchedModes=$($stretchedCandidates.Count), initialHz=${initialHz}Hz)"

    # 2. Resolution -> Hz dynamic update
    $targetRes = $parsedRes | Where-Object { $_.Width -eq 1600 -and $_.Height -eq 1200 -and ($_.Width -ne $baseW -or $_.Height -ne $baseH) } | Select-Object -First 1
    if (-not $targetRes) {
        $targetRes = $parsedRes | Where-Object { $_.Width -eq 1280 -and $_.Height -eq 1024 -and ($_.Width -ne $baseW -or $_.Height -ne $baseH) } | Select-Object -First 1
    }
    if (-not $targetRes) {
        $targetRes = $stretchedCandidates | Select-Object -First 1
    }
    if (-not $targetRes) {
        $targetRes = $parsedRes | Where-Object { $_.Width -ne $baseW -or $_.Height -ne $baseH } | Select-Object -First 1
    }
    if (-not $targetRes) { throw 'No non-baseline resolution available in ValResCombo' }

    Select-ComboItemByText $panel 'ValResCombo' $targetRes.Text
    $hzItems = Wait-Until {
        $items = Get-ComboItems $panel 'ValHzCombo'
        if ($items.Count -gt 0) { $items }
    } 'ValHzCombo updated after resolution change'

    $hzValues = @()
    foreach ($hItem in $hzItems) {
        $hzVal = Parse-Hz $hItem.Text
        if ($null -ne $hzVal) { $hzValues += $hzVal }
    }
    if ($hzValues.Count -lt 1) { throw 'ValHzCombo has no valid Hz entries' }
    $maxHz = ($hzValues | Measure-Object -Maximum).Maximum
    $selectedHzText = Wait-Until {
        $txt = Get-SelectedComboText $panel 'ValHzCombo'
        if ((Parse-Hz $txt) -eq $maxHz) { $txt }
    } "ValHzCombo defaults to highest Hz (${maxHz}Hz)"
    $targetW = $targetRes.Width
    $targetH = $targetRes.Height
    $targetHz = $maxHz
    "PASS [2/7]: Resolution -> Hz dynamic update (target=${targetW}x${targetH}@${targetHz}Hz, selected='$selectedHzText')"

    # 3. 15s auto-revert timeout
    Invoke-Button $panel 'ValApplyButton'
    Wait-DisplayMatches $targetW $targetH $targetHz $baselineRegistryJson "apply ${targetW}x${targetH}@${targetHz}Hz (timeout test)" 10
    $confirmBtn = Find-Control $panel 'ValConfirmButton'
    $null = Wait-Until { $confirmBtn.Current.IsEnabled -and !$confirmBtn.Current.IsOffscreen } 'ValConfirmButton visible and enabled'
    Wait-DisplayMatches $baseW $baseH $baseHz $baselineRegistryJson '15s auto-revert back to baseline' 22
    "PASS [3/7]: 15s auto-revert timeout restored ${baseW}x${baseH}@${baseHz}Hz with registry untouched"

    # 4. Apply + Confirm + Restore
    Invoke-Button $panel 'ValApplyButton'
    Wait-DisplayMatches $targetW $targetH $targetHz $baselineRegistryJson "apply ${targetW}x${targetH}@${targetHz}Hz (confirm+restore test)" 10
    Invoke-Button $panel 'ValConfirmButton'
    Start-Sleep -Seconds 2
    Assert-DisplayMatches $targetW $targetH $targetHz $baselineRegistryJson '2s post-confirm hold'
    Invoke-Button $panel 'ValRestoreButton'
    Wait-DisplayMatches $baseW $baseH $baseHz $baselineRegistryJson 'ValRestoreButton restore to baseline' 10
    "PASS [4/7]: Apply + Confirm held mode and ValRestoreButton restored ${baseW}x${baseH}@${baseHz}Hz"

    # 5. Apply + Confirm + Forced UI Kill (crash rollback)
    Invoke-Button $panel 'ValApplyButton'
    Wait-DisplayMatches $targetW $targetH $targetHz $baselineRegistryJson "apply ${targetW}x${targetH}@${targetHz}Hz (crash rollback test)" 10
    Invoke-Button $panel 'ValConfirmButton'
    Start-Sleep -Milliseconds 500
    Assert-DisplayMatches $targetW $targetH $targetHz $baselineRegistryJson 'pre-kill confirmed state'
    $panel.Process.Kill()
    if (!$panel.Process.WaitForExit(5000)) { throw 'UI process did not exit after Kill()' }
    $panel = $null
    Wait-DisplayMatches $baseW $baseH $baseHz $baselineRegistryJson 'independent watchdog crash rollback to baseline' 10
    "PASS [5/7]: Forced UI kill triggered independent watchdog rollback to ${baseW}x${baseH}@${baseHz}Hz"

    # 6. Visual preview capture (PrintWindow PerMonitorV2)
    $panel = Start-Panel
    Invoke-Button $panel 'SettingsButton'
    Set-CheckBox $panel 'MinimizeToTray' $false
    Invoke-Button $panel 'SettingsBackButton'
    Select-Tab $panel 'TabPlayTogether'
    Start-Sleep -Milliseconds 300
    $ptPreview = Join-Path $scratchRoot 'preview-pt.png'
    [ValorantSmokeNative]::CaptureClientPng($panel.Handle, $ptPreview)

    Select-Tab $panel 'TabValorant'
    Invoke-Button $panel 'ScanDisplay'
    $null = Wait-Until {
        $el = Find-Control $panel 'ValMonitorInfo'
        ![string]::IsNullOrWhiteSpace($el.Current.Name)
    } 'ValMonitorInfo populated for preview'
    $expander = Find-Control $panel 'ValGuideExpander'
    $expPattern = $expander.GetCurrentPattern([Windows.Automation.ExpandCollapsePattern]::Pattern)
    $expPattern.Expand()
    $gpuName = Wait-Until {
        $el = Find-Control $panel 'ValGpuNameText'
        if (![string]::IsNullOrWhiteSpace($el.Current.Name)) { $el.Current.Name }
    } 'ValGpuNameText populated'
    $gpuGuide = (Find-Control $panel 'ValGpuGuideText').Current.Name
    if ([string]::IsNullOrWhiteSpace($gpuName) -or [string]::IsNullOrWhiteSpace($gpuGuide)) {
        throw 'GPU Scaling Assistant text missing in TabValorant'
    }
    $expPattern.Collapse()
    Start-Sleep -Milliseconds 300
    $valPreview = Join-Path $scratchRoot 'preview-valorant.png'
    [ValorantSmokeNative]::CaptureClientPng($panel.Handle, $valPreview)

    Select-Tab $panel 'TabCustomGame'
    Invoke-Button $panel 'ScanWindowsButton'
    Start-Sleep -Milliseconds 300
    $customPreview = Join-Path $scratchRoot 'preview-custom.png'
    [ValorantSmokeNative]::CaptureClientPng($panel.Handle, $customPreview)

    foreach ($png in @($ptPreview, $valPreview, $customPreview)) {
        if (!(Test-Path -LiteralPath $png)) { throw "Missing preview PNG: $png" }
        $bytes = [System.IO.File]::ReadAllBytes($png)
        if ($bytes.Length -le 8 -or $bytes[0] -ne 0x89 -or $bytes[1] -ne 0x50 -or $bytes[2] -ne 0x4E -or $bytes[3] -ne 0x47) {
            throw "Invalid PNG header or empty file: $png"
        }
    }
    if (!$panel.Process.CloseMainWindow() -or !$panel.Process.WaitForExit(5000)) {
        $panel.Process.Kill()
        $null = $panel.Process.WaitForExit(3000)
    }
    $panel = $null
    "PASS [6/7]: Visual previews captured ($ptPreview, $valPreview, $customPreview)"

    # 7. Auto-restore on target process exit (plus legacy settings & unknown ValDeviceName fallback)
    New-Item -ItemType Directory -Force -Path (Split-Path $fixtureSettings) | Out-Null
    [System.IO.File]::WriteAllText($fixtureSettings, '{"Width":2560,"Height":360,"MinimizeToTray":false,"ValWidth":0,"ValHeight":0,"ValHz":0,"ValDeviceName":"\\\\.\\DISPLAY99"}')
    $panel = Start-Panel $valFixtureName
    Select-Tab $panel 'TabValorant'
    $fallbackMonInfo = Wait-Until {
        $el = Find-Control $panel 'ValMonitorInfo'
        if (![string]::IsNullOrWhiteSpace($el.Current.Name)) { $el.Current.Name }
    } 'ValMonitorInfo populated after unknown ValDeviceName fallback'
    $autoRestoreCheck = Find-Control $panel 'ValAutoRestoreOnExit'
    $autoRestoreToggle = $autoRestoreCheck.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern)
    if ($autoRestoreToggle.Current.ToggleState -ne [Windows.Automation.ToggleState]::On) {
        throw "ValAutoRestoreOnExit did not default to On for legacy settings.json"
    }

    Select-ComboItemByText $panel 'ValResCombo' $targetRes.Text
    $null = Wait-Until {
        $txt = Get-SelectedComboText $panel 'ValHzCombo'
        (Parse-Hz $txt) -eq $targetHz
    } "ValHzCombo selected ${targetHz}Hz for auto-restore test"
    Invoke-Button $panel 'ValApplyButton'
    Wait-DisplayMatches $targetW $targetH $targetHz $baselineRegistryJson "apply ${targetW}x${targetH}@${targetHz}Hz (auto-restore test)" 10
    Invoke-Button $panel 'ValConfirmButton'

    Start-Sleep -Seconds 3
    Assert-DisplayMatches $targetW $targetH $targetHz $baselineRegistryJson '3s hold before target process starts'

    $valFixtureProc = Start-Process -FilePath $valFixtureExe -PassThru
    Start-Sleep -Milliseconds 2500
    Assert-DisplayMatches $targetW $targetH $targetHz $baselineRegistryJson 'hold while target process is running'

    $valFixtureProc.Kill()
    if (!$valFixtureProc.WaitForExit(5000)) { throw 'Fixture target process did not exit after Kill()' }
    $valFixtureProc = $null

    Wait-DisplayMatches $baseW $baseH $baseHz $baselineRegistryJson 'auto-restore after target process exit' 10
    $expectedAutoRestoreState = [regex]::Unescape('\u0110\u00e3 t\u1ef1 kh\u00f4i ph\u1ee5c sau khi Valorant tho\u00e1t')
    $valState = Wait-Until {
        $el = Find-Control $panel 'ValStateText'
        if ($el.Current.Name -eq $expectedAutoRestoreState) { $el.Current.Name }
    } 'ValStateText updated after auto-restore'
    $valDetail = (Find-Control $panel 'ValDetailText').Current.Name
    if ([string]::IsNullOrWhiteSpace($valDetail)) { throw 'ValDetailText empty after auto-restore' }

    $savedJson = Get-Content -LiteralPath $fixtureSettings -Raw | ConvertFrom-Json
    if ($savedJson.ValAutoRestoreOnExit -ne $true) {
        throw "Expected ValAutoRestoreOnExit=true in settings.Fixture.json, got $($savedJson.ValAutoRestoreOnExit)"
    }
    if ($savedJson.ValDeviceName -ne $baselineState.device) {
        throw "Expected ValDeviceName='$($baselineState.device)' in settings.Fixture.json, got '$($savedJson.ValDeviceName)'"
    }

    if (!$panel.Process.CloseMainWindow() -or !$panel.Process.WaitForExit(5000)) {
        $panel.Process.Kill()
        $null = $panel.Process.WaitForExit(3000)
    }
    $panel = $null
    "PASS [7/7]: Auto-restore on target process exit restored ${baseW}x${baseH}@${baseHz}Hz (state='$valState')"
} finally {
    if ($valFixtureProc -and !$valFixtureProc.HasExited) {
        $valFixtureProc.Kill()
        $null = $valFixtureProc.WaitForExit(3000)
    }
    Get-Process -Name $valFixtureName -ErrorAction SilentlyContinue | Stop-Process -Force
    if ($panel -and !$panel.Process.HasExited) {
        if (!$panel.Process.CloseMainWindow() -or !$panel.Process.WaitForExit(5000)) {
            $panel.Process.Kill()
            $null = $panel.Process.WaitForExit(3000)
        }
    }
    if ($null -ne $fixtureSettingsBackup) {
        New-Item -ItemType Directory -Force -Path (Split-Path $fixtureSettings) | Out-Null
        [System.IO.File]::WriteAllBytes($fixtureSettings, $fixtureSettingsBackup)
    } elseif (Test-Path -LiteralPath $fixtureSettings) {
        Remove-Item -LiteralPath $fixtureSettings -Force
    }
    Assert-DisplayMatches $baseW $baseH $baseHz $baselineRegistryJson 'final baseline verification'
}
