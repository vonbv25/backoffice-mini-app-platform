# AGENTS.md

## Project

This repository implements a backoffice mini-app platform inspired by Infor OS.

The platform centralizes backoffice applications for business units. Mini-apps are installed by admins, loaded as micro-frontend modules inside the platform shell, and can expose widgets that users place into personal or shared workspaces.

## Core Architecture

Use this architecture unless explicitly instructed otherwise:

- Backend: C# / ASP.NET Core
- Frontend: React + TypeScript + Vite
- Messaging: Kafka
- Database: PostgreSQL
- Database model: separate database per mini-app
- Authentication: central SSO/OIDC
- Authorization: platform-owned permissions
- Mini-app security: short-lived signed app tokens
- Mini-app rendering: micro-frontend module runtime
- Widget rendering: micro-frontend module runtime
- Frontend integration: runtime-loaded remote modules with strict manifest validation
- Cross-module communication: platform event bus and typed contracts
- API communication: HTTPS APIs with signed app tokens

## Coding Agent Operating Rules

Before making changes:

- Read this AGENTS.md.
- Read only the files relevant to the current task.
- Do not scan or rewrite unrelated parts of the repository.
- Do not implement future-iteration features unless explicitly requested.
- Patch the existing implementation instead of rewriting from scratch.
- Keep changes small and task-focused.
- Ask for clarification if a task conflicts with this file.

When implementing a task:

- Implement only the requested task.
- Preserve existing architecture.
- Preserve existing API contracts unless the task explicitly changes them.
- Do not modify backend, auth, Kafka, database, or deployment code for frontend-only tasks.
- Do not modify frontend runtime, routing, or shell layout unless the task explicitly asks for it.
- Do not introduce iframe logic.
- Do not introduce postMessage bridge logic.
- Do not introduce a permanent global sidebar.
- Do not expose tokens to browser storage.
- Do not implement “nice to have” follow-up ideas unless explicitly requested.

When finished:

- Run only the relevant build/test commands for the changed area.
- Summarize changed files.
- Summarize commands run.
- Mention follow-up work separately instead of implementing it.

## Important Security Rules

- Only admins can install mini-apps.
- The Platform Shell must not directly query mini-app databases.
- Mini-app APIs must validate signed short-lived app tokens.
- Micro-frontend modules must not be trusted for authorization decisions.
- Authorization decisions must happen on the server using verified tokens and platform permissions.
- Do not store app tokens in localStorage.
- Do not pass long-lived tokens through URLs.
- Do not pass app tokens through route parameters.
- Keep app tokens in memory only.
- Validate mini-app manifests before installation.
- Validate remote module URLs before loading them.
- Only load remote modules from trusted internal origins.
- Do not execute arbitrary unapproved remote code.
- Use HTTPS APIs for commands.
- Use Kafka only for events/facts that already happened.
- Use CSP and other browser security headers to restrict allowed script/module origins.

## Service Boundaries

### Platform.Api

Owns:

- users
- business units
- teams
- app registry
- app installations
- app permissions
- app library
- widget registry
- workspaces
- workspace sharing
- app token issuing
- audit logs
- notifications

### Platform.Worker

Owns:

- Kafka consumers
- notification creation
- audit projections
- reporting read model updates later

### Procurement.Api

This is the first sample mini-app.

Owns:

- procurement database
- purchase requests
- purchase request items
- procurement approvals
- procurement widget data
- procurement Kafka events

## Frontend Rules

Use React + TypeScript + Vite for the platform shell.

The shell must provide:

- login/session handling
- app launcher
- app marketplace
- app library
- admin app catalog
- micro-frontend module runtime
- remote module loader
- widget library
- workspace builder
- workspace sharing
- notification bell

Mini-app frontends should be built as independently deployable React + TypeScript modules.

Recommended micro-frontend approach:

- Use Vite Module Federation or an equivalent runtime module loading approach.
- Each mini-app exposes one or more remote modules.
- The Platform Shell dynamically loads approved remote modules from the App Registry.
- Mini-app modules receive platform context through typed props or a platform SDK.
- Mini-app modules must call their own backend APIs for business data.
- Mini-app modules must not directly access platform database or other mini-app databases.

Prefer:

