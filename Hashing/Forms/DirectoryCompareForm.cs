using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Hashing
{
    internal sealed class DirectoryCompareForm : Form
    {
        private readonly FluentTextBox _leftPathEditor;
        private readonly FluentTextBox _rightPathEditor;
        private readonly Control _leftPickerCard;
        private readonly Control _rightPickerCard;
        private readonly MoonSelect _algorithm;
        private readonly MoonCheck _useIgnore;
        private readonly ModernButton _compareButton;
        private readonly ModernButton _cancelButton;
        private readonly ModernButton _exportButton;
        private readonly FluentGrid _resultsGrid;
        private readonly FluentLabel _summary;
        private readonly FluentLabel _status;
        private readonly ProgressBar _progressBar;
        private CancellationTokenSource _cancellation;
        private DirectoryComparisonResult _lastResult;
        private bool _closeAfterCancellation;

        internal DirectoryCompareForm()
        {
            Text = ToolText.Get("directoryCompareTitle", "Compare directories");
            FormBorderStyle = FormBorderStyle.Sizable;
            ToolFormChrome.Configure(this, new Size(1080, 760), new Size(860, 620));
            MinimizeBox = true;
            MaximizeBox = true;

            Panel header = ToolFormChrome.CreateHeader(
                ToolText.Get("directoryCompareTitle", "Compare directories"),
                ToolText.Get("directoryCompareSubtitle", "Compare two folder trees by relative path, file size and content hash."));

            Panel bodyHost = ToolFormChrome.CreateBodyHost();
            TableLayoutPanel content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = Fluent.Background,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            TableLayoutPanel folders = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Fluent.Background,
                Margin = new Padding(0, 0, 0, 6)
            };
            folders.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            folders.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            _leftPathEditor = CreatePathEditor();
            _rightPathEditor = CreatePathEditor();
            _leftPickerCard = CreateDirectoryPickerCard(
                ToolText.Get("directoryCompareSource", "Source directory"), _leftPathEditor,
                ToolText.Get("directoryCompareBrowse", "Browse..."));
            _rightPickerCard = CreateDirectoryPickerCard(
                ToolText.Get("directoryCompareTarget", "Comparison directory"), _rightPathEditor,
                ToolText.Get("directoryCompareBrowse", "Browse..."));
            folders.Controls.Add(_leftPickerCard, 0, 0);
            folders.Controls.Add(_rightPickerCard, 1, 0);

            // Use a table rather than a FlowLayoutPanel so the ignore option gets
            // the remaining width instead of being clipped by the fixed controls.
            TableLayoutPanel options = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Padding = new Padding(2, 0, 0, 0),
                Margin = Padding.Empty,
                BackColor = Fluent.Background
            };
            options.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
            options.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            options.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            options.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 148));
            options.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Label algorithmLabel = new FluentLabel
            {
                Text = ToolText.Get("directoryCompareAlgorithm", "Hash algorithm"),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 0, 8, 0)
            };
            _algorithm = new MoonSelect
            {
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Height = Fluent.Scale(this, 36),
                Font = Fluent.Ui(9.5f),
                Margin = new Padding(0, 0, 16, 0)
            };
            foreach (string name in HashAlgorithmCatalog.AllNames)
                _algorithm.Items.Add(HashAlgorithmCatalog.GetDisplayName(name));
            _algorithm.SelectedItem = HashAlgorithmCatalog.GetDisplayName("SHA256");
            if (_algorithm.SelectedIndex < 0)
                _algorithm.SelectedIndex = 2;

            _useIgnore = new MoonCheck
            {
                AutoSize = false,
                Anchor = AnchorStyles.Left | AnchorStyles.Right,
                Height = Fluent.Scale(this, 36),
                Checked = true,
                Text = ToolText.Get("directoryCompareUseIgnore", "Apply .hashingignore rules"),
                Font = Fluent.Ui(9.5f),
                Margin = new Padding(2, 0, 12, 0),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _compareButton = ToolFormChrome.CreateButton(
                ToolText.Get("directoryCompareRun", "Compare"), Fluent.Glyphs.Sort,
                ButtonVariant.Primary, DialogResult.None, 132);
            _compareButton.Anchor = AnchorStyles.None;
            _compareButton.Margin = Padding.Empty;
            _compareButton.Click += CompareButton_Click;
            options.Controls.Add(algorithmLabel, 0, 0);
            options.Controls.Add(_algorithm, 1, 0);
            options.Controls.Add(_useIgnore, 2, 0);
            options.Controls.Add(_compareButton, 3, 0);

            TableLayoutPanel statusRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Fluent.Background,
                Margin = new Padding(0, 0, 0, 6)
            };
            statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
            _summary = new FluentLabel
            {
                Dock = DockStyle.Fill,
                Text = ToolText.Get("directoryCompareReady", "Choose two directories to compare."),
                Tag = "secondary",
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };
            _status = new FluentLabel
            {
                Dock = DockStyle.Fill,
                Text = string.Empty,
                Tag = "secondary",
                TextAlign = ContentAlignment.MiddleRight,
                AutoEllipsis = true
            };
            statusRow.Controls.Add(_summary, 0, 0);
            statusRow.Controls.Add(_status, 1, 0);

            _resultsGrid = ToolFormChrome.CreateGrid();
            _resultsGrid.Dock = DockStyle.Fill;
            _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Status", HeaderText = ToolText.Get("directoryCompareStatus", "Status"), Width = 112,
                SortMode = DataGridViewColumnSortMode.Automatic
            });
            _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Path", HeaderText = ToolText.Get("directoryComparePath", "Relative path"),
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 180
            });
            _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "LeftSize", HeaderText = ToolText.Get("directoryCompareSourceSize", "Source size"), Width = 120
            });
            _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "RightSize", HeaderText = ToolText.Get("directoryCompareTargetSize", "Comparison size"), Width = 140
            });
            _resultsGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Details", HeaderText = ToolText.Get("directoryCompareResult", "Result"), Width = 170
            });
            _resultsGrid.CellFormatting += ResultsGrid_CellFormatting;
            _resultsGrid.CellDoubleClick += ResultsGrid_CellDoubleClick;

            Card resultsCard = ToolFormChrome.CreateCard();
            resultsCard.Padding = new Padding(8);
            resultsCard.Controls.Add(_resultsGrid);

            content.Controls.Add(folders, 0, 0);
            content.Controls.Add(options, 0, 1);
            content.Controls.Add(statusRow, 0, 2);
            content.Controls.Add(resultsCard, 0, 3);
            bodyHost.Controls.Add(content);

            _progressBar = new ProgressBar
            {
                Dock = DockStyle.Bottom,
                Height = 4,
                Style = ProgressBarStyle.Blocks,
                Visible = false
            };
            _cancelButton = ToolFormChrome.CreateButton(
                ToolText.Get("btnCancelHashing", "Cancel"), Fluent.Glyphs.Cancel,
                ButtonVariant.Subtle, DialogResult.None, 112);
            _cancelButton.Visible = false;
            _cancelButton.Click += delegate
            {
                if (_cancellation != null)
                    _cancellation.Cancel();
            };
            _exportButton = ToolFormChrome.CreateButton(
                ToolText.Get("directoryCompareExport", "Export report"), Fluent.Glyphs.Download,
                ButtonVariant.Secondary, DialogResult.None, 142);
            _exportButton.Enabled = false;
            _exportButton.Click += ExportButton_Click;
            ModernButton closeButton = ToolFormChrome.CreateButton(
                ToolText.Get("btnClose", "Close"), string.Empty,
                ButtonVariant.Subtle, DialogResult.Cancel, 100);
            FooterPanel footer = ToolFormChrome.CreateFooter(closeButton, _exportButton, _cancelButton);
            Controls.Add(bodyHost);
            Controls.Add(_progressBar);
            Controls.Add(footer);
            Controls.Add(header);

            FormClosing += DirectoryCompareForm_FormClosing;
            Options.ApplyTheme(this);
        }

        private static FluentTextBox CreatePathEditor()
        {
            return new FluentTextBox
            {
                ReadOnly = true,
                Font = Fluent.Ui(9.5f),
                BorderStyle = BorderStyle.None,
                BackColor = Fluent.Control,
                ForeColor = Fluent.Text,
                Dock = DockStyle.Fill
            };
        }

        private Control CreateDirectoryPickerCard(string title, FluentTextBox editor, string browseText)
        {
            Card card = ToolFormChrome.CreateCard();
            card.Margin = new Padding(0, 0, 6, 0);
            card.Padding = new Padding(12, 10, 12, 10);
            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                BackColor = Fluent.Surface,
                Margin = Padding.Empty
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            Label label = new FluentLabel
            {
                Text = title,
                Dock = DockStyle.Fill,
                Font = Fluent.UiSemibold(9f),
                Tag = "secondary",
                TextAlign = ContentAlignment.MiddleLeft
            };
            InputBox input = ToolFormChrome.CreateTextInput(editor);
            input.Dock = DockStyle.None;
            input.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            input.Height = Fluent.Scale(this, 40);
            input.Margin = new Padding(0, 0, 8, 0);
            ModernButton browse = ToolFormChrome.CreateButton(browseText, Fluent.Glyphs.Edit,
                ButtonVariant.Secondary, DialogResult.None, 128);
            browse.Anchor = AnchorStyles.None;
            browse.Margin = Padding.Empty;
            browse.Click += delegate { BrowseDirectory(editor); };
            layout.Controls.Add(label, 0, 0);
            layout.Controls.Add(input, 0, 1);
            layout.Controls.Add(browse, 1, 1);
            card.Controls.Add(layout);
            return card;
        }

        private void BrowseDirectory(FluentTextBox editor)
        {
            try
            {
                string selectedPath = NativeFolderPicker.Show(
                    this,
                    ToolText.Get("directoryCompareChooseFolder", "Select a directory"),
                    editor.Text,
                    ToolText.Get("selectFolderAction", "Select Folder"));

                if (!string.IsNullOrWhiteSpace(selectedPath))
                    editor.Text = selectedPath;
            }
            catch (Exception ex)
            {
                FluentMessageBox.Show(this, ex.Message, Text,
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void CompareButton_Click(object sender, EventArgs e)
        {
            if (!Directory.Exists(_leftPathEditor.Text) || !Directory.Exists(_rightPathEditor.Text))
            {
                FluentMessageBox.Show(this,
                    ToolText.Get("directoryCompareSelectBoth", "Select two existing directories before comparing."),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_cancellation != null)
                return;

            _cancellation = new CancellationTokenSource();
            CancellationToken token = _cancellation.Token;
            SetRunning(true);
            _resultsGrid.Rows.Clear();
            _lastResult = null;
            _exportButton.Enabled = false;
            _summary.Text = ToolText.Get("directoryCompareWorking", "Preparing directory comparison...");
            _status.Text = string.Empty;

            try
            {
                string left = _leftPathEditor.Text;
                string right = _rightPathEditor.Text;
                string selectedAlgorithm = Convert.ToString(_algorithm.SelectedItem);
                string algorithm = HashAlgorithmCatalog.AllNames.FirstOrDefault(name =>
                    string.Equals(HashAlgorithmCatalog.GetDisplayName(name), selectedAlgorithm, StringComparison.Ordinal));
                if (string.IsNullOrEmpty(algorithm))
                    throw new InvalidOperationException("Select a valid hash algorithm.");

                IProgress<DirectoryComparisonProgress> progress = new Progress<DirectoryComparisonProgress>(value =>
                {
                    if (IsDisposed || Disposing)
                        return;

                    _status.Text = value.Message;
                    if (value.Total > 0)
                    {
                        _progressBar.Style = ProgressBarStyle.Continuous;
                        _progressBar.Maximum = Math.Max(1, value.Total);
                        _progressBar.Value = Math.Min(value.Current, _progressBar.Maximum);
                    }
                    else
                    {
                        _progressBar.Style = ProgressBarStyle.Marquee;
                    }
                });

                DirectoryComparisonResult result = await Task.Run(
                    () => DirectoryComparisonService.Compare(left, right, algorithm, _useIgnore.Checked, token, progress), token);
                token.ThrowIfCancellationRequested();
                _lastResult = result;
                DisplayResult(result);
            }
            catch (OperationCanceledException)
            {
                _summary.Text = ToolText.Get("directoryCompareCancelled", "Comparison cancelled.");
            }
            catch (Exception ex)
            {
                FluentMessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                _summary.Text = ToolText.Get("directoryCompareFailed", "Comparison failed.");
            }
            finally
            {
                if (_cancellation != null)
                {
                    _cancellation.Dispose();
                    _cancellation = null;
                }
                SetRunning(false);
                if (_closeAfterCancellation && !IsDisposed)
                {
                    _closeAfterCancellation = false;
                    BeginInvoke((MethodInvoker)Close);
                }
            }
        }

        private void DirectoryCompareForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_cancellation == null)
                return;

            e.Cancel = true;
            _closeAfterCancellation = true;
            _cancellation.Cancel();
        }

        private void DisplayResult(DirectoryComparisonResult result)
        {
            _resultsGrid.SuspendLayout();
            try
            {
                _resultsGrid.Rows.Clear();
                foreach (DirectoryComparisonItem item in result.Items)
                {
                    string status = GetStatusText(item.Status);
                    int rowIndex = _resultsGrid.Rows.Add(
                        status,
                        item.RelativePath,
                        FormatSize(item.LeftLength),
                        FormatSize(item.RightLength),
                        item.Details);
                    _resultsGrid.Rows[rowIndex].Tag = item;
                }
            }
            finally
            {
                _resultsGrid.ResumeLayout();
            }

            _summary.Text = string.Format(CultureInfo.CurrentCulture,
                ToolText.Get("directoryCompareSummary", "{0} identical   ·   {1} modified   ·   {2} source only   ·   {3} comparison only   ·   {4} errors"),
                result.Count(DirectoryEntryStatus.Identical),
                result.Count(DirectoryEntryStatus.Modified),
                result.Count(DirectoryEntryStatus.LeftOnly),
                result.Count(DirectoryEntryStatus.RightOnly),
                result.Count(DirectoryEntryStatus.Error) + result.ScanErrorCount);
            if (result.IgnoredLeft + result.IgnoredRight > 0)
                _summary.Text += string.Format(CultureInfo.CurrentCulture,
                    ToolText.Get("directoryCompareIgnoredSuffix", "   ·   {0} ignored"),
                    result.IgnoredLeft + result.IgnoredRight);
            if (result.SkippedReparseDirectories > 0)
                _summary.Text += string.Format(CultureInfo.CurrentCulture,
                    ToolText.Get("directoryCompareReparseSuffix", "   ·   {0} linked folders skipped"),
                    result.SkippedReparseDirectories);
            _status.Text = string.Format(CultureInfo.CurrentCulture,
                ToolText.Get("directoryCompareFilesScanned", "{0} / {1} files"), result.ScannedLeft, result.ScannedRight) +
                "   ·   " + HashAlgorithmCatalog.GetDisplayName(result.Algorithm);
            _exportButton.Enabled = result.Items.Count > 0 || result.Errors.Count > 0 || result.ScanErrorCount > 0;

            if (result.Errors.Count > 0)
            {
                string details = string.Join(Environment.NewLine, result.Errors.Take(10));
                int additionalErrors = Math.Max(0, result.ScanErrorCount - result.Errors.Count);
                int omittedErrors = Math.Max(0, result.Errors.Count - 10) + additionalErrors;
                if (omittedErrors > 0)
                    details += Environment.NewLine + string.Format(
                        ToolText.Get("directoryCompareMoreErrors", "And {0} additional scan errors were not shown."), omittedErrors);
                FluentMessageBox.Show(this, details, ToolText.Get("directoryCompareScanErrors", "Directory comparison warnings"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SetRunning(bool running)
        {
            _leftPathEditor.Enabled = !running;
            _rightPathEditor.Enabled = !running;
            _leftPickerCard.Enabled = !running;
            _rightPickerCard.Enabled = !running;
            _algorithm.Enabled = !running;
            _useIgnore.Enabled = !running;
            _compareButton.Enabled = !running;
            _cancelButton.Visible = running;
            _progressBar.Visible = running;
            _exportButton.Enabled = !running && _lastResult != null &&
                (_lastResult.Items.Count > 0 || _lastResult.Errors.Count > 0 || _lastResult.ScanErrorCount > 0);
            UseWaitCursor = running;
        }

        private void ResultsGrid_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _resultsGrid.Rows.Count || e.ColumnIndex != 0)
                return;

            DirectoryComparisonItem item = _resultsGrid.Rows[e.RowIndex].Tag as DirectoryComparisonItem;
            if (item == null)
                return;

            switch (item.Status)
            {
                case DirectoryEntryStatus.Identical: e.CellStyle.ForeColor = Fluent.Success; break;
                case DirectoryEntryStatus.Modified: e.CellStyle.ForeColor = Fluent.Warning; break;
                case DirectoryEntryStatus.Error: e.CellStyle.ForeColor = Fluent.Danger; break;
                default: e.CellStyle.ForeColor = Fluent.TextSecondary; break;
            }
            e.CellStyle.Font = Fluent.UiSemibold(9f);
        }

        private void ResultsGrid_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= _resultsGrid.Rows.Count)
                return;
            DirectoryComparisonItem item = _resultsGrid.Rows[e.RowIndex].Tag as DirectoryComparisonItem;
            if (item == null)
                return;
            string path = File.Exists(item.LeftPath) ? item.LeftPath : item.RightPath;
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", "/select, \"" + path + "\"")
                    {
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    FluentMessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void ExportButton_Click(object sender, EventArgs e)
        {
            if (_lastResult == null ||
                (_lastResult.Items.Count == 0 && _lastResult.Errors.Count == 0 && _lastResult.ScanErrorCount == 0))
                return;

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = ToolText.Get("directoryCompareExportTitle", "Export directory comparison");
                dialog.Filter = "CSV report (*.csv)|*.csv";
                dialog.DefaultExt = "csv";
                dialog.AddExtension = true;
                dialog.OverwritePrompt = true;
                dialog.FileName = "directory-comparison.csv";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    using (StreamWriter writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
                    {
                        writer.WriteLine("Algorithm,Status,Relative Path,Source Size,Comparison Size,Source Hash,Comparison Hash,Result,Source File,Comparison File");
                        foreach (DirectoryComparisonItem item in _lastResult.Items)
                        {
                            string[] values =
                            {
                                HashAlgorithmCatalog.GetDisplayName(_lastResult.Algorithm), GetStatusText(item.Status), item.RelativePath,
                                item.LeftLength.HasValue ? item.LeftLength.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
                                item.RightLength.HasValue ? item.RightLength.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
                                item.SourceHash, item.ComparisonHash, item.Details, item.LeftPath, item.RightPath
                            };
                            writer.WriteLine(string.Join(",", values.Select(EscapeCsv)));
                        }
                        foreach (string error in _lastResult.Errors)
                        {
                            string[] values = { HashAlgorithmCatalog.GetDisplayName(_lastResult.Algorithm),
                                GetStatusText(DirectoryEntryStatus.Error), string.Empty,
                                string.Empty, string.Empty, string.Empty, string.Empty, error, string.Empty, string.Empty };
                            writer.WriteLine(string.Join(",", values.Select(EscapeCsv)));
                        }
                        int omittedErrors = Math.Max(0, _lastResult.ScanErrorCount - _lastResult.Errors.Count);
                        if (omittedErrors > 0)
                        {
                            string[] values = { HashAlgorithmCatalog.GetDisplayName(_lastResult.Algorithm),
                                GetStatusText(DirectoryEntryStatus.Error), string.Empty,
                                string.Empty, string.Empty, string.Empty, string.Empty,
                                string.Format(CultureInfo.InvariantCulture, "{0} additional scan errors not listed", omittedErrors),
                                string.Empty, string.Empty };
                            writer.WriteLine(string.Join(",", values.Select(EscapeCsv)));
                        }
                    }
                }
                catch (Exception ex)
                {
                    FluentMessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private static string GetStatusText(DirectoryEntryStatus status)
        {
            switch (status)
            {
                case DirectoryEntryStatus.Identical: return ToolText.Get("directoryCompareIdentical", "Identical");
                case DirectoryEntryStatus.Modified: return ToolText.Get("directoryCompareModified", "Modified");
                case DirectoryEntryStatus.LeftOnly: return ToolText.Get("directoryCompareSourceOnly", "Source only");
                case DirectoryEntryStatus.RightOnly: return ToolText.Get("directoryCompareTargetOnly", "Comparison only");
                case DirectoryEntryStatus.Error: return ToolText.Get("directoryCompareError", "Error");
                default: return status.ToString();
            }
        }

        private static string FormatSize(long? size)
        {
            return size.HasValue ? ByteSize.FromBytes(size.Value).ToString() : "—";
        }

        private static string EscapeCsv(string value)
        {
            value = value ?? string.Empty;
            if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0)
                return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
