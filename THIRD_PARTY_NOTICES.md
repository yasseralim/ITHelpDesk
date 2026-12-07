# Third-Party Notices & Dependency Licenses

**ITHelpDesk** is licensed under the [MIT License](LICENSE). The project references third-party NuGet packages, each governed by its own license terms. Below is the verified license inventory from package metadata.

## Direct NuGet Dependencies (`IThelp.csproj`)

| Package | Version | License | Notes |
|---|---|---|---|
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | `10.0.12` | MIT | Permissive |
| `Microsoft.EntityFrameworkCore.SqlServer` | `10.0.12` | MIT | Permissive (pulls Microsoft SQL/MSAL native runtimes below) |
| `Microsoft.EntityFrameworkCore.Tools` | `10.0.12` | MIT | Development/build tooling (`PrivateAssets="all"`) |
| `Microsoft.FluentUI.AspNetCore.Components` | `4.14.5` | MIT | Permissive |
| `Microsoft.FluentUI.AspNetCore.Components.Icons` | `4.14.5` | MIT | Permissive |
| `ClosedXML` | `0.105.1` | MIT | Permissive (Excel `.xlsx` export) |
| **`QuestPDF`** | **`2026.9.2`** | **QuestPDF License (`LICENSE.md`) — Non-OSI Dual Source-Available / Commercial** | **Requires license eligibility review before use (see below)** |

## Notable Transitive Dependencies

| Package | Version | License | Notes |
|---|---|---|---|
| `SixLabors.Fonts` | `1.0.0` | Apache-2.0 | Transitive via `ClosedXML`. Note: Newer `SixLabors.Fonts` versions (> 1.0.x) may use the Six Labors Split License; verify before upgrading. |
| `DocumentFormat.OpenXml` & `.Framework` | `3.1.1` | MIT | Transitive via `ClosedXML` |
| `ClosedXML.Parser`, `ExcelNumberFormat`, `RBush.Signed` | Various | MIT | Transitive via `ClosedXML` |
| `Azure.Core`, `Azure.Identity`, `Newtonsoft.Json`, `Humanizer.Core`, `Mono.TextTemplating` | Various | MIT | Transitive via EF Core / SqlClient |
| `Microsoft.Data.SqlClient.SNI.runtime` | `6.0.2` | Microsoft Software License Terms (`LICENSE.txt`) | Native SQL Server SNI runtime binary redistributable (via `Microsoft.Data.SqlClient`) |
| `Microsoft.Identity.Client.NativeInterop` | `0.20.6` | Microsoft License (`LICENSE`) | Native MSAL interop binary redistributable (via `Microsoft.Data.SqlClient`) |

---

## Detailed Review: QuestPDF (`2026.9.2`)

QuestPDF is used exclusively in `Services/Implementations/ReportExportService.cs` to generate PDF exports of HelpDesk reports.

- **Not MIT / Not OSI Open Source**: QuestPDF is distributed under a source-available/commercial license (`LICENSE.md`), not the MIT License.
- **Community License Restrictions**:
  - Eligibility depends on entity type and annual gross revenue (under USD $1,000,000 for qualifying private businesses, or qualifying individuals, charities, academic institutions, and open-source projects).
  - **Publicly traded companies and government/public-sector entities are not eligible** for the Community License regardless of revenue.
- **Commercial Tiers (Professional / Enterprise)**:
  - Organizations exceeding the revenue threshold or excluded by entity type must obtain a paid Professional (up to 10 developers) or Enterprise (more than 10 developers) license.
- **Code Location**: `Services/Implementations/ReportExportService.cs` currently sets `QuestPDF.Settings.License = LicenseType.Community;`. Any user or organization deploying ITHelpDesk must verify their own eligibility and update this setting or replace QuestPDF with an OSI-licensed PDF library if required.
