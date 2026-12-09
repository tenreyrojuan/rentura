# Convenciones del Backend .NET (`rentura-api`)

Este documento es la fuente única de verdad para la implementación del backend de **Rentura** en **.NET 10 / C#**, siguiendo **DDD**, **Clean Architecture**, **CQRS propio**, **SOLID** y patrones **GoF**.

## 1. Solución, proyectos y dependencias

La solución vive en `rentura-api/Rentura.slnx` con `global.json` fijado al SDK `10.0.115` (`rollForward: latestFeature`), `Directory.Build.props`, `Directory.Packages.props` (Central Package Management con las últimas versiones estables compatibles con `net10.0`), `.editorconfig` y `.gitignore`.

### Configuración global (`Directory.Build.props`)

- `TargetFramework`: `net10.0`
- `Nullable`: `enable`
- `ImplicitUsings`: `enable`
- `LangVersion`: `latest`
- `TreatWarningsAsErrors`: `true`
- `EnforceCodeStyleInBuild`: `true`
- `GenerateDocumentationFile`: `true` con `NoWarn` incluyendo `CS1591` (para habilitar reglas de analizadores sin exigir XML docs en cada miembro trivial).
- `StyleCop.Analyzers` con `PrivateAssets="all"` incluido en todos los proyectos.

### Estructura de proyectos y sentido de dependencias

Las dependencias apuntan **exclusivamente** en el siguiente sentido:

1. `src/Rentura.SharedKernel` — sin dependencias externas ni de otros proyectos.
   - Contiene: `Result`, `Result<T>`, `Error`, `ErrorType`, `Guard`, `Entity<TId>`, `AggregateRoot<TId>`, `IDomainEvent`, `IDomainEventHandler<TEvent>`, `IStronglyTypedId<TSelf>`.
2. `src/Rentura.Domain` → `Rentura.SharedKernel`
   - Cero referencias a Entity Framework Core ni a ASP.NET Core.
   - Carpetas por bounded context:
     - `Common/` (Value Objects transversales: `Email`, `PersonName`, `Money`, `Currency`, `Address`, `Slug`, `CultureCode`, etc.)
     - `Organizations/` (`Organization`)
     - `Identity/` (`User`, `Membership`, `RefreshToken`, roles/estados)
     - `Properties/` (`Property`, `Unit`)
     - `Leasing/` (`Lease`)
     - `Tenants/` (`TenantInvitation`)
     - `Payments/` (`RentalPayment`)
     - `Maintenance/` (`MaintenanceTicket`, `MaintenanceQuote`)
3. `src/Rentura.Persistence` → `Rentura.Domain`
   - `RenturaDbContext`, `Configurations/<Context>/*Configuration.cs`, `Migrations/`, dispatcher de domain events.
   - Nota: Los handlers de `Application` inyectan `RenturaDbContext` directamente (no existe capa de repositorios ni interfaz para `DbContext`).
4. `src/Rentura.Application` → `Rentura.Persistence`, `Rentura.Domain`
   - Abstracciones CQRS (`Abstractions/Messaging/`), puertos (`Abstractions/`), decoradores GoF, registro DI (`DependencyInjection.cs` con `AddApplication()`), y casos de uso en `Features/<Context>/<UseCase>/`.
5. `src/Rentura.Infrastructure` → `Rentura.Application`
   - Adaptadores: emisión de JWT, `PasswordHasher<T>`, hasher SHA-256, generador de refresh tokens, envío de emails (Strategy: SMTP / desarrollo con log), seeder demo (`DemoDataSeeder`) y opciones tipadas.
6. `src/Rentura.Api` → `Rentura.Application`, `Rentura.Infrastructure`, `Rentura.Persistence`
   - Composition root (`Program.cs` fino con métodos de extensión), endpoints mínimos (`Endpoints/<Context>/<UseCase>Endpoint.cs`), requests (`Endpoints/<Context>/Requests/`), middlewares, JWT Bearer, autorización, rate limiting, Swagger, Serilog, CORS, localization (`es-AR`), health check, `HttpCurrentUser`, `ResultExtensions`.
   - Expone `public partial class Program { }` para `WebApplicationFactory<Program>`.

### Proyectos de test