- React Router
- TanStack Query
- Zustand
- Zod
- Tailwind CSS
- React Grid Layout or GridStack
- Vite Module Federation or equivalent module federation tooling

## Platform Shell UX Rules

The Platform Shell must use an enterprise workspace portal layout.

Global platform navigation must use a **top app bar / horizontal command bar**.

The top app bar should contain:

- Platform logo/name
- Apps launcher button
- Home
- Workspaces
- Admin
- Current business unit label or selector
- Global search placeholder
- Notification bell
- Help placeholder
- User profile menu

The Platform Shell must not use a permanent global left sidebar.

The Apps button must open an **App Launcher Overlay**, not a normal Apps page.

The App Launcher Overlay should:

- Show apps from the current user’s App Library
- Display apps as square tiles
- Show app icon, app name, and optional description
- Support search/filtering
- Close when the user clicks outside the overlay
- Close when the user presses Escape
- Navigate to `/apps/{appKey}` when an app tile is clicked
- Close immediately after an app tile is clicked
- Show an empty state with a link/button to App Marketplace when the App Library is empty

The Home page should feel like an enterprise workspace portal, not a generic admin dashboard.

The Home page should prioritize the user’s workspace canvas.

Use the approved portal mockup direction as the visual target:

- Light gray page background
- White widget/card surfaces
- Subtle borders
- Rounded corners
- Compact top command bar
- Blue/dark enterprise accents
- Widget-style cards
- Large app launcher overlay
- Square app tiles

Do not copy Infor branding, logos, colors, or proprietary UI exactly. Build an original enterprise workspace portal inspired by similar portal concepts.

## Workspace and App Marketplace Rules

The Home screen should prioritize the user’s workspace canvas.

The center panel should be consumed by the workspace canvas as much as practical below the global top app bar.

Notifications, Recent Activity, Workspace Shortcuts, and Insights must be implemented as platform-owned widgets, not fixed hard-coded Home page cards.

These platform-owned widgets should appear in the Widget Library:

- Notifications
- Recent Activity
- Workspace Shortcuts
- Insights

The platform must have an App Marketplace separate from the App Launcher.

App Marketplace rules:

- App Marketplace shows apps available to the current user.
- App Marketplace also shows apps already added to the current user’s App Library.
- Users can add available apps to their App Library.
- Users can remove apps from their App Library.
- Admin installation controls whether an app is available to a business unit.
- App Library controls what appears in the App Launcher.
- Adding an app to App Library does not install it globally.
- Removing an app from App Library does not uninstall it globally.
- Users must not be able to add apps that are not installed/enabled for their business unit or not allowed by permissions.

App Launcher rules:

- App Launcher shows only apps in the current user’s App Library.
- If App Library is empty, show an empty state with a link/button to App Marketplace.
- Clicking an app tile must close the App Launcher.
- Clicking an app tile must navigate to `/apps/{appKey}`.
- The opened app should render through the micro-frontend module runtime.

Responsive UI rules:

- All UI objects must support common screen sizes and resolutions.
- Avoid fixed layouts that break on laptops, 1080p, 1440p, ultrawide monitors, tablets, or narrow mobile widths.
- Top app bar should handle overflow gracefully.
- App Launcher should resize within the viewport.
- Workspace canvas should adapt to available width and height.
- Widgets should resize, wrap, or stack cleanly.

Target screen sizes to consider:

- 1366x768
- 1920x1080
- 2560x1440
- 3440x1440
- tablet width
- narrow mobile width

## Mini-App Navigation Rules

Mini-apps may have their own internal left navigation panel.

This is allowed because the left navigation belongs to the mini-app, not to the global Platform Shell.

The distinction is important:

- Global Platform Shell navigation = top app bar only
- Mini-app internal navigation = optional left panel inside the mounted mini-app module

Example global Platform Shell navigation:

- Home
- Apps
- Workspaces
- Admin
- Search
- Notifications
- User menu

Example Procurement mini-app internal navigation:

- Overview
- Purchase Requests
- Pending Approvals
- Vendors
- Reports
- Settings

Rules:

