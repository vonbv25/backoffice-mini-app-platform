#!/usr/bin/env bash
set -euo pipefail

RESOURCE_GROUP="backoffice-miniapp-poc"
LOCATION="eastus"
NAME_PREFIX="backoffice-poc"
VERSION="$(date -u +%Y%m%d%H%M%S)"

usage() {
  cat <<USAGE
Usage: $0 [options]

Creates or updates a cheap Azure POC deployment for Platform.Api, Procurement.Api,
DocumentTracking.Api, the Platform Shell, and versioned mini-app bundles.

Options:
  --resource-group <name>  Resource group to create/update. Default: ${RESOURCE_GROUP}
  --location <location>    Azure region. Default: ${LOCATION}
  --name <prefix>          Resource name prefix. Default: ${NAME_PREFIX}
  --version <version>      Mini-app/static version folder and image tag. Default: UTC timestamp
  -h, --help               Show this help.
USAGE
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --resource-group)
      RESOURCE_GROUP="$2"
      shift 2
      ;;
    --location)
      LOCATION="$2"
      shift 2
      ;;
    --name)
      NAME_PREFIX="$2"
      shift 2
      ;;
    --version)
      VERSION="$2"
      shift 2
      ;;
    -h|--help)
      usage
      exit 0
      ;;
    *)
      echo "Unknown argument: $1" >&2
      usage
      exit 1
      ;;
  esac
done

require_command() {
  if ! command -v "$1" >/dev/null 2>&1; then
    echo "Missing required command: $1" >&2
    exit 1
  fi
}

repo_root() {
  local script_dir
  script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
  cd "${script_dir}/../.." && pwd
}

deployment_output() {
  local name="$1"
  az deployment group show \
    --resource-group "${RESOURCE_GROUP}" \
    --name "${DEPLOYMENT_NAME}" \
    --query "properties.outputs.${name}.value" \
    --output tsv
}

escape_pem() {
  awk 'BEGIN { first = 1 } { gsub(/\r/, ""); if (!first) { printf "\\n" } printf "%s", $0; first = 0 }'
}

build_and_push_image() {
  local service_name="$1"
  local dockerfile="$2"
  local image="$3"

  echo "Building ${service_name} image..."
  docker build --file "${dockerfile}" --tag "${image}" .
  docker push "${image}"
}

set_registry() {
  local app_name="$1"
  az containerapp registry set \
    --resource-group "${RESOURCE_GROUP}" \
    --name "${app_name}" \
    --server "${ACR_LOGIN_SERVER}" \
    --username "${ACR_USERNAME}" \
    --password "${ACR_PASSWORD}" \
    >/dev/null
}

upload_batch() {
  local source_path="$1"
  local destination_path="$2"

  az storage blob upload-batch \
    --account-name "${STORAGE_ACCOUNT_NAME}" \
    --account-key "${STORAGE_ACCOUNT_KEY}" \
    --source "${source_path}" \
    --destination '$web' \
    --destination-path "${destination_path}" \
    --overwrite true \
    >/dev/null
}

upload_file() {
  local source_path="$1"
  local destination_path="$2"
  local content_type="$3"

  az storage blob upload \
    --account-name "${STORAGE_ACCOUNT_NAME}" \
    --account-key "${STORAGE_ACCOUNT_KEY}" \
    --container-name '$web' \
    --file "${source_path}" \
    --name "${destination_path}" \
    --content-type "${content_type}" \
    --overwrite true \
    >/dev/null
}

