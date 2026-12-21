using System.Text;

namespace CollegeERP.Infrastructure.Administration.ExportImport;

public sealed record CsvParsedRow(
    int RowNumber,
    IReadOnlyDictionary<string, string> Columns);

public static class CsvBulkReader
{
    public static async Task<IReadOnlyList<CsvParsedRow>> ReadAsync(
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        var content = await reader.ReadToEndAsync(cancellationToken);
        var lines = ParseCsvRecords(content);

        if (lines.Count < 2)
        {
            return [];
        }

        var headers = lines[0]
            .Select(h => h.Trim())
            .ToArray();

        var rows = new List<CsvParsedRow>(lines.Count - 1);
        for (var i = 1; i < lines.Count; i++)
        {
            var record = lines[i];
            if (record.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var c = 0; c < headers.Length; c++)
            {
                var header = headers[c];
                if (string.IsNullOrWhiteSpace(header))
                {
                    continue;
                }

                map[header] = c < record.Count ? record[c].Trim() : string.Empty;
            }

            rows.Add(new CsvParsedRow(i + 1, map));
        }

        return rows;
    }

    public static string Get(this CsvParsedRow row, string key, string fallback = "") =>
        row.Columns.TryGetValue(key, out var val) ? val : fallback;

    public static int GetInt(this CsvParsedRow row, string key, int fallback) =>
        row.Columns.TryGetValue(key, out var val) && int.TryParse(val, out var parsed) ? parsed : fallback;

    public static decimal GetDecimal(this CsvParsedRow row, string key, decimal fallback) =>
        row.Columns.TryGetValue(key, out var val) && decimal.TryParse(val, out var parsed) ? parsed : fallback;

    public static bool GetBool(this CsvParsedRow row, string key, bool fallback) =>
        row.Columns.TryGetValue(key, out var val) && bool.TryParse(val, out var parsed) ? parsed : fallback;

    private static List<List<string>> ParseCsvRecords(string text)
    {
        var records = new List<List<string>>();
        var currentRow = new List<string>();
        var currentField = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];

            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        currentField.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    currentField.Append(ch);
                }

                continue;
            }

            switch (ch)
            {
                case '"':
                    inQuotes = true;
                    break;
                case ',':
                    currentRow.Add(currentField.ToString());
                    currentField.Clear();
                    break;
                case '\r':
                    if (i + 1 < text.Length && text[i + 1] == '\n')
                    {
                        i++;
                    }
                    currentRow.Add(currentField.ToString());
                    currentField.Clear();
                    records.Add(currentRow);
                    currentRow = [];
                    break;
                case '\n':
                    currentRow.Add(currentField.ToString());
                    currentField.Clear();
                    records.Add(currentRow);
                    currentRow = [];
                    break;
                default:
                    currentField.Append(ch);
                    break;
            }
        }

        if (currentField.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(currentField.ToString());
            records.Add(currentRow);
        }

        return records;
    }
}
