using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Windows.Forms;

namespace Hashing
{
    internal static class ToolText
    {
        internal static string Get(string key, string fallback)
        {
            if (Options.TranslationList == null || Options.TranslationList[key] == null)
                return fallback;
            return Convert.ToString(Options.TranslationList[key]);
        }
    }

    internal static class ToolFormChrome
    {
        internal static Panel CreateHeader(string title, string subtitle)
        {
            TableLayoutPanel header = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 76,
                Padding = new Padding(20, 12, 20, 8),
                BackColor = Fluent.Background,
                ColumnCount = 1,
                RowCount = 2
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            header.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Label heading = new Label
            {
                Dock = DockStyle.Fill,
                Text = title,
                Font = Fluent.UiSemibold(12f),
                ForeColor = Fluent.Text,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty,
                AutoEllipsis = true
            };
            Label description = new Label
            {
                Dock = DockStyle.Fill,
                Text = subtitle ?? string.Empty,
                Font = Fluent.Ui(9f),
                ForeColor = Fluent.TextSecondary,
                Tag = "secondary",
                TextAlign = ContentAlignment.TopLeft,
                AutoEllipsis = true,
                Margin = Padding.Empty
            };

            header.Controls.Add(heading, 0, 0);
            header.Controls.Add(description, 0, 1);
            return header;
        }

