# Contributing to ITHelpDesk

Thank you for your interest in contributing to **ITHelpDesk**! Following these guidelines helps keep the codebase clean, secure, and maintainable.

## Contribution Workflow

1. **Fork** the repository and clone your fork locally.
2. **Create a feature or fix branch** from `main` (never commit directly to `main`).
3. **Configure local secrets** using `.NET User Secrets` (see [INSTALLATION_GUIDE.md](INSTALLATION_GUIDE.md)) — never commit connection strings or passwords.
4. **Make your changes** following the architecture and code quality rules below.
5. **Verify locally** that your changes build cleanly, respect both Arabic (`ar-EG` RTL) and English (`en-US` LTR), and pass manual security checks.
6. **Open a Pull Request** targeting `main` with a clear description of the change.

## Branch Naming Conventions

Use descriptive, lowercase, hyphen-separated branch names with a type prefix:
- `feat/<short-description>` — new features (e.g., `feat/sla-business-hours`)
- `fix/<short-description>` — bug fixes (e.g., `fix/ticket-filter-pagination`)
- `docs/<short-description>` — documentation improvements (e.g., `docs/iis-deployment`)
- `refactor/<short-description>` — internal refactoring without behavior changes
- `security/<short-description>` — security hardening

## Commit Message Conventions

Follow [Conventional Commits](https://www.conventionalcommits.org/):
```
<type>(<scope>): <concise imperative summary>
```
Examples:
- `feat(tickets): add category change history logging`
- `fix(attachments): validate uppercase file extensions`
- `docs(readme): add SQL Server migration instructions`
- `chore(deps): update EF Core packages to 10.0.12`

## Pull Request Requirements

Before submitting a PR, ensure:
- [ ] No secrets, connection strings, personal data, or `App_Data/` files are included.
- [ ] All UI text is localized in both `Resources/SharedResource.ar-EG.resx` and `Resources/SharedResource.en-US.resx`.
- [ ] UI changes work properly in both **RTL (Arabic)** and **LTR (English)** and responsive layouts.
- [ ] Business logic stays inside `Services/` (not inside `.razor` components).
- [ ] All service methods enforce server-side authorization (`IAuthorizationService` / roles).
- [ ] Database schema changes include a valid EF Core migration (non-destructive).
- [ ] Relevant documentation (`README.md`, `DATABASE_SCHEMA.md`, `CHANGELOG.md`) is updated if needed.

## Code Quality Expectations

- Target **.NET 10 LTS** (`net10.0`) with nullable reference types enabled (`<Nullable>enable</Nullable>`).
- Use `IDbContextFactory<ApplicationDbContext>` inside services for Blazor Interactive Server safety.
- Use `AsNoTracking()` for read-only EF Core queries and `async`/`await` with `CancellationToken` for I/O operations.
- Follow standard C# naming conventions (PascalCase for types/methods/properties, `_camelCase` for private fields).
- Keep PRs focused and reasonably sized.
