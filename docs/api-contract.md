# Contrato Completo de la API de Rentura

> Documento de referencia derivado del backend legacy en NestJS + Prisma (`legacy-nest`), contrastado con los consumidores reales en `rentura-client` y la documentación del workspace (`docs/`). Diseñado para preservar compatibilidad exacta de contrato HTTP/JSON durante la migración a .NET 10.

---

## 1. Convenciones transversales

### 1.1 Prefijo, CORS y puerto base

- **Prefijo global:** todas las rutas de negocio cuelgan de `/api` (`app.setGlobalPrefix('api')`).
- **Puerto por defecto en desarrollo:** `3000` (`http://localhost:3000/api`).
- **CORS:** orígenes permitidos configurados por `CLIENT_URL` (lista separada por comas; por defecto `http://localhost:5173`) con `credentials: true`.

### 1.2 Formato de errores HTTP

- **Legacy NestJS:** devuelve JSON estándar de `HttpException`:
  ```json
  {
    "message": "Mensaje legible en español para el usuario",
    "error": "Bad Request",
    "statusCode": 400
  }
  ```
- **Migración .NET (`ResultExtensions.ToProblem()`):** devuelve `ProblemDetails` (RFC 7807/9457) extendido obligatoriamente con `message` (string en español) y `code` (string de código de error de dominio), ya que `rentura-client` consume exclusivamente `error.response?.data?.message`.
- **Mapeo de códigos HTTP:**
  - `400 Bad Request` — validaciones de entrada o formato inválido.
  - `401 Unauthorized` — token ausente, inválido, vencido o credenciales incorrectas.
  - `403 Forbidden` — rol insuficiente o intento de actuar sobre recurso fuera del alcance del rol.
  - `404 Not Found` — entidad inexistente o perteneciente a otra organización (aislamiento multi-tenant).
  - `409 Conflict` — violación de regla de estado, transición inválida o unicidad (`P2002`).
  - `503 Service Unavailable` — fallo de configuración SMTP en producción (`SmtpInvitationMailer`).

### 1.3 Tipos de datos, fechas, decimales y enums

- **IDs:** strings (`cuid` en legacy; `Guid` serializado como string en .NET). En JSON siempre viajan como `string`.
- **Fechas:** strings ISO 8601 en UTC con milisegundos (`Date.prototype.toISOString()`, ej. `"2026-11-22T00:00:00.000Z"`).
- **Montos decimales:** almacenados en PostgreSQL como `DECIMAL(12, 2)`, serializados en JSON como `number` (en legacy mediante `.toNumber()`, ej. `320000` o `1500.5`).
- **Enums:** siempre serializados en `UPPER_SNAKE_CASE`:
  - `UserRole`: `OWNER` | `TENANT`
  - `MembershipStatus`: `ACTIVE` | `INVITED` | `SUSPENDED`
  - `PropertyStatus`: `ACTIVE` | `INACTIVE`
  - `UnitStatus`: `AVAILABLE` | `OCCUPIED` | `MAINTENANCE` | `INACTIVE`
  - `LeaseStatus`: `DRAFT` | `ACTIVE` | `EXPIRED` | `TERMINATED`
  - `AdjustmentIndex`: `NONE` | `ICL` | `IPC` | `CASA_PROPIA` | `OTHER`
  - `RoundingRule`: `NONE` | `WHOLE_PESO` | `TEN_PESOS` | `HUNDRED_PESOS`
  - `InvitationStatus` (DB): `PENDING` | `ACCEPTED` | `REVOKED`
  - `TenantInvitationState` (DTO API): `PENDING` | `ACCEPTED` | `REVOKED` | `EXPIRED`
  - `PaymentCategory`: `RENT` | `DEPOSIT` | `UTILITY` | `MAINTENANCE` | `OTHER`
  - `PaymentStatus`: `PENDING` | `PAID` | `CANCELLED`
  - `TicketStatus`: `OPEN` | `IN_PROGRESS` | `WAITING_QUOTE` | `APPROVED` | `RESOLVED` | `CANCELLED`
  - `MaintenanceCategory`: `PLUMBING` | `ELECTRICAL` | `GAS` | `CLIMATE_CONTROL` | `STRUCTURE` | `APPLIANCE` | `COMMON_AREA` | `OTHER`
  - `TicketPriority`: `LOW` | `NORMAL` | `HIGH` | `EMERGENCY`
  - `QuoteStatus`: `PENDING` | `APPROVED` | `REJECTED`

### 1.4 Autenticación JWT y extracción de contexto multi-tenant

- **Esquema:** `Authorization: Bearer <accessToken>`.
- **Access Token JWT:**
  - Vigencia: **15 minutos**.
  - Claims del legacy:
    - `sub`: `string` (`userId`)
    - `role`: `UserRole` (`"OWNER"` | `"TENANT"`)
    - `organizationId`: `string`
  - *(Nota de migración .NET: `docs/backend-dotnet-conventions.md` define el claim como `organization_id` en snake_case; el frontend nunca decodifica el JWT sino que lee `user.organizationId` del JSON de `POST /api/auth/login`, por lo que ese cambio interno de claim no rompe `rentura-client`, siempre que `HttpCurrentUser` lea el mismo nombre que emite el generador JWT).*
- **Refresh Token:**
  - En legacy: JWT firmado con `JWT_REFRESH_SECRET` (`{ sub, role, organizationId, type: "refresh" }`), vigencia **30 días**, cuyo hash **SHA-256** (hex) se persiste en `RefreshToken.tokenHash`.
  - En .NET: token opaco aleatorio de 64 bytes en Base64Url, vigencia **30 días**, almacenado como hash SHA-256.
- **Extracción de contexto:** `userId`, `organizationId` y `role` provienen **exclusivamente** del token JWT validado. Nunca se aceptan headers o parámetros externos para suplantar la organización.
- **Errores transversales de guards (`JwtAuthGuard` / `RolesGuard`):**
  - Sin header `Bearer`: `401` `"Inicia sesión para continuar."`
  - Token expirado, malformado o inválido: `401` `"La sesión venció. Inicia sesión nuevamente."` (el código también contempla `"Token de acceso inválido."` si faltan `sub`/`organizationId` o `type === 'refresh'`, aunque el `try/catch` del guard legacy unifica la respuesta en `"La sesión venció. Inicia sesión nuevamente."`).
  - Rol no autorizado para el endpoint: `403` `"No tienes permisos para acceder a este recurso."`

### 1.5 Códigos de estado HTTP en `POST` de acciones

En NestJS todo método `@Post()` sin `@HttpCode(...)` responde **`201 Created`** por defecto (incluyendo acciones como `resend`, `accept` y `mark-paid`). En `rentura-client` (Axios) cualquier código `2xx` es tratado como éxito. Donde corresponda, se indica el código exacto del legacy (`201`) y la convención .NET (`201` al crear recurso / `200` para acciones).

---

## 2. Endpoints por módulo

### 2.1 Auth (`/api/auth`)

