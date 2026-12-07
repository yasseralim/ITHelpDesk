# ITHelpDesk

![.NET 10](https://img.shields.io/badge/.NET-10%20LTS-512BD4?logo=dotnet)
![Blazor](https://img.shields.io/badge/Blazor-Interactive%20Server-512BD4?logo=blazor)
![EF Core 10](https://img.shields.io/badge/EF%20Core-10-512BD4)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2019%2F2022-CC2927?logo=microsoftsqlserver)
![Fluent UI Blazor](https://img.shields.io/badge/UI-Fluent%20UI%20Blazor%20v4-0078D4)
![Localization](https://img.shields.io/badge/i18n-Arabic%20RTL%20%7C%20English%20LTR-0F6CBD)
![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)

**ITHelpDesk** is a standalone, open-source internal IT HelpDesk Management System built with **.NET 10 LTS**, **Blazor Web App (Interactive Server)**, **Fluent UI Blazor**, **Entity Framework Core 10**, **ASP.NET Core Identity**, and **SQL Server**.

It enables employees to submit and track IT support tickets, while giving IT supervisors and support agents full control over manual ticket assignment, SLA monitoring, internal notes, audit history, and performance reporting—with complete **Arabic (RTL, default)** and **English (LTR)** localization.

---

## Main Features

- **Ticket Management & Workflow**:
  - Concurrency-safe yearly ticket numbering (`IT-2026-000001`) backed by SQL Server row-level locking (`UPDLOCK, HOLDLOCK`).
  - Controlled workflow transitions: `New -> Assigned -> InProgress -> Pending -> Resolved -> Closed` with supervisor/configurable employee reopen.
  - Optimistic concurrency control (`RowVersion`) and soft deletion (`IsDeleted` global query filter).
  - Full audit log (`TicketHistory`) and assignment trail (`TicketAssignmentHistory`).
- **Manual Ticket Assignment**:
  - Dedicated unassigned ticket queue for `ITSupervisor` and `Admin`.
  - Manual assignment and reassignment only (no automatic distribution), validating active support-role users.
- **Role-Based & Resource-Based Security**:
  - Four built-in roles: `Admin`, `ITSupervisor`, `SupportAgent`, and `Employee`.
  - Enforced server-side inside services via ASP.NET Core Policies and `TicketAuthorizationHandler`.
  - Internal notes (`IsInternal`) are strictly hidden from employees at the data query level.
  - Immediate session invalidation for deactivated accounts (`ActiveUserMiddleware`).
- **Secure File Attachments**:
  - Supports PNG, JPG, GIF, WebP, PDF, DOC/DOCX, XLS/XLSX, PPTX, and TXT (configurable max size, default 10 MB).
  - Extension, size, and file magic-byte validation.
  - Stored outside `wwwroot` under randomized GUID names with directory-traversal guards and authorized streaming downloads.
- **Priority-Based SLA Tracking**:
  - Automatic calculation of Response and Resolution due dates based on priority (overridable in `SystemSettings`).
  - Overdue detection and visual SLA badges (`OnTrack`, `AtRisk`, `Breached`, `Met`).
- **In-App Notifications**:
  - Notifications on ticket creation, assignment, reassignment, comments, status changes, resolution, reopening, and closure.
  - Topbar notification bell with unread counter and dedicated Notification Center page.
- **Reports & Exports**:
  - SQL-aggregated general and support-agent performance reports (average response/resolution time, breakdowns by status/priority/category, overdue & reopened counts).
  - Export to **Excel (`.xlsx`)** via ClosedXML and **PDF** via QuestPDF.
- **Administration**:
  - Manage Users & Roles, Support Team Workload, Departments, Bilingual Categories, and System Settings.
- **Bilingual UI (Arabic RTL / English LTR)**:
  - Default Arabic (`ar-EG`, RTL) and English (`en-US`, LTR) using `.NET Localization` (`.resx`) with cookie + user-profile persistence and Light/Dark theme toggle.

---

## Technology Stack

| Component | Technology |
|---|---|
| Framework | .NET 10 LTS |
| Web UI | Blazor Web App (Interactive Server + Static SSR for Auth cookies) |
| UI Library | Microsoft Fluent UI Blazor (`4.14.5`) + Icons |
| Database | Microsoft SQL Server (2019 / 2022) |
| ORM | Entity Framework Core 10 (Code First + Fluent API + Migrations) |
| Authentication | ASP.NET Core Identity (Username or Email, Lockout, Security Stamps) |
| Authorization | Policy-Based + Resource-Based (`IAuthorizationHandler`) |
| Localization | `.NET Localization` (`IStringLocalizer<SharedResource>`) |
| Exports | ClosedXML (`0.105.1`) & QuestPDF (`2026.9.2`) |

---

## Architecture Overview

The application uses a clean **Layered Architecture** inside a single Blazor Web App project (no separate Web API):

```
IThelp/
├── Components/          # Blazor layouts, shared UI components, and routed pages
│   ├── Layout/          # MainLayout, EmptyLayout, NavMenu, ReconnectModal
│   ├── Pages/           # Account, Dashboard, Tickets, Reports, Admin & Settings pages
│   └── Shared/          # Badges, StatCard, EmptyState, NotificationBell, LanguageSwitcher
├── Data/                # ApplicationDbContext, Fluent API configurations, DatabaseSeeder
├── Database/            # Idempotent SQL Server provisioning script
├── Migrations/          # EF Core Code-First migrations & ModelSnapshot
├── Models/              # Domain entities & constants
├── Services/            # Interfaces, Implementations (IDbContextFactory), Security handlers
├── ViewModels/          # DTOs & form models with validation attributes
├── Localization/        # SharedResource marker & CultureHelper
├── Resources/           # Arabic (ar-EG), English (en-US), and neutral .resx files
├── Middleware/          # GlobalExceptionMiddleware, ActiveUserMiddleware
└── wwwroot/             # Static CSS assets (uploaded attachments are NEVER stored here)
```

For deeper architectural details, see [PROJECT_ARCHITECTURE.md](PROJECT_ARCHITECTURE.md).

---

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/) (LTS)
- Microsoft SQL Server 2019 or 2022 (Express, Developer, Standard, or Enterprise)
- Visual Studio 2022/2026, JetBrains Rider, or VS Code with C# Dev Kit

---

## Installation & SQL Server Configuration

### 1. Clone the Repository
```bash
git clone https://github.com/<YOUR_GITHUB_USERNAME>/ITHelpDesk.git
cd ITHelpDesk
```

### 2. Configure Secrets (Do NOT put real passwords in `appsettings.json`)
See [appsettings.Example.json](appsettings.Example.json) for all supported settings. For local development, use **ASP.NET Core User Secrets**:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR_SQL_SERVER;Database=ITHelpDeskDB;User Id=ithelpdesk_user;Password=YOUR_STRONG_PASSWORD;TrustServerCertificate=True;MultipleActiveResultSets=true;"
```

For production (IIS / Windows Server), supply values via **Environment Variables** (`ConnectionStrings__DefaultConnection`, `Attachments__StoragePath`, `DataProtection__KeysPath`). See [CONFIGURATION_GUIDE.md](CONFIGURATION_GUIDE.md) and [DEPLOYMENT_GUIDE.md](DEPLOYMENT_GUIDE.md).

### 3. Database Creation & Migrations

Choose **one** of the following options:

- **Option A — EF Core Migrations (Recommended when database user already exists):**
  ```bash
  dotnet ef database update
  ```
- **Option B — SQL Provisioning Script:**
  Edit `Database/CreateDatabaseAndSchema.sql` to replace `<CHANGE_ME_STRONG_PASSWORD>` with a strong password for `ithelpdesk_user`, then execute it with UTF-8 encoding enabled:
  ```bash
  sqlcmd -S YOUR_SQL_SERVER -U sa -P YOUR_SA_PASSWORD -C -I -f 65001 -i Database/CreateDatabaseAndSchema.sql
  ```

### 4. Initial Administrator Setup

Configure the initial administrator account via User Secrets (Development) or Environment Variables (Production):

```bash
dotnet user-secrets set "InitialAdmin:FullName" "System Administrator"
dotnet user-secrets set "InitialAdmin:UserName" "admin"
dotnet user-secrets set "InitialAdmin:Email" "admin@example.com"
dotnet user-secrets set "InitialAdmin:Password" "StrongAdminPass123"
```

On first startup, `DatabaseSeeder` idempotently creates all roles, default departments, bilingual categories, priorities, statuses, system settings, and the initial `Admin` user (if not already present).

### 5. Running the Application
```bash
dotnet restore
dotnet run
```

Navigate to the HTTPS URL printed in the console (for example `https://localhost:7114`) and sign in at `/account/login`.

---

## Authentication & Authorization

- Users sign in via **Username or Email** at `/account/login`.
- Account lockout is enabled (`5` failed attempts -> `15` minutes lockout).
- Deactivated users (`IsActive = false`) cannot sign in and are automatically signed out by `ActiveUserMiddleware`.
- See [USER_ROLES.md](USER_ROLES.md) and [BUSINESS_RULES.md](BUSINESS_RULES.md) for the complete permission matrix and workflow rules.

---

## Localization (Arabic & English)

- Default language: **Arabic (`ar-EG`)** with automatic `dir="rtl"` layout.
- Secondary language: **English (`en-US`)** with `dir="ltr"` layout.
- Users can toggle language anytime from the top navigation bar (`/culture/set`). The preference is saved in both a culture cookie and `ApplicationUser.PreferredLanguage`.

---

## Screenshots

> *Add screenshots of your running instance under `docs/screenshots/` and update the links below before publishing.*

| View | Preview |
|---|---|
| Login (Arabic RTL / English LTR) | `![Login Screen](docs/screenshots/login.png)` |
| Employee & Support Dashboard | `![Dashboard](docs/screenshots/dashboard.png)` |
| Ticket Details & Workflow | `![Ticket Details](docs/screenshots/ticket-details.png)` |
| Reports & Agent Performance | `![Reports](docs/screenshots/reports.png)` |

---

## Security Considerations

- Never commit `appsettings.Local.json`, `secrets.json`, `App_Data/`, certificates, or real SQL credentials.
- Store `Attachments:StoragePath` and `DataProtection:KeysPath` **outside** `wwwroot` in production.
- Use a dedicated, least-privileged SQL Server login for `ITHelpDeskDB` instead of `sa`.
- Enable HTTPS/HSTS and review [SECURITY.md](SECURITY.md) before deploying to production.

### Third-Party Dependency Licensing Note
While **ITHelpDesk** itself is licensed under the MIT License, it depends on third-party NuGet packages governed by their own licenses. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for the full inventory.

> **Important Notice Regarding QuestPDF (`2026.9.2`):**
> PDF report export uses **QuestPDF**, which is **not** licensed under an OSI-approved open-source license. QuestPDF uses a dual source-available/commercial licensing model:
> - **Community License (Free Tier)**: Available only to eligible entities (such as individuals, charities, academic institutions, qualifying open-source projects, or private businesses with **less than USD $1,000,000** in annual gross revenue). **Publicly traded companies and public-sector/government agencies are excluded regardless of revenue.**
> - **Professional / Enterprise Licenses (Paid)**: Required for organizations that do not meet the Community License eligibility criteria (e.g., annual gross revenue of USD $1,000,000 or more, publicly traded companies, or government/public-sector entities).
>
> **Action Required by Deployers & Distributors:** Neither this repository nor its maintainers guarantee that you or your organization qualify for the QuestPDF Community License. Before deploying or redistributing ITHelpDesk (especially in commercial, enterprise, or public-sector environments), you must independently verify your eligibility under QuestPDF's official license terms, configure the appropriate `QuestPDF.Settings.License` value in `Services/Implementations/ReportExportService.cs` (or purchase a commercial license), or remove/replace the PDF export dependency.

---

## Contributing

Contributions are welcome! Please read [CONTRIBUTING.md](CONTRIBUTING.md) before opening an issue or pull request.

---

## License

This project is licensed under the **MIT License** — see the [LICENSE](LICENSE) file for full details.

Third-party packages remain subject to their respective licenses (see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)).
