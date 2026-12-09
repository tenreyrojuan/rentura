# Ejecutar la demo local de Rentura

Las cuentas demo solo son para desarrollo local. No reutilices estas contraseñas en producción; el seed solo se ejecuta en `Development` cuando `Seed:Enabled` es `true`.

1. Inicia PostgreSQL desde la raíz del workspace (puerto `5433`):

   ```bash
   docker compose up -d postgres
   ```

2. Asegúrate de que exista la base `rentura_api` (y `rentura_api_tests` si vas a correr tests de integración):

   ```bash
   docker compose exec -T postgres psql -U postgres -c "CREATE DATABASE rentura_api;"
   docker compose exec -T postgres psql -U postgres -c "CREATE DATABASE rentura_api_tests;"
   ```

3. Configura la clave JWT del backend (`rentura-api`) con `dotnet user-secrets` (o la variable `Jwt__SigningKey`, mínimo 32 bytes; revisa `rentura-api/.env.example`):

   ```bash
   cd rentura-api
   dotnet user-secrets --project src/Rentura.Api set "Jwt:SigningKey" "$(openssl rand -base64 48)"
   ```

4. *(Opcional)* Si deseas aplicar migraciones manualmente antes de iniciar (en `Development`, `Database:ApplyMigrationsOnStartup` y `Seed:Enabled` ya vienen activos en `appsettings.Development.json`):

   ```bash
   dotnet ef database update -p src/Rentura.Persistence -s src/Rentura.Api
   ```

5. En `rentura-client`, copia `.env.example` a `.env`. `VITE_SHOW_DEMO_CREDENTIALS` está habilitado en el ejemplo de desarrollo; Vite no muestra las credenciales fuera de desarrollo.

6. Inicia backend (`:3000`) y frontend (`:5173`) en terminales separadas:

   ```bash
   cd rentura-api && dotnet run --project src/Rentura.Api
   cd rentura-client && npm run dev
   ```

   En desarrollo, Swagger UI queda disponible en `http://localhost:3000/swagger` y el health check en `http://localhost:3000/health`.

La página de login cambia las credenciales demo visibles al seleccionar propietario (`propietario@rentura.local` / `Rentura-Owner-2026!`) o inquilino (`inquilino@rentura.local` / `Rentura-Tenant-2026!`) y permite completar el formulario con un botón. El `DemoDataSeeder` crea de forma idempotente la organización `Rentura Demo`, las dos cuentas, una propiedad (`Edificio Demo`), dos unidades (`2A` y `3B`), un contrato activo, un cargo pendiente y un ticket de mantenimiento abierto.
