#!/usr/bin/env bash
set -euo pipefail

# Exporta un script SQL idempotente con todas las migraciones de EF Core.
# Ideal para ejecutar con psql contra Azure Database for PostgreSQL.
# Uso:
#   ./scripts/export-migrations-sql.sh [ruta-salida.sql]

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
API_ROOT="$(cd "${SCRIPT_DIR}/.." && pwd)"

OUTPUT_PATH="${1:-${API_ROOT}/artifacts/migrations.sql}"

mkdir -p "$(dirname "${OUTPUT_PATH}")"
cd "${API_ROOT}"

export Jwt__SigningKey="${Jwt__SigningKey:-ef-design-time-dummy-signing-key-at-least-32-bytes}"
export Smtp__Host="${Smtp__Host:-localhost}"

echo "Generando script SQL idempotente en ${OUTPUT_PATH}..."
dotnet ef migrations script \
  --idempotent \
  --project src/Rentura.Persistence \
  --startup-project src/Rentura.Api \
  --output "${OUTPUT_PATH}"

echo "Script SQL generado en ${OUTPUT_PATH}."
