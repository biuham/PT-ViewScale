param([Parameter(Mandatory)][string]$Dotnet)

$ErrorActionPreference = 'Stop'
$Dotnet = (Resolve-Path $Dotnet).Path
$env:DOTNET_ROOT = Split-Path $Dotnet
$root = Split-Path $PSScriptRoot
$scratch = Join-Path $root '.scratch/app-viewport-smoke'
$appProject = Join-Path $root 'src/PTViewScale/PTViewScale.csproj'
$pocProject = Join-Path $root 'src/PTViewScale.POC/PTViewScale.POC.csproj'
& $Dotnet build $appProject -c Debug -p:UseViewportFixture=true -o "$scratch/app" --nologo
if ($LASTEXITCODE -ne 0) { throw 'Fixture app build failed' }
& $Dotnet build $pocProject -c Debug -o "$scratch/poc" --nologo
if ($LASTEXITCODE -ne 0) { throw 'Fixture process build failed' }

Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes,System.Windows.Forms
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class ViewportSmokeNative {
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    [DllImport("user32.dll", EntryPoint = "PostMessageW", SetLastError = true)]
    public static extern bool PostMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hwnd);
}
'@

function Wait-Until([scriptblock]$Predicate, [string]$Description) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    do {
        $value = & $Predicate
        if ($value) { return $value }
        Start-Sleep -Milliseconds 100
    } while ($watch.Elapsed.TotalSeconds -lt 10)
    throw "Timed out: $Description"
}

function Start-Panel {
    $process = Start-Process -FilePath "$scratch/app/PTViewScale.exe" -PassThru
    try {
        $handle = Wait-Until { $process.Refresh(); if ($process.MainWindowHandle -ne [IntPtr]::Zero) { $process.MainWindowHandle } } 'WPF panel'
        return @{ Process = $process; Handle = $handle; Element = [Windows.Automation.AutomationElement]::FromHandle($handle) }
    } catch {
        if (!$process.HasExited) { $process.Kill() }
        throw
    }
}

function Find-Control($Panel, [string]$Value, [switch]$Name) {
    $property = if ($Name) { [Windows.Automation.AutomationElement]::NameProperty } else { [Windows.Automation.AutomationElement]::AutomationIdProperty }
    $condition = [Windows.Automation.PropertyCondition]::new($property, $Value)
    Wait-Until { $Panel.Element.FindFirst([Windows.Automation.TreeScope]::Descendants, $condition) } $Value
}

function Invoke-Button($Panel, [string]$Id) {
    $control = Find-Control $Panel $Id
    $null = Wait-Until { $control.Current.IsEnabled } "$Id enabled"
    $control.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
}

function Set-Input($Panel, [string]$Id, [string]$Value) {
    $control = Find-Control $Panel $Id
    $null = Wait-Until { $control.Current.IsEnabled } "$Id enabled"
    $control.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue($Value)
}

function Set-CheckBox($Panel, [string]$Id, [bool]$Checked) {
    $control = Find-Control $Panel $Id
    $null = Wait-Until { $control.Current.IsEnabled } "$Id enabled"
    $pattern = $control.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern)
    $want = if ($Checked) { [Windows.Automation.ToggleState]::On } else { [Windows.Automation.ToggleState]::Off }
    if ($pattern.Current.ToggleState -ne $want) { $pattern.Toggle() }
}

function Read-Snapshot {
    $snapshot = & "$scratch/poc/PTViewScale.POC.exe" inspect-window --hwnd $info.Hwnd
    if ($LASTEXITCODE -ne 0) { throw 'Cannot inspect fixture' }
    $snapshot | ConvertFrom-Json
}

function Read-Display {
    & "$scratch/poc/PTViewScale.POC.exe" list-modes
    if ($LASTEXITCODE -ne 0) { throw 'Cannot inspect desktop mode' }
}

function Assert-Applied([int]$Width = 2560, [int]$Height = 360) {
    $null = Wait-Until { $snap = Read-Snapshot; $snap.client.width -eq $Width -and $snap.client.height -eq $Height } "$Width x $Height"
    if ((Read-Display) -cne $displayBaseline) { throw 'Desktop modes changed while applied' }
}

function Assert-Restored {
    $null = Wait-Until { (Read-Snapshot | ConvertTo-Json -Depth 8 -Compress) -ceq $baseline } 'exact original fixture snapshot'
    if ((Read-Display) -cne $displayBaseline) { throw 'Desktop modes changed after restore' }
}

$fixtureSettings = Join-Path $env:LOCALAPPDATA 'PTViewScale/settings.Fixture.json'
if (Test-Path -LiteralPath $fixtureSettings) { Remove-Item -LiteralPath $fixtureSettings -Force }
$runKeyPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$hadRunValue = $null -ne (Get-ItemProperty -Path $runKeyPath -Name 'PTViewScale' -ErrorAction SilentlyContinue)