- `tests/Rentura.Domain.UnitTests`
- `tests/Rentura.Application.UnitTests` (usa EF Core InMemory, `FakeTimeProvider` de `Microsoft.Extensions.TimeProvider.Testing` y `FakeCurrentUser`)
- `tests/Rentura.Architecture.Tests` (reglas verificadas por reflexión sin librerías externas)
- `tests/Rentura.Api.IntegrationTests` (`WebApplicationFactory<Program>` contra PostgreSQL en el puerto `5433`, base de datos `rentura_api_tests`)
- Convención de pruebas: **xUnit + `Assert` plano** (sin FluentAssertions ni Moq; usar fakes escritos a mano).

---

## 2. Reglas de código C# y orden de miembros

- **Un tipo por archivo.**
- **File-scoped namespaces** (`namespace Rentura.Domain.Properties;`).
- **`sealed` por defecto** en clases y records; los handlers y endpoints deben ser **`internal sealed`**.
- **Sin primary constructors en clases**: usar constructor explícito + campos `private readonly`.
- Para DTOs, commands, queries y requests HTTP se usan **`sealed record`** (o `public sealed record` / `internal sealed record` según visibilidad).

### Orden general de miembros (.NET + StyleCop)

Todas las clases, structs y records deben respetar estrictamente el siguiente orden de miembros:

1. **Constantes** (`const`)
2. **Campos `static readonly`**
3. **Campos `readonly`** de instancia
4. **Campos** mutables de instancia
5. **Constructores** (estático primero si existe, luego de instancia)
6. **Propiedades**
7. **Métodos**

Dentro de cada grupo: `public` → `internal` → `protected` → `private`, y `static` antes que instancia.

#### Configuración en `.editorconfig` (StyleCop)

Las siguientes reglas de ordenamiento deben configurarse como **error**:
- `dotnet_diagnostic.SA1201.severity = error` (Elements should appear in the correct order)
- `dotnet_diagnostic.SA1202.severity = error` (Elements should be ordered by access)
- `dotnet_diagnostic.SA1203.severity = error` (Constants should appear before fields)
- `dotnet_diagnostic.SA1204.severity = error` (Static elements should appear before instance elements)
- `dotnet_diagnostic.SA1214.severity = error` (Readonly fields should appear before non-readonly fields)
- `dotnet_diagnostic.SA1200.severity = none` (Using directives outside namespace — usamos file-scoped namespaces con usings arriba)

Las demás categorías de reglas de StyleCop se desactivan para evitar ruido:
- `dotnet_analyzer_diagnostic.category-StyleCop.CSharp.DocumentationRules.severity = none`
- `dotnet_analyzer_diagnostic.category-StyleCop.CSharp.LayoutRules.severity = none`
- `dotnet_analyzer_diagnostic.category-StyleCop.CSharp.MaintainabilityRules.severity = none`
- `dotnet_analyzer_diagnostic.category-StyleCop.CSharp.NamingRules.severity = none`
- `dotnet_analyzer_diagnostic.category-StyleCop.CSharp.ReadabilityRules.severity = none`
- `dotnet_analyzer_diagnostic.category-StyleCop.CSharp.SpacingRules.severity = none`

*(Nota: En `OrderingRules`, mantener activas SA1201, SA1202, SA1203, SA1204, SA1214 como `error` y dejar las restantes de OrderingRules en `none` si interfieren con file-scoped namespaces, p. ej. `SA1200.severity = none`, `SA1210.severity = none` o `SA1211.severity = none` según se configure.)*

---

## 3. Patrones de Dominio (DDD, IDs tipados, VOs, Guards, Result, Tell Don't Ask)

### IDs fuertemente tipados (`IStronglyTypedId<TSelf>`)

Cada entidad tiene su propio ID fuertemente tipado con conversión implícita a `Guid`:

```csharp
public interface IStronglyTypedId<TSelf> where TSelf : struct, IStronglyTypedId<TSelf>
{
    Guid Value { get; }
    static abstract TSelf New();
    static abstract TSelf From(Guid value);
}

public readonly record struct PropertyId(Guid Value) : IStronglyTypedId<PropertyId>
{
    public static PropertyId New() => new(Guid.CreateVersion7());

    public static PropertyId From(Guid value) => new(value);

    public static implicit operator Guid(PropertyId id) => id.Value;

    public override string ToString() => Value.ToString();
}
```

