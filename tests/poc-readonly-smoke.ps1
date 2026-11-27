<#
.SYNOPSIS
Phase 0 read-only smoke test for PTViewScale.POC CLI.

.DESCRIPTION
Verifies the read-only CLI contract for PTViewScale.POC:
  - info
  - list-monitors
  - list-modes [--device <GDI-source>]
  - list-windows
  - inspect-window --hwnd <decimal|0xhex>

Safety & Scope:
  - Strictly read-only: never changes display modes, window styles, or launches any game.
  - Never mocks runtime results and never hardcodes 2560x1440.
  - When no binary is available yet, runs PowerShell syntax parse verification only and
    reports runtime execution as UNTESTED.

.PARAMETER EntryPoint
Path to PTViewScale.POC.exe (apphost) or PTViewScale.POC.dll.
If omitted, only script parse verification runs and execution is reported as UNTESTED.

.PARAMETER DotnetPath
Path to the .NET 10+ dotnet host used when -EntryPoint points to a .dll. Defaults to 'dotnet'.

.PARAMETER TestHwnd
Optional existing non-game HWND (decimal or 0x...) for inspect-window checks.
If omitted during live execution, the script spawns a temporary harmless WinForms window
and closes it cleanly afterward.

.PARAMETER ParseOnly
Runs PowerShell AST parse verification only without executing any binary.

.EXAMPLE
# Parse-only check before Terra builds the POC binary:
powershell -NoProfile -File .\tests\poc-readonly-smoke.ps1 -ParseOnly

.EXAMPLE
# Run against compiled apphost executable:
powershell -NoProfile -File .\tests\poc-readonly-smoke.ps1 -EntryPoint C:\path\to\PTViewScale.POC.exe

.EXAMPLE
# Run against framework-dependent DLL:
powershell -NoProfile -File .\tests\poc-readonly-smoke.ps1 -EntryPoint C:\path\to\PTViewScale.POC.dll -DotnetPath dotnet
#>
[CmdletBinding()]
param(
    [string]$EntryPoint,
    [string]$DotnetPath = 'dotnet',
    [string]$TestHwnd,
    [switch]$ParseOnly
)

$ErrorActionPreference = 'Stop'

function Assert-True {
    param(
        [bool]$Condition,
        [string]$Message
    )
    if (-not $Condition) {
        throw "ASSERTION FAILED: $Message"
    }
}

# 1. Always verify PowerShell syntax parse first.
$tokens = $null
$parseErrors = $null
[void][System.Management.Automation.Language.Parser]::ParseFile($PSCommandPath, [ref]$tokens, [ref]$parseErrors)
Assert-True ($parseErrors.Count -eq 0) "PowerShell parse failed for $PSCommandPath ($($parseErrors.Count) error(s))."

if ($ParseOnly -or [string]::IsNullOrWhiteSpace($EntryPoint)) {
    Write-Host "PASS (parse): $PSCommandPath parsed with 0 errors."
    Write-Host "UNTESTED (execution): No -EntryPoint binary executed."
    exit 0
}

Assert-True (Test-Path -LiteralPath $EntryPoint -PathType Leaf) "EntryPoint not found: $EntryPoint"
$resolvedEntry = (Resolve-Path -LiteralPath $EntryPoint).Path
$isDll = $resolvedEntry.EndsWith('.dll', [System.StringComparison]::OrdinalIgnoreCase)

