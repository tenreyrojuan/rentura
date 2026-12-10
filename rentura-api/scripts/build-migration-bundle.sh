#!/usr/bin/env bash
set -euo pipefail

# Genera un ejecutable autocontenido (efbundle) para correr migraciones en
# pipelines de CI/CD (GitHub Actions / Azure DevOps) sin instalar el SDK en el entorno destino.
# Uso:
#   ./scripts/build-migration-bundle.sh [ruta-salida] [runtime-id]
# Ejemplo:
#   ./scripts/build-migration-bundle.sh ./artifacts/efbundle linux-x64

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
API_ROOT="$(cd "${SCRIPT_DIR}/.." && pwd)"

OUTPUT_PATH="${1:-${API_ROOT}/artifacts/efbundle}"
RUNTIME_ID="${2:-linux-x64}"

mkdir -p "$(dirname "${OUTPUT_PATH}")"
cd "${API_ROOT}"

export Jwt__SigningKey="${Jwt__SigningKey:-ef-design-time-dummy-signing-key-at-least-32-bytes}"
export Smtp__Host="${Smtp__Host:-localhost}"

echo "Generando migration bundle (${RUNTIME_ID}) en ${OUTPUT_PATH}..."
dotnet ef migrations bundle \
  --project src/Rentura.Persistence \
  --startup-project src/Rentura.Api \
  --configuration Release \
  --self-contained \
  --target-runtime "${RUNTIME_ID}" \
  --output "${OUTPUT_PATH}" \
  --force

chmod +x "${OUTPUT_PATH}"
echo "Bundle generado. Ejecútalo en Azure/CI con:"
echo "  ${OUTPUT_PATH} --connection \"<ConnectionStrings__Rentura>\""