#### `POST /api/auth/login`
- **Autorización:** Público.
- **Body (JSON):**
  - `email`: `string` (requerido; se normaliza con `toLowerCase().trim()`).
  - `password`: `string` (requerido).
  - `role`: `UserRole` (`"OWNER"` | `"TENANT"`, requerido).
- **Validaciones:** si falta `email`, `password` o `role` no pertenece a `UserRole` → `400` `"Completa correo, contraseña y perfil."`
- **Selección de membresía:** busca el usuario por `email` y su primera membresía con `status === 'ACTIVE'` y `role === body.role`, ordenada por `createdAt ASC`.
- **Respuesta éxito (`200 OK`):**
  ```json
  {
    "accessToken": "eyJ...",
    "refreshToken": "eyJ...",
    "user": {
      "id": "string",
      "email": "string",
      "name": "string",
      "role": "OWNER",
      "organizationId": "string",
      "organizationName": "string"
    }
  }
  ```
- **Errores:**
  - `400` `"Completa correo, contraseña y perfil."`
  - `401` `"El correo o la contraseña no son correctos."` (usuario inexistente, sin `passwordHash` o contraseña inválida)
  - `401` `"La cuenta no tiene acceso con el perfil seleccionado."` (sin membresía `ACTIVE` para ese `role`)

#### `POST /api/auth/refresh`
- **Autorización:** Público.
- **Body (JSON):**
  - `refreshToken`: `string` (requerido).
- **Validaciones:** si falta `refreshToken` → `400` `"Falta el token de renovación."`
- **Comportamiento:** verifica el token, comprueba en DB que exista su hash SHA-256 con `revokedAt === null`, `expiresAt > now` y `userId === payload.sub`; busca la membresía `ACTIVE` que coincida con `(organizationId, role)` del token; revoca atómicamente el refresh token actual (`updateMany` donde `revokedAt: null` y `expiresAt > now`) y emite un nuevo par `accessToken` + `refreshToken` (rotación).
- **Respuesta éxito (`200 OK`):** idéntica a `POST /api/auth/login`.
- **Errores:**
  - `400` `"Falta el token de renovación."`
  - `401` `"La sesión venció. Inicia sesión nuevamente."` (firma inválida/expirada, token no encontrado, ya revocado, vencido o `userId` distinto)
  - `401` `"Token de renovación inválido."` (en legacy si `payload.type !== 'refresh'`)
  - `401` `"La cuenta ya no tiene una organización activa."`
  - `401` `"La sesión ya fue renovada o cerrada."` (condición de carrera en la revocación)

#### `POST /api/auth/logout`
- **Autorización:** Público.
- **Body (JSON):**
  - `refreshToken`: `string` (opcional; si falta o es vacío devuelve `{ "success": true }` sin error).
- **Comportamiento:** revoca en DB (`revokedAt = now`) el registro cuyo `tokenHash` coincida (si estaba no revocado).
- **Respuesta éxito (`200 OK`):**
  ```json
  { "success": true }
  ```

---

### 2.2 Dashboard (`/api/dashboard`)

#### `GET /api/dashboard/summary`
- **Autorización:** Autenticado, rol `OWNER`.
- **Query params:** ninguno.
- **Respuesta éxito (`200 OK`):**
  ```json
  {
    "stats": {
      "monthlyIncome": 320000,
      "occupancy": 50,
      "pendingPayments": 2,
      "openTickets": 1
    },
    "portfolio": {
      "totalUnits": 2,
      "occupiedUnits": 1,
      "availableUnits": 1,
      "maintenanceUnits": 0
    },
    "properties": [
      {
        "id": "string",
        "name": "Edificio Demo",
        "address": "Av. Belgrano 1200, San Miguel de Tucumán",
        "units": 2,
        "occupancy": 50
      }
    ],
    "recentActivity": [],
    "incomeHistory": [
      { "month": "2026-07", "amount": 0 },
      { "month": "2026-08", "amount": 0 },
      { "month": "2026-09", "amount": 0 },
      { "month": "2026-10", "amount": 0 },
      { "month": "2026-11", "amount": 0 },
      { "month": "2026-12", "amount": 320000 }
    ]
  }
  ```
- **Ordenamiento:** `properties` se ordena por `createdAt DESC`; `incomeHistory` en orden cronológico ascendente (6 meses: mes actual y 5 anteriores).
- **Errores:** `401`, `403`.

---

### 2.3 Properties y Units (`/api/properties`, `/api/units`)

Todos los endpoints de Properties y Units requieren autenticación y rol **`OWNER`**.

#### `GET /api/properties`
- **Autorización:** `OWNER`.
- **Query params:**
  - `includeInactive`: `"true"` | `"false"` (opcional, por defecto `false`). Solo el valor exacto `"true"` incluye propiedades con `status === 'INACTIVE'`.
- **Ordenamiento:** `createdAt DESC`.
- **Respuesta éxito (`200 OK`):** array de `PropertyListItem`:
  ```json
  [
    {
      "id": "string",
      "name": "Edificio Demo",
      "address": "Av. Belgrano 1200",
      "city": "San Miguel de Tucumán",
      "status": "ACTIVE",
      "units": 2,
      "occupied": 1
    }
  ]
  ```
  - Nota: `units` cuenta las unidades cuyo estado sea distinto de `INACTIVE`; `occupied` cuenta las unidades en estado `OCCUPIED` entre esas unidades activas/mantenimiento/disponibles.

#### `GET /api/properties/:propertyId`
- **Autorización:** `OWNER`.
- **Comportamiento:** busca la propiedad por `(id: propertyId, organizationId)` (incluye propiedades `INACTIVE`).
- **Respuesta éxito (`200 OK`):** objeto `PropertyListItem`.
- **Errores:**
  - `404` `"No encontramos esta propiedad."`

#### `POST /api/properties`
- **Autorización:** `OWNER`.
- **Body (JSON):**
  - `name`: `string` (requerido, `trim()`, longitud `1..120`).
  - `address`: `string` (requerido, `trim()`, longitud `1..255`).
  - `city`: `string` (requerido, `trim()`, longitud `1..120`).
- **Respuesta éxito (`201 Created`):** objeto `PropertyListItem` (con `status: "ACTIVE"`, `units: 0`, `occupied: 0`).
- **Errores:**
  - `400` `"Completa nombre, dirección y ciudad con valores válidos."`

#### `PATCH /api/properties/:propertyId`
- **Autorización:** `OWNER`.
- **Body (JSON):** al menos un campo obligatorio:
  - `name`?: `string` (`trim()`, `1..120`)
  - `address`?: `string` (`trim()`, `1..255`)
  - `city`?: `string` (`trim()`, `1..120`)
  - `status`?: `"ACTIVE"` | `"INACTIVE"`
- **Regla de negocio:** si `status === 'INACTIVE'`, verifica que no haya contratos `ACTIVE` en ninguna unidad de esa propiedad.
- **Respuesta éxito (`200 OK`):** objeto `PropertyListItem`.
- **Errores:**
  - `400` `"Indica al menos un campo para actualizar."`
  - `400` `"El nombre debe tener entre 1 y 120 caracteres."`
  - `400` `"La dirección debe tener entre 1 y 255 caracteres."`
  - `400` `"La ciudad debe tener entre 1 y 120 caracteres."`
  - `400` `"Estado de propiedad inválido."`
  - `404` `"No encontramos esta propiedad."`
  - `409` `"No se puede archivar una propiedad con contratos vigentes."`