IDs requeridos:
- `OrganizationId`
- `UserId`
- `MembershipId`
- `RefreshTokenId`
- `PropertyId`
- `UnitId`
- `LeaseId`
- `TenantInvitationId`
- `RentalPaymentId`
- `MaintenanceTicketId`
- `MaintenanceQuoteId`

Conversión EF Core: genérica en `RenturaDbContext.ConfigureConventions` por reflexión sobre todos los tipos que implementan `IStronglyTypedId<>` (almacenados como `uuid`). En los DTOs de request/response, los IDs viajan como `Guid`.

### Value Objects

Implementados como `public sealed record` con:
- Constructor `private` (y constructor privado sin parámetros para EF si aplica `ComplexProperty`).
- Factory `public static Result<T> Create(...)` que normaliza y valida.
- Invariantes en el propio VO:
  - `Email`: `Trim().ToLowerInvariant()`, longitud máxima 254, formato válido.
  - `PersonName`: `Trim()`, longitud 2–120.
  - `Money`: `Amount >= 0` redondeado a 2 decimales (`MidpointRounding.AwayFromZero`) + `Currency`. Operaciones de dominio como `Add(...)`, `Multiply(...)`, `Round(RoundingRule)`.
  - `Currency`: código ISO de 3 letras en mayúsculas (`"ARS"` por defecto).
  - `Address`: `Street` y `City` normalizados y no vacíos.
  - `Slug`: lowercase slug válido.
  - `CultureCode`: código de cultura válido (`"es-AR"` por defecto).
- Mapeo EF Core:
  - `HasConversion` para VOs de un solo valor (`Email`, `PersonName`, `Currency`, `Slug`, `CultureCode`).
  - `ComplexProperty` para VOs compuestos (`Money`, `Address`).

### Entidades, Agregados y Tell Don't Ask

- Setters `private`.
- Constructor `private` sin parámetros para EF Core.
- Factory `public static Result<T> Create(...)`.
- Colecciones internas como `private readonly List<T> _items = [];` expuestas como `IReadOnlyCollection<T>`.
- **Agregados y fronteras**:
  - `Organization`
  - `User` (contiene `Memberships`)
  - `RefreshToken`
  - `Property` (contiene `Units`)
  - `Lease`
  - `TenantInvitation`
  - `RentalPayment`
  - `MaintenanceTicket` (contiene `Quotes`)
  - Las referencias entre agregados se hacen **únicamente por ID** (sin navigation properties entre agregados distintos; en EF solo se definen las FK si hace falta integridad referencial o índices).
- **Tell Don't Ask**: la lógica de negocio vive en métodos del agregado/entidad, **nunca** en handlers leyendo propiedades para decidir:
  - Ejemplos: `lease.Activate()`, `lease.UpdateDetails(...)`, `lease.Terminate(...)`, `payment.MarkAsPaid(paidAt, reference)`, `ticket.ChangeStatus(status)`, `ticket.ApproveQuote(quoteId, approverId, now)`, `ticket.RejectQuote(quoteId)`, `invitation.Accept(now)`, `invitation.Resend(newTokenHash, expiresAt)`, `invitation.Revoke(now)`, `refreshToken.Revoke(now)`, `property.AddUnit(...)`, `property.MarkUnitOccupied(unitId)`, `property.ReleaseUnit(unitId)`.
  - Los métodos que pueden violar reglas de negocio devuelven `Result` o `Result<T>`.

### Guards (`Rentura.SharedKernel/Guard.cs`)

- `Guard.Against(bool condition, Error error) : Result`
- `Guard.AgainstNullOrWhiteSpace(string? value, Error error) : Result`
- `Guard.AgainstNegative(decimal value, Error error) : Result`
- `Guard.AgainstOutOfRange(int value, int min, int max, Error error) : Result`
- `Guard.FirstFailureOrSuccess(params Result[] results) : Result`
- Para invariantes de programación (dependencias nulas en constructores, etc.), usar `ArgumentNullException.ThrowIfNull(...)` y helpers del BCL.

