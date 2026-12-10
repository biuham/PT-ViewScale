param(
    [string]$Dotnet = 'dotnet',
    [string]$Version = '1.6.0'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$csproj = Join-Path $root 'src\PTViewScale\PTViewScale.csproj'
$releaseRoot = Join-Path $root '.scratch\release'
$packageName = "PTViewScale-v$Version-win-x64"
$releaseDir = Join-Path $releaseRoot $packageName
$zipPath = Join-Path $releaseRoot "$packageName.zip"
$fdPackageName = "PTViewScale-v$Version-win-x64-net10"
$fdReleaseDir = Join-Path $releaseRoot $fdPackageName
$fdZipPath = Join-Path $releaseRoot "$fdPackageName.zip"
$sumsPath = Join-Path $releaseRoot 'SHA256SUMS.txt'
$desktopDir = Join-Path $root '.scratch\PTViewScale-win-x64'

function Test-WatchdogExe([string]$ExePath, [int]$TimeoutMs = 20000, [int]$CleanupTimeoutMs = 3000) {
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

            $remainingRead = $TimeoutMs - [int]$sw.ElapsedMilliseconds
            if ($remainingRead -le 0 -or !$readTask.Wait($remainingRead)) {
                throw "Watchdog $arg timed out waiting for JSON reply (verification deadline ${TimeoutMs}ms exceeded)"
            }
            $line = $readTask.Result

            $remainingExit = $TimeoutMs - [int]$sw.ElapsedMilliseconds
            if ($remainingExit -le 0 -or !$proc.WaitForExit($remainingExit)) {
                throw "Watchdog $arg did not exit within verification deadline (${TimeoutMs}ms)"
            }

            $remainingErr = $TimeoutMs - [int]$sw.ElapsedMilliseconds
            if ($errTask.IsCompleted) {
                $errText = $errTask.Result
            }
            elseif ($remainingErr -gt 0 -and $errTask.Wait($remainingErr)) {
                $errText = $errTask.Result
            }
            else {
                throw "Watchdog $arg stderr stream did not complete within verification deadline (${TimeoutMs}ms)"
            }

            if ($proc.ExitCode -ne $case.ExpectedExit) {
                throw "Watchdog $arg exited with $($proc.ExitCode) (expected $($case.ExpectedExit), err='$errText')"
            }
            if ([string]::IsNullOrWhiteSpace($line)) {
                throw "Watchdog $arg produced no JSON reply (exit=$($proc.ExitCode), err='$errText')"
            }
            $parsed = $line | ConvertFrom-Json
            if ($null -eq $parsed.Active -or $parsed.Active -isnot [bool] -or $parsed.Active -ne $false) {
                throw "Watchdog $arg returned unexpected JSON (Active must be boolean false): $line (exit=$($proc.ExitCode))"
            }
        }
        finally {
            # Cleanup grace window is separate from verification deadline and scoped strictly to this test child.
            if ($null -ne $proc) {
                if (!$proc.HasExited) {
                    try {
                        $proc.Kill()
                        if (!$proc.WaitForExit($CleanupTimeoutMs)) {
                            Write-Warning "Cleanup warning: verification child for $arg (PID $($proc.Id)) did not exit within ${CleanupTimeoutMs}ms after Kill()."
                        }
                    }
                    catch {
                        Write-Warning "Cleanup warning: failed to terminate verification child for $arg (PID $($proc.Id)): $($_.Exception.Message)"
                    }
                }
                $proc.Dispose()
            }
        }
    }
}

