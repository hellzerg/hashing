# Security Policy

## Supported versions

Security reports are accepted for the latest published release of Hashing. Older releases are not maintained; reproduce the issue on the latest release before reporting it, where possible.

| Version | Security support |
| --- | --- |
| Latest published release | Supported |
| Older releases | Not supported; upgrade to the latest release |

The application targets .NET Framework 4.8. Its security also depends on using a supported, fully patched version of Windows and keeping the installed .NET Framework and web browser up to date.

## Reporting a vulnerability

Please **do not report suspected vulnerabilities in public GitHub issues or discussions**. Public disclosure before triage can put users at risk.

1. If GitHub's private vulnerability reporting is available for this repository, use [Report a vulnerability](https://github.com/hellzerg/hashing/security/advisories/new).
2. If private reporting is unavailable, contact the maintainer through [the GitHub project profile](https://github.com/hellzerg) and request a private channel. Do not post exploit details publicly while arranging disclosure.

Include as much of the following as you can safely provide:

- The affected Hashing version or source commit.
- Windows version, architecture, and installed .NET Framework version.
- Clear reproduction steps and the security impact you observed.
- Relevant exception messages or logs, after removing usernames, private paths, tokens, and other sensitive information.
- A minimal proof of concept, if needed to reproduce the issue safely.

Do not send private files, certificate private keys, PFX passwords, credentials, or other sensitive material unless the maintainer has arranged a safe transfer method. Please allow time for investigation and a fix before publishing details. No fixed response or resolution time is promised.

## What is in scope

Reports are relevant when they demonstrate a security impact in Hashing or its release/build process, including:

- File processing, hash calculation, or checksum verification that can be manipulated to produce an unsafe or misleading result.
- Command-line parsing, manifest handling, directory comparison, or `.hashingignore` processing that leads to unintended file access, denial of service, or another demonstrable security impact.
- JSON or checksum-manifest import/export that causes unintended file access, code execution, or other security impact.
- The in-application update mechanism or embedded dependency loading.
- Windows Explorer integration, process invocation, or certificate/Authenticode tools.
- A vulnerability in a dependency as it is used by Hashing, when a practical impact on this application can be demonstrated.

Ordinary bugs, UI issues, incorrect results without a plausible security impact, and vulnerabilities in unrelated third-party services should be reported through the normal issue tracker instead.

## Security and data handling notes

- **Hashing is local.** Calculating hashes does not upload the selected file contents to an online service. The command-line interface also performs local calculations and does not contact a remote service as part of hashing, verification, or directory comparison.
- **Ignore rules are not an access-control boundary.** `.hashingignore` only controls which paths Hashing includes in a scan. It does not prevent the application, the user, or another process from accessing excluded files. Do not use ignore rules to protect secrets or enforce permissions.
- **Review untrusted JSON manifests before verification.** The CLI `verify` command treats manifest file paths as local paths to read and hash. Absolute paths are honored, and relative paths are resolved from the manifest directory; a manifest can therefore direct Hashing to read files accessible to the current Windows user. Only verify manifests whose contents and origin you trust, or inspect the paths first.
- **Online lookups disclose the selected hash.** The VirusTotal action opens a VirusTotal page for the file's SHA-256. Google and DuckDuckGo actions submit the selected hash as a search query. These requests are made through the user's browser and are subject to the relevant provider's privacy practices.
- **Updates require explicit user confirmation.** Hashing checks version metadata over HTTPS and, after the user accepts an update prompt, downloads the matching executable from the official GitHub release. Before installation it verifies the SHA-256 checksum published by GitHub release metadata or the release notes and checks that the payload is a managed Hashing executable. A temporary PowerShell helper performs the replacement after the application exits and attempts to restore the previous executable if replacement or restart fails. The application does not update silently. Automatic installation requires write access to the application directory and Windows PowerShell; users can use the official Releases page for manual installation if automatic installation is unavailable.
- **Certificate files can contain private keys.** A generated PFX can include a private key. Store it securely, use a strong password, and share it only with intended recipients. Generated self-signed certificates are not automatically trusted by Windows or browsers.
- **A matching hash does not prove that a file is safe.** It establishes equality relative to the expected hash value; it does not establish that the source is trustworthy. MD5, SHA-1, CRC32, and xxHash3 should not be used as adversarially secure signatures or as substitutes for modern cryptographic integrity mechanisms. For general cryptographic file verification, prefer SHA-256 or stronger cryptographic hashes and obtain the expected value from a trusted source.

## Responsible disclosure

Please give the maintainer a reasonable opportunity to investigate, prepare a fix, and coordinate disclosure. Share vulnerability details publicly only after coordination, or when the maintainer has confirmed that public disclosure is appropriate.
