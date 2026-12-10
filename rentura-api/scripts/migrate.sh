#!/usr/bin/env bash
set -euo pipefail

# Aplica las migraciones de EF Core contra la base PostgreSQL indicada.
# Uso:
#   ./scripts/migrate.sh
#   ConnectionStrings__Rentura="Host=...;Database=rentura_api;..." ./scripts/migrate.sh
#   ./scripts/migrate.sh "Host=...;Database=rentura_api;..."

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
API_ROOT="$(cd "${SCRIPT_DIR}/.." && pwd)"

CONNECTION_STRING="${1:-${ConnectionStrings__Rentura:-${DATABASE_URL:-}}}"

cd "${API_ROOT}"

# Claves dummy solo para que el host de diseño de EF Core pase ValidateOnStart
# sin requerir secretos de runtime al aplicar migraciones.
export Jwt__SigningKey="${Jwt__SigningKey:-ef-design-time-dummy-signing-key-at-least-32-bytes}"
export Smtp__Host="${Smtp__Host:-localhost}"

if [[ -n "${CONNECTION_STRING}" ]]; then
  echo "Aplicando migraciones de Rentura.Persistence contra la cadena proporcionada..."
  dotnet ef database update \
    --project src/Rentura.Persistence \
    --startup-project src/Rentura.Api \
    --connection "${CONNECTION_STRING}"
else
  echo "Aplicando migraciones de Rentura.Persistence usando la configuración local..."
  dotnet ef database update \
    --project src/Rentura.Persistence \
    --startup-project src/Rentura.Api
fi

echo "Migraciones aplicadas correctamente."