# Unit/contract check for dynamic preset math & LoadSettings fallback
$unitDir = Join-Path $scratch 'preset-unit'
New-Item -ItemType Directory -Force -Path $unitDir | Out-Null
Set-Content -LiteralPath (Join-Path $unitDir 'PresetUnit.csproj') -Value @"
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
Set-Content -LiteralPath (Join-Path $unitDir 'Program.cs') -Value @'
using System.IO;
using System.Reflection;

var asm = Assembly.Load("PTViewScale");
var vs = asm.GetType("ViewportSession", throwOnError: true)!;
var compute = vs.GetMethod("ComputePreset", BindingFlags.NonPublic | BindingFlags.Static)!;
var load = vs.GetMethod("LoadSettings", BindingFlags.NonPublic | BindingFlags.Static)!;

(int W, int H) CallPreset(int mw, int num, int den) =>
    ((int, int))compute.Invoke(null, [mw, num, den])!;

void AssertPreset(int mw, int num, int den, int expW, int expH)
{
    var (w, h) = CallPreset(mw, num, den);
    if (w != expW || h != expH || h % 2 != 0 || w < 640 || h < 200 || w < h)
        throw new Exception($"ComputePreset({mw}, {num}:{den}) expected {expW}x{expH}, got {w}x{h}");
}

AssertPreset(1920, 64, 9, 1920, 270);
AssertPreset(1920, 16, 3, 1920, 360);
AssertPreset(1920, 32, 9, 1920, 540);

AssertPreset(2560, 64, 9, 2560, 360);
AssertPreset(2560, 16, 3, 2560, 480);
AssertPreset(2560, 32, 9, 2560, 720);

AssertPreset(3840, 64, 9, 3840, 540);
AssertPreset(3840, 16, 3, 3840, 720);
AssertPreset(3840, 32, 9, 3840, 1080);

AssertPreset(640, 64, 9, 640, 200);
AssertPreset(1366, 64, 9, 1366, 200);
AssertPreset(1366, 16, 3, 1366, 256);
AssertPreset(1366, 32, 9, 1366, 384);

object defLoaded = load.Invoke(null, [1920, 270])!;
int defW = (int)defLoaded.GetType().GetProperty("Width")!.GetValue(defLoaded)!;
int defH = (int)defLoaded.GetType().GetProperty("Height")!.GetValue(defLoaded)!;
string defLang = (string)defLoaded.GetType().GetProperty("Language")!.GetValue(defLoaded)!;
string defToggle = (string)defLoaded.GetType().GetProperty("ToggleHotkey")!.GetValue(defLoaded)!;
string defRestore = (string)defLoaded.GetType().GetProperty("RestoreHotkey")!.GetValue(defLoaded)!;
if (defW != 1920 || defH != 270 || defLang != "vi" || defToggle != "Ctrl+Alt+Z" || defRestore != "Ctrl+Alt+R")
    throw new Exception($"LoadSettings without file mismatch: {defW}x{defH}, {defLang}, {defToggle}, {defRestore}");

var hbType = asm.GetType("HotkeyBinding", throwOnError: true)!;
var tryParse = hbType.GetMethod("TryParse", BindingFlags.NonPublic | BindingFlags.Static)!;
var normalizePair = hbType.GetMethod("NormalizePair", BindingFlags.NonPublic | BindingFlags.Static)!;

void AssertHotkeyValid(string input, string expectedCanonical)
{
    object?[] args = [input, null];
    bool ok = (bool)tryParse.Invoke(null, args)!;
    if (!ok) throw new Exception($"Expected valid hotkey '{input}'");
    string canonical = (string)hbType.GetProperty("CanonicalText")!.GetValue(args[1]!)!;
    if (canonical != expectedCanonical)
        throw new Exception($"Hotkey '{input}' expected '{expectedCanonical}', got '{canonical}'");
}

void AssertHotkeyInvalid(string? input)
{
    object?[] args = [input, null];
    bool ok = (bool)tryParse.Invoke(null, args)!;
    if (ok) throw new Exception($"Expected invalid hotkey '{input}'");
}

AssertHotkeyValid("Ctrl+Alt+Z", "Ctrl+Alt+Z");
AssertHotkeyValid("shift+ctrl+f12", "Ctrl+Shift+F12");
AssertHotkeyValid("Alt+0", "Alt+0");
AssertHotkeyInvalid(null);
AssertHotkeyInvalid("");
AssertHotkeyInvalid("Z");
AssertHotkeyInvalid("Ctrl+");
AssertHotkeyInvalid("Win+Z");
AssertHotkeyInvalid("Ctrl+Ctrl+Z");
AssertHotkeyInvalid("Ctrl+Space");
AssertHotkeyInvalid("Ctrl+F13");

