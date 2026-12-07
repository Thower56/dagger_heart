# Daggerheart campaign platform

A local-development foundation for three applications:

- ASP.NET Core controller-based API with EF Core and SQLite.
- Angular GM web app with Bootstrap.
- Angular player app with Bootstrap and Capacitor configuration for future native packaging.

The working feature is a shared campaign directory: create campaigns in the GM app and refresh
the player app to see them. Campaigns persist across API restarts.

## Requirements

- .NET 10 SDK.
- Node.js 24 and Yarn 4.19.0 (pinned in the frontend package manifest).

With Corepack installed, run `corepack enable` once to enable the `yarn` command.
The workspace selects its pinned Yarn version automatically. If enabling shims requires
administrator access, use `corepack yarn` in place of `yarn` in the commands below.

During setup, a .NET 10 SDK was installed locally on this Windows machine without replacing
the system SDK. To use it, run this in each backend terminal:

```powershell
$env:DOTNET_ROOT = Join-Path $env:LOCALAPPDATA 'Microsoft\dotnet-sdk-10'
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
dotnet --version
```

On another machine, install the .NET 10 SDK normally.

## Run locally

From the repository root, start the API:

```powershell
dotnet restore DaggerHeart.slnx
dotnet run --project src\DaggerHeart.Api --launch-profile http
```

In a second terminal:

```powershell
Set-Location frontend
yarn install --immutable
yarn start:Gm
```

In a third terminal:

```powershell
Set-Location frontend
yarn start:player
```

| Application | Address |
|---|---|
| API health | http://localhost:5274/api/health |
| GM web app | http://localhost:4200 |
| Player app | http://localhost:4300 |

Both Angular dev servers proxy `/api` requests to the backend. No permissive CORS configuration
is needed for this browser workflow. Use separate terminals to keep all three running.

## Layout

```text
src\DaggerHeart.Api\
  Controllers\              HTTP routes, request handling, response codes
  Data\                     EF Core context and migrations
  Features\Campaigns\       Campaign entity, request/response contracts, limits
tests\DaggerHeart.Api.Tests\ SQLite-backed HTTP integration tests
frontend\
  projects\
    gm-web\src\app\
      pages\campaigns\      Routed GM campaign page and tests
      components\app-header\
      services\             GM-specific services and shared-client tests
      models\               Reserved for GM-only models
      app.routes.ts         Lazy-loaded page routes
    player-mobile\src\app\
      pages\campaigns\      Routed player campaign page and tests
      components\app-header\
      services\             Reserved for player-only services
      models\               Reserved for player-only models
      app.routes.ts         Lazy-loaded page routes
  shared\
    components\campaign-card\
    services\               API client used by both apps
    models\                 Shared API contracts
    config\                 API base URL injection token
    utils\                  Shared error presentation
```

Empty app-specific folders contain `.gitkeep` so Git preserves them. Keep common contracts,
API calls, and reusable UI in `frontend\shared` rather than duplicating them in each app.
See the [frontend guide](frontend/README.md) for generation commands.

## API and database

| Method | Route | Behavior |
|---|---|---|
| GET | `/api/health` | Process health |
| GET | `/api/campaigns` | Campaign directory ordered by name |
| GET | `/api/campaigns/{id}` | Campaign or 404 |
| POST | `/api/campaigns` | Create campaign, return 201 and a Location header |

Create request:

```json
{
  "name": "The Ashen Coast",
  "description": "A story by the sea."
}
```

Names are trimmed and must contain 1-100 characters. Descriptions are optional, trimmed,
and limited to 2000 characters. Invalid fields return a 400 validation problem response.

The API applies EF migrations on startup. By default, the database is
`src\DaggerHeart.Api\App_Data\campaigns.db`, which is ignored by Git.
Override its location through configuration, for example:

```powershell
$env:ConnectionStrings__Campaigns = 'Data Source=C:\DaggerheartData\campaigns.db'
```

Create the containing directory first when using a custom location. Back up the database while
the API is stopped; include uploaded files once uploads are implemented.

For future schema changes:

```powershell
dotnet tool restore
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet ef migrations add YourMigrationName --project src\DaggerHeart.Api --output-dir Data\Migrations
```

## Verify

```powershell
dotnet test DaggerHeart.slnx
Set-Location frontend
yarn test
yarn build
```

The frontend test command runs both applications. Build outputs are under
`frontend\dist\gm-web` and `frontend\dist\player-mobile`.

## Mobile packaging

The player app runs in a mobile-sized browser today. Capacitor is retained independently of
Ionic; Ionic is not installed or required. Native projects have not been generated or tested.

When ready, from `frontend`:

```powershell
yarn build:player
yarn exec cap add android
yarn mobile:sync
yarn mobile:android
```

Android requires Android Studio and the SDK/JDK supported by Capacitor 9. iOS requires macOS
and Xcode; generate it there with `yarn exec cap add ios`.

The default `/api` URL works through the Angular dev proxy, not inside a packaged native app.
Before device deployment, configure an absolute HTTPS API URL in the player's production
environment and implement authentication, authorization, and an explicit CORS origin allowlist
for the native client. Do not expose this unauthenticated development API to a network.

## Deliberate limits and next steps

- **Local only:** no authentication or campaign authorization yet. The backend refuses to start
  outside Development. All campaigns are visible to both clients; do not store secrets.
- Implement accounts, GM/player memberships, and character ownership before real player use.
- Next features: map uploads and markers, NPCs, organizations, character sheets, inventory,
  selective lore sharing, then persistent SignalR chat/presence.
- No game rules text or artwork is bundled.
- The scaffold currently reports development-tool dependency advisories. Production-only
  dependency audit is clean at setup; do not apply forced major-version downgrades as a shortcut.