#### `DELETE /api/properties/:propertyId`
- **Autorización:** `OWNER`.
- **Comportamiento:** archiva la propiedad fijando `status = 'INACTIVE'` (borrado lógico reversible).
- **Respuesta éxito (`200 OK`):** objeto `PropertyListItem`.
- **Errores:**
  - `404` `"No encontramos esta propiedad."`
  - `409` `"No se puede archivar una propiedad con contratos vigentes."`

#### `GET /api/properties/:propertyId/units`
- **Autorización:** `OWNER`.
- **Query params:**
  - `includeInactive`: `"true"` | `"false"` (opcional, por defecto `false`). Si es `"true"`, incluye unidades con `status === 'INACTIVE'`.
- **Ordenamiento:** `number ASC`.
- **Respuesta éxito (`200 OK`):** array de `UnitListItem`:
  ```json
  [
    {
      "id": "string",
      "number": "2A",
      "monthlyRent": 320000,
      "status": "OCCUPIED"
    }
  ]
  ```
- **Errores:**
  - `404` `"No encontramos esta propiedad."` (si la propiedad no existe o no pertenece a `organizationId`).

#### `POST /api/properties/:propertyId/units`
- **Autorización:** `OWNER`.
- **Body (JSON):**
  - `number`: `string` (requerido, `trim()`, `1..30`).
  - `monthlyRent`: `number` (requerido, finito y `> 0`).
- **Precondición:** la propiedad debe pertenecer a `organizationId` y tener `status === 'ACTIVE'`.
- **Respuesta éxito (`201 Created`):** objeto `UnitListItem` (con `status: "AVAILABLE"`).
- **Errores:**
  - `400` `"El número de unidad debe tener entre 1 y 30 caracteres."`
  - `400` `"El alquiler mensual debe ser mayor a cero."`
  - `404` `"La propiedad no existe o está archivada."`
  - `409` `"Ya existe una unidad con ese número en esta propiedad."` (violación de `@@unique([propertyId, number])`)

#### `PATCH /api/units/:unitId`
- **Autorización:** `OWNER`.
- **Body (JSON):** al menos un campo obligatorio:
  - `number`?: `string` (`trim()`, `1..30`)
  - `monthlyRent`?: `number` (finito y `> 0`)
  - `status`?: `"AVAILABLE"` | `"MAINTENANCE"` | `"INACTIVE"` (NO permite `"OCCUPIED"`).
- **Regla de negocio:** si se envía `status`, la unidad no puede tener contratos `ACTIVE` ni tickets de mantenimiento abiertos (`status NOT IN ['RESOLVED', 'CANCELLED']`).
- **Respuesta éxito (`200 OK`):** objeto `UnitListItem`.
- **Errores:**
  - `400` `"Indica al menos un campo para actualizar."`
  - `400` `"El número de unidad debe tener entre 1 y 30 caracteres."`
  - `400` `"El alquiler mensual debe ser mayor a cero."`
  - `400` `"El estado “ocupada” se gestiona con contratos vigentes."` (cuando se envía `"OCCUPIED"` u otro estado inválido)
  - `404` `"No encontramos esta unidad."`
  - `409` `"No se puede cambiar el estado de una unidad con contrato vigente."`
  - `409` `"Resuelve o cancela los tickets abiertos antes de archivar la unidad."`
  - `409` `"Ya existe una unidad con ese número en esta propiedad."`

#### `DELETE /api/units/:unitId`
- **Autorización:** `OWNER`.
- **Comportamiento:** archiva la unidad (`status = 'INACTIVE'`). Aplica las mismas validaciones de contratos vigentes y tickets abiertos que `PATCH /api/units/:unitId`.
- **Respuesta éxito (`200 OK`):** objeto `UnitListItem`.
- **Errores:** `404` `"No encontramos esta unidad."`, `409` (mismos mensajes de contrato vigente / tickets abiertos).

---

### 2.4 Leases (`/api/leases`)

#### `GET /api/leases`
- **Autorización:** Autenticado (`OWNER` o `TENANT`).
- **Comportamiento en `legacy-nest` (ambigüedad importante):**
  - El controlador no tiene `@Roles(UserRole.OWNER)` y delega en `ListLeaseAgreementsUseCase`.
  - **En `legacy-nest`, `ListLeaseAgreementsUseCase` tiene un retorno anticipado:** `if (actor.role === 'TENANT') return []`.
  - Sin embargo, `PrismaLeaseRepository.listForActor`, el test unitario `list-lease-agreements.use-case.spec.ts` y `rentura-client/src/features/contracts/pages/ContractsPage.jsx` están preparados para que el `TENANT` reciba sus propios contratos (`where: { organizationId, tenantId: userId }`).
  - *Recomendación para implementación:* mantener compatibilidad con `LeaseAgreementView[]`; definir explícitamente si `TENANT` debe recibir sus contratos propios (como espera `ContractsPage.jsx` y el spec) o `[]` (como ejecutaba el stub en runtime del legacy).
- **Ordenamiento:** `endsAt ASC`.
- **Respuesta éxito (`200 OK`):** array de `LeaseAgreementView`:
  ```json
  [
    {
      "id": "string",
      "status": "ACTIVE",
      "startsAt": "2026-10-08T00:00:00.000Z",
      "endsAt": "2027-10-08T00:00:00.000Z",
      "monthlyRent": 320000,
      "deposit": 320000,
      "currency": "ARS",
      "dueDay": 10,
      "adjustmentIndex": "NONE",
      "adjustmentFrequencyMonths": null,
      "roundingRule": "NONE",
      "unit": {
        "id": "string",
        "number": "2A",
        "propertyName": "Edificio Demo",
        "address": "Av. Belgrano 1200",
        "city": "San Miguel de Tucumán"
      },
      "tenant": {
        "id": "string",
        "name": "Sam Inquilino",
        "email": "inquilino@rentura.local"
      }
    }
  ]
  ```

#### `POST /api/leases`
- **Autorización:** `OWNER`.
- **Body (JSON):**
  - `unitId`: `string` (requerido).
  - `tenantId`: `string` (requerido; debe tener membresía `ACTIVE` con rol `TENANT` en la organización).
  - `startsAt`: `string` ISO/fecha válida (requerido).
  - `endsAt`: `string` ISO/fecha válida (requerido; debe ser estrictamente posterior a `startsAt`).
  - `monthlyRent`: `number` (requerido, finito y `> 0`).
  - `deposit`: `number` (opcional, default `0`, finito y `>= 0`).
  - `currency`: `string` (opcional, default `"ARS"`, debe cumplir `/^[A-Z]{3}$/`).
  - `dueDay`: `number` (opcional, default `10`, entero entre `1` y `28`).
  - `adjustmentIndex`: `AdjustmentIndex` (opcional, default `"NONE"`).
  - `adjustmentFrequencyMonths`: `number | null` (opcional, default `null`; obligatorio y en `[1, 2, 3, 4, 6, 12]` si `adjustmentIndex !== 'NONE'`).
  - `roundingRule`: `RoundingRule` (opcional, default `"NONE"`).
  - `status`: `"DRAFT"` | `"ACTIVE"` (opcional, default `"DRAFT"`).
