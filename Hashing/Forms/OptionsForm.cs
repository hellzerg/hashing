using System;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;

namespace Hashing
{
    public sealed partial class OptionsForm : Form
    {
        private readonly MainForm _main;
        private FluentLabel _appearanceLabel;
        private FluentLabel _generalSettingsLabel;
        private FluentLabel _hashesDescription;
        private MoonCheck chkExplorerContextMenu;
        private MoonCheck chkXXHash3;
        private MoonCheck chkDropboxContentHash;
        private MoonCheck chkHighDpi;
        private MoonCheck chkAutoUpdate;
        private readonly ToolTip _optionsToolTip;
        private Card _hashesCard;
        private Card _generalSettingsCard;
        private MoonRadio _appearanceSystem;
        private MoonRadio _appearanceLight;
        private MoonRadio _appearanceDark;
        private bool _isInitializing;
        private bool _settingsSaveWarningShown;
        private string _dpiConfigurationReadError;
        private static readonly object TranslationFallbackLock = new object();
        private static JObject _englishFallbackTranslations;
        private static bool _englishFallbackLoadAttempted;

        internal static bool HashesChanged;
        internal static bool CasingChanged;
        internal static bool CRC32FormatChanged;

        public OptionsForm(MainForm main)
        {
            InitializeComponent();
            _main = main;
            _optionsToolTip = new ToolTip();
            FormClosed += (sender, args) => _optionsToolTip.Dispose();
            _isInitializing = true;

            HashesChanged = false;
            CasingChanged = false;
            CRC32FormatChanged = false;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            _isInitializing = true;
            try
            {
                BuildModernLayout();
                LoadSettings();
                UpdateAccentSwatches();
                Translate();
            }
            finally
            {
                _isInitializing = false;
            }

            Options.ApplyTheme(this);

            HashesChanged = false;
            CasingChanged = false;
            CRC32FormatChanged = false;
        }

