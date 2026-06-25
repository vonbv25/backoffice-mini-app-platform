# Azure POC Deployment

This folder contains a cheap, repeatable Azure POC deployment for the Backoffice Mini-App Platform.

It is intentionally not production infrastructure. It uses public Azure Container Apps, Azure Container Registry, and Azure Blob Storage static website hosting. Databases run in EF Core InMemory mode inside each API container, so data is lost when container revisions restart.

## What It Deploys

- `Platform.Api` as an Azure Container App
- `Procurement.Api` as an Azure Container App
- `DocumentTracking.Api` as an Azure Container App
- Platform Shell static files under `$web/platform`
- Procurement remote bundle under `$web/miniapps/procurement/{version}`
- Document Tracking remote bundle under `$web/miniapps/document-tracking/{version}`

The POC does not deploy PostgreSQL, Kafka, Redis, Kubernetes, Keycloak/OIDC, private networking, or production-grade secrets management.

## Prerequisites

- Azure CLI logged in with `az login`
- Azure CLI Bicep support (`az bicep install` if needed)
- Docker
- Node.js/npm
- OpenSSL
- Bash

## Deploy

From the repository root:

```bash
bash deploy/poc/setup-azure-poc.sh
```

Common options:

```bash
bash deploy/poc/setup-azure-poc.sh \
  --resource-group backoffice-miniapp-poc \
  --location eastus \
  --name backoffice-poc \
  --version 1.0.0-poc
```

The script prints the Platform Shell URL, API health URLs, remote bundle URLs, and teardown command when it completes.

## Teardown

```bash
bash deploy/poc/teardown-azure-poc.sh --resource-group backoffice-miniapp-poc
```

Use `--yes` to skip the confirmation prompt:

```bash
bash deploy/poc/teardown-azure-poc.sh --resource-group backoffice-miniapp-poc --yes
```

## POC Configuration

The setup script configures the APIs with:

- `ASPNETCORE_ENVIRONMENT=Poc`
- `ASPNETCORE_URLS=http://+:8080`
- `Database__Provider=InMemory`
- `Authentication__Development__Enabled=true` for `Platform.Api`
- POC-only RSA app-token signing keys generated at deploy time
- Mini-app registry metadata pointing at the uploaded Azure Blob remote bundles

The frontend builds are configured with:

- `VITE_BASE_PATH=/platform/` for the shell
- `VITE_BASE_PATH=/miniapps/procurement/{version}/` for Procurement
- `VITE_BASE_PATH=/miniapps/document-tracking/{version}/` for Document Tracking
- Azure Container App API base URLs
- Azure Blob remote entry URLs

## Static Website Layout

The storage account static website container uses this layout:

```text
$web/
  platform/
    index.html
    assets/
  miniapps/
    procurement/
      {version}/
        remoteEntry.js
        miniapp-manifest.json
        assets/
    document-tracking/
      {version}/
        remoteEntry.js
        miniapp-manifest.json
        assets/
```

Open the shell through the printed `/platform/index.html` URL.

## Validation

Before running a real deployment, validate scripts and Bicep:

```bash
bash -n deploy/poc/setup-azure-poc.sh
bash -n deploy/poc/teardown-azure-poc.sh
az bicep build --file deploy/poc/main.bicep
```

Application checks:

```bash
dotnet test tests/Platform.Api.Tests/Platform.Api.Tests.csproj /p:UseAppHost=false
dotnet test tests/Procurement.Api.Tests/Procurement.Api.Tests.csproj /p:UseAppHost=false
dotnet test tests/DocumentTracking.Api.Tests/DocumentTracking.Api.Tests.csproj /p:UseAppHost=false
cd apps/platform-shell && npm run build
cd miniapps/procurement-web && npm run build
cd miniapps/document-tracking-web && npm run build
```

## Limitations

- This is a public internet POC.
- ACR admin credentials are enabled for simple Container Apps image pulls.
- Development header auth is enabled because production OIDC is intentionally out of scope.
- App-token keys are generated per deployment and are not durable.
- In-memory data resets on container restart or revision replacement.
- This is not a production baseline.