- **Efectos:** si `status === 'ACTIVE'`, valida que no exista otro contrato `ACTIVE` solapado (`startsAt <= input.endsAt && endsAt >= input.startsAt`) en la misma unidad y pasa la unidad a `OCCUPIED` en la misma transacción.
- **Respuesta éxito (`201 Created`):** objeto `LeaseAgreementView`.
- **Errores:**
  - `400` `"Las fechas del contrato no son válidas."`
  - `400` `"El alquiler debe ser mayor a cero."`
  - `400` `"El depósito debe ser cero o mayor."`
  - `400` `"La moneda debe ser un código ISO de tres letras."`
  - `400` `"El día de vencimiento debe estar entre el 1 y el 28."`
  - `400` `"La configuración de ajuste del contrato no es válida."`
  - `400` `"Selecciona una periodicidad válida para el ajuste."`
  - `400` `"Estado inicial de contrato inválido."`
  - `403` `"Solo el propietario puede gestionar contratos."`
  - `404` `"No encontramos una unidad disponible."` (si la unidad está `INACTIVE` o la propiedad está `INACTIVE` o es de otra org)
  - `404` `"El inquilino no pertenece a esta organización."`
  - `409` `"La unidad ya tiene un contrato vigente en esas fechas."`

#### `PATCH /api/leases/:leaseId`
- **Autorización:** `OWNER`.
- **Body (JSON):** al menos un campo obligatorio:
  - `startsAt`?: `string` (si se envía uno de `startsAt`/`endsAt`, deben enviarse ambos y `endsAt > startsAt`)
  - `endsAt`?: `string`
  - `monthlyRent`?: `number` (`> 0`)
  - `deposit`?: `number` (`>= 0`)
  - `currency`?: `string` (`/^[A-Z]{3}$/`)
  - `dueDay`?: `number` (entero `1..28`)
  - `adjustmentIndex`?: `AdjustmentIndex`
  - `adjustmentFrequencyMonths`?: `number | null` (`[1,2,3,4,6,12]` cuando `adjustmentIndex !== 'NONE'`)
  - `roundingRule`?: `RoundingRule`
  - `status`?: `"DRAFT"` | `"ACTIVE"` | `"TERMINATED"` *(nota: el legacy rechaza `"EXPIRED"` aquí; además, si se envían campos de términos junto con `status`, el legacy llama a `validateTerms` que solo permite `DRAFT` o `ACTIVE`)*.
- **Reglas y efectos:**
  - Un contrato ya `TERMINATED` no puede modificarse (`409`).
  - Al pasar de no-`ACTIVE` a `ACTIVE`: valida solapamiento de fechas y marca la unidad como `OCCUPIED`.
  - Al pasar de `ACTIVE` a `TERMINATED`: si la unidad no tiene otro contrato `ACTIVE`, pasa la unidad a `AVAILABLE`.
- **Respuesta éxito (`200 OK`):** objeto `LeaseAgreementView`.
- **Errores:**
  - `400` `"Indica al menos un campo para actualizar."`
  - `400` `"Envía juntas las fechas de inicio y vencimiento."`
  - `400` `"Estado de contrato inválido."` (y demás mensajes de validación de `POST`)
  - `404` `"No encontramos el contrato."`
  - `409` `"Un contrato finalizado no se puede modificar."`
  - `409` `"La unidad ya tiene un contrato vigente en esas fechas."`

#### `DELETE /api/leases/:leaseId`
- **Autorización:** `OWNER`.
- **Comportamiento:** equivale a `PATCH /api/leases/:leaseId` con `{ status: 'TERMINATED' }`. Libera la unidad a `AVAILABLE` si el contrato estaba `ACTIVE` y no hay otro contrato `ACTIVE` en la unidad.
- **Respuesta éxito (`200 OK`):** objeto `LeaseAgreementView`.
- **Errores:** `404` `"No encontramos el contrato."`, `409` `"Un contrato finalizado no se puede modificar."`.

---

### 2.5 Tenants e Invitaciones (`/api/tenants` y `/api/tenant-invitations`)

#### `GET /api/tenants`
- **Autorización:** `OWNER`.
- **Ordenamiento:** membresías `TENANT` de `organizationId` ordenadas por `createdAt DESC`.
- **Respuesta éxito (`200 OK`):** array de `TenantView`:
  ```json
  [
    {
      "id": "string",
      "name": "Sam Inquilino",
      "email": "inquilino@rentura.local",
      "status": "ACTIVE",
      "activeLeaseCount": 1,
      "joinedAt": "2026-11-22T00:00:00.000Z"
    }
  ]
  ```
  - Nota: `id` es `user.id` (no `membership.id`). `activeLeaseCount` cuenta contratos del usuario en esa `organizationId` con `status === 'ACTIVE'`. `joinedAt` es `membership.createdAt`.

#### `PATCH /api/tenants/:tenantId`
- **Autorización:** `OWNER`.
- **Body (JSON):** al menos un campo obligatorio (`tenantId` corresponde a `userId` de la membresía `TENANT` en la organización):
  - `name`?: `string` (`trim()`, `1..120`)
  - `status`?: `"ACTIVE"` | `"SUSPENDED"`
- **Respuesta éxito (`200 OK`):** objeto `TenantView`.
- **Errores:**
  - `400` `"El nombre debe tener entre 1 y 120 caracteres."`
  - `400` `"Estado de inquilino inválido."`
  - `400` `"Indica al menos un campo para actualizar."`
  - `404` `"No encontramos este inquilino."`

#### `DELETE /api/tenants/:tenantId`
- **Autorización:** `OWNER`.
- **Comportamiento:** suspende la membresía (`status = 'SUSPENDED'`). No elimina al usuario ni sus contratos históricos.
- **Respuesta éxito (`200 OK`):** objeto `TenantView`.
- **Errores:** `404` `"No encontramos este inquilino."`.

#### `GET /api/tenants/invitations`
- **Autorización:** `OWNER`.
- **Ordenamiento:** `createdAt DESC`.
- **Respuesta éxito (`200 OK`):** array de `TenantInvitationView`:
  ```json
  [
    {
      "id": "string",
      "name": "Nuevo Inquilino",
      "email": "nuevo@correo.com",
      "status": "PENDING",
      "expiresAt": "2026-11-29T00:00:00.000Z",
      "createdAt": "2026-11-22T00:00:00.000Z"
    }
  ]
  ```
  - Nota: si en DB `status === 'PENDING'` y `expiresAt <= now`, la API devuelve `"status": "EXPIRED"`.

