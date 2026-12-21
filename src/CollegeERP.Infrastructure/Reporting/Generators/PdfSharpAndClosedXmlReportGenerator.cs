using System.Text;
using ClosedXML.Excel;
using CollegeERP.Application.Reporting.Abstractions;
using CollegeERP.Application.Reporting.Dtos;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace CollegeERP.Infrastructure.Reporting.Generators;

internal sealed class PdfSharpAndClosedXmlReportGenerator : IReportDocumentGenerator
{
    static PdfSharpAndClosedXmlReportGenerator()
    {
        GlobalFontSettings.FontResolver ??= new SystemArialFontResolver();
    }

    private sealed class SystemArialFontResolver : IFontResolver
    {
        public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
            => new(isBold ? "arial-bold" : "arial-regular");

        public byte[]? GetFont(string faceName)
        {
            var fontsDir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            var candidates = faceName == "arial-bold"
                ? new[] { "arialbd.ttf", "segoeuib.ttf", "calibrib.ttf", "arial.ttf" }
                : new[] { "arial.ttf", "segoeui.ttf", "calibri.ttf" };

            foreach (var file in candidates)
            {
                var path = Path.Combine(fontsDir, file);
                if (File.Exists(path))
                {
                    return File.ReadAllBytes(path);
                }
            }

            return null;
        }
    }

    public byte[] GeneratePdf(ReportDataResultDto data, string collegeName)
    {
        using var doc = new PdfDocument();
        doc.Info.Title = data.Title;
        doc.Info.Author = collegeName;
        doc.Info.Subject = data.Subtitle;

        var titleFont = new XFont("Arial", 15, XFontStyleEx.Bold);
        var subtitleFont = new XFont("Arial", 9, XFontStyleEx.Regular);
        var sectionFont = new XFont("Arial", 10, XFontStyleEx.Bold);
        var cellFont = new XFont("Arial", 8, XFontStyleEx.Regular);
        var cellBoldFont = new XFont("Arial", 8, XFontStyleEx.Bold);

        var headerBg = new XSolidBrush(XColor.FromArgb(30, 64, 175));
        var kpiBg = new XSolidBrush(XColor.FromArgb(241, 245, 249));
        var zebraBg = new XSolidBrush(XColor.FromArgb(248, 250, 252));
        var borderPen = new XPen(XColor.FromArgb(203, 213, 225), 0.5);

        PdfPage page = doc.AddPage();
        page.Orientation = PdfSharp.PageOrientation.Landscape;
        XGraphics gfx = XGraphics.FromPdfPage(page);

        void DrawPageHeader(PdfPage p, XGraphics g, int pageIndex)
        {
            g.DrawString(collegeName, subtitleFont, XBrushes.DimGray, new XRect(32, 20, p.Width.Point - 64, 14), XStringFormats.TopLeft);
            g.DrawString(data.Title, titleFont, XBrushes.Black, new XRect(32, 34, p.Width.Point - 64, 22), XStringFormats.TopLeft);
            g.DrawString($"{data.Subtitle}  |  Filters: {data.AppliedFiltersSummary}  |  Generated: {data.GeneratedAtUtc:yyyy-MM-dd HH:mm} UTC",
                subtitleFont, XBrushes.Gray, new XRect(32, 56, p.Width.Point - 64, 14), XStringFormats.TopLeft);
            g.DrawString($"Page {pageIndex}", subtitleFont, XBrushes.Gray, new XRect(32, p.Height.Point - 26, p.Width.Point - 64, 14), XStringFormats.TopRight);
        }

        var pageNo = 1;
        DrawPageHeader(page, gfx, pageNo);

        double y = 78;
        double usableWidth = page.Width.Point - 64;

        // KPI Summary Cards
        if (data.Kpis.Count > 0)
        {
            int kpiCount = Math.Min(data.Kpis.Count, 4);
            double cardWidth = (usableWidth - (kpiCount - 1) * 10) / kpiCount;
            for (int i = 0; i < kpiCount; i++)
            {
                var kpi = data.Kpis[i];
                double x = 32 + i * (cardWidth + 10);
                var rect = new XRect(x, y, cardWidth, 40);
                gfx.DrawRectangle(borderPen, kpiBg, rect);
                gfx.DrawString(Truncate(kpi.Label, 28), subtitleFont, XBrushes.Gray, new XRect(x + 8, y + 5, cardWidth - 16, 12), XStringFormats.TopLeft);
                gfx.DrawString(Truncate(kpi.Value, 24), sectionFont, XBrushes.Black, new XRect(x + 8, y + 19, cardWidth - 16, 16), XStringFormats.TopLeft);
            }
            y += 52;
        }

        // Table Header
        var colCount = Math.Max(1, Math.Min(data.Columns.Count, 8));
        double colWidth = usableWidth / colCount;

        void DrawTableHeader()
        {
            var rect = new XRect(32, y, usableWidth, 20);
            gfx.DrawRectangle(headerBg, rect);
            for (int c = 0; c < colCount; c++)
            {
                gfx.DrawString(
                    Truncate(data.Columns[c], 22),
                    cellBoldFont,
                    XBrushes.White,
                    new XRect(36 + c * colWidth, y + 5, colWidth - 8, 14),
                    XStringFormats.TopLeft);
            }
            y += 20;
        }

        if (data.Columns.Count > 0)
        {
            DrawTableHeader();
            for (int r = 0; r < data.Rows.Count; r++)
            {
                if (y + 18 > page.Height.Point - 36)
                {
                    gfx.Dispose();
                    page = doc.AddPage();
                    page.Orientation = PdfSharp.PageOrientation.Landscape;
                    gfx = XGraphics.FromPdfPage(page);
                    pageNo++;
                    DrawPageHeader(page, gfx, pageNo);
                    y = 78;
                    DrawTableHeader();
                }

                var rowRect = new XRect(32, y, usableWidth, 18);
                if (r % 2 == 1)
                {
                    gfx.DrawRectangle(zebraBg, rowRect);
                }
                gfx.DrawLine(borderPen, 32, y + 18, 32 + usableWidth, y + 18);

                var row = data.Rows[r];
                for (int c = 0; c < colCount; c++)
                {
                    var val = c < row.Count ? row[c] : string.Empty;
                    gfx.DrawString(
                        Truncate(val, 24),
                        cellFont,
                        XBrushes.Black,
                        new XRect(36 + c * colWidth, y + 4, colWidth - 8, 12),
                        XStringFormats.TopLeft);
                }

                y += 18;
            }
        }

        gfx.Dispose();
        using var ms = new MemoryStream();
        doc.Save(ms, false);
        return ms.ToArray();
    }