        internal static Panel CreateBodyHost()
        {
            return new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18, 4, 18, 14),
                BackColor = Fluent.Background
            };
        }

        internal static Card CreateCard()
        {
            return new Card
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16),
                Radius = 9,
                BackColor = Fluent.Surface,
                BorderColor = Fluent.Border
            };
        }

        internal static FooterPanel CreateFooter(params ModernButton[] buttons)
        {
            FooterPanel footer = new FooterPanel
            {
                Dock = DockStyle.Bottom,
                Height = 64,
                Padding = new Padding(18, 10, 18, 10),
                BackColor = Fluent.Surface
            };

            FlowLayoutPanel actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Fluent.Surface,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };

            foreach (ModernButton button in buttons ?? new ModernButton[0])
            {
                if (button == null)
                    continue;

                button.Anchor = AnchorStyles.None;
                button.Margin = new Padding(8, 0, 0, 0);
                actions.Controls.Add(button);
            }

            footer.Controls.Add(actions);
            return footer;
        }

        internal static ModernButton CreateButton(string text, string glyph, ButtonVariant variant, DialogResult result, int width)
        {
            return new ModernButton
            {
                Text = text,
                Glyph = glyph,
                Variant = variant,
                DialogResult = result,
                Size = new Size(width, 38),
                Margin = new Padding(8, 0, 0, 0),
                Font = Fluent.UiSemibold(9f),
                Anchor = AnchorStyles.None,
                TextAlign = ContentAlignment.MiddleCenter
            };
        }

        internal static InputBox CreateTextInput(FluentTextBox editor, bool multiline = false)
        {
            if (editor == null)
                throw new ArgumentNullException(nameof(editor));

            editor.BorderStyle = BorderStyle.None;
            editor.BackColor = Fluent.Control;
            editor.ForeColor = Fluent.Text;
            editor.Font = editor.Font ?? Fluent.Ui(9.5f);
            editor.Multiline = multiline || editor.Multiline;

            InputBox input = new InputBox
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 5, 0, 5),
                FillColor = Fluent.Control,
                Radius = 6
            };
            input.SetEditor(editor);
            return input;
        }

        internal static FluentGrid CreateGrid()
        {
            return new FluentGrid
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.None,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeight = 40,
                RowTemplate = { Height = 36 },
                BackgroundColor = Fluent.Surface,
                DefaultCellStyle =
                {
                    Font = Fluent.Ui(9f),
                    Padding = new Padding(10, 4, 10, 4),
                    WrapMode = DataGridViewTriState.False,
                    SelectionBackColor = Fluent.SelectionColor,
                    SelectionForeColor = Fluent.Text
                },
                ColumnHeadersDefaultCellStyle =
                {
                    Font = Fluent.UiSemibold(9f),
                    Padding = new Padding(10, 5, 10, 5),
                    WrapMode = DataGridViewTriState.False,
                    BackColor = Fluent.Surface,
                    ForeColor = Fluent.TextSecondary,
                    SelectionBackColor = Fluent.Surface,
                    SelectionForeColor = Fluent.TextSecondary
                }
            };
        }

        internal static void Configure(Form form, Size size, Size minimumSize)
        {
            // Keep the shared tool dialogs consistent with the DPI-aware main UI.
            // This must be configured before their child controls are added.
            form.AutoScaleDimensions = new SizeF(96F, 96F);
            form.AutoScaleMode = AutoScaleMode.Dpi;
            form.StartPosition = FormStartPosition.CenterParent;
            form.Size = size;
            form.MinimumSize = minimumSize;
            form.ShowInTaskbar = false;
            form.ShowIcon = false;
            form.MinimizeBox = false;
            form.MaximizeBox = false;
            form.Font = Fluent.Ui(9.5f);
            form.BackColor = Fluent.Background;
            form.ForeColor = Fluent.Text;
        }
    }

    internal sealed class OperationProgressForm : Form, IProgress<OperationProgress>
    {
        private readonly Label _message;
        private readonly ProgressBar _progress;
        private readonly ModernButton _cancel;
        private readonly System.Threading.CancellationTokenSource _cancellation = new System.Threading.CancellationTokenSource();
        private bool _completed;

        internal OperationProgressForm(string title)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;
            ToolFormChrome.Configure(this, new Size(560, 290), new Size(560, 290));

            _message = new Label
            {
                Dock = DockStyle.Top,
                Height = 38,
                Text = ToolText.Get("operationInProgress", "Working..."),
                Tag = "secondary",
                TextAlign = ContentAlignment.MiddleLeft
            };
            _progress = new ProgressBar
            {
                Dock = DockStyle.Top,
                Height = 16,
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 24,
                Margin = new Padding(0, 8, 0, 0)
            };

            TableLayoutPanel progressLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 78,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Fluent.Surface,
                Margin = Padding.Empty
            };
            progressLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            progressLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            progressLayout.Controls.Add(_message, 0, 0);
            progressLayout.Controls.Add(_progress, 0, 1);
            Card body = ToolFormChrome.CreateCard();
            body.Controls.Add(progressLayout);
            _cancel = ToolFormChrome.CreateButton(
                ToolText.Get("btnCancelHashing", "Cancel"), Fluent.Glyphs.Cancel,
                ButtonVariant.Secondary, DialogResult.None, 112);
            _cancel.Click += Cancel_Click;

            Controls.Add(body);
            Controls.Add(ToolFormChrome.CreateFooter(_cancel));
            Controls.Add(ToolFormChrome.CreateHeader(title, string.Empty));
            CancelButton = _cancel;
            Options.ApplyTheme(this);
        }

        internal System.Threading.CancellationToken Token { get { return _cancellation.Token; } }

        public void Report(OperationProgress value)
        {
            if (IsDisposed || value == null)
                return;

            if (InvokeRequired)
            {
                try { BeginInvoke((MethodInvoker)delegate { Report(value); }); }
                catch (InvalidOperationException) { }
                return;
            }

            _message.Text = string.IsNullOrWhiteSpace(value.Message)
                ? ToolText.Get("operationInProgress", "Working...")
                : value.Message;

            if (value.Total > 0)
            {
                _progress.Style = ProgressBarStyle.Continuous;
                _progress.Minimum = 0;
                _progress.Maximum = Math.Max(1, value.Total);
                _progress.Value = Math.Min(_progress.Maximum, Math.Max(0, value.Current));
            }
            else
            {
                _progress.Style = ProgressBarStyle.Marquee;
            }
        }

        internal void Complete()
        {
            if (IsDisposed)
                return;

            _completed = true;
            DialogResult = _cancellation.IsCancellationRequested ? DialogResult.Cancel : DialogResult.OK;
            Close();
        }

        private void Cancel_Click(object sender, EventArgs e)
        {
            if (_completed || _cancellation.IsCancellationRequested)
                return;

            _cancellation.Cancel();
            _cancel.Enabled = false;
            _message.Text = ToolText.Get("operationCancelling", "Cancelling...");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_completed && !_cancellation.IsCancellationRequested)
            {
                e.Cancel = true;
                _cancellation.Cancel();
                _cancel.Enabled = false;
                _message.Text = ToolText.Get("operationCancelling", "Cancelling...");
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _cancellation.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class ManifestVerificationResultsForm : Form
    {
        private readonly FluentGrid _grid;
        private readonly Label _summary;
        private readonly FluentTextBox _warnings;
        private readonly List<ChecksumVerificationResult> _results;

        internal ManifestVerificationResultsForm(IList<ChecksumVerificationResult> results, IList<string> warnings)
        {
            _results = results == null ? new List<ChecksumVerificationResult>() : results.ToList();
            Text = ToolText.Get("manifestResultsTitle", "Checksum verification results");
            ToolFormChrome.Configure(this, new Size(1120, 680), new Size(850, 500));

            _summary = new Label
            {
                Dock = DockStyle.Top,
                Height = 42,
                Padding = new Padding(4, 0, 4, 0),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = Fluent.UiSemibold(10f)
            };

            _grid = ToolFormChrome.CreateGrid();
            AddColumn("status", ToolText.Get("manifestStatus", "Status"), 110);
            AddColumn("algorithm", ToolText.Get("manifestAlgorithm", "Algorithm"), 120);
            AddColumn("file", ToolText.Get("manifestFile", "File"), 320, true);
            AddColumn("expected", ToolText.Get("manifestExpected", "Expected"), 240);
            AddColumn("actual", ToolText.Get("manifestActual", "Actual"), 240, true);

            _warnings = new FluentTextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = Fluent.Ui(8.5f),
                ForeColor = Fluent.TextSecondary,
                Text = warnings == null ? string.Empty : string.Join(Environment.NewLine, warnings)
            };
            InputBox warningsInput = ToolFormChrome.CreateTextInput(_warnings, true);
            warningsInput.Margin = new Padding(4);

            TableLayoutPanel content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Fluent.Surface,
                Padding = Padding.Empty
            };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, warnings != null && warnings.Count > 0 ? 82 : 0));
            _summary.Dock = DockStyle.Fill;
            _summary.Padding = new Padding(8, 0, 8, 0);
            _grid.Dock = DockStyle.Fill;
            warningsInput.Dock = DockStyle.Fill;
            content.Controls.Add(_summary, 0, 0);
            content.Controls.Add(_grid, 0, 1);
            content.Controls.Add(warningsInput, 0, 2);

            Card card = ToolFormChrome.CreateCard();
            card.Controls.Add(content);
            Panel body = ToolFormChrome.CreateBodyHost();
            body.Controls.Add(card);

            ModernButton close = ToolFormChrome.CreateButton(
                ToolText.Get("button7", "OK"), Fluent.Glyphs.Checkmark,
                ButtonVariant.Primary, DialogResult.OK, 112);
            Controls.Add(body);
            Controls.Add(ToolFormChrome.CreateFooter(close));
            Controls.Add(ToolFormChrome.CreateHeader(Text,
                ToolText.Get("manifestResultsSubtitle", "Review which files match the expected checksums.")));
            AcceptButton = close;

            foreach (ChecksumVerificationResult result in _results)
            {
                int row = _grid.Rows.Add(
                    GetStatusText(result.Status),
                    result.Algorithm,
                    result.FilePath,
                    result.ExpectedHash,
                    result.ActualHash ?? result.Error);
                DataGridViewRow gridRow = _grid.Rows[row];
                gridRow.Tag = result;
                gridRow.Cells[0].Style.ForeColor = GetStatusColor(result.Status);
                gridRow.Cells[0].Style.Font = Fluent.UiSemibold(9f);
            }

            int passed = _results.Count(item => item.Status == ChecksumVerificationStatus.Passed);
            int failed = _results.Count(item => item.Status == ChecksumVerificationStatus.Failed);
            int missing = _results.Count(item => item.Status == ChecksumVerificationStatus.Missing);
            int errors = _results.Count(item => item.Status == ChecksumVerificationStatus.Error);
            _summary.Text = string.Format(
                "{0}: {1}    {2}: {3}    {4}: {5}    {6}: {7}",
                ToolText.Get("manifestPassed", "Passed"), passed,
                ToolText.Get("manifestFailed", "Failed"), failed,
                ToolText.Get("manifestMissing", "Missing"), missing,
                ToolText.Get("manifestErrors", "Errors"), errors);

            Options.ApplyTheme(this);
            if (_grid.Rows.Count > 0)
                _grid.Rows[0].Selected = true;
        }

        private void AddColumn(string name, string header, int width, bool fill = false)
        {
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = width,
                AutoSizeMode = fill ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.None,
                SortMode = DataGridViewColumnSortMode.Automatic
            });
        }

        private string GetStatusText(ChecksumVerificationStatus status)
        {
            switch (status)
            {
                case ChecksumVerificationStatus.Passed: return ToolText.Get("manifestPassed", "Passed");
                case ChecksumVerificationStatus.Failed: return ToolText.Get("manifestFailed", "Failed");
                case ChecksumVerificationStatus.Missing: return ToolText.Get("manifestMissing", "Missing");
                default: return ToolText.Get("manifestError", "Error");
            }
        }

        private Color GetStatusColor(ChecksumVerificationStatus status)
        {
            switch (status)
            {
                case ChecksumVerificationStatus.Passed: return Fluent.Success;
                case ChecksumVerificationStatus.Failed: return Fluent.Danger;
                case ChecksumVerificationStatus.Missing: return Fluent.Warning;
                default: return Fluent.TextSecondary;
            }
        }
    }

    internal sealed class AuthenticodeResultsForm : Form
    {
        private readonly FluentGrid _grid;
        private readonly FluentTextBox _details;

        internal AuthenticodeResultsForm(IList<AuthenticodeInspectionResult> results)
        {
            Text = ToolText.Get("authenticodeResultsTitle", "Authenticode inspection");
            ToolFormChrome.Configure(this, new Size(1080, 680), new Size(820, 500));

            _grid = ToolFormChrome.CreateGrid();
            AddColumn("status", ToolText.Get("authenticodeStatus", "Status"), 210);
            AddColumn("file", ToolText.Get("manifestFile", "File"), 420, true);
            AddColumn("publisher", ToolText.Get("authenticodePublisher", "Signer"), 280);

            _details = new FluentTextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = Fluent.Mono(9f),
                ForeColor = Fluent.Text
            };
            InputBox detailsInput = ToolFormChrome.CreateTextInput(_details, true);
            detailsInput.Margin = new Padding(8);

            TableLayoutPanel content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Fluent.Surface,
                Padding = new Padding(2)
            };
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
            content.Controls.Add(_grid, 0, 0);
            content.Controls.Add(detailsInput, 0, 1);
            _grid.SelectionChanged += Grid_SelectionChanged;

            Card card = ToolFormChrome.CreateCard();
            card.Controls.Add(content);
            Panel body = ToolFormChrome.CreateBodyHost();
            body.Controls.Add(card);

            ModernButton close = ToolFormChrome.CreateButton(
                ToolText.Get("button7", "OK"), Fluent.Glyphs.Checkmark,
                ButtonVariant.Primary, DialogResult.OK, 112);
            Controls.Add(body);
            Controls.Add(ToolFormChrome.CreateFooter(close));
            Controls.Add(ToolFormChrome.CreateHeader(Text,
                ToolText.Get("authenticodeResultsSubtitle", "Review signature trust and verified signer details.")));
            AcceptButton = close;

            foreach (AuthenticodeInspectionResult result in results ?? new List<AuthenticodeInspectionResult>())
            {
                int row = _grid.Rows.Add(result.GetStatusText(), result.FilePath, result.Publisher);
                _grid.Rows[row].Tag = result;
                _grid.Rows[row].Cells[0].Style.ForeColor = result.Trusted ? Fluent.Success : Fluent.Danger;
                _grid.Rows[row].Cells[0].Style.Font = Fluent.UiSemibold(9f);
            }

            Options.ApplyTheme(this);
            if (_grid.Rows.Count > 0)
                _grid.Rows[0].Selected = true;
        }

        private void AddColumn(string name, string header, int width, bool fill = false)
        {
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = name,
                HeaderText = header,
                Width = width,
                AutoSizeMode = fill ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.None,
                SortMode = DataGridViewColumnSortMode.Automatic
            });
        }

        private void Grid_SelectionChanged(object sender, EventArgs e)
        {
            if (_grid.SelectedRows.Count == 0)
                return;
            AuthenticodeInspectionResult result = _grid.SelectedRows[0].Tag as AuthenticodeInspectionResult;
            if (result != null)
                _details.Text = result.GetDetails();
        }
    }

    internal sealed class CertificateInspectionResultsForm : Form
    {
        private readonly MoonTree _chainTree;
        private readonly FluentTextBox _details;
        private readonly ModernButton _copyFingerprintButton;
        private readonly ModernButton _copyAllDetailsButton;
        private readonly ModernButton _exportCertificateButton;
        private readonly ModernButton _exportChainButton;
        private readonly IList<CertificateInspectionResult> _results;
        private readonly Label _healthValidityValue;
        private readonly Label _healthTrustValue;
        private readonly Label _healthRevocationValue;
        private readonly Label _healthDiagnosticsValue;
        private readonly Label _timelineRemainingLabel;
        private readonly Label _timelineFromLabel;
        private readonly Label _timelineToLabel;
        private readonly Panel _timelineTrack;
        private readonly Panel _timelineFill;
        private CertificateInspectionResult _selectedCertificateResult;
        private CertificateInspectionResult _selectedChainResult;
        private double _timelineProgress;
        private Color _timelineColor = Fluent.Success;

        internal CertificateInspectionResultsForm(IList<CertificateInspectionResult> results)
        {
            _results = results ?? new List<CertificateInspectionResult>();
            Text = ToolText.Get("certificateInspectorTitle", "Certificate inspector");
            ToolFormChrome.Configure(this, new Size(1160, 760), new Size(940, 640));
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;

            _chainTree = new MoonTree
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.None,
                BackColor = Fluent.Surface,
                ForeColor = Fluent.Text,
                Font = Fluent.Ui(10f),
                Margin = new Padding(0, 4, 8, 0)
            };
            _chainTree.NodeMouseClick += ChainTree_NodeMouseClick;
            _chainTree.KeyUp += ChainTree_KeyUp;

            _details = new FluentTextBox
            {
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                WordWrap = true,
                Font = Fluent.Mono(10f),
                ForeColor = Fluent.Text
            };
            InputBox detailsInput = ToolFormChrome.CreateTextInput(_details, true);
            detailsInput.Margin = new Padding(8, 4, 0, 0);

            TableLayoutPanel chainPane = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Fluent.Surface,
                Padding = Padding.Empty,
                Margin = new Padding(0, 0, 8, 0)
            };
            chainPane.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            chainPane.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            chainPane.Controls.Add(CreateInspectorPaneHeading(
                ToolText.Get("certificateChainHeading", "Certificate chain")), 0, 0);
            chainPane.Controls.Add(_chainTree, 0, 1);

            TableLayoutPanel detailsPane = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Fluent.Surface,
                Padding = Padding.Empty,
                Margin = new Padding(8, 0, 0, 0)
            };
            detailsPane.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            detailsPane.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            detailsPane.Controls.Add(CreateInspectorPaneHeading(
                ToolText.Get("certificateDetailsHeading", "Certificate details")), 0, 0);
            detailsPane.Controls.Add(detailsInput, 0, 1);

            TableLayoutPanel panes = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = Fluent.Surface,
                Padding = new Padding(2)
            };
            panes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
            panes.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 57));
            panes.Controls.Add(chainPane, 0, 0);
            panes.Controls.Add(detailsPane, 1, 0);

            _healthValidityValue = new Label();
            _healthTrustValue = new Label();
            _healthRevocationValue = new Label();
            _healthDiagnosticsValue = new Label();
            Control healthSummary = CreateHealthSummaryPanel();

            _timelineRemainingLabel = new Label
            {
                Dock = DockStyle.Fill,
                Font = Fluent.UiSemibold(8.5f),
                ForeColor = Fluent.TextSecondary,
                TextAlign = ContentAlignment.MiddleRight,
                AutoEllipsis = true
            };
            _timelineFromLabel = new Label
            {
                Dock = DockStyle.Fill,
                Font = Fluent.Ui(8f),
                ForeColor = Fluent.TextSecondary,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };
            _timelineToLabel = new Label
            {
                Dock = DockStyle.Fill,
                Font = Fluent.Ui(8f),
                ForeColor = Fluent.TextSecondary,
                TextAlign = ContentAlignment.MiddleRight,
                AutoEllipsis = true
            };
            _timelineTrack = new Panel
            {
                Dock = DockStyle.Fill,
                Height = 8,
                BackColor = Fluent.Control,
                Margin = new Padding(0, 2, 0, 2)
            };
            _timelineFill = new Panel
            {
                Dock = DockStyle.Left,
                Width = 0,
                BackColor = Fluent.Success
            };
            _timelineTrack.Controls.Add(_timelineFill);
            _timelineTrack.SizeChanged += delegate { UpdateValidityTrackWidth(); };
            Control validityTimeline = CreateValidityTimelinePanel();

            TableLayoutPanel content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Fluent.Surface,
                Padding = new Padding(2)
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            content.Controls.Add(healthSummary, 0, 0);
            content.Controls.Add(validityTimeline, 0, 1);
            content.Controls.Add(panes, 0, 2);

            Card card = ToolFormChrome.CreateCard();
            card.Controls.Add(content);
            Panel body = ToolFormChrome.CreateBodyHost();
            body.Controls.Add(card);

            ModernButton close = ToolFormChrome.CreateButton(
                ToolText.Get("button7", "OK"), Fluent.Glyphs.Checkmark,
                ButtonVariant.Primary, DialogResult.OK, 112);
            _copyFingerprintButton = ToolFormChrome.CreateButton(
                ToolText.Get("certificateCopyFingerprint", "Copy SHA-256 fingerprint"), Fluent.Glyphs.Copy,
                ButtonVariant.Secondary, DialogResult.None, 224);
            _exportCertificateButton = ToolFormChrome.CreateButton(
                ToolText.Get("certificateExportSelected", "Export certificate..."), Fluent.Glyphs.Download,
                ButtonVariant.Secondary, DialogResult.None, 168);
            _exportChainButton = ToolFormChrome.CreateButton(
                ToolText.Get("certificateExportChain", "Export chain..."), Fluent.Glyphs.Download,
                ButtonVariant.Secondary, DialogResult.None, 156);
            _copyAllDetailsButton = ToolFormChrome.CreateButton(
                ToolText.Get("certificateCopyAllDetails", "Copy all details"), Fluent.Glyphs.Copy,
                ButtonVariant.Secondary, DialogResult.None, 160);
            _copyFingerprintButton.Enabled = false;
            _copyAllDetailsButton.Enabled = false;
            _exportCertificateButton.Enabled = false;
            _exportChainButton.Enabled = false;
            _copyFingerprintButton.Click += CopyFingerprint_Click;
            _copyAllDetailsButton.Click += CopyAllDetails_Click;
            _exportCertificateButton.Click += ExportCertificate_Click;
            _exportChainButton.Click += ExportChain_Click;

            Controls.Add(body);
            Controls.Add(ToolFormChrome.CreateFooter(close, _exportChainButton, _exportCertificateButton, _copyFingerprintButton, _copyAllDetailsButton));
            Controls.Add(ToolFormChrome.CreateHeader(Text,
                ToolText.Get("certificateInspectorSubtitle", "Inspect certificate identity, validity, usage and key details.")));
            AcceptButton = close;

            PopulateCertificateTree();
            Options.ApplyTheme(this);

            if (_chainTree.Nodes.Count > 0)
            {
                MoonTreeNode firstCertificate = _chainTree.Nodes[0];
                MoonTreeNode initialSelection = firstCertificate.Nodes.Count > 0
                    ? firstCertificate.Nodes[0]
                    : firstCertificate;
                _chainTree.SelectedNode = initialSelection;
                ShowNodeDetails(initialSelection);
            }
            else
            {
                UpdateHealthSummary(null);
                UpdateValidityTimeline(null);
            }
        }

        private Control CreateHealthSummaryPanel()
        {
            TableLayoutPanel summary = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                BackColor = Fluent.Surface,
                Padding = new Padding(0, 0, 0, 5),
                Margin = Padding.Empty
            };
            summary.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            summary.RowStyles.Add(new RowStyle(SizeType.Absolute, 21));
            summary.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Label heading = CreateInspectorPaneHeading(ToolText.Get("certificateHealthHeading", "Certificate health"));
            heading.Font = Fluent.UiSemibold(10f);
            summary.Controls.Add(heading, 0, 0);

            TableLayoutPanel cells = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                BackColor = Fluent.Surface,
                Padding = Padding.Empty,
                Margin = Padding.Empty
            };
            for (int i = 0; i < 4; i++)
                cells.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

            cells.Controls.Add(CreateHealthCard(ToolText.Get("certificateHealthValidity", "Validity"), _healthValidityValue), 0, 0);
            cells.Controls.Add(CreateHealthCard(ToolText.Get("certificateHealthTrust", "Chain trust"), _healthTrustValue), 1, 0);
            cells.Controls.Add(CreateHealthCard(ToolText.Get("certificateHealthRevocation", "Revocation"), _healthRevocationValue), 2, 0);
            cells.Controls.Add(CreateHealthCard(ToolText.Get("certificateHealthDiagnostics", "Diagnostics"), _healthDiagnosticsValue), 3, 0);
            summary.Controls.Add(cells, 0, 1);
            return summary;
        }

        private static Card CreateHealthCard(string title, Label value)
        {
            Card card = new Card
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(9, 5, 8, 4),
                Margin = new Padding(0, 0, 8, 0),
                Radius = 7,
                BackColor = Fluent.Surface,
                BorderColor = Fluent.Border
            };
            Label caption = new Label
            {
                Dock = DockStyle.Top,
                Height = 16,
                Text = title,
                Font = Fluent.Ui(8f),
                ForeColor = Fluent.TextSecondary,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Margin = Padding.Empty
            };
            value.Dock = DockStyle.Fill;
            value.Font = Fluent.UiSemibold(9.2f);
            value.ForeColor = Fluent.Text;
            value.TextAlign = ContentAlignment.MiddleLeft;
            value.AutoEllipsis = true;
            value.Margin = Padding.Empty;
            card.Controls.Add(value);
            card.Controls.Add(caption);
            return card;
        }

        private Control CreateValidityTimelinePanel()
        {
            Card card = new Card
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(11, 5, 11, 4),
                Margin = new Padding(0, 0, 0, 5),
                Radius = 7,
                BackColor = Fluent.Surface,
                BorderColor = Fluent.Border
            };
            TableLayoutPanel timeline = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                BackColor = Fluent.Surface,
                Padding = Padding.Empty,
                Margin = Padding.Empty
            };
            timeline.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            timeline.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            timeline.RowStyles.Add(new RowStyle(SizeType.Absolute, 17));
            timeline.RowStyles.Add(new RowStyle(SizeType.Absolute, 12));
            timeline.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Label heading = new Label
            {
                Dock = DockStyle.Fill,
                Text = ToolText.Get("certificateValidityTimeline", "Validity timeline"),
                Font = Fluent.UiSemibold(9f),
                ForeColor = Fluent.Text,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty
            };
            timeline.Controls.Add(heading, 0, 0);
            timeline.Controls.Add(_timelineRemainingLabel, 1, 0);
            timeline.Controls.Add(_timelineTrack, 0, 1);
            timeline.SetColumnSpan(_timelineTrack, 2);
            timeline.Controls.Add(_timelineFromLabel, 0, 2);
            timeline.Controls.Add(_timelineToLabel, 1, 2);
            card.Controls.Add(timeline);
            return card;
        }

        private static Label CreateInspectorPaneHeading(string text)
        {
            return new Label
            {
                Dock = DockStyle.Fill,
                Text = text,
                Font = Fluent.UiSemibold(10.5f),
                ForeColor = Fluent.Text,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty
            };
        }

        private void PopulateCertificateTree()
        {
            _chainTree.BeginUpdate();
            try
            {
                for (int i = 0; i < _results.Count; i++)
                {
                    CertificateInspectionResult result = _results[i];
                    if (result == null)
                        continue;

                    string subject = string.IsNullOrWhiteSpace(result.Subject)
                        ? Path.GetFileName(result.SourcePath)
                        : result.Subject;
                    string trustLabel = string.IsNullOrWhiteSpace(result.Error)
                        ? result.GetTrustStatusText()
                        : ToolText.Get("certificateTrustUnknown", "Unknown");
                    string certificateLabel = "[" + trustLabel + "] " +
                        ToolText.Get("certificateChainCertificate", "Certificate") + " " +
                        (i + 1).ToString() + " — " + subject;
                    MoonTreeNode certificateNode = _chainTree.Nodes.Add(certificateLabel);
                    certificateNode.Tag = result;
                    certificateNode.ForeColor = string.IsNullOrWhiteSpace(result.Error)
                        ? GetTrustStatusColor(result)
                        : Fluent.Danger;

                    if (!string.IsNullOrWhiteSpace(result.Error))
                    {
                        MoonTreeNode errorNode = certificateNode.Nodes.Add(
                            ToolText.Get("certificateLoadError", "Load error") + " — " + result.Error);
                        errorNode.Tag = result;
                        errorNode.ForeColor = Fluent.Danger;
                        certificateNode.Expand();
                        continue;
                    }

                    bool hasRoot = false;
                    IList<CertificateChainElement> elements = result.ChainElements ?? new List<CertificateChainElement>();
                    foreach (CertificateChainElement element in elements)
                    {
                        if (element == null || element.Details == null)
                            continue;

                        string roleText = GetChainRoleText(element.Role);
                        string elementSubject = string.IsNullOrWhiteSpace(element.Details.Subject)
                            ? ToolText.Get("certificateDetailsNotSpecified", "Not specified")
                            : element.Details.Subject;
                        MoonTreeNode elementNode = certificateNode.Nodes.Add(roleText + " — " + elementSubject);
                        elementNode.Tag = element;
                        elementNode.ForeColor = GetChainElementColor(element.Details);

                        if (element.Role == CertificateChainElementRole.Root ||
                            element.Role == CertificateChainElementRole.LeafRoot)
                            hasRoot = true;
                    }

                    if (!hasRoot && certificateNode.Nodes.Count > 0)
                    {
                        MoonTreeNode rootMissing = certificateNode.Nodes.Add(
                            ToolText.Get("certificateChainRootMissing", "Root certificate is not included in this chain."));
                        rootMissing.Tag = null;
                        rootMissing.ForeColor = Fluent.TextSecondary;
                    }

                    if (certificateNode.Nodes.Count == 0)
                    {
                        MoonTreeNode unavailable = certificateNode.Nodes.Add(
                            ToolText.Get("certificateChainUnavailable", "Certificate chain details are unavailable."));
                        unavailable.Tag = null;
                        unavailable.ForeColor = Fluent.TextSecondary;
                    }

                    certificateNode.Expand();
                }
            }
            finally
            {
                _chainTree.EndUpdate();
            }
        }

        private static string GetChainRoleText(CertificateChainElementRole role)
        {
            switch (role)
            {
                case CertificateChainElementRole.Leaf:
                    return ToolText.Get("certificateChainLeaf", "Leaf certificate");
                case CertificateChainElementRole.Intermediate:
                    return ToolText.Get("certificateChainIntermediate", "Intermediate CA");
                case CertificateChainElementRole.Root:
                    return ToolText.Get("certificateChainRoot", "Root CA");
                case CertificateChainElementRole.LeafRoot:
                    return ToolText.Get("certificateChainLeafRoot", "Leaf / self-signed root");
                default:
                    return ToolText.Get("certificateChainLeaf", "Leaf certificate");
            }
        }

        private static Color GetTrustStatusColor(CertificateInspectionResult result)
        {
            if (result == null || !result.ChainTrustKnown)
                return Fluent.TextSecondary;
            if (!result.ChainTrusted || !result.IsTimeValid || result.RevocationStatus == CertificateRevocationStatus.Revoked)
                return Fluent.Danger;
            if (result.Diagnostics != null && result.Diagnostics.Any(diagnostic => diagnostic.Severity == CertificateDiagnosticSeverity.Warning))
                return Fluent.Warning;
            return Fluent.Success;
        }

        private static Color GetChainElementColor(CertificateInspectionResult details)
        {
            if (details == null)
                return Fluent.TextSecondary;

            if (details.Diagnostics != null && details.Diagnostics.Any(diagnostic => diagnostic.Severity == CertificateDiagnosticSeverity.Critical))
                return Fluent.Danger;
            if (details.Diagnostics != null && details.Diagnostics.Any(diagnostic => diagnostic.Severity == CertificateDiagnosticSeverity.Warning))
                return Fluent.Warning;
            if (!details.ChainTrustKnown)
                return Fluent.TextSecondary;
            return Fluent.Success;
        }

        private void ChainTree_NodeMouseClick(object sender, MoonTreeNodeMouseEventArgs e)
        {
            ShowNodeDetails(e.Node);
        }

        private void ChainTree_KeyUp(object sender, KeyEventArgs e)
        {
            ShowNodeDetails(_chainTree.SelectedNode);
        }

        private void ShowNodeDetails(MoonTreeNode node)
        {
            if (node == null)
            {
                _selectedCertificateResult = null;
                _selectedChainResult = null;
                _details.Clear();
                UpdateSelectionActions(null);
                UpdateHealthSummary(null);
                UpdateValidityTimeline(null);
                return;
            }

            CertificateChainElement element = node.Tag as CertificateChainElement;
            CertificateInspectionResult result = element != null
                ? element.Details
                : node.Tag as CertificateInspectionResult;
            _selectedCertificateResult = result;
            _selectedChainResult = element != null && element.OwnerResult != null
                ? element.OwnerResult
                : node.Tag as CertificateInspectionResult;

            _details.Text = result != null
                ? result.GetDetails()
                : node.Text;
            UpdateSelectionActions(result);
            UpdateHealthSummary(result);
            UpdateValidityTimeline(result);
        }

        private void UpdateSelectionActions(CertificateInspectionResult result)
        {
            bool hasCertificate = result != null && result.EncodedCertificate != null && result.EncodedCertificate.Length > 0;
            _copyFingerprintButton.Enabled = hasCertificate && !string.IsNullOrWhiteSpace(result.Sha256Fingerprint);
            _copyAllDetailsButton.Enabled = !string.IsNullOrWhiteSpace(_details.Text);
            _exportCertificateButton.Enabled = hasCertificate;

            CertificateInspectionResult chainOwner = GetSelectedChainResult();
            _exportChainButton.Enabled = chainOwner != null && chainOwner.ChainElements != null &&
                chainOwner.ChainElements.Any(item => item != null && item.Details != null &&
                    item.Details.EncodedCertificate != null && item.Details.EncodedCertificate.Length > 0);
        }

        private void UpdateHealthSummary(CertificateInspectionResult result)
        {
            if (result == null || !string.IsNullOrWhiteSpace(result.Error))
            {
                SetHealthValue(_healthValidityValue, ToolText.Get("certificateHealthUnknown", "Unavailable"), Fluent.TextSecondary);
                SetHealthValue(_healthTrustValue, ToolText.Get("certificateHealthUnknown", "Unknown"), Fluent.TextSecondary);
                SetHealthValue(_healthRevocationValue, ToolText.Get("certificateHealthUnknown", "Unknown"), Fluent.TextSecondary);
                SetHealthValue(_healthDiagnosticsValue, ToolText.Get("certificateHealthUnknown", "Unavailable"), Fluent.TextSecondary);
                return;
            }

            DateTime now = DateTime.Now;
            if (now < result.ValidFromDate)
                SetHealthValue(_healthValidityValue, ToolText.Get("certificateHealthNotYetValid", "Not yet valid"), Fluent.Warning);
            else if (now > result.ValidToDate)
                SetHealthValue(_healthValidityValue, ToolText.Get("certificateHealthExpired", "Expired"), Fluent.Danger);
            else
                SetHealthValue(_healthValidityValue, ToolText.Get("certificateHealthValid", "Valid"), Fluent.Success);

            if (!result.ChainTrustKnown)
                SetHealthValue(_healthTrustValue, ToolText.Get("certificateHealthUnknown", "Unknown"), Fluent.TextSecondary);
            else if (result.ChainTrusted)
                SetHealthValue(_healthTrustValue, ToolText.Get("certificateHealthTrusted", "Trusted"), Fluent.Success);
            else
                SetHealthValue(_healthTrustValue, ToolText.Get("certificateHealthUntrusted", "Untrusted"), Fluent.Danger);

            switch (result.RevocationStatus)
            {
                case CertificateRevocationStatus.Good:
                    SetHealthValue(_healthRevocationValue, ToolText.Get("certificateHealthNoRevocationReported", "No revocation reported"), Fluent.Success);
                    break;
                case CertificateRevocationStatus.Revoked:
                    SetHealthValue(_healthRevocationValue, ToolText.Get("certificateHealthRevoked", "Revoked"), Fluent.Danger);
                    break;
                case CertificateRevocationStatus.Unavailable:
                case CertificateRevocationStatus.Error:
                    SetHealthValue(_healthRevocationValue, ToolText.Get("certificateHealthUnavailable", "Unavailable"), Fluent.Warning);
                    break;
                default:
                    SetHealthValue(_healthRevocationValue, ToolText.Get("certificateHealthNotChecked", "Not checked"), Fluent.TextSecondary);
                    break;
            }

            int critical = result.Diagnostics == null ? 0 : result.Diagnostics.Count(item => item.Severity == CertificateDiagnosticSeverity.Critical);
            int warnings = result.Diagnostics == null ? 0 : result.Diagnostics.Count(item => item.Severity == CertificateDiagnosticSeverity.Warning);
            if (critical == 0 && warnings == 0)
                SetHealthValue(_healthDiagnosticsValue, ToolText.Get("certificateHealthNoIssues", "No issues detected"), Fluent.Success);
            else
            {
                string summary = string.Format(CultureInfo.CurrentCulture,
                    ToolText.Get("certificateHealthDiagnosticSummary", "{0} critical · {1} warnings"), critical, warnings);
                SetHealthValue(_healthDiagnosticsValue, summary,
                    critical > 0 ? Fluent.Danger : Fluent.Warning);
            }
        }

        private static void SetHealthValue(Label label, string value, Color color)
        {
            label.Text = value ?? string.Empty;
            label.ForeColor = color;
        }

        private void UpdateValidityTimeline(CertificateInspectionResult result)
        {
            if (result == null || !string.IsNullOrWhiteSpace(result.Error) ||
                result.ValidFromDate == DateTime.MinValue || result.ValidToDate == DateTime.MinValue ||
                result.ValidToDate <= result.ValidFromDate)
            {
                _timelineFromLabel.Text = ToolText.Get("certificateValidityNotAvailable", "Validity dates unavailable");
                _timelineToLabel.Text = string.Empty;
                _timelineRemainingLabel.Text = ToolText.Get("certificateValidityNotAvailable", "Not available");
                _timelineProgress = 0;
                _timelineColor = Fluent.TextSecondary;
                UpdateValidityTrackWidth();
                return;
            }

            DateTime now = DateTime.Now;
            TimeSpan total = result.ValidToDate - result.ValidFromDate;
            TimeSpan elapsed = now - result.ValidFromDate;
            _timelineProgress = Math.Max(0d, Math.Min(1d, elapsed.TotalSeconds / total.TotalSeconds));
            _timelineFromLabel.Text = ToolText.Get("certificateValidityNotBefore", "Not before") + ": " +
                result.ValidFromDate.ToString("d", CultureInfo.CurrentCulture);
            _timelineToLabel.Text = ToolText.Get("certificateValidityNotAfter", "Not after") + ": " +
                result.ValidToDate.ToString("d", CultureInfo.CurrentCulture);

            if (now < result.ValidFromDate)
            {
                int days = Math.Max(1, (int)Math.Ceiling((result.ValidFromDate - now).TotalDays));
                _timelineRemainingLabel.Text = string.Format(CultureInfo.CurrentCulture,
                    ToolText.Get("certificateValidityStartsIn", "Starts in {0} days"), days);
                _timelineColor = Fluent.Warning;
            }
            else if (now > result.ValidToDate)
            {
                int days = Math.Max(1, (int)Math.Ceiling((now - result.ValidToDate).TotalDays));
                _timelineRemainingLabel.Text = string.Format(CultureInfo.CurrentCulture,
                    ToolText.Get("certificateValidityExpiredDays", "Expired {0} days ago"), days);
                _timelineColor = Fluent.Danger;
            }
            else
            {
                int days = Math.Max(0, (int)Math.Ceiling((result.ValidToDate - now).TotalDays));
                _timelineRemainingLabel.Text = string.Format(CultureInfo.CurrentCulture,
                    ToolText.Get("certificateValidityDaysRemaining", "{0} days remaining"), days);
                _timelineColor = Fluent.Success;
            }
            UpdateValidityTrackWidth();
        }

        private void UpdateValidityTrackWidth()
        {
            if (_timelineTrack == null || _timelineFill == null)
                return;

            int width = (int)Math.Round(_timelineTrack.ClientSize.Width * _timelineProgress);
            _timelineFill.Width = Math.Max(0, Math.Min(_timelineTrack.ClientSize.Width, width));
            _timelineFill.Height = _timelineTrack.ClientSize.Height;
            _timelineFill.BackColor = _timelineColor;
        }

        private CertificateInspectionResult GetSelectedCertificateDetails()
        {
            return _selectedCertificateResult;
        }

        private CertificateInspectionResult GetSelectedChainResult()
        {
            return _selectedChainResult;
        }

        private void CopyFingerprint_Click(object sender, EventArgs e)
        {
            CertificateInspectionResult selected = GetSelectedCertificateDetails();
            if (selected == null || string.IsNullOrWhiteSpace(selected.Sha256Fingerprint))
                return;

            string fingerprint = new string((selected.Sha256Fingerprint ?? string.Empty)
                .Where(Uri.IsHexDigit).ToArray()).ToUpperInvariant();
            if (fingerprint.Length == 0)
                return;

            try
            {
                Clipboard.SetText(fingerprint);
            }
            catch (Exception ex)
            {
                FluentMessageBox.Show(this,
                    ToolText.Get("certificateCopyFailed", "Could not copy fingerprint: ") + ex.Message,
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CopyAllDetails_Click(object sender, EventArgs e)
        {
            string details = _details.Text;
            if (string.IsNullOrWhiteSpace(details))
                return;

            try
            {
                Clipboard.SetText(details);
            }
            catch (Exception ex)
            {
                FluentMessageBox.Show(this,
                    ToolText.Get("certificateCopyDetailsFailed", "Could not copy certificate details: ") + ex.Message,
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportCertificate_Click(object sender, EventArgs e)
        {
            CertificateInspectionResult selected = GetSelectedCertificateDetails();
            if (selected == null || selected.EncodedCertificate == null || selected.EncodedCertificate.Length == 0)
                return;

            string fingerprint = new string((selected.Sha256Fingerprint ?? string.Empty)
                .Where(Uri.IsHexDigit).ToArray());
            string defaultName = fingerprint.Length >= 12
                ? "certificate-" + fingerprint.Substring(0, 12) + ".cer"
                : "certificate.cer";

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = ToolText.Get("certificateExportTitle", "Export certificate");
                dialog.Filter = ToolText.Get("certificateExportCerFilter", "DER certificate (*.cer)|*.cer") + "|" +
                    ToolText.Get("certificateExportPemFilter", "PEM certificate (*.pem)|*.pem");
                dialog.FilterIndex = 1;
                dialog.DefaultExt = "cer";
                dialog.AddExtension = true;
                dialog.OverwritePrompt = true;
                dialog.FileName = defaultName;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    bool pemOutput = dialog.FilterIndex == 2 ||
                        string.Equals(Path.GetExtension(dialog.FileName), ".pem", StringComparison.OrdinalIgnoreCase);
                    string expectedExtension = pemOutput ? ".pem" : ".cer";
                    string outputPath = string.Equals(Path.GetExtension(dialog.FileName), expectedExtension, StringComparison.OrdinalIgnoreCase)
                        ? dialog.FileName
                        : Path.ChangeExtension(dialog.FileName, expectedExtension);

                    if (!string.Equals(outputPath, dialog.FileName, StringComparison.OrdinalIgnoreCase) && File.Exists(outputPath))
                    {
                        DialogResult overwrite = FluentMessageBox.Show(this,
                            ToolText.Get("certificateExportOverwrite", "The selected output file already exists. Overwrite it?") +
                                Environment.NewLine + outputPath,
                            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                        if (overwrite != DialogResult.Yes)
                            return;
                    }

                    if (pemOutput)
                    {
                        string pem = FormatPemCertificate(selected.EncodedCertificate);
                        File.WriteAllText(outputPath, pem, Encoding.ASCII);
                    }
                    else
                    {
                        File.WriteAllBytes(outputPath, selected.EncodedCertificate);
                    }

                    FluentMessageBox.Show(this,
                        ToolText.Get("certificateExportSucceeded", "Certificate exported successfully.") + Environment.NewLine + outputPath,
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    FluentMessageBox.Show(this,
                        ToolText.Get("certificateExportFailed", "Could not export certificate: ") + ex.Message,
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ExportChain_Click(object sender, EventArgs e)
        {
            CertificateInspectionResult owner = GetSelectedChainResult();
            if (owner == null)
                return;

            List<byte[]> encodedCertificates = new List<byte[]>();
            HashSet<string> fingerprints = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool rootIncluded = false;
            foreach (CertificateChainElement element in owner.ChainElements ?? new List<CertificateChainElement>())
            {
                if (element == null || element.Details == null || element.Details.EncodedCertificate == null ||
                    element.Details.EncodedCertificate.Length == 0)
                    continue;

                string fingerprint = element.Details.Sha256Fingerprint ?? string.Empty;
                if (fingerprint.Length == 0 || fingerprints.Add(fingerprint))
                    encodedCertificates.Add(element.Details.EncodedCertificate);

                if (element.Role == CertificateChainElementRole.Root || element.Role == CertificateChainElementRole.LeafRoot)
                    rootIncluded = true;
            }

            if (encodedCertificates.Count == 0 && owner.EncodedCertificate != null && owner.EncodedCertificate.Length > 0)
                encodedCertificates.Add(owner.EncodedCertificate);

            if (encodedCertificates.Count == 0)
            {
                FluentMessageBox.Show(this,
                    ToolText.Get("certificateExportChainEmpty", "No certificates are available to export from this chain."),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string fingerprintPrefix = new string((owner.Sha256Fingerprint ?? string.Empty)
                .Where(Uri.IsHexDigit).ToArray());
            string defaultName = fingerprintPrefix.Length >= 12
                ? "certificate-chain-" + fingerprintPrefix.Substring(0, 12) + ".pem"
                : "certificate-chain.pem";

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = ToolText.Get("certificateExportChainTitle", "Export certificate chain");
                dialog.Filter = ToolText.Get("certificateExportChainPemFilter", "PEM bundle (*.pem)|*.pem") + "|" +
                    ToolText.Get("certificateExportChainP7bFilter", "PKCS #7 bundle (*.p7b)|*.p7b");
                dialog.FilterIndex = 1;
                dialog.DefaultExt = "pem";
                dialog.AddExtension = true;
                dialog.OverwritePrompt = true;
                dialog.FileName = defaultName;
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                try
                {
                    bool pkcs7Output = dialog.FilterIndex == 2 ||
                        string.Equals(Path.GetExtension(dialog.FileName), ".p7b", StringComparison.OrdinalIgnoreCase);
                    string expectedExtension = pkcs7Output ? ".p7b" : ".pem";
                    string outputPath = string.Equals(Path.GetExtension(dialog.FileName), expectedExtension, StringComparison.OrdinalIgnoreCase)
                        ? dialog.FileName
                        : Path.ChangeExtension(dialog.FileName, expectedExtension);

                    if (!string.Equals(outputPath, dialog.FileName, StringComparison.OrdinalIgnoreCase) && File.Exists(outputPath))
                    {
                        DialogResult overwrite = FluentMessageBox.Show(this,
                            ToolText.Get("certificateExportOverwrite", "The selected output file already exists. Overwrite it?") +
                                Environment.NewLine + outputPath,
                            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                        if (overwrite != DialogResult.Yes)
                            return;
                    }

                    if (pkcs7Output)
                    {
                        byte[] pkcs7 = ExportPkcs7(encodedCertificates);
                        File.WriteAllBytes(outputPath, pkcs7);
                    }
                    else
                    {
                        StringBuilder pemBundle = new StringBuilder();
                        foreach (byte[] encodedCertificate in encodedCertificates)
                        {
                            if (pemBundle.Length > 0)
                                pemBundle.AppendLine();
                            pemBundle.Append(FormatPemCertificate(encodedCertificate));
                        }
                        File.WriteAllText(outputPath, pemBundle.ToString(), Encoding.ASCII);
                    }

                    string message = ToolText.Get("certificateExportChainSucceeded", "Certificate chain exported successfully.") +
                        Environment.NewLine + outputPath;
                    if (!rootIncluded)
                        message += Environment.NewLine + ToolText.Get("certificateExportChainRootMissing", "The root certificate was not present in the available chain and was not included.");
                    FluentMessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    FluentMessageBox.Show(this,
                        ToolText.Get("certificateExportChainFailed", "Could not export certificate chain: ") + ex.Message,
                        Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private static byte[] ExportPkcs7(IList<byte[]> encodedCertificates)
        {
            X509Certificate2Collection collection = new X509Certificate2Collection();
            List<X509Certificate2> certificatesToDispose = new List<X509Certificate2>();
            try
            {
                foreach (byte[] encodedCertificate in encodedCertificates)
                {
                    if (encodedCertificate == null || encodedCertificate.Length == 0)
                        continue;
                    X509Certificate2 certificate = new X509Certificate2(encodedCertificate);
                    certificatesToDispose.Add(certificate);
                    collection.Add(certificate);
                }

                byte[] exported = collection.Export(X509ContentType.Pkcs7);
                if (exported == null || exported.Length == 0)
                    throw new CryptographicException("The certificate collection could not be exported as PKCS #7.");
                return exported;
            }
            finally
            {
                foreach (X509Certificate2 certificate in certificatesToDispose)
                    certificate.Dispose();
            }
        }

        private static string FormatPemCertificate(byte[] encodedCertificate)
        {
            string base64 = Convert.ToBase64String(encodedCertificate);
            StringBuilder pem = new StringBuilder(base64.Length + 64);
            pem.AppendLine("-----BEGIN CERTIFICATE-----");
            for (int offset = 0; offset < base64.Length; offset += 64)
                pem.AppendLine(base64.Substring(offset, Math.Min(64, base64.Length - offset)));
            pem.AppendLine("-----END CERTIFICATE-----");
            return pem.ToString();
        }

    }

    internal sealed class PasswordPromptForm : Form
    {
        private readonly FluentTextBox _password;
        private readonly string[] _pfxPaths;
        private readonly Label _validationError;

        internal string Password { get { return _password.Text; } }

        internal PasswordPromptForm(IEnumerable<string> pfxPaths)
        {
            _pfxPaths = (pfxPaths ?? Enumerable.Empty<string>())
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            Text = ToolText.Get("certificatePasswordTitle", "Certificate password");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;
            ToolFormChrome.Configure(this, new Size(560, 350), new Size(560, 350));

            Label label = new Label
            {
                Dock = DockStyle.Top,
                Height = 32,
                Text = ToolText.Get("certificatePasswordPrompt", "Enter the PFX/P12 password:"),
                Tag = "secondary",
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty
            };
            _password = new FluentTextBox
            {
                UseSystemPasswordChar = true,
                Font = Fluent.Ui(10f)
            };
            InputBox passwordInput = ToolFormChrome.CreateTextInput(_password);
            passwordInput.Dock = DockStyle.Fill;
            passwordInput.Margin = new Padding(0, 4, 0, 4);

            _validationError = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(486, 0),
                Font = Fluent.Ui(9f),
                ForeColor = Fluent.Danger,
                TextAlign = ContentAlignment.TopLeft,
                Margin = new Padding(0, 4, 0, 0),
                Visible = false
            };

            TableLayoutPanel fields = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 3,
                Padding = Padding.Empty,
                BackColor = Fluent.Surface
            };
            fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            fields.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fields.Controls.Add(label, 0, 0);
            fields.Controls.Add(passwordInput, 0, 1);
            fields.Controls.Add(_validationError, 0, 2);
            _password.TextChanged += Password_TextChanged;

            Card card = ToolFormChrome.CreateCard();
            card.Controls.Add(fields);
            Panel body = ToolFormChrome.CreateBodyHost();
            body.Controls.Add(card);

            ModernButton ok = ToolFormChrome.CreateButton(
                ToolText.Get("button7", "OK"), Fluent.Glyphs.Checkmark,
                ButtonVariant.Primary, DialogResult.None, 104);
            ok.Click += Ok_Click;
            ModernButton cancel = ToolFormChrome.CreateButton(
                ToolText.Get("btnCancelHashing", "Cancel"), Fluent.Glyphs.Cancel,
                ButtonVariant.Secondary, DialogResult.Cancel, 112);
            Controls.Add(body);
            Controls.Add(ToolFormChrome.CreateFooter(ok, cancel));
            Controls.Add(ToolFormChrome.CreateHeader(Text,
                ToolText.Get("certificatePasswordSubtitle", "The private key remains in memory only while the certificate is inspected.")));
            AcceptButton = ok;
            CancelButton = cancel;
            Options.ApplyTheme(this);
            _validationError.ForeColor = Fluent.Danger;
        }

        private void Ok_Click(object sender, EventArgs e)
        {
            _validationError.Visible = false;
            _validationError.Text = string.Empty;

            foreach (string path in _pfxPaths)
            {
                string error;
                if (!CertificateService.TryValidatePfxPassword(path, Password, out error))
                {
                    _validationError.Text = error;
                    _validationError.Visible = true;
                    _password.Focus();
                    _password.SelectAll();
                    return;
                }
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private void Password_TextChanged(object sender, EventArgs e)
        {
            if (!_validationError.Visible)
                return;

            _validationError.Visible = false;
            _validationError.Text = string.Empty;
        }
    }

    internal sealed class CertificateGeneratorForm : Form
    {
        private readonly FluentTextBox _commonName;
        private readonly FluentTextBox _alternativeNames;
        private readonly MoonRadio[] _purposeOptions;
        private readonly MoonRadio[] _keySizeOptions;
        private readonly FluentTextBox _validity;
        private readonly FluentTextBox _password;
        private readonly FluentTextBox _confirmPassword;
        private readonly Label _status;

        internal CertificateGeneratorForm()
        {
            Text = ToolText.Get("certificateGeneratorTitle", "Certificate generator");
            ToolFormChrome.Configure(this, new Size(800, 840), new Size(650, 650));

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 8,
                Padding = new Padding(12, 10, 12, 10),
                AutoScroll = true,
                BackColor = Fluent.Surface
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 142));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));

            _commonName = new FluentTextBox { Font = Fluent.Ui(9.5f) };
            _alternativeNames = new FluentTextBox { Multiline = true, ScrollBars = ScrollBars.Vertical, Font = Fluent.Ui(9.5f) };
            InputBox commonNameInput = ToolFormChrome.CreateTextInput(_commonName);
            InputBox alternativeNamesInput = ToolFormChrome.CreateTextInput(_alternativeNames, true);

            _purposeOptions = new[]
            {
                CreatePurposeOption("certificatePurposeServer", "TLS server authentication", true),
                CreatePurposeOption("certificatePurposeClient", "TLS client authentication", false),
                CreatePurposeOption("certificatePurposeBoth", "TLS server + client authentication", false),
                CreatePurposeOption("certificatePurposeCodeSigning", "Code signing", false),
                CreatePurposeOption("certificatePurposeGeneral", "General purpose", false)
            };
            _keySizeOptions = new[]
            {
                CreateKeySizeOption(2048, false),
                CreateKeySizeOption(3072, true),
                CreateKeySizeOption(4096, false)
            };
            Control purposeSelector = CreatePurposeSelector(_purposeOptions);
            Control keySizeSelector = CreateKeySizeSelector(_keySizeOptions);
            _validity = new FluentTextBox
            {
                MaxLength = 4,
                Text = "365",
                Font = Fluent.Ui(9.5f)
            };
            InputBox validityInput = ToolFormChrome.CreateTextInput(_validity);
            validityInput.Dock = DockStyle.None;
            validityInput.Size = new Size(100, 38);
            validityInput.Margin = new Padding(0, 3, 8, 3);
            _validity.KeyPress += Validity_KeyPress;

            FlowLayoutPanel validityControls = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = false,
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                BackColor = Fluent.Surface
            };
            validityControls.Controls.Add(validityInput);
            validityControls.Controls.Add(CreateValidityPresetButton("certificateValidity1Year", "1 year", 1, 72));
            validityControls.Controls.Add(CreateValidityPresetButton("certificateValidity5Years", "5 years", 5, 78));
            validityControls.Controls.Add(CreateValidityPresetButton("certificateValidity10Years", "10 years", 10, 82));
            validityControls.Controls.Add(CreateValidityPresetButton("certificateValidity20Years", "20 years", 20, 82));
            _password = new FluentTextBox { UseSystemPasswordChar = true, Font = Fluent.Ui(9.5f) };
            _confirmPassword = new FluentTextBox { UseSystemPasswordChar = true, Font = Fluent.Ui(9.5f) };
            InputBox passwordInput = ToolFormChrome.CreateTextInput(_password);
            InputBox confirmPasswordInput = ToolFormChrome.CreateTextInput(_confirmPassword);
            _status = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Tag = "secondary",
                AutoEllipsis = true,
                Padding = new Padding(0, 2, 0, 2),
                Text = ToolText.Get("certificateSelfSignedNote", "Self-signed, non-CA certificate. It is not trusted automatically.")
            };

            AddRow(layout, 0, ToolText.Get("certificateCommonName", "Common name (CN)"), commonNameInput);
            AddRow(layout, 1, ToolText.Get("certificateSan", "DNS / IP SANs (one per line)"), alternativeNamesInput);
            layout.Controls.Add(purposeSelector, 0, 2);
            layout.SetColumnSpan(purposeSelector, 2);
            layout.Controls.Add(keySizeSelector, 0, 3);
            layout.SetColumnSpan(keySizeSelector, 2);
            AddRow(layout, 4, ToolText.Get("certificateValidity", "Validity (days)"), validityControls);
            AddRow(layout, 5, ToolText.Get("certificatePfxPassword", "PFX password (12+ chars)"), passwordInput);
            AddRow(layout, 6, ToolText.Get("certificateConfirmPassword", "Confirm password"), confirmPasswordInput);
            AddRow(layout, 7, ToolText.Get("certificateNote", "Certificate type"), _status);

            Card card = ToolFormChrome.CreateCard();
            card.Controls.Add(layout);
            Panel body = ToolFormChrome.CreateBodyHost();
            body.Controls.Add(card);

            ModernButton generate = ToolFormChrome.CreateButton(
                ToolText.Get("certificateGenerateExport", "Generate and export PFX + CER"), Fluent.Glyphs.Key,
                ButtonVariant.Primary, DialogResult.None, 300);
            ModernButton cancel = ToolFormChrome.CreateButton(
                ToolText.Get("btnCancelHashing", "Cancel"), Fluent.Glyphs.Cancel,
                ButtonVariant.Secondary, DialogResult.Cancel, 112);
            generate.Click += Generate_Click;

            Controls.Add(body);
            Controls.Add(ToolFormChrome.CreateFooter(generate, cancel));
            Controls.Add(ToolFormChrome.CreateHeader(Text,
                ToolText.Get("certificateGeneratorSubtitle", "Create a self-signed certificate for testing and private environments.")));
            CancelButton = cancel;
            Options.ApplyTheme(this);
        }

        private static MoonRadio CreatePurposeOption(string key, string fallback, bool selected)
        {
            return new MoonRadio
            {
                Name = key,
                Text = ToolText.Get(key, fallback),
                AutoSize = false,
                Dock = DockStyle.Fill,
                Style = RadioStyle.Radio,
                Font = Fluent.Ui(9.5f),
                UseVisualStyleBackColor = false,
                BackColor = Fluent.Surface,
                Checked = selected,
                Margin = Padding.Empty,
                AccessibleRole = AccessibleRole.RadioButton
            };
        }

        private static MoonRadio CreateKeySizeOption(int keySize, bool selected)
        {
            return new MoonRadio
            {
                Name = "rsaKeySize" + keySize.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Text = keySize.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Tag = keySize,
                AutoSize = false,
                Dock = DockStyle.Fill,
                Style = RadioStyle.Segment,
                Font = Fluent.UiSemibold(9.5f),
                UseVisualStyleBackColor = false,
                BackColor = Fluent.Surface,
                Checked = selected,
                Margin = new Padding(3, 0, 3, 0),
                AccessibleRole = AccessibleRole.RadioButton,
                AccessibleName = keySize.ToString(System.Globalization.CultureInfo.InvariantCulture) + " bit RSA key"
            };
        }

        private static Control CreatePurposeSelector(MoonRadio[] options)
        {
            TableLayoutPanel selector = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = options.Length + 1,
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                BackColor = Fluent.Surface
            };
            selector.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            selector.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));

            Label heading = CreateSelectorHeading(ToolText.Get("certificatePurpose", "Purpose"));
            selector.Controls.Add(heading, 0, 0);

            for (int i = 0; i < options.Length; i++)
            {
                selector.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
                selector.Controls.Add(options[i], 0, i + 1);
            }

            return selector;
        }

        private static Control CreateKeySizeSelector(MoonRadio[] options)
        {
            TableLayoutPanel selector = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = options.Length,
                RowCount = 2,
                Padding = Padding.Empty,
                Margin = new Padding(0, 2, 0, 2),
                BackColor = Fluent.Surface
            };
            selector.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            selector.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Label heading = CreateSelectorHeading(ToolText.Get("certificateKeySize", "RSA key size"));
            selector.Controls.Add(heading, 0, 0);
            selector.SetColumnSpan(heading, options.Length);

            for (int i = 0; i < options.Length; i++)
            {
                selector.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / options.Length));
                selector.Controls.Add(options[i], i, 1);
            }

            return selector;
        }

        private static Label CreateSelectorHeading(string text)
        {
            return new Label
            {
                Dock = DockStyle.Fill,
                Text = text,
                Font = Fluent.UiSemibold(9.5f),
                ForeColor = Fluent.TextSecondary,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = Padding.Empty,
                AutoEllipsis = true
            };
        }

        private static int GetCheckedIndex(MoonRadio[] options)
        {
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i].Checked)
                    return i;
            }

            throw new InvalidOperationException("A certificate option must be selected.");
        }

        private static int GetSelectedKeySize(MoonRadio[] options)
        {
            int selectedIndex = GetCheckedIndex(options);
            return (int)options[selectedIndex].Tag;
        }

        private static void AddRow(TableLayoutPanel layout, int row, string caption, Control input)
        {
            Label label = new Label
            {
                Text = caption,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Tag = "secondary",
                Padding = new Padding(0, 0, 12, 0)
            };
            input.Margin = new Padding(0, 5, 0, 5);
            layout.Controls.Add(label, 0, row);
            layout.Controls.Add(input, 1, row);
        }

        private void Generate_Click(object sender, EventArgs e)
        {
            string password = _password.Text;
            if (password.Length < 12)
            {
                FluentMessageBox.Show(this, ToolText.Get("certificatePasswordLength", "Use a PFX password containing at least 12 characters."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _password.Focus();
                return;
            }
            if (!string.Equals(password, _confirmPassword.Text, StringComparison.Ordinal))
            {
                FluentMessageBox.Show(this, ToolText.Get("certificatePasswordMismatch", "The passwords do not match."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _confirmPassword.Focus();
                return;
            }
            if (string.IsNullOrWhiteSpace(_commonName.Text))
            {
                FluentMessageBox.Show(this, ToolText.Get("certificateCommonNameRequired", "Enter a common name."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _commonName.Focus();
                return;
            }

            int validityDays;
            if (!int.TryParse(_validity.Text, System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out validityDays) ||
                validityDays < 1 || validityDays > CertificateService.MaximumValidityDays)
            {
                FluentMessageBox.Show(this,
                    ToolText.Get("certificateValidityRange", "Enter a validity period between 1 and 7305 days (up to 20 years)."),
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _validity.Focus();
                _validity.SelectAll();
                return;
            }

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = ToolText.Get("certificateSaveTitle", "Save private-key certificate");
                dialog.Filter = "PKCS #12 certificate (*.pfx)|*.pfx";
                dialog.DefaultExt = "pfx";
                dialog.AddExtension = true;
                dialog.FileName = "certificate.pfx";
                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                string cerPath = System.IO.Path.ChangeExtension(dialog.FileName, ".cer");
                if ((System.IO.File.Exists(dialog.FileName) || System.IO.File.Exists(cerPath)) &&
                    FluentMessageBox.Show(this,
                        ToolText.Get("certificateOverwrite", "The PFX or CER file already exists. Replace both files?"),
                        Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;

                CertificatePurpose purpose = GetPurpose(GetCheckedIndex(_purposeOptions));
                CertificateGenerationOptions options = new CertificateGenerationOptions
                {
                    CommonName = _commonName.Text.Trim(),
                    SubjectAlternativeNames = _alternativeNames.Text.Split(new[] { '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(value => value.Trim()).Where(value => value.Length > 0).ToArray(),
                    Purpose = purpose,
                    KeySize = GetSelectedKeySize(_keySizeOptions),
                    ValidityDays = validityDays
                };

                try
                {
                    using (X509Certificate2 certificate = CertificateService.CreateSelfSigned(options))
                    {
                        CertificateService.ExportPfxAndCer(certificate, dialog.FileName, password);
                        FluentMessageBox.Show(this,
                            ToolText.Get("certificateGenerated", "Certificate generated successfully.") + Environment.NewLine +
                            "PFX: " + dialog.FileName + Environment.NewLine +
                            "CER: " + cerPath + Environment.NewLine +
                            "SHA-1 thumbprint: " + certificate.Thumbprint + Environment.NewLine + Environment.NewLine +
                            ToolText.Get("certificateSelfSignedWarning", "This is self-signed and will not be trusted by browsers or Windows until explicitly trusted."),
                            Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    _password.Clear();
                    _confirmPassword.Clear();
                }
                catch (Exception ex)
                {
                    FluentMessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private ModernButton CreateValidityPresetButton(string key, string fallback, int years, int width)
        {
            ModernButton button = new ModernButton
            {
                Text = ToolText.Get(key, fallback),
                Variant = ButtonVariant.Secondary,
                Size = new Size(width, 38),
                Margin = new Padding(4, 3, 0, 3),
                Padding = new Padding(6, 0, 6, 0),
                Font = Fluent.UiSemibold(8.5f),
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = years,
                AccessibleRole = AccessibleRole.PushButton
            };
            button.Click += ValidityPreset_Click;
            return button;
        }

        private void ValidityPreset_Click(object sender, EventArgs e)
        {
            ModernButton button = sender as ModernButton;
            if (button == null || !(button.Tag is int))
                return;

            int years = (int)button.Tag;
            DateTime start = DateTime.UtcNow;
            int validityDays = (start.AddYears(years) - start).Days;
            _validity.Text = validityDays.ToString(System.Globalization.CultureInfo.InvariantCulture);
            _validity.Focus();
            _validity.SelectionStart = _validity.TextLength;
        }

        private static void Validity_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && (e.KeyChar < '0' || e.KeyChar > '9'))
                e.Handled = true;
        }

        private static CertificatePurpose GetPurpose(int selectedIndex)
        {
            switch (selectedIndex)
            {
                case 0: return CertificatePurpose.TlsServer;
                case 1: return CertificatePurpose.TlsClient;
                case 2: return CertificatePurpose.TlsServerAndClient;
                case 3: return CertificatePurpose.CodeSigning;
                default: return CertificatePurpose.GeneralPurpose;
            }
        }
    }
}