        private void SaveSettingsSafely()
        {
            string error;
            if (Options.TrySaveSettings(out error))
            {
                _settingsSaveWarningShown = false;
                return;
            }

            if (_settingsSaveWarningShown)
                return;

            _settingsSaveWarningShown = true;
            FluentMessageBox.Show(this,
                GetTranslationText("settingsSaveFailed").Replace("{ERROR}", error),
                GetTranslationText("fileOperationErrorsTitle"),
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void Translate()
        {
            label27.Text = GetTranslationText("label27");
            lbl88.Text = GetTranslationText("lbl88");
            chkLower.Text = GetTranslationText("chkLower");
            chkCRCFormat.Text = GetTranslationText("chkCRCFormat");
            chkSingleInstance.Text = GetTranslationText("chkSingleInstance");
            chkStayOnTop.Text = GetTranslationText("chkStayOnTop");
            chkTray.Text = GetTranslationText("chkTray");
            chkHigh.Text = GetTranslationText("chkHigh");
            okbtn.Text = GetTranslationText("button7");
            label3.Text = GetTranslationText("label3");
            this.Text = GetTranslationText("btnOptions");
            _appearanceLabel.Text = GetTranslationText("labelAppearance");
            _generalSettingsLabel.Text = GetTranslationText("labelSettings");
            _hashesDescription.Text = GetTranslationText("hashesDescription",
                "Enabled algorithms are calculated together during one read of each file.");
            chkExplorerContextMenu.Text = GetTranslationText("chkExplorerContextMenu", "File Explorer context menu");
            chkAutoUpdate.Text = GetTranslationText("chkAutoUpdate", "Check for updates on startup");
            _optionsToolTip.SetToolTip(chkAutoUpdate, GetTranslationText("chkAutoUpdateDescription",
                "Checks quietly in the background when Hashing starts. The Update button remains available when this is turned off."));
            chkHighDpi.Text = GetTranslationText("chkHighDpi", "Enable high-DPI support");
            _optionsToolTip.SetToolTip(chkHighDpi, string.IsNullOrEmpty(_dpiConfigurationReadError)
                ? GetTranslationText("dpiSupportDescription", "Improves scaling on high-resolution and multi-monitor displays. Restart Hashing to apply changes.")
                : GetTranslationText("dpiConfigUpdateFailed", "Could not update the application configuration file: {ERROR}").Replace("{ERROR}", _dpiConfigurationReadError));
            chkDropboxContentHash.Text = GetTranslationText("hashDropboxContent", "Dropbox Content Hash");
            _appearanceSystem.Text = GetTranslationText("appearanceSystem");
            _appearanceLight.Text = GetTranslationText("appearanceLight");
            _appearanceDark.Text = GetTranslationText("appearanceDark");
        }

        private int S(int value)
        {
            return Fluent.Scale(this, value);
        }

        private void SetLogicalBounds(Control control, int x, int y, int width, int height)
        {
            control.SetBounds(S(x), S(y), S(width), S(height));
        }

        private static string GetTranslationText(string key, string fallback = null)
        {
            JObject translations = GetTranslationObject();
            string value = ReadTranslation(translations, key);
            if (!string.IsNullOrWhiteSpace(value) && !string.Equals(value, key, StringComparison.Ordinal))
                return value;

            // Older language resources may not contain newly introduced UI strings.
            // Fall back to the embedded English resource instead of dereferencing a
            // null dynamic value and preventing the Options window from opening.
            JObject english = GetEnglishFallbackTranslations();
            value = ReadTranslation(english, key);
            if (!string.IsNullOrWhiteSpace(value) && !string.Equals(value, key, StringComparison.Ordinal))
                return value;

            return string.IsNullOrWhiteSpace(fallback) ? key : fallback;
        }

        private static JObject GetEnglishFallbackTranslations()
        {
            if (_englishFallbackLoadAttempted)
                return _englishFallbackTranslations;

            lock (TranslationFallbackLock)
            {
                if (_englishFallbackLoadAttempted)
                    return _englishFallbackTranslations;

                try
                {
                    _englishFallbackTranslations = JObject.Parse(Properties.Resources.EN);
                }
                catch
                {
                    _englishFallbackTranslations = null;
                }
                finally
                {
                    _englishFallbackLoadAttempted = true;
                }
            }

            return _englishFallbackTranslations;
        }

        private static JObject GetTranslationObject()
        {
            try
            {
                object source = Options.TranslationList;
                JObject translations = source as JObject;
                if (translations != null)
                    return translations;

                Options.LoadTranslation();
                source = Options.TranslationList;
                return source as JObject;
            }
            catch
            {
                return null;
            }
        }

        private static string ReadTranslation(JObject translations, string key)
        {
            if (translations == null || string.IsNullOrEmpty(key))
                return null;

            JToken token;
            if (!translations.TryGetValue(key, StringComparison.Ordinal, out token) ||
                token == null || token.Type == JTokenType.Null)
                return null;

            return token.Type == JTokenType.String ? token.Value<string>() : token.ToString();
        }

        private void BuildModernLayout()
        {
            ClientSize = new Size(S(880), S(600));
            MinimumSize = new Size(S(896), S(639));

            SetLogicalBounds(panel1, 16, 14, 458, 196);
            SetLogicalBounds(panel2, 494, 14, 370, 196);
            panel1.BorderStyle = BorderStyle.None;
            panel2.BorderStyle = BorderStyle.None;

            _hashesCard = new Card { Name = "hashesCard", Radius = 10 };
            _generalSettingsCard = new Card { Name = "generalSettingsCard", Radius = 10 };
            SetLogicalBounds(_hashesCard, 16, 224, 458, 320);
            SetLogicalBounds(_generalSettingsCard, 494, 224, 370, 320);
            Controls.Add(_hashesCard);
            Controls.Add(_generalSettingsCard);

            label27.AutoSize = false;
            label27.Font = Fluent.UiSemibold(11f);
            label27.TextAlign = ContentAlignment.MiddleLeft;
            label27.Tag = Options.ThemeFlag;
            SetLogicalBounds(label27, 12, 10, 430, 28);

            MoonRadio[] accentRadios = { rAmethyst, rAmber, rRuby, rJade, rAzurite, rSilver };
            foreach (MoonRadio radio in accentRadios)
            {
                radio.AutoSize = false;
                radio.Font = Fluent.Ui(9.5f);
                radio.Style = RadioStyle.Swatch;
                radio.UseVisualStyleBackColor = false;
            }

            SetLogicalBounds(rAmethyst, 18, 42, 200, 30);
            SetLogicalBounds(rAmber, 238, 42, 200, 30);
            SetLogicalBounds(rRuby, 18, 74, 200, 30);
            SetLogicalBounds(rJade, 238, 74, 200, 30);
            SetLogicalBounds(rAzurite, 18, 106, 200, 30);
            SetLogicalBounds(rSilver, 238, 106, 200, 30);

            UpdateAccentSwatches();

            _appearanceLabel = new FluentLabel
            {
                AutoSize = false,
                Location = new Point(S(12), S(149)),
                Size = new Size(S(88), S(30)),
                Font = Fluent.Ui(9.5f),
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "Appearance"
            };

            Panel appearanceGroup = new Panel
            {
                Name = "appearanceGroup",
                BackColor = Color.Transparent,
                Location = new Point(S(104), S(147)),
                Size = new Size(S(330), S(34))
            };

            _appearanceSystem = CreateAppearanceOption("appearanceSystem", "System", 0, 110);
            _appearanceLight = CreateAppearanceOption("appearanceLight", "Light", 110, 110);
            _appearanceDark = CreateAppearanceOption("appearanceDark", "Dark", 220, 110);
            appearanceGroup.Controls.AddRange(new Control[] { _appearanceSystem, _appearanceLight, _appearanceDark });
            panel1.Controls.Add(_appearanceLabel);
            panel1.Controls.Add(appearanceGroup);

            label3.AutoSize = false;
            label3.Font = Fluent.UiSemibold(11f);
            label3.TextAlign = ContentAlignment.MiddleLeft;
            label3.Tag = Options.ThemeFlag;
            SetLogicalBounds(label3, 12, 10, 340, 28);

            MoonRadio[] languageRadios = { radioEnglish, radioHellenic, radioChinese, radioGerman };
            for (int i = 0; i < languageRadios.Length; i++)
            {
                MoonRadio radio = languageRadios[i];
                radio.AutoSize = false;
                radio.Font = Fluent.Ui(10f);
                radio.UseVisualStyleBackColor = false;
                SetLogicalBounds(radio, 68, 48 + i * 32, 270, 30);
            }

            SetLogicalBounds(pictureBox86, 27, 52, 36, 22);
            SetLogicalBounds(pictureBox88, 27, 84, 36, 22);
            SetLogicalBounds(pictureBox7, 27, 116, 36, 22);
            SetLogicalBounds(pictureBox1, 27, 148, 36, 22);

            lbl88.AutoSize = false;
            lbl88.Font = Fluent.UiSemibold(11f);
            lbl88.TextAlign = ContentAlignment.MiddleLeft;
            lbl88.Tag = Options.ThemeFlag;
            SetLogicalBounds(lbl88, 14, 10, 430, 28);
            _hashesCard.Controls.Add(lbl88);

            Panel hashesDescriptionDivider = new Panel
            {
                Name = "hashesDescriptionDivider",
                BackColor = Fluent.Border,
                Location = new Point(S(18), S(256)),
                Size = new Size(S(422), S(1))
            };
            _hashesCard.Controls.Add(hashesDescriptionDivider);

            _hashesDescription = new FluentLabel
            {
                Name = "hashesDescription",
                AutoSize = false,
                Location = new Point(S(18), S(266)),
                Size = new Size(S(422), S(46)),
                Font = Fluent.Ui(8.5f),
                ForeColor = Fluent.TextSecondary,
                TextAlign = ContentAlignment.TopLeft,
                Tag = "secondary",
                Text = GetTranslationText("hashesDescription",
                    "Enabled algorithms are calculated together during one read of each file.")
            };
            _hashesCard.Controls.Add(_hashesDescription);

            _generalSettingsLabel = new FluentLabel
            {
                AutoSize = false,
                Location = new Point(S(14), S(10)),
                Size = new Size(S(338), S(28)),
                Font = Fluent.UiSemibold(11f),
                TextAlign = ContentAlignment.MiddleLeft,
                Tag = Options.ThemeFlag,
                Text = "General settings"
            };
            _generalSettingsCard.Controls.Add(_generalSettingsLabel);

            chkExplorerContextMenu = new MoonCheck
            {
                Name = "chkExplorerContextMenu",
                AutoSize = false,
                Text = GetTranslationText("chkExplorerContextMenu", "File Explorer context menu"),
                Style = CheckStyle.Switch
            };
            chkExplorerContextMenu.CheckedChanged += chkExplorerContextMenu_CheckedChanged;

            chkAutoUpdate = new MoonCheck
            {
                Name = "chkAutoUpdate",
                AutoSize = false,
                Text = GetTranslationText("chkAutoUpdate", "Check for updates on startup"),
                Style = CheckStyle.Switch
            };
            chkAutoUpdate.CheckedChanged += chkAutoUpdate_CheckedChanged;
            _optionsToolTip.SetToolTip(chkAutoUpdate, GetTranslationText("chkAutoUpdateDescription",
                "Checks quietly in the background when Hashing starts. The Update button remains available when this is turned off."));

            chkHighDpi = new MoonCheck
            {
                Name = "chkHighDpi",
                AutoSize = false,
                Text = GetTranslationText("chkHighDpi", "Enable high-DPI support"),
                Style = CheckStyle.Switch
            };
            chkHighDpi.CheckedChanged += chkHighDpi_CheckedChanged;
            _optionsToolTip.SetToolTip(chkHighDpi, GetTranslationText("dpiSupportDescription", "Improves scaling on high-resolution and multi-monitor displays. Restart Hashing to apply changes."));

            chkXXHash3 = new MoonCheck
            {
                Name = "chkXXHash3",
                AutoSize = false,
                Text = "xxHash3"
            };
            chkXXHash3.CheckedChanged += chkXXHash3_CheckedChanged;

            chkDropboxContentHash = new MoonCheck
            {
                Name = "chkDropboxContentHash",
                AutoSize = false,
                Text = GetTranslationText("hashDropboxContent", "Dropbox Content Hash")
            };
            chkDropboxContentHash.CheckedChanged += chkDropboxContentHash_CheckedChanged;

            Control[] firstHashColumn = { chkMD5, chkSHA1, chkSHA384, chkSHA32, chkSHA35, chkXXHash3 };
            Control[] secondHashColumn = { chkCRC32, chkSHA256, chkSHA512, chkSHA33, chkRIPEMD160, chkDropboxContentHash };
            for (int row = 0; row < firstHashColumn.Length; row++)
            {
                Control left = firstHashColumn[row];
                left.AutoSize = false;
                left.Font = Fluent.Ui(9.5f);
                left.SetBounds(S(18), S(48 + row * 32), S(185), S(30));
                _hashesCard.Controls.Add(left);

                if (row < secondHashColumn.Length)
                {
                    Control right = secondHashColumn[row];
                    right.AutoSize = false;
                    right.Font = Fluent.Ui(9.5f);
                    right.SetBounds(S(218), S(48 + row * 32), S(220), S(30));
                    _hashesCard.Controls.Add(right);
                }
            }

            Control[] settingsControls = { chkLower, chkCRCFormat, chkSingleInstance, chkStayOnTop, chkTray, chkHigh, chkExplorerContextMenu, chkHighDpi, chkAutoUpdate };
            for (int i = 0; i < settingsControls.Length; i++)
            {
                Control control = settingsControls[i];
                control.AutoSize = false;
                control.SetBounds(S(16), S(44 + i * 30), S(334), S(26));
                control.Font = Fluent.Ui(9.5f);
                MoonCheck toggle = control as MoonCheck;
                if (toggle != null) toggle.Style = CheckStyle.Switch;
                _generalSettingsCard.Controls.Add(control);
            }

            SetLogicalBounds(okbtn, 712, 558, 152, 34);
            okbtn.Tag = "primary";
        }

        private void UpdateAccentSwatches()
        {
            rAmethyst.SwatchColor = Options.GetAccentColor(Theme.Amethyst);
            rAmber.SwatchColor = Options.GetAccentColor(Theme.Amber);
            rRuby.SwatchColor = Options.GetAccentColor(Theme.Ruby);
            rJade.SwatchColor = Options.GetAccentColor(Theme.Jade);
            rAzurite.SwatchColor = Options.GetAccentColor(Theme.Azurite);
            rSilver.SwatchColor = Options.GetAccentColor(Theme.Silver);
        }

        private MoonRadio CreateAppearanceOption(string name, string text, int x, int width)
        {
            MoonRadio option = new MoonRadio
            {
                Name = name,
                AutoSize = false,
                Location = new Point(S(x), 0),
                Size = new Size(S(width), S(32)),
                Style = RadioStyle.Segment,
                Font = Fluent.Ui(9.5f),
                Text = text
            };
            option.CheckedChanged += appearance_CheckedChanged;
            return option;
        }

        private void appearance_CheckedChanged(object sender, EventArgs e)
        {
            RadioButton radio = sender as RadioButton;
            if (_isInitializing || radio == null || !radio.Checked)
                return;

            Options.CurrentOptions.Appearance = _appearanceSystem.Checked ? AppearanceMode.System
                : _appearanceLight.Checked ? AppearanceMode.Light
                : AppearanceMode.Dark;

            Options.InitializePalette();
            UpdateAccentSwatches();
            try
            {
                Options.ApplyTheme(this);
                Options.ApplyTheme(_main);
            }
            finally
            {
                Fluent.CompletePaletteChange();
            }

            _main.FixColor();
            SaveSettingsSafely();
        }

        private void ChangeAccentTheme(Theme theme, object sender)
        {
            if (_isInitializing)
                return;

            RadioButton radio = sender as RadioButton;
            if (radio != null && !radio.Checked)
                return;

            Options.CurrentOptions.Color = theme;
            Options.InitializePalette();
            UpdateAccentSwatches();
            Options.ApplyTheme(this);
            Options.ApplyTheme(_main);
            Fluent.CompletePaletteChange();
            _main.FixColor();
            SaveSettingsSafely();
        }

        private void LoadSettings()
        {
            switch (Options.CurrentOptions.Color)
            {
                case Theme.Amber:
                    rAmber.Checked = true;
                    break;
                case Theme.Jade:
                    rJade.Checked = true;
                    break;
                case Theme.Ruby:
                    rRuby.Checked = true;
                    break;
                case Theme.Silver:
                    rSilver.Checked = true;
                    break;
                case Theme.Azurite:
                    rAzurite.Checked = true;
                    break;
                case Theme.Amethyst:
                    rAmethyst.Checked = true;
                    break;
            }

            _appearanceSystem.Checked = Options.CurrentOptions.Appearance == AppearanceMode.System;
            _appearanceLight.Checked = Options.CurrentOptions.Appearance == AppearanceMode.Light;
            _appearanceDark.Checked = Options.CurrentOptions.Appearance == AppearanceMode.Dark;

            chkMD5.Checked = Options.CurrentOptions.HashOptions.MD5;
            chkCRC32.Checked = Options.CurrentOptions.HashOptions.CRC32;
            chkRIPEMD160.Checked = Options.CurrentOptions.HashOptions.RIPEMD160;
            chkSHA1.Checked = Options.CurrentOptions.HashOptions.SHA1;
            chkSHA256.Checked = Options.CurrentOptions.HashOptions.SHA256;
            chkSHA384.Checked = Options.CurrentOptions.HashOptions.SHA384;
            chkSHA512.Checked = Options.CurrentOptions.HashOptions.SHA512;
            chkSHA32.Checked = Options.CurrentOptions.HashOptions.SHA3_256;
            chkSHA33.Checked = Options.CurrentOptions.HashOptions.SHA3_384;
            chkSHA35.Checked = Options.CurrentOptions.HashOptions.SHA3_512;
            chkXXHash3.Checked = Options.CurrentOptions.HashOptions.XXHash3;
            chkDropboxContentHash.Checked = Options.CurrentOptions.HashOptions.DropboxContentHash;

            chkLower.Checked = Options.CurrentOptions.LowerCasing;
            chkTray.Checked = Options.CurrentOptions.TrayIcon;
            chkHigh.Checked = Options.CurrentOptions.HighPriority;
            chkCRCFormat.Checked = Options.CurrentOptions.CRC32Decimal;
            chkStayOnTop.Checked = Options.CurrentOptions.StayOnTop;
            chkSingleInstance.Checked = Options.CurrentOptions.SingleInstance;
            chkExplorerContextMenu.Checked = ShellIntegration.IsRegistered();
            chkAutoUpdate.Checked = Options.CurrentOptions.CheckForUpdatesOnStartup;

            bool highDpiEnabled;
            string dpiReadError;
            if (DpiAwarenessConfiguration.TryGetEnabled(out highDpiEnabled, out dpiReadError))
            {
                chkHighDpi.Enabled = true;
                chkHighDpi.Checked = highDpiEnabled;
            }
            else
            {
                _dpiConfigurationReadError = dpiReadError;
                chkHighDpi.Enabled = false;
            }

            if (Options.CurrentOptions.LanguageCode == LanguageCode.EN) radioEnglish.Checked = true;
            if (Options.CurrentOptions.LanguageCode == LanguageCode.EL) radioHellenic.Checked = true;
            if (Options.CurrentOptions.LanguageCode == LanguageCode.CN) radioChinese.Checked = true;
            if (Options.CurrentOptions.LanguageCode == LanguageCode.DE) radioGerman.Checked = true;

        }

        private void OptionsForm_Load(object sender, EventArgs e)
        {
            if (Options.CurrentOptions.StayOnTop)
            {
                this.TopMost = true;
            }
            else
            {
                this.TopMost = false;
            }
        }

        private void okbtn_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void oceantheme_CheckedChanged(object sender, EventArgs e)
        {
            ChangeAccentTheme(Theme.Azurite, sender);
        }

        private void magmatheme_CheckedChanged(object sender, EventArgs e)
        {
            ChangeAccentTheme(Theme.Ruby, sender);
        }

        private void zergtheme_CheckedChanged(object sender, EventArgs e)
        {
            ChangeAccentTheme(Theme.Amethyst, sender);
        }

        private void carameltheme_CheckedChanged(object sender, EventArgs e)
        {
            ChangeAccentTheme(Theme.Amber, sender);
        }

        private void limetheme_CheckedChanged(object sender, EventArgs e)
        {
            ChangeAccentTheme(Theme.Jade, sender);
        }

        private void minimaltheme_CheckedChanged(object sender, EventArgs e)
        {
            ChangeAccentTheme(Theme.Silver, sender);
        }

        private void chkMD5_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.HashOptions.MD5 = chkMD5.Checked;
            HashesChanged = true;
        }

        private void chkSHA1_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.HashOptions.SHA1 = chkSHA1.Checked;
            HashesChanged = true;
        }