    public byte[] GenerateExcel(ReportDataResultDto data, string collegeName)
    {
        using var workbook = new XLWorkbook();

        // Sheet 1: Summary & Chart Series
        var summarySheet = workbook.Worksheets.Add("Summary");
        summarySheet.Cell(1, 1).Value = collegeName;
        summarySheet.Cell(1, 1).Style.Font.Bold = true;
        summarySheet.Cell(2, 1).Value = data.Title;
        summarySheet.Cell(2, 1).Style.Font.Bold = true;
        summarySheet.Cell(2, 1).Style.Font.FontSize = 14;
        summarySheet.Cell(3, 1).Value = $"Category: {data.Category} | Filters: {data.AppliedFiltersSummary} | Generated: {data.GeneratedAtUtc:O}";

        int row = 5;
        summarySheet.Cell(row, 1).Value = "KPI Metric";
        summarySheet.Cell(row, 2).Value = "Value";
        summarySheet.Cell(row, 3).Value = "Notes";
        summarySheet.Range(row, 1, row, 3).Style.Font.Bold = true;
        summarySheet.Range(row, 1, row, 3).Style.Fill.BackgroundColor = XLColor.FromArgb(30, 64, 175);
        summarySheet.Range(row, 1, row, 3).Style.Font.FontColor = XLColor.White;
        row++;

        foreach (var kpi in data.Kpis)
        {
            summarySheet.Cell(row, 1).Value = kpi.Label;
            summarySheet.Cell(row, 2).Value = kpi.Value;
            summarySheet.Cell(row, 3).Value = kpi.Hint ?? string.Empty;
            row++;
        }

        row += 1;
        summarySheet.Cell(row, 1).Value = "Series Breakdown";
        summarySheet.Cell(row, 2).Value = "Value";
        summarySheet.Cell(row, 3).Value = "Detail";
        summarySheet.Range(row, 1, row, 3).Style.Font.Bold = true;
        summarySheet.Range(row, 1, row, 3).Style.Fill.BackgroundColor = XLColor.LightGray;
        row++;

        foreach (var pt in data.PrimarySeries)
        {
            summarySheet.Cell(row, 1).Value = pt.Label;
            summarySheet.Cell(row, 2).Value = pt.Value;
            summarySheet.Cell(row, 3).Value = pt.SubLabel ?? string.Empty;
            row++;
        }
        summarySheet.Columns().AdjustToContents();

        // Sheet 2: Detailed Rows
        var dataSheet = workbook.Worksheets.Add("Data");
        for (int c = 0; c < data.Columns.Count; c++)
        {
            var cell = dataSheet.Cell(1, c + 1);
            cell.Value = data.Columns[c];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromArgb(30, 64, 175);
            cell.Style.Font.FontColor = XLColor.White;
        }

        for (int r = 0; r < data.Rows.Count; r++)
        {
            var values = data.Rows[r];
            for (int c = 0; c < data.Columns.Count; c++)
            {
                dataSheet.Cell(r + 2, c + 1).Value = c < values.Count ? values[c] : string.Empty;
            }
        }

        dataSheet.SheetView.FreezeRows(1);
        dataSheet.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    public byte[] GenerateCsv(ReportDataResultDto data)
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(',', data.Columns.Select(EscapeCsv)));
        foreach (var row in data.Rows)
        {
            sb.AppendLine(string.Join(',', data.Columns.Select((_, idx) => EscapeCsv(idx < row.Count ? row[idx] : string.Empty))));
        }
        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private static string Truncate(string? value, int maxLen) =>
        string.IsNullOrEmpty(value) ? string.Empty : value.Length <= maxLen ? value : value[..(maxLen - 1)] + ".";

    private static string EscapeCsv(string? value)
    {
        var raw = value ?? string.Empty;
        return raw.Contains(',') || raw.Contains('"') || raw.Contains('\n')
            ? $"\"{raw.Replace("\"", "\"\"")}\""
            : raw;
    }
}
