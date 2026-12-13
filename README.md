<p align="center">
  <img src="banner.png" alt="Hashing" />
</p>

<h1 align="center">Hashing</h1>

<p align="center">
  A Windows utility for calculating, comparing, and verifying file hashes.
</p>

<p align="center">
  <a href="https://github.com/hellzerg/hashing/releases/download/4.4/Hashing.exe">
    <img src="download-button.png" alt="Download Hashing from GitHub Releases" />
  </a>
</p>

## Features

Hashing brings batch file hashing, checksum comparison, duplicate detection, and integrity tools together in one desktop application.

### 12 hash algorithms

Choose the algorithms you need and calculate several hashes for each file:

| Category | Algorithms |
| --- | --- |
| MD / SHA | MD5, SHA-1, SHA-256, SHA-384, SHA-512 |
| Other cryptographic hashes | RIPEMD-160, SHA3-256, SHA3-384, SHA3-512 |
| Checksums and fast hashes | CRC32, xxHash3 (64-bit) |
| Cloud interoperability | Dropbox Content Hash |

- **Single-pass processing:** all enabled algorithms process the same sequential file read instead of reading the file separately for each hash.
- **Large-file friendly:** files are streamed through a fixed-size buffer rather than loaded entirely into memory.
- **Batch input:** add multiple files, drag and drop files or folders, and enumerate folder contents recursively.
- **Progress and cancellation:** monitor the current file and cancel a running batch.
- **Configurable output:** choose the active algorithms, hexadecimal letter casing, and hexadecimal or decimal CRC32 output. SHA-256 is enabled by default on first launch.

### Compare hashes and find duplicates

- Compare calculated results against a supplied checksum and find matching files.
- Group files with matching hashes to identify duplicates.
- Filter the result list by file name, path, or hash.
- Copy the selected hash or file path with **Ctrl+C**.
- Use **Find file in Explorer** to locate the selected file on disk.

### Export, import, and verify

Export calculated results in the formats that fit your workflow:

- **JSON** with absolute paths, or **JSON (relative paths)** for portable manifests.
- **CSV** and plain **text** exports.
- Standard **MD5**, **SHA-1**, and **SHA-256** checksum files.

JSON files can be opened in either of two ways:

- **List results:** display the hashes already stored in the JSON file without recalculating them.
- **Analyze and verify:** hash the referenced files again and compare the new results with the stored values.

Relative JSON paths are resolved from the directory containing each JSON file. Move the JSON file together with its referenced folder structure to preserve those paths. Existing JSON files containing absolute paths remain supported; paths on another drive or UNC share are kept absolute when exporting.

The **Tools** menu also creates and verifies checksum manifests, including GNU and BSD formats for MD5, SHA-1, SHA-256, SHA-384, and SHA-512, SFV for CRC32, and BSD manifests for RIPEMD-160 and SHA3.

### Dropbox Content Hash

Calculate the `content_hash` used by the Dropbox API directly from a local file:

1. Split the file into 4 MiB blocks.
2. Calculate SHA-256 for each block.
3. Concatenate the binary block digests and calculate SHA-256 again.

The result is Dropbox-compatible, but it is **not** the same as a normal SHA-256 hash of the complete file. Calculation is entirely local: no Dropbox account, API token, SDK, or network request is needed. Enable **Dropbox Content Hash** in Options to calculate, compare, search, export, and verify these values.

### Online hash lookup

- Open the selected file's **SHA-256** in VirusTotal. Hashing does not upload the file; VirusTotal is opened using the calculated hash.
- Search a selected hash with **DuckDuckGo** or **Google**.

### Security tools

Available from the **Tools** menu:

- Create and verify checksum manifests.
- Inspect Authenticode signatures on files.
- Inspect certificate files and their details.
- Generate certificates.

## Support the project

<center>
<h2> ☕ Buy me a delicious espresso</h2>
</center>

If you find this tool useful, consider showing your support by [donating through PayPal](https://www.paypal.com/paypalme/supportoptimizer).

## Compatibility

- **Runtime:** .NET Framework 4.8.

## Credits

- SHA-3 implementation: [sha3.net](https://github.com/dariogriffo/sha3.net).