### Result Pattern y Errores de Dominio

- `ErrorType`: `Failure`, `Validation`, `NotFound`, `Conflict`, `Unauthorized`, `Forbidden`.
- `public sealed record Error(string Code, string Message, ErrorType Type)` con factories estáticas (`Validation(...)`, `NotFound(...)`, `Conflict(...)`, `Unauthorized(...)`, `Forbidden(...)`, `Failure(...)`).
- `Result` y `Result<T>`:
  - `IsSuccess`, `IsFailure`, `Error`.
  - `Value` lanza `InvalidOperationException` si `IsFailure`.
  - Conversiones implícitas desde `T` y desde `Error` hacia `Result<T>` (y desde `Error` hacia `Result`).
- Los errores de dominio viven en `<Aggregate>Errors.cs` con mensajes en español claros para el usuario.

---

## 4. CQRS propio, Scrutor, Multi-tenancy y Domain Events

### CQRS propio (`Rentura.Application/Abstractions/Messaging/`)

Sin librerías externas (sin MediatR):
- `ICommand` / `ICommand<TResponse>`
- `IQuery<TResponse>`
- `ICommandHandler<in TCommand>` → `Task<Result>`
- `ICommandHandler<in TCommand, TResponse>` → `Task<Result<TResponse>>`
- `IQueryHandler<in TQuery, TResponse>` → `Task<Result<TResponse>>`
- Todos los `Handle` reciben `CancellationToken cancellationToken`.
- Los endpoints inyectan directamente el handler por su interfaz (`ICommandHandler<...>` o `IQueryHandler<...>`).
- **Decorador GoF de logging**: `LoggingCommandHandlerDecorator<TCommand>`, `LoggingCommandHandlerDecorator<TCommand, TResponse>`, `LoggingQueryHandlerDecorator<TQuery, TResponse>` registrados con `services.Decorate(...)` de Scrutor (protegiendo el registro si aún no hay handlers de algún tipo concreto).
- Las queries usan `.AsNoTracking()` y proyectan directamente a DTOs (`sealed record`).

### Registro con Scrutor

- `AddApplication()`:
  - Escanea handlers (`publicOnly: false`) de `ICommandHandler<>`, `ICommandHandler<,>`, `IQueryHandler<,>` y los registra como `Scoped`.
  - Escanea `IDomainEventHandler<>` (`publicOnly: false`) como `Scoped`.
  - Aplica `services.Decorate(...)` para los decoradores de logging (verificando primero que existan registros del tipo abierto/cerrado para evitar excepciones de Scrutor si un tipo aún no tiene implementaciones).
- `AddInfrastructure()`:
  - Escanea adaptadores (`AsMatchingInterface()`) como `Scoped` o `Singleton` según corresponda, además de las configuraciones explicitas de Strategy / Options.
- `Api`:
  - Escanea `IEndpoint` (`publicOnly: false`) y los registra como `Singleton` (o `Transient`, mapeados sobre `IEndpointRouteBuilder`).

### Multi-tenancy (`ICurrentUser`)

- `ICurrentUser`: expone `UserId`, `OrganizationId`, `Role` (`UserRole`), `IsAuthenticated`.
- Implementado en `Rentura.Api` por `HttpCurrentUser` leyendo los claims del token JWT (`sub`, `organization_id`, `role`), **nunca** de headers manipulables.
- **Regla obligatoria**: Toda query y todo comando sobre entidades multi-tenant DEBE filtrar explícitamente por `OrganizationId`. Nunca filtrar únicamente por `UserId`.

### Domain Events (Observer) y Auditoría

- `AggregateRoot<TId>` expone `IReadOnlyCollection<IDomainEvent> DomainEvents`, `protected void Raise(IDomainEvent domainEvent)` y `public void ClearDomainEvents()`.
- `RenturaDbContext.SaveChangesAsync` usa `TimeProvider` del BCL (sin `IClock` propio) para setear `CreatedAt` / `UpdatedAt` en entidades auditables, guarda los cambios y luego despacha los domain events recolectados hacia los `IDomainEventHandler<T>` resueltos desde DI.

---

## 5. Persistencia (PostgreSQL + EF Core 10)

