using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using System.IO;
using System.Globalization;
using System.Text;
using System.Runtime.InteropServices;

namespace Hashing
{
    internal static class Program
    {
        /* VERSION PROPERTIES */
        /* DO NOT LEAVE THEM EMPTY */

        // Enter current version here
        internal readonly static int Major = 4;
        internal readonly static int Minor = 5;

        /* END OF VERSION PROPERTIES */

        internal static string GetCurrentVersionToString()
        {
            return Major.ToString(CultureInfo.InvariantCulture) + "." +
                Minor.ToString(CultureInfo.InvariantCulture);
        }

        const string _mutexGuid = @"{DEADMOON-0EFC7B9A-D7FC-437F-B4B3-0118C643FE19-HASHING}";
        internal static Mutex MUTEX;
        static bool _notRunning;

        [STAThread]
        static void Main(string[] args)
        {
            args = WaitForPreviousProcessExit(args);

            // Register the resolver first, then preload every packaged dependency before
            // either the GUI or CLI entry point starts. This keeps runtime behavior
            // deterministic and exposes missing release dependencies immediately.
            AppDomain.CurrentDomain.AssemblyResolve += new ResolveEventHandler(CurrentDomain_AssemblyResolve);
            LoadEmbeddedAssemblies();

            if (CommandLine.IsCommand(args))
            {
                ConsoleHost.AttachToParent();
                Environment.ExitCode = CommandLine.Run(args);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool calculateFromShell = false;
            List<string> startupFiles = new List<string>();
            string[] arguments = args ?? new string[0];
            for (int i = 0; i < arguments.Length; i++)
            {
                string argument = arguments[i];
                if (i == 0 && string.Equals(argument, "--calculate", StringComparison.OrdinalIgnoreCase))
                    calculateFromShell = true;
                else if (!string.IsNullOrWhiteSpace(argument))
                    startupFiles.Add(argument);
            }

            if (calculateFromShell && startupFiles.Count > 1)
            {
                HashSet<string> uniqueFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                startupFiles = startupFiles.FindAll(uniqueFiles.Add);
            }

            Options.LoadSettings();
            if (!calculateFromShell && ShellIntegration.IsRegistered())
            {
                try
                {
                    ShellIntegration.RegisterContextMenu(Options.TranslationList["shellContextMenuVerb"].ToString());
                }
                catch (Exception ex)
                {
                    Options.StartupWarnings.Add(Options.TranslationList["shellContextMenuFailed"].ToString().Replace("{ERROR}", ex.Message));
                }
            }

            if (Options.CurrentOptions.SingleInstance)
            {
                using (MUTEX = new Mutex(true, _mutexGuid, out _notRunning))
                {
                    if (_notRunning)
                    {
                        RunApplication(new MainForm(startupFiles.ToArray(), calculateFromShell, true));
                    }
                    else if (calculateFromShell && startupFiles.Count > 0)
                    {
                        if (ShellRequestPipe.TrySend(startupFiles.ToArray()))
                            return;

                        RunApplication(new MainForm(startupFiles.ToArray(), true, false));
                    }
                    else
                    {
                        FluentMessageBox.ShowTopMost("Hashing is already running in the background!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            else
            {
                RunApplication(new MainForm(startupFiles.ToArray(), calculateFromShell, false));
            }
        }


        private static string[] WaitForPreviousProcessExit(string[] args)
        {
            if (args == null || args.Length != 2 ||
                !string.Equals(args[0], "--restart-after", StringComparison.OrdinalIgnoreCase))
                return args ?? new string[0];

            int previousProcessId;
            if (!int.TryParse(args[1], NumberStyles.None, CultureInfo.InvariantCulture, out previousProcessId) || previousProcessId <= 0)
                return new string[0];

            try
            {
                using (Process previousProcess = Process.GetProcessById(previousProcessId))
                    previousProcess.WaitForExit();
            }
            catch (ArgumentException)
            {
                // The previous instance already exited before this process started waiting.
            }
            catch (InvalidOperationException)
            {
                // The process has already terminated.
            }

            return new string[0];
        }

        private static void LoadEmbeddedAssemblies()
        {
            EmbeddedAssembly.LoadAll();
        }

        private static void RunApplication(MainForm mainForm)
        {
            try
            {
                Application.Run(mainForm);
            }
            finally
            {
                // Ensure the form releases its controls before their shared GDI+ resources
                // are disposed, including when the message loop exits programmatically.
                if (mainForm != null && !mainForm.IsDisposed)
                    mainForm.Dispose();

                Fluent.DisposeCaches();
            }
        }

        static Assembly CurrentDomain_AssemblyResolve(object sender, ResolveEventArgs args)
        {
            return EmbeddedAssembly.Get(args.Name);
        }
    }

    internal static class ConsoleHost
    {
        private const uint AttachParentProcess = 0xFFFFFFFF;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(uint processId);

        internal static void AttachToParent()
        {
            // A WinExe normally has no console. Attach when invoked from cmd.exe,
            // PowerShell or a CI agent so stdout/stderr and process exit codes work.
            AttachConsole(AttachParentProcess);

            try { Console.OutputEncoding = new UTF8Encoding(false); }
            catch (IOException) { }
            catch (InvalidOperationException) { }
            catch (ArgumentException) { }

            try { Console.InputEncoding = new UTF8Encoding(false); }
            catch (IOException) { }
            catch (InvalidOperationException) { }
            catch (ArgumentException) { }

            try
            {
                Console.SetOut(new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true });
                Console.SetError(new StreamWriter(Console.OpenStandardError(), new UTF8Encoding(false)) { AutoFlush = true });
            }
            catch (IOException)
            {
                // File output remains available when the process has no attached console.
            }
            catch (InvalidOperationException)
            {
                // A GUI launch can have no standard handles; do not prevent CLI file operations.
            }
            catch (ArgumentException)
            {
                // The parent process may not have supplied valid standard handles.
            }
        }
    }
}
