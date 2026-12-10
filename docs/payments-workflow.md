# Cargos y pagos manuales

- El propietario crea cargos vinculados a contratos vigentes y registra el pago
  cuando lo recibe. Rentura no procesa dinero ni realiza cobros automáticos.
- Los cargos de alquiler se registran por período `AAAA-MM`; la fecha de
  vencimiento se calcula usando el día configurado en el contrato (10 por
  defecto).
- Servicios, depósitos, mantenimiento y otros cargos admiten fecha de
  vencimiento manual. Los servicios contemplan EDET, SAT y Naturgy NOA.
- El propietario puede editar o cancelar cargos pendientes y marcar uno como
  recibido con una referencia opcional. Un pago recibido se conserva para
  auditoría.
- El inquilino consulta solo los cargos asociados a sus contratos; no puede
  editarlos ni pagarlos dentro de la app.
- Mercado Pago queda desacoplado para una iteración posterior.

API:

- `GET /api/payments` (propietario ve la organización; inquilino solo sus cargos)
- `POST /api/payments` (propietario)
- `PATCH /api/payments/:paymentId` (propietario; solo pendientes)
- `POST /api/payments/:paymentId/mark-paid` (propietario)
- `DELETE /api/payments/:paymentId` (cancelación lógica auditable a `CANCELLED`, solo pendientes)
