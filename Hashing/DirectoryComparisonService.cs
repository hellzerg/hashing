using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace Hashing
{
    internal enum DirectoryEntryStatus
    {
        Identical,
        Modified,
        LeftOnly,
        RightOnly,
        Error
    }

    internal sealed class DirectoryComparisonItem
    {
        internal string RelativePath;
        internal string LeftPath;
        internal string RightPath;
        internal long? LeftLength;
        internal long? RightLength;
        internal string SourceHash;
        internal string ComparisonHash;
        internal string Details;
        internal DirectoryEntryStatus Status;
    }

    internal sealed class DirectoryComparisonProgress
    {
        internal string Message;
        internal int Current;
        internal int Total;
    }

    internal sealed class DirectoryComparisonResult
    {
        internal readonly List<DirectoryComparisonItem> Items = new List<DirectoryComparisonItem>();
        internal readonly List<string> Errors = new List<string>();
        internal string Algorithm;
        internal int ScannedLeft;
        internal int ScannedRight;
        internal int IgnoredLeft;
        internal int IgnoredRight;
        internal int ScanErrorCount;
        internal int SkippedReparseDirectories;

        internal int Count(DirectoryEntryStatus status)
        {
            return Items.Count(item => item.Status == status);
        }
    }

    internal static class DirectoryComparisonService
    {
        internal static DirectoryComparisonResult Compare(
            string leftDirectory,
            string rightDirectory,
            string algorithm,
            bool useIgnoreFiles,
            CancellationToken cancellationToken,
            IProgress<DirectoryComparisonProgress> progress,
            ISet<string> excludedPaths = null)
        {
            if (string.IsNullOrWhiteSpace(leftDirectory))
                throw new ArgumentException("The left directory is required.", nameof(leftDirectory));
            if (string.IsNullOrWhiteSpace(rightDirectory))
                throw new ArgumentException("The right directory is required.", nameof(rightDirectory));
            if (!Directory.Exists(leftDirectory))
                throw new DirectoryNotFoundException("The left directory does not exist: " + leftDirectory);
            if (!Directory.Exists(rightDirectory))
                throw new DirectoryNotFoundException("The right directory does not exist: " + rightDirectory);

            HashOptions hashOptions;
            string canonicalAlgorithm;
            if (!HashAlgorithmCatalog.TryCreateOptions(algorithm, out hashOptions, out canonicalAlgorithm))
                throw new ArgumentException("Unsupported hash algorithm: " + algorithm, nameof(algorithm));

            string leftRoot = Path.GetFullPath(leftDirectory);
            string rightRoot = Path.GetFullPath(rightDirectory);
            if (PathUtilities.IsSameOrChildPath(leftRoot, rightRoot) ||
                PathUtilities.IsSameOrChildPath(rightRoot, leftRoot))
                throw new ArgumentException("Select two separate directories. The selected directories must not be the same or nested inside one another.");

            Report(progress, ToolText.Get("directoryCompareScanningSource", "Scanning source directory..."), 0, 0);
            FileScanResult leftScan = FileScanService.Enumerate(new[] { leftRoot }, true, useIgnoreFiles, cancellationToken, excludedPaths);
            cancellationToken.ThrowIfCancellationRequested();
            Report(progress, ToolText.Get("directoryCompareScanningTarget", "Scanning comparison directory..."), 0, 0);
            FileScanResult rightScan = FileScanService.Enumerate(new[] { rightRoot }, true, useIgnoreFiles, cancellationToken, excludedPaths);
            cancellationToken.ThrowIfCancellationRequested();

            DirectoryComparisonResult result = new DirectoryComparisonResult
            {
                Algorithm = canonicalAlgorithm,
                ScannedLeft = leftScan.Files.Count,
                ScannedRight = rightScan.Files.Count,
                IgnoredLeft = leftScan.IgnoredFiles + leftScan.IgnoredDirectories,
                IgnoredRight = rightScan.IgnoredFiles + rightScan.IgnoredDirectories,
                ScanErrorCount = leftScan.ErrorCount + rightScan.ErrorCount,
                SkippedReparseDirectories = leftScan.SkippedReparseDirectories + rightScan.SkippedReparseDirectories
            };
            result.Errors.AddRange(leftScan.Errors.Select(error => "Source: " + error));
            result.Errors.AddRange(rightScan.Errors.Select(error => "Comparison: " + error));

            int mappingErrorsBefore = result.Errors.Count;
            Dictionary<string, FileEntry> leftFiles = BuildFileMap(leftRoot, leftScan.Files, result.Errors, "Source", cancellationToken);
            Dictionary<string, FileEntry> rightFiles = BuildFileMap(rightRoot, rightScan.Files, result.Errors, "Comparison", cancellationToken);
            result.ScanErrorCount += result.Errors.Count - mappingErrorsBefore;
            List<string> commonPaths = leftFiles.Keys.Intersect(rightFiles.Keys, StringComparer.OrdinalIgnoreCase)
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToList();

            int total = commonPaths.Count;
            for (int i = 0; i < commonPaths.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string relative = commonPaths[i];
                FileEntry left = leftFiles[relative];
                FileEntry right = rightFiles[relative];

                DirectoryComparisonItem item = new DirectoryComparisonItem
                {
                    RelativePath = relative,
                    LeftPath = left.Path,
                    RightPath = right.Path,
                    LeftLength = left.Length,
                    RightLength = right.Length
                };

                if (left.Length != right.Length)
                {
                    item.Status = DirectoryEntryStatus.Modified;
                    item.Details = ToolText.Get("directoryCompareFileSizesDiffer", "File sizes differ");
                }
                else
                {
                    try
                    {
                        SumResult leftHash = Utilities.CalculateSums(left.Path, cancellationToken, hashOptions);
                        SumResult rightHash = Utilities.CalculateSums(right.Path, cancellationToken, hashOptions);
                        string leftValue = HashAlgorithmCatalog.GetValue(leftHash, canonicalAlgorithm);
                        string rightValue = HashAlgorithmCatalog.GetValue(rightHash, canonicalAlgorithm);
                        item.SourceHash = leftValue;
                        item.ComparisonHash = rightValue;
                        bool hashesMatch = string.Equals(leftValue, rightValue, StringComparison.OrdinalIgnoreCase);
                        bool identical = hashesMatch;

                        // MD5, SHA-1, CRC32 and xxHash3 are not collision-resistant. Confirm
                        // matching values byte-for-byte before reporting an exact match.
                        if (hashesMatch && IsCollisionProne(canonicalAlgorithm))
                        {
                            string comparisonError;
                            if (!Utilities.TryAreFilesIdentical(
                                new SumResult { File = left.Path },
                                new SumResult { File = right.Path },
                                cancellationToken, out identical, out comparisonError))
                                throw new IOException(comparisonError);
                        }

                        item.Status = identical ? DirectoryEntryStatus.Identical : DirectoryEntryStatus.Modified;
                        item.Details = item.Status == DirectoryEntryStatus.Identical
                            ? ToolText.Get("directoryCompareContentMatches", "Content matches")
                            : ToolText.Get("directoryCompareContentDiffers", "Content differs");
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        item.Status = DirectoryEntryStatus.Error;
                        item.Details = ex.Message;
                    }
                }

                result.Items.Add(item);
                Report(progress, string.Format(ToolText.Get("directoryCompareProgress", "Comparing {0} of {1}: {2}"),
                    i + 1, total, relative), i + 1, total);
            }

            foreach (KeyValuePair<string, FileEntry> pair in leftFiles)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (rightFiles.ContainsKey(pair.Key))
                    continue;
                result.Items.Add(new DirectoryComparisonItem
                {
                    RelativePath = pair.Key,
                    LeftPath = pair.Value.Path,
                    LeftLength = pair.Value.Length,
                    Status = DirectoryEntryStatus.LeftOnly,
                    Details = ToolText.Get("directoryCompareOnlyInSource", "Only in source directory")
                });
            }

            foreach (KeyValuePair<string, FileEntry> pair in rightFiles)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (leftFiles.ContainsKey(pair.Key))
                    continue;
                result.Items.Add(new DirectoryComparisonItem
                {
                    RelativePath = pair.Key,
                    RightPath = pair.Value.Path,
                    RightLength = pair.Value.Length,
                    Status = DirectoryEntryStatus.RightOnly,
                    Details = ToolText.Get("directoryCompareOnlyInTarget", "Only in comparison directory")
                });
            }

            result.Items.Sort((left, right) =>
            {
                int status = left.Status.CompareTo(right.Status);
                return status != 0 ? status : StringComparer.OrdinalIgnoreCase.Compare(left.RelativePath, right.RelativePath);
            });
            Report(progress, ToolText.Get("directoryCompareCompleted", "Directory comparison completed."), total, total);
            return result;
        }

        private static bool IsCollisionProne(string algorithm)
        {
            return string.Equals(algorithm, "MD5", StringComparison.Ordinal) ||
                string.Equals(algorithm, "SHA1", StringComparison.Ordinal) ||
                string.Equals(algorithm, "CRC32", StringComparison.Ordinal) ||
                string.Equals(algorithm, "xxHash3", StringComparison.Ordinal);
        }

        private static Dictionary<string, FileEntry> BuildFileMap(
            string root,
            IEnumerable<string> files,
            List<string> errors,
            string side,
            CancellationToken cancellationToken)
        {
            Dictionary<string, FileEntry> result = new Dictionary<string, FileEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (string file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    string relative = PathUtilities.NormalizeRelativePath(PathUtilities.GetRelativePath(root, file));
                    FileInfo info = new FileInfo(file);
                    if (result.ContainsKey(relative))
                    {
                        errors.Add(side + ": Multiple files resolve to the same relative path: " + relative);
                        continue;
                    }
                    result.Add(relative, new FileEntry { Path = file, Length = info.Length });
                }
                catch (Exception ex)
                {
                    errors.Add(side + ": " + file + ": " + ex.Message);
                }
            }
            return result;
        }

        private static void Report(IProgress<DirectoryComparisonProgress> progress, string message, int current, int total)
        {
            if (progress != null)
                progress.Report(new DirectoryComparisonProgress { Message = message, Current = current, Total = total });
        }

        private sealed class FileEntry
        {
            internal string Path;
            internal long Length;
        }
    }
}
