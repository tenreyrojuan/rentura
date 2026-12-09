# ADR-001: Arquitectura del backend .NET 10 (`rentura-api`)

- **Estado:** Aceptado
- **Fecha:** 2026-12-08
- **Contexto:** Rentura migró su backend desde NestJS + Prisma hacia .NET 10 / C# manteniendo compatibilidad estricta del contrato HTTP/JSON (`docs/api-contract.md`) consumido por `rentura-client`, con soporte multi-tenant y pruebas automatizadas de dominio, aplicación, arquitectura e integración real contra PostgreSQL.

## Decisiones arquitectónicas

1. **Clean Architecture por proyectos con reglas verificadas por reflexión**
   - Dependencias unidireccionales: `Rentura.SharedKernel` → `Rentura.Domain` → `Rentura.Persistence` → `Rentura.Application` → `Rentura.Infrastructure` → `Rentura.Api`.
   - `Rentura.Architecture.Tests` verifica en CI/build que el dominio no referencie EF Core ni ASP.NET Core, que las capas internas no referencien capas externas y que handlers y endpoints sean `internal sealed`.

2. **Inyección directa de `RenturaDbContext` en handlers sin capa de repositorios**
   - EF Core 10 ya implementa Unit of Work, Identity Map y seguimiento de cambios sobre agregados.
   - Evitamos abstracciones ceremoniales (`IRepository<T>`, `IUnitOfWork`) que ocultan capacidades nativas de `DbContext` (`ExecuteUpdateAsync`, transacciones explícitas, proyecciones `.AsNoTracking()` directas a DTOs).
   - El aislamiento multi-tenant se exige explícitamente mediante `ICurrentUser.OrganizationId` en cada handler y query.

3. **CQRS propio ligero y decoradores GoF con Scrutor**
   - Definimos `ICommand`, `ICommand<TResponse>`, `IQuery<TResponse>` y sus handlers sin depender de MediatR.
   - `Scrutor` escanea los assemblies para registrar handlers, domain event handlers (`IDomainEventHandler<T>`), adaptadores (`AsMatchingInterface()`) y endpoints (`IEndpoint`), y aplica `LoggingCommandHandlerDecorator` / `LoggingQueryHandlerDecorator` mediante `Decorate(...)`.

4. **Strongly Typed IDs + `.ValueGeneratedNever()` + Value Objects**
   - Cada entidad usa su propio `readonly record struct` implementando `IStronglyTypedId<TSelf>` con `Guid.CreateVersion7()`.
   - Todas las configuraciones EF Core (`Rentura.Persistence/Configurations/`) configuran `.ValueGeneratedNever()` sobre la clave primaria `Id`. Esto garantiza que agregar entidades hijas mediante métodos del agregado sobre entidades trackeadas (`property.AddUnit`, `ticket.AddQuote`, `user.AddMembership` / `ActivateTenantMembership`) genere `INSERT` reales en PostgreSQL sin necesidad de workarounds en handlers.
   - Los Value Objects (`Email`, `PersonName`, `Money`, `Currency`, `Address`, `Slug`, `CultureCode`) encapsulan invariantes y normalización en el dominio, mapeándose con `HasConversion` o `ComplexProperty` en PostgreSQL.

5. **Base de datos dedicada `rentura_api` y contrato JSON/ProblemDetails**
   - En PostgreSQL (puerto `5433`) se usan `rentura_api` para desarrollo y `rentura_api_tests` para integración, preservando intacta la base legacy `rentura`.
   - Los errores de dominio (`Result`/`Error`) y las respuestas de autenticación, autorización (`401`/`403`) y rate limiting (`429`) devuelven `ProblemDetails` con extensiones `message` (en español) y `code`, y todos los enums se serializan en `UPPER_SNAKE_CASE`.

6. **Estrategia de email, opciones validadas al arranque y observabilidad segura**
   - `IEmailSender` devuelve `EmailDeliveryResult(bool IsSimulated)` (`SmtpEmailSender` vs `DevelopmentLogEmailSender`) e `IClientUrlProvider` resuelve `ClientOptions` (`Client:Url`), manteniendo los comandos CQRS y endpoints libres de lógica de infraestructura.
   - `JwtOptions` y `SmtpOptions` se validan al iniciar con `ValidateOnStart()`. `Serilog` junto con `CorrelationIdMiddleware` y `ExceptionHandlingMiddleware` registra trazabilidad sin exponer tokens JWT, refresh tokens ni contraseñas.

## Consecuencias

- Menor complejidad accidental y menor código boilerplate al prescindir de MediatR y repositorios genéricos.
- Los tests unitarios de `Application` pueden usar EF Core `InMemory` (con fallback a `OwnsOne` en `ValueObjectMappingExtensions` exclusivamente para `InMemory`), mientras que `Rentura.Api.IntegrationTests` valida SQL, migraciones, índices únicos, `ComplexProperty`, `.ValueGeneratedNever()` y rate limiting directamente contra PostgreSQL real.
- Cualquier nuevo handler queda obligado a filtrar por `OrganizationId` obtenido de `ICurrentUser` y respetar el ordenamiento StyleCop y convenciones descritas en [`backend-dotnet-conventions.md`](backend-dotnet-conventions.md).
