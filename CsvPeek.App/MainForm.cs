using System.Globalization;
using CsvPeek.Core;
using CsvPeek.Reporting;

namespace CsvPeek.App;

public class MainForm : Form
{
    private readonly DataGridView _grid = new();
    private readonly StatusStrip _status = new();
    private readonly ToolStripStatusLabel _statusLabel = new();
    private readonly Label _summary = new();
    private readonly Button _openButton = new();
    private readonly Button _exportMdButton = new();
    private readonly Button _exportTxtButton = new();

    private DatasetProfile? _profile;

    public MainForm()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        Text = "CsvPeek — CSV Dataset Profiler";
        Width = 1100;
        Height = 650;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(800, 450);

        var toolPanel = new Panel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(8) };

        _openButton.Text = "Open CSV…";
        _openButton.Width = 110;
        _openButton.Height = 30;
        _openButton.Left = 8;
        _openButton.Top = 8;
        _openButton.Click += OnOpenClicked;

        _exportMdButton.Text = "Export Markdown";
        _exportMdButton.Width = 140;
        _exportMdButton.Height = 30;
        _exportMdButton.Left = 126;
        _exportMdButton.Top = 8;
        _exportMdButton.Enabled = false;
        _exportMdButton.Click += (_, _) => Export(new MarkdownReporter().Generate(_profile!), "Markdown|*.md");

        _exportTxtButton.Text = "Export Text";
        _exportTxtButton.Width = 110;
        _exportTxtButton.Height = 30;
        _exportTxtButton.Left = 274;
        _exportTxtButton.Top = 8;
        _exportTxtButton.Enabled = false;
        _exportTxtButton.Click += (_, _) => Export(new TextReporter().Generate(_profile!), "Text|*.txt");

        toolPanel.Controls.AddRange(new Control[] { _openButton, _exportMdButton, _exportTxtButton });

        _summary.Dock = DockStyle.Top;
        _summary.Height = 44;
        _summary.Padding = new Padding(10, 6, 10, 6);
        _summary.Text = "No dataset loaded. Click \"Open CSV…\" to begin.";

        _grid.Dock = DockStyle.Fill;
        _grid.ReadOnly = true;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.RowHeadersVisible = false;

        _status.Items.Add(_statusLabel);
        _statusLabel.Text = "Ready";

        Controls.Add(_grid);
        Controls.Add(_summary);
        Controls.Add(toolPanel);
        Controls.Add(_status);
    }

    private void OnOpenClicked(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
            Title = "Select a CSV file to profile"
        };

        if (dialog.ShowDialog() != DialogResult.OK) return;

        try
        {
            Cursor = Cursors.WaitCursor;
            _statusLabel.Text = "Profiling…";
            Application.DoEvents();

            _profile = new ColumnProfiler().Profile(dialog.FileName);
            PopulateGrid(_profile);

            _exportMdButton.Enabled = true;
            _exportTxtButton.Enabled = true;
            _statusLabel.Text =
                $"Profiled in {_profile.ProfilingDuration.TotalMilliseconds:N0} ms";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could not profile file",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            _statusLabel.Text = "Failed";
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private void PopulateGrid(DatasetProfile profile)
    {
        var inv = CultureInfo.InvariantCulture;
        var table = new System.Data.DataTable();
        table.Columns.Add("#", typeof(int));
        table.Columns.Add("Column", typeof(string));
        table.Columns.Add("Type", typeof(string));
        table.Columns.Add("Nulls", typeof(string));
        table.Columns.Add("Distinct", typeof(string));
        table.Columns.Add("Min", typeof(string));
        table.Columns.Add("Max", typeof(string));
        table.Columns.Add("Mean", typeof(string));
        table.Columns.Add("Std Dev", typeof(string));
        table.Columns.Add("Sample", typeof(string));

        foreach (var c in profile.Columns)
        {
            table.Rows.Add(
                c.Index + 1,
                c.Name,
                c.InferredType.ToString(),
                $"{c.NullCount} ({c.NullPercentage.ToString("N1", inv)}%)",
                c.DistinctCount.ToString("N0", inv),
                c.Min?.ToString("N3", inv) ?? "—",
                c.Max?.ToString("N3", inv) ?? "—",
                c.Mean?.ToString("N3", inv) ?? "—",
                c.StdDev?.ToString("N3", inv) ?? "—",
                c.SampleValue);
        }

        _grid.DataSource = table;

        _summary.Text =
            $"{profile.FileName}  •  {profile.RowCount:N0} rows  •  " +
            $"{profile.ColumnCount} columns  •  {profile.FileSizeKb:N1} KB" +
            (profile.Truncated ? "  •  (row limit reached)" : "");
    }

    private void Export(string content, string filter)
    {
        using var dialog = new SaveFileDialog
        {
            Filter = filter,
            FileName = Path.GetFileNameWithoutExtension(_profile!.FileName) + "-profile"
        };
        if (dialog.ShowDialog() != DialogResult.OK) return;

        File.WriteAllText(dialog.FileName, content);
        _statusLabel.Text = $"Exported to {Path.GetFileName(dialog.FileName)}";
    }
}