write_procurement_manifest() {
  local manifest_path="$1"
  cat >"${manifest_path}" <<JSON
{
  "appKey": "procurement",
  "name": "Procurement",
  "version": "1.0.0",
  "description": "Manage purchase requests, approvals, and procurement work queues.",
  "remoteEntryUrl": "${PROCUREMENT_REMOTE_ENTRY_URL}",
  "moduleScope": "procurement",
  "exposedModule": "./ProcurementApp",
  "allowedOrigins": ["${STATIC_ORIGIN}"],
  "permissions": [
    "procurement.view",
    "procurement.create_request",
    "procurement.approve_request"
  ],
  "widgets": [
    {
      "widgetKey": "pending-approvals",
      "name": "Pending approvals",
      "description": "Purchase requests waiting for approval.",
      "remoteEntryUrl": "${PROCUREMENT_REMOTE_ENTRY_URL}",
      "moduleScope": "procurement",
      "exposedModule": "./widgets/PendingApprovals",
      "defaultWidth": 4,
      "defaultHeight": 3,
      "requiredPermission": "procurement.approve_request",
      "configSchema": "{}",
      "requiredAppKeys": ["procurement"]
    },
    {
      "widgetKey": "my-purchase-requests",
      "name": "My purchase requests",
      "description": "Purchase requests created by the current user.",
      "remoteEntryUrl": "${PROCUREMENT_REMOTE_ENTRY_URL}",
      "moduleScope": "procurement",
      "exposedModule": "./widgets/MyPurchaseRequests",
      "defaultWidth": 4,
      "defaultHeight": 3,
      "requiredPermission": "procurement.view",
      "configSchema": "{}",
      "requiredAppKeys": ["procurement"]
    },
    {
      "widgetKey": "procurement-request-status",
      "name": "Procurement request status",
      "description": "Counts purchase requests by workflow status.",
      "remoteEntryUrl": "${PROCUREMENT_REMOTE_ENTRY_URL}",
      "moduleScope": "procurement",
      "exposedModule": "./widgets/RequestStatus",
      "defaultWidth": 4,
      "defaultHeight": 3,
      "requiredPermission": "procurement.view",
      "configSchema": "{}",
      "requiredAppKeys": ["procurement"]
    },
    {
      "widgetKey": "procurement-spend-trend",
      "name": "Procurement spend trend",
      "description": "Recent monthly purchase request value trend.",
      "remoteEntryUrl": "${PROCUREMENT_REMOTE_ENTRY_URL}",
      "moduleScope": "procurement",
      "exposedModule": "./widgets/SpendTrend",
      "defaultWidth": 4,
      "defaultHeight": 3,
      "requiredPermission": "procurement.view",
      "configSchema": "{}",
      "requiredAppKeys": ["procurement"]
    }
  ]
}
JSON
}

write_document_tracking_manifest() {
  local manifest_path="$1"
  cat >"${manifest_path}" <<JSON
{
  "appKey": "document-tracking",
  "name": "Document Tracking",
  "version": "1.0.0",
  "description": "Track backoffice documents from receipt through review and archive.",
  "remoteEntryUrl": "${DOCUMENT_TRACKING_REMOTE_ENTRY_URL}",
  "moduleScope": "documentTracking",
  "exposedModule": "./DocumentTrackingApp",
  "allowedOrigins": ["${STATIC_ORIGIN}"],
  "permissions": [
    "document_tracking.view",
    "document_tracking.create_document",
    "document_tracking.update_document"
  ],
  "widgets": [
    {
      "widgetKey": "document-status-summary",
      "name": "Document status summary",
      "description": "Counts documents by workflow status.",
      "remoteEntryUrl": "${DOCUMENT_TRACKING_REMOTE_ENTRY_URL}",
      "moduleScope": "documentTracking",
      "exposedModule": "./widgets/DocumentStatusSummary",
      "defaultWidth": 4,
      "defaultHeight": 3,
      "requiredPermission": "document_tracking.view",
      "configSchema": "{}",
      "requiredAppKeys": ["document-tracking"]
    },
    {
      "widgetKey": "document-aging",
      "name": "Document aging",
      "description": "Open documents grouped by age since receipt.",
      "remoteEntryUrl": "${DOCUMENT_TRACKING_REMOTE_ENTRY_URL}",
      "moduleScope": "documentTracking",
      "exposedModule": "./widgets/DocumentAging",
      "defaultWidth": 4,
      "defaultHeight": 3,
      "requiredPermission": "document_tracking.view",
      "configSchema": "{}",
      "requiredAppKeys": ["document-tracking"]
    }
  ]
}
JSON
}

require_command az
require_command docker
require_command npm
require_command openssl

REPO_ROOT="$(repo_root)"
cd "${REPO_ROOT}"

