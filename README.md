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
| POST | `/api/auth/register` | Create an account and return a token |
| POST | `/api/auth/login` | Sign in and return a token |
| GET | `/api/auth/me` | Signed-in account |
| GET | `/api/campaigns` | Campaigns the caller belongs to, with their role, ordered by name |
| GET | `/api/campaigns/{id}` | Campaign, or 404 for non-members |
| POST | `/api/campaigns` | Create campaign (caller becomes GM), return 201 and a Location header |
| PUT | `/api/campaigns/{id}` | GM: edit name and description (409 while archived) |
| POST | `/api/campaigns/{id}/archive`, `/restore` | GM: archive or restore |
| DELETE | `/api/campaigns/{id}` | GM: soft delete (row kept, hidden from everyone, invite code stops working) |
| POST | `/api/campaigns/{id}/invite-code` | GM: replace the invite code |
| POST | `/api/campaigns/join` | Join as a player with `{ "inviteCode": "..." }` |
| GET | `/api/campaigns/{id}/members` | Members; emails are included only for the GM |
| DELETE | `/api/campaigns/{id}/members/{playerId}` | GM removes a player, or a player leaves |
| GET | `/api/campaigns/{id}/maps` | Maps; players see only revealed ones |
| POST | `/api/campaigns/{id}/maps` | GM: upload a map (multipart `file`, optional `name`; PNG/JPEG/WebP up to 20 MB) |
| PATCH | `/api/campaigns/{id}/maps/{mapId}` | GM: rename or reveal/hide (`name`, `isRevealed`) |
| DELETE | `/api/campaigns/{id}/maps/{mapId}` | GM: delete the map and its file |
| GET | `/api/campaigns/{id}/maps/{mapId}/image` | The map image (players: revealed maps only) |
| GET | `/api/campaigns/{id}/characters` | Character summaries for every member |
| POST | `/api/campaigns/{id}/characters` | Create the caller's character (one per member; 409 otherwise) |
| GET, PUT, DELETE | `/api/campaigns/{id}/characters/{characterId}` | Full sheet; owner or GM only |
| GET, POST | `/api/campaigns/{id}/characters/{characterId}/items` | Inventory; owner or GM only |
| PUT, DELETE | `/api/campaigns/{id}/characters/{characterId}/items/{itemId}` | Edit or remove an item; owner or GM only |
| GET | `/api/campaigns/{id}/quests` | Quests; players see only those marked visible |
| POST, PUT, DELETE | `/api/campaigns/{id}/quests[/{questId}]` | GM: manage quests |
| GET | `/api/campaigns/{id}/lore` | Lore; players see `all` entries and `selected` ones unlocked for them |
| POST, PUT, DELETE | `/api/campaigns/{id}/lore[/{loreId}]` | GM: manage lore and its visibility (`gm`, `all`, `selected` + `playerIds`) |
| GET | `/api/campaigns/{id}/messages?after=&limit=` | Campaign chat history, oldest first (limit 1-100, default 50) |
| POST | `/api/campaigns/{id}/messages` | Send a chat message |

All campaign routes require a `Bearer` token. Non-members get 404 rather than 403 so campaign
ids cannot be probed. Only the GM receives the invite code. Roles serialize as `"gm"` / `"player"`.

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

Create the containing directory first when using a custom location.

Uploaded map images are stored under `src\DaggerHeart.Api\App_Data\uploads` (also ignored by Git),
or wherever `Storage__UploadsPath` points. Uploads are identified by their content, not their file
name, and are served only to the campaign's GM. Back up the database and the uploads folder together,
while the API is stopped.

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

- **Local only:** both apps open on a sign-in/register landing page, and campaigns are visible only to
  their members. The backend still refuses to start outside Development: it has no HTTPS or
  production configuration yet. Without `Jwt:SigningKey` configured, a random key is generated at
  startup, so everyone is signed out whenever the API restarts.
- The session token is kept in the browser's localStorage. Joining by invite code and managing
  members are available in the API but have no screens yet. Character ownership comes with
  character sheets.
- Next features: map uploads and markers, NPCs, organizations, character sheets, inventory,
  selective lore sharing, then persistent SignalR chat/presence.
- No game rules text or artwork is bundled.
- The scaffold currently reports development-tool dependency advisories. Production-only
  dependency audit is clean at setup; do not apply forced major-version downgrades as a shortcut.
