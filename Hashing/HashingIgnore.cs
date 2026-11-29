using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Hashing
{
    /// <summary>
    /// Gitignore-style rules scoped to the directory containing each .hashingignore file.
    /// The last matching rule wins. An excluded parent directory is not traversed, matching Git's
    /// behavior that a child cannot be re-included while its parent remains excluded.
    /// </summary>
    internal sealed class HashingIgnore
    {
        internal const string FileName = ".hashingignore";

        private readonly List<Rule> _rules;
        private readonly List<string> _sourceFiles;

        private HashingIgnore(List<Rule> rules, List<string> sourceFiles)
        {
            _rules = rules;
            _sourceFiles = sourceFiles;
        }

        internal static HashingIgnore Empty
        {
            get { return new HashingIgnore(new List<Rule>(), new List<string>()); }
        }

        internal IList<string> SourceFiles { get { return _sourceFiles.AsReadOnly(); } }
        internal bool HasRules { get { return _rules.Count > 0; } }

        internal HashingIgnore AddFromDirectory(string directory, bool enabled)
        {
            if (!enabled || string.IsNullOrWhiteSpace(directory))
                return this;

            string ignorePath = Path.Combine(directory, FileName);
            if (!File.Exists(ignorePath))
                return this;

            List<Rule> rules = new List<Rule>(_rules);
            List<string> sources = new List<string>(_sourceFiles);
            string fullIgnorePath = Path.GetFullPath(ignorePath);
            if (!sources.Contains(fullIgnorePath, StringComparer.OrdinalIgnoreCase))
                sources.Add(fullIgnorePath);

            int lineNumber = 0;
            foreach (string originalLine in File.ReadAllLines(fullIgnorePath, Encoding.UTF8))
            {
                lineNumber++;
                string line = originalLine.Trim();
                if (line.Length == 0 || (line[0] == '#' && !line.StartsWith("\\#", StringComparison.Ordinal)))
                    continue;

                bool negated = line[0] == '!' && !line.StartsWith("\\!", StringComparison.Ordinal);
                if (negated)
                    line = line.Substring(1);

                if (line.StartsWith("\\#", StringComparison.Ordinal) || line.StartsWith("\\!", StringComparison.Ordinal))
                    line = line.Substring(1);

                line = line.Replace('\\', '/');
                if (line.Length == 0)
                    continue;

                bool directoryOnly = line.EndsWith("/", StringComparison.Ordinal);
                bool anchored = line.StartsWith("/", StringComparison.Ordinal);
                if (directoryOnly)
                    line = line.Substring(0, line.Length - 1);
                if (anchored)
                    line = line.Substring(1);
                line = line.TrimEnd('/');
                if (line.Length == 0)
                    continue;

                try
                {
                    rules.Add(new Rule(Path.GetFullPath(directory), line, negated, directoryOnly, anchored));
                }
                catch (ArgumentException ex)
                {
                    throw new InvalidDataException(string.Format("Invalid .hashingignore pattern at {0}:{1}: {2}", fullIgnorePath, lineNumber, ex.Message), ex);
                }
            }

            return new HashingIgnore(rules, sources);
        }

        internal bool IsIgnored(string fullPath, bool isDirectory)
        {
            bool ignored = false;
            foreach (Rule rule in _rules)
            {
                if (string.Equals(rule.BaseDirectory, fullPath, StringComparison.OrdinalIgnoreCase) ||
                    !PathUtilities.IsSameOrChildPath(rule.BaseDirectory, fullPath))
                    continue;

                string relative = PathUtilities.GetRelativePath(rule.BaseDirectory, fullPath);
                relative = PathUtilities.NormalizeRelativePath(relative);
                if (rule.IsMatch(relative, isDirectory))
                    ignored = !rule.Negated;
            }
            return ignored;
        }

        internal bool IsIgnoreFile(string fullPath)
        {
            return string.Equals(Path.GetFileName(fullPath), FileName, StringComparison.OrdinalIgnoreCase);
        }

        private sealed class Rule
        {
            internal readonly string BaseDirectory;
            internal readonly bool Negated;
            private readonly bool _directoryOnly;
            private readonly Regex _regex;
            private readonly bool _matchAnySegment;

            internal Rule(string baseDirectory, string pattern, bool negated, bool directoryOnly, bool anchored)
            {
                BaseDirectory = baseDirectory;
                Negated = negated;
                _directoryOnly = directoryOnly;
                _matchAnySegment = !anchored && pattern.IndexOf('/') < 0;
                _regex = new Regex(BuildRegex(pattern, _matchAnySegment), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
            }

            internal bool IsMatch(string relativePath, bool isDirectory)
            {
                if (_directoryOnly && !isDirectory)
                    return false;
                return _regex.IsMatch(relativePath);
            }

            private static string BuildRegex(string pattern, bool matchAnySegment)
            {
                StringBuilder regex = new StringBuilder();
                if (matchAnySegment)
                    regex.Append("(?:^|/)");
                else
                    regex.Append("^");

                for (int i = 0; i < pattern.Length; i++)
                {
                    char current = pattern[i];
                    if (current == '*')
                    {
                        bool doubleStar = i + 1 < pattern.Length && pattern[i + 1] == '*';
                        if (doubleStar)
                        {
                            i++;
                            if (i + 1 < pattern.Length && pattern[i + 1] == '/')
                            {
                                i++;
                                regex.Append("(?:.*/)?");
                            }
                            else
                            {
                                regex.Append(".*");
                            }
                        }
                        else
                        {
                            regex.Append("[^/]*");
                        }
                    }
                    else if (current == '?')
                    {
                        regex.Append("[^/]");
                    }
                    else
                    {
                        regex.Append(Regex.Escape(current.ToString()));
                    }
                }

                regex.Append(matchAnySegment ? "$" : "$");
                return regex.ToString();
            }
        }
    }
}