if ! az account show >/dev/null 2>&1; then
  echo "Azure CLI is not logged in. Run 'az login' first." >&2
  exit 1
fi

if ! az bicep version >/dev/null 2>&1; then
  echo "Azure CLI Bicep support is required. Run 'az bicep install'." >&2
  exit 1
fi

DEPLOYMENT_NAME="${NAME_PREFIX}-$(date -u +%Y%m%d%H%M%S)"

echo "Creating resource group '${RESOURCE_GROUP}' in '${LOCATION}'..."
az group create --name "${RESOURCE_GROUP}" --location "${LOCATION}" >/dev/null

echo "Deploying Azure POC infrastructure..."
az deployment group create \
  --resource-group "${RESOURCE_GROUP}" \
  --name "${DEPLOYMENT_NAME}" \
  --template-file deploy/poc/main.bicep \
  --parameters namePrefix="${NAME_PREFIX}" location="${LOCATION}" \
  >/dev/null

ACR_NAME="$(deployment_output acrName)"
ACR_LOGIN_SERVER="$(deployment_output acrLoginServer)"
STORAGE_ACCOUNT_NAME="$(deployment_output storageAccountName)"
STATIC_WEBSITE_URL="$(deployment_output staticWebsiteUrl)"
PLATFORM_API_NAME="$(deployment_output platformApiName)"
PLATFORM_API_URL="$(deployment_output platformApiUrl)"
PROCUREMENT_API_NAME="$(deployment_output procurementApiName)"
PROCUREMENT_API_URL="$(deployment_output procurementApiUrl)"
DOCUMENT_TRACKING_API_NAME="$(deployment_output documentTrackingApiName)"
DOCUMENT_TRACKING_API_URL="$(deployment_output documentTrackingApiUrl)"

STATIC_ORIGIN="${STATIC_WEBSITE_URL%/}"
PLATFORM_SHELL_URL="${STATIC_ORIGIN}/platform/index.html"
PROCUREMENT_REMOTE_ENTRY_URL="${STATIC_ORIGIN}/miniapps/procurement/${VERSION}/remoteEntry.js"
PROCUREMENT_MANIFEST_URL="${STATIC_ORIGIN}/miniapps/procurement/${VERSION}/miniapp-manifest.json"
DOCUMENT_TRACKING_REMOTE_ENTRY_URL="${STATIC_ORIGIN}/miniapps/document-tracking/${VERSION}/remoteEntry.js"
DOCUMENT_TRACKING_MANIFEST_URL="${STATIC_ORIGIN}/miniapps/document-tracking/${VERSION}/miniapp-manifest.json"
APP_TOKEN_ISSUER="${PLATFORM_API_URL}"
PLATFORM_JWKS_URL="${PLATFORM_API_URL}/.well-known/jwks.json"

echo "Logging in to ACR '${ACR_NAME}'..."
az acr login --name "${ACR_NAME}" >/dev/null
ACR_USERNAME="$(az acr credential show --name "${ACR_NAME}" --query username --output tsv)"
ACR_PASSWORD="$(az acr credential show --name "${ACR_NAME}" --query 'passwords[0].value' --output tsv)"

PLATFORM_IMAGE="${ACR_LOGIN_SERVER}/platform-api:${VERSION}"
PROCUREMENT_IMAGE="${ACR_LOGIN_SERVER}/procurement-api:${VERSION}"
DOCUMENT_TRACKING_IMAGE="${ACR_LOGIN_SERVER}/document-tracking-api:${VERSION}"

build_and_push_image "Platform.Api" "services/Platform.Api/Dockerfile" "${PLATFORM_IMAGE}"
build_and_push_image "Procurement.Api" "services/Procurement.Api/Dockerfile" "${PROCUREMENT_IMAGE}"
build_and_push_image "DocumentTracking.Api" "services/DocumentTracking.Api/Dockerfile" "${DOCUMENT_TRACKING_IMAGE}"

TMP_DIR="$(mktemp -d)"
trap 'rm -rf "${TMP_DIR}"' EXIT