function Invoke-PocCli {
    param(
        [string[]]$CliArgs,
        [int]$TimeoutMs = 15000
    )

    $psi = New-Object System.Diagnostics.ProcessStartInfo
    if ($isDll) {
        $psi.FileName = $DotnetPath
        $allArgs = @($resolvedEntry) + $CliArgs
    } else {
        $psi.FileName = $resolvedEntry
        $allArgs = $CliArgs
    }

    # Quote arguments safely for ProcessStartInfo.Arguments (PS 5.1 compatible).
    $quoted = foreach ($a in $allArgs) {
        if ($a -eq '' -or $a -match '[\s"]') {
            '"' + ($a -replace '"', '\"') + '"'
        } else {
            $a
        }
    }
    $psi.Arguments = ($quoted -join ' ')
    $psi.UseShellExecute = $false
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.CreateNoWindow = $true

    $proc = New-Object System.Diagnostics.Process
    $proc.StartInfo = $psi
    try {
        if (-not $proc.Start()) {
            throw "Failed to start POC CLI process: $($psi.FileName) $($psi.Arguments)"
        }

        $stdoutTask = $proc.StandardOutput.ReadToEndAsync()
        $stderrTask = $proc.StandardError.ReadToEndAsync()

        if (-not $proc.WaitForExit($TimeoutMs)) {
            try {
                $proc.Kill()
                [void]$proc.WaitForExit(3000)
            } catch {}
            throw "POC CLI timed out after ${TimeoutMs}ms: $($psi.FileName) $($psi.Arguments)"
        }
        $proc.WaitForExit()

        return [pscustomobject]@{
            ExitCode = $proc.ExitCode
            StdOut   = $stdoutTask.Result
            StdErr   = $stderrTask.Result
            Command  = ($CliArgs -join ' ')
        }
    } finally {
        if ($null -ne $proc) {
            $proc.Dispose()
        }
    }
}

function Assert-JsonObjectSuccess {
    param([pscustomobject]$Result)
    Assert-True ($Result.ExitCode -eq 0) "Expected exit 0 for '$($Result.Command)', got $($Result.ExitCode). StdErr: $($Result.StdErr)"
    Assert-True ([string]::IsNullOrWhiteSpace($Result.StdErr)) "Expected empty stderr on success for '$($Result.Command)', got: $($Result.StdErr)"
    $trimmed = $Result.StdOut.Trim()
    Assert-True ($trimmed.StartsWith('{') -and $trimmed.EndsWith('}')) "Expected single JSON object on stdout for '$($Result.Command)'. Got: $trimmed"
    $parsed = $trimmed | ConvertFrom-Json
    Assert-True ($null -ne $parsed) "Parsed JSON object was null for '$($Result.Command)'."
    return $parsed
}

function Assert-JsonArraySuccess {
    param([pscustomobject]$Result)
    Assert-True ($Result.ExitCode -eq 0) "Expected exit 0 for '$($Result.Command)', got $($Result.ExitCode). StdErr: $($Result.StdErr)"
    Assert-True ([string]::IsNullOrWhiteSpace($Result.StdErr)) "Expected empty stderr on success for '$($Result.Command)', got: $($Result.StdErr)"
    $trimmed = $Result.StdOut.Trim()
    Assert-True ($trimmed.StartsWith('[') -and $trimmed.EndsWith(']')) "Expected single JSON array on stdout for '$($Result.Command)'. Got: $trimmed"
    $parsed = $trimmed | ConvertFrom-Json
    if ($null -eq $parsed) {
        return ,@()
    }
    return ,@($parsed)
}

function Assert-CliFailure {
    param([string[]]$CliArgs)
    $res = Invoke-PocCli -CliArgs $CliArgs
    Assert-True ($res.ExitCode -ne 0) "Expected non-zero exit code for invalid invocation '$($res.Command)', got 0. StdOut: $($res.StdOut)"
    Assert-True (-not [string]::IsNullOrWhiteSpace($res.StdErr)) "Expected diagnostic message on stderr for '$($res.Command)'."
    $outTrim = $res.StdOut.Trim()
    if (-not [string]::IsNullOrWhiteSpace($outTrim)) {
        $parsedOut = $null
        $isJson = $false
        if (($outTrim.StartsWith('{') -and $outTrim.EndsWith('}')) -or ($outTrim.StartsWith('[') -and $outTrim.EndsWith(']'))) {
            try {
                $parsedOut = $outTrim | ConvertFrom-Json
                $isJson = ($null -ne $parsedOut) -or ($outTrim -match '^\[\s*\]$')
            } catch {
                $isJson = $false
            }
        }
        Assert-True (-not $isJson) "Failure invocation '$($res.Command)' must not emit success JSON on stdout. Got: $outTrim"
    }
}