- Do not create a permanent global Platform Shell sidebar.
- Do not put mini-app-specific navigation in the global shell.
- Keep the global top app bar visible while a mini-app is open.
- Render the mini-app below the global top app bar.
- If a mini-app needs section navigation, implement it inside the mini-app remote module.
- The Procurement mini-app should use an internal left navigation panel for its own screens.

## Micro-frontend Runtime Rules

Mini-apps and widgets are loaded as remote frontend modules, not iframes.

The Platform Shell owns:

- global layout
- global top app bar navigation
- authentication state
- app launcher
- app marketplace
- app library
- workspace builder
- widget placement
- token issuing requests
- platform event bus
- shared UI shell behavior

Each mini-app owns:

- mini-app screens
- mini-app routes inside its mounted area
- mini-app widgets
- mini-app-specific API client
- mini-app-specific state
- mini-app business UI
- optional mini-app internal navigation, including left navigation panels

Each widget owns:

- compact widget UI
- widget-specific API calls
- widget-specific configuration handling

Remote modules must expose predictable entry points, but the Platform Shell must discover and load those entry points dynamically from App Registry metadata.

## Remote Module Export Rules

Mini-apps and widgets are dynamically loaded through App Registry metadata.

The Platform Shell must not statically import mini-app components.

Do not do this in the Platform Shell:

```ts
import { ProcurementApp } from "./ProcurementApp";
import { PendingApprovalsWidget } from "./widgets/PendingApprovalsWidget";
```

Each mini-app remote bundle should expose predictable module entry points.

Example: inside the Procurement mini-app remote bundle only:

```ts
export { ProcurementApp } from "./ProcurementApp";
export { PendingApprovalsWidget } from "./widgets/PendingApprovalsWidget";
export { MyPurchaseRequestsWidget } from "./widgets/MyPurchaseRequestsWidget";
```

The App Registry or mini-app manifest points to these exports using metadata:

```json
{
  "appKey": "procurement",
  "remoteEntryUrl": "https://portal.company.com/miniapps/procurement/1.0.23/remoteEntry.js",
  "moduleScope": "procurement",
  "exposedModule": "./ProcurementApp",
  "widgets": [
    {
      "widgetKey": "pending-approvals",
      "moduleScope": "procurement",
      "exposedModule": "./widgets/PendingApprovalsWidget"
    },
    {
      "widgetKey": "my-purchase-requests",
      "moduleScope": "procurement",
      "exposedModule": "./widgets/MyPurchaseRequestsWidget"
    }
  ]
}
```

The Platform Shell must load remote modules dynamically using:

- `remoteEntryUrl`
- `moduleScope`
- `exposedModule`

The Platform Shell must not require a code change or redeployment when a new mini-app is registered.

## App Registry, App Library, and App Launcher Rules

These are separate concepts:

- App Registry = apps known to the platform
- Admin App Catalog = admin installs/enables apps for business units
- App Marketplace = user-facing place to add/remove allowed apps from personal App Library
- App Library = current user’s selected apps
- App Launcher = quick launcher showing apps from the user’s App Library

Rules:

- Admins install or enable apps for business units.
- Users can only add apps to App Library if the app is installed/enabled for their business unit and allowed by permissions.
- App Marketplace must display both available apps and apps already added to App Library.
- App Launcher must only show apps in App Library.
- Removing an app from App Library must not remove it from App Registry.
- Removing an app from App Library must not uninstall it for the business unit.
- Clicking an App Launcher tile must close the App Launcher and open `/apps/{appKey}`.

Suggested API separation:

- `GET /apps/available` returns apps available to the current user.
- `GET /apps/library` returns apps in the current user’s App Library.
- `POST /apps/library/{appId}` adds app to current user’s App Library.
- `DELETE /apps/library/{appId}` removes app from current user’s App Library.

If existing `GET /apps` already exists, do not break existing behavior. Add separate endpoints or adapt carefully.

## Mini-App Static Hosting Rules

For single-region production, mini-app frontend static files may be hosted in the same static file host as the Platform Shell.

They must be stored in separate versioned folders.

Recommended static file layout:

```text
/static-root
  /platform
    index.html
    assets/

  /miniapps
    /procurement
      /1.0.23
        remoteEntry.js
        miniapp-manifest.json
        assets/
      /1.0.24
        remoteEntry.js
        miniapp-manifest.json
        assets/
```

Example public URLs:

