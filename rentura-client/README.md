# Rentura Client (React 19 + TypeScript)

Frontend web de **Rentura**, construido con **React 19**, **TypeScript estricto (`strict: true`)**, **Vite 8** y **Tailwind CSS v4**.

## Estructura

```text
src/
├── app/                   # Contexto global (AppContext), rutas protegidas y layouts
├── shared/                # Primitivas UI (sin forwardRef), cliente Axios, sesión y formato es-AR
└── features/              # Screaming Architecture por dominio funcional
    ├── auth/
    ├── contracts/
    ├── dashboard/
    ├── home/
    ├── maintenance/
    ├── payments/
    ├── properties/
    └── tenants/
```

Cada feature principal separa responsabilidades en:
- `domain/`: lógica pura, reglas de estado, formateadores y normalización de payloads (TypeScript puro sin React).
- `components/`: formularios, tarjetas y listas componibles.
- `hooks/`: estado y efectos sobre servicios.
- `infrastructure/`: llamadas HTTP contra `rentura-api` usando `apiClient`.
- `pages/`: composición delgada de la pantalla.

## Requisitos y configuración

- Node.js `20+` o `24` (Vite 8 requiere Node >= 20).
- Copiar `.env.example` a `.env` y configurar `VITE_API_URL` (por defecto `http://localhost:3000/api`).
- Para activar las tarjetas de autocompletado demo en `/login`, definir `VITE_SHOW_DEMO_CREDENTIALS="true"` y las variables `VITE_DEMO_*`.

## Comandos

```bash
npm install
npm run dev                        # Servidor de desarrollo (http://localhost:5173)
npm run typecheck                  # Verificación TypeScript (tsc --noEmit)
npm run lint -- --max-warnings=0   # ESLint + typescript-eslint + React Hooks
npm run build                      # Typecheck + build de producción (dist/)
npm run format                     # Formateo con Prettier
```
