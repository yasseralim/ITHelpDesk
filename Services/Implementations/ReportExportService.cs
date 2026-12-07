using ClosedXML.Excel;
using IThelp.Services.Interfaces;
using IThelp.ViewModels;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace IThelp.Services.Implementations;

public class ReportExportService : IReportExportService
{
    static ReportExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] ExportToExcel(GeneralReportVm report, ReportFilterVm filter, bool isArabic)
    {
        using var workbook = new XLWorkbook();

        // Sheet 1: Summary
        var summary = workbook.Worksheets.Add(isArabic ? "ملخص التقارير" : "Summary");
        summary.RightToLeft = isArabic;
        summary.Cell(1, 1).Value = isArabic ? "تقرير نظام الدعم الفني IT HelpDesk" : "IT HelpDesk Report Summary";
        summary.Cell(1, 1).Style.Font.Bold = true;
        summary.Cell(1, 1).Style.Font.FontSize = 14;

        var metrics = new (string Label, object Value)[]
        {
            (isArabic ? "إجمالي التذاكر" : "Total Tickets", report.TotalTickets),
            (isArabic ? "التذاكر المفتوحة" : "Open Tickets", report.OpenTickets),
            (isArabic ? "التذاكر المعلقة" : "Pending Tickets", report.PendingTickets),
            (isArabic ? "التذاكر المحلولة" : "Resolved Tickets", report.ResolvedTickets),
            (isArabic ? "التذاكر المغلقة" : "Closed Tickets", report.ClosedTickets),
            (isArabic ? "غير معينة" : "Unassigned Tickets", report.UnassignedTickets),
            (isArabic ? "المتأخرة (SLA)" : "Overdue Tickets", report.OverdueTickets),
            (isArabic ? "أُعيد فتحها" : "Reopened Tickets", report.ReopenedTickets),
            (isArabic ? "متوسط وقت الاستجابة (ساعة)" : "Avg Response Time (hrs)", report.AvgResponseHours?.ToString("F2") ?? "-"),
            (isArabic ? "متوسط وقت الحل (ساعة)" : "Avg Resolution Time (hrs)", report.AvgResolutionHours?.ToString("F2") ?? "-")
        };

        for (int i = 0; i < metrics.Length; i++)
        {
            summary.Cell(i + 3, 1).Value = metrics[i].Label;
            summary.Cell(i + 3, 1).Style.Font.Bold = true;
            summary.Cell(i + 3, 2).Value = metrics[i].Value.ToString();
        }
        summary.Columns().AdjustToContents();

        // Sheet 2: Breakdowns
        var breakdown = workbook.Worksheets.Add(isArabic ? "التوزيع" : "Breakdowns");
        breakdown.RightToLeft = isArabic;
        int row = 1;
        row = WriteBreakdownTable(breakdown, row, isArabic ? "حسب الحالة" : "By Status", report.ByStatus, isArabic);
        row = WriteBreakdownTable(breakdown, row + 2, isArabic ? "حسب الأولوية" : "By Priority", report.ByPriority, isArabic);
        WriteBreakdownTable(breakdown, row + 2, isArabic ? "حسب التصنيف" : "By Category", report.ByCategory, isArabic);
        breakdown.Columns().AdjustToContents();

        // Sheet 3: Agent Performance
        var agents = workbook.Worksheets.Add(isArabic ? "أداء الفنيين" : "Agent Performance");
        agents.RightToLeft = isArabic;
        var headers = isArabic
            ? new[] { "الفني", "المسندة", "المفتوحة", "المعلقة", "المحلولة", "المغلقة", "المتأخرة", "أُعيد فتحها", "متوسط الاستجابة (س)", "متوسط الحل (س)" }
            : new[] { "Agent", "Assigned", "Open", "Pending", "Resolved", "Closed", "Overdue", "Reopened", "Avg Response (h)", "Avg Resolution (h)" };

        for (int c = 0; c < headers.Length; c++)
        {
            agents.Cell(1, c + 1).Value = headers[c];
            agents.Cell(1, c + 1).Style.Font.Bold = true;
            agents.Cell(1, c + 1).Style.Fill.BackgroundColor = XLColor.LightGray;
        }

        for (int r = 0; r < report.AgentPerformance.Count; r++)
        {
            var a = report.AgentPerformance[r];
            agents.Cell(r + 2, 1).Value = a.AgentName;
            agents.Cell(r + 2, 2).Value = a.TotalAssigned;
            agents.Cell(r + 2, 3).Value = a.OpenCount;
            agents.Cell(r + 2, 4).Value = a.PendingCount;
            agents.Cell(r + 2, 5).Value = a.ResolvedCount;
            agents.Cell(r + 2, 6).Value = a.ClosedCount;
            agents.Cell(r + 2, 7).Value = a.OverdueCount;
            agents.Cell(r + 2, 8).Value = a.ReopenedCount;
            agents.Cell(r + 2, 9).Value = a.AvgResponseHours?.ToString("F2") ?? "-";
            agents.Cell(r + 2, 10).Value = a.AvgResolutionHours?.ToString("F2") ?? "-";
        }
        agents.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static int WriteBreakdownTable(IXLWorksheet sheet, int startRow, string title, List<BreakdownItemVm> items, bool isArabic)
    {
        sheet.Cell(startRow, 1).Value = title;
        sheet.Cell(startRow, 1).Style.Font.Bold = true;
        sheet.Cell(startRow + 1, 1).Value = isArabic ? "البند" : "Item";
        sheet.Cell(startRow + 1, 2).Value = isArabic ? "العدد" : "Count";
        sheet.Cell(startRow + 1, 3).Value = isArabic ? "النسبة %" : "Percentage %";
        sheet.Range(startRow + 1, 1, startRow + 1, 3).Style.Font.Bold = true;

        int r = startRow + 2;
        foreach (var item in items)
        {
            sheet.Cell(r, 1).Value = isArabic ? item.LabelAr : item.Label;
            sheet.Cell(r, 2).Value = item.Count;
            sheet.Cell(r, 3).Value = item.Percentage;
            r++;
        }
        return r;
    }

    public byte[] ExportToPdf(GeneralReportVm report, ReportFilterVm filter, bool isArabic)
    {
        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().Text(isArabic ? "IT HelpDesk — تقرير الأداء والتذاكر" : "IT HelpDesk — Performance & Tickets Report")
                        .SemiBold().FontSize(16).FontColor(Colors.Blue.Darken2);
                    col.Item().Text($"Generated UTC: {DateTime.UtcNow:yyyy-MM-dd HH:mm}")
                        .FontSize(9).FontColor(Colors.Grey.Darken1);
                });

                page.Content().PaddingVertical(12).Column(col =>
                {
                    col.Spacing(12);

                    col.Item().Text(isArabic ? "الملخص العام" : "General Summary").Bold().FontSize(12);
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cols =>
                        {
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                            cols.RelativeColumn();
                        });

                        AddMetricCell(table, isArabic ? "الإجمالي" : "Total", report.TotalTickets.ToString());
                        AddMetricCell(table, isArabic ? "المفتوحة" : "Open", report.OpenTickets.ToString());
                        AddMetricCell(table, isArabic ? "المحلولة" : "Resolved", report.ResolvedTickets.ToString());
                        AddMetricCell(table, isArabic ? "المغلقة" : "Closed", report.ClosedTickets.ToString());
                        AddMetricCell(table, isArabic ? "غير معينة" : "Unassigned", report.UnassignedTickets.ToString());
                        AddMetricCell(table, isArabic ? "المتأخرة" : "Overdue", report.OverdueTickets.ToString());
                        AddMetricCell(table, isArabic ? "متوسط الاستجابة" : "Avg Response (h)", report.AvgResponseHours?.ToString("F2") ?? "-");
                        AddMetricCell(table, isArabic ? "متوسط الحل" : "Avg Resolution (h)", report.AvgResolutionHours?.ToString("F2") ?? "-");
                    });

                    if (report.AgentPerformance.Count > 0)
                    {
                        col.Item().Text(isArabic ? "أداء فريق الدعم" : "Support Agent Performance").Bold().FontSize(12);
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(cols =>
                            {
                                cols.RelativeColumn(3);
                                cols.RelativeColumn();
                                cols.RelativeColumn();
                                cols.RelativeColumn();
                                cols.RelativeColumn();
                                cols.RelativeColumn();
                            });

                            table.Header(h =>
                            {
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(isArabic ? "الفني" : "Agent").Bold();
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(isArabic ? "المسندة" : "Assigned").Bold();
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(isArabic ? "المحلولة" : "Resolved").Bold();
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(isArabic ? "المغلقة" : "Closed").Bold();
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(isArabic ? "المتأخرة" : "Overdue").Bold();
                                h.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(isArabic ? "متوسط الحل" : "Avg Res (h)").Bold();
                            });

                            foreach (var a in report.AgentPerformance)
                            {
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(a.AgentName);
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(a.TotalAssigned.ToString());
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(a.ResolvedCount.ToString());
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(a.ClosedCount.ToString());
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(a.OverdueCount.ToString());
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4).Text(a.AvgResolutionHours?.ToString("F2") ?? "-");
                            }
                        });
                    }
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.Span("IT HelpDesk System — Page ");
                    x.CurrentPageNumber();
                    x.Span(" / ");
                    x.TotalPages();
                });
            });
        });

        return doc.GeneratePdf();
    }

    private static void AddMetricCell(TableDescriptor table, string label, string value)
    {
        table.Cell().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(6).Column(c =>
        {
            c.Item().Text(label).FontSize(8).FontColor(Colors.Grey.Darken2);
            c.Item().Text(value).FontSize(13).Bold();
        });
    }
}