- Proveedor: `Npgsql.EntityFrameworkCore.PostgreSQL` para .NET 10.
- Convención snake_case si existe paquete compatible para EF Core 10 (`EFCore.NamingConventions`); de lo contrario, configuración explícita o nombres consistentes.
- Enums persistidos como `string` (`HasConversion<string>()` o equivalente en `UpperSnakeCase` si aplica, o mapeo consistente; en JSON siempre `UPPER_SNAKE_CASE`).
- Montos monetarios con `decimal(12, 2)`.
- Fechas en `DateTimeOffset` UTC.
- Replicar índices y restricciones `UNIQUE` del esquema Prisma original.
- Base de datos de desarrollo: **`rentura_api`** (para no colisionar con tablas Prisma previas en `rentura`).
- Cadena de conexión de desarrollo:
  `Host=localhost;Port=5433;Database=rentura_api;Username=postgres;Password=postgres`
- Base de datos de tests de integración: **`rentura_api_tests`** en el puerto `5433`.

---

## 6. Capa API (Minimal Endpoints, JSON, Middlewares, Auth, Rate Limiting, Serilog, Swagger)

### Minimal Endpoints (`IEndpoint`)

```csharp
public interface IEndpoint
{
    void MapEndpoint(IEndpointRouteBuilder app);
}
```

- Un endpoint por archivo en `src/Rentura.Api/Endpoints/<Context>/<UseCase>Endpoint.cs`.
- Requests en `src/Rentura.Api/Endpoints/<Context>/Requests/`.
- `app.MapEndpoints()` crea un grupo `app.MapGroup("/api")` y registra todos los `IEndpoint`.
- Cada endpoint declara:
  - `.WithTags(...)`
  - `.WithName(...)`
  - `.WithSummary(...)` (en español)
  - `.Produces<T>(...)` / `.Produces(...)`
  - `.ProducesProblem(...)`
  - `.RequireAuthorization(policy)` (o `.AllowAnonymous()` cuando corresponda)
  - `.RequireRateLimiting("auth")` en `login`, `refresh` y `tenant-invitations/accept`.
- Códigos HTTP: `POST` que crea un recurso → `201 Created`; resto → `200 OK` manteniendo exactamente el mismo contrato JSON que el backend legacy.

### Errores HTTP (`ResultExtensions.ToProblem()`)

Mapeo de `ErrorType` a `ProblemDetails` con extensiones **`message`** (propiedad obligatoria leída por el frontend en `error.response?.data?.message`) y `code`:
- `Validation` → `400 Bad Request`
- `NotFound` → `404 Not Found`
- `Conflict` → `409 Conflict`
- `Unauthorized` → `401 Unauthorized`
- `Forbidden` → `403 Forbidden`
- `Failure` → `500 Internal Server Error`

### Serialización JSON y query params de enums

- `ConfigureHttpJsonOptions`: `JsonNamingPolicy.CamelCase`, `JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper)`.
- **Importante**: `Enum.TryParse` de .NET no parsea `"IN_PROGRESS"` ni `"WAITING_QUOTE"` automáticamente para query parameters. Los query params enum en Minimal APIs deben recibirse como `string?` y parsearse con un helper propio (`SnakeCaseUpper` → enum) devolviendo `400` con `message` si el valor es inválido.

### Middlewares y orden del pipeline

Middlewares propios:
1. `CorrelationIdMiddleware`: lee o genera `X-Correlation-Id`, lo devuelve en el header de respuesta y lo inserta en `Serilog.Context.LogContext`.
2. `ExceptionHandlingMiddleware`: captura excepciones no controladas, loguea con Serilog y responde `500` con `ProblemDetails` incluyendo `message` genérico en español.

Orden exacto del pipeline en `Program.cs`:
1. `CorrelationIdMiddleware`
2. `ExceptionHandlingMiddleware`
3. `UseSerilogRequestLogging()`
4. `UseRequestLocalization(...)` (`es-AR` por defecto)
5. `UseCors(...)` (`Cors:AllowedOrigins`, por defecto `http://localhost:5173`, `AllowCredentials`)
6. `UseAuthentication()`
7. `UseAuthorization()`
8. `UseRateLimiter()`
9. Swagger / SwaggerUI (solo en `Development`)
10. `/health`
11. `MapEndpoints()` (`/api/...`)

