# CONFIGURATION GUIDE — ITHelpDesk

## Configuration Hierarchy
1. `appsettings.json` (non-sensitive defaults and placeholders only — safe for GitHub)
2. User Secrets (Development only, outside repository)
3. Environment Variables (Production / IIS)

## Configuration Keys

| Key | Environment Variable Name | Description |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | SQL Server connection string for `ITHelpDeskDB` |
| `Attachments:StoragePath` | `Attachments__StoragePath` | Absolute or app-relative folder OUTSIDE `wwwroot` for uploaded attachments |
| `DataProtection:KeysPath` | `DataProtection__KeysPath` | Persistent folder for ASP.NET Core Data Protection keys |
| `InitialAdmin:UserName` | `InitialAdmin__UserName` | Initial admin username (used only if admin does not exist yet) |
| `InitialAdmin:Email` | `InitialAdmin__Email` | Initial admin email |
| `InitialAdmin:Password` | `InitialAdmin__Password` | Initial admin password (minimum 8 chars, upper, lower, digit) |
| `InitialAdmin:FullName` | `InitialAdmin__FullName` | Initial admin display name |

## Runtime System Settings (`SystemSettings` table)
Editable by `Admin` from `/settings`:
- `TicketPrefix` (default: `IT`)
- `MaxAttachmentSizeMB` (default: `10`)
- `DefaultPriorityId` (default: Normal priority ID)
- `AllowEmployeeReopen` (`true` / `false`)
- `DefaultLanguage` (`ar-EG` or `en-US`)
- `SlaLowResponseHours`, `SlaLowResolutionHours`, `SlaNormalResponseHours`, `SlaNormalResolutionHours`, `SlaHighResponseHours`, `SlaHighResolutionHours`, `SlaCriticalResponseHours`, `SlaCriticalResolutionHours`
