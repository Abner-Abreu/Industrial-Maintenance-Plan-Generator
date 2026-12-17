using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace IndustrialPlanGenerator.Web.Client.Pages.ReportsPage.Components;

/// <summary>PDF of the plan comparison, with the same grouping as the screen. Runs on the server only.</summary>
public static class ComparisonPdfExporter
{
    static ComparisonPdfExporter()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }
    public static byte[] Export(ComparisonReport report, string? title) =>
        Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(32);
            page.DefaultTextStyle(style => style.FontSize(10));

            page.Header().PaddingBottom(12).Text(title ?? report.Title).FontSize(15).Bold();

            page.Content().Column(column =>
            {
                column.Spacing(10);

                foreach (var line in report.Lines)
                {
                    // Do not leave the name of a line alone at the bottom of a page.
                    column.Item().EnsureSpace(100).Text(line.Name).FontSize(13).Bold();

                    if (line.Plans.Count == 0)
                        column.Item().Text("No plans for this line").FontColor(Colors.Grey.Darken1);

                    foreach (var plan in line.Plans)
                        column.Item().EnsureSpace(80).Table(table => ComposePlan(table, line.Name, plan));
                }
            });

            page.Footer().AlignCenter().Text(text =>
            {
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
            });
        })).GeneratePdf();

    private static void ComposePlan(TableDescriptor table, string lineName, ComparisonPlan plan)
    {
        table.ColumnsDefinition(columns =>
        {
            columns.RelativeColumn(4);
            for (var i = 0; i < 4; i++)
                columns.RelativeColumn();
        });

        // The table header is repeated after a page break, so the rows never lose their plan.
        table.Header(header =>
        {
            header.Cell().ColumnSpan(5).Text($"{plan.Label} ({lineName})").Bold();

            var details = plan.Details.Length > 0 ? $"{plan.Details} | " : "";
            header.Cell().ColumnSpan(5).PaddingBottom(4)
                .Text($"{details}{plan.TaskCountText} | {plan.CriteriaText}")
                .FontColor(Colors.Grey.Darken2);

            header.Cell().BorderBottom(1).Text("System").Bold();
            foreach (var name in new[] { "Low", "Medium", "High", "Total" })
                header.Cell().BorderBottom(1).AlignRight().Text(name).Bold();
        });

        foreach (var row in plan.Systems)
            ComposeRow(table, row, isTotal: false);

        ComposeRow(table, plan.Totals, isTotal: true);
    }

    private static void ComposeRow(TableDescriptor table, ComparisonRow row, bool isTotal)
    {
        IContainer Cell() => isTotal
            ? table.Cell().BorderTop(1).PaddingVertical(2)
            : table.Cell().BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(2);

        var name = Cell().Text(row.System);
        if (isTotal)
            name.Bold();

        foreach (var count in new[] { row.Low, row.Medium, row.High, row.Total })
        {
            var text = Cell().AlignRight().Text(count.ToString());

            if (count == 0)
                text.FontColor(Colors.Grey.Medium);
            if (isTotal)
                text.Bold();
        }
    }
}