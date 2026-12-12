using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Windows.Forms;

namespace Hashing
{
    /// <summary>
    /// Reads and updates the WinForms .NET Framework DPI setting in the active
    /// executable configuration file. Other application settings are preserved.
    /// </summary>
    internal static class DpiAwarenessConfiguration
    {
        private const string SectionName = "System.Windows.Forms.ApplicationConfigurationSection";
        private const string SettingName = "DpiAwareness";
        private const string EnabledValue = "PerMonitorV2";

        private const string DefaultConfiguration = @"<?xml version=""1.0"" encoding=""utf-8""?>
<configuration>
  <startup>
    <supportedRuntime version=""v4.0"" sku="".NETFramework,Version=v4.8"" />
  </startup>
  <runtime>
    <AppContextSwitchOverrides value=""Switch.System.IO.BlockLongPaths=false;Switch.System.IO.UseLegacyPathHandling=false"" />
    <assemblyBinding xmlns=""urn:schemas-microsoft-com:asm.v1"">
      <dependentAssembly>
        <assemblyIdentity name=""System.Runtime.CompilerServices.Unsafe"" publicKeyToken=""b03f5f7f11d50a3a"" culture=""neutral"" />
        <bindingRedirect oldVersion=""0.0.0.0-6.0.0.0"" newVersion=""6.0.0.0"" />
      </dependentAssembly>
    </assemblyBinding>
  </runtime>
</configuration>";

        private static string ConfigurationPath
        {
            get { return Application.ExecutablePath + ".config"; }
        }

        internal static bool TryGetEnabled(out bool enabled, out string error)
        {
            enabled = false;
            error = null;

            string path = ConfigurationPath;
            if (!File.Exists(path))
                return true;

            try
            {
                XmlDocument document = LoadDocument(path);
                XmlElement setting = FindDpiSetting(document);
                enabled = setting != null &&
                    string.Equals(setting.GetAttribute("value"), EnabledValue, StringComparison.OrdinalIgnoreCase);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        internal static bool TrySetEnabled(bool enabled, out bool changed, out string error)
        {
            changed = false;
            error = null;
            string path = ConfigurationPath;
            string temporaryPath = null;

            try
            {
                XmlDocument document = File.Exists(path)
                    ? LoadDocument(path)
                    : CreateDefaultDocument();

                XmlElement root = document.DocumentElement;
                if (root == null || !string.Equals(root.Name, "configuration", StringComparison.Ordinal))
                    throw new InvalidDataException("The application configuration file has an invalid root element.");

                XmlElement section = FindSection(document);
                XmlElement setting = FindDpiSetting(document);

                if (!enabled && setting == null)
                    return true;

                if (enabled && section == null)
                    section = InsertSection(document, root);

                if (setting == null)
                {
                    setting = document.CreateElement("add");
                    setting.SetAttribute("key", SettingName);
                    AppendIndentedElement(document, section, setting, "\r\n    ", "\r\n  ");
                }

                string requestedValue = enabled ? EnabledValue : "false";
                if (string.Equals(setting.GetAttribute("value"), requestedValue, StringComparison.OrdinalIgnoreCase))
                    return true;

                setting.SetAttribute("value", requestedValue);
                changed = true;

                string directory = Path.GetDirectoryName(path);
                if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
                    throw new DirectoryNotFoundException("The application directory could not be found.");

                temporaryPath = Path.Combine(directory, Path.GetFileName(path) + "." + Guid.NewGuid().ToString("N") + ".tmp");
                SaveDocument(document, temporaryPath);

                // Validate the generated file before replacing the active configuration.
                LoadDocument(temporaryPath);

                if (File.Exists(path))
                    File.Replace(temporaryPath, path, null);
                else
                    File.Move(temporaryPath, path);

                temporaryPath = null;
                return true;
            }
            catch (Exception ex)
            {
                changed = false;
                error = ex.Message;
                return false;
            }
            finally
            {
                if (!string.IsNullOrEmpty(temporaryPath) && File.Exists(temporaryPath))
                {
                    try { File.Delete(temporaryPath); }
                    catch { }
                }
            }
        }

        private static XmlDocument CreateDefaultDocument()
        {
            XmlDocument document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
            document.LoadXml(DefaultConfiguration);
            return document;
        }

        private static XmlDocument LoadDocument(string path)
        {
            XmlDocument document = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
            XmlReaderSettings settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                IgnoreComments = false,
                IgnoreWhitespace = false,
                CloseInput = true
            };

            using (XmlReader reader = XmlReader.Create(path, settings))
                document.Load(reader);

            return document;
        }

        private static XmlElement FindSection(XmlDocument document)
        {
            XmlElement root = document.DocumentElement;
            if (root == null)
                return null;

            foreach (XmlNode child in root.ChildNodes)
            {
                XmlElement element = child as XmlElement;
                if (element != null && string.Equals(element.Name, SectionName, StringComparison.Ordinal))
                    return element;
            }

            return null;
        }

        private static XmlElement FindDpiSetting(XmlDocument document)
        {
            XmlElement section = FindSection(document);
            if (section == null)
                return null;

            foreach (XmlNode child in section.ChildNodes)
            {
                XmlElement element = child as XmlElement;
                if (element != null &&
                    string.Equals(element.Name, "add", StringComparison.Ordinal) &&
                    string.Equals(element.GetAttribute("key"), SettingName, StringComparison.OrdinalIgnoreCase))
                    return element;
            }

            return null;
        }

        private static XmlElement InsertSection(XmlDocument document, XmlElement root)
        {
            XmlElement section = document.CreateElement(SectionName);
            XmlElement runtime = null;

            foreach (XmlNode child in root.ChildNodes)
            {
                XmlElement element = child as XmlElement;
                if (element != null && string.Equals(element.Name, "runtime", StringComparison.Ordinal))
                {
                    runtime = element;
                    break;
                }
            }

            if (runtime != null)
            {
                if (!(runtime.PreviousSibling is XmlWhitespace) && !(runtime.PreviousSibling is XmlSignificantWhitespace))
                    root.InsertBefore(document.CreateWhitespace(Environment.NewLine + "  "), runtime);

                root.InsertBefore(section, runtime);
                root.InsertBefore(document.CreateWhitespace(Environment.NewLine + "  "), runtime);
            }
            else
            {
                root.AppendChild(document.CreateWhitespace(Environment.NewLine + "  "));
                root.AppendChild(section);
                root.AppendChild(document.CreateWhitespace(Environment.NewLine));
            }

            return section;
        }

        private static void AppendIndentedElement(XmlDocument document, XmlElement parent, XmlElement element, string childIndent, string parentIndent)
        {
            XmlNode trailingWhitespace = parent.LastChild;
            if (trailingWhitespace is XmlWhitespace || trailingWhitespace is XmlSignificantWhitespace)
            {
                parent.InsertBefore(document.CreateWhitespace(childIndent), trailingWhitespace);
                parent.InsertBefore(element, trailingWhitespace);
                return;
            }

            parent.AppendChild(document.CreateWhitespace(childIndent));
            parent.AppendChild(element);
            parent.AppendChild(document.CreateWhitespace(parentIndent));
        }

        private static void SaveDocument(XmlDocument document, string path)
        {
            XmlWriterSettings settings = new XmlWriterSettings
            {
                Encoding = new UTF8Encoding(true),
                Indent = false,
                OmitXmlDeclaration = false,
                NewLineHandling = NewLineHandling.None,
                CloseOutput = true
            };

            using (XmlWriter writer = XmlWriter.Create(path, settings))
                document.Save(writer);
        }
    }
}
