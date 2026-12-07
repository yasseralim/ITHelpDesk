# DEPLOYMENT GUIDE — Windows Server + IIS

## 1. Server Prerequisites
1. Windows Server 2019 / 2022 with **IIS** installed.
2. Install the **.NET 10 ASP.NET Core Hosting Bundle**.
3. Enable the **WebSocket Protocol** feature in IIS (required for Blazor Interactive Server / SignalR):
   - Server Manager -> Add Roles and Features -> Web Server (IIS) -> Application Development -> **WebSocket Protocol**.
4. Valid HTTPS/TLS certificate bound in IIS (port 443).

## 2. Publish Application
```powershell
dotnet publish -c Release -o C:\inetpub\ITHelpDesk
```

## 3. IIS Site & Application Pool Configuration
- Create an Application Pool named `ITHelpDeskPool`:
  - `.NET CLR Version`: **No Managed Code**
  - `Managed Pipeline Mode`: **Integrated**
  - `Start Mode`: **AlwaysRunning**
  - `Idle Time-out`: `0` (recommended for persistent SignalR circuits)
- Create an IIS Site pointing to `C:\inetpub\ITHelpDesk` with HTTPS binding.
- `web.config` is included in the project with `AspNetCoreModuleV2`, `webSocket enabled="true"`, security headers, and `maxAllowedContentLength="26214400"` (25 MB).

## 4. Secure Directories & NTFS Permissions
Create two directories **outside** `wwwroot`:
- `C:\ITHelpDeskData\Attachments`
- `C:\ITHelpDeskData\DataProtectionKeys`

Grant **Modify** permission ONLY to `IIS AppPool\ITHelpDeskPool` on those two directories. Never expose them as IIS virtual directories.

## 5. Production Environment Variables
Configure via IIS Application Pool Environment Variables or Windows Machine Environment Variables:
- `ASPNETCORE_ENVIRONMENT=Production`
- `ConnectionStrings__DefaultConnection=Server=...;Database=ITHelpDeskDB;User Id=ithelpdesk_user;Password=...;Encrypt=True;TrustServerCertificate=False;`
- `Attachments__StoragePath=C:\ITHelpDeskData\Attachments`
- `DataProtection__KeysPath=C:\ITHelpDeskData\DataProtectionKeys`
- `InitialAdmin__UserName`, `InitialAdmin__Email`, `InitialAdmin__Password` (remove after first successful admin creation)

## 6. Backup & Restore
- **Database**: Schedule daily SQL Server Full Backups + hourly Transaction Log backups of `ITHelpDeskDB`.
- **Attachments**: Back up `C:\ITHelpDeskData\Attachments` alongside the database.
- **Data Protection Keys**: Back up `C:\ITHelpDeskData\DataProtectionKeys` securely so auth cookies survive server rebuilds.