function ConvertTo-CanonicalNode {
    param($Value)
    if ($null -eq $Value) { return $null }
    if ($Value -is [System.Management.Automation.PSCustomObject]) {
        $ordered = [ordered]@{}
        $names = @($Value.PSObject.Properties | ForEach-Object { $_.Name } | Sort-Object)
        foreach ($name in $names) {
            $ordered[$name] = ConvertTo-CanonicalNode $Value.$name
        }
        return $ordered
    }
    if ($Value -is [System.Collections.IEnumerable] -and -not ($Value -is [string])) {
        $items = @()
        foreach ($item in $Value) {
            $items += ,(ConvertTo-CanonicalNode $item)
        }
        return ,$items
    }
    return $Value
}

# 2. Read-only success checks (no hardcoded 2560x1440).
$infoObj = Assert-JsonObjectSuccess (Invoke-PocCli -CliArgs @('info'))
Assert-True (@($infoObj.PSObject.Properties).Count -gt 0) "'info' returned an empty JSON object."

$monitors = Assert-JsonArraySuccess (Invoke-PocCli -CliArgs @('list-monitors'))
Assert-True ($monitors.Count -ge 1) "'list-monitors' returned 0 monitors."
foreach ($m in $monitors) {
    Assert-True (-not [string]::IsNullOrWhiteSpace([string]$m.device)) "Monitor entry missing non-empty 'device' field."
}
$firstDevice = [string]$monitors[0].device

$allModes = Assert-JsonArraySuccess (Invoke-PocCli -CliArgs @('list-modes'))
Assert-True ($allModes.Count -ge 1) "'list-modes' (all active sources) returned 0 modes."

$deviceModes = Assert-JsonArraySuccess (Invoke-PocCli -CliArgs @('list-modes', '--device', $firstDevice))
Assert-True ($deviceModes.Count -ge 1) "'list-modes --device $firstDevice' returned 0 modes."

# list-windows must succeed as a JSON array; do not require any specific window to exist.
[void](Assert-JsonArraySuccess (Invoke-PocCli -CliArgs @('list-windows')))

