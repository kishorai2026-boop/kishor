# NoviqRTG Professional Folder & File Structure

## IDE ownership

- **RtgServer — Microsoft Visual Studio:** ASP.NET Core API, authentication, authorization, EF Core, SQL Server, SignalR, state coordination and audit.
- **RtgUI — Visual Studio Code:** Control UI and Browser CG renderer.
- **NoviqFlow — Microsoft Visual Studio:** Native D3D11 rendering, direct streaming composition, NDI and SDI Fill/Key output.

## Root repository

```text
NoviqRTG/
├── README.md
├── .gitignore
├── .editorconfig
├── Directory.Build.props
├── Directory.Packages.props
├── docker-compose.yml
├── backend/
├── frontend/
├── noviqflow/
├── contracts/
├── deployment/
├── docs/
├── scripts/
└── tests/
```

## 1. RtgServer — Visual Studio

Open: `backend/Noviq.Rtg.Server.sln`

```text
backend/
├── Noviq.Rtg.Server.sln
├── src/
│   ├── Noviq.Rtg.Api/
│   │   ├── Noviq.Rtg.Api.csproj
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   ├── appsettings.Development.json
│   │   ├── appsettings.Production.json
│   │   ├── Authentication/
│   │   │   ├── AuthenticationExtensions.cs
│   │   │   ├── CookieAuthenticationEvents.cs
│   │   │   └── RendererTokenAuthenticationHandler.cs
│   │   ├── Authorization/
│   │   │   ├── PermissionNames.cs
│   │   │   ├── PermissionRequirement.cs
│   │   │   ├── PermissionAuthorizationHandler.cs
│   │   │   └── AuthorizationExtensions.cs
│   │   ├── Controllers/
│   │   │   ├── AuthController.cs
│   │   │   ├── UsersController.cs
│   │   │   ├── RolesController.cs
│   │   │   ├── RundownsController.cs
│   │   │   ├── NewsItemsController.cs
│   │   │   ├── TemplatesController.cs
│   │   │   ├── MediaAssetsController.cs
│   │   │   ├── ReportersController.cs
│   │   │   ├── ChannelsController.cs
│   │   │   ├── OutputsController.cs
│   │   │   ├── RenderersController.cs
│   │   │   ├── PlayoutController.cs
│   │   │   ├── AuditController.cs
│   │   │   └── HealthController.cs
│   │   ├── Hubs/
│   │   │   ├── RtgControlHub.cs
│   │   │   ├── RtgRendererHub.cs
│   │   │   ├── HubGroupNames.cs
│   │   │   └── HubConnectionRegistry.cs
│   │   ├── Middleware/
│   │   │   ├── GlobalExceptionMiddleware.cs
│   │   │   ├── CorrelationIdMiddleware.cs
│   │   │   ├── RequestLoggingMiddleware.cs
│   │   │   └── SecurityHeadersMiddleware.cs
│   │   ├── Configuration/
│   │   │   ├── AuthenticationOptions.cs
│   │   │   ├── MediaStorageOptions.cs
│   │   │   └── RtgServerOptions.cs
│   │   └── Properties/launchSettings.json
│   │
│   ├── Noviq.Rtg.Application/
│   │   ├── Noviq.Rtg.Application.csproj
│   │   ├── DependencyInjection.cs
│   │   ├── Abstractions/
│   │   │   ├── ICurrentUser.cs
│   │   │   ├── IClock.cs
│   │   │   ├── IAuditWriter.cs
│   │   │   ├── IMediaStorage.cs
│   │   │   ├── IRtgStateStore.cs
│   │   │   ├── IRendererRegistry.cs
│   │   │   └── IPlayoutCommandDispatcher.cs
│   │   ├── Authentication/
│   │   ├── Users/
│   │   ├── Rundowns/
│   │   ├── NewsItems/
│   │   ├── Templates/
│   │   ├── Media/
│   │   ├── Channels/
│   │   ├── Audit/
│   │   ├── Health/
│   │   └── Playout/
│   │       ├── PlayoutService.cs
│   │       ├── RtgStateCoordinator.cs
│   │       ├── LayerConflictResolver.cs
│   │       └── CommandAcknowledgementService.cs
│   │
│   ├── Noviq.Rtg.Domain/
│   │   ├── Noviq.Rtg.Domain.csproj
│   │   ├── Common/
│   │   ├── Users/
│   │   │   ├── User.cs
│   │   │   ├── Role.cs
│   │   │   ├── Permission.cs
│   │   │   ├── UserRole.cs
│   │   │   └── RolePermission.cs
│   │   ├── Rundowns/
│   │   │   ├── Rundown.cs
│   │   │   ├── RundownItem.cs
│   │   │   └── RundownStatus.cs
│   │   ├── News/
│   │   │   ├── NewsItem.cs
│   │   │   ├── NewsItemVersion.cs
│   │   │   ├── NewsStatus.cs
│   │   │   └── NewsPriority.cs
│   │   ├── Graphics/
│   │   │   ├── GraphicsTemplate.cs
│   │   │   ├── TemplateVersion.cs
│   │   │   ├── GraphicsLayer.cs
│   │   │   ├── LayerState.cs
│   │   │   └── BusType.cs
│   │   ├── Playout/
│   │   │   ├── PlayoutCommand.cs
│   │   │   ├── CommandAcknowledgement.cs
│   │   │   ├── DesiredChannelState.cs
│   │   │   ├── ActualChannelState.cs
│   │   │   └── RendererNode.cs
│   │   ├── Channels/
│   │   ├── Media/
│   │   └── Audit/
│   │
│   ├── Noviq.Rtg.Infrastructure/
│   │   ├── Noviq.Rtg.Infrastructure.csproj
│   │   ├── DependencyInjection.cs
│   │   ├── Persistence/
│   │   │   ├── RtgDbContext.cs
│   │   │   ├── DesignTimeDbContextFactory.cs
│   │   │   ├── DbInitializer.cs
│   │   │   ├── Migrations/
│   │   │   └── Configurations/
│   │   ├── Repositories/
│   │   ├── State/
│   │   │   ├── SqlRtgStateStore.cs
│   │   │   ├── InMemoryRtgStateCache.cs
│   │   │   └── RedisRtgStateBackplane.cs
│   │   ├── Media/
│   │   ├── Security/
│   │   ├── Audit/
│   │   └── Time/
│   │
│   ├── Noviq.Rtg.Contracts/
│   │   ├── Noviq.Rtg.Contracts.csproj
│   │   ├── Commands/
│   │   │   ├── RtgCommandEnvelope.cs
│   │   │   ├── TakeLayerCommand.cs
│   │   │   ├── UpdateLayerCommand.cs
│   │   │   ├── ClearLayerCommand.cs
│   │   │   └── RestoreStateCommand.cs
│   │   ├── Events/
│   │   │   ├── RendererRegisteredEvent.cs
│   │   │   ├── RendererHeartbeatEvent.cs
│   │   │   ├── CommandAcknowledgedEvent.cs
│   │   │   └── LayerStateChangedEvent.cs
│   │   └── Models/
│   │       ├── RtgLayerPayload.cs
│   │       ├── ChannelStateSnapshot.cs
│   │       ├── RendererCapabilities.cs
│   │       └── VideoFormatContract.cs
│   │
│   └── Noviq.Rtg.Worker/
│       ├── Noviq.Rtg.Worker.csproj
│       ├── Program.cs
│       ├── RendererHealthMonitor.cs
│       ├── ExpiredContentWorker.cs
│       └── ScheduledRundownWorker.cs
└── tests/
    ├── Noviq.Rtg.Domain.Tests/
    ├── Noviq.Rtg.Application.Tests/
    ├── Noviq.Rtg.Infrastructure.Tests/
    ├── Noviq.Rtg.Api.IntegrationTests/
    └── Noviq.Rtg.SignalR.IntegrationTests/
```

