param(
    [switch]$SkipDocker,
    [switch]$SkipDockerRestart,
    [switch]$SkipRestore,
    [switch]$SkipBuild,
    [switch]$SkipMigrations,
    [switch]$SkipMigrationScaffold,
    [switch]$NoRestart,
    [switch]$OpenBrowser,
    [switch]$Stop,
    [switch]$StopInfrastructure
)

$ErrorActionPreference = "Stop"

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Resolve-Path (Join-Path $scriptRoot "..")
$localDir = Join-Path $repoRoot ".local"
$logDir = Join-Path $localDir "logs"
$pidDir = Join-Path $localDir "pids"
$composeFile = Join-Path $repoRoot "deploy/docker-compose.yml"
$envFile = Join-Path $repoRoot ".env"
$dotnetEfVersion = "10.0.6"
$toolsDir = Join-Path $localDir "tools"

New-Item -ItemType Directory -Force -Path $logDir, $pidDir, $toolsDir | Out-Null

function Assert-Command {
    param([string]$Name)

    if (-not (Get-Command $Name -ErrorAction SilentlyContinue)) {
        throw "Required command '$Name' was not found on PATH."
    }
}

function Get-ProcessShell {
    $pwsh = Get-Command pwsh -ErrorAction SilentlyContinue
    if ($pwsh) {
        return $pwsh.Source
    }

    return (Get-Command powershell -ErrorAction Stop).Source
}

function Test-HttpEndpoint {
    param([string]$Url)

    try {
        $response = Invoke-WebRequest -UseBasicParsing -Uri $Url -TimeoutSec 2
        return [int]$response.StatusCode -ge 200 -and [int]$response.StatusCode -lt 500
    }
    catch {
        return $false
    }
}

function Wait-HttpEndpoint {
    param(
        [string]$Name,
        [string]$Url,
        [int]$TimeoutSeconds = 120
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if (Test-HttpEndpoint $Url) {
            Write-Host "Ready: $Name ($Url)"
            return
        }

        Start-Sleep -Seconds 2
    }

    throw "Timed out waiting for $Name at $Url."
}

function Wait-ContainerReady {
    param(
        [string]$Name,
        [int]$TimeoutSeconds = 180
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        $status = docker inspect --format '{{if .State.Health}}{{.State.Health.Status}}{{else}}{{.State.Status}}{{end}}' $Name 2>$null
        if ($LASTEXITCODE -eq 0 -and ($status -eq "healthy" -or $status -eq "running")) {
            Write-Host "Ready: $Name ($status)"
            return
        }

        Start-Sleep -Seconds 3
    }

    throw "Timed out waiting for Docker container '$Name'."
}

function Invoke-CheckedCommand {
    param(
        [string]$Name,
        [string]$FilePath,
        [string[]]$Arguments,
        [string]$WorkingDirectory = $repoRoot
    )

    Write-Host $Name
    Push-Location $WorkingDirectory
    try {
        & $FilePath @Arguments
        if ($LASTEXITCODE -ne 0) {
            throw "Command failed ($LASTEXITCODE): $FilePath $($Arguments -join ' ')"
        }
    }
    finally {
        Pop-Location
    }
}

function Get-DotNetEfTool {
    $efTool = Join-Path $toolsDir "dotnet-ef.exe"
    if (-not (Test-Path $efTool)) {
        $efTool = Join-Path $toolsDir "dotnet-ef"
    }

    if (Test-Path $efTool) {
        $versionOutput = & $efTool --version 2>$null
        if ($LASTEXITCODE -eq 0 -and ($versionOutput -join "`n") -match [regex]::Escape($dotnetEfVersion)) {
            return $efTool
        }

        Write-Host "Updating local dotnet-ef tool to $dotnetEfVersion..."
        $toolOutput = dotnet tool update dotnet-ef --tool-path $toolsDir --version $dotnetEfVersion 2>&1
        if ($LASTEXITCODE -ne 0) {
            throw "Unable to update dotnet-ef: $(($toolOutput | Out-String).Trim())"
        }

        $toolOutput | ForEach-Object { Write-Host $_ }
    }
    else {
        Write-Host "Installing local dotnet-ef tool $dotnetEfVersion..."
        $toolOutput = dotnet tool install dotnet-ef --tool-path $toolsDir --version $dotnetEfVersion 2>&1
        if ($LASTEXITCODE -ne 0) {
            throw "Unable to install dotnet-ef: $(($toolOutput | Out-String).Trim())"
        }

        $toolOutput | ForEach-Object { Write-Host $_ }
    }

    $efTool = Join-Path $toolsDir "dotnet-ef.exe"
    if (-not (Test-Path $efTool)) {
        $efTool = Join-Path $toolsDir "dotnet-ef"
    }

    if (-not (Test-Path $efTool)) {
        throw "dotnet-ef was not found after installation in '$toolsDir'."
    }

    return $efTool
}