# 3. inspect-window success checks on a controlled non-game HWND (decimal and 0x hex).
$spawnedProc = $null
$selfSpawned = $false
$procStarted = $false
$closedHwndForNegativeTest = $null
try {
    if (-not [string]::IsNullOrWhiteSpace($TestHwnd)) {
        $trimmedHwnd = $TestHwnd.Trim()
        $targetDec = [int64]0
        if ($trimmedHwnd.StartsWith('0x', [System.StringComparison]::OrdinalIgnoreCase)) {
            $targetDec = [Convert]::ToInt64($trimmedHwnd.Substring(2), 16)
        } else {
            Assert-True ([int64]::TryParse($trimmedHwnd, [ref]$targetDec)) "Invalid -TestHwnd value: $TestHwnd"
        }
        Assert-True ($targetDec -gt 0) "-TestHwnd must be a positive handle: $TestHwnd"
    } else {
        $childScript = @'
Add-Type -AssemblyName System.Windows.Forms
$f = New-Object System.Windows.Forms.Form
$f.Text = 'PTViewScale-Smoke-Target'
$f.Width = 320
$f.Height = 240
$f.ShowInTaskbar = $true
$f.StartPosition = 'Manual'
$f.Location = New-Object System.Drawing.Point(40, 40)
$f.Add_Shown({ [Console]::Out.WriteLine($f.Handle.ToInt64()); [Console]::Out.Flush() })
[System.Windows.Forms.Application]::Run($f)
'@
        $encoded = [Convert]::ToBase64String([System.Text.Encoding]::Unicode.GetBytes($childScript))
        $cPsi = New-Object System.Diagnostics.ProcessStartInfo
        $cPsi.FileName = 'powershell.exe'
        $cPsi.Arguments = "-NoProfile -STA -EncodedCommand $encoded"
        $cPsi.UseShellExecute = $false
        $cPsi.RedirectStandardOutput = $true
        $cPsi.RedirectStandardError = $true
        $cPsi.CreateNoWindow = $true

        $selfSpawned = $true
        $spawnedProc = New-Object System.Diagnostics.Process
        $spawnedProc.StartInfo = $cPsi
        if (-not $spawnedProc.Start()) {
            throw "Failed to start controlled WinForms target process."
        }
        $procStarted = $true

        $stderrTask = $spawnedProc.StandardError.ReadToEndAsync()
        $readTask = $spawnedProc.StandardOutput.ReadLineAsync()
        if (-not $readTask.Wait(10000)) {
            $errText = if ($stderrTask.IsCompleted) { $stderrTask.Result } else { '' }
            throw "Timed out waiting for controlled WinForms HWND after 10000ms. StdErr: $errText"
        }

        $hwndLine = $readTask.Result
        if ([string]::IsNullOrWhiteSpace($hwndLine)) {
            $errText = if ($stderrTask.Wait(1000)) { $stderrTask.Result } else { '' }
            throw "Controlled WinForms process exited without printing HWND. StdErr: $errText"
        }
        $parsedHwnd = [int64]0
        Assert-True ([int64]::TryParse($hwndLine.Trim(), [ref]$parsedHwnd) -and $parsedHwnd -gt 0) "Controlled WinForms process printed invalid HWND: '$hwndLine'"
        $targetDec = $parsedHwnd
        $closedHwndForNegativeTest = $targetDec
    }

    $targetHex = '0x' + $targetDec.ToString('X')
    $inspDec = Assert-JsonObjectSuccess (Invoke-PocCli -CliArgs @('inspect-window', '--hwnd', "$targetDec"))
    Assert-True (@($inspDec.PSObject.Properties).Count -gt 0) "'inspect-window' (decimal) returned an empty JSON object."

    $inspHex = Assert-JsonObjectSuccess (Invoke-PocCli -CliArgs @('inspect-window', '--hwnd', $targetHex))
    Assert-True (@($inspHex.PSObject.Properties).Count -gt 0) "'inspect-window' (hex) returned an empty JSON object."

    $canonDec = (ConvertTo-CanonicalNode $inspDec) | ConvertTo-Json -Depth 10 -Compress
    $canonHex = (ConvertTo-CanonicalNode $inspHex) | ConvertTo-Json -Depth 10 -Compress
    Assert-True ($canonDec -eq $canonHex) "Decimal ($targetDec) and hex ($targetHex) inspect-window outputs differed. Dec: $canonDec | Hex: $canonHex"
} finally {
    if ($selfSpawned -and $null -ne $spawnedProc) {
        try {
            if ($procStarted -and -not $spawnedProc.HasExited) {
                [void]$spawnedProc.CloseMainWindow()
                if (-not $spawnedProc.WaitForExit(1500)) {
                    $spawnedProc.Kill()
                    [void]$spawnedProc.WaitForExit(3000)
                }
            }
        } catch {
        } finally {
            $spawnedProc.Dispose()
        }
    }
}

# 4. Invalid input / invalid HWND failure checks.
Assert-CliFailure @('unknown-command')
Assert-CliFailure @('info', '--unexpected')
Assert-CliFailure @('list-modes', '--device')
Assert-CliFailure @('list-modes', '--device', '\\.\DISPLAY_NONEXISTENT_999')
Assert-CliFailure @('inspect-window')
Assert-CliFailure @('inspect-window', '--hwnd')
Assert-CliFailure @('inspect-window', '--hwnd', '0')
Assert-CliFailure @('inspect-window', '--hwnd', 'not-a-handle')

if ($null -ne $closedHwndForNegativeTest) {
    Assert-CliFailure @('inspect-window', '--hwnd', "$closedHwndForNegativeTest")
} else {
    Assert-CliFailure @('inspect-window', '--hwnd', '0x7FFFFFFE')
}

Write-Host "PASS: Read-only CLI smoke checks succeeded for $resolvedEntry (monitors=$($monitors.Count), modes=$($allModes.Count))."
