# DATABASE SCHEMA — ITHelpDeskDB

- **Database Engine**: Microsoft SQL Server (2022+)
- **Database Name**: `ITHelpDeskDB`
- **ORM**: Entity Framework Core 10 (Code First + Fluent API + Migrations)
- **Timestamps**: Stored in UTC (`GETUTCDATE()` / `DateTime.UtcNow`)

## Tables Summary

| Table | Purpose | Key Constraints & Indexes |
|---|---|---|
| `AspNetUsers` | Identity users (`ApplicationUser`) | `FullName`, `EmployeeCode` (filtered UNIQUE), `DepartmentId` (FK Restrict), `IsActive`, `PreferredLanguage`, `UX_AspNetUsers_NormalizedEmail` (UNIQUE) |
| `AspNetRoles` | Identity roles | `Admin`, `ITSupervisor`, `SupportAgent`, `Employee` |
| `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens` | Standard ASP.NET Core Identity tables | Standard PK/FK |
| `Departments` | Company departments | `DepartmentCode` (UNIQUE), `DepartmentName`, `IsActive`, `CreatedAt` |
| `TicketCategories` | Bilingual ticket categories | `Name` (UNIQUE), `NameAr`, `Description`, `DescriptionAr`, `SortOrder`, `IsActive` |
| `TicketPriorities` | Priority levels & SLA hours | `Name` (UNIQUE), `NameAr`, `Level` (UNIQUE), `ResponseTimeHours`, `ResolutionTimeHours` |
| `TicketStatuses` | Workflow statuses | `Code` (UNIQUE), `Name`, `NameAr`, `SortOrder`, `IsFinal` |
| `TicketSequences` | Atomic yearly ticket number counter | PK `Year`, `LastNumber` (locked with `UPDLOCK, HOLDLOCK`) |
| `Tickets` | Core support tickets | `TicketNumber` (UNIQUE), `RowVersion` (concurrency), `IsDeleted` (soft delete global filter), FKs with `NO ACTION`, composite index `(IsDeleted, StatusId, AssignedToUserId)` |
| `TicketComments` | Public replies & internal notes | `TicketId`, `UserId`, `IsInternal`, index `(TicketId, IsInternal)` |
| `TicketAttachments` | Attachment metadata | `StoredFileName` (UNIQUE), `TicketId`, `CommentId`, `FilePath` (relative to secure root outside `wwwroot`) |
| `TicketAssignmentHistory` | Full audit of assignments/reassignments | `TicketId`, `AssignedFromUserId`, `AssignedToUserId`, `AssignedByUserId`, `AssignedAt`, `Notes` |
| `TicketHistory` | Complete ticket change log | `TicketId`, `UserId`, `ActionType`, `OldValue`, `NewValue`, `Details`, `CreatedAt` |
| `Notifications` | In-app user notifications | Composite index `(UserId, IsRead, CreatedAt)` |
| `SystemSettings` | Key-value runtime settings | `SettingKey` (UNIQUE), `SettingValue`, `Description` |
| `__EFMigrationsHistory` | EF Core migration tracking | Initial migration `20261207000000_InitialCreate` |

## Referential Integrity
All domain foreign keys use `DeleteBehavior.Restrict` (`ON DELETE NO ACTION`) to prevent unintended cascading deletes and preserve historical audit trails.
