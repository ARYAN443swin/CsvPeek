using System.Diagnostics;
using System.Globalization;

namespace CsvPeek.Core;

public class ColumnProfiler
{
    private const int TypeSampleSize = 1000;

    public DatasetProfile Profile(string path)
    {
        var stopwatch = Stopwatch.StartNew();

        var (headers, rows, truncated) = new CsvLoader().Load(path);

        var profile = new DatasetProfile
        {
            FilePath = path,
            FileSizeBytes = new FileInfo(path).Length,
            RowCount = rows.Count,
            Truncated = truncated,
            ProfiledAtUtc = DateTime.UtcNow
        };

        for (int i = 0; i < headers.Count; i++)
            profile.Columns.Add(ProfileColumn(headers[i], i, rows));

        stopwatch.Stop();
        profile.ProfilingDuration = stopwatch.Elapsed;
        return profile;
    }

    private ColumnProfile ProfileColumn(string name, int index, List<string[]> rows)
    {
        var values = new List<string>(rows.Count);
        int nullCount = 0;

        foreach (var row in rows)
        {
            var raw = index < row.Length ? row[index] : null;
            if (string.IsNullOrWhiteSpace(raw)) nullCount++;
            else values.Add(raw.Trim());
        }

        var column = new ColumnProfile
        {
            Index = index,
            Name = name,
            TotalCount = rows.Count,
            NullCount = nullCount,
            DistinctCount = values.Distinct(StringComparer.OrdinalIgnoreCase).Count(),
            SampleValue = values.Count > 0 ? values[0] : string.Empty,
            InferredType = InferType(values)
        };

        if (column.InferredType is ColumnType.Integer or ColumnType.Decimal)
            ComputeNumericStats(column, values);

        return column;
    }

    private static void ComputeNumericStats(ColumnProfile column, List<string> values)
    {
        var numbers = new List<double>(values.Count);
        foreach (var v in values)
        {
            if (double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out var d))
                numbers.Add(d);
        }

        if (numbers.Count == 0) return;

        column.Min = numbers.Min();
        column.Max = numbers.Max();
        column.Mean = numbers.Average();

        double mean = column.Mean.Value;
        double sumSq = 0;
        foreach (var n in numbers) sumSq += (n - mean) * (n - mean);
        column.StdDev = Math.Sqrt(sumSq / numbers.Count);
    }

    private static ColumnType InferType(List<string> values)
    {
        if (values.Count == 0) return ColumnType.Empty;

        var sample = values.Count > TypeSampleSize
            ? values.GetRange(0, TypeSampleSize)
            : values;

        if (sample.All(v => long.TryParse(v, NumberStyles.Integer,
                CultureInfo.InvariantCulture, out _)))
            return ColumnType.Integer;

        if (sample.All(v => double.TryParse(v, NumberStyles.Any,
                CultureInfo.InvariantCulture, out _)))
            return ColumnType.Decimal;

        if (sample.All(IsBooleanLike))
            return ColumnType.Boolean;

        if (sample.All(v => DateTime.TryParse(v, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out _)))
            return ColumnType.DateTime;

        return ColumnType.Text;
    }

    private static bool IsBooleanLike(string v)
    {
        if (bool.TryParse(v, out _)) return true;
        return v.Equals("yes", StringComparison.OrdinalIgnoreCase)
            || v.Equals("no",  StringComparison.OrdinalIgnoreCase)
            || v.Equals("y",   StringComparison.OrdinalIgnoreCase)
            || v.Equals("n",   StringComparison.OrdinalIgnoreCase);
    }
}