function Test-EfPendingModelChanges {
    param(
        [string]$EfTool,
        [hashtable]$Target
    )

    $arguments = @(
        "migrations",
        "has-pending-model-changes",
        "--project",
        $Target.Project,
        "--context",
        $Target.Context
    )

    Push-Location $Target.WorkingDirectory
    try {
        $output = & $EfTool @arguments 2>&1
        $exitCode = $LASTEXITCODE
    }
    finally {
        Pop-Location
    }

    $outputText = ($output | Out-String).Trim()
    if ($outputText) {
        Write-Host $outputText
    }

    if ($exitCode -eq 0) {
        return $false
    }

    if ($exitCode -eq 1) {
        return $true
    }

    throw "Unable to check pending EF model changes for $($Target.Name)."
}

function Invoke-EfCommand {
    param(
        [string]$EfTool,
        [hashtable]$Target,
        [string[]]$Arguments
    )

    Invoke-CheckedCommand `
        -Name "EF Core: $($Target.Name) $($Arguments -join ' ')" `
        -FilePath $EfTool `
        -Arguments $Arguments `
        -WorkingDirectory $Target.WorkingDirectory
}

function Invoke-DatabaseMigrations {
    $efTool = Get-DotNetEfTool
    $efTargets = @(
        @{
            Name = "Platform.Api"
            WorkingDirectory = Join-Path $repoRoot "services/Platform.Api"
            Project = "Platform.Api.csproj"
            Context = "PlatformDbContext"
            MigrationPrefix = "AutoPlatform"
        },
        @{
            Name = "Procurement.Api"
            WorkingDirectory = Join-Path $repoRoot "services/Procurement.Api"
            Project = "Procurement.Api.csproj"
            Context = "ProcurementDbContext"
            MigrationPrefix = "AutoProcurement"
        },
        @{
            Name = "DocumentTracking.Api"
            WorkingDirectory = Join-Path $repoRoot "services/DocumentTracking.Api"
            Project = "DocumentTracking.Api.csproj"
            Context = "DocumentTrackingDbContext"
            MigrationPrefix = "AutoDocumentTracking"
        }
    )

    foreach ($target in $efTargets) {
        if (-not $SkipMigrationScaffold) {
            Write-Host "Checking EF model changes for $($target.Name)..."
            if (Test-EfPendingModelChanges -EfTool $efTool -Target $target) {
                $migrationName = "$($target.MigrationPrefix)_$(Get-Date -Format 'yyyyMMddHHmmss')"
                Invoke-EfCommand `
                    -EfTool $efTool `
                    -Target $target `
                    -Arguments @(
                        "migrations",
                        "add",
                        $migrationName,
                        "--project",
                        $target.Project,
                        "--context",
                        $target.Context
                    )
            }
            else {
                Write-Host "No pending EF model changes for $($target.Name)."
            }
        }
    }

    foreach ($target in $efTargets) {
        Invoke-EfCommand `
            -EfTool $efTool `
            -Target $target `
            -Arguments @(
                "database",
                "update",
                "--project",
                $target.Project,
                "--context",
                $target.Context
            )
    }
}

function Build-AllCode {
    Invoke-CheckedCommand `
        -Name "Building .NET solution..." `
        -FilePath "dotnet" `
        -Arguments @("build", (Join-Path $repoRoot "BackofficeMiniAppPlatform.sln"), "/p:UseAppHost=false")

    foreach ($packageDir in @(
        "apps/platform-shell",
        "miniapps/procurement-web",
        "miniapps/document-tracking-web"
    )) {
        $fullPackageDir = Join-Path $repoRoot $packageDir
        Invoke-CheckedCommand `
            -Name "Building npm package: $packageDir..." `
            -FilePath "npm" `
            -Arguments @("run", "build") `
            -WorkingDirectory $fullPackageDir
    }
}

function Get-LocalEnvValue {
    param(
        [string]$Name,
        [string]$DefaultValue
    )

    $line = Get-Content $envFile | Where-Object { $_ -match "^\s*$([regex]::Escape($Name))\s*=" } | Select-Object -First 1
    if (-not $line) {
        return $DefaultValue
    }

    return (($line -split "=", 2)[1]).Trim()
}

function Stop-LocalProcesses {
    $pidFiles = Get-ChildItem -Path $pidDir -Filter "*.pid" -ErrorAction SilentlyContinue
    $stoppedProcessIds = @{}

    foreach ($pidFile in $pidFiles) {
        $processId = (Get-Content $pidFile.FullName -Raw).Trim()
        if (-not $processId) {
            continue
        }

        $process = Get-Process -Id $processId -ErrorAction SilentlyContinue
        if ($process) {
            Write-Host "Stopping $($pidFile.BaseName) (PID $processId)"
            Stop-Process -Id $processId -Force
            $stoppedProcessIds[[int]$processId] = $true
        }

        Remove-Item $pidFile.FullName -Force -ErrorAction SilentlyContinue
    }

    $repoPath = [string](Resolve-Path $repoRoot)
    $knownProcessPatterns = @(
        "services\Platform.Api",
        "services\Procurement.Api",
        "services\DocumentTracking.Api",
        "apps\platform-shell",
        "miniapps\procurement-web",
        "miniapps\document-tracking-web"
    )

    $knownProcesses = Get-CimInstance Win32_Process |
        Where-Object {
            $commandLine = $_.CommandLine
            $_.ProcessId -ne $PID `
                -and $commandLine `
                -and $commandLine.Contains($repoPath) `
                -and ($knownProcessPatterns | Where-Object { $commandLine.Contains($_) } | Select-Object -First 1)
        }

    foreach ($knownProcess in $knownProcesses) {
        if ($stoppedProcessIds.ContainsKey([int]$knownProcess.ProcessId)) {
            continue
        }

        Write-Host "Stopping untracked local dev process $($knownProcess.Name) (PID $($knownProcess.ProcessId))"
        Stop-Process -Id $knownProcess.ProcessId -Force -ErrorAction SilentlyContinue
    }
}

function Start-LoggedProcess {
    param(
        [string]$Name,
        [string]$WorkingDirectory,
        [string]$Command,
        [string]$ReadyUrl
    )

    if ($ReadyUrl -and (Test-HttpEndpoint $ReadyUrl)) {
        Write-Host "Already running: $Name ($ReadyUrl)"
        return
    }

    $shell = Get-ProcessShell
    $logPath = Join-Path $logDir "$Name.log"
    $pidPath = Join-Path $pidDir "$Name.pid"
    $escapedWorkingDirectory = $WorkingDirectory.Replace("'", "''")
    $escapedLogPath = $logPath.Replace("'", "''")
    $escapedCommand = $Command.Replace("'", "''")

    $processScript = @"
`$ErrorActionPreference = 'Stop'
Set-Location '$escapedWorkingDirectory'
'[$(Get-Date -Format o)] Starting $Name' | Out-File -Append -Encoding utf8 '$escapedLogPath'
Invoke-Expression '$escapedCommand' *>> '$escapedLogPath'
"@

    $encodedCommand = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($processScript))
    $process = Start-Process `
        -FilePath $shell `
        -ArgumentList @("-NoProfile", "-ExecutionPolicy", "Bypass", "-EncodedCommand", $encodedCommand) `
        -WindowStyle Hidden `
        -PassThru

    Set-Content -Path $pidPath -Value $process.Id
    Write-Host "Started: $Name (PID $($process.Id), log: $logPath)"

    if ($ReadyUrl) {
        Wait-HttpEndpoint -Name $Name -Url $ReadyUrl
    }
}

if ($Stop) {
    Stop-LocalProcesses

    if ($StopInfrastructure) {
        Assert-Command docker
        docker compose --env-file $envFile -f $composeFile down
    }

    Write-Host "Local development processes stopped."
    exit 0
}

Assert-Command docker
Assert-Command dotnet
Assert-Command npm

if (-not (Test-Path $envFile)) {
    throw "Missing .env file at '$envFile'. Copy .env.example to .env and adjust local ports/secrets first."
}

if (-not $NoRestart) {
    Stop-LocalProcesses
}

if (-not $SkipDocker) {
    Write-Host "Starting infrastructure with Docker Compose..."
    $composeArgs = @("compose", "--env-file", $envFile, "-f", $composeFile, "up", "-d", "--remove-orphans")
    if (-not $SkipDockerRestart) {
        $composeArgs += "--force-recreate"
    }

    docker @composeArgs

    Wait-ContainerReady "postgres-platform"
    Wait-ContainerReady "postgres-procurement"
    Wait-ContainerReady "postgres-document-tracking"
    Wait-ContainerReady "kafka"
    Wait-ContainerReady "kafka-ui"
}

if (-not $SkipRestore) {
    Write-Host "Restoring .NET solution..."
    dotnet restore (Join-Path $repoRoot "BackofficeMiniAppPlatform.sln")

    foreach ($packageDir in @(
        "apps/platform-shell",
        "miniapps/procurement-web",
        "miniapps/document-tracking-web"
    )) {
        $fullPackageDir = Join-Path $repoRoot $packageDir
        if (-not (Test-Path (Join-Path $fullPackageDir "node_modules"))) {
            Write-Host "Installing npm dependencies in $packageDir..."
            npm install --prefix $fullPackageDir
        }
    }
}

if (-not $SkipMigrations) {
    Invoke-DatabaseMigrations
}

if (-not $SkipBuild) {
    Build-AllCode
}

Start-LoggedProcess `
    -Name "Platform.Api" `
    -WorkingDirectory $repoRoot `
    -Command 'dotnet run --project "services/Platform.Api/Platform.Api.csproj" --launch-profile "Platform.Api"' `
    -ReadyUrl "http://localhost:54317/health"

Start-LoggedProcess `
    -Name "Procurement.Api" `
    -WorkingDirectory $repoRoot `
    -Command 'dotnet run --project "services/Procurement.Api/Procurement.Api.csproj" --launch-profile "Procurement.Api"' `
    -ReadyUrl "http://localhost:54319/health"

Start-LoggedProcess `
    -Name "DocumentTracking.Api" `
    -WorkingDirectory $repoRoot `
    -Command 'dotnet run --project "services/DocumentTracking.Api/DocumentTracking.Api.csproj" --launch-profile "DocumentTracking.Api"' `
    -ReadyUrl "http://localhost:54321/health"

Start-LoggedProcess `
    -Name "procurement-web" `
    -WorkingDirectory (Join-Path $repoRoot "miniapps/procurement-web") `
    -Command 'npm run dev' `
    -ReadyUrl "http://127.0.0.1:5174/remoteEntry.js"

Start-LoggedProcess `
    -Name "document-tracking-web" `
    -WorkingDirectory (Join-Path $repoRoot "miniapps/document-tracking-web") `
    -Command 'npm run dev' `
    -ReadyUrl "http://127.0.0.1:5175/remoteEntry.js"

Start-LoggedProcess `
    -Name "platform-shell" `
    -WorkingDirectory (Join-Path $repoRoot "apps/platform-shell") `
    -Command 'npm run dev' `
    -ReadyUrl "http://127.0.0.1:5173"

Write-Host ""
Write-Host "Local platform is running."
Write-Host "Platform Shell:           http://127.0.0.1:5173"
Write-Host "Platform.Api health:      http://localhost:54317/health"
Write-Host "Procurement.Api health:   http://localhost:54319/health"
Write-Host "DocumentTracking health:  http://localhost:54321/health"
Write-Host "Kafka UI:                 http://localhost:$(Get-LocalEnvValue -Name "KAFKA_UI_PORT" -DefaultValue "8080")"
Write-Host "Logs:                     $logDir"
Write-Host ""
Write-Host "Stop app processes:       .\scripts\start-local-dev.ps1 -Stop"
Write-Host "Stop apps + Docker infra: .\scripts\start-local-dev.ps1 -Stop -StopInfrastructure"

if ($OpenBrowser) {
    Start-Process "http://127.0.0.1:5173"
}
