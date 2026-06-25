Read AGENTS.md and the existing repository.

Act as a senior solution architect and technical documentation specialist.

Task:
Create architecture diagrams and full technical documentation for this back-office mini-app platform.

Important:
This is a documentation-only task. Do not implement product features. Do not change application behavior. Do not rewrite existing code.

Project context:
The platform is a modular back-office operating platform inspired by enterprise workspace portals.

Core concepts:
- Platform Shell
- Top app bar
- Pinned apps on Home
- App Launcher Overlay
- Apps / App Library
- Marketplace
- Workspaces / Workspace Builder
- Widget Library
- Micro-frontend mini-app runtime
- Admin app catalog
- App Registry
- Tenant app enablement
- User app library
- Platform-owned widgets
- Procurement mini-app
- Separate database per mini-app
- PostgreSQL for durable data
- Redis Streams for lightweight user notification delivery
- SSE for live browser notification updates
- Future production BFF token model
- Future Keycloak authentication
- Future connector catalog/integration service
- Future workflow automation similar to Infor ION

Documentation goal:
Produce a complete architecture documentation package that another engineer, architect, or contractor can understand and use.

Create or update these files:

1. docs/architecture/README.md
2. docs/architecture/system-overview.md
3. docs/architecture/frontend-architecture.md
4. docs/architecture/backend-architecture.md
5. docs/architecture/micro-frontend-runtime.md
6. docs/architecture/app-registry-and-marketplace.md
7. docs/architecture/workspaces-and-widgets.md
8. docs/architecture/notifications.md
9. docs/architecture/multi-tenancy.md
10. docs/architecture/deployment-model.md
11. docs/architecture/security-model.md
12. docs/architecture/future-architecture.md
13. docs/architecture/diagrams.md

Use Mermaid diagrams in Markdown.

Required diagrams:

1. System Context Diagram
Show:
- Back-office user
- Tenant admin
- Platform Shell
- Platform.Api
- Platform database
- Mini-app APIs
- Mini-app databases
- Redis
- Static file hosting
- Future Keycloak
- Future external systems like SAP/Oracle

2. Container Diagram
Show:
- Platform Shell React app
- Platform.Api / BFF
- Platform.Worker
- Platform PostgreSQL database
- Redis
- Procurement.Api
- Procurement database
- Static mini-app bundles
- Browser

3. Micro-frontend Runtime Diagram
Show:
- App Registry
- /apps/:appKey route
- remoteEntryUrl
- moduleScope
- exposedModule
- PlatformRuntimeContext / SDK
- dynamically loaded Procurement app
- dynamically loaded widgets

4. App Marketplace / App Library Flow
Show:
- Admin enables app for tenant
- User sees app in Marketplace
- User adds app to App Library
- App appears in App Launcher
- User opens app

5. Workspace Builder Diagram
Show:
- Left workspace navigator
- Center workspace canvas
- Right widget library/properties panel
- Widgets stored in Platform DB
- Widgets rendered from platform-owned widgets or mini-app remote modules

6. Notification Flow Diagram
Show:
- Procurement.Api creates notification request
- Platform.Api stores notification in PostgreSQL
- Platform.Api writes lightweight message to Redis Stream
- SSE pushes notification event to browser
- Notification bell refreshes from Platform.Api

7. Multi-Tenant App Enablement Diagram
Show:
- Global App Registry
- App Versions
- Tenant App Installation
- User App Library
- App Launcher

8. Future Connector Architecture Diagram
Show:
- Connector Catalog
- Tenant Connection Instance
- Secret Manager
- Integration Service
- SAP/Oracle connector adapter
- Procurement.Api using Integration Service

9. Future Workflow Architecture Diagram
Show:
- Mini-app domain events
- Event backbone
- Workflow templates
- Tenant workflows
- Workflow execution engine
- Notification/task/action outputs

Documentation requirements:

For each architecture document:
- Explain the purpose.
- Explain main components.
- Explain ownership boundaries.
- Explain important flows.
- Explain security considerations.
- Explain what is in Iteration 1 vs future iterations.
- Include implementation notes where helpful.
- Include assumptions and open questions.

Use this iteration split:

Level 0 / POC:
- Platform Shell
- Pinned Apps
- App Launcher Overlay
- Apps page
- Marketplace page
- Workspace Builder visual flow
- Procurement mini-app prototype
- Mock or simple APIs where needed

Iteration 1 / MVP:
- App Registry
- Admin app enablement
- User App Library
- Workspace persistence
- Widget library
- Procurement mini-app
- PostgreSQL-backed notifications
- Redis Streams + SSE notification delivery
- Basic tenant support
- Micro-frontend runtime

Iteration 2 / Production:
- Keycloak authentication
- Redis-backed platform sessions
- BFF token model
- No browser app tokens
- Production session timeout
- CI/CD app registration
- Versioned mini-app static hosting
- Kubernetes deployment
- One-click deployment

Future:
- Connector Catalog
- Integration Service
- SAP/Oracle connectors
- Workflow automation similar to ION
- Multi-region support if needed

Important architecture rules:
- Do not use iframe as the primary runtime.
- Mini-apps are loaded as micro-frontend modules.
- Platform Shell must not statically import mini-app components.
- Platform Shell discovers mini-apps from App Registry metadata.
- Mini-app frontend static files can live beside the Platform Shell static files, but in separate versioned folders.
- Same static host/domain is allowed.
- Same build artifact is not allowed.
- App Registry stores metadata only.
- Mini-app backend APIs are deployed separately.
- Platform Shell has one generic route: /apps/:appKey.
- App Marketplace and App Library are separate.
- Admin tenant enablement and user App Library are separate.
- App Launcher shows only apps in the user’s App Library.
- Home shows pinned/favorite apps only.
- Workspaces page is the workspace builder/editor.
- Home page prioritizes the user workspace canvas.
- Notifications should be stored in PostgreSQL first.
- Redis Streams are only for short-lived live delivery.
- SSE is Platform.Api to browser only.
- Mini-apps should not call SSE directly.

Security documentation must cover:
- Tenant isolation
- App access rules
- User app library rules
- Remote module allowlisting
- Manifest validation
- No browser token storage
- Future BFF token model
- Secret handling for connectors
- Audit logging
- Notification visibility per user
- Avoiding cross-tenant data leakage

Output style:
- Clear, professional, contractor-friendly.
- Use diagrams generously.
- Use tables where useful.
- Keep each file focused.
- Prefer practical implementation guidance over vague architecture theory.
- Use Markdown only.
- Use Mermaid for diagrams.

Before writing files:
1. Inspect the repository structure.
2. Inspect AGENTS.md.
3. Inspect existing docs if any.
4. Reuse existing terminology from the repository.

Do not:
- Do not modify source code.
- Do not change frontend pages.
- Do not change backend APIs.
- Do not add packages.
- Do not generate images.
- Do not implement missing features.
- Do not invent code paths that contradict AGENTS.md.

Done when:
- docs/architecture directory exists.
- All required Markdown files are created.
- diagrams.md contains all required Mermaid diagrams.
- README.md links to all architecture docs.
- Documentation accurately reflects the current platform direction.
- No application source code behavior is changed.