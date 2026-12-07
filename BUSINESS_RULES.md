# BUSINESS RULES — ITHelpDesk

## 1. Ticket Creation
- Requester (`CreatedByUserId`) is always set server-side from the authenticated user's identity. Employees cannot create tickets on behalf of other users.
- Employees cannot select or assign a support agent at creation time.
- Initial status is always `New`.
- `TicketNumber` is generated atomically using `{TicketPrefix}-{YYYY}-{000001}` via `TicketSequences` with `UPDLOCK, HOLDLOCK` inside a database transaction.

## 2. Manual Assignment (Mandatory)
- Automatic ticket assignment is strictly disabled.
- Only `ITSupervisor` and `Admin` can assign or reassign tickets.
- The target agent must have `IsActive = true` and belong to `SupportAgent`, `ITSupervisor`, or `Admin`.
- Assigning a `New` ticket transitions its status to `Assigned`, records `TicketAssignmentHistory` and `TicketHistory`, and notifies both the agent and requester.
- Reassignment preserves all previous assignment records.

## 3. Ticket Workflow (`TicketWorkflowService`)
Allowed transitions:
`New -> Assigned -> InProgress -> Pending -> InProgress -> Resolved -> Closed`
- A `New` ticket cannot be closed without being assigned and processed.
- `Resolved` sets `ResolvedAt = DateTime.UtcNow`.
- `Closed` sets `ClosedAt = DateTime.UtcNow`.
- Reopening (`Resolved -> InProgress` or `Closed -> InProgress`) increments `ReopenCount`, clears `ResolvedAt`/`ClosedAt`, and logs `Ticket Reopened`.
  - `ITSupervisor` / `Admin` can reopen `Resolved` or `Closed` tickets.
  - `Employee` (ticket owner) can reopen `Resolved` tickets only when `SystemSettings.AllowEmployeeReopen = true`.
- Optimistic concurrency is enforced via `Tickets.RowVersion`.

## 4. Internal Notes & Attachments
- Internal notes (`IsInternal = true`) can only be created and viewed by `SupportAgent`, `ITSupervisor`, and `Admin`.
- Employees never receive internal comments or attachments linked to internal comments.
- Attachments are validated by extension, maximum size (default 10 MB), and file magic bytes, stored outside `wwwroot` under randomized filenames, and streamed only after resource-based authorization.

## 5. SLA (v1)
- Response and Resolution due dates are calculated from priority-based targets (overridable in `SystemSettings`).
- First response timestamp is captured when support staff first moves the ticket to `InProgress` or posts a public reply.
- *Note*: v1 computes calendar UTC hours. The `ISlaService` contract is structured to accept a business-hours/holiday calendar provider in a future release without breaking callers.