## 2. RtgUI — VS Code

Open: `frontend/`

```text
frontend/
├── package.json
├── pnpm-workspace.yaml
├── tsconfig.base.json
├── eslint.config.js
├── apps/
│   ├── control-web/
│   │   ├── package.json
│   │   ├── vite.config.ts
│   │   ├── tsconfig.json
│   │   ├── index.html
│   │   └── src/
│   │       ├── main.tsx
│   │       ├── App.tsx
│   │       ├── routes.tsx
│   │       ├── api/
│   │       ├── signalr/
│   │       ├── auth/
│   │       ├── layouts/
│   │       ├── pages/
│   │       │   ├── LoginPage.tsx
│   │       │   ├── DashboardPage.tsx
│   │       │   ├── RundownsPage.tsx
│   │       │   ├── ScrollPage.tsx
│   │       │   ├── BreakingPage.tsx
│   │       │   ├── BigBreakingPage.tsx
│   │       │   ├── FullScreenPage.tsx
│   │       │   ├── LowerThirdPage.tsx
│   │       │   ├── OverlaysPage.tsx
│   │       │   ├── ReportersPage.tsx
│   │       │   ├── TemplatesPage.tsx
│   │       │   ├── OutputsPage.tsx
│   │       │   ├── RenderersPage.tsx
│   │       │   ├── UsersPage.tsx
│   │       │   ├── AuditPage.tsx
│   │       │   └── SettingsPage.tsx
│   │       ├── features/
│   │       │   ├── rundown/
│   │       │   ├── newsroom/
│   │       │   ├── playout/
│   │       │   ├── preview/
│   │       │   ├── templates/
│   │       │   ├── outputs/
│   │       │   └── renderer-health/
│   │       ├── components/
│   │       ├── stores/
│   │       ├── hooks/
│   │       ├── styles/
│   │       └── utils/
│   │
│   └── browser-renderer/
│       ├── package.json
│       ├── vite.config.ts
│       ├── tsconfig.json
│       ├── index.html
│       ├── public/
│       │   ├── fonts/
│       │   ├── logos/
│       │   └── fallback/
│       └── src/
│           ├── main.ts
│           ├── rendererApp.ts
│           ├── connection/
│           │   ├── rendererHubClient.ts
│           │   ├── rendererRegistration.ts
│           │   ├── stateSnapshotClient.ts
│           │   └── reconnectController.ts
│           ├── runtime/
│           │   ├── browserRenderClock.ts
│           │   ├── layerRuntime.ts
│           │   ├── layerStateMachine.ts
│           │   ├── templateRuntime.ts
│           │   └── rendererHeartbeat.ts
│           ├── layers/
│           │   ├── ticker/
│           │   ├── breaking/
│           │   ├── big-breaking/
│           │   ├── lower-third/
│           │   ├── fullscreen/
│           │   ├── telecard/
│           │   ├── clock/
│           │   ├── location/
│           │   ├── live-bug/
│           │   └── logo/
│           ├── templates/
│           ├── text/
│           ├── diagnostics/
│           ├── styles/
│           └── config/
└── packages/
    ├── api-client/
    ├── rtg-contracts/
    ├── template-sdk/
    └── ui-components/
```