echo "Generating POC app-token signing key..."
openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out "${TMP_DIR}/app-token-private.pem" 2>/dev/null
openssl rsa -in "${TMP_DIR}/app-token-private.pem" -pubout -out "${TMP_DIR}/app-token-public.pem" 2>/dev/null
PRIVATE_KEY_ESCAPED="$(escape_pem <"${TMP_DIR}/app-token-private.pem")"
PUBLIC_KEY_ESCAPED="$(escape_pem <"${TMP_DIR}/app-token-public.pem")"

echo "Configuring Container Apps..."
set_registry "${PLATFORM_API_NAME}"
set_registry "${PROCUREMENT_API_NAME}"
set_registry "${DOCUMENT_TRACKING_API_NAME}"

az containerapp update \
  --resource-group "${RESOURCE_GROUP}" \
  --name "${PLATFORM_API_NAME}" \
  --image "${PLATFORM_IMAGE}" \
  --set-env-vars \
    "ASPNETCORE_ENVIRONMENT=Poc" \
    "ASPNETCORE_URLS=http://+:8080" \
    "Database__Provider=InMemory" \
    "Cors__AllowedOrigins__0=${STATIC_ORIGIN}" \
    "Authentication__Development__Enabled=true" \
    "AppTokens__Issuer=${APP_TOKEN_ISSUER}" \
    "AppTokens__SigningKey__KeyId=platform-poc" \
    "AppTokens__SigningKey__PrivateKeyPem=${PRIVATE_KEY_ESCAPED}" \
    "AppTokens__SigningKey__PublicKeyPem=${PUBLIC_KEY_ESCAPED}" \
    "AppRegistry__SeedProcurement=true" \
    "AppRegistry__Procurement__RemoteEntryUrl=${PROCUREMENT_REMOTE_ENTRY_URL}" \
    "AppRegistry__Procurement__ManifestUrl=${PROCUREMENT_MANIFEST_URL}" \
    "AppRegistry__Procurement__ModuleScope=procurement" \
    "AppRegistry__Procurement__ExposedModule=./ProcurementApp" \
    "AppRegistry__Procurement__AllowedOrigins__0=${STATIC_ORIGIN}" \
    "ProcurementApi__BaseUrl=${PROCUREMENT_API_URL}" \
    "AppRegistry__SeedDocumentTracking=true" \
    "AppRegistry__DocumentTracking__RemoteEntryUrl=${DOCUMENT_TRACKING_REMOTE_ENTRY_URL}" \
    "AppRegistry__DocumentTracking__ManifestUrl=${DOCUMENT_TRACKING_MANIFEST_URL}" \
    "AppRegistry__DocumentTracking__ModuleScope=documentTracking" \
    "AppRegistry__DocumentTracking__ExposedModule=./DocumentTrackingApp" \
    "AppRegistry__DocumentTracking__AllowedOrigins__0=${STATIC_ORIGIN}" \
    "DocumentTrackingApi__BaseUrl=${DOCUMENT_TRACKING_API_URL}" \
  >/dev/null

az containerapp update \
  --resource-group "${RESOURCE_GROUP}" \
  --name "${PROCUREMENT_API_NAME}" \
  --image "${PROCUREMENT_IMAGE}" \
  --set-env-vars \
    "ASPNETCORE_ENVIRONMENT=Poc" \
    "ASPNETCORE_URLS=http://+:8080" \
    "Database__Provider=InMemory" \
    "Cors__AllowedOrigins__0=${STATIC_ORIGIN}" \
    "AppTokens__Issuer=${APP_TOKEN_ISSUER}" \
    "AppTokens__JwksUrl=${PLATFORM_JWKS_URL}" \
    "AppRegistry__Procurement__RemoteEntryUrl=${PROCUREMENT_REMOTE_ENTRY_URL}" \
    "AppRegistry__Procurement__ModuleScope=procurement" \
    "AppRegistry__Procurement__ExposedModule=./ProcurementApp" \
    "AppRegistry__Procurement__AllowedOrigins__0=${STATIC_ORIGIN}" \
  >/dev/null

