using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace Hashing
{
    internal sealed class FileScanResult
    {
        internal readonly List<string> Files = new List<string>();
        internal readonly List<string> Errors = new List<string>();
        internal readonly List<string> IgnoreFiles = new List<string>();
        internal int ErrorCount;
        internal int SkippedReparseDirectories;
        internal int IgnoredFiles;
        internal int IgnoredDirectories;

        internal void AddError(string path, Exception exception)
        {
            ErrorCount++;
            if (Errors.Count < 20)
                Errors.Add(path + ": " + exception.Message);
        }
    }

    internal static class FileScanService
    {
        internal static FileScanResult Enumerate(
            IEnumerable<string> inputs,
            bool recursive,
            bool useIgnoreFiles,
            CancellationToken cancellationToken,
            ISet<string> excludedPaths = null)
        {
            FileScanResult result = new FileScanResult();
            HashSet<string> seenFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> seenDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, HashingIgnore> ignoreCache = new Dictionary<string, HashingIgnore>(StringComparer.OrdinalIgnoreCase);

            foreach (string input in inputs ?? new string[0])
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(input))
                    continue;

                try
                {
                    string fullInput = Path.GetFullPath(input);
                    FileAttributes attributes = File.GetAttributes(fullInput);
                    if ((attributes & FileAttributes.Directory) == 0)
                    {
                        HashingIgnore ignore = LoadIgnoreChain(Path.GetDirectoryName(fullInput), useIgnoreFiles, ignoreCache);
                        AddFile(fullInput, ignore, result, seenFiles, excludedPaths, false);
                        AddIgnoreSources(ignore, result);
                        continue;
                    }

                    if ((attributes & FileAttributes.ReparsePoint) != 0)
                    {
                        result.SkippedReparseDirectories++;
                        continue;
                    }

                    DirectoryInfo parentInfo = Directory.GetParent(fullInput);
                    string parentDirectory = parentInfo == null ? null : parentInfo.FullName;
                    HashingIgnore inheritedIgnore = LoadIgnoreChain(parentDirectory, useIgnoreFiles, ignoreCache);
                    AddIgnoreSources(inheritedIgnore, result);
                    if (inheritedIgnore.IsIgnored(fullInput, true))
                    {
                        result.IgnoredDirectories++;
                        continue;
                    }

                    if (seenDirectories.Add(fullInput))
                        ScanDirectory(fullInput, recursive, inheritedIgnore, useIgnoreFiles,
                            result, seenFiles, seenDirectories, excludedPaths, cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    result.AddError(input, ex);
                }
            }

            return result;
        }

        private static void ScanDirectory(
            string directory,
            bool recursive,
            HashingIgnore inheritedIgnore,
            bool useIgnoreFiles,
            FileScanResult result,
            HashSet<string> seenFiles,
            HashSet<string> seenDirectories,
            ISet<string> excludedPaths,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            HashingIgnore ignore = inheritedIgnore.AddFromDirectory(directory, useIgnoreFiles);
            AddIgnoreSources(ignore, result);

            try
            {
                foreach (string file in Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    AddFile(file, ignore, result, seenFiles, excludedPaths, true);
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { result.AddError(directory, ex); }

            if (!recursive)
                return;

            try
            {
                foreach (string subDirectory in Directory.EnumerateDirectories(directory, "*", SearchOption.TopDirectoryOnly))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    try
                    {
                        FileAttributes attributes = File.GetAttributes(subDirectory);
                        if ((attributes & FileAttributes.ReparsePoint) != 0)
                        {
                            result.SkippedReparseDirectories++;
                            continue;
                        }

                        string fullDirectory = Path.GetFullPath(subDirectory);
                        if (ignore.IsIgnored(fullDirectory, true))
                        {
                            result.IgnoredDirectories++;
                            continue;
                        }

                        if (seenDirectories.Add(fullDirectory))
                            ScanDirectory(fullDirectory, recursive, ignore, useIgnoreFiles,
                                result, seenFiles, seenDirectories, excludedPaths, cancellationToken);
                    }
                    catch (OperationCanceledException) { throw; }
                    catch (Exception ex) { result.AddError(subDirectory, ex); }
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { result.AddError(directory, ex); }
        }

        private static HashingIgnore LoadIgnoreChain(
            string directory,
            bool useIgnoreFiles,
            IDictionary<string, HashingIgnore> cache)
        {
            if (!useIgnoreFiles || string.IsNullOrWhiteSpace(directory))
                return HashingIgnore.Empty;

            string fullDirectory = Path.GetFullPath(directory);
            HashingIgnore cached;
            if (cache != null && cache.TryGetValue(fullDirectory, out cached))
                return cached;

            Stack<string> directories = new Stack<string>();
            string current = fullDirectory;
            while (!string.IsNullOrEmpty(current))
            {
                directories.Push(current);
                DirectoryInfo parentDirectory = Directory.GetParent(current);
                if (parentDirectory == null || string.Equals(parentDirectory.FullName, current, StringComparison.OrdinalIgnoreCase))
                    break;
                current = parentDirectory.FullName;
            }

            HashingIgnore ignore = HashingIgnore.Empty;
            while (directories.Count > 0)
                ignore = ignore.AddFromDirectory(directories.Pop(), true);

            if (cache != null)
                cache[fullDirectory] = ignore;
            return ignore;
        }

        private static void AddFile(
            string file,
            HashingIgnore ignore,
            FileScanResult result,
            HashSet<string> seenFiles,
            ISet<string> excludedPaths,
            bool discoveredByEnumeration)
        {
            string fullPath = Path.GetFullPath(file);
            if (excludedPaths != null && excludedPaths.Contains(fullPath))
                return;

            if (discoveredByEnumeration && ignore.IsIgnoreFile(fullPath))
                return;

            if (IsIgnoredFilePath(ignore, fullPath))
            {
                result.IgnoredFiles++;
                return;
            }

            if (seenFiles.Add(fullPath))
                result.Files.Add(fullPath);
        }

        private static bool IsIgnoredFilePath(HashingIgnore ignore, string fullPath)
        {
            if (ignore.IsIgnored(fullPath, false))
                return true;

            // Explicitly selected files may bypass directory enumeration. Check their ancestors
            // too so directory-only patterns (for example, bin/) are still honored.
            string directory = Path.GetDirectoryName(fullPath);
            while (!string.IsNullOrEmpty(directory))
            {
                if (ignore.IsIgnored(directory, true))
                    return true;

                DirectoryInfo parent = Directory.GetParent(directory);
                if (parent == null || string.Equals(parent.FullName, directory, StringComparison.OrdinalIgnoreCase))
                    break;
                directory = parent.FullName;
            }
            return false;
        }

        private static void AddIgnoreSources(HashingIgnore ignore, FileScanResult result)
        {
            foreach (string path in ignore.SourceFiles)
            {
                if (!result.IgnoreFiles.Contains(path, StringComparer.OrdinalIgnoreCase))
                    result.IgnoreFiles.Add(path);
            }
        }
    }
}
