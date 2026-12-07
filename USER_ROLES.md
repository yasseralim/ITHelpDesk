# USER ROLES & PERMISSIONS — ITHelpDesk

All permissions are enforced server-side inside Services using ASP.NET Core Authorization Policies and Resource-Based Authorization (`TicketAuthorizationHandler`).

| Capability | Admin | ITSupervisor | SupportAgent | Employee |
|---|:---:|:---:|:---:|:---:|
| Create Ticket | Yes | Yes | Yes | Yes |
| View Own Tickets | Yes | Yes | Yes | Yes |
| View Assigned Tickets | Yes | Yes | Yes (Assigned Only) | No |
| View All Tickets | Yes | Yes | No | No |
| View Unassigned Queue | Yes | Yes | No | No |
| Manual Assign / Reassign | Yes | Yes | No | No |
| Change Ticket Priority | Yes | Yes | No | No |
| Update Workflow Status | Yes | Yes | Assigned Only | Close/Reopen Own* |
| Add Public Comment / Upload Attachment | Yes | Yes | Assigned Only | Own Only |
| Add / View Internal Notes | Yes | Yes | Assigned Only | **Never** |
| View Reports & Export Excel/PDF | Yes | Yes | No | No |
| View Support Team Workload | Yes | Yes | No | No |
| Manage Users, Roles, Depts, Categories, Settings | Yes | No | No | No |

*\*Employee reopen of Resolved tickets depends on the `AllowEmployeeReopen` system setting.*

## Deactivated Accounts
Users with `IsActive = false` are blocked at login and immediately signed out on subsequent requests by `ActiveUserMiddleware`.
