param(
    [string]$Dotnet = 'dotnet',
    [string]$Version = '1.0.0'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$csproj = Join-Path $root 'src\PTViewScale\PTViewScale.csproj'
$releaseRoot = Join-Path $root '.scratch\release'
$packageName = "PTViewScale-v$Version-win-x64"
$releaseDir = Join-Path $releaseRoot $packageName
$zipPath = Join-Path $releaseRoot "$packageName.zip"
$sumsPath = Join-Path $releaseRoot 'SHA256SUMS.txt'
$desktopDir = Join-Path $root '.scratch\PTViewScale-win-x64'

function Test-WatchdogExe([string]$ExePath) {
    $cases = @(
        @{ Arg = '--viewport-watchdog'; Cmd = 'apply 100 100' },
        @{ Arg = '--display-watchdog'; Cmd = 'apply 0 0 0' }
    )
    foreach ($case in $cases) {
        $arg = $case.Arg
        $psi = [System.Diagnostics.ProcessStartInfo]::new($ExePath, $arg)
        $psi.UseShellExecute = $false
        $psi.RedirectStandardInput = $true
        $psi.RedirectStandardOutput = $true
        $psi.RedirectStandardError = $true
        $psi.CreateNoWindow = $true
        $proc = [System.Diagnostics.Process]::Start($psi)
        try {
            $proc.StandardInput.WriteLine($case.Cmd)
            $proc.StandardInput.Flush()
            $line = $proc.StandardOutput.ReadLine()
            if (!$proc.WaitForExit(5000)) {
                $proc.Kill()
                throw "Watchdog $arg timed out"
            }
            if ([string]::IsNullOrWhiteSpace($line)) {
                $err = $proc.StandardError.ReadToEnd()
                throw "Watchdog $arg produced no JSON reply (exit=$($proc.ExitCode), err='$err')"
            }
            $parsed = $line | ConvertFrom-Json
            if ($null -eq $parsed.Active -or $parsed.Active -ne $false) {
                throw "Watchdog $arg returned unexpected JSON: $line"
            }
        }
        finally {
            $proc.Dispose()
        }
    }
}

function Publish-Target([string]$OutDir, [bool]$SingleFile) {
    if (Test-Path -LiteralPath $OutDir) {
        Remove-Item -LiteralPath $OutDir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $OutDir -Force | Out-Null

    $args = @(
        'publish', $csproj,
        '-c', 'Release',
        '-r', 'win-x64',
        '--self-contained', 'true',
        "-p:Version=$Version",
        "-p:AssemblyVersion=$Version.0",
        "-p:FileVersion=$Version.0",
        '-p:DebugType=none',
        '-p:DebugSymbols=false',
        '-o', $OutDir,
        '--nologo'
    )
    if ($SingleFile) {
        $args += @('-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true')
    }
    else {
        $args += @('-p:PublishSingleFile=false')
    }

    & $Dotnet @args
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed (SingleFile=$SingleFile, exit=$LASTEXITCODE)"
    }
}

New-Item -ItemType Directory -Path $releaseRoot -Force | Out-Null

$mode = 'single-file'
try {
    Publish-Target -OutDir $releaseDir -SingleFile $true
    $exePath = Join-Path $releaseDir 'PTViewScale.exe'
    if (!(Test-Path -LiteralPath $exePath)) {
        throw "Missing $exePath after single-file publish"
    }
    Test-WatchdogExe -ExePath $exePath
}
catch {
    Write-Warning "Single-file publish/verification failed ($($_.Exception.Message)); falling back to portable self-contained folder."
    $mode = 'portable-folder'
    Publish-Target -OutDir $releaseDir -SingleFile $false
    $exePath = Join-Path $releaseDir 'PTViewScale.exe'
    Test-WatchdogExe -ExePath $exePath
}

foreach ($doc in @('README.md', 'LICENSE', 'THIRD-PARTY.md')) {
    $srcDoc = Join-Path $root $doc
    if (Test-Path -LiteralPath $srcDoc) {
        Copy-Item -LiteralPath $srcDoc -Destination (Join-Path $releaseDir $doc) -Force
    }
}

# Keep .scratch/PTViewScale-win-x64 updated for the owner's Desktop shortcut
Publish-Target -OutDir $desktopDir -SingleFile ($mode -eq 'single-file')
Test-WatchdogExe -ExePath (Join-Path $desktopDir 'PTViewScale.exe')

if (Test-Path -LiteralPath $zipPath) {
    Remove-Item -LiteralPath $zipPath -Force
}
Compress-Archive -Path (Join-Path $releaseDir '*') -DestinationPath $zipPath -Force

$zipHash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
$exeHash = (Get-FileHash -LiteralPath (Join-Path $releaseDir 'PTViewScale.exe') -Algorithm SHA256).Hash.ToLowerInvariant()
$sumsContent = @(
    "$zipHash  $packageName.zip"
    "$exeHash  $packageName/PTViewScale.exe"
) -join "`n"
[System.IO.File]::WriteAllText($sumsPath, $sumsContent + "`n", [System.Text.UTF8Encoding]::new($false))

$zipSizeMb = [Math]::Round((Get-Item -LiteralPath $zipPath).Length / 1MB, 2)
Write-Output "PASS: Release packaged ($mode) -> $zipPath ($zipSizeMb MB)"
Write-Output "SHA256 ($packageName.zip): $zipHash"
Write-Output "SHA256 ($packageName/PTViewScale.exe): $exeHash"
