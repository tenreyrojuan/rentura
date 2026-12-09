# Alcance funcional derivado del informe AlquiTuc

Estas funciones forman parte del backlog de Rentura y se implementarán por
bounded context, no como lógica dentro de `App.jsx`:

- Alta de cuenta, selección de plan y organizaciones.
- Inmuebles, unidades, inquilinos y contratos.
- Parámetros de actualización: índice, periodicidad, moneda y redondeo.
- Comparador entre actualización contractual e IPC, mostrando siempre ambos
  valores como referencia y sin reemplazar automáticamente el importe pactado.
- Calendario y seguimiento de cobros, pagos pendientes y reportes.
- Fichas manuales de vencimientos y constancias para EDET, SAT y Naturgy NOA.
- Mantenimiento con tickets, presupuestos, proveedores y estados.
- Comunicaciones internas, correo y preparación de mensajes para WhatsApp
  enviados voluntariamente por el propietario.
- PWA con recursos básicos disponibles offline; las operaciones sensibles y
  formularios de pagos/contratos requieren conexión.
- Auditoría por usuario y fecha, permisos por organización y respaldos.
- Mercado Pago como adaptador futuro para suscripciones y cobros.

El dashboard actual usa un adaptador de datos de ejemplo mientras no exista una
organización autenticada. Cuando se configure `rentura.organizationId` y el API
esté disponible, `useDashboard` consume `GET /dashboard/summary`.
