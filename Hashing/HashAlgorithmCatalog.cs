using System;
using System.Collections.Generic;

namespace Hashing
{
    internal static class HashAlgorithmCatalog
    {
        private static readonly string[] Names =
        {
            "MD5", "SHA1", "SHA256", "SHA384", "SHA512", "CRC32", "RIPEMD160",
            "SHA3-256", "SHA3-384", "SHA3-512", "xxHash3", "DropboxContentHash"
        };

        internal static IList<string> AllNames { get { return Array.AsReadOnly(Names); } }

        internal static bool TryCreateOptions(string name, out HashOptions options, out string canonicalName)
        {
            options = new HashOptions();
            canonicalName = null;
            string normalized = (name ?? string.Empty).Replace("_", "-").Replace(" ", string.Empty).Trim();
            if (normalized.Equals("DROPBOX", StringComparison.OrdinalIgnoreCase) ||
                normalized.Equals("DROPBOX-CONTENT-HASH", StringComparison.OrdinalIgnoreCase))
                normalized = "DROPBOXCONTENTHASH";

            foreach (string candidate in Names)
            {
                string candidateNormalized = candidate.Replace("_", "-").Replace(" ", string.Empty);
                if (!candidateNormalized.Equals(normalized, StringComparison.OrdinalIgnoreCase))
                    continue;

                canonicalName = candidate;
                switch (candidate)
                {
                    case "MD5": options.MD5 = true; break;
                    case "SHA1": options.SHA1 = true; break;
                    case "SHA256": options.SHA256 = true; break;
                    case "SHA384": options.SHA384 = true; break;
                    case "SHA512": options.SHA512 = true; break;
                    case "CRC32": options.CRC32 = true; break;
                    case "RIPEMD160": options.RIPEMD160 = true; break;
                    case "SHA3-256": options.SHA3_256 = true; break;
                    case "SHA3-384": options.SHA3_384 = true; break;
                    case "SHA3-512": options.SHA3_512 = true; break;
                    case "xxHash3": options.XXHash3 = true; break;
                    case "DropboxContentHash": options.DropboxContentHash = true; break;
                }
                return true;
            }

            options = null;
            return false;
        }

        internal static string GetValue(SumResult result, string algorithm)
        {
            if (result == null)
                return null;
            switch (algorithm)
            {
                case "MD5": return result.MD5;
                case "SHA1": return result.SHA1;
                case "SHA256": return result.SHA256;
                case "SHA384": return result.SHA384;
                case "SHA512": return result.SHA512;
                case "CRC32": return result.CRC32;
                case "RIPEMD160": return result.RIPEMD160;
                case "SHA3-256": return result.SHA3_256;
                case "SHA3-384": return result.SHA3_384;
                case "SHA3-512": return result.SHA3_512;
                case "xxHash3": return result.XXHash3;
                case "DropboxContentHash": return result.DropboxContentHash;
                default: return null;
            }
        }

        internal static string GetDisplayName(string algorithm)
        {
            return string.Equals(algorithm, "DropboxContentHash", StringComparison.Ordinal)
                ? "Dropbox Content Hash"
                : algorithm;
        }

        internal static HashOptions CreateOptions(IEnumerable<string> algorithms)
        {
            HashOptions result = new HashOptions();
            foreach (string algorithm in algorithms)
            {
                HashOptions single;
                string canonical;
                if (!TryCreateOptions(algorithm, out single, out canonical))
                    throw new ArgumentException("Unknown hash algorithm: " + algorithm, nameof(algorithms));
                result.MD5 |= single.MD5;
                result.SHA1 |= single.SHA1;
                result.SHA256 |= single.SHA256;
                result.SHA384 |= single.SHA384;
                result.SHA512 |= single.SHA512;
                result.CRC32 |= single.CRC32;
                result.RIPEMD160 |= single.RIPEMD160;
                result.SHA3_256 |= single.SHA3_256;
                result.SHA3_384 |= single.SHA3_384;
                result.SHA3_512 |= single.SHA3_512;
                result.XXHash3 |= single.XXHash3;
                result.DropboxContentHash |= single.DropboxContentHash;
            }
            return result;
        }
    }
}
