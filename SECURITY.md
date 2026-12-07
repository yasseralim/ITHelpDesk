# Security Policy

## Supported Versions

| Version | Supported |
|---|---|
| `1.x` (.NET 10 LTS) | Yes |

## Reporting a Vulnerability

**Please do not report security vulnerabilities through public GitHub issues, discussions, or pull requests.**

Instead, report vulnerabilities privately to the repository maintainers:
1. Use **GitHub Private Vulnerability Reporting** (under the repository's **Security -> Advisories -> Report a vulnerability** tab), if enabled.
2. Otherwise, contact the maintainer directly via the security contact email configured on the repository profile.

### What to Include in Your Report
- A clear description of the vulnerability and its potential impact.
- Affected files, routes, or services.
- Steps to reproduce or a minimal proof of concept (without including real production data or credentials).
- Suggested remediation, if known.

### Response Process
- We aim to acknowledge receipt of vulnerability reports within **72 hours**.
- Confirmed vulnerabilities will be investigated, patched privately, and disclosed responsibly after a fix is available.

## Security Best Practices for Deployers

- **Secrets Management**: Never store real SQL passwords, `InitialAdmin` passwords, or certificates in `appsettings.json` or source control. Use User Secrets in development and Environment Variables or a secret vault in production.
- **Least-Privilege Database Account**: Run the application with a dedicated SQL Server login scoped only to `ITHelpDeskDB` — never use `sa`.
- **Attachment & Key Isolation**: Configure `Attachments:StoragePath` and `DataProtection:KeysPath` outside `wwwroot` and restrict NTFS permissions to the IIS AppPool identity.
- **HTTPS**: Always enforce HTTPS and HSTS in production and set `Encrypt=True;TrustServerCertificate=False;` on your SQL Server connection string with a valid certificate.
- **Initial Admin Cleanup**: Remove `InitialAdmin:*` environment variables after the initial administrator account has been created and its password rotated.
