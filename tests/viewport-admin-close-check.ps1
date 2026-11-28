param(
    [string]$Dotnet = 'dotnet'
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

function Assert-Contains($path, $pattern, $message) {
    $content = Get-Content -LiteralPath $path -Raw -Encoding UTF8
    if ($content -notmatch $pattern) {
        throw "FAIL: $message ($path)"
    }
}

$viewportSession = Join-Path $repoRoot 'src\PTViewScale\ViewportSession.cs'
$scanner = Join-Path $repoRoot 'src\PTViewScale\CustomWindowScanner.cs'
$mainWindow = Join-Path $repoRoot 'src\PTViewScale\MainWindow.xaml.cs'

# 1. TryRestore must compare current snapshot against baseline before calling RestoreWindowWithFallback
Assert-Contains $viewportSession 'beforeDifferences\.Count\s*==\s*0[\s\S]{0,120}dirty\s*=\s*false;\s*return\s*null;' `
    'ViewportSession.TryRestore must clear dirty and return null when window is already untouched/baseline'

# 2. CustomWindowScanner exposes IsCurrentProcessElevated
Assert-Contains $scanner 'public\s+static\s+bool\s+IsCurrentProcessElevated\(\)' `
    'CustomWindowScanner must expose IsCurrentProcessElevated()'

# 3. ChangeViewport fast-fails on elevated custom window when PT ViewScale is not elevated
Assert-Contains $mainWindow 'selectedWin\.Window\.IsElevated\s*&&\s*!CustomWindowScanner\.IsCurrentProcessElevated\(\)' `
    'MainWindow.ChangeViewport must fast-fail when custom target is elevated and PT ViewScale is not elevated'

# 4. TryFinishCloseAfterRestore offers force-exit confirmation so closing is never trapped
Assert-Contains $mainWindow 'void\s+TryFinishCloseAfterRestore[\s\S]{0,1200}ObsidianConfirmDialog\.ConfirmAction[\s\S]{0,800}allowClose\s*=\s*true;\s*Close\(\);' `
    'MainWindow.TryFinishCloseAfterRestore must offer exit-anyway confirmation on restore failure'

# 5. Runtime check: ViewportSession child exits cleanly (Active=false, exitCode=0) on missing window
$exe = Join-Path $repoRoot 'src\PTViewScale\bin\Release\net10.0-windows\PTViewScale.exe'
if (-not (Test-Path -LiteralPath $exe)) {
    & $Dotnet build (Join-Path $repoRoot 'src\PTViewScale\PTViewScale.csproj') -c Release --nologo | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "FAIL: Release build failed ($LASTEXITCODE)" }
}

$psi = [System.Diagnostics.ProcessStartInfo]::new($exe, '--viewport-watchdog __ptviewscale_nonexistent_test__')
$psi.UseShellExecute = $false
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$psi.CreateNoWindow = $true
$proc = [System.Diagnostics.Process]::Start($psi)
try {
    $cmd = '{"Action":"apply","Width":1920,"Height":800,"TargetProcess":"__ptviewscale_nonexistent_test__","PreferredHwnd":0}'
    $proc.StandardInput.WriteLine($cmd)
    $proc.StandardInput.Flush()
    $line = $proc.StandardOutput.ReadLine()
    $proc.StandardInput.Close()
    if (-not $proc.WaitForExit(5000)) {
        $proc.Kill()
        throw 'FAIL: ViewportSession child hung instead of exiting after failed apply'
    }
    if ($proc.ExitCode -ne 0) {
        throw "FAIL: ViewportSession exited with $($proc.ExitCode)"
    }
    $reply = $line | ConvertFrom-Json
    if ($reply.Active -ne $false -or [string]::IsNullOrWhiteSpace($reply.Error)) {
        throw "FAIL: Unexpected reply from failed apply: $line"
    }
} finally {
    if ($proc -and -not $proc.HasExited) { $proc.Kill() }
}

Write-Host 'PASS: admin elevation guard, untouched-baseline restore check, close escape hatch, and clean child exit'
