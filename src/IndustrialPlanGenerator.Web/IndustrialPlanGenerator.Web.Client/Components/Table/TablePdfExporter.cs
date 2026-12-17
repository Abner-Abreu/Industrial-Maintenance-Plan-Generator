using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace IndustrialPlanGenerator.Web.Client.Components.Table;

/// <summary>
/// Generates a PDF from a <see cref="TableSnapshot"/> (the table's visible order).
/// Uses QuestPDF. Mind the license: Community is free only below a certain annual revenue
/// of the organization; check the current terms at https://www.questpdf.com/license/
/// </summary>
public static class TablePdfExporter
{
    private const string HeaderBackground = "#101C2F"; // --color-primary
    private const string BorderColor = "#d5dae3";      // --color-border
    private const string ZebraColor = "#F5F7FA";
    private const int MaxColumnsForPortrait = 6;

    static TablePdfExporter()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] Export(TableSnapshot snapshot, string? title = null)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var landscape = snapshot.Headers.Count > MaxColumnsForPortrait;
        var sortNote = DescribeSort(snapshot);

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(landscape ? PageSizes.A4.Landscape() : PageSizes.A4);
                page.Margin(1.5f, Unit.Centimetre);
                page.DefaultTextStyle(style => style.FontSize(10));

                page.Header().Column(column =>
                {
                    if (!string.IsNullOrWhiteSpace(title))
                        column.Item().Text(title).FontSize(16).SemiBold();
                    if (sortNote is not null)
                        column.Item().Text(sortNote).FontSize(9).FontColor(Colors.Grey.Darken1);
                });

                page.Content().PaddingTop(10).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(2); // name
                        for (var c = 1; c < snapshot.Headers.Count; c++)
                            columns.RelativeColumn();
                    });

                    // The header repeats on every page.
                    table.Header(header =>
                    {
                        foreach (var text in snapshot.Headers)
                            header.Cell().Element(HeaderCell).Text(text).SemiBold().FontColor(Colors.White);
                    });

                    for (var r = 0; r < snapshot.Rows.Count; r++)
                    {
                        var zebra = r % 2 == 1;
                        foreach (var text in snapshot.Rows[r])
                            table.Cell().Element(cell => BodyCell(cell, zebra)).Text(text);
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.DefaultTextStyle(style => style.FontSize(9).FontColor(Colors.Grey.Darken1));
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static string? DescribeSort(TableSnapshot snapshot)
    {
        if (snapshot.SortColumn is not int col || col < 0 || col >= snapshot.Headers.Count)
            return null;

        var direction = snapshot.Descending ? "descending" : "ascending";
        return $"Sorted by \"{snapshot.Headers[col]}\" ({direction})";
    }

    private static IContainer HeaderCell(IContainer container) =>
        container.Background(HeaderBackground).Padding(5);

    private static IContainer BodyCell(IContainer container, bool zebra) =>
        (zebra ? container.Background(ZebraColor) : container)
            .BorderBottom(0.5f)
            .BorderColor(BorderColor)
            .Padding(5);
}