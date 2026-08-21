using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;

namespace CsvPeek.Core;

/// <summary>
/// Reads a delimited text file into headers plus raw string rows.
/// Uses CsvHelper's low-level parser so that malformed rows do not abort the read.
/// </summary>
public class CsvLoader
{
    public const int DefaultMaxRows = 200_000;

    public (List<string> Headers, List<string[]> Rows, bool Truncated) Load(
        string path, int maxRows = DefaultMaxRows)
    {
        if (!File.Exists(path))
            throw new FileNotFoundException("CSV file not found.", path);

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            BadDataFound = null,
            MissingFieldFound = null,
            DetectDelimiter = true,
            TrimOptions = TrimOptions.Trim
        };

        var headers = new List<string>();
        var rows = new List<string[]>();
        bool truncated = false;

        using var reader = new StreamReader(path);
        using var parser = new CsvParser(reader, config);

        if (!parser.Read())
            throw new InvalidDataException("The CSV file is empty.");

        var headerRecord = parser.Record ?? Array.Empty<string>();
        for (int i = 0; i < headerRecord.Length; i++)
        {
            var h = headerRecord[i];
            headers.Add(string.IsNullOrWhiteSpace(h) ? $"Column{i + 1}" : h.Trim());
        }

        while (parser.Read())
        {
            if (rows.Count >= maxRows) { truncated = true; break; }
            var record = parser.Record;
            if (record != null) rows.Add(record);
        }

        return (headers, rows, truncated);
    }
}