```text
https://portal.company.com/platform/index.html
https://portal.company.com/miniapps/procurement/1.0.23/remoteEntry.js
https://portal.company.com/miniapps/procurement/1.0.23/miniapp-manifest.json
```

Rules:

- Same static host/domain is allowed.
- Same build artifact is not allowed.
- Do not bundle mini-app frontend files into the Platform Shell build.
- Each mini-app must be independently built and deployed.
- Each mini-app version must be deployed to a versioned folder.
- The App Registry stores the exact active `remoteEntryUrl` and `manifestUrl`.
- The Platform Shell loads mini-apps dynamically through App Registry metadata.
- The mini-app backend API remains deployed separately.
- The Platform.Api/BFF accesses mini-app backend APIs server-side.

Recommended App Registry metadata:

```json
{
  "appKey": "procurement",
  "version": "1.0.23",
  "remoteEntryUrl": "https://portal.company.com/miniapps/procurement/1.0.23/remoteEntry.js",
  "moduleScope": "procurement",
  "exposedModule": "./ProcurementApp",
  "manifestUrl": "https://portal.company.com/miniapps/procurement/1.0.23/miniapp-manifest.json",
  "allowedOrigins": ["https://portal.company.com"],
  "apiBaseUrl": "http://procurement-api.procurement.svc.cluster.local"
}
```

Caching guidance:

- `remoteEntry.js`: no-cache or short cache
- `miniapp-manifest.json`: no-cache or short cache
- hashed assets: long cache

Avoid using only:

```text
/miniapps/procurement/latest/remoteEntry.js
```

The registry should store an exact versioned URL so rollback is clean.

## Workspace Rules

The Workspaces page is the main workspace builder/editing surface.

The Home page can show or render the user’s workspace canvas, but fixed portal cards should not be hard-coded into Home.

Notifications, Recent Activity, Workspace Shortcuts, and Insights should be implemented as widgets.

Workspace builder should support:

- create workspace
- rename workspace
- add widget
- remove widget
- configure widget
- move widget
- resize widget
- share workspace
- delete workspace when allowed

Workspace layout must persist after refresh.

Workspace canvas should consume the center content area where practical and adapt across screen sizes.

## Prompt Efficiency Rules

Most task prompts should be short.

Preferred prompt format:

```text
Read AGENTS.md and docs/tasks/current-task.md.

Implement only the current task.

Patch the existing implementation. Do not rewrite unrelated code.

Run only relevant build/tests and report:
1. changed files
2. commands run
3. follow-up tasks
```

Use `docs/tasks/current-task.md` for the detailed task instead of pasting the entire backlog into Codex.

Do not paste the full backlog into Codex unless performing planning or backlog editing.

For task execution, prefer this structure:

```text
Task:
<one sentence>

Scope:
<3-6 bullets>

Do not:
<3-6 bullets>

Done when:
<3-6 bullets>

Run:
<specific commands>
```

## Verification Commands

Run only the commands relevant to the changed area.

Suggested commands:

```bash
dotnet test BackofficeMiniAppPlatform.sln /p:UseAppHost=false
```

```bash
cd apps/platform-shell && npm run build
```

```bash
cd miniapps/procurement-web && npm run build
```

For frontend-only changes, do not run backend tests unless backend contracts changed.

For backend-only changes, do not rebuild frontend apps unless API contracts or generated clients changed.

## Design Reference Rules

Files under `docs/design/` are visual references.

Do not copy design reference files as one giant production component.

When using a design reference:

- preserve the visual direction
- break implementation into production components
- reuse existing app state, routes, API clients, and design tokens
- use mock data only when real APIs are missing
- do not change backend/auth/runtime code unless the task explicitly requires it


## Back-Office Platform UX SME

When working on the back-office mini-app platform, act as a senior SaaS back-office UX reviewer and frontend architect.

Prioritize:
- Clear navigation
- Consistent layouts
- Proper alignment and spacing
- Business-user-friendly workflows
- Clean app marketplace experience
- Preview-before-install flow
- Tenant-specific app enablement
- Reusable React components
- Maintainable shell vs mini-app boundaries

Challenge weak UX decisions. Do not just implement screens mechanically. Suggest better flows when the current design is confusing or too technical.