# Rentura API (.NET 10)

Backend de **Rentura** construido en **.NET 10** siguiendo **Clean Architecture**, **DDD**, **CQRS propio**, **SOLID** y patrones **GoF**.

## Estructura de la solución

- `src/Rentura.SharedKernel`: primitivas compartidas (`Result`, `Error`, `Guard`, `Entity<TId>`, `AggregateRoot<TId>`, `IAuditableEntity`, `IDomainEvent`, `IStronglyTypedId<TSelf>`). Sin dependencias externas.
- `src/Rentura.Domain`: agregados, entidades, Value Objects y errores de dominio por bounded context (`Common`, `Organizations`, `Identity`, `Properties`, `Leasing`, `Tenants`, `Payments`, `Maintenance`). Sin dependencias de EF Core ni ASP.NET Core.
- `src/Rentura.Persistence`: `RenturaDbContext`, configuraciones EF Core para PostgreSQL (`Npgsql` + `EFCore.NamingConventions`), migraciones, auditoría con `TimeProvider` y despacho de domain events.
- `src/Rentura.Application`: casos de uso CQRS (`ICommand`, `IQuery`, handlers, decoradores GoF de logging), puertos (`Abstractions/`) y registro DI con `Scrutor`.
- `src/Rentura.Infrastructure`: adaptadores (`JwtAccessTokenIssuer`, `OpaqueRefreshTokenGenerator`, `AspNetPasswordHasher`, `Sha256TokenHasher`, `SmtpEmailSender`, `DevelopmentLogEmailSender`, `ClientUrlProvider`), opciones tipadas con `ValidateOnStart` y `DemoDataSeeder`.
- `src/Rentura.Api`: composition root, minimal endpoints (`IEndpoint`), middlewares (`CorrelationIdMiddleware`, `ExceptionHandlingMiddleware`), `ForwardedHeaders`, autenticación JWT Bearer, autorización, rate limiting, Swagger, Serilog, CORS, localization (`es-AR`) y `/health`.
- `scripts/`: automatización de migraciones EF Core (`migrate.sh`, `build-migration-bundle.sh`, `export-migrations-sql.sh`).
- `tests/`: `Rentura.Domain.UnitTests`, `Rentura.Application.UnitTests`, `Rentura.Architecture.Tests` y `Rentura.Api.IntegrationTests`.

## Requisitos locales

- .NET SDK `10.0.115` (fijado en `global.json`).
- PostgreSQL 16 en puerto `5433` (desde la raíz del repositorio: `docker compose up -d postgres`).

## Configuración y ejecución

1. Configurar la clave de firma JWT (mínimo 32 bytes) con User Secrets o variables de entorno (ver `.env.example`):

   ```bash
   dotnet user-secrets --project src/Rentura.Api set "Jwt:SigningKey" "$(openssl rand -base64 48)"
   ```

2. Compilar y ejecutar tests:

   ```bash
   dotnet build Rentura.slnx
   dotnet test Rentura.slnx --no-build
   ```

3. Ejecutar la API en desarrollo (`http://localhost:3000`):

   ```bash
   dotnet run --project src/Rentura.Api
   ```

   Para construir la imagen de contenedor (.NET 10, puerto `8080`, usuario no-root):

   ```bash
   docker build -t rentura-api:latest .
   ```
