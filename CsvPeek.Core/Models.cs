namespace CsvPeek.Core;

public enum ColumnType
{
    Empty,
    Integer,
    Decimal,
    DateTime,
    Boolean,
    Text
}

public class ColumnProfile
{
    public int Index { get; set; }
    public string Name { get; set; } = string.Empty;
    public ColumnType InferredType { get; set; }
    public int TotalCount { get; set; }
    public int NullCount { get; set; }
    public int DistinctCount { get; set; }
    public double? Min { get; set; }
    public double? Max { get; set; }
    public double? Mean { get; set; }
    public double? StdDev { get; set; }
    public string SampleValue { get; set; } = string.Empty;

    public double NullPercentage =>
        TotalCount == 0 ? 0 : (double)NullCount / TotalCount * 100.0;
}

public class DatasetProfile
{
    public string FilePath { get; set; } = string.Empty;
    public string FileName => Path.GetFileName(FilePath);
    public long FileSizeBytes { get; set; }
    public int RowCount { get; set; }
    public bool Truncated { get; set; }
    public DateTime ProfiledAtUtc { get; set; }
    public TimeSpan ProfilingDuration { get; set; }
    public List<ColumnProfile> Columns { get; } = new();
    public int ColumnCount => Columns.Count;

    public double FileSizeKb => FileSizeBytes / 1024.0;
}