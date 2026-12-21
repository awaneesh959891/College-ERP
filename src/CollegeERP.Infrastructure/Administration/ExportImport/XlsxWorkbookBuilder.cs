using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using CollegeERP.Application.Administration.Dtos;

namespace CollegeERP.Infrastructure.Administration.ExportImport;

public static class XlsxWorkbookBuilder
{
    public const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private static readonly XNamespace MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace PkgRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";
    private static readonly XNamespace ContentTypesNs = "http://schemas.openxmlformats.org/package/2006/content-types";

    public static ExcelExportFileDto Build(
        string fileName,
        string sheetName,
        IReadOnlyList<string> headers,
        IReadOnlyList<IReadOnlyList<object?>> rows)
    {
        var safeSheet = SanitizeSheetName(sheetName);
        var normalizedFileName = fileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
            ? fileName
            : $"{fileName}.xlsx";

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            WriteXml(zip, "[Content_Types].xml", new XDocument(
                new XElement(ContentTypesNs + "Types",
                    new XElement(ContentTypesNs + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
                    new XElement(ContentTypesNs + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")),
                    new XElement(ContentTypesNs + "Override", new XAttribute("PartName", "/xl/workbook.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml")),
                    new XElement(ContentTypesNs + "Override", new XAttribute("PartName", "/xl/worksheets/sheet1.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml")),
                    new XElement(ContentTypesNs + "Override", new XAttribute("PartName", "/xl/styles.xml"), new XAttribute("ContentType", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"))
                )));

            WriteXml(zip, "_rels/.rels", new XDocument(
                new XElement(PkgRelNs + "Relationships",
                    new XElement(PkgRelNs + "Relationship",
                        new XAttribute("Id", "rId1"),
                        new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument"),
                        new XAttribute("Target", "xl/workbook.xml"))
                )));

            WriteXml(zip, "xl/_rels/workbook.xml.rels", new XDocument(
                new XElement(PkgRelNs + "Relationships",
                    new XElement(PkgRelNs + "Relationship",
                        new XAttribute("Id", "rId1"),
                        new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet"),
                        new XAttribute("Target", "worksheets/sheet1.xml")),
                    new XElement(PkgRelNs + "Relationship",
                        new XAttribute("Id", "rId2"),
                        new XAttribute("Type", "http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles"),
                        new XAttribute("Target", "styles.xml"))
                )));

            WriteXml(zip, "xl/workbook.xml", new XDocument(
                new XElement(MainNs + "workbook",
                    new XAttribute(XNamespace.Xmlns + "r", RelNs.NamespaceName),
                    new XElement(MainNs + "sheets",
                        new XElement(MainNs + "sheet",
                            new XAttribute("name", safeSheet),
                            new XAttribute("sheetId", 1),
                            new XAttribute(RelNs + "id", "rId1"))
                    ))));

            WriteXml(zip, "xl/styles.xml", new XDocument(
                new XElement(MainNs + "styleSheet",
                    new XElement(MainNs + "fonts", new XAttribute("count", 2),
                        new XElement(MainNs + "font",
                            new XElement(MainNs + "sz", new XAttribute("val", 11)),
                            new XElement(MainNs + "name", new XAttribute("val", "Calibri"))),
                        new XElement(MainNs + "font",
                            new XElement(MainNs + "b"),
                            new XElement(MainNs + "sz", new XAttribute("val", 11)),
                            new XElement(MainNs + "color", new XAttribute("rgb", "FFFFFFFF")),
                            new XElement(MainNs + "name", new XAttribute("val", "Calibri")))
                    ),
                    new XElement(MainNs + "fills", new XAttribute("count", 3),
                        new XElement(MainNs + "fill", new XElement(MainNs + "patternFill", new XAttribute("patternType", "none"))),
                        new XElement(MainNs + "fill", new XElement(MainNs + "patternFill", new XAttribute("patternType", "gray125"))),
                        new XElement(MainNs + "fill",
                            new XElement(MainNs + "patternFill", new XAttribute("patternType", "solid"),
                                new XElement(MainNs + "fgColor", new XAttribute("rgb", "FF4F46E5"))))
                    ),
                    new XElement(MainNs + "borders", new XAttribute("count", 1),
                        new XElement(MainNs + "border",
                            new XElement(MainNs + "left"), new XElement(MainNs + "right"),
                            new XElement(MainNs + "top"), new XElement(MainNs + "bottom"),
                            new XElement(MainNs + "diagonal"))),
                    new XElement(MainNs + "cellXfs", new XAttribute("count", 2),
                        new XElement(MainNs + "xf", new XAttribute("fontId", 0), new XAttribute("fillId", 0), new XAttribute("borderId", 0)),
                        new XElement(MainNs + "xf", new XAttribute("fontId", 1), new XAttribute("fillId", 2), new XAttribute("borderId", 0), new XAttribute("applyFont", 1), new XAttribute("applyFill", 1))
                    ))));

            var sheetData = new XElement(MainNs + "sheetData");
            sheetData.Add(BuildRow(1, headers.Cast<object?>().ToList(), styleIndex: 1));

            for (var r = 0; r < rows.Count; r++)
            {
                sheetData.Add(BuildRow(r + 2, rows[r], styleIndex: 0));
            }

            WriteXml(zip, "xl/worksheets/sheet1.xml", new XDocument(
                new XElement(MainNs + "worksheet", sheetData)));
        }

        return new ExcelExportFileDto(normalizedFileName, ExcelContentType, ms.ToArray());
    }

    private static XElement BuildRow(int rowIndex, IReadOnlyList<object?> values, int styleIndex)
    {
        var row = new XElement(MainNs + "row", new XAttribute("r", rowIndex));
        for (var c = 0; c < values.Count; c++)
        {
            var cellRef = $"{ToColumnLetters(c)}{rowIndex}";
            var val = values[c];

            if (val is int or long or decimal or double or float)
            {
                var numText = Convert.ToString(val, CultureInfo.InvariantCulture) ?? "0";
                var cell = new XElement(MainNs + "c",
                    new XAttribute("r", cellRef),
                    styleIndex > 0 ? new XAttribute("s", styleIndex) : null,
                    new XElement(MainNs + "v", numText));
                row.Add(cell);
            }
            else
            {
                var str = SanitizeXmlString(val switch
                {
                    DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    DateTimeOffset dto => dto.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                    bool b => b ? "Yes" : "No",
                    _ => val?.ToString() ?? string.Empty
                });

                var cell = new XElement(MainNs + "c",
                    new XAttribute("r", cellRef),
                    new XAttribute("t", "inlineStr"),
                    styleIndex > 0 ? new XAttribute("s", styleIndex) : null,
                    new XElement(MainNs + "is",
                        new XElement(MainNs + "t",
                            new XAttribute(XNamespace.Xml + "space", "preserve"),
                            str)));
                row.Add(cell);
            }
        }

        return row;
    }

    private static string ToColumnLetters(int index)
    {
        var sb = new StringBuilder();
        var n = index;
        while (n >= 0)
        {
            sb.Insert(0, (char)('A' + (n % 26)));
            n = (n / 26) - 1;
        }

        return sb.ToString();
    }

    private static string SanitizeSheetName(string name)
    {
        var invalid = new[] { ':', '\\', '/', '?', '*', '[', ']' };
        var cleaned = new string(name.Where(c => !invalid.Contains(c)).ToArray()).Trim();
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            return "Export";
        }

        return cleaned.Length > 31 ? cleaned[..31] : cleaned;
    }

    private static string SanitizeXmlString(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(input.Length);
        foreach (var ch in input)
        {
            if (ch == 0x9 || ch == 0xA || ch == 0xD || (ch >= 0x20 && ch <= 0xD7FF) || (ch >= 0xE000 && ch <= 0xFFFD))
            {
                sb.Append(ch);
            }
        }

        return sb.ToString();
    }

    private static void WriteXml(ZipArchive zip, string path, XDocument doc)
    {
        var entry = zip.CreateEntry(path, CompressionLevel.Optimal);
        using var stream = entry.Open();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false));
        doc.Save(writer, SaveOptions.DisableFormatting);
    }
}
