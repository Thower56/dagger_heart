# Daggerheart project checklist

This checklist covers the requested GM web app, player mobile app, and shared backend.
Checked items are implemented in the starter; unchecked items remain to be built or verified.

## Foundation

- [x] ASP.NET Core backend using controllers.
- [x] Entity Framework Core with SQLite and an initial migration.
- [x] Angular GM web app.
- [x] Angular player app with a mobile-friendly Bootstrap layout.
- [x] Bootstrap styling instead of Ionic.
- [x] Frontend folders for pages, components, services, and models.
- [x] Shared API client, models, and reusable components.
- [x] Lazy-loaded campaign pages.
- [x] Create and list campaigns with database persistence.
- [x] Backend integration tests and frontend unit tests.
- [x] Capacitor configuration for future native mobile packaging.
- [x] Yarn configuration and shortcuts for both frontends.
- [x] Ignore rules for backend, frontends, databases, and native build files.
- [x] Local setup documentation.
- [x] Complete the initial Yarn install and generate/commit the Yarn lockfile.
- [x] Verify immutable Yarn installation, tests, and both production builds.

## 1. Accounts, campaigns, and permissions

- [x] GM and player sign-in/sign-out.
- [ ] Invite players to a campaign and manage campaign membership.
- [ ] Assign GM/player roles and character ownership.
- [ ] Enforce permissions in backend controllers, file downloads, and real-time messages.
- [ ] Support GM-only, all-player, and selected-player visibility.
- [ ] Prevent GM secrets from appearing in player responses.
- [ ] Edit and archive campaigns.

## 2. GM map dashboard

- [ ] Make an interactive map the main GM dashboard.
- [ ] Upload world, region, town, and building maps.
- [ ] Use Leaflet for uploaded fantasy maps and marker navigation.
- [x] Pan and zoom maps.
- [ ] Add, move, edit, and remove map markers.
- [ ] Link markers to locations, NPCs, organizations, notes, and events.
- [ ] Open marker details in a side panel.
- [ ] Link a town marker to its detailed town map.
- [ ] Organize locations into world/region/town/building relationships.
- [ ] Filter markers by category.
- [ ] Hide unrevealed locations and markers from players.
- [ ] Display upcoming events, session notes, and online players beside the map.
- [x] Validate uploads and restrict access to private maps and images.

## 3. Locations, cities, and world notes

- [ ] Create and edit cities, towns, and other locations.
- [ ] Add descriptions, notes, lore, and GM secrets to locations.
- [ ] Associate NPCs, organizations, and events with locations.
- [ ] Add general campaign notes.
- [ ] Link related world records together.
- [ ] Search and filter world records.

## 4. NPCs

- [ ] Create and edit NPC profiles.
- [ ] Add portraits, descriptions, roles, and notes.
- [ ] Track an NPC's current location.
- [ ] Track affiliations and relationships.
- [ ] Separate player-visible information from GM secrets.

## 5. Organizations and antagonists

- [ ] Create organization pages for factions and antagonists.
- [ ] Record descriptions, notes, and secrets.
- [ ] Track goals, plans, and resources.
- [ ] Track headquarters, current locations, and operating areas.
- [ ] Add NPC members and their ranks.
- [ ] Allow an NPC to belong to multiple organizations.
- [ ] Define reporting relationships within each organization.
- [ ] Display and edit an organization hierarchy tree.
- [ ] Track alliances and rivalries separately from the reporting tree.
- [ ] Link organizations to related locations and events.

## 6. Events and sessions

- [ ] Create and edit campaign events.
- [ ] Associate events with locations, NPCs, organizations, and players.
- [ ] Track planned, active, and completed events and their consequences.
- [ ] Support in-world dates and a campaign timeline.
- [ ] Prepare session notes and upcoming events.
- [ ] Record session recaps.
- [ ] Share selected events and recaps with players.

## 7. Characters and inventory

- [ ] Create Daggerheart character sheets.
- [ ] Let players view and edit their own characters.
- [ ] Let the GM inspect and manage campaign characters.
- [ ] Define which character information other players may see.
- [ ] Track character resources and progression.
- [ ] Create item records and character inventory entries.
- [ ] Add, remove, and update inventory quantities.
- [ ] Track equipment and equipped items.
- [ ] Make character and inventory screens usable on phones.
- [ ] Validate character and inventory changes on the server.

## 8. Lore and discovery

- [ ] Create and edit lore entries.
- [ ] Link lore to locations, NPCs, organizations, and events.
- [ ] Unlock lore for the whole party or selected players.
- [ ] Let players browse only the lore they can access.
- [ ] Notify players when new lore is unlocked.
- [ ] Share selected maps and locations with players.

## 9. Chat and online presence

- [ ] Add SignalR to the backend and both clients.
- [ ] Show online players in a campaign.
- [ ] Handle multiple connections per user and offline timeouts.
- [ ] Add persistent campaign group chat.
- [ ] Add private GM-to-player conversations.
- [ ] Restrict conversations to their authorized members.
- [ ] Persist messages before broadcasting them.
- [ ] Load message history and recover missed messages after reconnecting.
- [ ] Show new-message notifications.

## 10. Player mobile app

- [ ] Provide player navigation for character, inventory, lore, and chat.
- [ ] Add player sign-in and campaign selection.
- [ ] Test forms and layouts on real phones.
- [ ] Configure a device-reachable HTTPS API URL.
- [ ] Configure explicit allowed origins for packaged mobile clients.
- [ ] Generate and test the Android Capacitor project.
- [ ] Generate and test the iOS Capacitor project on macOS, if needed.
- [ ] Document native build, signing, and installation steps.

## 11. Optional minigames

- [ ] Design a chest-unlocking minigame.
- [ ] Let the GM start an attempt and choose who can participate.
- [ ] Validate attempts and outcomes on the server.
- [ ] Award items or unlock content only after server validation.
- [ ] Prevent duplicate rewards and replayed attempts.

## 12. Readiness for actual play

- [ ] Test GM-only and selected-player access boundaries.
- [ ] Test character ownership and inventory changes.
- [ ] Test map marker positions across desktop and mobile layouts.
- [ ] Test chat reconnection and message recovery.
- [ ] Add backup and restore for SQLite and uploaded files.
- [ ] Verify a restore before relying on the app for an event.
- [ ] Add production configuration, HTTPS, and useful error reporting.
- [ ] Remove the Development-only startup restriction only after authentication and authorization work.
- [ ] Deploy somewhere reachable by players' devices.
- [ ] Review dependency advisories and keep dependencies updated.
- [ ] Check applicable licensing before distributing Daggerheart rules text or artwork.
- [ ] Run a complete rehearsal session with the GM and player apps.

## Later decisions

- [ ] Decide whether advanced map animation or token effects justify PixiJS.
- [ ] Decide whether offline editing is needed; plan synchronization explicitly before adding it.
- [ ] Decide whether native app distribution is necessary beyond the mobile-friendly web app.
