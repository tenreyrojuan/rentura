# Rentura

**Rentura** es una plataforma SaaS multi-tenant para la gestión integral de alquileres residenciales y comerciales, diseñada para conectar **propietarios** e **inquilinos** dentro de organizaciones aisladas. Centraliza inmuebles, unidades, contratos con reglas de actualización (`ICL`, `IPC`, `Casa Propia`), cobros en pesos (`ARS`), servicios y tickets de mantenimiento con aprobación de presupuestos.

---

## Funcionalidades principales

- **Multi-tenancy y control por rol:** aislamiento estricto por organización (`OrganizationId` tomado del JWT firmado) con accesos diferenciados para **Propietario (`OWNER`)** e **Inquilino (`TENANT`)**.
- **Propiedades y unidades:** administración de cartera, estados de ocupación (`AVAILABLE`, `OCCUPIED`, `MAINTENANCE`, `INACTIVE`) y validaciones ante contratos vigentes o tickets abiertos.
- **Contratos de alquiler (Leasing):** fechas, depósito, día de vencimiento (1–28), índice de ajuste, periodicidad, redondeo, control de solapamientos y ocupación/liberación automática de la unidad.
- **Invitación de inquilinos:** acceso por invitación con enlace personal de un solo uso, token opaco hasheado con SHA-256 y expiración automática a los 7 días.
- **Cobros y servicios:** cargos de alquiler, depósito, mantenimiento y servicios (como EDET, SAT o Naturgy NOA) por período y comprobante, detección de vencidos y registro de pagos.
- **Mantenimiento con presupuestos:** apertura de tickets por propietarios o inquilinos, transiciones de estado validadas en dominio y flujo de aprobación/rechazo de presupuestos de proveedores.
- **Dashboard operativo:** ocupación por propiedad, cobros pendientes, tickets abiertos e historial de ingresos acreditados de los últimos 6 meses.

---

## Arquitectura y stack

### Backend (`rentura-api/`)
- **.NET 10 + C#** con **Clean Architecture** separada por proyectos (`SharedKernel`, `Domain`, `Persistence`, `Application`, `Infrastructure`, `Api`).
- **DDD:** agregados con invariantes y comportamiento (*Tell, Don't Ask*), Value Objects (`Money`, `Email`, `PersonName`, `Address`, `Slug`, `Currency`, `CultureCode`), Strongly Typed IDs con conversión implícita a `Guid`, Domain Events y patrón `Result` / `Guard`.
- **CQRS propio (sin librerías externas):** `ICommand` / `IQuery`, handlers dedicados y decoradores GoF de logging registrados con **Scrutor**.
- **Persistencia:** **EF Core 10** + **PostgreSQL** (`Npgsql`), inyección directa de `RenturaDbContext` en handlers, convenciones `snake_case`, `ComplexProperty` y migraciones automatizadas (`rentura-api/scripts/`).
- **Seguridad y observabilidad:** Minimal APIs (`IEndpoint`), **JWT Bearer** (15 min) + **Refresh Tokens opacos rotativos** (30 días, SHA-256 en DB), **Rate Limiting** nativo, **Serilog** con `X-Correlation-Id`, `ProblemDetails`, `ForwardedHeaders` y **Swagger/OpenAPI**.
- **Tests:** 278 pruebas automatizadas (`Domain.UnitTests`, `Application.UnitTests`, `Architecture.Tests` por reflexión y `Api.IntegrationTests` contra PostgreSQL real) con `TreatWarningsAsErrors` y reglas de ordenamiento de `StyleCop.Analyzers`.

### Frontend (`rentura-client/`)
- **React 19**, **Vite 8**, **Tailwind CSS 4**, **React Hook Form**, **React Router** y **Axios** (con interceptores de refresco automático de sesión ante `401`).
- Tipografía autoalojada (**Fraunces** + **Plus Jakarta Sans**), diseño responsive y arquitectura orientada a funcionalidades (`src/features/`).

---

## Estructura del repositorio

```text
rentura-worskpace/
├── rentura-api/           # Solución .NET 10 (src/, tests/, scripts/, Dockerfile)
├── rentura-client/        # Frontend React + Vite + Tailwind CSS
├── design-system/         # Sistema visual y tokens de marca
├── docs/                  # Arquitectura, contrato API, ADR y guías de deploy
└── compose.yaml           # PostgreSQL 16 local (puerto 5433)
```

---

## Inicio rápido en local

### Requisitos
- [.NET 10 SDK](https://dotnet.microsoft.com/) (`10.0.115` o superior)
- [Node.js](https://nodejs.org/) `20+` / `24`
- Docker + Docker Compose

### 1. Base de datos (PostgreSQL)
```bash
docker compose up -d postgres
docker compose exec -T postgres psql -U postgres -c "CREATE DATABASE rentura_api;"
docker compose exec -T postgres psql -U postgres -c "CREATE DATABASE rentura_api_tests;"
```

### 2. Backend (`rentura-api`)
```bash
cd rentura-api
dotnet user-secrets --project src/Rentura.Api set "Jwt:SigningKey" "$(openssl rand -base64 48)"
dotnet run --project src/Rentura.Api
```
En `Development`, la API aplica migraciones y ejecuta `DemoDataSeeder` automáticamente al iniciar.
- API: `http://localhost:3000/api`
- Swagger UI: `http://localhost:3000/swagger`
- Health check: `http://localhost:3000/health`

### 3. Frontend (`rentura-client`)
```bash
cd rentura-client
cp .env.example .env
npm install
npm run dev
```
- App web: `http://localhost:5173`

*(Para mostrar las tarjetas de acceso rápido en `/login`, definí `VITE_SHOW_DEMO_CREDENTIALS=true` junto con las credenciales demo en `.env`.)*

---

## Tests y verificación

```bash
# Backend (build + 278 tests: unitarios, arquitectura e integración con PostgreSQL)
cd rentura-api
dotnet build Rentura.slnx
dotnet test Rentura.slnx --no-build

# Frontend (lint + build de producción)
cd rentura-client
npm run lint
npm run build
```

---

## Documentación adicional

- [Arquitectura general](docs/architecture.md)
- [ADR-001 — Decisiones de arquitectura backend .NET](docs/adr-001-dotnet-backend-architecture.md)
- [Convenciones del backend .NET](docs/backend-dotnet-conventions.md)
- [Contrato de la API](docs/api-contract.md)
- [Autenticación y sesiones](docs/authentication.md)
- [Guía de demo local](docs/local-demo.md)
- [Guía de despliegue en Azure](docs/azure-deploy.md)
