# Angular frontends

One Angular workspace contains `gm-web` and `player-mobile`. Both use plain Bootstrap CSS;
there is no Ionic UI dependency and no Bootstrap JavaScript plugin setup.

## Commands

```powershell
yarn install --immutable
yarn start:Gm
# Separate terminal:
yarn start:player
```

The API must also run on `http://localhost:5274`. Development proxies forward `/api` to it.
See the [root setup guide](../README.md) for backend startup and local .NET SDK setup.

```powershell
yarn test
yarn build
```

Yarn 4.19.0 is pinned in `package.json`. Enable the Yarn shim with `corepack enable`
if needed, or use `corepack yarn` instead of `yarn`. Both apps share one `yarn.lock`
and use regular `node_modules` for Angular and Capacitor compatibility.

| Shortcut | Action |
|---|---|
| `yarn start` / `yarn start:Gm` | Start GM app on port 4200 |
| `yarn start:player` | Start player app on port 4300 |
| `yarn build` | Build both apps |
| `yarn build:Gm` | Build GM app |
| `yarn build:player` | Build player app |
| `yarn test` | Run both test suites once |
| `yarn mobile:sync` | Build player app and sync native projects |

Lowercase `start:gm` and `build:gm` remain available for compatibility.
Run all shortcuts from this `frontend` directory. For dependency changes, use
`yarn add` / `yarn remove` and commit the updated `yarn.lock`; do not generate an npm lockfile.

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
yarn ng generate component pages/maps --project gm-web
yarn ng generate component components/map-toolbar --project gm-web
yarn ng generate service services/map --project gm-web
yarn ng generate interface models/map --project gm-web
yarn ng generate component pages/character --project player-mobile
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
