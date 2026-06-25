param()

$ErrorActionPreference = "Stop"

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Resolve-Path (Join-Path $scriptRoot "..")
$localDir = Join-Path $repoRoot ".local"
$logDir = Join-Path $localDir "sqlite-logs"
$pidDir = Join-Path $localDir "sqlite-pids"

function Stop-TrackedProcesses {
    if (-not (Test-Path $pidDir)) {
        return
    }

    $pidFiles = Get-ChildItem -Path $pidDir -Filter "*.pid" -ErrorAction SilentlyContinue
    foreach ($pidFile in $pidFiles) {
        $processId = (Get-Content $pidFile.FullName -Raw).Trim()
        if (-not $processId) {
            Remove-Item $pidFile.FullName -Force -ErrorAction SilentlyContinue
            continue
        }

        $process = Get-Process -Id $processId -ErrorAction SilentlyContinue
        if ($process) {
            Write-Host "Stopping $($pidFile.BaseName) (PID $processId)"
            Stop-Process -Id $processId -Force -ErrorAction SilentlyContinue
        }

        Remove-Item $pidFile.FullName -Force -ErrorAction SilentlyContinue
    }
}

function Stop-UntrackedLocalProcesses {
    $repoPath = [string](Resolve-Path $repoRoot)
    $knownProcessPatterns = @(
        "services\Platform.Api",
        "services/Platform.Api",
        "Platform.Api.dll",
        "services\Procurement.Api",
        "services/Procurement.Api",
        "Procurement.Api.dll",
        "services\DocumentTracking.Api",
        "services/DocumentTracking.Api",
        "DocumentTracking.Api.dll",
        "apps\platform-shell",
        "apps/platform-shell",
        "miniapps\procurement-web",
        "miniapps/procurement-web",
        "miniapps\document-tracking-web",
        "miniapps/document-tracking-web"
    )

    $allowedProcessNames = @(
        "dotnet.exe",
        "node.exe",
        "npm.cmd",
        "npm.exe",
        "powershell.exe",
        "pwsh.exe"
    )

    $knownProcesses = Get-CimInstance Win32_Process |
        Where-Object {
            $commandLine = $_.CommandLine
            $_.ProcessId -ne $PID `
                -and $allowedProcessNames.Contains($_.Name) `
                -and $commandLine `
                -and (
                    (
                        $commandLine.Contains($repoPath) `
                        -and ($knownProcessPatterns | Where-Object { $commandLine.Contains($_) } | Select-Object -First 1)
                    ) `
                    -or ($commandLine.Contains("Platform.Api.dll") `
                        -or $commandLine.Contains("Procurement.Api.dll") `
                        -or $commandLine.Contains("DocumentTracking.Api.dll"))
                )
        }

    foreach ($knownProcess in $knownProcesses) {
        Write-Host "Stopping local SQLite dev process $($knownProcess.Name) (PID $($knownProcess.ProcessId))"
        Stop-Process -Id $knownProcess.ProcessId -Force -ErrorAction SilentlyContinue
    }
}

Stop-TrackedProcesses
Stop-UntrackedLocalProcesses

Write-Host "Local SQLite services and web apps stopped."
Write-Host "Logs remain in: $logDir"
