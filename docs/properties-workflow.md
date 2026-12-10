# Propiedades y unidades

El propietario puede crear, consultar, editar y archivar propiedades y unidades
de su organización. Archivar es reversible y conserva referencias históricas:

- No se archiva una propiedad con contratos vigentes.
- No se archiva una unidad con contrato vigente o ticket de mantenimiento abierto.
- La condición `OCCUPIED` se deriva del contrato; no se puede asignar a mano.
- Las propiedades y unidades archivadas se pueden consultar y reactivar.

Endpoints:

- `GET/POST /api/properties`
- `GET/PATCH/DELETE /api/properties/:propertyId`
- `GET/POST /api/properties/:propertyId/units`
- `PATCH/DELETE /api/units/:unitId`

Todas las operaciones requieren rol de propietario y limitan lecturas/escrituras
al claim `organization_id` del access token.