#### `POST /api/tenants/invitations`
- **Autorización:** `OWNER`.
- **Body (JSON):**
  - `name`: `string` (requerido, `trim()`, `1..120`).
  - `email`: `string` (requerido, `trim().toLowerCase()`, `<= 254`, regex `/^[^\s@]+@[^\s@]+\.[^\s@]+$/`).
- **Respuesta éxito (`201 Created`):**
  - Cuando SMTP envió el correo (`emailSent: true`):
    ```json
    {
      "invitation": {
        "id": "string",
        "name": "Nuevo Inquilino",
        "email": "nuevo@correo.com",
        "status": "PENDING",
        "expiresAt": "2026-11-29T00:00:00.000Z",
        "createdAt": "2026-11-22T00:00:00.000Z"
      },
      "emailSent": true
    }
    ```
  - Cuando no hay `SMTP_HOST` en entorno no productivo (`emailSent: false`):
    ```json
    {
      "invitation": { ... },
      "emailSent": false,
      "inviteUrl": "http://localhost:5173/aceptar-invitacion?token=..."
    }
    ```
- **Errores:**
  - `400` `"El nombre debe tener entre 1 y 120 caracteres."`
  - `400` `"Ingresa un correo electrónico válido."`
  - `409` `"Este correo ya tiene acceso como inquilino."` (membresía `TENANT` + `ACTIVE` existente)
  - `409` `"Ya existe una invitación vigente para ese correo."` (invitación `PENDING` con `expiresAt > now`)
  - `503` `"El servicio de correo no está configurado."` (si falta `SMTP_HOST` en `production`) o `"La configuración del servidor de correo no es válida."` / `"Falta configurar MAIL_FROM."`

#### `POST /api/tenants/invitations/:invitationId/resend`
- **Autorización:** `OWNER`.
- **Body:** vacío.
- **Comportamiento:** busca invitación en la org con `status === 'PENDING'` (incluso si ya venció por fecha). Revoca la invitación anterior (`REVOKED`, `revokedAt = now`), crea una nueva con nuevo token aleatorio (32 bytes base64url, guardado como SHA-256) y `expiresAt = now + 7 días`, e intenta enviar el correo.
- **Respuesta éxito (`201 Created` en legacy / `200 OK` aceptado en .NET):** misma forma `{ invitation, emailSent, inviteUrl? }` que `POST /api/tenants/invitations`.
- **Errores:**
  - `404` `"No encontramos una invitación pendiente."`
  - `503` (errores de configuración SMTP si falla mailer).

#### `DELETE /api/tenants/invitations/:invitationId`
- **Autorización:** `OWNER`.
- **Comportamiento:** revoca la invitación `PENDING` de la organización (`status = 'REVOKED'`, `revokedAt = now`).
- **Respuesta éxito (`200 OK`):**
  ```json
  { "success": true }
  ```
- **Errores:**
  - `404` `"No encontramos una invitación pendiente."`

#### `GET /api/tenant-invitations/verify`
- **Autorización:** Público.
- **Query params:**
  - `token`: `string` (requerido, longitud `1..200`).
- **Comportamiento:** calcula SHA-256 de `token`, verifica que exista invitación `PENDING` con `expiresAt > now` y comprueba si existe un `User` con ese `email`.
- **Respuesta éxito (`200 OK`):**
  ```json
  {
    "id": "string",
    "email": "nuevo@correo.com",
    "name": "Nuevo Inquilino",
    "accountExists": false,
    "expiresAt": "2026-11-29T00:00:00.000Z"
  }
  ```
- **Errores:**
  - `400` `"El enlace de invitación no es válido."`
  - `404` `"La invitación venció o ya fue utilizada."`

#### `POST /api/tenant-invitations/accept`
- **Autorización:** Público.
- **Body (JSON):**
  - `token`: `string` (requerido, longitud `1..200`).
  - `password`?: `string` (requerido si `accountExists === false`; longitud `8..128`).
- **Respuesta éxito (`201 Created` en legacy / `200 OK` en .NET):**
  ```json
  { "email": "nuevo@correo.com" }
  ```
- **Errores:**
  - `400` `"El enlace de invitación no es válido."`
  - `400` `"La contraseña debe tener entre 8 y 128 caracteres."`
  - `400` `"Crea una contraseña para activar tu cuenta."`
  - `404` `"La invitación venció o ya fue utilizada."` (al verificar previamente)
  - `409` `"La invitación no existe, venció o ya fue utilizada."` (si cambia concurrentemente dentro de la transacción)
  - `409` `"Debes crear una contraseña para completar la invitación."`
  - `409` `"Esta cuenta ya pertenece a la organización."` (membresía `ACTIVE` existente)

---

### 2.6 Payments (`/api/payments`)

#### `GET /api/payments`
- **Autorización:** Autenticado (`OWNER` ve toda la organización; `TENANT` ve solo cargos de contratos donde `lease.tenantId === userId`).
- **Ordenamiento:** `dueAt DESC, createdAt DESC`.
- **Respuesta éxito (`200 OK`):** array de `PaymentView`:
  ```json
  [
    {
      "id": "string",
      "category": "RENT",
      "provider": "",
      "periodLabel": "2026-12",
      "description": null,
      "amount": 320000,
      "currency": "ARS",
      "dueAt": "2026-12-10T12:00:00.000Z",
      "paidAt": null,
      "reference": null,
      "status": "PENDING",
      "isOverdue": false,
      "leaseId": "string",
      "propertyName": "Edificio Demo",
      "unitNumber": "2A",
      "tenant": {
        "id": "string",
        "name": "Sam Inquilino",
        "email": "inquilino@rentura.local"
      },
      "createdAt": "2026-12-01T10:00:00.000Z"
    }
  ]
  ```
  - `isOverdue`: calculado como `status === 'PENDING' && dueAt < now`.

#### `POST /api/payments`
- **Autorización:** `OWNER`.
- **Body (JSON):**
  - `leaseId`: `string` (requerido; debe corresponder a un contrato `ACTIVE` de `organizationId`).
  - `category`?: `PaymentCategory` (opcional, default `"RENT"`).
  - `provider`?: `string` (default `""`; obligatorio no vacío si `category === 'UTILITY'`; máx 80 caracteres; en UI se usan `"EDET"`, `"SAT"`, `"NATURGY_NOA"`, `"OTHER"`).
  - `periodLabel`: `string` (requerido, `trim()`, `1..80`; si `category === 'RENT'`, debe cumplir `/^(\d{4})-(0[1-9]|1[0-2])$/`).
  - `description`?: `string` (opcional, `trim()`, máx 500 caracteres).
  - `amount`?: `number` (finito y `> 0`; si `category === 'RENT'` y se omite, toma `lease.monthlyRent` automáticamente).
  - `dueAt`?: `string` fecha ISO (ignorado si `category === 'RENT'`, ya que se calcula; obligatorio para las demás categorías).
  - `reference`?: `string` (opcional, `trim()`, máx 120 caracteres).