## 3. NoviqFlow native RTG — Visual Studio

Open: `noviqflow/NoviqFlow.Rtg.sln`

```text
noviqflow/
├── NoviqFlow.Rtg.sln
├── src/
│   ├── NoviqFlow.Rtg.Core/
│   │   ├── State/
│   │   ├── Timeline/
│   │   ├── Templates/
│   │   └── Diagnostics/
│   ├── NoviqFlow.Rtg.Text/
│   │   ├── DirectWriteTextEngine.cs
│   │   ├── FontRegistry.cs
│   │   ├── FontFallbackResolver.cs
│   │   ├── MalayalamTextNormalizer.cs
│   │   ├── TextLayoutCache.cs
│   │   └── GlyphRunCache.cs
│   ├── NoviqFlow.Rtg.Rendering.D3D11/
│   │   ├── RtgD3D11Renderer.cs
│   │   ├── LayerCompositor.cs
│   │   ├── TexturePool.cs
│   │   ├── GlyphAtlas.cs
│   │   ├── AlphaRenderer.cs
│   │   └── Shaders/
│   │       ├── Composite.hlsl
│   │       ├── FillOutput.hlsl
│   │       ├── KeyOutput.hlsl
│   │       └── PremultiplyAlpha.hlsl
│   ├── NoviqFlow.Rtg.Playout/
│   │   ├── RtgPlayoutEngine.cs
│   │   ├── PreviewBus.cs
│   │   ├── ProgramBus.cs
│   │   ├── CleanBus.cs
│   │   ├── CommandProcessor.cs
│   │   └── CommandAcknowledgementPublisher.cs
│   ├── NoviqFlow.Rtg.Transport.SignalR/
│   │   ├── RtgServerConnection.cs
│   │   ├── RendererRegistrationService.cs
│   │   ├── RendererHeartbeatService.cs
│   │   ├── StateRecoveryService.cs
│   │   └── RtgCommandReceiver.cs
│   ├── NoviqFlow.Rtg.Output.NDI/
│   │   ├── NdiOutputSink.cs
│   │   ├── NdiProgramSender.cs
│   │   ├── NdiAlphaSender.cs
│   │   ├── NdiFillSender.cs
│   │   ├── NdiKeySender.cs
│   │   └── NdiOutputOptions.cs
│   ├── NoviqFlow.Rtg.Output.DeckLink/
│   │   ├── DeckLinkDeviceDiscovery.cs
│   │   ├── DeckLinkCapabilityService.cs
│   │   ├── DeckLinkFillKeyOutput.cs
│   │   ├── DeckLinkFrameScheduler.cs
│   │   ├── DeckLinkReferenceMonitor.cs
│   │   └── DeckLinkOutputHealth.cs
│   ├── NoviqFlow.Rtg.Output.Stream/
│   ├── NoviqFlow.Rtg.Diagnostics/
│   └── NoviqFlow.Rtg.Host/
│       ├── Program.cs
│       ├── appsettings.json
│       └── Services/
└── tests/
    ├── NoviqFlow.Rtg.Core.Tests/
    ├── NoviqFlow.Rtg.Text.Tests/
    ├── NoviqFlow.Rtg.Rendering.Tests/
    ├── NoviqFlow.Rtg.NDI.Tests/
    └── NoviqFlow.Rtg.DeckLink.Tests/
```

