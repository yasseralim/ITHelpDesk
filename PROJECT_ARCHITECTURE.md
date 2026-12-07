# PROJECT ARCHITECTURE — ITHelpDesk

## 1. Overview
**ITHelpDesk** (solution/project: `IThelp`) is an internal, standalone IT HelpDesk Management System built on **.NET 10 LTS** and **Blazor Web App (Interactive Server)**. It is completely independent of any HR or external ERP system and is structured for maintainability, security, and future open-source distribution.

## 2. Existing Project Inspection Findings
During Phase 1 inspection of the existing workspace (`IThelp`):
- **Framework**: `.NET 10.0` (`<TargetFramework>net10.0</TargetFramework>`)
- **Project Type**: `Microsoft.NET.Sdk.Web` (Blazor Web App with `AddInteractiveServerComponents()`)
- **Existing Files Preserved**: `IThelp.csproj`, `IThelp.slnx`, `Program.cs`, `Components/App.razor`, `Components/Routes.razor`, `Components/Layout/ReconnectModal.razor*`, `Properties/launchSettings.json`.
- **Additions Required**: EF Core 10 + SQL Server, ASP.NET Core Identity, Fluent UI Blazor v4, ClosedXML & QuestPDF for report exports, Layered Architecture (`Models`, `Data`, `Services`, `ViewModels`, `Localization`, `Resources`, `Middleware`), and full Bilingual Arabic (RTL) / English (LTR) support.

## 3. Technology Stack
| Layer | Technology |
|---|---|
| Runtime & Framework | .NET 10 LTS |
| Web UI | Blazor Web App (Interactive Server + Static SSR for Auth Cookie endpoints) |
| Component Library | Microsoft Fluent UI Blazor (`Microsoft.FluentUI.AspNetCore.Components` 4.14.5 + Icons) |
| Database | Microsoft SQL Server 2022 (`ITHelpDeskDB`) |
| Data Access | Entity Framework Core 10 (Code First + Migrations + Fluent API) |
| Authentication | ASP.NET Core Identity (Cookie-based, Username or Email, Lockout, IsActive check) |
| Authorization | Role-Based Policies + Resource-Based Authorization (`IAuthorizationHandler`) |
| Localization | `.NET Localization` (`IStringLocalizer<SharedResource>`, `ar-EG` RTL default & `en-US` LTR) |
| Reporting Export | `ClosedXML` (Excel `.xlsx`) & `QuestPDF` (PDF) |
| Logging | `Microsoft.Extensions.Logging.ILogger` |

## 4. Layered Architecture
```
IThelp/
├── Components/
│   ├── Layout/           # MainLayout, EmptyLayout, NavMenu, ReconnectModal
│   ├── Pages/
│   │   ├── Account/      # Login, Logout, ForgotPassword, ResetPassword, ChangePassword, ManageProfile, AccessDenied
│   │   ├── Dashboard/    # Role-aware Dashboard & Support Dashboard
│   │   ├── Tickets/      # CreateTicket, MyTickets, TicketDetails, AllTickets, UnassignedTickets
│   │   ├── Employees/    # User & Role Management
│   │   ├── SupportTeam/  # Support Agents Overview & Workload
│   │   ├── Categories/   # Ticket Categories Management (AR/EN)
│   │   ├── Departments/  # Departments Management
│   │   ├── Reports/      # General, Performance, SLA Reports & Excel/PDF Export
│   │   ├── Notifications/# User Notification Center
│   │   └── Settings/     # System Settings (Ticket Prefix, Upload Limit, SLA, Reopen Policy, Language)
│   └── Shared/           # Reusable Fluent UI badges, dialogs, NotificationBell, LanguageSwitcher, ThemeSwitcher
├── Data/
│   ├── ApplicationDbContext.cs
│   ├── Configurations/   # Fluent API entity configurations
│   └── Seed/             # Idempotent DatabaseSeeder
├── Database/             # SQL provisioning script for ITHelpDeskDB
├── Migrations/           # EF Core Code-First migrations & ModelSnapshot
├── Models/               # Domain entities & constants (Identity, Tickets, Departments, Notifications, Settings)
├── Services/
│   ├── Interfaces/       # Service contracts
│   ├── Implementations/  # Business logic & EF Core queries (IDbContextFactory)
│   └── Security/         # Policies, TicketAuthorizationHandler, CurrentUserService
├── ViewModels/           # DTOs & Form models with DataAnnotations
├── Localization/         # SharedResource marker & Culture helper
├── Resources/            # .resx files (ar-EG, en-US, neutral)
├── Middleware/           # GlobalExceptionMiddleware, ActiveUserMiddleware
└── wwwroot/              # Static CSS/JS assets (NO uploaded attachments here)
```

## 5. Key Architectural Decisions
1. **No Web API**: All UI operations communicate directly with DI-injected scoped services over the Blazor Interactive Server circuit. Only minimal HTTP endpoints exist for cookie-setting (`/culture/set`, `/account/perform-logout`) and authenticated binary downloads (`/attachments/download/{id}`, `/reports/export/excel`, `/reports/export/pdf`).
2. **`IDbContextFactory<ApplicationDbContext>`**: Used across all services instead of sharing a single long-lived `DbContext` across a Blazor Server circuit, preventing concurrency errors and memory leaks.
3. **Static SSR for Identity Sign-In**: ASP.NET Core Identity cookie sign-in requires writing HTTP response headers. Therefore `Login.razor` and `Logout` execute via static SSR HTTP POST forms, while the authenticated application runs in Interactive Server mode.
4. **Defense-in-Depth Authorization**: Every service method validates the caller's identity, role, and resource ownership via `IAuthorizationService` (`TicketAuthorizationHandler`) — never relying solely on UI visibility.
5. **Secure File Storage**: Attachments are stored outside `wwwroot` (configured via `Attachments:StoragePath`), with randomized GUID filenames, extension/MIME/magic-byte validation, and authorized streaming download.
6. **Zero Secrets in Source Control**: `appsettings.json` contains only placeholder values. Real SQL credentials and initial Admin credentials are supplied via .NET User Secrets (Development) or Environment Variables (Production).
