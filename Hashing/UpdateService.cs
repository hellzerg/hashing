using Newtonsoft.Json.Linq;
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Hashing
{
    internal static class UpdateService
    {
        internal const string ReleasesPageUrl = "https://github.com/hellzerg/hashing/releases/latest";
        private const string LatestVersionUrl = "https://raw.githubusercontent.com/hellzerg/hashing/master/version.txt";
        private const string GitHubReleaseApiUrl = "https://api.github.com/repos/hellzerg/hashing/releases/tags/";
        private const long MaximumUpdateSize = 100L * 1024L * 1024L;

        internal static Task<string> GetLatestVersionAsync()
        {
            return Task.Run(DownloadLatestVersion);
        }

        internal static Task<string> DownloadAndVerifyUpdateAsync(string version)
        {
            return Task.Run(() => DownloadAndVerifyUpdate(version));
        }

        internal static bool TryParseVersion(string value, out Version version)
        {
            Version parsed;
            if (!Version.TryParse((value ?? string.Empty).Trim(), out parsed))
            {
                version = null;
                return false;
            }

            // Normalize 2-, 3- and 4-part versions before comparison so 4.0
            // and 4.0.0 are treated as the same release.
            version = new Version(
                parsed.Major,
                parsed.Minor,
                Math.Max(0, parsed.Build),
                Math.Max(0, parsed.Revision));
            return true;
        }

        internal static void EnsureApplicationDirectoryWritable(string applicationPath)
        {
            if (string.IsNullOrWhiteSpace(applicationPath))
                throw new ArgumentException("The application path is invalid.", nameof(applicationPath));

            string directory = Path.GetDirectoryName(Path.GetFullPath(applicationPath));
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
                throw new DirectoryNotFoundException("The application directory could not be found.");

            string testPath = Path.Combine(directory, ".hashing-update-check-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (new FileStream(testPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                }
            }
            finally
            {
                try
                {
                    if (File.Exists(testPath))
                        File.Delete(testPath);
                }
                catch
                {
                    // A failed cleanup of the empty test file must not hide the original error.
                }
            }
        }

        internal static void StartApplyUpdate(string downloadedFile, string applicationPath, int parentProcessId)
        {
            if (string.IsNullOrWhiteSpace(downloadedFile) || !File.Exists(downloadedFile))
                throw new FileNotFoundException("The verified update package could not be found.", downloadedFile);

            if (string.IsNullOrWhiteSpace(applicationPath) || !File.Exists(applicationPath))
                throw new FileNotFoundException("The current application executable could not be found.", applicationPath);

            string powerShellPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.System),
                @"WindowsPowerShell\v1.0\powershell.exe");

            if (!File.Exists(powerShellPath))
                throw new FileNotFoundException("Windows PowerShell could not be found. The update can still be downloaded manually.", powerShellPath);

            string scriptPath = Path.Combine(Path.GetTempPath(), "Hashing-ApplyUpdate-" + Guid.NewGuid().ToString("N") + ".ps1");
            string script = BuildApplyUpdateScript(downloadedFile, applicationPath, parentProcessId);
            File.WriteAllText(scriptPath, script, new UTF8Encoding(true));

            try
            {
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = powerShellPath,
                    Arguments = "-NoLogo -NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy Bypass -File \"" + scriptPath + "\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetTempPath()
                };

                using (Process updater = Process.Start(startInfo))
                {
                    if (updater == null)
                        throw new InvalidOperationException("The update helper could not be started.");

                    // A valid helper remains alive while it waits for this process to exit.
                    // Detect immediate PowerShell startup or script errors before closing Hashing.
                    if (updater.WaitForExit(1000))
                        throw new InvalidOperationException("The update helper exited before it could prepare the replacement.");
                }
            }
            catch
            {
                try { if (File.Exists(scriptPath)) File.Delete(scriptPath); }
                catch { }
                throw;
            }
        }

        private static string DownloadLatestVersion()
        {
            using (TimeoutWebClient client = CreateWebClient())
            {
                client.Headers[HttpRequestHeader.CacheControl] = "no-cache";
                string value = client.DownloadString(LatestVersionUrl);
                return (value ?? string.Empty).Trim().TrimStart('\uFEFF');
            }
        }

        private static string DownloadAndVerifyUpdate(string version)
        {
            Version parsedVersion;
            string releaseVersion = (version ?? string.Empty).Trim();
            if (!Regex.IsMatch(releaseVersion, @"^\d+(?:\.\d+){1,3}$") ||
                !TryParseVersion(releaseVersion, out parsedVersion))
            {
                throw new InvalidDataException("The published version number is invalid.");
            }

            // Keep the published component count (for example 4.1, not 4.1.0.0),
            // because GitHub release tags and asset names use the version.txt form.
            string normalizedVersion = releaseVersion;
            JObject release;
            using (TimeoutWebClient client = CreateWebClient())
            {
                client.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
                string metadata = client.DownloadString(GitHubReleaseApiUrl + Uri.EscapeDataString(normalizedVersion));
                release = JObject.Parse(metadata);
            }

            string tagName = GetString(release["tag_name"]);
            if (!string.Equals(tagName, normalizedVersion, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The GitHub release tag does not match the published version.");

            if (GetBoolean(release["draft"]) || GetBoolean(release["prerelease"]))
                throw new InvalidDataException("The published version is not a stable release.");

            string versionedAssetName = "Hashing-" + normalizedVersion + ".exe";
            JArray assets = release["assets"] as JArray;
            JObject asset = FindReleaseAsset(assets, "Hashing.exe", versionedAssetName);

            if (asset == null)
                throw new FileNotFoundException(
                    "The release does not contain the expected portable executable (Hashing.exe or " + versionedAssetName + ").");

            Uri downloadUri;
            if (!Uri.TryCreate(GetString(asset["browser_download_url"]), UriKind.Absolute, out downloadUri) ||
                !string.Equals(downloadUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(downloadUri.Host, "github.com", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("The release download URL is not a trusted HTTPS GitHub URL.");
            }

            long expectedSize = GetLong(asset["size"]);
            if (expectedSize <= 0 || expectedSize > MaximumUpdateSize)
                throw new InvalidDataException("The published update size is invalid or exceeds the 100 MB safety limit.");

            string expectedHash = GetExpectedSha256(asset, GetString(release["body"]));
            if (string.IsNullOrEmpty(expectedHash))
                throw new InvalidDataException("The release does not publish a SHA-256 checksum. Automatic installation was stopped; use the official Releases page instead.");

            string updateDirectory = Path.Combine(Path.GetTempPath(), "Hashing", "Updates");
            Directory.CreateDirectory(updateDirectory);
            string downloadPath = Path.Combine(updateDirectory, "Hashing-" + normalizedVersion + "-" + Guid.NewGuid().ToString("N") + ".exe");

            try
            {
                using (TimeoutWebClient client = CreateWebClient())
                {
                    client.DownloadFile(downloadUri, downloadPath);
                }

                FileInfo downloadedInfo = new FileInfo(downloadPath);
                if (downloadedInfo.Length != expectedSize)
                    throw new InvalidDataException("The downloaded update size does not match the GitHub release metadata.");

                if (downloadedInfo.Length < 64 * 1024 || downloadedInfo.Length > MaximumUpdateSize)
                    throw new InvalidDataException("The downloaded update has an unexpected file size.");

                string actualHash = ComputeSha256(downloadPath);
                if (!FixedTimeHexEquals(expectedHash, actualHash))
                    throw new InvalidDataException("The downloaded update failed SHA-256 verification. The existing application was not changed.");

                AssemblyName updateAssembly = AssemblyName.GetAssemblyName(downloadPath);
                if (!string.Equals(updateAssembly.Name, "Hashing", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("The downloaded file is not a Hashing application executable.");

                return downloadPath;
            }
            catch
            {
                try { if (File.Exists(downloadPath)) File.Delete(downloadPath); }
                catch { }
                throw;
            }
        }

        private static JObject FindReleaseAsset(JArray assets, params string[] preferredNames)
        {
            if (assets == null || preferredNames == null)
                return null;

            // Prefer the stable asset name regardless of the order returned by GitHub.
            // Keep the versioned name as a backwards-compatible fallback.
            foreach (string preferredName in preferredNames)
            {
                foreach (JToken token in assets)
                {
                    JObject candidate = token as JObject;
                    if (candidate != null && string.Equals(
                        GetString(candidate["name"]), preferredName, StringComparison.OrdinalIgnoreCase))
                    {
                        return candidate;
                    }
                }
            }

            return null;
        }

        private static TimeoutWebClient CreateWebClient()
        {
            TimeoutWebClient client = new TimeoutWebClient();
            client.Encoding = Encoding.UTF8;
            client.Headers[HttpRequestHeader.UserAgent] = "Hashing/" + Program.GetCurrentVersionToString();
            return client;
        }

        private static string GetExpectedSha256(JObject asset, string releaseBody)
        {
            string digest = GetString(asset["digest"]);
            if (!string.IsNullOrWhiteSpace(digest))
            {
                const string prefix = "sha256:";
                if (digest.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    string value = digest.Substring(prefix.Length).Trim();
                    if (Regex.IsMatch(value, "^[A-Fa-f0-9]{64}$"))
                        return value.ToUpperInvariant();
                }
            }

            // Older GitHub releases publish the SHA-256 as a standalone line in
            // the release notes instead of exposing the asset digest API field.
            if (!string.IsNullOrEmpty(releaseBody))
            {
                Match match = Regex.Match(releaseBody, @"(?im)^\s*([a-f0-9]{64})\s*$");
                if (match.Success)
                    return match.Groups[1].Value.ToUpperInvariant();
            }

            return null;
        }

        private static string ComputeSha256(string path)
        {
            using (SHA256 algorithm = SHA256.Create())
            using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                byte[] hash = algorithm.ComputeHash(stream);
                StringBuilder builder = new StringBuilder(hash.Length * 2);
                foreach (byte value in hash)
                    builder.Append(value.ToString("X2"));
                return builder.ToString();
            }
        }

        private static bool FixedTimeHexEquals(string expected, string actual)
        {
            if (expected == null || actual == null || expected.Length != actual.Length)
                return false;

            int difference = 0;
            for (int i = 0; i < expected.Length; i++)
                difference |= char.ToUpperInvariant(expected[i]) ^ char.ToUpperInvariant(actual[i]);
            return difference == 0;
        }

        private static string BuildApplyUpdateScript(string downloadedFile, string applicationPath, int parentProcessId)
        {
            string target = PowerShellLiteral(Path.GetFullPath(applicationPath));
            string download = PowerShellLiteral(Path.GetFullPath(downloadedFile));
            string releasePage = PowerShellLiteral(ReleasesPageUrl);
            string script = @"
$ErrorActionPreference = 'Stop'
$parentId = " + parentProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture) + @"
$targetPath = " + target + @"
$downloadPath = " + download + @"
$releasePage = " + releasePage + @"
$targetDirectory = [System.IO.Path]::GetDirectoryName($targetPath)
$targetName = [System.IO.Path]::GetFileNameWithoutExtension($targetPath)
$targetExtension = [System.IO.Path]::GetExtension($targetPath)
$stagedPath = $targetPath + '.new-' + [Guid]::NewGuid().ToString('N')
$rollbackPath = $targetPath + '.rollback-' + [Guid]::NewGuid().ToString('N')
$backupPath = Join-Path $targetDirectory ($targetName + '.previous' + $targetExtension)
$backupTempPath = $backupPath + '.tmp-' + [Guid]::NewGuid().ToString('N')
$targetConfigPath = $targetPath + '.config'
$backupConfigPath = $backupPath + '.config'
$backupConfigTempPath = $backupConfigPath + '.tmp-' + [Guid]::NewGuid().ToString('N')
$startedProcess = $null
try {
    $waitUntil = (Get-Date).AddSeconds(90)
    while (Get-Process -Id $parentId -ErrorAction SilentlyContinue) {
        if ((Get-Date) -ge $waitUntil) {
            throw 'Hashing did not close within the expected time.'
        }
        Start-Sleep -Milliseconds 250
    }

    if (!(Test-Path -LiteralPath $targetPath -PathType Leaf)) {
        throw 'The installed Hashing executable could not be found.'
    }
    if (!(Test-Path -LiteralPath $downloadPath -PathType Leaf)) {
        throw 'The verified update package could not be found.'
    }

    # Keep one immediately previous executable beside the installation so the
    # update never permanently discards the version the user had before updating.
    [System.IO.File]::Copy($targetPath, $backupTempPath, $false)
    if (Test-Path -LiteralPath $backupPath) {
        Remove-Item -LiteralPath $backupPath -Force
    }
    [System.IO.File]::Move($backupTempPath, $backupPath)

    # Keep the matching application configuration beside the previous executable.
    if (Test-Path -LiteralPath $targetConfigPath -PathType Leaf) {
        [System.IO.File]::Copy($targetConfigPath, $backupConfigTempPath, $false)
        if (Test-Path -LiteralPath $backupConfigPath) {
            Remove-Item -LiteralPath $backupConfigPath -Force
        }
        [System.IO.File]::Move($backupConfigTempPath, $backupConfigPath)
    }
    elseif (Test-Path -LiteralPath $backupConfigPath) {
        Remove-Item -LiteralPath $backupConfigPath -Force
    }

    [System.IO.File]::Copy($downloadPath, $stagedPath, $false)
    [System.IO.File]::Move($targetPath, $rollbackPath)
    try {
        [System.IO.File]::Move($stagedPath, $targetPath)
    }
    catch {
        if (!(Test-Path -LiteralPath $targetPath) -and (Test-Path -LiteralPath $rollbackPath)) {
            [System.IO.File]::Move($rollbackPath, $targetPath)
        }
        throw
    }

    $startedProcess = Start-Process -FilePath $targetPath -WorkingDirectory $targetDirectory -PassThru
    Start-Sleep -Seconds 4
    $startedProcess.Refresh()
    if ($startedProcess.HasExited) {
        throw 'The updated application exited immediately after launch.'
    }

    Remove-Item -LiteralPath $rollbackPath -Force -ErrorAction SilentlyContinue
    # Keep $backupPath as the user's one-version rollback copy.
    Remove-Item -LiteralPath $downloadPath -Force -ErrorAction SilentlyContinue
}
catch {
    $message = 'Hashing could not complete the update.' + [Environment]::NewLine + [Environment]::NewLine + $_.Exception.Message
    try {
        if (Test-Path -LiteralPath $rollbackPath) {
            if (Test-Path -LiteralPath $targetPath) {
                Remove-Item -LiteralPath $targetPath -Force
            }
            [System.IO.File]::Move($rollbackPath, $targetPath)
        }
        elseif (!(Test-Path -LiteralPath $targetPath) -and (Test-Path -LiteralPath $backupPath)) {
            [System.IO.File]::Copy($backupPath, $targetPath, $false)
        }
    }
    catch {
        $message += [Environment]::NewLine + [Environment]::NewLine + 'Automatic rollback also failed: ' + $_.Exception.Message
    }

    try {
        Add-Type -AssemblyName System.Windows.Forms
        [System.Windows.Forms.MessageBox]::Show($message + [Environment]::NewLine + [Environment]::NewLine + 'The official release page will now open for manual installation.', 'Hashing update', [System.Windows.Forms.MessageBoxButtons]::OK, [System.Windows.Forms.MessageBoxIcon]::Warning) | Out-Null
    }
    catch { }
    try { Start-Process -FilePath $releasePage }
    catch { }
}
finally {
    Remove-Item -LiteralPath $stagedPath -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $backupTempPath -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $backupConfigTempPath -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $downloadPath -Force -ErrorAction SilentlyContinue
    Remove-Item -LiteralPath $MyInvocation.MyCommand.Path -Force -ErrorAction SilentlyContinue
}
";
            return script;
        }

        private static string PowerShellLiteral(string value)
        {
            return "'" + (value ?? string.Empty).Replace("'", "''") + "'";
        }

        private static string GetString(JToken token)
        {
            return token == null || token.Type == JTokenType.Null ? string.Empty : token.Value<string>();
        }

        private static bool GetBoolean(JToken token)
        {
            return token != null && token.Type != JTokenType.Null && token.Value<bool>();
        }

        private static long GetLong(JToken token)
        {
            long value;
            return token != null && long.TryParse(token.ToString(), out value) ? value : 0L;
        }

        private sealed class TimeoutWebClient : WebClient
        {
            protected override WebRequest GetWebRequest(Uri address)
            {
                WebRequest request = base.GetWebRequest(address);
                request.Timeout = 15000;

                HttpWebRequest httpRequest = request as HttpWebRequest;
                if (httpRequest != null)
                {
                    httpRequest.ReadWriteTimeout = 30000;
                    httpRequest.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
                }

                return request;
            }
        }
    }
}
