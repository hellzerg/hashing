<p align="center">
   <img src="banner.png">
</p> 

## Summary: ##

Simple utility to calculate and compare hashes of multiple files
<p align="center">
	<a href="https://github.com/hellzerg/hashing/releases/download/4.0/Hashing-4.0.exe" target="_blank">
		<img src="download-button.png">
	</a>
</p> 

## Features: ##

* Multilingual support (4 languages available)
* 12 algorithms supported:
	- MD5
	- SHA1
	- SHA256
	- SHA384
	- SHA512
	- CRC32
	- RIPEMD160
	- SHA3-256
	- SHA3-384
	- SHA3-512
	- xxHash3
	- Dropbox Content Hash (Dropbox API `content_hash`)
* Choose which hashes you want to calculate
* Compare and group identical files together
* Compare multiple files against hash sums
* Search in VirusTotal (works only SHA256)
* Search hash in DuckDuckGo and Google
* Drag n' drop any number of files and folder
* Option to save hashes in JSON files using absolute or relative file paths
* Option for analyzing JSON files, resolving relative paths from each JSON file
* Option for lower character casing
* Option for decimal CRC32
* Process high priority support
* Tray icon support
* Option to stay always on top
* Single-instance support
* Fluent-inspired light, dark and system appearance modes
* Updated WinForms layout, typography, menus and high-DPI scaling
* Multi-hash processing from a single sequential file read
* Certificate inspector & generator
* Authenticode check support

<center>
<h2> ☕ Buy me a delicious espresso</h2>
</center>

If you find this tool useful, consider showing your support by [donating through PayPal](https://www.paypal.com/paypalme/supportoptimizer).

## Downloads: ##
https://github.com/hellzerg/hashing/releases

## Compatibility: ##

* .NET Framework 4.8
* Compatible with Windows 7 SP1, 8.1, 10 and 11
* Per-Monitor V2 DPI support on Windows 10 Creators Update and newer
* Works with Windows Server 2012 and newer
* Does not work with Windows XP or Vista

## Credits: ##
* Much appreciation to https://github.com/dariogriffo/sha3.net for SHA3 algorithms library


### Dropbox Content Hash

Hashing can optionally calculate Dropbox-compatible `content_hash` values locally (disabled by default). It hashes each 4 MiB block with SHA-256, concatenates the binary block digests, and hashes that concatenation with SHA-256. Empty files produce SHA-256 of an empty byte sequence. This is intentionally different from a normal SHA-256 file hash. No Dropbox account, API token, network request, or Dropbox SDK is required. Enable **Dropbox Content Hash** in Options to calculate, compare, search, and export these values.
### Portable Release dependencies

Place all seven dependency DLLs listed in [`Hashing/EmbeddedDlls/README.md`](Hashing/EmbeddedDlls/README.md) in `Hashing/EmbeddedDlls/` before building a portable Release executable. The project embeds them as managed resources and disables Copy Local for their NuGet references, so they are not required beside `Hashing.exe`. Newtonsoft.Json and Crc32.NET are required for normal application startup; the five `System.*` dependencies are required for xxHash3. The target machine still needs .NET Framework 4.8.