var pairDup = normalizePair.Invoke(null, ["Ctrl+Shift+F9", "ctrl+shift+f9"])!;
var pairToggle = pairDup.GetType().GetField("Item1")!.GetValue(pairDup)!;
var pairRestore = pairDup.GetType().GetField("Item2")!.GetValue(pairDup)!;
string pairToggleText = (string)hbType.GetProperty("CanonicalText")!.GetValue(pairToggle)!;
string pairRestoreText = (string)hbType.GetProperty("CanonicalText")!.GetValue(pairRestore)!;
if (pairToggleText == pairRestoreText)
    throw new Exception($"NormalizePair failed to deduplicate: {pairToggleText} == {pairRestoreText}");

var locType = asm.GetType("Localization", throwOnError: true)!;
var normLang = locType.GetMethod("NormalizeLanguage", BindingFlags.NonPublic | BindingFlags.Static)!;
if ((string)normLang.Invoke(null, [null])! != "vi" || (string)normLang.Invoke(null, ["EN"])! != "en" || (string)normLang.Invoke(null, ["fr"])! != "vi")
    throw new Exception("Localization.NormalizeLanguage failed");

string settingsPath = (string)vs.GetProperty("SettingsPath", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
try
{
    File.WriteAllText(settingsPath, "{\"Width\":1920,\"Height\":270,\"MinimizeToTray\":false}");
    object legacy = load.Invoke(null, [2560, 360])!;
    if ((string)legacy.GetType().GetProperty("Language")!.GetValue(legacy)! != "vi"
        || (string)legacy.GetType().GetProperty("ToggleHotkey")!.GetValue(legacy)! != "Ctrl+Alt+Z"
        || (string)legacy.GetType().GetProperty("RestoreHotkey")!.GetValue(legacy)! != "Ctrl+Alt+R")
        throw new Exception("Legacy settings.json fallback failed");

    File.WriteAllText(settingsPath, "{\"Width\":1920,\"Height\":270,\"Language\":\"en\",\"ToggleHotkey\":\"BadKey\",\"RestoreHotkey\":\"Ctrl+Shift+F8\"}");
    object partial = load.Invoke(null, [2560, 360])!;
    if ((string)partial.GetType().GetProperty("Language")!.GetValue(partial)! != "en"
        || (string)partial.GetType().GetProperty("ToggleHotkey")!.GetValue(partial)! != "Ctrl+Alt+Z"
        || (string)partial.GetType().GetProperty("RestoreHotkey")!.GetValue(partial)! != "Ctrl+Shift+F8")
        throw new Exception("Partial invalid hotkey fallback failed");

    // v1.1.0: PtProfile / ValProfile / CustomGame persistence
    var ptProfType = asm.GetType("ViewportSession+PtProfile", throwOnError: true)!;
    var valProfType = asm.GetType("ViewportSession+ValProfile", throwOnError: true)!;
    var ptListType = typeof(List<>).MakeGenericType(ptProfType);
    var valListType = typeof(List<>).MakeGenericType(valProfType);
    var ptList = Activator.CreateInstance(ptListType)!;
    ptListType.GetMethod("Add")!.Invoke(ptList, [Activator.CreateInstance(ptProfType, ["Wide32", 2560, 720])!]);
    var valList = Activator.CreateInstance(valListType)!;
    valListType.GetMethod("Add")!.Invoke(valList, [Activator.CreateInstance(valProfType, ["Val43", 1440, 1080, 144])!]);
    var savedType = asm.GetType("ViewportSession+SavedSettings", throwOnError: true)!;
    var saveMethod = vs.GetMethod("SaveSettings", BindingFlags.NonPublic | BindingFlags.Static)!;
    var customSaved = Activator.CreateInstance(savedType, [2560, 360, false, 1440, 1080, 144, true, false, null, "vi", "Ctrl+Alt+Z", "Ctrl+Alt+R", ptList, valList, "notepad", "display", 1920, 800, false])!;
    saveMethod.Invoke(null, [customSaved]);
    object reloaded = load.Invoke(null, [2560, 360])!;
    var reloadedPt = (System.Collections.IList)reloaded.GetType().GetProperty("PtProfiles")!.GetValue(reloaded)!;
    var reloadedVal = (System.Collections.IList)reloaded.GetType().GetProperty("ValProfiles")!.GetValue(reloaded)!;
    if (reloadedPt.Count != 1 || reloadedVal.Count != 1
        || (string)reloaded.GetType().GetProperty("CustomGameProcess")!.GetValue(reloaded)! != "notepad"
        || (string)reloaded.GetType().GetProperty("CustomGameMode")!.GetValue(reloaded)! != "display"
        || (int)reloaded.GetType().GetProperty("CustomWidth")!.GetValue(reloaded)! != 1920
        || (int)reloaded.GetType().GetProperty("CustomHeight")!.GetValue(reloaded)! != 800)
        throw new Exception("v1.1.0 SavedSettings round-trip failed");
}
finally
{
    if (File.Exists(settingsPath)) File.Delete(settingsPath);
}

// v1.1.0: UpdateService offline mock checks
static T Prop<T>(object obj, string name) => (T)obj.GetType().GetProperty(name)!.GetValue(obj)!;

var updateSvc = asm.GetType("PTViewScale.UpdateService", throwOnError: true)!;
var checkUpdate = updateSvc.GetMethod("CheckForUpdatesAsync", BindingFlags.Public | BindingFlags.Static)!;
Environment.SetEnvironmentVariable("PTVIEWSCALE_UPDATE_MOCK_TAG", "v1.2.0");
var tNew = (System.Threading.Tasks.Task)checkUpdate.Invoke(null, ["1.1.0", System.Threading.CancellationToken.None])!;
tNew.GetAwaiter().GetResult();
object updNew = tNew.GetType().GetProperty("Result")!.GetValue(tNew)!;
if (!Prop<bool>(updNew, "Success") || !Prop<bool>(updNew, "UpdateAvailable") || Prop<string>(updNew, "LatestVersion") != "v1.2.0")
    throw new Exception("UpdateService mock v1.2.0 check failed");
Environment.SetEnvironmentVariable("PTVIEWSCALE_UPDATE_MOCK_TAG", "v1.1.0");
var tSame = (System.Threading.Tasks.Task)checkUpdate.Invoke(null, ["1.1.0", System.Threading.CancellationToken.None])!;
tSame.GetAwaiter().GetResult();
object updSame = tSame.GetType().GetProperty("Result")!.GetValue(tSame)!;
if (!Prop<bool>(updSame, "Success") || Prop<bool>(updSame, "UpdateAvailable"))
    throw new Exception("UpdateService mock v1.1.0 check failed");
Environment.SetEnvironmentVariable("PTVIEWSCALE_UPDATE_MOCK_TAG", null);

// v1.1.0: GpuDiagnostics & CustomWindowScanner offline checks
var gpuDiag = asm.GetType("PTViewScale.GpuDiagnostics", throwOnError: true)!;
object gpu = gpuDiag.GetMethod("DetectPrimaryGpu", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
if (string.IsNullOrWhiteSpace(Prop<string>(gpu, "AdapterName")))
    throw new Exception("DetectPrimaryGpu returned empty AdapterName");
var dmsType = asm.GetType("DisplayModeSession", throwOnError: true)!;
var monInfoType = dmsType.GetNestedType("DisplayMonitorInfo", BindingFlags.NonPublic | BindingFlags.Public)!;
var emptyMonitors = Array.CreateInstance(monInfoType, 0);
string diagPath = (string)gpuDiag.GetMethod("ExportDiagnosticReport", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, ["1.1.0", emptyMonitors])!;
try
{
    string diagText = File.ReadAllText(diagPath);
    if (!diagText.Contains("App Version: 1.1.0", StringComparison.Ordinal))
        throw new Exception("Diagnostic report missing App Version");
    if (!string.IsNullOrEmpty(Environment.UserName) && diagText.Contains(Environment.UserName, StringComparison.OrdinalIgnoreCase))
        throw new Exception("Diagnostic report leaked Environment.UserName");
}
finally
{
    if (File.Exists(diagPath)) File.Delete(diagPath);
}

var scanner = asm.GetType("PTViewScale.CustomWindowScanner", throwOnError: true)!;
var winList = (System.Collections.ICollection)scanner.GetMethod("ListCandidateWindows", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, null)!;
if (winList == null) throw new Exception("ListCandidateWindows returned null");

Console.WriteLine("PASS: ComputePreset, HotkeyBinding, Localization, LoadSettings, UpdateService, GpuDiagnostics, and CustomWindowScanner verified");
'@
& $Dotnet run --project $unitDir --nologo
if ($LASTEXITCODE -ne 0) { throw 'Dynamic preset unit check failed' }

$panel = $null
$fixture = $null
$conflict = $false
try {
    $panel = Start-Panel
    $primaryBounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $expW = [Math]::Max(640, [Math]::Min(7680, $primaryBounds.Width))
    $exp64x9H = [Math]::Max(200, [int]([Math]::Round($expW * 9.0 / 64.0 / 2.0, [MidpointRounding]::AwayFromZero) * 2))
    $exp16x3H = [Math]::Max(200, [int]([Math]::Round($expW * 3.0 / 16.0 / 2.0, [MidpointRounding]::AwayFromZero) * 2))
    $exp32x9H = [Math]::Max(200, [int]([Math]::Round($expW * 9.0 / 32.0 / 2.0, [MidpointRounding]::AwayFromZero) * 2))

    $wVal = (Find-Control $panel 'WidthInput').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value
    $hVal = (Find-Control $panel 'HeightInput').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value
    if ($wVal -ne "$expW" -or $hVal -ne "$exp64x9H") {
        throw "First-run default expected ${expW}x${exp64x9H}, got ${wVal}x${hVal}"
    }
    Invoke-Button $panel 'Preset16x3'
    $h16x3 = (Find-Control $panel 'HeightInput').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value
    if ($h16x3 -ne "$exp16x3H") { throw "Preset16x3 expected height $exp16x3H, got $h16x3" }
    Invoke-Button $panel 'Preset32x9'
    $h32x9 = (Find-Control $panel 'HeightInput').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value
    if ($h32x9 -ne "$exp32x9H") { throw "Preset32x9 expected height $exp32x9H, got $h32x9" }
    Invoke-Button $panel 'Preset64x9'
    $h64x9 = (Find-Control $panel 'HeightInput').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value
    if ($h64x9 -ne "$exp64x9H") { throw "Preset64x9 expected height $exp64x9H, got $h64x9" }
    "PASS: First-run default (${expW}x${exp64x9H}) and dynamic preset buttons (Preset64x9/Preset16x3/Preset32x9) verified"
    Invoke-Button $panel 'SettingsButton'
    $startWinCheck = Find-Control $panel 'StartWithWindows'
    $startWinToggle = $startWinCheck.GetCurrentPattern([Windows.Automation.TogglePattern]::Pattern)
    if ($startWinToggle.Current.ToggleState -ne [Windows.Automation.ToggleState]::Off) {
        throw 'StartWithWindows should default to Off'
    }
    Set-CheckBox $panel 'StartWithWindows' $true
    $savedAfterToggle = Wait-Until {
        if (Test-Path -LiteralPath $fixtureSettings) {
            $j = Get-Content -Raw $fixtureSettings | ConvertFrom-Json
            if ($j.StartWithWindows -eq $true) { $j }
        }
    } 'StartWithWindows persisted in settings.Fixture.json'
    if (!$hadRunValue -and $null -ne (Get-ItemProperty -Path $runKeyPath -Name 'PTViewScale' -ErrorAction SilentlyContinue)) {
        throw 'Fixture mode must not write HKCU Run registry key'
    }
    Set-CheckBox $panel 'StartWithWindows' $false
    'PASS: StartWithWindows defaults Off, persists in settings, and skips HKCU Run in fixture mode'

    $langBtn = Find-Control $panel 'LanguageToggle'
    if ($langBtn.Current.Name -ne 'VI') { throw "Expected default LanguageToggle 'VI', got '$($langBtn.Current.Name)'" }
    Invoke-Button $panel 'LanguageToggle'
    $null = Wait-Until { (Find-Control $panel 'LanguageToggle').Current.Name -eq 'EN' } 'LanguageToggle switched to EN'
    $null = Wait-Until { (Find-Control $panel 'StartWithWindows').Current.Name -eq 'Start with Windows' } 'StartWithWindows localized to EN'
    $null = Wait-Until {
        if (Test-Path -LiteralPath $fixtureSettings) {
            (Get-Content -Raw $fixtureSettings | ConvertFrom-Json).Language -eq 'en'
        }
    } 'Language=en persisted'
    Invoke-Button $panel 'LanguageToggle'
    $null = Wait-Until { (Find-Control $panel 'LanguageToggle').Current.Name -eq 'VI' } 'LanguageToggle switched back to VI'
    $null = Wait-Until { (Find-Control $panel 'StartWithWindows').Current.Name -eq 'Khởi động cùng Windows' } 'StartWithWindows restored to VI'
    $null = Wait-Until {
        if (Test-Path -LiteralPath $fixtureSettings) {
            (Get-Content -Raw $fixtureSettings | ConvertFrom-Json).Language -eq 'vi'
        }
    } 'Language=vi persisted'
    'PASS: LanguageToggle switches VI -> EN -> VI and persists Language'

    Invoke-Button $panel 'SettingsNavHotkeys'
    $toggleHkBtn = Find-Control $panel 'EditToggleHotkey'
    $restoreHkBtn = Find-Control $panel 'EditRestoreHotkey'
    if ($toggleHkBtn.Current.Name -notlike 'Ctrl+Alt+Z*') { throw "Unexpected EditToggleHotkey name: $($toggleHkBtn.Current.Name)" }
    if ($restoreHkBtn.Current.Name -notlike 'Ctrl+Alt+R*') { throw "Unexpected EditRestoreHotkey name: $($restoreHkBtn.Current.Name)" }
    Invoke-Button $panel 'EditToggleHotkey'
    $null = Wait-Until { (Find-Control $panel 'EditToggleHotkey').Current.Name -like '*Esc*' } 'EditToggleHotkey entered capture mode'
    Invoke-Button $panel 'EditToggleHotkey'
    $null = Wait-Until { (Find-Control $panel 'EditToggleHotkey').Current.Name -like 'Ctrl+Alt+Z*' } 'EditToggleHotkey canceled cleanly'
    'PASS: Hotkey footer buttons enter and cancel capture mode cleanly'
    Invoke-Button $panel 'SettingsBackButton'

    Invoke-Button $panel 'ToggleViewport'
    $null = Find-Control $panel 'Chưa tìm thấy cửa sổ Play Together.' -Name
    'PASS: missing target shows error'

    # v1.1.0: Inline PT profile save/apply/delete + Update/Diagnostics + TabCustomGame UI
    Invoke-Button $panel 'PtSaveProfileButton'
    Set-Input $panel 'PtProfileNameInput' 'Smoke32x9'
    Invoke-Button $panel 'PtProfileConfirmButton'
    $chip = Find-Control $panel 'PtProfileChip_0'
    if ($chip.Current.Name -notlike 'Smoke32x9*') { throw "Unexpected PtProfileChip_0 name: $($chip.Current.Name)" }
    Invoke-Button $panel 'Preset16x3'
    Invoke-Button $panel 'PtProfileChip_0'
    $hAfterChip = (Find-Control $panel 'HeightInput').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).Current.Value
    if ($hAfterChip -ne "$exp64x9H") { throw "PtProfileChip_0 did not restore saved height $exp64x9H, got $hAfterChip" }
    Invoke-Button $panel 'PtProfileDelete_0'
    $null = Wait-Until {
        $cond = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::AutomationIdProperty, 'PtProfileChip_0')
        $null -eq $panel.Element.FindFirst([Windows.Automation.TreeScope]::Descendants, $cond)
    } 'PtProfileChip_0 deleted'

    $env:PTVIEWSCALE_UPDATE_MOCK_TAG = 'v1.2.0'
    $env:PTVIEWSCALE_NO_EXPLORER = '1'
    Invoke-Button $panel 'SettingsButton'
    Invoke-Button $panel 'SettingsNavGeneral'
    Set-CheckBox $panel 'MinimizeToTray' $false
    if (!$panel.Process.CloseMainWindow() -or !$panel.Process.WaitForExit(5000)) { throw 'Panel did not close' }
    $panel = $null

    $panel = Start-Panel
    Invoke-Button $panel 'SettingsButton'
    Invoke-Button $panel 'SettingsNavUpdates'
    Invoke-Button $panel 'CheckUpdateButton'
    $updStatus = Wait-Until {
        $el = Find-Control $panel 'UtilityStatusText'
        if (!$el.Current.IsOffscreen -and $el.Current.Name -like '*1.2.0*') { $el.Current.Name }
    } 'UtilityStatusText shows v1.2.0 update'
    Invoke-Button $panel 'SettingsNavDiag'
    Invoke-Button $panel 'ExportDiagnosticsButton'
    $diagStatus = Wait-Until {
        $el = Find-Control $panel 'DiagnosticStatusText'
        if (!$el.Current.IsOffscreen -and $el.Current.Name -like '*PTViewScale-Diagnostic-*') { $el.Current.Name }
    } 'DiagnosticStatusText shows exported diagnostic path'
    if ($diagStatus -match '([A-Za-z]:\\[^\r\n]+\.txt)') {
        if (Test-Path -LiteralPath $Matches[1]) { Remove-Item -LiteralPath $Matches[1] -Force }
    }
    Remove-Item Env:PTVIEWSCALE_UPDATE_MOCK_TAG -ErrorAction SilentlyContinue
    Remove-Item Env:PTVIEWSCALE_NO_EXPLORER -ErrorAction SilentlyContinue
    Invoke-Button $panel 'SettingsBackButton'

    $customTab = Find-Control $panel 'TabCustomGame'
    $customTab.GetCurrentPattern([Windows.Automation.SelectionItemPattern]::Pattern).Select()
    $null = Find-Control $panel 'ScanWindowsButton'
    Invoke-Button $panel 'CustomModeDisplay'
    $null = Wait-Until { !(Find-Control $panel 'CustomResCombo').Current.IsOffscreen } 'CustomResCombo visible in Display mode'
    Invoke-Button $panel 'CustomModeBorderless'
    $null = Wait-Until { !(Find-Control $panel 'CustomWidthInput').Current.IsOffscreen } 'CustomWidthInput visible in Borderless mode'
    'PASS: v1.1.0 inline profiles, update check, diagnostics export, and TabCustomGame UI verified'

    Invoke-Button $panel 'SettingsButton'
    Invoke-Button $panel 'SettingsNavGeneral'
    Set-CheckBox $panel 'MinimizeToTray' $false
    if (!$panel.Process.CloseMainWindow() -or !$panel.Process.WaitForExit(5000)) { throw 'Panel did not close' }
    $panel = $null

    $conflict = [ViewportSmokeNative]::RegisterHotKey([IntPtr]::Zero, 733, 3, 0x52)
    if (!$conflict) { throw 'Could not reserve emergency hotkey for conflict test' }
    $panel = Start-Panel
    if ((Find-Control $panel 'ToggleViewport').Current.IsEnabled) { throw 'Toggle enabled despite emergency hotkey conflict' }
    Invoke-Button $panel 'SettingsButton'
    Invoke-Button $panel 'SettingsNavHotkeys'
    $warnText = Wait-Until {
        $el = Find-Control $panel 'HotkeyWarningText'
        if (!$el.Current.IsOffscreen -and ![string]::IsNullOrWhiteSpace($el.Current.Name)) { $el.Current.Name }
    } 'HotkeyWarningText visible on conflict'
    if ($warnText -notlike '*Ctrl+Alt+R*') { throw "HotkeyWarningText did not name conflicted hotkey: $warnText" }
    'PASS: emergency hotkey conflict blocks apply and shows HotkeyWarningText'
    if (!$panel.Process.CloseMainWindow() -or !$panel.Process.WaitForExit(5000)) { throw 'Panel did not close' }
    $panel = $null
    $null = [ViewportSmokeNative]::UnregisterHotKey([IntPtr]::Zero, 733)
    $conflict = $false

    $fixture = Start-Process -FilePath "$scratch/poc/PTViewScale.POC.exe" -PassThru -WindowStyle Hidden `
        -ArgumentList '--internal-fixture --width 1280 --height 720 --x 160 --y 130 --max-lifetime-ms 120000' `
        -RedirectStandardOutput "$scratch/fixture.json" -RedirectStandardError "$scratch/fixture.err"
    $info = Wait-Until { if ((Get-Item "$scratch/fixture.json").Length) { Get-Content -Raw "$scratch/fixture.json" | ConvertFrom-Json } } 'Win32 fixture'
    $baseline = Read-Snapshot | ConvertTo-Json -Depth 8 -Compress
    $displayBaseline = Read-Display
    $panel = Start-Panel

    Set-Input $panel 'WidthInput' '400'
    Set-Input $panel 'HeightInput' '500'
    Invoke-Button $panel 'ToggleViewport'
    $null = Find-Control $panel 'Kích thước tối thiểu là 640 × 200.' -Name
    'PASS: invalid custom size rejected'

    Set-Input $panel 'WidthInput' '2560'
    Set-Input $panel 'HeightInput' '480'
    Invoke-Button $panel 'ToggleViewport'
    Assert-Applied 2560 480
    Invoke-Button $panel 'RestoreViewport'
    Assert-Restored
    'PASS: custom size 2560x480 apply and restore'

    Set-Input $panel 'WidthInput' '2560'
    Set-Input $panel 'HeightInput' '360'
    Invoke-Button $panel 'ToggleViewport'
    Assert-Applied
    Invoke-Button $panel 'RestoreViewport'
    Assert-Restored
    'PASS: UI apply and restore, desktop unchanged'

    # Exercise message wiring on the app HWND only; never simulate keys in the foreground app.
    if (![ViewportSmokeNative]::PostMessage($panel.Handle, 0x312, 1, 0x005A0003)) { throw 'Cannot post toggle message' }
    Assert-Applied
    $null = Wait-Until { (Find-Control $panel 'RestoreViewport').Current.IsEnabled } 'restore ready'
    if (![ViewportSmokeNative]::PostMessage($panel.Handle, 0x312, 2, 0x00520003)) { throw 'Cannot post restore message' }
    Assert-Restored
    'PASS: WM_HOTKEY toggle and restore handlers'

    Invoke-Button $panel 'ToggleViewport'
    Assert-Applied
    Invoke-Button $panel 'SettingsButton'
    Set-CheckBox $panel 'MinimizeToTray' $true
    Invoke-Button $panel 'SettingsBackButton'
    $null = [ViewportSmokeNative]::PostMessage($panel.Handle, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
    $null = Wait-Until { ![ViewportSmokeNative]::IsWindowVisible($panel.Handle) } 'window hidden to tray'
    if ($panel.Process.HasExited) { throw 'Panel exited instead of hiding to tray' }
    Assert-Applied
    if (![ViewportSmokeNative]::PostMessage($panel.Handle, 0x312, 2, 0x00520003)) { throw 'Cannot post restore while hidden' }
    Assert-Restored
    $second = Start-Process -FilePath "$scratch/app/PTViewScale.exe" -PassThru
    $null = $second.WaitForExit(5000)
    $null = Wait-Until { [ViewportSmokeNative]::IsWindowVisible($panel.Handle) } 'window restored from tray'
    'PASS: close hides to tray, hotkeys work in background, second launch re-shows'

    Invoke-Button $panel 'ToggleViewport'
    Assert-Applied
    Invoke-Button $panel 'SettingsButton'
    Set-CheckBox $panel 'MinimizeToTray' $false
    if (!$panel.Process.CloseMainWindow() -or !$panel.Process.WaitForExit(10000)) { throw 'Active panel did not close' }
    Assert-Restored
    'PASS: close restores when tray option unchecked'

    $panel = Start-Panel
    Invoke-Button $panel 'ToggleViewport'
    Assert-Applied
    $panel.Process.Kill()
    $panel.Process.WaitForExit()
    Assert-Restored
    'PASS: independent rollback after forced UI termination'

    # Verify custom hotkeys persist and load from settings.Fixture.json
    Set-Content -LiteralPath $fixtureSettings -Value '{"Width":2560,"Height":360,"MinimizeToTray":false,"StartWithWindows":false,"Language":"vi","ToggleHotkey":"Ctrl+Shift+Z","RestoreHotkey":"Ctrl+Shift+R"}'
    $panel = Start-Panel
    Invoke-Button $panel 'SettingsButton'
    Invoke-Button $panel 'SettingsNavHotkeys'
    $customToggle = Find-Control $panel 'EditToggleHotkey'
    $customRestore = Find-Control $panel 'EditRestoreHotkey'
    if ($customToggle.Current.Name -notlike 'Ctrl+Shift+Z*') { throw "Custom ToggleHotkey not loaded: $($customToggle.Current.Name)" }
    if ($customRestore.Current.Name -notlike 'Ctrl+Shift+R*') { throw "Custom RestoreHotkey not loaded: $($customRestore.Current.Name)" }
    if (![ViewportSmokeNative]::PostMessage($panel.Handle, 0x312, 1, 0x005A0006)) { throw 'Cannot post custom toggle message' }
    Assert-Applied
    if (![ViewportSmokeNative]::PostMessage($panel.Handle, 0x312, 2, 0x00520006)) { throw 'Cannot post custom restore message' }
    Assert-Restored
    if (!$panel.Process.CloseMainWindow() -or !$panel.Process.WaitForExit(5000)) { throw 'Custom hotkey panel did not close' }
    $panel = $null
    'PASS: custom ToggleHotkey/RestoreHotkey load from settings and handle WM_HOTKEY'

    # Verify --tray starts hidden when MinimizeToTray is enabled and second launch reveals it
    Set-Content -LiteralPath $fixtureSettings -Value '{"Width":2560,"Height":360,"MinimizeToTray":true,"StartWithWindows":false}'
    $trayProc = Start-Process -FilePath "$scratch/app/PTViewScale.exe" -ArgumentList '--tray' -PassThru
    try {
        Start-Sleep -Milliseconds 1200
        $trayProc.Refresh()
        if ($trayProc.HasExited) { throw '--tray launch exited unexpectedly' }
        if ($trayProc.MainWindowHandle -ne [IntPtr]::Zero -and [ViewportSmokeNative]::IsWindowVisible($trayProc.MainWindowHandle)) {
            throw '--tray launch should start hidden in tray'
        }
        $reveal = Start-Process -FilePath "$scratch/app/PTViewScale.exe" -PassThru
        $null = $reveal.WaitForExit(5000)
        $revealedHandle = Wait-Until {
            $trayProc.Refresh()
            if ($trayProc.MainWindowHandle -ne [IntPtr]::Zero -and [ViewportSmokeNative]::IsWindowVisible($trayProc.MainWindowHandle)) {
                $trayProc.MainWindowHandle
            }
        } 'window revealed from --tray launch'
        $panel = @{ Process = $trayProc; Handle = $revealedHandle; Element = [Windows.Automation.AutomationElement]::FromHandle($revealedHandle) }
        Invoke-Button $panel 'SettingsButton'
        Set-CheckBox $panel 'MinimizeToTray' $false
        if (!$panel.Process.CloseMainWindow() -or !$panel.Process.WaitForExit(5000)) { throw 'Revealed --tray panel did not close' }
        $panel = $null
        'PASS: --tray starts hidden in tray and second launch reveals window'
    } finally {
        if ($trayProc -and !$trayProc.HasExited) { $trayProc.Kill(); $null = $trayProc.WaitForExit(3000) }
    }
} finally {
    if ($conflict) { $null = [ViewportSmokeNative]::UnregisterHotKey([IntPtr]::Zero, 733) }
    if ($panel -and !$panel.Process.HasExited) {
        if (!$panel.Process.CloseMainWindow() -or !$panel.Process.WaitForExit(10000)) { $panel.Process.Kill() }
    }
    if ($fixture -and !$fixture.HasExited) { $fixture.Kill() }
}