### Autenticación JWT y Autorización

- `JwtBearer` con `MapInboundClaims = false`.
- Claims del access token: `sub` (UserId), `organization_id` (OrganizationId), `role` (`OWNER` o `TENANT`).
- Expiración del access token: **15 minutos**.
- Refresh token: opaco aleatorio de **64 bytes** en Base64Url, almacenado en PostgreSQL como hash **SHA-256**, rotativo, vigencia **30 días**.
- Políticas de autorización: `Owner` (`role == OWNER`), `Tenant` (`role == TENANT`), `Member` (autenticado con rol válido).
- `Jwt:SigningKey`: obligatorio (validado al inicio con `ValidateOnStart()`, mínimo 32 bytes). Nunca hardcodeado ni guardado en `appsettings.json`: usar `dotnet user-secrets` o variable de entorno `Jwt__SigningKey`.

### Rate Limiting

- Limiter global de ventana fija particionado por usuario autenticado o IP (`100` req / `1 min`).
- Política `"auth"` por IP (`10` req / `1 min`) aplicada a `/api/auth/login`, `/api/auth/refresh`, `/api/tenant-invitations/accept`.
- Respuesta `429 Too Many Requests` en formato `ProblemDetails` incluyendo `message` en español.

### Serilog

- `Serilog.AspNetCore` configurado desde `appsettings`, sink de consola y enriquecimiento `FromLogContext()`.
- **Seguridad**: Prohibido loguear tokens, contraseñas, secretos o bodies de endpoints de autenticación.

### Swagger / OpenAPI

- `Swashbuckle.AspNetCore` con esquema de seguridad `Bearer` JWT (adaptado al modelo OpenAPI de la versión instalada).
- Los enums deben renderizarse en Swagger como strings en `UPPER_SNAKE_CASE`.

### Hashing, Email Strategy, Seed y Puerto

- Puerto de desarrollo en `launchSettings.json`: `http://localhost:3000`.
- Hashing de contraseñas: `PasswordHasher<User>` de `Microsoft.Extensions.Identity.Core` (sin BCrypt).
- Envío de emails (Patrón Strategy):
  - Si `Smtp:Host` está configurado → `SmtpEmailSender` (`System.Net.Mail`).
  - Si no hay `Smtp:Host` en `Development` → `DevelopmentLogEmailSender` (loguea asunto/destinatario sin exponer secretos) y la creación/reenvío de invitación devuelve un enlace manual (`manualLink` / equivalente del contrato legacy).
  - Si no hay `Smtp:Host` en `Production` → falla la validación al arrancar (`ValidateOnStart()`).
- Seed demo (`Development` y `Seed:Enabled = true`): crea organización demo, usuario propietario (`propietario@rentura.local` / `Rentura-Owner-2026!`) y usuario inquilino (`inquilino@rentura.local` / `Rentura-Tenant-2026!`), propiedad, unidades, contrato, pago y ticket. En `Development`, `Database:ApplyMigrationsOnStartup = true` aplica migraciones automáticamente.

---

## 7. Organización de archivos por feature y compilación concurrente

Ejemplo de ubicación de archivos por feature:
- `src/Rentura.Application/Features/Properties/CreateProperty/CreatePropertyCommand.cs`
- `src/Rentura.Application/Features/Properties/CreateProperty/CreatePropertyCommandHandler.cs`
- `src/Rentura.Application/Features/Properties/Common/PropertyResponse.cs`
- `src/Rentura.Api/Endpoints/Properties/CreatePropertyEndpoint.cs`
- `src/Rentura.Api/Endpoints/Properties/Requests/CreatePropertyRequest.cs`

### Compilación concurrente entre agentes

Para evitar colisiones en `obj/` y `bin/` cuando múltiples agentes compilan en paralelo, cada agente debe pasar su propio `--artifacts-path`:

```bash
dotnet build rentura-api/Rentura.slnx --artifacts-path /tmp/rentura-build/<nombre-agente>
dotnet test rentura-api/Rentura.slnx --artifacts-path /tmp/rentura-build/<nombre-agente>
```
