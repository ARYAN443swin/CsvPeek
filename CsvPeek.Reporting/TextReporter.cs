using System.Globalization;
using System.Text;
using CsvPeek.Core;

namespace CsvPeek.Reporting;

public class TextReporter
{
    public string Generate(DatasetProfile profile)
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();

        sb.AppendLine("CSVPEEK DATASET PROFILE");
        sb.AppendLine(new string('=', 70));
        sb.AppendLine($"File    : {profile.FileName}");
        sb.AppendLine($"Rows    : {profile.RowCount.ToString("N0", inv)}");
        sb.AppendLine($"Columns : {profile.ColumnCount}");
        sb.AppendLine(new string('=', 70));
        sb.AppendLine();

        foreach (var c in profile.Columns)
        {
            sb.AppendLine($"[{c.Index + 1}] {c.Name}");
            sb.AppendLine($"    Type      : {c.InferredType}");
            sb.AppendLine($"    Nulls     : {c.NullCount} ({c.NullPercentage.ToString("N1", inv)}%)");
            sb.AppendLine($"    Distinct  : {c.DistinctCount}");
            if (c.Mean.HasValue)
            {
                sb.AppendLine($"    Min/Max   : {c.Min?.ToString("N3", inv)} / {c.Max?.ToString("N3", inv)}");
                sb.AppendLine($"    Mean/SD   : {c.Mean?.ToString("N3", inv)} / {c.StdDev?.ToString("N3", inv)}");
            }
            sb.AppendLine($"    Sample    : {c.SampleValue}");
            sb.AppendLine();
        }
        return sb.ToString();
    }
}