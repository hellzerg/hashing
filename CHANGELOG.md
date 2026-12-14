## [4.5] - 2026-12-14
- Improved: Certificate inspector now is more friendly
- Improved: Overall performance

## [4.4] - 2026-12-13
- Improved: Updater is now non-obtrusive
- Fixed: Translations

## [4.3] - 2026-12-12
- Fix: Crash when opening Options

## [4.2] - 2026-12-12
- New: Enable DPI-support v2 in Options
- New: Quick actions added in Certificate Generator
- Improved: Context menu action names

## [4.1] - 2026-11-29
- New: a command-line interface for hashing files, verifying manifests, and comparing directories.
- New: directory comparison to identify modified, missing, additional, and identical files.
- New: .hashingignore support to exclude files and folders from hashing and comparison.
- New: Dropbox Content Hash support for verifying files against Dropbox metadata.
- New: optional relative paths when exporting JSON manifests.
- New: automatic update notifications with an option to download and install new releases.
- New: xxHash3 as an additional hashing algorithm.

## [4.0] - 2026-11-24
- New: Complete visual overhaul
- New: Certificate inspector
- New: Certificate generator
- New: Authenticode signature check
- New: Add Hashing to context-menu
- Improved: Checksum export results
- Improved: Boost performance when calculating in parallel

## [3.7] - 2023-01-06
- New: German full localization

## [3.6] - 2023-01-06
- Hotfix: DPI scaling now works properly
- Security: Newtonsoft.JSON updated to latest version

## [3.5] - 2022-10-19
- New: Show File request in Find Identicals (#24)
- Security: Newtonsoft.JSON and CRC32.NET updated to latest version
- Hotfix: Much faster list rendering after hash calculation (#23)

## [3.4] - 2022-02-15
- Hotfix: Propely show files (#20)
- Hotfix: Stuck on calculating when dropping an empty folder

## [3.3] - 2022-02-13
- New: Filter sums list
- Hotfix: Horizontal scrolling not working in main form

## [3.2] - 2022-02-12
- Hotfix: Some issues rendering chinese/korean characters properly (#19)

## [3.1] - 2022-02-08
- New: SHA3-256, SHA3-384, SHA3-512 algorithms support (#18)

## [3.0] - 2022-02-01
- New: Quickly change hashing algorithms by right-clicking
- Improved: Visuals and eye-candies
- Improved: Code refactoring

## [2.8] - 2022-01-29
- Hotfix: Can't change theme and language at the same time (#16)
- Hotfix: Updated translation for Chinese (#16)

## [2.7] - 2022-01-28
- New: Multilingual support (starting with Hellenic and Chinese)

## [2.6] - 2022-01-23
- Improved: Listing JSON file summaries (#14)

## [2.5] - 2022-01-22
- New: Listing JSON file summaries (#13)
- New: Auto-updater is now available
- Hotfix: Stuck on calculating when analyzing corrupted JSON file (#13)
- Hotfix: Ignores disabled hashes when saving results

## [2.4] - 2021-10-05
- Necessary hotfixes and cosmetic changes

## [2.3] - 2021-09-13
- New: Implemented simple progress and Cancel feature (#5)
- New: Show time elapsed and total size evaluated in titlebar

## [2.2] - 2021-09-12
- Fixed: Grouping all identical files bug (#12)
- New: Search hash with DuckDuckGo and Google option
- New: Keep window location and size
- New: Beautiful colorized UI

## [2.1] - 2018-05-18
- Added option for single-instance
- Added option for staying always on top
- Added file browser for adding files/folders
- Added functionality to analyze JSON files
- Prompt to enable SHA256 when clicking on VirusTotal, if disabled
- For security reasons VirusTotal will now work only with SHA256
- Added: Check for new versions

## [2.0] - 2017-12-19
- Added option to convert CRC32 to decimal
- Open in VirusTotal support added
- Keep active hash in Compare window

## [1.9] - 2017-12-12
- Another minor bug fix

## [1.8] - 2017-11-29
- Minor bug fix when re-calculating sums

## [1.7] - 2017-11-23
- Added support for CRC32 hash algorithm
- Added option for lower character casing
- Performance improvements
- Tons of major bug fixes
- Several visual changes & bug fixes

## [1.6] - 2017-09-15
- Added support for SHA384 & SHA512 hash algorithms
- Added ability to compare files against expected hash sums
- Now you can choose which hashes you want to calculate
- Added option to close it to tray icon
- Added option to enable process high priority

## [1.5] - 2017-04-03
- Minor bug fixes

## [1.4] - 2017-02-24
- 2GB file calculation limit removed

## [1.3] - 2017-02-17
- Cosmetic changes

## [1.2] - 2016-12-14
- Performance improvements

## [1.1] - 2016-12-05
- Major bug fixes

## [1.0] - 2016-11-24
- Initial release



## UI and update improvements

- Fixed directory comparison folder-picker sizing and alignment.
- Replaced the native algorithm ComboBox with the existing Fluent `MoonSelect` control.
- Added a non-blocking startup update check with a Fluent prompt linking to official GitHub Releases.
- Replaced automatic executable download/replacement with an explicit browser hand-off.
