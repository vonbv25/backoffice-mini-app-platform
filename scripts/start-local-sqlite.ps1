param(
    [switch]$SkipRestore,
    [switch]$SkipBuild,
    [switch]$ResetDatabase,
    [switch]$NoRestart,
    [switch]$OpenBrowser
)

$ErrorActionPreference = "Stop"

$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = Resolve-Path (Join-Path $scriptRoot "..")
$localDir = Join-Path $repoRoot ".local"
$sqliteDir = Join-Path $localDir "sqlite"
$logDir = Join-Path $localDir "sqlite-logs"
$pidDir = Join-Path $localDir "sqlite-pids"

New-Item -ItemType Directory -Force -Path $sqliteDir, $logDir, $pidDir | Out-Null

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
        [int]$TimeoutSeconds = 180
    )

    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if (Test-HttpEndpoint $Url) {
            Write-Host "Ready: $Name ($Url)"
            return
        }

        Start-Sleep -Seconds 2
    }

    $logPath = Join-Path $logDir "$Name.log"
    throw "Timed out waiting for $Name at $Url. Check log: $logPath"
}

function Set-ProcessEnvironmentBlock {
    param([hashtable]$Environment)

    $lines = New-Object System.Collections.Generic.List[string]
    foreach ($key in $Environment.Keys) {
        $escapedKey = ([string]$key).Replace("'", "''")
        $escapedValue = ([string]$Environment[$key]).Replace("'", "''")
        $lines.Add("Set-Item -Path 'Env:$escapedKey' -Value '$escapedValue'")
    }

    return ($lines -join [Environment]::NewLine)
}

