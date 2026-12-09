# Rentura API (.NET 10)

Backend de **Rentura** construido en **.NET 10** siguiendo **Clean Architecture**, **DDD**, **CQRS propio**, **SOLID** y patrones **GoF**.

## Estructura de la solución

- `src/Rentura.SharedKernel`: primitivas compartidas (`Result`, `Error`, `Guard`, `Entity<TId>`, `AggregateRoot<TId>`, `IAuditableEntity`, `IDomainEvent`, `IStronglyTypedId<TSelf>`). Sin dependencias externas.
- `src/Rentura.Domain`: agregados, entidades, value objects y errores de dominio por bounded context (`Common`, `Organizations`, `Identity`, `Properties`, `Leasing`, `Tenants`, `Payments`, `Maintenance`). Sin dependencias de EF Core ni ASP.NET Core.
- `src/Rentura.Persistence`: `RenturaDbContext`, configuraciones EF Core para PostgreSQL (`Npgsql` + `EFCore.NamingConventions`), auditoría con `TimeProvider` y despacho de domain events.
- `src/Rentura.Application`: casos de uso CQRS (`ICommand`, `IQuery`, handlers, decoradores GoF de logging), puertos (`Abstractions/`) y registro DI con `Scrutor`.
- `src/Rentura.Infrastructure`: adaptadores (`JwtAccessTokenIssuer`, `OpaqueRefreshTokenGenerator`, `AspNetPasswordHasher`, `Sha256TokenHasher`, `SmtpEmailSender`, `DevelopmentLogEmailSender`) y opciones tipadas con `ValidateOnStart`.
- `src/Rentura.Api`: composition root, minimal endpoints (`IEndpoint`), middlewares (`CorrelationIdMiddleware`, `ExceptionHandlingMiddleware`), autenticación JWT Bearer, autorización, rate limiting, Swagger, Serilog, CORS, localization (`es-AR`) y `/health`.
- `tests/`:
  - `Rentura.Domain.UnitTests`
  - `Rentura.Application.UnitTests`
  - `Rentura.Architecture.Tests`
  - `Rentura.Api.IntegrationTests`

## Requisitos locales

- .NET SDK `10.0.115` (fijado en `global.json`).
- PostgreSQL 16 en puerto `5433` (desde la raíz del workspace: `docker compose up -d postgres`).

## Configuración inicial

1. Configurar la clave de firma JWT (mínimo 32 bytes) con User Secrets o variables de entorno (ver `.env.example`):

   ```bash
   dotnet user-secrets --project src/Rentura.Api set "Jwt:SigningKey" "<tu-clave-secreta-de-al-menos-32-bytes>"
   ```

2. Restaurar, compilar y ejecutar tests:

   ```bash
   dotnet restore Rentura.slnx
   dotnet build Rentura.slnx
   dotnet test Rentura.slnx
   ```

   Para compilaciones concurrentes entre agentes sin colisiones en `obj/` y `bin/`:

   ```bash
   dotnet build Rentura.slnx --artifacts-path /tmp/rentura-build/<agente>
   dotnet test Rentura.slnx --artifacts-path /tmp/rentura-build/<agente>
   ```

3. Ejecutar la API en desarrollo (`http://localhost:3000`):

   ```bash
   dotnet run --project src/Rentura.Api
   ```
