# Autenticación y autorización

- `POST /api/auth/login` autentica correo, contraseña (`AspNetPasswordHasher` usando `PasswordHasher<object>`) y perfil elegido (`OWNER` o `TENANT`).
- El acceso requiere una membresía `ACTIVE` en una organización con ese rol.
- La clave de firma `Jwt:SigningKey` (mínimo 32 bytes) es obligatoria al arrancar (`JwtOptionsValidator` con `ValidateOnStart()`) y se configura mediante `dotnet user-secrets` o la variable de entorno `Jwt__SigningKey`; nunca se almacena en `appsettings.json`.
- La API emite un access token JWT (15 minutos, `MapInboundClaims = false`) con claims `sub`, `organization_id` y `role` (`OWNER` o `TENANT`), junto con un refresh token opaco de 64 bytes en Base64Url (vigencia 30 días).
- Los refresh tokens se persisten en PostgreSQL (`refresh_tokens`) exclusivamente como hash SHA-256 hex, nunca en texto plano.
- `POST /api/auth/refresh` verifica y revoca atómicamente el token vigente mediante rotación; `POST /api/auth/logout` revoca el refresh token actual.
- Endpoints protegidos exigen token Bearer válido (`Owner`, `Tenant` o `Member`). `HttpCurrentUser` lee `organization_id` y `role` del JWT validado, nunca de headers manipulables. Las respuestas `401` y `403` devuelven `ProblemDetails` con `message` en español y `code`.
- Los endpoints `/api/auth/login`, `/api/auth/refresh` y `/api/tenant-invitations/accept` aplican la política de rate limiting `"auth"` (10 req/min por IP), además del limiter global (100 req/min por usuario o IP), respondiendo `429 Too Many Requests` en formato `ProblemDetails` con `message`.
- El propietario puede invitar inquilinos por correo (`POST /api/tenants/invitations`). El token aleatorio se almacena como hash SHA-256 y vence a los 7 días.
- El envío de correos usa el patrón Strategy (`IEmailSender` devuelve `EmailDeliveryResult(IsSimulated)` y `IClientUrlProvider` resuelve `Client:Url`): en desarrollo sin `Smtp:Host`, `DevelopmentLogEmailSender` simula el envío y la API devuelve `emailSent: false` con `inviteUrl`; fuera de desarrollo `SmtpOptionsValidator` exige `Smtp:Host` al iniciar.
- `POST /api/tenant-invitations/accept` crea el usuario si no existe (exigiendo contraseña de 8–128 caracteres) o activa/crea la membresía `TENANT` en la organización dentro de una transacción.
- Serilog nunca registra tokens JWT, refresh tokens, contraseñas ni cuerpos de login/refresh.
- El frontend persiste access/refresh tokens en `localStorage` según la decisión del producto. Esto es vulnerable a robo ante XSS; la CSP, sanitización, dependencias y revisión de scripts deben tratarse como controles prioritarios.

La creación pública de organizaciones, recuperación de contraseña, selección/cambio de organización y Google OAuth requieren definir sus flujos antes de implementarlos.
