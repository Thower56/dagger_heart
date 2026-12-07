# Angular frontends

One Angular workspace contains `gm-web` and `player-mobile`. Both use plain Bootstrap CSS;
there is no Ionic UI dependency and no Bootstrap JavaScript plugin setup.

## Commands

```powershell
npm ci
npm run start:gm
# Separate terminal:
npm run start:player
```

The API must also run on `http://localhost:5274`. Development proxies forward `/api` to it.
See the [root setup guide](../README.md) for backend startup and local .NET SDK setup.

```powershell
npm test
npm run build
```

## Folder responsibilities

Each application's `src\app` has:

- `pages`: routed screens and page-specific state.
- `components`: application-specific reusable presentation.
- `services`: application-specific API access or business logic.
- `models`: application-specific TypeScript types.
- `app.routes.ts`: page routes, lazy-loaded by default.
- `app.ts` / `app.html`: application shell only.

Use `shared\components`, `shared\services`, `shared\models`, `shared\config`, and `shared\utils`
at the workspace root for code used by both applications. Import it with `@shared/...`.
The campaign API service and model already live there; empty application folders are reserved
for future app-specific code, not duplicate copies of the shared client.

Generate new code from this workspace directory:

```powershell
npx ng generate component pages/maps --project gm-web
npx ng generate component components/map-toolbar --project gm-web
npx ng generate service services/map --project gm-web
npx ng generate interface models/map --project gm-web
npx ng generate component pages/character --project player-mobile
```

Add a lazy `loadComponent` route for a new page in the appropriate `app.routes.ts`.

## API configuration

The shared `API_BASE_URL` injection token defaults to `/api`. The player overrides it from
`projects\player-mobile\src\environments\environment.ts`; local development uses the corresponding
`environment.development.ts` replacement. Use an absolute HTTPS URL for a future packaged client.
Browser production hosting must forward `/api` to the backend unless this token is overridden.

## Capacitor

`capacitor.config.ts` points to `dist/player-mobile/browser`. Capacitor handles native packaging
without requiring Ionic. See the [root mobile guide](../README.md#mobile-packaging) for prerequisites
and limitations before generating Android or iOS projects.
