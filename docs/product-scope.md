# Alcance funcional y roadmap

## Implementado en la versión actual

- **Organizaciones, usuarios y sesiones:** multi-tenancy estricto por organización, roles `OWNER` y `TENANT`, autenticación JWT con refresh tokens rotativos e invitación de inquilinos por enlace personal con vencimiento a los 7 días.
- **Inmuebles y unidades:** alta, edición, archivado lógico y control de ocupación derivada de contratos.
- **Contratos de alquiler (Leasing):** fechas, depósito, día de vencimiento (1–28), índice de actualización (`ICL`, `IPC`, `Casa Propia`), periodicidad, moneda y regla de redondeo.
- **Cobros y servicios:** cargos manuales por período (`RENT`, `DEPOSIT`, `UTILITY` con soporte para EDET, SAT y Naturgy NOA, `MAINTENANCE`), detección de vencidos, cancelación lógica y registro de pagos recibidos.
- **Mantenimiento:** tickets reportables por propietarios e inquilinos, máquina de estados validada, carga de presupuestos de proveedores y aprobación/rechazo explícito.
- **Dashboard operativo:** cartera de propiedades, distribución de unidades, cobros pendientes, tickets abiertos e historial de ingresos acreditados de los últimos 6 meses consumiendo `GET /api/dashboard/summary`.

## Backlog / iteraciones futuras

- Alta pública de cuenta, selección de plan y cambio entre múltiples organizaciones.
- Comparador entre actualización contractual e IPC, mostrando siempre ambos valores como referencia sin reemplazar automáticamente el importe pactado.
- Adjuntos opcionales (fotos de diagnóstico) en mantenimiento con políticas de almacenamiento y retención.
- Comunicaciones internas y preparación de mensajes para WhatsApp enviados voluntariamente por el propietario.
- PWA con recursos básicos disponibles offline (manteniendo conexión obligatoria para operaciones sensibles).
- Auditoría extendida por usuario/fecha y respaldos automatizados.
- Integraciones externas detrás de adaptadores: Google OAuth y Mercado Pago para suscripciones y cobros.
