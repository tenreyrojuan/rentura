# Rentura — arquitectura del sistema

## Stack y estructura del backend (`rentura-api`)

El backend está implementado en **.NET 10 / C#** siguiendo **Clean Architecture por proyectos**, **DDD**, **CQRS propio**, **SOLID** y patrones **GoF**:

- `Rentura.SharedKernel`: primitivas compartidas (`Result`, `Result<T>`, `Error`, `Guard`, `Entity<TId>`, `AggregateRoot<TId>`, `IStronglyTypedId<TSelf>`, `IDomainEvent`, `IDomainEventHandler<T>`). Sin dependencias externas.
- `Rentura.Domain`: agregados, entidades, Value Objects (`Email`, `PersonName`, `Money`, `Currency`, `Address`, `Slug`, `CultureCode`) y Strongly Typed IDs por bounded context. Sin referencias a EF Core ni ASP.NET Core.
- `Rentura.Persistence`: `RenturaDbContext` (PostgreSQL con `Npgsql` y `EFCore.NamingConventions`), configuraciones Fluent API (`HasConversion`, `ComplexProperty`, `.ValueGeneratedNever()`), auditoría con `TimeProvider` y despacho de domain events.
- `Rentura.Application`: casos de uso CQRS propios (`ICommand`, `IQuery`, handlers `internal sealed`), puertos (`IEmailSender`, `IClientUrlProvider`, `ICurrentUser`, `IAccessTokenIssuer`, `IRefreshTokenGenerator`, `IPasswordHasher`, `ITokenHasher`), decoradores GoF de logging registrados con `Scrutor`. Los handlers inyectan `RenturaDbContext` directamente, sin capa de repositorios.
- `Rentura.Infrastructure`: adaptadores concretos (`JwtAccessTokenIssuer`, `OpaqueRefreshTokenGenerator`, `AspNetPasswordHasher`, `Sha256TokenHasher`, `SmtpEmailSender`, `DevelopmentLogEmailSender`, `ClientUrlProvider`), opciones tipadas con `ValidateOnStart` y `DemoDataSeeder`.
- `Rentura.Api`: composition root, minimal endpoints (`IEndpoint`), middlewares (`CorrelationIdMiddleware`, `ExceptionHandlingMiddleware`), `ForwardedHeaders`, autenticación JWT Bearer, rate limiting, Swagger/OpenAPI, Serilog, CORS, localization (`es-AR`) y `/health`.

## Stack y estructura del frontend (`rentura-client`)

El frontend está implementado en **React 19 + TypeScript estricto (`strict: true`) + Vite 8 + Tailwind CSS v4** siguiendo **Screaming Architecture** y **Atomic Design**:

- `src/app/`: contexto global de sesión y cultura (`AppContext`), rutas protegidas por rol (`ProtectedRoute`, `routeConfig`) y layouts (`RootLayout`, `WorkspaceLayout`).
- `src/shared/`: primitivas UI accesibles (React 19 con `ref` como prop, sin `forwardRef`), cliente HTTP `apiClient` con interceptor de refresco automático de JWT ante `401`, extractor centralizado de errores (`getApiErrorMessage`), persistencia de sesión (`sessionStorage`) y utilidades de formato `es-AR`.
- `src/features/<feature>/`: cada módulo separa lógica pura (`domain/` sin React), componentes de UI (`components/`), estado y efectos (`hooks/`), acceso HTTP (`infrastructure/`) y composición de pantalla (`pages/`).

## Bounded contexts

- **Organizations & Identity:** organizaciones, usuarios, membresías, roles (`OWNER` / `TENANT`), refresh tokens y sesiones.
- **Properties:** propiedades, unidades (`Unit`), estados y alquileres base.
- **Leasing:** contratos (`Lease`), depósitos, vencimientos e índices de ajuste.
- **Tenants:** gestión de inquilinos e invitaciones (`TenantInvitation`).
- **Payments:** cargos (`RentalPayment`), pagos, cancelaciones y futura integración con Mercado Pago.
- **Maintenance:** tickets (`MaintenanceTicket`), presupuestos (`MaintenanceQuote`), aprobaciones y transiciones de estado.
- **Dashboard:** resumen operativo y métrico del propietario.

## Multi-tenancy

Toda entidad de negocio pertenece a una organización directa o indirectamente.
`ICurrentUser` (`HttpCurrentUser`) extrae `UserId`, `OrganizationId` y `Role` exclusivamente desde los claims del JWT validado. Cada handler y consulta sobre entidades multi-tenant filtra explícitamente por `OrganizationId` (nunca únicamente por `UserId`).

## Decisiones clave

- PostgreSQL 16 en puerto `5433` con base de datos **`rentura_api`** (desarrollo) y **`rentura_api_tests`** (tests de integración), separadas de la base legacy `rentura`.
- `RenturaDbContext` inyectado directamente en handlers CQRS (ver [ADR-001](adr-001-dotnet-backend-architecture.md)).
- Access token JWT de corta duración (15 minutos) y refresh token opaco rotativo (30 días, hash SHA-256).
- Google OAuth y Mercado Pago permanecen planificados detrás de puertos/adaptadores para etapas posteriores.
- i18n por cultura, con `es-AR` como fallback y enums JSON en `UPPER_SNAKE_CASE`.
- Convenciones detalladas en [`backend-dotnet-conventions.md`](backend-dotnet-conventions.md).