az containerapp update \
  --resource-group "${RESOURCE_GROUP}" \
  --name "${DOCUMENT_TRACKING_API_NAME}" \
  --image "${DOCUMENT_TRACKING_IMAGE}" \
  --set-env-vars \
    "ASPNETCORE_ENVIRONMENT=Poc" \
    "ASPNETCORE_URLS=http://+:8080" \
    "Database__Provider=InMemory" \
    "Cors__AllowedOrigins__0=${STATIC_ORIGIN}" \
    "AppTokens__Issuer=${APP_TOKEN_ISSUER}" \
    "AppTokens__JwksUrl=${PLATFORM_JWKS_URL}" \
    "AppRegistry__DocumentTracking__RemoteEntryUrl=${DOCUMENT_TRACKING_REMOTE_ENTRY_URL}" \
    "AppRegistry__DocumentTracking__ModuleScope=documentTracking" \
    "AppRegistry__DocumentTracking__ExposedModule=./DocumentTrackingApp" \
    "AppRegistry__DocumentTracking__AllowedOrigins__0=${STATIC_ORIGIN}" \
  >/dev/null

echo "Building Platform Shell..."
(
  cd apps/platform-shell
  VITE_BASE_PATH="/platform/" \
  VITE_PLATFORM_API_BASE_URL="${PLATFORM_API_URL}" \
  VITE_PROCUREMENT_API_BASE_URL="${PROCUREMENT_API_URL}" \
  VITE_PROCUREMENT_REMOTE_ENTRY_URL="${PROCUREMENT_REMOTE_ENTRY_URL}" \
  VITE_DOCUMENT_TRACKING_API_BASE_URL="${DOCUMENT_TRACKING_API_URL}" \
  VITE_DOCUMENT_TRACKING_REMOTE_ENTRY_URL="${DOCUMENT_TRACKING_REMOTE_ENTRY_URL}" \
  npm run build
)

echo "Building Procurement web remote..."
(
  cd miniapps/procurement-web
  VITE_BASE_PATH="/miniapps/procurement/${VERSION}/" \
  VITE_PROCUREMENT_API_BASE_URL="${PROCUREMENT_API_URL}" \
  npm run build
)

echo "Building Document Tracking web remote..."
(
  cd miniapps/document-tracking-web
  VITE_BASE_PATH="/miniapps/document-tracking/${VERSION}/" \
  VITE_DOCUMENT_TRACKING_API_BASE_URL="${DOCUMENT_TRACKING_API_URL}" \
  npm run build
)

STORAGE_ACCOUNT_KEY="$(az storage account keys list \
  --resource-group "${RESOURCE_GROUP}" \
  --account-name "${STORAGE_ACCOUNT_NAME}" \
  --query '[0].value' \
  --output tsv)"

write_procurement_manifest "${TMP_DIR}/procurement-miniapp-manifest.json"
write_document_tracking_manifest "${TMP_DIR}/document-tracking-miniapp-manifest.json"

echo "Uploading static website assets..."
upload_batch "apps/platform-shell/dist" "platform"
upload_batch "miniapps/procurement-web/dist" "miniapps/procurement/${VERSION}"
upload_batch "miniapps/document-tracking-web/dist" "miniapps/document-tracking/${VERSION}"
upload_file "${TMP_DIR}/procurement-miniapp-manifest.json" "miniapps/procurement/${VERSION}/miniapp-manifest.json" "application/json"
upload_file "${TMP_DIR}/document-tracking-miniapp-manifest.json" "miniapps/document-tracking/${VERSION}/miniapp-manifest.json" "application/json"

cat <<SUMMARY

Azure POC is ready.

Platform Shell:
  ${PLATFORM_SHELL_URL}

API health:
  ${PLATFORM_API_URL}/health
  ${PROCUREMENT_API_URL}/health
  ${DOCUMENT_TRACKING_API_URL}/health

Mini-app remotes:
  ${PROCUREMENT_REMOTE_ENTRY_URL}
  ${DOCUMENT_TRACKING_REMOTE_ENTRY_URL}

Teardown:
  bash deploy/poc/teardown-azure-poc.sh --resource-group ${RESOURCE_GROUP}

Notes:
  - This POC uses in-memory databases. Data resets when container revisions restart.
  - Development header auth is enabled for POC only.
SUMMARY
