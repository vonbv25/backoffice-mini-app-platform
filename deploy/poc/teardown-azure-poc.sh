#!/usr/bin/env bash
set -euo pipefail

RESOURCE_GROUP="backoffice-miniapp-poc"
YES="false"

usage() {
  cat <<USAGE
Usage: $0 [options]

Deletes the Azure resource group created for the POC.

Options:
  --resource-group <name>  Resource group to delete. Default: ${RESOURCE_GROUP}
  --yes                   Do not prompt for confirmation.
  -h, --help              Show this help.
USAGE
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --resource-group)
      RESOURCE_GROUP="$2"
      shift 2
      ;;
    --yes)
      YES="true"
      shift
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

if ! command -v az >/dev/null 2>&1; then
  echo "Azure CLI is required." >&2
  exit 1
fi

if [[ "${YES}" != "true" ]]; then
  read -r -p "Delete resource group '${RESOURCE_GROUP}' and all POC resources? Type 'delete' to continue: " CONFIRM
  if [[ "${CONFIRM}" != "delete" ]]; then
    echo "Teardown cancelled."
    exit 0
  fi
fi

if ! az group show --name "${RESOURCE_GROUP}" >/dev/null 2>&1; then
  echo "Resource group '${RESOURCE_GROUP}' does not exist. Nothing to delete."
  exit 0
fi

echo "Deleting resource group '${RESOURCE_GROUP}'..."
az group delete --name "${RESOURCE_GROUP}" --yes
echo "Resource group '${RESOURCE_GROUP}' deleted."