function Start-LoggedProcess {
    param(
        [string]$Name,
        [string]$WorkingDirectory,
        [string]$Command,
        [string]$ReadyUrl,
        [hashtable]$Environment = @{}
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
    $environmentBlock = Set-ProcessEnvironmentBlock -Environment $Environment

    $processScript = @"
`$ErrorActionPreference = 'Stop'
Set-Location '$escapedWorkingDirectory'
$environmentBlock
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

function Install-NpmDependenciesIfNeeded {
    param([string]$PackageDirectory)

    if (-not (Test-Path (Join-Path $PackageDirectory "node_modules"))) {
        Invoke-CheckedCommand `
            -Name "Installing npm dependencies: $PackageDirectory..." `
            -FilePath "npm" `
            -Arguments @("install") `
            -WorkingDirectory $PackageDirectory
    }
}

function Build-AllCode {
    Invoke-CheckedCommand `
        -Name "Building .NET solution..." `
        -FilePath "dotnet" `
        -Arguments @("build", (Join-Path $repoRoot "BackofficeMiniAppPlatform.sln"), "/p:UseAppHost=false")

    foreach ($packageDir in @(
        "miniapps/procurement-web",
        "miniapps/document-tracking-web",
        "apps/platform-shell"
    )) {
        Invoke-CheckedCommand `
            -Name "Building npm package: $packageDir..." `
            -FilePath "npm" `
            -Arguments @("run", "build") `
            -WorkingDirectory (Join-Path $repoRoot $packageDir)
    }
}

Assert-Command dotnet
Assert-Command npm

if (-not $NoRestart) {
    & (Join-Path $scriptRoot "stop-local-sqlite.ps1")
}

if ($ResetDatabase) {
    Write-Host "Resetting SQLite database files..."
    Remove-Item -Path (Join-Path $sqliteDir "*.db") -Force -ErrorAction SilentlyContinue
    Remove-Item -Path (Join-Path $sqliteDir "*.db-*") -Force -ErrorAction SilentlyContinue
}

if (-not $SkipRestore) {
    Invoke-CheckedCommand `
        -Name "Restoring .NET solution..." `
        -FilePath "dotnet" `
        -Arguments @("restore", (Join-Path $repoRoot "BackofficeMiniAppPlatform.sln"))

    foreach ($packageDir in @(
        "miniapps/procurement-web",
        "miniapps/document-tracking-web",
        "apps/platform-shell"
    )) {
        Install-NpmDependenciesIfNeeded -PackageDirectory (Join-Path $repoRoot $packageDir)
    }
}

if (-not $SkipBuild) {
    Build-AllCode
}

$platformDb = Join-Path $sqliteDir "platform.db"
$procurementDb = Join-Path $sqliteDir "procurement.db"
$documentTrackingDb = Join-Path $sqliteDir "document-tracking.db"

$commonApiEnvironment = @{
    "ASPNETCORE_ENVIRONMENT" = "Development"
    "Database__Provider" = "Sqlite"
}

$platformEnvironment = $commonApiEnvironment.Clone()
$platformEnvironment["ASPNETCORE_URLS"] = "http://localhost:54317"
$platformEnvironment["ConnectionStrings__Platform"] = "Data Source=$platformDb"
$platformEnvironment["Authentication__Development__Enabled"] = "true"
$platformEnvironment["AppRegistry__SeedProcurement"] = "true"
$platformEnvironment["AppRegistry__Procurement__RemoteEntryUrl"] = "http://127.0.0.1:5174/remoteEntry.js"
$platformEnvironment["AppRegistry__Procurement__ManifestUrl"] = "http://localhost:54319/.well-known/miniapp-manifest.json"
$platformEnvironment["AppRegistry__Procurement__ModuleScope"] = "procurement"
$platformEnvironment["AppRegistry__Procurement__ExposedModule"] = "./ProcurementApp"
$platformEnvironment["ProcurementApi__BaseUrl"] = "http://localhost:54319"
$platformEnvironment["AppRegistry__SeedDocumentTracking"] = "true"
$platformEnvironment["AppRegistry__DocumentTracking__RemoteEntryUrl"] = "http://127.0.0.1:5175/remoteEntry.js"
$platformEnvironment["AppRegistry__DocumentTracking__ManifestUrl"] = "http://localhost:54321/.well-known/miniapp-manifest.json"
$platformEnvironment["AppRegistry__DocumentTracking__ModuleScope"] = "documentTracking"
$platformEnvironment["AppRegistry__DocumentTracking__ExposedModule"] = "./DocumentTrackingApp"
$platformEnvironment["DocumentTrackingApi__BaseUrl"] = "http://localhost:54321"

$procurementEnvironment = $commonApiEnvironment.Clone()
$procurementEnvironment["ASPNETCORE_URLS"] = "http://localhost:54319"
$procurementEnvironment["ConnectionStrings__Procurement"] = "Data Source=$procurementDb"
$procurementEnvironment["AppTokens__JwksUrl"] = "http://localhost:54317/.well-known/jwks.json"
$procurementEnvironment["AppRegistry__Procurement__RemoteEntryUrl"] = "http://127.0.0.1:5174/remoteEntry.js"
$procurementEnvironment["AppRegistry__Procurement__ModuleScope"] = "procurement"
$procurementEnvironment["AppRegistry__Procurement__ExposedModule"] = "./ProcurementApp"

$documentTrackingEnvironment = $commonApiEnvironment.Clone()
$documentTrackingEnvironment["ASPNETCORE_URLS"] = "http://localhost:54321"
$documentTrackingEnvironment["ConnectionStrings__DocumentTracking"] = "Data Source=$documentTrackingDb"
$documentTrackingEnvironment["AppTokens__JwksUrl"] = "http://localhost:54317/.well-known/jwks.json"
$documentTrackingEnvironment["AppRegistry__DocumentTracking__RemoteEntryUrl"] = "http://127.0.0.1:5175/remoteEntry.js"
$documentTrackingEnvironment["AppRegistry__DocumentTracking__ModuleScope"] = "documentTracking"
$documentTrackingEnvironment["AppRegistry__DocumentTracking__ExposedModule"] = "./DocumentTrackingApp"

$platformShellEnvironment = @{
    "VITE_PLATFORM_API_BASE_URL" = "http://localhost:54317"
    "VITE_PROCUREMENT_API_BASE_URL" = "http://localhost:54319"
    "VITE_PROCUREMENT_REMOTE_ENTRY_URL" = "http://127.0.0.1:5174/remoteEntry.js"
    "VITE_DOCUMENT_TRACKING_API_BASE_URL" = "http://localhost:54321"
    "VITE_DOCUMENT_TRACKING_REMOTE_ENTRY_URL" = "http://127.0.0.1:5175/remoteEntry.js"
}

$procurementWebEnvironment = @{
    "VITE_PROCUREMENT_API_BASE_URL" = "http://localhost:54319"
}

$documentTrackingWebEnvironment = @{
    "VITE_DOCUMENT_TRACKING_API_BASE_URL" = "http://localhost:54321"
}

$platformApiDll = Join-Path $repoRoot "services/Platform.Api/bin/Debug/net10.0/Platform.Api.dll"
$procurementApiDll = Join-Path $repoRoot "services/Procurement.Api/bin/Debug/net10.0/Procurement.Api.dll"
$documentTrackingApiDll = Join-Path $repoRoot "services/DocumentTracking.Api/bin/Debug/net10.0/DocumentTracking.Api.dll"

Start-LoggedProcess `
    -Name "Platform.Api" `
    -WorkingDirectory (Join-Path $repoRoot "services/Platform.Api") `
    -Command "dotnet `"$platformApiDll`"" `
    -ReadyUrl "http://localhost:54317/health" `
    -Environment $platformEnvironment

Start-LoggedProcess `
    -Name "Procurement.Api" `
    -WorkingDirectory (Join-Path $repoRoot "services/Procurement.Api") `
    -Command "dotnet `"$procurementApiDll`"" `
    -ReadyUrl "http://localhost:54319/health" `
    -Environment $procurementEnvironment

Start-LoggedProcess `
    -Name "DocumentTracking.Api" `
    -WorkingDirectory (Join-Path $repoRoot "services/DocumentTracking.Api") `
    -Command "dotnet `"$documentTrackingApiDll`"" `
    -ReadyUrl "http://localhost:54321/health" `
    -Environment $documentTrackingEnvironment

Start-LoggedProcess `
    -Name "procurement-web" `
    -WorkingDirectory (Join-Path $repoRoot "miniapps/procurement-web") `
    -Command 'npm run dev' `
    -ReadyUrl "http://127.0.0.1:5174/remoteEntry.js" `
    -Environment $procurementWebEnvironment

Start-LoggedProcess `
    -Name "document-tracking-web" `
    -WorkingDirectory (Join-Path $repoRoot "miniapps/document-tracking-web") `
    -Command 'npm run dev' `
    -ReadyUrl "http://127.0.0.1:5175/remoteEntry.js" `
    -Environment $documentTrackingWebEnvironment

Start-LoggedProcess `
    -Name "platform-shell" `
    -WorkingDirectory (Join-Path $repoRoot "apps/platform-shell") `
    -Command 'npm run dev' `
    -ReadyUrl "http://127.0.0.1:5173" `
    -Environment $platformShellEnvironment

Write-Host ""
Write-Host "Local SQLite platform is running without Docker."
Write-Host "Platform Shell:           http://127.0.0.1:5173"
Write-Host "Platform.Api health:      http://localhost:54317/health"
Write-Host "Procurement.Api health:   http://localhost:54319/health"
Write-Host "DocumentTracking health:  http://localhost:54321/health"
Write-Host "SQLite databases:         $sqliteDir"
Write-Host "Logs:                     $logDir"
Write-Host ""
Write-Host "Stop services and web apps: .\scripts\stop-local-sqlite.ps1"

if ($OpenBrowser) {
    Start-Process "http://127.0.0.1:5173"
}