- **Nota:** `currency` se toma siempre de `lease.currency`. Emite evento interno `payment.charge.created` (`RentChargeCreatedEvent`).
- **Respuesta éxito (`201 Created`):** objeto `PaymentView`.
- **Errores:**
  - `400` `"Selecciona un contrato y especifica el período."`
  - `400` `"Selecciona una categoría de pago válida."`
  - `400` `"Selecciona el servicio para el cargo."`
  - `400` `"El nombre del servicio no puede superar 80 caracteres."`
  - `400` `"El importe debe ser mayor a cero."`
  - `400` `"La descripción no puede superar los 500 caracteres."`
  - `400` `"La referencia no puede superar los 120 caracteres."`
  - `400` `"Para alquileres, el período debe tener formato AAAA-MM."`
  - `400` `"El día de vencimiento no existe en ese período."`
  - `400` `"Indica la fecha de vencimiento del cargo."`
  - `400` `"La fecha de vencimiento no es válida."`
  - `403` `"Solo el propietario puede gestionar cargos."`
  - `404` `"No encontramos un contrato vigente."`
  - `409` `"Ya existe un cargo de esa categoría para ese período."` (violación de `@@unique([leaseId, category, periodLabel, provider])`)

#### `PATCH /api/payments/:paymentId`
- **Autorización:** `OWNER`.
- **Body (JSON):** al menos un campo obligatorio (`status` debe ser `PENDING`):
  - `description`?: `string` (`trim()`, máx 500)
  - `amount`?: `number` (finito y `> 0`)
  - `dueAt`?: `string` fecha ISO válida (si el cargo es `RENT`, `dueAt.getUTCDate()` debe coincidir con `lease.dueDay`)
  - `reference`?: `string` (`trim()`, máx 120)
- **Respuesta éxito (`200 OK`):** objeto `PaymentView`.
- **Errores:**
  - `400` `"Indica al menos un campo para actualizar."`
  - `400` `"La descripción no puede superar los 500 caracteres."`
  - `400` `"La referencia no puede superar los 120 caracteres."`
  - `400` `"El importe debe ser mayor a cero."`
  - `400` `"La fecha de vencimiento no es válida."`
  - `400` `"El vencimiento del alquiler debe respetar el día ${dueDay} del contrato."`
  - `403` `"Solo el propietario puede gestionar cargos."`
  - `404` `"No encontramos este cargo."`
  - `409` `"Solo se pueden editar cargos pendientes."`

#### `POST /api/payments/:paymentId/mark-paid`
- **Autorización:** `OWNER`.
- **Body (JSON):**
  - `reference`?: `string` (`trim()`, máx 120; si no se envía, mantiene la referencia existente).
- **Comportamiento:** pasa el cargo `PENDING` a `PAID`, fija `paidAt = now`, guarda `reference` si se envió y emite evento `payment.charge.paid` (`PaymentMarkedPaidEvent`).
- **Respuesta éxito (`201 Created` en legacy / `200 OK` en .NET):** objeto `PaymentView`.
- **Errores:**
  - `400` `"La referencia no puede superar los 120 caracteres."`
  - `403` `"Solo el propietario puede gestionar cargos."`
  - `404` `"No encontramos este cargo."`
  - `409` `"Solo se puede marcar como recibido un cargo pendiente."`

#### `DELETE /api/payments/:paymentId`
- **Autorización:** `OWNER`.
- **Comportamiento:** cancela un cargo `PENDING` pasando su `status` a `CANCELLED`.
- **Respuesta éxito (`200 OK`):** objeto `PaymentView`.
- **Errores:**
  - `403` `"Solo el propietario puede gestionar cargos."`
  - `404` `"No encontramos este cargo."`
  - `409` `"Solo se pueden cancelar cargos pendientes."`

---

### 2.7 Maintenance (`/api/maintenance/tickets`)

#### `GET /api/maintenance/tickets`
- **Autorización:** Autenticado (`OWNER` o `TENANT`).
- **Alcance:**
  - `OWNER`: todos los tickets de `organizationId` y todas las unidades de propiedades de `organizationId`.
  - `TENANT`: solo tickets donde `reportedById === userId` dentro de `organizationId`, y en `requestableUnits` solo unidades donde tiene un `Lease` con `status === 'ACTIVE'` en `organizationId`.
- **Ordenamiento:**
  - `tickets`: `priority DESC, updatedAt DESC` *(nota: en PostgreSQL/Prisma el orden del enum `TicketPriority` es `LOW < NORMAL < HIGH < EMERGENCY`, por lo que `DESC` ubica primero `EMERGENCY`, luego `HIGH`, `NORMAL`, `LOW`)*.
  - `quotes` dentro de cada ticket: `createdAt DESC`.
  - `requestableUnits`: `property.name ASC, unit.number ASC`.
- **Respuesta éxito (`200 OK`):** objeto envolvente `{ tickets, requestableUnits }`:
  ```json
  {
    "tickets": [
      {
        "id": "string",
        "title": "Revisar calefón de unidad 2A",
        "description": "El agua caliente demora en salir. Solicitud de demostración.",
        "category": "GAS",
        "priority": "NORMAL",
        "status": "OPEN",
        "createdAt": "2026-11-22T00:00:00.000Z",
        "updatedAt": "2026-11-22T00:00:00.000Z",
        "unit": {
          "id": "string",
          "number": "2A",
          "propertyName": "Edificio Demo"
        },
        "quotes": [
          {
            "id": "string",
            "ticketId": "string",
            "vendor": "Gasista Pérez",
            "amount": 45000,
            "notes": "Cambio de diafragma",
            "status": "PENDING",
            "createdAt": "2026-11-22T01:00:00.000Z",
            "approvedAt": null
          }
        ]
      }
    ],
    "requestableUnits": [
      {
        "id": "string",
        "number": "2A",
        "propertyName": "Edificio Demo"
      }
    ]
  }
  ```

#### `POST /api/maintenance/tickets`
- **Autorización:** Autenticado (`OWNER` o `TENANT`).
- **Body (JSON):**
  - `unitId`: `string` (requerido).
  - `title`: `string` (requerido, `trim()`, `1..120`).
  - `description`: `string` (requerido, `trim()`, `1..2000`).
  - `category`?: `MaintenanceCategory` (opcional, default `"OTHER"`).
  - `priority`?: `TicketPriority` (opcional, default `"NORMAL"`).
- **Regla de acceso:** `OWNER` puede reportar en cualquier unidad de su `organizationId`; `TENANT` solo si tiene un `Lease` `ACTIVE` en esa unidad dentro de `organizationId`. Emite evento `maintenance.ticket.created` (`MaintenanceTicketCreatedEvent`).
- **Respuesta éxito (`201 Created`):** objeto `MaintenanceTicketView` (`status: "OPEN"`, `quotes: []`).
- **Errores:**
  - `400` `"Completa unidad, título, descripción, categoría y prioridad con valores válidos."`
  - `403` `"No tienes acceso para crear solicitudes en esa unidad."`

#### `POST /api/maintenance/tickets/:ticketId/quotes`
- **Autorización:** `OWNER`.
- **Body (JSON):**
  - `vendor`: `string` (requerido, `trim()`, `1..120`).
  - `amount`: `number` (requerido, finito y `> 0`).
  - `notes`?: `string` (opcional, `trim()`, máx 1000 caracteres).