function Copy-VerifiedDirectory(
    [string]$SourceDir,
    [string]$TargetDir,
    [string[]]$ExcludeRootNames = @('README.md', 'LICENSE')
) {
    $resolvedTarget = [System.IO.Path]::GetFullPath($TargetDir).TrimEnd('\')
    if (Test-Path -LiteralPath $resolvedTarget) {
        $targetPrefix = $resolvedTarget + '\'
        $running = Get-CimInstance Win32_Process -ErrorAction SilentlyContinue | Where-Object {
            $_.ExecutablePath -and $_.ExecutablePath.StartsWith($targetPrefix, [System.StringComparison]::OrdinalIgnoreCase)
        }
        if ($running) {
            $pids = ($running | ForEach-Object { "$($_.Name) (PID $($_.ProcessId))" }) -join ', '
            throw "Cannot safely replace '$resolvedTarget': active process(es) running from target directory: $pids. Close them first; existing build preserved."
        }
    }

    $parentDir = Split-Path -Parent $resolvedTarget
    New-Item -ItemType Directory -Path $parentDir -Force | Out-Null
    $stagingDir = "$resolvedTarget.staging.$PID"
    $backupDir = "$resolvedTarget.backup.$PID"
    $swappedToBackup = $false

    try {
        if (Test-Path -LiteralPath $stagingDir) {
            Remove-Item -LiteralPath $stagingDir -Recurse -Force
        }
        if (Test-Path -LiteralPath $backupDir) {
            Remove-Item -LiteralPath $backupDir -Recurse -Force
        }
        New-Item -ItemType Directory -Path $stagingDir -Force | Out-Null

        Get-ChildItem -LiteralPath $SourceDir -Force | Where-Object { $_.Name -notin $ExcludeRootNames } | ForEach-Object {
            Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $stagingDir $_.Name) -Recurse -Force
        }

        $srcFiles = @(Get-ChildItem -LiteralPath $SourceDir -Recurse -File | Where-Object {
            $rel = $_.FullName.Substring($SourceDir.Length).TrimStart('\')
            $rel -notin $ExcludeRootNames
        })
        $stgFiles = @(Get-ChildItem -LiteralPath $stagingDir -Recurse -File)
        if ($srcFiles.Count -ne $stgFiles.Count) {
            throw "Staging file-count mismatch: source=$($srcFiles.Count) vs staging=$($stgFiles.Count)"
        }
        foreach ($srcFile in $srcFiles) {
            $rel = $srcFile.FullName.Substring($SourceDir.Length).TrimStart('\')
            $stgFile = Join-Path $stagingDir $rel
            if (!(Test-Path -LiteralPath $stgFile)) {
                throw "Missing staged artifact file: $rel"
            }
            $srcHash = (Get-FileHash -LiteralPath $srcFile.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
            $stgHash = (Get-FileHash -LiteralPath $stgFile -Algorithm SHA256).Hash.ToLowerInvariant()
            if ($srcHash -ne $stgHash) {
                throw "Staging SHA-256 mismatch for '$rel': source=$srcHash vs staging=$stgHash"
            }
        }

        if (Test-Path -LiteralPath $resolvedTarget) {
            [System.IO.Directory]::Move($resolvedTarget, $backupDir)
            $swappedToBackup = $true
        }
        [System.IO.Directory]::Move($stagingDir, $resolvedTarget)
    }
    catch {
        if ($swappedToBackup -and !(Test-Path -LiteralPath $resolvedTarget) -and (Test-Path -LiteralPath $backupDir)) {
            try {
                [System.IO.Directory]::Move($backupDir, $resolvedTarget)
                $swappedToBackup = $false
            }
            catch {
                Write-Warning "Rollback warning: failed to restore '$backupDir' to '$resolvedTarget': $($_.Exception.Message)"
            }
        }
        elseif (!$swappedToBackup -and (Test-Path -LiteralPath $backupDir)) {
            try { Remove-Item -LiteralPath $backupDir -Recurse -Force } catch {
                Write-Warning "Cleanup warning: failed to remove unused backup '$backupDir': $($_.Exception.Message)"
            }
        }
        if (Test-Path -LiteralPath $stagingDir) {
            try { Remove-Item -LiteralPath $stagingDir -Recurse -Force } catch {
                Write-Warning "Cleanup warning: failed to remove staging '$stagingDir': $($_.Exception.Message)"
            }
        }
        throw
    }

    if ($swappedToBackup -and (Test-Path -LiteralPath $backupDir)) {
        try { Remove-Item -LiteralPath $backupDir -Recurse -Force } catch {
            Write-Warning "Cleanup warning: replacement succeeded, but failed to remove backup '$backupDir': $($_.Exception.Message)"
        }
    }
}

function Publish-Target([string]$OutDir, [bool]$SingleFile, [bool]$SelfContained = $true) {
    if (Test-Path -LiteralPath $OutDir) {
        Remove-Item -LiteralPath $OutDir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $OutDir -Force | Out-Null

    $args = @(
        'publish', $csproj,
        '-c', 'Release',
        '-r', 'win-x64',
        "-p:SelfContained=$($SelfContained.ToString().ToLowerInvariant())",
        "-p:Version=$Version",
        "-p:AssemblyVersion=$Version.0",
        "-p:FileVersion=$Version.0",
        '-p:PublishTrimmed=false',
        '-p:PublishAot=false',
        '-p:DebugType=none',
        '-p:DebugSymbols=false',
        '-o', $OutDir,
        '--nologo'
    )
    if ($SelfContained) {
        $args += @('-p:PublishReadyToRun=true')
    }
    if (!$SelfContained) {
        $args += @('-p:ValidateExecutableReferencesMatchSelfContained=false')
    }
    if ($SingleFile) {
        $args += @(
            '-p:PublishSingleFile=true',
            '-p:EnableCompressionInSingleFile=false'
        )
        if ($SelfContained) {
            $args += @('-p:IncludeNativeLibrariesForSelfExtract=true')
        }
    }
    else {
        $args += @('-p:PublishSingleFile=false')
    }

    & $Dotnet @args
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed (SelfContained=$SelfContained, SingleFile=$SingleFile, exit=$LASTEXITCODE)"
    }
    if ($SingleFile) {
        # The POC assembly is bundled; its separate launcher and runtime config are not part of the app.
        Get-ChildItem -LiteralPath $OutDir -File -Filter 'PTViewScale.POC.*' | Remove-Item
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

# Framework-dependent single-file package (~1-2 MB, requires .NET 10 Desktop Runtime)
Publish-Target -OutDir $fdReleaseDir -SingleFile $true -SelfContained $false
$fdExePath = Join-Path $fdReleaseDir 'PTViewScale.exe'
if (!(Test-Path -LiteralPath $fdExePath)) {
    throw "Missing $fdExePath after framework-dependent publish"
}
Test-WatchdogExe -ExePath $fdExePath

foreach ($doc in @('README.md', 'LICENSE')) {
    $srcDoc = Join-Path $root $doc
    if (Test-Path -LiteralPath $srcDoc) {
        Copy-Item -LiteralPath $srcDoc -Destination (Join-Path $releaseDir $doc) -Force
        Copy-Item -LiteralPath $srcDoc -Destination (Join-Path $fdReleaseDir $doc) -Force
    }
}

# Safely stage, verify full-tree SHA-256, and atomically swap into .scratch/PTViewScale-win-x64 with rollback on failure
Copy-VerifiedDirectory -SourceDir $releaseDir -TargetDir $desktopDir -ExcludeRootNames @('README.md', 'LICENSE')

if (Test-Path -LiteralPath $zipPath) {
    Remove-Item -LiteralPath $zipPath -Force
}
Compress-Archive -Path (Join-Path $releaseDir '*') -DestinationPath $zipPath -Force

if (Test-Path -LiteralPath $fdZipPath) {
    Remove-Item -LiteralPath $fdZipPath -Force
}
Compress-Archive -Path (Join-Path $fdReleaseDir '*') -DestinationPath $fdZipPath -Force

$zipHash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
$exeHash = (Get-FileHash -LiteralPath (Join-Path $releaseDir 'PTViewScale.exe') -Algorithm SHA256).Hash.ToLowerInvariant()
$fdZipHash = (Get-FileHash -LiteralPath $fdZipPath -Algorithm SHA256).Hash.ToLowerInvariant()
$fdExeHash = (Get-FileHash -LiteralPath $fdExePath -Algorithm SHA256).Hash.ToLowerInvariant()
$sumsContent = @(
    "$zipHash  $packageName.zip"
    "$exeHash  PTViewScale.exe"
    "$fdZipHash  $fdPackageName.zip"
    "$fdExeHash  $fdPackageName/PTViewScale.exe"
) -join "`n"
[System.IO.File]::WriteAllText($sumsPath, $sumsContent + "`n", [System.Text.UTF8Encoding]::new($false))

$zipSizeMb = [Math]::Round((Get-Item -LiteralPath $zipPath).Length / 1MB, 2)
$fdZipSizeMb = [Math]::Round((Get-Item -LiteralPath $fdZipPath).Length / 1MB, 2)
Write-Output "PASS: Release packaged ($mode) -> $zipPath ($zipSizeMb MB)"
Write-Output "PASS: Framework-dependent packaged -> $fdZipPath ($fdZipSizeMb MB)"
Write-Output "SHA256 ($packageName.zip): $zipHash"
Write-Output "SHA256 ($packageName/PTViewScale.exe): $exeHash"
Write-Output "SHA256 ($fdPackageName.zip): $fdZipHash"
Write-Output "SHA256 ($fdPackageName/PTViewScale.exe): $fdExeHash"
