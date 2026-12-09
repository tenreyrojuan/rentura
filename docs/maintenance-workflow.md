# Flujo de mantenimiento

## Roles

- El inquilino crea solicitudes para una unidad donde tiene un contrato activo y
  solo consulta las solicitudes que él reportó.
- El propietario consulta las solicitudes de su organización, agrega presupuestos
  y aprueba o rechaza una propuesta.
- Cada ticket incluye una categoría (`PLUMBING`, `ELECTRICAL`, `GAS`,
  `CLIMATE_CONTROL`, `STRUCTURE`, `APPLIANCE`, `COMMON_AREA`, `OTHER`) y
  prioridad (`LOW`, `NORMAL`, `HIGH`, `EMERGENCY`).
- Solo el propietario puede cambiar estados o decidir presupuestos; la API vuelve
  a verificar el rol, además de ocultar controles en la interfaz.
- La responsabilidad de pago no se deduce automáticamente: las partes la
  resuelven caso por caso. Los proveedores son datos cargados por el propietario,
  no usuarios con acceso a Rentura.
- No se envían correos por este flujo; por ahora solo se emiten eventos internos.

## Estados

`OPEN → IN_PROGRESS → WAITING_QUOTE → APPROVED → IN_PROGRESS → RESOLVED`

Un ticket también puede cancelarse antes de su resolución. Se pueden rechazar
presupuestos y agregar alternativas. Una propuesta aprobada registra quién la
aprobó y cuándo; la aprobación y el cambio a `APPROVED` se guardan en una
transacción.

## API

- `GET /api/maintenance/tickets`
- `POST /api/maintenance/tickets`
- `POST /api/maintenance/tickets/:ticketId/quotes` (propietario)
- `PATCH /api/maintenance/tickets/quotes/:quoteId/decision` (propietario)
- `PATCH /api/maintenance/tickets/:ticketId/status` (propietario)

La creación y decisión emiten eventos de dominio para permitir agregar auditoría,
email o integraciones sin acoplarlas al caso de uso.

## Fotos

No son obligatorias en el flujo inicial. Pueden acelerar el diagnóstico remoto,
ayudar a cotizar antes de una visita y dejar evidencia antes/después. Conviene
agregarlas como opcionales cuando definamos retención, permisos de acceso,
almacenamiento y límites de tamaño/tipo.