- **Precondición y efecto:** el ticket debe pertenecer a `organizationId` y no estar en `RESOLVED` ni `CANCELLED`. Crea la cotización (`status: 'PENDING'`) y actualiza el estado del ticket a `WAITING_QUOTE` en la misma transacción.
- **Respuesta éxito (`201 Created`):** objeto `TicketQuoteView`.
- **Errores:**
  - `400` `"Indica un proveedor y un importe válido."`
  - `400` `"Las notas no pueden superar los 1.000 caracteres."`
  - `403` `"Solo el propietario puede gestionar presupuestos."`
  - `404` `"Ticket no encontrado o ya cerrado."`

#### `PATCH /api/maintenance/tickets/quotes/:quoteId/decision`
- **Autorización:** `OWNER`.
- **Nota sobre la ruta:** NO incluye `:ticketId`; la ruta exacta es `/api/maintenance/tickets/quotes/:quoteId/decision`.
- **Body (JSON):**
  - `decision`: `"APPROVED"` | `"REJECTED"` (requerido).
- **Efectos:**
  - La cotización debe estar en `PENDING` y su ticket no puede estar en `RESOLVED` ni `CANCELLED`.
  - Si `APPROVED`: actualiza la cotización a `APPROVED`, registra `approvedAt = now` y `approvedById = userId`, y cambia el ticket a `APPROVED` en una transacción. No rechaza automáticamente otras cotizaciones pendientes.
  - Si `REJECTED`: actualiza la cotización a `REJECTED` (`approvedAt = null`, `approvedById = null`) y deja intacto el estado del ticket.
  - Emite evento interno `maintenance.quote.decided` (`MaintenanceQuoteDecidedEvent`).
- **Respuesta éxito (`200 OK`):** objeto `TicketQuoteView`.
- **Errores:**
  - `400` `"La decisión debe ser aprobar o rechazar el presupuesto."`
  - `403` `"Solo el propietario puede decidir un presupuesto."`
  - `404` `"No encontramos ese presupuesto en tu organización."`
  - `409` `"Este presupuesto ya tiene una decisión."`

#### `PATCH /api/maintenance/tickets/:ticketId/status`
- **Autorización:** `OWNER`.
- **Body (JSON):**
  - `status`: `"IN_PROGRESS"` | `"WAITING_QUOTE"` | `"RESOLVED"` | `"CANCELLED"` (requerido; `"OPEN"` y `"APPROVED"` están bloqueados en este endpoint).
- **Respuesta éxito (`200 OK`):** objeto `MaintenanceTicketView` (incluyendo `unit` y `quotes` ordenadas por `createdAt DESC`).
- **Errores:**
  - `400` `"Estado de ticket no permitido."`
  - `403` `"Solo el propietario puede cambiar el estado del ticket."`
  - `404` `"No encontramos el ticket en tu organización."`
  - `409` `"Ese cambio de estado no está permitido."`

---

## 3. Reglas de negocio críticas

### 3.1 Máquina de estados de mantenimiento y efectos de presupuestos

Definida en `maintenance/domain/ticket-status.ts`:

| Estado actual | Transiciones permitidas vía `PATCH .../status` |
| --- | --- |
| `OPEN` | `IN_PROGRESS`, `WAITING_QUOTE`, `CANCELLED` |
| `IN_PROGRESS` | `WAITING_QUOTE`, `RESOLVED`, `CANCELLED` |
| `WAITING_QUOTE` | `IN_PROGRESS`, `CANCELLED` |
| `APPROVED` | `IN_PROGRESS`, `CANCELLED` |
| `RESOLVED` | *(estado terminal — ninguna)* |
| `CANCELLED` | *(estado terminal — ninguna)* |

- **Estado `APPROVED`:** no se puede asignar manualmente vía `PATCH .../status` (`400`); solo se alcanza aprobando un presupuesto en `PATCH .../quotes/:quoteId/decision` (en transacción junto con `approvedAt` y `approvedById`).
- **Crear presupuesto (`POST .../quotes`):** permitido en cualquier estado excepto `RESOLVED` y `CANCELLED`; transiciona automáticamente el ticket a `WAITING_QUOTE`.
- **Rechazar presupuesto (`REJECTED`):** no modifica el estado del ticket, permitiendo cargar y aprobar presupuestos alternativos.

### 3.2 Ciclo de vida de unidades, propiedades y contratos

- **Ocupación automática (`OCCUPIED`):**
  - No se puede asignar `OCCUPIED` manualmente desde `PATCH /api/units/:unitId` (`400`).
  - Se asigna automáticamente al crear un contrato con `status = 'ACTIVE'` o al actualizar un contrato a `status = 'ACTIVE'`.
- **Liberación automática (`AVAILABLE`):**
  - Al terminar un contrato (`PATCH /api/leases/:leaseId` con `status = 'TERMINATED'` o `DELETE /api/leases/:leaseId`) que estaba `ACTIVE`, si la unidad no posee otro contrato `ACTIVE`, la unidad vuelve a `AVAILABLE`.
- **Solapamiento de contratos:**
  - Un contrato `ACTIVE` no puede solaparse en `[startsAt, endsAt]` (comparación inclusiva `startsAt <= other.endsAt && endsAt >= other.startsAt`) con otro contrato `ACTIVE` de la misma unidad.
  - Un contrato `TERMINATED` no admite modificaciones (`409`).
- **Restricciones de archivado/borrado:**
  - **Propiedad (`PATCH/DELETE` a `INACTIVE`):** bloqueada si existe algún contrato `ACTIVE` en cualquiera de sus unidades (`409`).
  - **Unidad (`PATCH` de estado o `DELETE` a `INACTIVE`):** bloqueada si la unidad tiene algún contrato `ACTIVE` (`409`) o algún ticket en estado distinto de `RESOLVED`/`CANCELLED` (`409`).
  - **Inquilino (`DELETE`):** solo suspende la membresía (`SUSPENDED`); conserva usuario y contratos.

### 3.3 Reglas de pagos (`payments`)

- **Unicidad:** índice único `(leaseId, category, periodLabel, provider)`. Si ya existe un registro (incluso `CANCELLED`), intentar crear otro con la misma tupla retorna `409 Conflict`.
- **Cargos de alquiler (`category === 'RENT'`):**
  - `periodLabel` debe tener formato `AAAA-MM`.
  - Si `amount` se omite, toma `lease.monthlyRent`.
  - `dueAt` se calcula automáticamente como `Date.UTC(year, month - 1, lease.dueDay, 12)` (`12:00:00.000Z` del `dueDay` del contrato).
  - Al editar `dueAt` de un cargo `RENT`, su día UTC (`getUTCDate()`) debe coincidir con `lease.dueDay`.
