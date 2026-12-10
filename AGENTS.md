# Rentura — reglas para agentes

## Producto

Rentura es un SaaS multi-tenant para gestión de rentas. Los usuarios pertenecen a organizaciones y
pueden actuar como propietarios o inquilinos. La interfaz se presenta en español, pero toda la
aplicación debe resolver textos y formatos a partir de la cultura activa (`es-AR` por defecto).

## Arquitectura general

- Frontend: React + TypeScript/JSX, Vite, Tailwind CSS, Atomic Design y Screaming Architecture
  orientada a funcionalidades.
- Backend: .NET 10 + C#, Clean Architecture por proyectos, DDD, CQRS propio, SOLID y DI con Scrutor
  y Serilog.
- Persistencia: PostgreSQL mediante EF Core (`RenturaDbContext` inyectado directamente en handlers,
  sin capa de repositorios) con Value Objects y Strongly Typed IDs. Nunca filtrar datos por `userId`
  ignorando el `organizationId` del contexto.
- Integraciones externas (Google, email y Mercado Pago) deben estar detrás de interfaces/puertos y
  adaptadores reemplazables.
- Los casos de uso (handlers CQRS) orquestan; los endpoints mínimos (`IEndpoint`) traducen HTTP;
  `RenturaDbContext` encapsula la persistencia; el dominio no conoce ASP.NET Core ni EF Core.

## Frontend

- Estructura por feature: `src/app`, `src/shared`, `src/features/<feature>` (separando `domain/`,
  `components/`, `hooks/`, `infrastructure/` y `pages/`).
- Respetar la identidad visual aprobada de Rentura: verde bosque `#123B2E`, bosque profundo
  `#10231B`, negro verdoso `#101713`, verde hoja `#527B44`, fondos cálidos `#F5F6F1` y superficies
  blancas. Extender tokens semánticos existentes; no crear paletas aisladas por pantalla ni usar
  gradientes ajenos a la marca.
- Consultar `design-system/rentura/MASTER.md` antes de crear o retocar pantallas.
- Atomic Design: átomos y moléculas reutilizables; organismos y páginas compuestos por
  props/children. Preferir composición sobre variantes condicionales.
- Axios debe vivir en `shared/infrastructure/http` con interceptores simples para access token,
  refresh y errores.
- Hooks personalizados encapsulan estado y efectos; los servicios encapsulan API.
- Componentes abiertos a extensión, cerrados a modificación. Evitar componentes monolíticos y lógica
  de negocio en JSX.
- Accesibilidad, estados loading/empty/error y diseño responsive son obligatorios.
- Iconografía con Lucide, tamaños/alineación consistentes y sin emojis o glifos como iconos de
  navegación.

## Backend

- Estructura en `rentura-api/src/` por capas de Clean Architecture y bounded contexts:
  `Rentura.SharedKernel`, `Rentura.Domain` (`Organizations`, `Identity`, `Properties`, `Leasing`,
  `Tenants`, `Payments`, `Maintenance`), `Rentura.Persistence` (`RenturaDbContext` y configuraciones
  EF Core), `Rentura.Application` (`Features/<context>/<useCase>`, CQRS propio y decoradores con
  Scrutor), `Rentura.Infrastructure` (adaptadores, opciones, Serilog/email/JWT) y `Rentura.Api`
  (endpoints mínimos y composición).
- Aplicar entidades, value objects, agregados, strongly typed IDs y eventos de dominio cuando
  aporten valor; no crear capas ceremoniales sin comportamiento.
- Usar patrones GRASP y GoF habituales (Factory, Strategy, Adapter, Decorator, Observer/Domain
  Events) solo donde resuelvan un problema real. Inyectar `RenturaDbContext` directamente en
  handlers sin crear repositorios ceremoniales.
- Requests/commands validan entrada; las configuraciones EF Core (`HasConversion`,
  `ComplexProperty`, `.ValueGeneratedNever()`) y proyecciones desacoplan el dominio de PostgreSQL.
- Casos de uso deben ser pequeños, testeables e idempotentes cuando corresponda.
- El contexto de organización (`ICurrentUser`) debe ser explícito en autorización y consultas.
- Respuestas HTTP consistentes y errores de dominio (`Result`/`Error`) traducidos a códigos HTTP con
  `ProblemDetails` incluyendo `message`.

## Calidad y seguridad

- Tests unitarios para dominio y casos de uso; tests de arquitectura e integración real contra
  PostgreSQL para endpoints críticos.
- No incluir secretos en código. Mantener `.env.example` actualizado.
- No registrar tokens, contraseñas ni datos sensibles.
- Cambios idiomáticos: nombres técnicos en inglés; textos de producto en español.
- Antes de agregar una dependencia, comprobar si .NET 10, React o la plataforma ya resuelven el
  problema.

## Trabajo de agentes

Antes de cambiar código, inspeccionar el módulo afectado y respetar cambios existentes. Mantener
commits/cambios pequeños y verificar lint, build y tests relevantes. Documentar decisiones
arquitectónicas importantes en `docs/`.