## 4. Contracts, deployment and docs

```text
contracts/
├── openapi/rtg-api.json
├── schemas/
│   ├── rtg-command.schema.json
│   ├── rtg-layer-state.schema.json
│   ├── template-manifest.schema.json
│   ├── renderer-registration.schema.json
│   └── renderer-heartbeat.schema.json
└── generated/
    ├── csharp/
    └── typescript/

deployment/
├── windows/
├── services/
├── reverse-proxy/
├── database/
├── docker/
└── profiles/
    ├── studio-1080p50.json
    ├── studio-1080i50.json
    ├── streaming-1080p30.json
    └── uhd-2160p50.json

docs/
├── architecture/
├── integrations/
│   ├── noviqflow.md
│   ├── blackmagic-fill-key.md
│   ├── sony-switcher-fill-key.md
│   ├── ndi-output.md
│   ├── vmix-browser.md
│   └── obs-browser.md
├── operations/
└── testing/
```

## 5. Runtime folders

```text
%PROGRAMDATA%\NOVIQ\RTG\
├── Config/
├── Templates/
├── Fonts/
├── Media/
│   ├── Reporters/
│   ├── Logos/
│   ├── Backgrounds/
│   └── Thumbnails/
├── State/
├── Cache/
├── Backups/
└── Logs/
```

Do not store passwords, uploads, logs or runtime state inside source folders.

## 6. Current file migration

| Current | New location |
|---|---|
| `AuthController.cs` | Split into `AuthController`, `UsersController`, `RolesController` |
| `LogController.cs` | `AuditController` + server-side `AuditService` |
| `ReporterController.cs` | `ReportersController` + `MediaAssetService` |
| `RundownController.cs` | `RundownsController` + `NewsItemsController` |
| `AppDbContext.cs` | `Infrastructure/Persistence/RtgDbContext.cs` |
| `TickerHub.cs` | `RtgControlHub` + `RtgRendererHub` + `RtgStateCoordinator` |
| `PlaylistModels.cs` | Domain entities + API DTOs |
| `User.cs` | User, Role, Permission and Audit entities |
| `admin.html` | `control-web/src/pages/` |
| `admin-app.js` | API, SignalR, stores and feature modules |
| `ticker-cg.html` | `browser-renderer/index.html` |
| `ticker-app.js` | Connection, runtime and layer modules |
| CSS files | Global theme plus independent component/layer CSS |

## 7. Migration order

1. Create root repository.
2. Move existing RtgServer into `backend/src/Noviq.Rtg.Api`.
3. Add Domain, Application, Infrastructure and Contracts projects.
4. Move EF Core entities and migrations.
5. Implement secure authentication and server-side authorization.
6. Split SignalR into control and renderer hubs.
7. Add typed/versioned RTG commands.
8. Build `control-web`.
9. Move current CG into `browser-renderer`.
10. Add NoviqFlow native RTG projects.
11. Add NDI output.
12. Add DeckLink Fill/Key output.
13. Add tests, deployment scripts and documentation.

## Non-negotiable rules

- Browser localStorage is not authentication.
- Control UI and Browser CG are separate applications.
- On-air desired and actual state are durable and versioned.
- Preview and Program buses are separate.
- Every Program command receives a renderer acknowledgement.
- NoviqFlow is the primary production renderer.
- Browser, NDI and SDI Fill/Key are output adapters.
- Runtime data and secrets stay outside source control.
