using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Hashing
{
    internal static class CommandLine
    {
        private static CancellationToken _cancellationToken = CancellationToken.None;

        internal static bool IsCommand(string[] args)
        {
            if (args == null || args.Length == 0)
                return false;

            string first = args[0];
            return IsOneOf(first, "hash", "verify", "compare", "help", "--help", "-h", "--version", "-v");
        }

        internal static int Run(string[] args)
        {
            if (args == null || args.Length == 0)
            {
                WriteUsage(Console.Out);
                return 0;
            }

            string command = args[0].ToLowerInvariant();
            if (command == "help" || command == "--help" || command == "-h")
            {
                WriteUsage(Console.Out);
                return 0;
            }
            if (command == "--version" || command == "-v")
            {
                Console.WriteLine("Hashing " + Program.GetCurrentVersionToString());
                return 0;
            }

            CancellationTokenSource cancellationSource = new CancellationTokenSource();
            ConsoleCancelEventHandler cancelHandler = delegate(object sender, ConsoleCancelEventArgs eventArgs)
            {
                eventArgs.Cancel = true;
                cancellationSource.Cancel();
            };
            _cancellationToken = cancellationSource.Token;
            bool cancelHandlerRegistered = false;
            try
            {
                Console.CancelKeyPress += cancelHandler;
                cancelHandlerRegistered = true;
            }
            catch (InvalidOperationException)
            {
                // The CLI can still run when started without an attached console;
                // it simply cannot receive an interactive Ctrl+C notification.
            }
            catch (IOException)
            {
                // Some hosts expose no console event source.
            }

            try
            {
                // The CLI uses the same streaming hash engine as the desktop application,
                // but does not load or modify the user's GUI preferences.
                Options.CurrentOptions = new SettingsJson
                {
                    LowerCasing = false,
                    CRC32Decimal = false,
                    HashOptions = new HashOptions()
                };

                switch (command)
                {
                    case "hash": return RunHash(args.Skip(1).ToArray());
                    case "verify": return RunVerify(args.Skip(1).ToArray());
                    case "compare": return RunCompare(args.Skip(1).ToArray());
                    default:
                        Console.Error.WriteLine("Unknown command: " + args[0]);
                        WriteUsage(Console.Error);
                        return 2;
                }
            }
            catch (CommandLineException ex)
            {
                Console.Error.WriteLine(ex.Message);
                Console.Error.WriteLine("Run 'Hashing.exe --help' for usage.");
                return 2;
            }
            catch (OperationCanceledException)
            {
                Console.Error.WriteLine("Operation cancelled.");
                return 1;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex.Message);
                return 3;
            }
            finally
            {
                if (cancelHandlerRegistered)
                    Console.CancelKeyPress -= cancelHandler;
                _cancellationToken = CancellationToken.None;
                cancellationSource.Dispose();
            }
        }

        private static int RunHash(string[] args)
        {
            List<string> inputs = new List<string>();
            List<string> algorithms = new List<string>();
            string format = "text";
            string outputPath = null;
            bool recursive = true;
            bool useIgnoreFiles = true;
            bool relativePaths = false;

            for (int i = 0; i < args.Length; i++)
            {
                string argument = args[i];
                if (IsOption(argument, "--algorithm", "-a"))
                    algorithms.AddRange(SplitAlgorithms(RequireValue(args, ref i, argument)));
                else if (IsOption(argument, "--format", "-f"))
                    format = RequireValue(args, ref i, argument).ToLowerInvariant();
                else if (IsOption(argument, "--output", "-o"))
                    outputPath = RequireValue(args, ref i, argument);
                else if (IsOption(argument, "--no-recursive"))
                    recursive = false;
                else if (IsOption(argument, "--recursive", "-r"))
                    recursive = true;
                else if (IsOption(argument, "--no-ignore"))
                    useIgnoreFiles = false;
                else if (IsOption(argument, "--relative-paths"))
                    relativePaths = true;
                else if (IsOption(argument, "--help", "-h"))
                {
                    WriteHashUsage(Console.Out);
                    return 0;
                }
                else if (argument.StartsWith("-", StringComparison.Ordinal))
                    throw new CommandLineException("Unknown hash option: " + argument);
                else
                    inputs.Add(argument);
            }

            if (inputs.Count == 0)
                throw new CommandLineException("Specify at least one file or directory to hash.");
            if (algorithms.Count == 0)
                algorithms.Add("SHA256");
            algorithms = algorithms.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            if (format != "text" && format != "json" && format != "csv")
                throw new CommandLineException("Unsupported output format. Use text, json or csv.");
            if (relativePaths && (format != "json" || string.IsNullOrWhiteSpace(outputPath)))
                throw new CommandLineException("--relative-paths requires --format json and --output.");

            if (!string.IsNullOrWhiteSpace(outputPath))
            {
                string fullOutputPath = Path.GetFullPath(outputPath);
                if (Directory.Exists(fullOutputPath))
                    throw new CommandLineException("The output path is an existing directory: " + fullOutputPath);
                foreach (string input in inputs)
                {
                    string fullInputPath = Path.GetFullPath(input);
                    if (File.Exists(fullInputPath) &&
                        string.Equals(fullInputPath, fullOutputPath, StringComparison.OrdinalIgnoreCase))
                        throw new CommandLineException("The output file cannot be the same as an input file: " + fullOutputPath);
                }
            }

            List<string> canonicalAlgorithms = new List<string>();
            foreach (string algorithm in algorithms)
            {
                HashOptions ignored;
                string canonical;
                if (!HashAlgorithmCatalog.TryCreateOptions(algorithm, out ignored, out canonical))
                    throw new CommandLineException("Unknown hash algorithm: " + algorithm);
                canonicalAlgorithms.Add(canonical);
            }
            HashOptions hashOptions = HashAlgorithmCatalog.CreateOptions(canonicalAlgorithms);

            ISet<string> excluded = null;
            if (!string.IsNullOrWhiteSpace(outputPath))
            {
                string fullOutputPath = Path.GetFullPath(outputPath);
                if (Directory.Exists(fullOutputPath))
                    throw new CommandLineException("The output path is an existing directory: " + fullOutputPath);
                excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    Path.GetFullPath(outputPath)
                };
            }

            FileScanResult scan = FileScanService.Enumerate(inputs, recursive, useIgnoreFiles, _cancellationToken, excluded);
            WriteScanDiagnostics(scan);
            if (scan.Files.Count == 0 && scan.ErrorCount == 0)
                Console.Error.WriteLine("No files matched the supplied paths and ignore rules.");

            List<SumResult> results = new List<SumResult>(scan.Files.Count);
            int errorCount = 0;
            for (int i = 0; i < scan.Files.Count; i++)
            {
                string file = scan.Files[i];
                try
                {
                    SumResult result = Utilities.CalculateSums(file, _cancellationToken, hashOptions);
                    results.Add(result);
                    Console.Error.WriteLine(string.Format(CultureInfo.InvariantCulture, "[{0}/{1}] {2}", i + 1, scan.Files.Count, file));
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    errorCount++;
                    Console.Error.WriteLine("ERROR " + file + ": " + ex.Message);
                }
            }

            if (results.Count == 0 && (scan.ErrorCount > 0 || errorCount > 0 || scan.SkippedReparseDirectories > 0))
                return 3;

            string output = BuildHashOutput(results, canonicalAlgorithms, format, outputPath, relativePaths);
            WriteOutput(outputPath, output);
            return scan.ErrorCount > 0 || errorCount > 0 || scan.SkippedReparseDirectories > 0 ? 3 : 0;
        }

        private static int RunVerify(string[] args)
        {
            if (args.Length == 1 && IsOption(args[0], "--help", "-h"))
            {
                WriteVerifyUsage(Console.Out);
                return 0;
            }
            if (args.Length != 1 || args[0].StartsWith("-", StringComparison.Ordinal))
                throw new CommandLineException("Usage: Hashing.exe verify <manifest.json>");

            string manifestPath = Path.GetFullPath(args[0]);
            if (!File.Exists(manifestPath))
                throw new CommandLineException("Manifest not found: " + manifestPath);

            List<FileSummary> entries;
            try
            {
                using (StreamReader reader = new StreamReader(manifestPath, true))
                    entries = JsonConvert.DeserializeObject<List<FileSummary>>(reader.ReadToEnd());
            }
            catch (Exception ex)
            {
                throw new CommandLineException("The JSON manifest could not be read: " + ex.Message);
            }
            if (entries == null || entries.Count == 0 || !entries.Any(entry => entry != null && !string.IsNullOrWhiteSpace(entry.File)))
                throw new CommandLineException("The JSON manifest does not contain any valid file entries.");

            int verified = 0;
            int mismatches = 0;
            int errors = 0;
            foreach (FileSummary entry in entries)
            {
                _cancellationToken.ThrowIfCancellationRequested();
                if (entry == null || string.IsNullOrWhiteSpace(entry.File))
                {
                    errors++;
                    Console.Error.WriteLine("INVALID: manifest entry has no file path.");
                    continue;
                }

                string filePath = ResolveManifestPath(manifestPath, entry.File);
                List<string> expectedAlgorithms = GetExpectedAlgorithms(entry);
                if (expectedAlgorithms.Count == 0)
                {
                    errors++;
                    Console.Error.WriteLine("INVALID " + entry.File + ": no expected hashes were present.");
                    continue;
                }

                if (!File.Exists(filePath))
                {
                    mismatches++;
                    Console.WriteLine("MISSING " + filePath);
                    continue;
                }

                try
                {
                    SumResult actual = Utilities.CalculateSums(filePath, _cancellationToken,
                        HashAlgorithmCatalog.CreateOptions(expectedAlgorithms));
                    List<string> differences = new List<string>();
                    foreach (string algorithm in expectedAlgorithms)
                    {
                        string expected = GetSummaryValue(entry, algorithm);
                        string value = HashAlgorithmCatalog.GetValue(actual, algorithm);
                        bool matches = string.Equals(expected, value, StringComparison.OrdinalIgnoreCase);

                        // Hashing can export CRC32 as hexadecimal or decimal depending on the
                        // user's settings. Prefer an exact hexadecimal match first; only try
                        // decimal when the exported value differs and contains digits only.
                        if (!matches && string.Equals(algorithm, "CRC32", StringComparison.Ordinal) &&
                            expected.All(char.IsDigit) && !string.IsNullOrWhiteSpace(value))
                        {
                            uint decimalValue;
                            if (uint.TryParse(expected, NumberStyles.None, CultureInfo.InvariantCulture, out decimalValue))
                                matches = decimalValue == Convert.ToUInt32(value, 16);
                        }

                        if (!matches)
                            differences.Add(HashAlgorithmCatalog.GetDisplayName(algorithm));
                    }

                    if (differences.Count == 0)
                    {
                        verified++;
                        Console.WriteLine("OK      " + filePath);
                    }
                    else
                    {
                        mismatches++;
                        Console.WriteLine("FAILED  " + filePath + " (" + string.Join(", ", differences) + ")");
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    errors++;
                    Console.Error.WriteLine("ERROR   " + filePath + ": " + ex.Message);
                }
            }

            Console.WriteLine();
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                "Verified: {0}   Mismatched/missing: {1}   Errors: {2}", verified, mismatches, errors));
            return errors > 0 ? 3 : mismatches > 0 ? 1 : 0;
        }

        private static int RunCompare(string[] args)
        {
            List<string> positional = new List<string>();
            string algorithm = "SHA256";
            string format = "text";
            string outputPath = null;
            bool useIgnoreFiles = true;
            for (int i = 0; i < args.Length; i++)
            {
                string argument = args[i];
                if (IsOption(argument, "--algorithm", "-a"))
                    algorithm = RequireValue(args, ref i, argument);
                else if (IsOption(argument, "--format", "-f"))
                    format = RequireValue(args, ref i, argument).ToLowerInvariant();
                else if (IsOption(argument, "--output", "-o"))
                    outputPath = RequireValue(args, ref i, argument);
                else if (IsOption(argument, "--no-ignore"))
                    useIgnoreFiles = false;
                else if (IsOption(argument, "--help", "-h"))
                {
                    WriteCompareUsage(Console.Out);
                    return 0;
                }
                else if (argument.StartsWith("-", StringComparison.Ordinal))
                    throw new CommandLineException("Unknown compare option: " + argument);
                else
                    positional.Add(argument);
            }

            if (positional.Count != 2)
                throw new CommandLineException("Usage: Hashing.exe compare <source-directory> <comparison-directory> [options]");
            if (format != "text" && format != "csv" && format != "json")
                throw new CommandLineException("Unsupported comparison format. Use text, json or csv.");

            HashOptions ignoredOptions;
            string canonicalAlgorithm;
            if (!HashAlgorithmCatalog.TryCreateOptions(algorithm, out ignoredOptions, out canonicalAlgorithm))
                throw new CommandLineException("Unknown hash algorithm: " + algorithm);
            algorithm = canonicalAlgorithm;

            ISet<string> excluded = null;
            if (!string.IsNullOrWhiteSpace(outputPath))
            {
                string fullOutputPath = Path.GetFullPath(outputPath);
                if (Directory.Exists(fullOutputPath))
                    throw new CommandLineException("The output path is an existing directory: " + fullOutputPath);
                excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    fullOutputPath
                };
            }

            DirectoryComparisonResult result = DirectoryComparisonService.Compare(
                positional[0], positional[1], algorithm, useIgnoreFiles, _cancellationToken,
                new ConsoleComparisonProgress(), excluded);

            foreach (string error in result.Errors)
                Console.Error.WriteLine("SCAN ERROR " + error);
            if (result.ScanErrorCount > result.Errors.Count)
                Console.Error.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "And {0} additional scan or path errors.", result.ScanErrorCount - result.Errors.Count));
            if (result.IgnoredLeft + result.IgnoredRight > 0)
                Console.Error.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "Ignored {0} files and directories using .hashingignore.", result.IgnoredLeft + result.IgnoredRight));
            if (result.SkippedReparseDirectories > 0)
                Console.Error.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "Skipped {0} reparse-point directories.", result.SkippedReparseDirectories));

            string output = BuildCompareOutput(result, format);
            WriteOutput(outputPath, output);

            bool hasDifferences = result.Items.Any(item => item.Status != DirectoryEntryStatus.Identical);
            return result.ScanErrorCount > 0 || result.Count(DirectoryEntryStatus.Error) > 0 ||
                result.SkippedReparseDirectories > 0 ? 3 : hasDifferences ? 1 : 0;
        }

        private static string BuildCompareOutput(DirectoryComparisonResult result, string format)
        {
            if (format == "json")
            {
                var report = new
                {
                    Summary = new
                    {
                        Algorithm = HashAlgorithmCatalog.GetDisplayName(result.Algorithm),
                        Identical = result.Count(DirectoryEntryStatus.Identical),
                        Modified = result.Count(DirectoryEntryStatus.Modified),
                        SourceOnly = result.Count(DirectoryEntryStatus.LeftOnly),
                        ComparisonOnly = result.Count(DirectoryEntryStatus.RightOnly),
                        Errors = result.Count(DirectoryEntryStatus.Error) + result.ScanErrorCount,
                        ScanErrorCount = result.ScanErrorCount,
                        FileErrors = result.Count(DirectoryEntryStatus.Error),
                        IgnoredSource = result.IgnoredLeft,
                        IgnoredComparison = result.IgnoredRight,
                        SkippedReparseDirectories = result.SkippedReparseDirectories
                    },
                    Items = result.Items.Select(item => new
                    {
                        Status = GetStatusName(item.Status),
                        item.RelativePath,
                        item.LeftPath,
                        item.RightPath,
                        item.LeftLength,
                        item.RightLength,
                        item.SourceHash,
                        item.ComparisonHash,
                        item.Details
                    }).ToList(),
                    ScanErrors = result.Errors
                };
                return JsonConvert.SerializeObject(report, Formatting.Indented);
            }

            StringBuilder output = new StringBuilder();
            if (format == "csv")
            {
                output.AppendLine("Algorithm,Status,Relative Path,Source Size,Comparison Size,Source Hash,Comparison Hash,Result,Source File,Comparison File");
                foreach (DirectoryComparisonItem item in result.Items)
                {
                    string[] values =
                    {
                        HashAlgorithmCatalog.GetDisplayName(result.Algorithm), GetStatusName(item.Status), item.RelativePath,
                        item.LeftLength.HasValue ? item.LeftLength.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
                        item.RightLength.HasValue ? item.RightLength.Value.ToString(CultureInfo.InvariantCulture) : string.Empty,
                        item.SourceHash, item.ComparisonHash, item.Details, item.LeftPath, item.RightPath
                    };
                    output.AppendLine(string.Join(",", values.Select(EscapeCsv)));
                }
                foreach (string error in result.Errors)
                {
                    string[] values = { HashAlgorithmCatalog.GetDisplayName(result.Algorithm), "ERROR", string.Empty,
                        string.Empty, string.Empty, string.Empty, string.Empty, error, string.Empty, string.Empty };
                    output.AppendLine(string.Join(",", values.Select(EscapeCsv)));
                }
                if (result.ScanErrorCount > result.Errors.Count)
                {
                    string[] values = { HashAlgorithmCatalog.GetDisplayName(result.Algorithm), "ERROR", string.Empty,
                        string.Empty, string.Empty, string.Empty, string.Empty,
                        string.Format(CultureInfo.InvariantCulture, "{0} additional scan or path errors not listed", result.ScanErrorCount - result.Errors.Count),
                        string.Empty, string.Empty };
                    output.AppendLine(string.Join(",", values.Select(EscapeCsv)));
                }
                return output.ToString();
            }

            output.AppendLine("Algorithm: " + HashAlgorithmCatalog.GetDisplayName(result.Algorithm));
            foreach (DirectoryComparisonItem item in result.Items)
                output.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,-12} {1}", GetStatusName(item.Status), item.RelativePath));
            foreach (string error in result.Errors)
                output.AppendLine("ERROR " + error);

            output.AppendLine();
            output.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "Identical: {0}   Modified: {1}   Source only: {2}   Comparison only: {3}   Errors: {4}",
                result.Count(DirectoryEntryStatus.Identical), result.Count(DirectoryEntryStatus.Modified),
                result.Count(DirectoryEntryStatus.LeftOnly), result.Count(DirectoryEntryStatus.RightOnly),
                result.Count(DirectoryEntryStatus.Error) + result.ScanErrorCount));
            return output.ToString();
        }

        private static string BuildHashOutput(
            List<SumResult> results,
            IList<string> algorithms,
            string format,
            string outputPath,
            bool relativePaths)
        {
            if (format == "json")
            {
                List<SumResult> jsonResults = results;
                if (relativePaths)
                {
                    string directory = Path.GetDirectoryName(Path.GetFullPath(outputPath));
                    jsonResults = results.Select(item => CloneWithPath(item,
                        PathUtilities.GetRelativePath(directory, item.File))).ToList();
                }
                return JsonConvert.SerializeObject(jsonResults, Formatting.Indented, new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore,
                    DefaultValueHandling = DefaultValueHandling.Ignore
                });
            }

            StringBuilder output = new StringBuilder();
            if (format == "csv")
            {
                List<string> headers = new List<string> { "File" };
                headers.AddRange(algorithms.Select(HashAlgorithmCatalog.GetDisplayName));
                output.AppendLine(string.Join(",", headers.Select(EscapeCsv)));
            }

            foreach (SumResult result in results)
            {
                if (format == "csv")
                {
                    List<string> values = new List<string> { result.File };
                    values.AddRange(algorithms.Select(algorithm => HashAlgorithmCatalog.GetValue(result, algorithm)));
                    output.AppendLine(string.Join(",", values.Select(EscapeCsv)));
                }
                else
                {
                    output.AppendLine("File: " + result.File);
                    foreach (string algorithm in algorithms)
                    {
                        string value = HashAlgorithmCatalog.GetValue(result, algorithm);
                        if (!string.IsNullOrWhiteSpace(value))
                            output.AppendLine(HashAlgorithmCatalog.GetDisplayName(algorithm) + ": " + value);
                    }
                    output.AppendLine();
                }
            }
            return output.ToString();
        }

        private static SumResult CloneWithPath(SumResult source, string path)
        {
            return new SumResult
            {
                File = path,
                MD5 = source.MD5,
                SHA1 = source.SHA1,
                SHA256 = source.SHA256,
                SHA384 = source.SHA384,
                SHA512 = source.SHA512,
                CRC32 = source.CRC32,
                RIPEMD160 = source.RIPEMD160,
                SHA3_256 = source.SHA3_256,
                SHA3_384 = source.SHA3_384,
                SHA3_512 = source.SHA3_512,
                XXHash3 = source.XXHash3,
                DropboxContentHash = source.DropboxContentHash
            };
        }

        private static void WriteOutput(string outputPath, string content)
        {
            if (string.IsNullOrWhiteSpace(outputPath))
            {
                Console.Write(content);
                return;
            }

            string fullPath = Path.GetFullPath(outputPath);
            string directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            string temporary = fullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(temporary, content, new UTF8Encoding(false));
                if (File.Exists(fullPath))
                    File.Replace(temporary, fullPath, null);
                else
                    File.Move(temporary, fullPath);
            }
            finally
            {
                if (File.Exists(temporary))
                    File.Delete(temporary);
            }
            Console.Error.WriteLine("Wrote " + fullPath);
        }

        private static void WriteScanDiagnostics(FileScanResult scan)
        {
            foreach (string error in scan.Errors)
                Console.Error.WriteLine("SCAN ERROR " + error);
            if (scan.ErrorCount > scan.Errors.Count)
                Console.Error.WriteLine(string.Format(CultureInfo.InvariantCulture, "And {0} additional scan errors.", scan.ErrorCount - scan.Errors.Count));
            if (scan.IgnoredFiles + scan.IgnoredDirectories > 0)
                Console.Error.WriteLine(string.Format(CultureInfo.InvariantCulture, "Ignored {0} files and directories using .hashingignore.", scan.IgnoredFiles + scan.IgnoredDirectories));
            if (scan.SkippedReparseDirectories > 0)
                Console.Error.WriteLine(string.Format(CultureInfo.InvariantCulture, "Skipped {0} reparse-point directories.", scan.SkippedReparseDirectories));
        }

        private static List<string> GetExpectedAlgorithms(FileSummary summary)
        {
            List<string> result = new List<string>();
            foreach (string algorithm in HashAlgorithmCatalog.AllNames)
            {
                if (!string.IsNullOrWhiteSpace(GetSummaryValue(summary, algorithm)))
                    result.Add(algorithm);
            }
            return result;
        }

        private static string GetSummaryValue(FileSummary summary, string algorithm)
        {
            switch (algorithm)
            {
                case "MD5": return summary.MD5;
                case "SHA1": return summary.SHA1;
                case "SHA256": return summary.SHA256;
                case "SHA384": return summary.SHA384;
                case "SHA512": return summary.SHA512;
                case "CRC32": return summary.CRC32;
                case "RIPEMD160": return summary.RIPEMD160;
                case "SHA3-256": return summary.SHA3_256;
                case "SHA3-384": return summary.SHA3_384;
                case "SHA3-512": return summary.SHA3_512;
                case "xxHash3": return summary.XXHash3;
                case "DropboxContentHash": return summary.DropboxContentHash;
                default: return null;
            }
        }

        private static string ResolveManifestPath(string manifestPath, string storedPath)
        {
            string resolved = Path.IsPathRooted(storedPath)
                ? storedPath
                : Path.Combine(Path.GetDirectoryName(manifestPath), storedPath);
            return Path.GetFullPath(resolved);
        }

        private static string[] SplitAlgorithms(string value)
        {
            return value.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(item => item.Trim()).Where(item => item.Length > 0).ToArray();
        }

        private static string RequireValue(string[] args, ref int index, string option)
        {
            if (index + 1 >= args.Length || string.IsNullOrWhiteSpace(args[index + 1]))
                throw new CommandLineException("Option " + option + " requires a value.");
            index++;
            return args[index];
        }

        private static bool IsOption(string value, params string[] aliases)
        {
            return IsOneOf(value, aliases);
        }

        private static bool IsOneOf(string value, params string[] choices)
        {
            return choices.Any(choice => string.Equals(value, choice, StringComparison.OrdinalIgnoreCase));
        }

        private static string GetStatusName(DirectoryEntryStatus status)
        {
            switch (status)
            {
                case DirectoryEntryStatus.Identical: return "IDENTICAL";
                case DirectoryEntryStatus.Modified: return "MODIFIED";
                case DirectoryEntryStatus.LeftOnly: return "SOURCE ONLY";
                case DirectoryEntryStatus.RightOnly: return "TARGET ONLY";
                case DirectoryEntryStatus.Error: return "ERROR";
                default: return status.ToString().ToUpperInvariant();
            }
        }

        private static string EscapeCsv(string value)
        {
            value = value ?? string.Empty;
            if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0)
                return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static void WriteUsage(TextWriter writer)
        {
            writer.WriteLine("Hashing " + Program.GetCurrentVersionToString());
            writer.WriteLine();
            writer.WriteLine("Usage:");
            writer.WriteLine("  Hashing.exe hash <file|directory> [...] [options]");
            writer.WriteLine("  Hashing.exe verify <manifest.json>");
            writer.WriteLine("  Hashing.exe compare <source-directory> <comparison-directory> [options]");
            writer.WriteLine("  Hashing.exe --version");
            writer.WriteLine();
            WriteHashUsage(writer);
            writer.WriteLine();
            WriteVerifyUsage(writer);
            writer.WriteLine();
            WriteCompareUsage(writer);
            writer.WriteLine();
            writer.WriteLine("Exit codes: 0 = complete success, 1 = differences/mismatches, 2 = invalid usage, 3 = I/O error or incomplete scan (including skipped linked folders).");
        }

        private static void WriteHashUsage(TextWriter writer)
        {
            writer.WriteLine("Hash options:");
            writer.WriteLine("  -a, --algorithm <names>  Comma-separated algorithms (default: SHA256)");
            writer.WriteLine("  -f, --format <format>    text, json or csv (default: text)");
            writer.WriteLine("  -o, --output <file>      Write output to a file instead of stdout");
            writer.WriteLine("  -r, --recursive          Scan directories recursively (default)");
            writer.WriteLine("      --no-recursive       Scan only the selected directory level");
            writer.WriteLine("      --no-ignore          Ignore .hashingignore files");
            writer.WriteLine("      --relative-paths     Store paths relative to the JSON output file");
            writer.WriteLine("Algorithms: " + string.Join(", ", HashAlgorithmCatalog.AllNames.Select(HashAlgorithmCatalog.GetDisplayName)));
        }

        private static void WriteVerifyUsage(TextWriter writer)
        {
            writer.WriteLine("Verify usage:");
            writer.WriteLine("  Hashing.exe verify <manifest.json>");
            writer.WriteLine("  Verify supports Hashing JSON exports, including manifests with relative paths.");
        }

        private static void WriteCompareUsage(TextWriter writer)
        {
            writer.WriteLine("Compare options:");
            writer.WriteLine("  -a, --algorithm <name>   Algorithm used for content comparison (default: SHA256)");
            writer.WriteLine("  -f, --format <format>    text, csv or json (default: text)");
            writer.WriteLine("  -o, --output <file>      Write the report to a file instead of stdout");
            writer.WriteLine("      --no-ignore          Ignore .hashingignore files");
            writer.WriteLine("Algorithms: " + string.Join(", ", HashAlgorithmCatalog.AllNames.Select(HashAlgorithmCatalog.GetDisplayName)));
        }

        private sealed class ConsoleComparisonProgress : IProgress<DirectoryComparisonProgress>
        {
            private int _lastPercent = -1;

            public void Report(DirectoryComparisonProgress value)
            {
                if (value == null || string.IsNullOrWhiteSpace(value.Message))
                    return;

                if (value.Total <= 0)
                {
                    Console.Error.WriteLine(value.Message);
                    return;
                }

                int percent = (int)Math.Min(100L, (long)value.Current * 100L / value.Total);
                if (percent == _lastPercent)
                    return;

                _lastPercent = percent;
                Console.Error.WriteLine(string.Format(CultureInfo.InvariantCulture, "[{0,3}%] {1}", percent, value.Message));
            }
        }

    }

    internal sealed class CommandLineException : Exception
    {
        internal CommandLineException(string message) : base(message) { }
    }
}