- **Cargos de servicios (`category === 'UTILITY'`):** `provider` es obligatorio (ej. `EDET`, `SAT`, `NATURGY_NOA`, `OTHER`).
- **Restricciones por estado y rol:**
  - `currency` siempre se hereda de `lease.currency`.
  - Solo cargos `PENDING` pueden editarse (`PATCH`), marcarse como pagados (`mark-paid`) o cancelarse (`DELETE`).
  - Solo `OWNER` puede crear, editar, marcar como pagado o cancelar; `TENANT` únicamente puede listar (`GET /api/payments`) sus propios cargos.

### 3.4 Invitaciones de inquilinos (`tenants` y `tenant-invitations`)

- **Generación y almacenamiento:** token aleatorio de 32 bytes (`base64url` en legacy; 64 bytes o equivalente seguro en .NET), almacenado exclusivamente como hash **SHA-256** (`tokenHash`). Expiración: **7 días**.
- **Unicidad al invitar:** no permite invitar si el correo ya tiene membresía `TENANT` + `ACTIVE` en la organización, o si ya existe una invitación `PENDING` no expirada (`expiresAt > now`).
- **Envío de correo y enlace manual:**
  - Con SMTP configurado: envía correo HTML/texto y retorna `{ invitation, emailSent: true }`.
  - Sin `SMTP_HOST` en desarrollo: retorna `{ invitation, emailSent: false, inviteUrl }` donde `inviteUrl = ${CLIENT_URL}/aceptar-invitacion?token=...`.
  - Sin `SMTP_HOST` en producción: falla con `503`.
- **Reenvío (`resend`):** solo sobre invitaciones en estado `PENDING` en DB; marca la anterior como `REVOKED` (`revokedAt = now`) y crea una nueva con nuevo token y nueva expiración de 7 días.
- **Revocación (`DELETE`):** marca la invitación `PENDING` como `REVOKED` (`revokedAt = now`).
- **Verificación y aceptación (`verify` / `accept`):**
  - `verify` valida que la invitación esté `PENDING` y `expiresAt > now`, devolviendo `accountExists` según si existe `User` con ese email.
  - `accept` en una transacción:
    - Si el usuario **no existe**: exige `password` (8–128 chars), crea `User` con `email`, `name: invitation.name` y `passwordHash`.
    - Si el usuario **ya existe**: conserva su cuenta; si no tenía `passwordHash` y envió `password`, lo guarda.
    - Membresía en `(organizationId, userId)`: si ya estaba `ACTIVE`, falla con `409`; si existía (`INVITED` o `SUSPENDED`), la actualiza a `role: 'TENANT', status: 'ACTIVE'`; si no existía, la crea `TENANT` + `ACTIVE`.
    - Marca la invitación como `ACCEPTED` (`acceptedAt = now`).

### 3.5 Cálculo de `GET /api/dashboard/summary`

Calculado exclusivamente para `organizationId` del token `OWNER`:
- **`portfolio`:** considera únicamente unidades con `status != 'INACTIVE'` pertenecientes a propiedades con `status == 'ACTIVE'`:
  - `totalUnits`: total de esas unidades.
  - `occupiedUnits`, `availableUnits`, `maintenanceUnits`: conteo por cada `UnitStatus`.
- **`stats`:**
  - `occupancy`: `totalUnits > 0 ? Math.round((occupiedUnits / totalUnits) * 100) : 0`.
  - `openTickets`: conteo de tickets de la org en estados `OPEN`, `IN_PROGRESS` o `WAITING_QUOTE` *(excluye `APPROVED`, `RESOLVED`, `CANCELLED`)*.
  - `pendingPayments`: conteo de pagos de la org con `status == 'PENDING'`.
  - `monthlyIncome`: suma de `amount` de pagos `PAID` cuyo `paidAt` caiga en el mes calendario actual (`YYYY-MM`).
- **`properties`:** propiedades `ACTIVE` de la org ordenadas por `createdAt DESC`. Para cada una: `address = "${property.address}, ${property.city}"`, `units` = cantidad de unidades no `INACTIVE`, `occupancy` = porcentaje redondeado de unidades `OCCUPIED` sobre `units` (`0` si `units === 0`).
- **`incomeHistory`:** exactamente 6 entradas mensuales consecutivas (`YYYY-MM`), desde hace 5 meses hasta el mes actual inclusive, sumando `amount` de pagos `PAID` con `paidAt >= primer día de (mes actual - 5)` agrupados por mes de `paidAt` (`0` en meses sin cobros).
- **`recentActivity`:** arreglo vacío `[]`.

### 3.6 Datos exactos del seed demo (`prisma/seed.js`)

Se ejecuta únicamente fuera de producción (`NODE_ENV !== 'production'` y `DEMO_SEED_ENABLED === 'true'`):

| Entidad | Valores exactos (`prisma/seed.js` + `.env.example`) |
| --- | --- |
| **Organization** | `name`: `"Rentura Demo"`, `slug`: `"rentura-demo"`, `defaultLocale`: `"es-AR"` |
| **User (Owner)** | `email`: `DEMO_OWNER_EMAIL` (`"propietario@rentura.local"`), `password`: `DEMO_OWNER_PASSWORD` (`"Rentura-Owner-2026!"`), `name`: `"Alex Propietario"` |
| **Membership (Owner)** | `role`: `OWNER`, `status`: `ACTIVE` |
| **User (Tenant)** | `email`: `DEMO_TENANT_EMAIL` (`"inquilino@rentura.local"`), `password`: `DEMO_TENANT_PASSWORD` (`"Rentura-Tenant-2026!"`), `name`: `"Sam Inquilino"` |
| **Membership (Tenant)** | `role`: `TENANT`, `status`: `ACTIVE` |
| **Property** | `name`: `"Edificio Demo"`, `address`: `"Av. Belgrano 1200"`, `city`: `"San Miguel de Tucumán"`, `status`: `ACTIVE` |
| **Unit 1** | `number`: `"2A"`, `monthlyRent`: `320000`, `status`: `OCCUPIED` |
| **Unit 2** | `number`: `"3B"`, `monthlyRent`: `350000`, `status`: `AVAILABLE` |
| **Lease** | Unidad `"2A"`, Inquilino `"Sam Inquilino"`, `startsAt`: `now - 2 meses`, `endsAt`: `startsAt + 1 año`, `monthlyRent`: `320000`, `deposit`: `320000`, `currency`: `"ARS"`, `dueDay`: `10`, `adjustmentIndex`: `"NONE"`, `adjustmentFrequencyMonths`: `null`, `roundingRule`: `"NONE"`, `status`: `ACTIVE` |
| **MaintenanceTicket** | Unidad `"2A"`, `reportedBy`: `"Sam Inquilino"`, `title`: `"Revisar calefón de unidad 2A"`, `description`: `"El agua caliente demora en salir. Solicitud de demostración."`, `category`: `"GAS"`, `priority`: `"NORMAL"`, `status`: `"OPEN"` |

*(Nota: `prisma/seed.js` no crea registros de `RentalPayment` ni `TenantInvitation`; si `DemoDataSeeder` en .NET agrega un pago demo según `docs/backend-dotnet-conventions.md`, debe hacerlo de forma idempotente sin alterar los datos base anteriores).*
