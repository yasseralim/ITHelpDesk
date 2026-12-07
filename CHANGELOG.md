# Changelog

All notable changes to **ITHelpDesk** are documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [1.0.0] — 2026-12-07

### Added
- **Core Platform**: Layered Blazor Web App (Interactive Server) on .NET 10 LTS with Fluent UI Blazor v4, Entity Framework Core 10, and ASP.NET Core Identity.
- **Database & Migrations**: EF Core Code-First schema (`20261207000000_InitialCreate`), Fluent API entity configurations, idempotent SQL provisioning script (`Database/CreateDatabaseAndSchema.sql`), and startup `DatabaseSeeder`.
- **Authentication & Authorization**:
  - Username or Email login, Remember Me, account lockout, active-account enforcement (`ActiveUserMiddleware`), password management, and profile page.
  - Role-based policies (`Admin`, `ITSupervisor`, `SupportAgent`, `Employee`) and resource-based ticket authorization (`TicketAuthorizationHandler`).
- **Ticket Management**:
  - Atomic yearly ticket numbering (`TicketSequences` with `UPDLOCK, HOLDLOCK`), optimistic concurrency (`RowVersion`), and soft delete (`IsDeleted`).
  - Create Ticket, My Tickets, All Tickets, Unassigned Queue, and Ticket Details pages.
  - Manual assignment/reassignment (`TicketAssignmentHistory`), controlled workflow transitions (`TicketWorkflowService`), public replies, hidden internal notes, and change log (`TicketHistory`).
- **Secure Attachments**: Outside-`wwwroot` storage, randomized filenames, extension/size/magic-byte validation, directory-traversal protection, and authorized streaming downloads.
- **SLA & Notifications**: Priority-based response/resolution SLA tracking with overdue indicators, topbar Notification Bell, and Notification Center page.
- **Reports & Exports**: SQL-aggregated general and support-agent performance reports with Excel (ClosedXML) and PDF (QuestPDF) export.
- **Administration**: Users & Roles, Support Team Workload, Departments, Bilingual Categories, and System Settings management pages.
- **Localization & UI**: Full Arabic (`ar-EG` RTL default) and English (`en-US` LTR) localization, Light/Dark theme switcher, and responsive enterprise dashboard styling.
- **Open Source & Deployment Readiness**: `.gitignore`, `appsettings.Example.json`, `web.config`, `README.md`, `CONTRIBUTING.md`, `SECURITY.md`, and architecture/deployment documentation.