        private void chkSHA256_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.HashOptions.SHA256 = chkSHA256.Checked;
            HashesChanged = true;
        }

        private void chkRIPEMD160_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.HashOptions.RIPEMD160 = chkRIPEMD160.Checked;
            HashesChanged = true;
        }

        private void chkSHA512_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.HashOptions.SHA512 = chkSHA512.Checked;
            HashesChanged = true;
        }

        private void chkTray_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.TrayIcon = chkTray.Checked;
        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            if (_isInitializing)
                return;

            bool requestedPriority = chkHigh.Checked;
            string error;
            ProcessPriorityClass priority = requestedPriority ? ProcessPriorityClass.High : ProcessPriorityClass.Normal;
            if (Utilities.TrySetProcessPriority(priority, out error))
            {
                Options.CurrentOptions.HighPriority = requestedPriority;
                return;
            }

            _isInitializing = true;
            try
            {
                chkHigh.Checked = Options.CurrentOptions.HighPriority;
            }
            finally
            {
                _isInitializing = false;
            }

            FluentMessageBox.Show(this,
                GetTranslationText("highPriorityFailed").Replace("{ERROR}", error),
                "Hashing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }


        private void chkSHA384_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.HashOptions.SHA384 = chkSHA384.Checked;
            HashesChanged = true;
        }

        private void chkCRC32_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.HashOptions.CRC32 = chkCRC32.Checked;
            HashesChanged = true;
        }

        private void chkLower_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.LowerCasing = chkLower.Checked;
            CasingChanged = true;
        }

        private void chkCRCFormat_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.CRC32Decimal = chkCRCFormat.Checked;
            CRC32FormatChanged = true;
        }

        private void chkSingleInstance_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.SingleInstance = chkSingleInstance.Checked;
            SaveSettingsSafely();
        }

        private void chkExplorerContextMenu_CheckedChanged(object sender, EventArgs e)
        {
            if (_isInitializing || chkExplorerContextMenu == null)
                return;

            try
            {
                if (chkExplorerContextMenu.Checked)
                    ShellIntegration.RegisterContextMenu(GetTranslationText("shellContextMenuVerb"));
                else
                    ShellIntegration.UnregisterContextMenu();
            }
            catch (Exception ex)
            {
                _isInitializing = true;
                try
                {
                    chkExplorerContextMenu.Checked = ShellIntegration.IsRegistered();
                }
                finally
                {
                    _isInitializing = false;
                }

                FluentMessageBox.Show(this,
                    GetTranslationText("shellContextMenuFailed").Replace("{ERROR}", ex.Message),
                    "Hashing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void RefreshExplorerContextMenuLabel()
        {
            if (!ShellIntegration.IsRegistered())
                return;

            try
            {
                ShellIntegration.RegisterContextMenu(GetTranslationText("shellContextMenuVerb"));
            }
            catch (Exception ex)
            {
                FluentMessageBox.Show(this,
                    GetTranslationText("shellContextMenuFailed").Replace("{ERROR}", ex.Message),
                    "Hashing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void chkStayOnTop_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.StayOnTop = chkStayOnTop.Checked;
        }

        private void chkAutoUpdate_CheckedChanged(object sender, EventArgs e)
        {
            if (_isInitializing || chkAutoUpdate == null)
                return;

            Options.CurrentOptions.CheckForUpdatesOnStartup = chkAutoUpdate.Checked;
            SaveSettingsSafely();
        }

        private void chkHighDpi_CheckedChanged(object sender, EventArgs e)
        {
            if (_isInitializing || chkHighDpi == null)
                return;

            bool requestedValue = chkHighDpi.Checked;
            bool changed;
            string error;
            if (!DpiAwarenessConfiguration.TrySetEnabled(requestedValue, out changed, out error))
            {
                _isInitializing = true;
                try { chkHighDpi.Checked = !requestedValue; }
                finally { _isInitializing = false; }

                FluentMessageBox.Show(this,
                    GetTranslationText("dpiConfigUpdateFailed", "Could not update the application configuration file: {ERROR}").Replace("{ERROR}", error),
                    GetTranslationText("dpiRestartTitle", "Restart required"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!changed)
                return;

            DialogResult restart = FluentMessageBox.Show(this,
                GetTranslationText("dpiRestartPrompt", "The high-DPI setting was updated. Restart Hashing now to apply the change?"),
                GetTranslationText("dpiRestartTitle", "Restart required"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (restart != DialogResult.Yes)
                return;

            string restartError;
            if (!_main.TryRestartForDpiChange(out restartError))
            {
                FluentMessageBox.Show(this,
                    GetTranslationText("dpiRestartFailed", "Could not restart Hashing: {ERROR}").Replace("{ERROR}", restartError),
                    GetTranslationText("dpiRestartTitle", "Restart required"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void radioEnglish_Click(object sender, EventArgs e)
        {
            radioEnglish.Checked = true;
            Options.CurrentOptions.LanguageCode = LanguageCode.EN;
            SaveSettingsSafely();
            Options.LoadTranslation();
            RefreshExplorerContextMenuLabel();
            _main.Translate();
            Translate();
        }

        private void radioHellenic_Click(object sender, EventArgs e)
        {
            radioHellenic.Checked = true;
            Options.CurrentOptions.LanguageCode = LanguageCode.EL;
            SaveSettingsSafely();
            Options.LoadTranslation();
            RefreshExplorerContextMenuLabel();
            _main.Translate();
            Translate();
        }

        private void radioChinese_Click(object sender, EventArgs e)
        {
            radioChinese.Checked = true;
            Options.CurrentOptions.LanguageCode = LanguageCode.CN;
            SaveSettingsSafely();
            Options.LoadTranslation();
            RefreshExplorerContextMenuLabel();
            _main.Translate();
            Translate();
        }

        private void pictureBox86_Click(object sender, EventArgs e)
        {
            radioEnglish.PerformClick();
        }

        private void pictureBox88_Click(object sender, EventArgs e)
        {
            radioHellenic.PerformClick();
        }

        private void pictureBox7_Click(object sender, EventArgs e)
        {
            radioChinese.PerformClick();
        }

        private void chkSHA32_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.HashOptions.SHA3_256 = chkSHA32.Checked;
            HashesChanged = true;
        }

        private void chkSHA33_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.HashOptions.SHA3_384 = chkSHA33.Checked;
            HashesChanged = true;
        }

        private void chkSHA35_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.HashOptions.SHA3_512 = chkSHA35.Checked;
            HashesChanged = true;
        }

        private void chkXXHash3_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.HashOptions.XXHash3 = chkXXHash3.Checked;
            HashesChanged = true;
        }

        private void chkDropboxContentHash_CheckedChanged(object sender, EventArgs e)
        {
            Options.CurrentOptions.HashOptions.DropboxContentHash = chkDropboxContentHash.Checked;
            HashesChanged = true;
        }

        private void radioGerman_Click(object sender, EventArgs e)
        {
            radioGerman.Checked = true;
            Options.CurrentOptions.LanguageCode = LanguageCode.DE;
            SaveSettingsSafely();
            Options.LoadTranslation();
            RefreshExplorerContextMenuLabel();
            _main.Translate();
            Translate();
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            radioGerman.PerformClick();
        }
    }
}
