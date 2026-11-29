using System;
using System.Collections.Generic;
using System.IO;

namespace Hashing
{
    internal static class PathUtilities
    {
        internal static string GetRelativePath(string baseDirectory, string targetPath)
        {
            if (string.IsNullOrWhiteSpace(baseDirectory))
                throw new ArgumentException("A base directory is required.", nameof(baseDirectory));
            if (string.IsNullOrWhiteSpace(targetPath))
                throw new ArgumentException("A target path is required.", nameof(targetPath));

            string basePath = Path.GetFullPath(baseDirectory);
            string target = Path.GetFullPath(targetPath);
            string baseRoot = Path.GetPathRoot(basePath);
            string targetRoot = Path.GetPathRoot(target);
            if (string.IsNullOrEmpty(baseRoot) || string.IsNullOrEmpty(targetRoot))
                throw new IOException("A path root could not be determined.");

            if (!string.Equals(baseRoot, targetRoot, StringComparison.OrdinalIgnoreCase))
                return target;

            string[] baseSegments = GetSegments(basePath.Substring(baseRoot.Length));
            string[] targetSegments = GetSegments(target.Substring(targetRoot.Length));
            int common = 0;
            while (common < baseSegments.Length && common < targetSegments.Length &&
                string.Equals(baseSegments[common], targetSegments[common], StringComparison.OrdinalIgnoreCase))
                common++;

            List<string> relative = new List<string>();
            for (int i = common; i < baseSegments.Length; i++)
                relative.Add("..");
            for (int i = common; i < targetSegments.Length; i++)
                relative.Add(targetSegments[i]);

            return relative.Count == 0 ? "." : string.Join(Path.DirectorySeparatorChar.ToString(), relative);
        }

        internal static bool IsSameOrChildPath(string baseDirectory, string path)
        {
            string basePath = Path.GetFullPath(baseDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string fullPath = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (string.Equals(basePath, fullPath, StringComparison.OrdinalIgnoreCase))
                return true;

            string prefix = basePath + Path.DirectorySeparatorChar;
            return fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        internal static string NormalizeRelativePath(string path)
        {
            return (path ?? string.Empty).Replace(Path.AltDirectorySeparatorChar, '/').Replace(Path.DirectorySeparatorChar, '/').TrimStart('/');
        }

        private static string[] GetSegments(string path)
        {
            return path.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
        }
    }
}
