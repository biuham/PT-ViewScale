param(
    [string]$Dotnet = 'dotnet',
    [string]$Version = '1.1.0'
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

function Test-WatchdogExe([string]$ExePath, [int]$TimeoutMs = 5000) {
    $cases = @(
        @{ Arg = '--viewport-watchdog'; Cmd = 'apply 100 100 __ptv_release_verify__'; ExpectedExit = 0 },
        @{ Arg = '--display-watchdog'; Cmd = 'apply 0 0 0'; ExpectedExit = 1 }
    )
    foreach ($case in $cases) {
        $arg = $case.Arg
        $psi = [System.Diagnostics.ProcessStartInfo]::new($ExePath, $arg)
        $psi.UseShellExecute = $false
        $psi.RedirectStandardInput = $true
        $psi.RedirectStandardOutput = $true
        $psi.RedirectStandardError = $true
        $psi.CreateNoWindow = $true
        $sw = [System.Diagnostics.Stopwatch]::StartNew()
        $proc = [System.Diagnostics.Process]::Start($psi)
        try {
            $errTask = $proc.StandardError.ReadToEndAsync()
            $proc.StandardInput.WriteLine($case.Cmd)
            $proc.StandardInput.Flush()
            $readTask = $proc.StandardOutput.ReadLineAsync()

            $remainingRead = [Math]::Max(1, $TimeoutMs - [int]$sw.ElapsedMilliseconds)
            if (!$readTask.Wait($remainingRead)) {
                throw "Watchdog $arg timed out waiting for JSON reply after ${TimeoutMs}ms"
            }
            $line = $readTask.Result

            $remainingExit = [Math]::Max(1, $TimeoutMs - [int]$sw.ElapsedMilliseconds)
            if (!$proc.WaitForExit($remainingExit)) {
                throw "Watchdog $arg did not exit within ${TimeoutMs}ms total deadline"
            }
            $remainingErr = [Math]::Max(1, $TimeoutMs - [int]$sw.ElapsedMilliseconds)
            $errText = if ($errTask.Wait($remainingErr)) { $errTask.Result } else { '' }

            if ($proc.ExitCode -ne $case.ExpectedExit) {
                throw "Watchdog $arg exited with $($proc.ExitCode) (expected $($case.ExpectedExit), err='$errText')"
            }
            if ([string]::IsNullOrWhiteSpace($line)) {
                throw "Watchdog $arg produced no JSON reply (exit=$($proc.ExitCode), err='$errText')"
            }
            $parsed = $line | ConvertFrom-Json
            if ($null -eq $parsed.Active -or $parsed.Active -ne $false) {
                throw "Watchdog $arg returned unexpected JSON: $line (exit=$($proc.ExitCode))"
            }
        }
        finally {
            # Clean up only this spawned verification child process; never touch user watchdogs.
            if (!$proc.HasExited) {
                try { $proc.Kill(); $null = $proc.WaitForExit(2000) } catch {}
            }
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
        $args += @(
            '-p:PublishSingleFile=true',
            '-p:IncludeNativeLibrariesForSelfExtract=true',
            '-p:EnableCompressionInSingleFile=false'
        )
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

foreach ($doc in @('README.md', 'LICENSE')) {
    $srcDoc = Join-Path $root $doc
    if (Test-Path -LiteralPath $srcDoc) {
        Copy-Item -LiteralPath $srcDoc -Destination (Join-Path $releaseDir $doc) -Force
    }
}

# Copy the exact verified release payload to .scratch/PTViewScale-win-x64 and verify SHA-256 of every file (single-file & portable-folder)
if (Test-Path -LiteralPath $desktopDir) {
    Remove-Item -LiteralPath $desktopDir -Recurse -Force
}
New-Item -ItemType Directory -Path $desktopDir -Force | Out-Null
Get-ChildItem -LiteralPath $releaseDir -Force | Where-Object { $_.Name -notin @('README.md', 'LICENSE') } | ForEach-Object {
    Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $desktopDir $_.Name) -Recurse -Force
}
$srcFiles = Get-ChildItem -LiteralPath $releaseDir -Recurse -File | Where-Object {
    $rel = $_.FullName.Substring($releaseDir.Length).TrimStart('\')
    $rel -notin @('README.md', 'LICENSE')
}
$dstFiles = Get-ChildItem -LiteralPath $desktopDir -Recurse -File
if ($srcFiles.Count -ne $dstFiles.Count) {
    throw "Artifact file-count mismatch between releaseDir ($($srcFiles.Count)) and desktopDir ($($dstFiles.Count))"
}
foreach ($srcFile in $srcFiles) {
    $rel = $srcFile.FullName.Substring($releaseDir.Length).TrimStart('\')
    $dstFile = Join-Path $desktopDir $rel
    if (!(Test-Path -LiteralPath $dstFile)) {
        throw "Missing copied artifact file in desktopDir: $rel"
    }
    $srcHash = (Get-FileHash -LiteralPath $srcFile.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    $dstHash = (Get-FileHash -LiteralPath $dstFile -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($srcHash -ne $dstHash) {
        throw "Artifact integrity mismatch for '$rel': releaseDir=$srcHash vs desktopDir=$dstHash"
    }
}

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
