# INSTALLATION GUIDE — ITHelpDesk

## Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/) (LTS)
- Microsoft SQL Server 2019 / 2022
- Visual Studio 2022/2026 or VS Code / .NET CLI

## Step 1: Database Setup
Run `Database/CreateDatabaseAndSchema.sql` on your SQL Server instance (replace `<CHANGE_ME_STRONG_PASSWORD>` with a strong password before executing), OR apply EF Core migrations after configuring your connection string:
```powershell
dotnet ef database update
```

## Step 2: Configure Local Secrets (Development)
Never store real credentials in `appsettings.json`. Use .NET User Secrets:
```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR_SERVER;Database=ITHelpDeskDB;User Id=ithelpdesk_user;Password=YOUR_PASSWORD;TrustServerCertificate=True;MultipleActiveResultSets=true;"
dotnet user-secrets set "InitialAdmin:UserName" "admin"
dotnet user-secrets set "InitialAdmin:Email" "admin@yourcompany.local"
dotnet user-secrets set "InitialAdmin:Password" "StrongAdminPass123"
dotnet user-secrets set "InitialAdmin:FullName" "System Administrator"
```

## Step 3: Restore & Run
```powershell
dotnet restore
dotnet run
```
On first startup, `DatabaseSeeder` creates any missing roles/lookups and provisions the initial `Admin` user from your configured User Secrets or Environment Variables.
