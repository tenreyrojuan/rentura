# Despliegue en Azure (Demo / Portfolio)

Guía rápida para desplegar `rentura-api` en **Azure Container Apps** (o **Azure App Service for Containers**) con **Azure Database for PostgreSQL Flexible Server** sin ejecutar migraciones manualmente.

## 1. Estrategias automáticas de migración

Tenés tres opciones según cómo despliegues:

### Opción A — Automática al iniciar el contenedor (ideal para 1 réplica de demo)

Configurá estas variables de entorno en Azure Container Apps / App Service:

```env
Database__ApplyMigrationsOnStartup=true
Seed__Enabled=true
Seed__AllowInNonDevelopment=true
Seed__OrganizationName=Rentura Demo
Seed__OwnerEmail=propietario@rentura.local
Seed__OwnerPassword=<contraseña-demo-segura>
Seed__TenantEmail=inquilino@rentura.local
Seed__TenantPassword=<contraseña-demo-segura>
```

Al arrancar, `DatabaseStartupHostedService` ejecuta `MigrateAsync()` y luego siembra los datos demo de forma idempotente (si ya existen, no duplica nada).

> Por seguridad, en `appsettings.json` los valores por defecto son `false`, así que nunca se ejecutan si no se habilitan explícitamente.

### Opción B — Script directo desde tu máquina o CI/CD

```bash
cd rentura-api
./scripts/migrate.sh "Host=<server>.postgres.database.azure.com;Port=5432;Database=rentura_api;Username=<user>;Password=<pass>;SSL Mode=Require;Trust Server Certificate=true"
```

### Opción C — Bundle autocontenido o SQL idempotente (para pipelines multi-réplica)

- **Bundle autocontenido** (no necesita .NET SDK en el paso de deploy):
  ```bash
  cd rentura-api
  ./scripts/build-migration-bundle.sh ./artifacts/efbundle linux-x64
  ./artifacts/efbundle --connection "<ConnectionStrings__Rentura>"
  ```
- **Script SQL idempotente** (para ejecutar con `psql`):
  ```bash
  cd rentura-api
  ./scripts/export-migrations-sql.sh ./artifacts/migrations.sql
  psql "<postgres-uri>" -f ./artifacts/migrations.sql
  ```

## 2. Variables de entorno obligatorias en Azure

```env
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://+:8080
ConnectionStrings__Rentura=Host=<server>.postgres.database.azure.com;Port=5432;Database=rentura_api;Username=<user>;Password=<pass>;SSL Mode=Require
Jwt__SigningKey=<clave-aleatoria-min-32-bytes>
Jwt__Issuer=Rentura.Api
Jwt__Audience=Rentura.Client
Smtp__Host=<tu-smtp-o-resend-o-sendgrid>
Smtp__Port=587
Smtp__EnableSsl=true
Smtp__Username=<usuario-smtp>
Smtp__Password=<password-smtp>
Smtp__From=no-reply@tudominio.com
Cors__AllowedOrigins__0=https://<tu-frontend>.azurestaticapps.net
Client__Url=https://<tu-frontend>.azurestaticapps.net
```

> Nota: `Smtp__Host` es obligatorio cuando `ASPNETCORE_ENVIRONMENT=Production` (validado en `ValidateOnStart()`). Si querés correr una demo sin SMTP real, podés usar un proveedor gratuito (como Brevo/Resend SMTP) o levantar el contenedor con `ASPNETCORE_ENVIRONMENT=Development` (en cuyo caso también habilita Swagger UI en `/swagger`).

## 3. Build de imagen Docker

```bash
cd rentura-api
docker build -t rentura-api:latest .
```

La imagen usa `.NET 10`, corre con usuario no-root (`USER $APP_UID`), expone el puerto `8080` y la API procesa `X-Forwarded-For` / `X-Forwarded-Proto` automáticamente detrás del ingress de Azure.
