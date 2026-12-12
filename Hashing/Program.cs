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
        internal readonly static int Minor = 1;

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

            // Register and load embedded dependencies before either entry point runs.
            // The console commands use the same executable and hashing engine as the GUI.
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
                        Application.Run(new MainForm(startupFiles.ToArray(), calculateFromShell, true));
                    }
                    else if (calculateFromShell && startupFiles.Count > 0)
                    {
                        if (ShellRequestPipe.TrySend(startupFiles.ToArray()))
                            return;

                        Application.Run(new MainForm(startupFiles.ToArray(), true, false));
                    }
                    else
                    {
                        FluentMessageBox.ShowTopMost("Hashing is already running in the background!", "Information", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            else
            {
                Application.Run(new MainForm(startupFiles.ToArray(), calculateFromShell, false));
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
            // Load xxHash3's dependencies first. These resources are optional during
            // development, but all five DLLs must be present for a portable Release build.
            EmbeddedAssembly.LoadIfPresent("Hashing.EmbeddedDlls.System.Runtime.CompilerServices.Unsafe.dll", "System.Runtime.CompilerServices.Unsafe.dll");
            EmbeddedAssembly.LoadIfPresent("Hashing.EmbeddedDlls.System.Numerics.Vectors.dll", "System.Numerics.Vectors.dll");
            EmbeddedAssembly.LoadIfPresent("Hashing.EmbeddedDlls.System.Buffers.dll", "System.Buffers.dll");
            EmbeddedAssembly.LoadIfPresent("Hashing.EmbeddedDlls.System.Memory.dll", "System.Memory.dll");
            EmbeddedAssembly.LoadIfPresent("Hashing.EmbeddedDlls.System.IO.Hashing.dll", "System.IO.Hashing.dll");

            // Core dependencies are required by both the GUI and CLI.
            EmbeddedAssembly.Load("Hashing.EmbeddedDlls.Newtonsoft.Json.dll", "Newtonsoft.Json.dll");
            EmbeddedAssembly.Load("Hashing.EmbeddedDlls.Crc32.NET.dll", "Crc32.NET.dll");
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
