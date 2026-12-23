# Release Notes

| Getting Started | Using the App | Technical Reference | Project |
|---|---|---|---|
| [Home](index.md) | [Usage Guide](Usage-Guide.md) | [Architecture](Architecture.md) | [Repository](Repository.md) |
| [Installation](Installation.md) | [Conversion Methods](Conversion-Methods.md) | [XDVDFS Technical Docs](XDVDFS-Technical-Documentation.md) | [Building from Source](Building-from-Source.md) |
| | [XISO Explorer](XISO-Explorer.md) | [Troubleshooting & FAQ](Troubleshooting-and-FAQ.md) | [**Release Notes**](Release-Notes.md) |

---

## Release Index

| Version | Date | Summary |
|:---|:---|:---|
| [3.4.0](#340) | December 2026 | Bundled Windows `chdman` primary CHD encoder with CHDSharp fallback, universal 7-Zip extraction fallback, XISOSharp 2.3.0/CHDSharp 1.7.9 updates, and deep-review reliability fixes across archives, hashing, integrity, explorer, updater and UI (1,841 tests passing) |
| [3.3.6](#336) | December 2026 | Configurable extract-xiso-compatible `.xbe` media-enable patch (on by default) across all output formats, exact `$SystemUpdate` filtering, STFS-to-CHD support, shared-read image handling, safer archive extraction, and updater hardening/review fixes (1,835 tests passing) |
| [3.3.5](#335) | December 2026 | Automatic updates: downloads the matching package, verifies SHA-256 against `SHA256SUMS.txt`, installs in place after exit and restarts on Windows (ZIP/MSI), Linux (AppImage/tar.gz) and macOS (DMG), with progress, cancel and release-page fallback (1,811 tests passing) |
| [3.3.4](#334) | December 2026 | Reliability and review patch: `.xbe` media-enable patching is disabled so conversions stay byte-identical (issue #5); locked images stay browsable; split/GOD/cloud workflows, recovery actions, explorer state, packaging and bug reporting are hardened (1,764 tests passing) |
| [3.3.3](#333) | December 2026 | Reliability patch: valid 7z archives with LZMA2 dictionaries larger than SharpCompress supports now extract through the bundled 7-Zip CLI, and Unix `EFBIG` destination limits are recognized as environmental with actionable guidance (1,732 tests passing) |
| [3.3.2](#332) | December 2026 | Archive and cleanup patch: every ISO in multi-image archives is converted, single-image outputs use the archive name, split ISO sets are read through their first part, and disconnected network drives no longer stall temporary-folder cleanup (1,725 tests passing) |
| [3.3.1](#331) | December 2026 | Reliability patch: damaged-installation engine errors are handled without unhandled-exception bug reports across browse/drag/open/navigate/split/join; vanished source paths no longer report failed original deletions; XISOSharp 2.2.0, ZArchiveSharp 1.5.0, Avalonia 12.2.1 and Serilog 4.4.2 (1,718 tests passing) |
| [3.3.0](#330) | November 2026 | Distribution release: Windows x64/ARM64 ZIP + MSI, Linux x64/ARM64 AppImage + tar.gz, macOS Apple Silicon DMG; macOS Intel retired (1,717 tests passing) |
| [3.2.3](#323) | November 2026 | Reliability patch: locked temp folders, not-ready/disconnected drives, damaged CCI reads, missing engine assemblies, and folder-scan failures stay out of automatic bug reports; joins validate `.1.iso` input; Avalonia 12.2.0, SharpCompress 0.50.12, CHDSharp 1.7.3 (1,717 tests passing) |
| [3.2.2](#322) | November 2026 | Platform update: the application and test suite target .NET 11 (`net11.0`) and C# 15, and CI/Release build on the .NET 11 SDK; no behavioural changes from 3.2.1 (1,687 tests passing) |
| [3.2.1](#321) | November 2026 | Reliability patch: STFS packages convert to XISO/CSO/CCI/ZAR, FAT32 4 GB destinations are refused up front, truncated images and CCI I/O failures stay out of bug reports, and XISOSharp 2.1.0 is adopted (1,687 tests passing) |
| [3.2.0](#320) | November 2026 | Format-complete release: CCI output, Decompress view, real conversion validation, image checksums, STFS/XBLA package support, repair/salvage, extract-all, split/join, GOD/SVOD explorer and decompression input, XBE/XDBF previews, and fixes for GOD deletion and split cloud copies (1,671 tests passing) |
| [3.1.2](#312) | October 2026 | Reliability patch: Explorer drag-and-drop no longer crashes on X11, Linux temp-space detection uses the real temp filesystem with a per-user fallback, failed extractions remove partial output, and expected I/O failures stay out of bug reports (1,512 tests passing) |
| [3.1.1](#311) | October 2026 | Reliability patch: 373 false archive reports eliminated, 7-Zip fallback for every archive format, locked and missing archives handled, documentation/wiki/Pages and bundle validation in CI (1,509 tests passing) |
| [3.1.0](#310) | October 2026 | Reliability release: game-specific Xbox archives (XMem LZX / ZIP method 21), images held open by another program, and extracted files with no registered application no longer generate bug reports; the explorer browses images while another process keeps them open; dependency, analyzer, and CI maintenance (1,494 tests passing) |
| [3.0.3](#303) | October 2026 | Reliability patch: invalid/unsupported images (CD/GD-ROM CHD, non-Xbox ISO/CSO/PS5 packages) and folder-picker failures no longer generate bug reports; drag/extract temp folders skip unwritable drives; friendlier messages for expected input problems |
| [3.0.2](#302) | October 2026 | Post-3.0.1 patch: fatal device hardware errors (`0x800701E3`) recognized as environmental, locked output/source files no longer generate bug reports, XISOSharp 1.4.2 ZAR invalid-input handling preserved |
| [3.0.1](#301) | October 2026 | Reliability patch: locked files and inaccessible Linux/macOS temp roots no longer generate bug reports; synchronous CSO/ZAR/CHD progress reporting fixes out-of-order percentages; platform-dependent tests and CI restored |
| [3.0.0](#300) | September 2026 | Cross-platform Avalonia port (Windows/Linux/macOS); CHD output, Xbox CHD integrity testing, and CHD exploration; Serilog logging with automatic bug reporting; per-file selection lists; XISO/ZAR/CSO output formats; extensive reliability and bug-fix pass (38 fixes) plus two pre-release reviews |
| [2.8.0](#280) | September 2026 | XISOSharp migration: in-process conversion, integrity testing, and exploration; external engines removed |
| [2.7.1](https://github.com/purelogiccode/XISOStudio/releases/tag/release_2.7.1) | July 2026 | Resource cleanup, cancellation, better error filtering |
| [2.7.0](https://github.com/purelogiccode/XISOStudio/releases/tag/release_2.7.0) | June 2026 | Improved ISO compatibility, disk-space detection, cancellation and performance |
| [2.6.1](https://github.com/purelogiccode/XISOStudio/releases/tag/release_2.6.1) | June 2026 | XGD1/XGD2/XGD3 partition offsets, dark-theme tooltip fix |
| [2.6.0](https://github.com/purelogiccode/XISOStudio/releases/tag/release_2.6.0) | June 2026 | 7-Zip CLI fallback, multilingual network errors, disk-space handling |

---

## 3.4.0

*December 2026*

**Bundled Windows chdman encoder, universal archive fallback, and deep-review
reliability fixes.** Windows builds now use the bundled MAME `chdman`
executable as their primary CHD encoder with CHDSharp as fallback, internal
archive extraction failures retry with the bundled 7-Zip CLI for every format,
and a full codebase review fixed data-integrity, explorer, updater and UI
issues.

### Highlights

- **Windows CHD encoding with bundled `chdman`** - `chdman.exe` and
  `chdman_arm64.exe` are included in the Windows ZIP and MSI packages and run
  with the `createdvd` preset (4096-byte hunks, `lzma,zlib,huff,flac`) as the
  primary encoder for speed. If `chdman` is missing, fails or produces an
  invalid CHD, the managed CHDSharp encoder is used as fallback. Linux and
  macOS keep using CHDSharp as their sole encoder.
- **Archive extraction fallback and safety** - bundled Windows 7-Zip updated to
  26.02. Any internal SharpCompress extraction failure now clears partial
  output and retries the bundled 7-Zip CLI for every archive format; unsafe
  entry names found before the fallback remain tracked so archives are not
  deleted as fully converted. SharpCompress entry copies observe cancellation,
  the 7-Zip process is drained after cancellation, and archive-analysis
  `NotSupportedException`/`ArgumentException` conditions stay at Information.
- **Conversion and hashing integrity** - ZAR-to-ISO conversion and ZAR copy-out
  reject truncated or oversized entries instead of silently producing partial
  data; ZAR open failures map missing/access/I/O errors correctly; malformed
  ZAR directory entries fail integrity checks; corrupt CHD read failures are
  classified as invalid input; locked STFS packages are detected through a
  share-aware probe, rejected from plain-ISO decompression and hashed through a
  write-shared package reader; empty-volume tree hashes return whole-image
  hashes; XISO and CHD audits honor cancellation; disc-layout metadata uses a
  write-shared stream; conversion/environmental file-lock failures stay at
  Information; repair and salvage forward their cancellation token.
- **Explorer and UI fixes** - image opening runs off the UI thread with
  generation/cancellation guards; environmental explorer I/O stays at
  Information; salvage writes unique `.salvaged.iso` names instead of
  overwriting previous results; split/join/repair/salvage show Cancel and a busy
  UI; expected dialog/shutdown failures no longer generate errors; the disk
  monitor no longer overwrites live progress text and clears stale network
  status; XBE preview feedback works when no image is open; temp extraction
  names reject trailing dots/spaces and console device names; open-file errors
  use OS-neutral wording; pre-operation cleanup and folder validation log at
  Information.
- **Updater and startup hardening** - logging setup failures fall back to a
  minimal logger so startup and the update helper still run; failed updates
  clean staged files and AppImage copies; failed MSI updates relaunch the
  original executable for custom non-writable folders; stale update staging
  directories are cleaned at startup; update package extraction and helper
  copy observe cancellation; duplicate startup NullReference error reporting
  is removed; temp orphan cleanup checks descendant timestamps.
- **Dependencies** - XISOSharp 2.3.0, CHDSharp 1.7.9,
  Meziantou.Analyzer 3.0.362 and `actions/upload-pages-artifact@v5`.

### Tests

- **1,841 tests passing**, InspectCode reports 0 findings, solution builds with 0 warnings.

## 3.3.6

*December 2026*

**Configurable XBE media-enable patch and deep-review fixes.** The extract-xiso-compatible
`.xbe` media-enable patch is now configurable from the Convert tab and enabled by default,
and a deep review hardened conversion validation, archive extraction, updater safety and
share-aware image handling.

### Highlights

- **Configurable `.xbe` media-enable patch (default on)** - **Apply XBE media-enable
  patch** is checked by default. Only `.xbe` files containing the exact 8-byte
  media-check pattern (`E8 CA FD FF FF 85 C0 7D`) are changed, with the final byte of
  each matching occurrence rewritten from `7D` to `EB`; `.xex` files, non-matching files
  and already-patched files are untouched. Uncheck the option for byte-identical output.
  The patch applies to XISO, ZAR, CSO, CCI and CHD conversion; decompression, repair and
  salvage never rewrite `.xbe` files. Conversion validation explicitly accepts only the
  exact deterministic patch while the option is enabled.
- **Consistent `$SystemUpdate` and ZAR handling** - skipping removes only folders named
  exactly `$SystemUpdate` at any depth, preserving folders such as `$SystemUpdateBackup`;
  ZAR uses the same filter semantics whether or not the media patch is enabled. STFS
  packages can be converted to CHD through a temporary optimized XISO.
- **Share-aware image handling** - valid ISO/CISO/CCI/ZAR/CHD/STFS images held open by a
  writer can still be decompressed, hashed, tested, explored and converted. CHD files
  use shared streams and classification through the open instance; decompression uses
  shared XisoImageSource streams and a shared ZAR reader.
- **Archive safety and reporting** - unsafe archive entry names (traversal, invalid
  characters, reserved devices, trailing dots/spaces, alternate-data-stream colons) are
  skipped with Information-level messages; encrypted/malformed SharpCompress exceptions
  are classified as input conditions; archive-info scans honor cancellation and reject
  overflowing sizes; 7-Zip fallback resolves full paths and clears partial output;
  cloud hydration distinguishes locked/missing files from provider failures.
- **Updater hardening** - manifests carry the staged payload SHA-256 and the helper
  re-verifies file payloads before applying; MSI upgrades check exit codes and use a
  timeout; portable updates roll back overwritten files on failure; cancellation/launch
  failures clean staged files; AppImage symlinks resolve to the real target and root
  paths keep their separator; Program Files installations stay MSI-managed even when
  writable; startup update checks guard against running batches and window close; the
  helper uses its own log file.
- **Diagnostics and I/O accuracy** - bug-report sink honors the reported-externally marker
  value, OS version fallback uses RuntimeInformation.OSDescription, locked-file and
  long-path deletion failures stay at Information, filesystem classifiers flatten
  aggregate/inner exception chains, Unix mount points are used for free-space/FAT32
  checks, FileMover compares mount points with platform casing rules, and CHD V1/V2
  all-zero SHA-1 values are not displayed as real digests.
- **Dependencies** - XISOSharp 2.2.1 (media-patch validation support) and
  Meziantou.Analyzer 3.0.359.

### Tests

- **1,835 tests passing**, InspectCode reports 0 findings, solution builds with 0 warnings.

## 3.3.5

*December 2026*

**Verified automatic updates.** XISO Studio can now update itself in place: it
selects the release package for the running platform and installation layout,
downloads it with progress and cancellation, verifies the published SHA-256
checksum, closes, applies the update through a detached helper and relaunches.

### Highlights

- **In-place update flow** - the startup prompt offers **Download and install it
  now?**. The shared progress area shows download percentage and preparation
  steps, and **Cancel** aborts the update without closing the application. After
  staging, the app closes and the detached helper waits for the old process to
  exit before replacing files and launching the new version.
- **Platform-appropriate packages** - Windows portable ZIP folders update in
  place; Windows MSI installs use Windows Installer with `runas` (UAC prompt);
  Linux AppImages are replaced atomically beside the existing file; Linux
  portable tar.gz folders update in place; macOS DMGs replace
  `XISO Studio.app` via `hdiutil`/`ditto`.
- **Integrity and extraction safety** - downloads use HTTPS URLs on `github.com`
  and are verified against `SHA256SUMS.txt` (size and SHA-256) while streaming
  to `<LocalAppData>/XISOStudio/updates`. ZIP/tar.gz extraction rejects path
  traversal, links and device entries; files are copied through temporary
  siblings and moved into place.
- **Safe fallback and reporting** - automatic updating is offered only for
  published single-file builds with a writable target and matching trusted
  package/checksum assets. Otherwise the app offers the release page. Failures
  are classified as environmental and logged at Information; stale update
  working folders are removed automatically.
- **Dependencies** - grouped Dependabot updates for GitHub Actions workflows
  (`configure-pages@v6`, `deploy-pages@v5`, `download-artifact@8`) and
  Meziantou.Analyzer 3.0.358.

### Tests

- **1,811 tests passing**, InspectCode reports 0 findings, solution builds with
  0 warnings.

## 3.3.4

*December 2026*

**Lossless conversion and deep-review reliability patch.** XISOSharp's optional
`.xbe` media-enable patch is disabled everywhere so converted images match
their source byte-for-byte (GitHub issue #5), and a codebase review fixed
file-handling, explorer, recovery, packaging, and reporting edge cases.

### Highlights

- **`.xbe` files are preserved (issue #5)** - `XisoLibraryScope` serializes
  XISOSharp writes and always disables `Logger.MediaEnable`. Conversions,
  decompression, repair and salvage keep `.xbe` bytes unchanged, so conversion
  validation no longer reports checksum mismatches for sources that contain the
  patch pattern.
- **Locked images remain browsable** - title metadata, optimized tags, XBE
  previews and GOD/SVOD folder resolution read with `FileShare.ReadWrite`.
  StfsSharp's path-based GOD title reader is backed by a share-aware XContent
  fallback, and explorer/directory/XBE/hash jobs use generation guards so a
  slower previous image cannot overwrite a newer one. Failed explorer loads are
  retired and cleared without affecting a newer explorer.
- **Split sets, GOD containers and cloud paths** - split `.1.iso` inputs are
  decompressed as one image and continuation parts are excluded from the
  Convert list. Cloud copies preserve split part names and GOD header/data
  layout; Replace Originals deletes every part and removes an emptied `.data`
  folder. Extensionless STFS packages convert from explicit file lists, the
  same-path guard checks the original input path, and multi-part moves reject
  destination collisions before moving anything and roll back earlier parts if
  a later move fails.
- **Explorer and recovery safety** - Join writes to a temporary file before
  replacing an existing image; Repair, Salvage, Split and Join register with
  window-close waiting and Cancel; repair counts only successful images; unsafe
  image entry names are rejected in temporary extractions and duplicate drag
  names are made unique; XBE preview streams are disposed on failure/stale
  loads; the file list clears immediately during rescans; cloud retry prompts
  are canceled with the batch; startup exceptions shut the application down
  cleanly instead of leaving it running without a window.
- **Expected conditions stay quiet** - cloud provider errors are detected
  through inner exceptions, Unix `ENOSPC` is treated as a full disk, temp-path
  checks resolve symlinks, archive extraction pre-checks FAT32's 4 GB limit for
  the largest entry, and file-too-large handling covers CHD, compression and
  decompression. Locked/missing ZAR, CHD and STFS inputs are treated as
  unavailable instead of invalid images; nested `$SystemUpdate` folders are
  ignored by validation; dialog, picker and link failures log at Information.
- **Reporting, packaging and CI** - fatal shutdown paths report once (the
  Serilog sink skips externally reported events), the URL opener accepts only
  HTTP/HTTPS URLs, the Linux packaging script resolves the output directory to
  an absolute path and deletes a partial AppImage before retrying, the message
  box waits for the modal dialog before reading its result, and the release
  workflow requires exactly matching `Version`, `AssemblyVersion` and
  `FileVersion` entries.

### Tests

- **1,764 tests passing**, InspectCode reports 0 findings, solution builds with
  0 warnings.

## 3.3.3

*December 2026*

**Archive and destination-limit reliability patch.** Valid `.7z` archives that
use an LZMA2 dictionary larger than SharpCompress supports now extract through
the bundled 7-Zip CLI instead of failing, and Unix `EFBIG` file-size failures
are recognized as environmental limits with actionable guidance.

### Highlights

- **Large-dictionary 7z archives extract** - SharpCompress rejects a valid 7z
  archive whose LZMA/LZMA2 dictionary exceeds its decoder range (for example a
  2 GB dictionary) with an internal `InvalidParamException`. The classifier now
  treats that as a supported input variant, clears the partial extraction, and
  retries with the bundled 7-Zip CLI. These archives no longer fail or generate
  an automatic bug report.
- **Unix file-size limits are explained** - .NET maps Unix `EFBIG` to
  `ArgumentOutOfRangeException` with the message *"Specified file length was too
  large for the file system."* The condition is now recognized by
  `PathHelper.IsFileTooLargeError`: partial output is deleted, the event stays at
  Information, and the message explains that the destination filesystem must
  support large files.
- **Dependencies** - CHDSharp 1.7.4 (read-path parity fixes) and
  Meziantou.Analyzer 3.0.354.

### Tests

- **1,732 tests passing**, InspectCode reports 0 findings, solution builds with
  0 warnings.

## 3.3.2

*December 2026*

**Archive conversion and cleanup patch.** Archives with more than one image now
convert completely, single-image archives name their output after the archive,
split ISO sets are handled as one image, and temporary-folder cleanup no longer
waits for disconnected network drives.

### Highlights

- **Every image in an archive converts** - the extractor previously wrote only
  the first ISO and recorded the rest as skipped. It now extracts every
  ISO/XISO/IMG entry and the orchestrator converts each one, so a multi-disc
  archive produces one output per disc. Only unsafe archive entries are
  reported as skipped.
- **Outputs use the archive name** - a single-image archive names its output
  after the archive instead of the internal image name: for example,
  `Outlaw Volleyball (Europe) (Beta).zip` containing `dnl-ovp.iso` now produces
  `Outlaw Volleyball (Europe) (Beta).chd`. Archives with several images keep
  the entry names so each disc stays distinguishable, and name collisions still
  receive a numbered suffix.
- **Split ISO sets are one image** - when an archive contains
  `game.1.iso` + `game.2.iso`, only the `.1.iso` part is handed to XISOSharp,
  which reads the whole set through its split-set view. The continuation part
  is no longer treated as a separate (and invalid) standalone image.
- **Cleanup no longer stalls on network drives** - temporary-folder cleanup now
  checks `DriveType` before `DriveInfo.IsReady`, so a disconnected mapped
  network or optical drive is skipped without waiting for its 20-60 second
  timeout. The same ordering fix is applied to the disk monitor's fallback
  drive search.
- **Cleanup progress is visible in the log** - startup and pre-operation
  cleanup log the scan start, elapsed time, number of orphaned folders found,
  number removed, and the total pre-operation duration.
- **Dependencies** - Meziantou.Analyzer 3.0.346, Microsoft.NET.Test.Sdk
  18.13.0, Microsoft.Extensions.DependencyInjection 11.0.1,
  Microsoft.Extensions.Http 11.0.1 and System.Diagnostics.PerformanceCounter
  11.0.1.

### Tests

- **1,725 tests passing**, InspectCode reports 0 findings, solution builds with
  0 warnings.

## 3.3.1

*December 2026*

**Reliability patch for damaged installations and vanished source paths.** This
release makes the damaged-installation handling from 3.2.3 effective in every
explorer path, removes the remaining automatic reports for a source folder or drive
that disappears while *Replace Originals* runs, and refreshes the library set.

### Highlights

- **Damaged installations never crash the explorer** - a missing or quarantined
  `XISOSharp`, `ZArchiveSharp`, or `CHDSharp` assembly can make an async UI handler
  fail to compile before its own exception handlers are active. Browse, drag-out,
  open, navigate, split, and join now classify that condition in the caller, show
  the reinstall guidance once per session, and keep it out of the bug-report
  pipeline. The dispatcher, AppDomain, unobserved-task, and startup handlers apply
  the same rule.
- **Vanished sources stay quiet** - if the source file, its folder, or its drive
  disappears while the batch is running, the *Replace Originals* delete can throw
  `FileNotFoundException`/`DirectoryNotFoundException` (or a device/network error).
  These failures are environmental: they are logged at Information, counted as a
  warning in the batch log, and no longer generate an automatic bug report.
- **Reliable CHD reads** - CHDSharp 1.7.3's background read-ahead could intermittently
  return `Chderrinvaliddata` or `Chderrdecompressionerror` for valid CHDs under
  concurrent load. It is now disabled in hashing, integrity testing, exploration and
  decompression; the 32-hunk decompressed cache remains enabled.
- **Lifecycle hardening** - the reinstall prompt is shown at most once per session,
  so repeated drag or open attempts on a broken installation cannot flood the user
  with dialogs.

### Dependencies

- **XISOSharp 2.2.0** - CLI packaging release; the library API is unchanged.
- **ZArchiveSharp 1.5.0** - `.NET 11` target, decode fuzzing, and extraction
  hardening; no wire-format changes.
- **Avalonia 12.2.1** - UI framework patch.
- **Serilog 4.4.2**, **Serilog.Sinks.File 8.0.0**, **Meziantou.Analyzer 3.0.344**,
  and **xunit.runner.visualstudio 4.0.2**.

### Tests

- **1,718 tests passing**, InspectCode reports 0 findings, solution builds with
  0 warnings.

## 3.3.0

*November 2026*

**Distribution release.** Windows and Linux now ship native installers alongside
their portable archives, macOS ships a drag-to-Applications DMG, and the
macOS Intel build is retired.

### Packages

- **Windows x64** - `XISOStudio-3.3.0-win-x64.zip` and `XISOStudio-3.3.0-win-x64.msi`
- **Windows ARM64** - `XISOStudio-3.3.0-win-arm64.zip` and `XISOStudio-3.3.0-win-arm64.msi`
- **Linux x64** - `XISOStudio-3.3.0-linux-x64.tar.gz` and `XISOStudio-3.3.0-linux-x64.AppImage`
- **Linux ARM64** - `XISOStudio-3.3.0-linux-arm64.tar.gz` and `XISOStudio-3.3.0-linux-arm64.AppImage`
- **macOS Apple Silicon** - `XISOStudio-3.3.0-macos-arm64.dmg`

The MSI installs into `Program Files`, adds Start Menu and desktop shortcuts, and
registers a standard uninstaller. The AppImage includes a desktop entry, icon and
bundled 7-Zip helper. The DMG contains a `XISO Studio.app` bundle with the bundled
7-Zip helper and documentation.

### Platform changes

- **macOS Intel retired** - `osx-x64` is no longer built. Apple Silicon (`arm64`)
  remains supported through the DMG.
- **Leaner CI matrix** - tests run natively on Windows x64/ARM64, Linux x64/ARM64
  and macOS Apple Silicon.
- **Application name** - the macOS menu bar now uses **XISO Studio** instead of the
  Avalonia default.

### Notes

- All packages are framework-dependent and require the
  [.NET 11.0 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0).
- The macOS app is ad-hoc signed but not notarized; Gatekeeper may ask for
  confirmation on first launch.
- **1,717 tests passing**, InspectCode clean, solution builds with 0 warnings.

---

## 3.2.3

*November 2026*

**Reliability patch for expected environmental and input conditions.** This release
keeps locked temp folders, not-ready drives, damaged CCI files, missing engine
assemblies, and disconnected-drive scans out of the automatic bug-report pipeline.
It also validates split-image joins before calling the engine and refreshes the
dependency set.

### Highlights

- **Locked temp folders** - a cleanup folder held open by antivirus, an indexer,
  or a viewer is retried and logged at Information. It is left for the age-based
  startup cleanup instead of being uploaded as a defect.
- **Not-ready and disconnected drives** - `ERROR_NOT_READY` (`0x15`), unplugged
  USB/optical drives, and vanished drives are recognized during archive analysis,
  extraction, conversion, decompression, folder scans, and batch processing, with
  reconnect/insert-media guidance.
- **Damaged CCI data** - a CCISharp `CCI read failed at sector ...` error marks the
  image as corrupt or unsupported and is logged at Information instead of being
  reported as an application failure.
- **Missing engine assemblies** - a missing or quarantined `XISOSharp`,
  `ZArchiveSharp`, or `CHDSharp` component is treated as an installation problem.
  The explorer's metadata, directory, hash, preview, and extraction paths show
  reinstall guidance and stay below the bug-report threshold.
- **Join validation** - only `<name>.1.iso` can start a join; continuation parts,
  plain ISOs, and compressed containers such as `.zar`/`.cso`/`.cci` show an
  actionable explanation instead of an engine exception.
- **Folder scans** - a drive or folder that disappears during a scan is logged at
  Information with connection guidance instead of Warning.

### Dependencies

- **Avalonia 12.2.0** - UI framework update.
- **SharpCompress 0.50.12** - includes the latest security fix.
- **CHDSharp 1.7.3** - tooling release with no public API or encoder-output changes.
- **Serilog 4.4.1** and **Meziantou.Analyzer 3.0.343**.

### Tests

- **1,717 tests passing**, InspectCode clean, solution builds with 0 warnings.
- **Coverage collection fixed** - the Linux CI leg now uploads JSON coverage. Avalonia 12.2's
  XAML compiler emits generated type names containing control characters, which Coverlet's
  Cobertura XML reporter rejects.

---

## 3.2.2

*November 2026*

**Platform update: .NET 11 and C# 15.** This release moves the application and
its test suite to `net11.0` and C# 15. It contains no behavioural changes; every
feature and reliability fix from 3.2.1 is included unchanged.

### Highlights

- **.NET 11** - `XISOStudio` and `XISOStudio.Tests` target `net11.0`, and
  `global.json` pins the .NET 11 SDK. The published bundles remain
  framework-dependent, so the [.NET 11.0 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0)
  is required.
- **C# 15** - both projects set `<LangVersion>15</LangVersion>`.
- **CI and Release on .NET 11** - every workflow job uses
  `dotnet-version: '11.0.x'`.
- **Dependencies** - the 3.2.1 dependency set is unchanged: XISOSharp 2.1.0,
  CHDSharp 1.7.0, Avalonia 12.1.6, SharpCompress 0.50.9 and
  Microsoft.Extensions 11.0.0.

### Tests

- **1,687 tests passing**, InspectCode clean, solution builds with 0 warnings.

---

## 3.2.1

*November 2026*

**Reliability patch for the 3.2 line.** It adopts XISOSharp 2.1.0, adds STFS
package conversion, refuses FAT32 destinations before a 4 GB write, and keeps
truncated images and expected CCI I/O failures out of the bug-report pipeline.

### Highlights

- **STFS package conversion** - single-file XBLA/XBLIG packages can be converted
  to XISO, CSO, CCI or ZAR from the Convert tab. Extensionless packages are
  accepted directly, and the `$SystemUpdate` filter applies to packages too.
- **FAT32 pre-flight** - Decompress and Convert check the destination filesystem
  and expected output size before writing. A FAT32 destination that cannot hold
  the file is refused with an actionable NTFS/exFAT message.
- **Late file-size failures** - a host `ERROR_FILE_TOO_LARGE`/`EFBIG` failure is
  logged at Information and does not generate a bug report.
- **Truncated/corrupt entries** - extracting an image entry whose data lies past
  the end of the image is treated as expected input, logged at Information, and
  does not upload a report.
- **CCI I/O failures** - disconnected, full or failing drives during CCI
  compression are explained and logged at Information.
- **Shutdown cleanup** - a missing or damaged image-engine assembly during
  shutdown is treated as an installation problem, not an application defect.
- **Dependencies** - XISOSharp 2.1.0, CHDSharp 1.7.0, Avalonia 12.1.6,
  SharpCompress 0.50.9 and Microsoft.Extensions 11.0.0.

### Tests

- **1,687 tests passing**, InspectCode clean, solution builds with 0 warnings.

---

## 3.2.0

*November 2026*

> **The format-complete release: CCI output, a Decompress view, real conversion validation, image
> checksums, STFS/XBLA packages, repair/salvage, whole-image extraction, FATX split/join, GOD/SVOD
> exploration and XBE/XDBF metadata.** This release also fixes several issues found while reviewing
> the new format matrix: GOD/SVOD headers were filtered out of the Decompress view, deleting a
> decompressed GOD source left its `.data` fragments behind, split CISO/CCI cloud copies only copied
> the first part, GOD `.data` folders could not be hashed, and CCI integrity tests used a narrower
> file share than the rest of the app.

### Highlights

- **CCI output** - the Convert tab produces a single `.cci` file (LZ4 level 9) from the same optimized packing pipeline as CSO.
- **Decompress tab** - CSO, CCI, ZAR, Xbox DVD CHD and GOD/SVOD images are turned back into plain ISO files, with optional output audit and source deletion (split sets are removed as a whole).
- **Real conversion validation** - the integrity option compares the output file tree with the source (paths, sizes and per-file SHA-256); a deliberately removed `$SystemUpdate` folder is ignored.
- **Image checksums** - the Explorer computes CRC-32, MD5, SHA-1, SHA-256, SHA3-256 and the xdvdfs-compatible sorted-path SHA3-256 tree hash, and copies them to the clipboard.
- **STFS/XBLA packages** - single-file XBLA/XBLIG packages open in the Explorer (file tree, title metadata, XDBF artwork, checksums, extract-all) and pass through the Test Integrity tab, which verifies the package SHA-1 hash tree.
- **Disc layout** - the Explorer reports XGD type, Redump-size match, partitions, layer break and security-sector ranges.
- **GOD/SVOD input** - open the content-hash header with **Browse...** or a `.data`/parent folder with **Folder...** in the Explorer; the Decompress view accepts the header and resolves its `.data` folder automatically. The game partition is mapped through `XisoImageSource` and StfsSharp; no extraction.
- **Title panel** - format, size, title name/ID, region, disc number/count, version, publisher, developer, genre and description from the XBE certificate, XEX XDBF/XSRC or the GOD XContent header.
- **XBE preview** - Microsoft logo, `$$XTIMAGE` title image and `$$XSIMAGE` save image, decoded to PNG in-process by `XbeAssets`; Xbox 360 XDBF thumbnails render in the same panel.
- **Repair and salvage** - failed images can be repaired in place (always with a `.old` backup) or rebuilt into a fresh `.salvaged.iso`.
- **Extract all** - whole-image extraction with safe names, per-file error containment and resume.
- **Split and join** - split a plain ISO into FATX-sized parts and reassemble it later.
- **Broader input support** - `.xiso` and `.img` files and split `.1.iso` sets everywhere, extensionless GOD headers in the Decompress view, extensionless GOD/STFS containers in the Explorer and Test views, and ZAR entries with extended names.
- **CHD browsing** - an LRU hunk cache and background read-ahead speed up explorer navigation and decompression.

### Bug Fixes

- **GOD/SVOD decompression is reachable** - extensionless GOD headers are now listed in the Decompress view. Previously the plain-image filter required a file extension, so a GOD/SVOD source could not be selected even though the decompressor supported it.
- **Delete originals removes GOD data** - deleting a decompressed GOD/SVOD source now removes the header and every `DataNNNN` fragment (and the empty `.data` folder), instead of leaving gigabytes of orphaned data behind.
- **Split sets survive cloud hydration** - when a split CISO/CCI/ISO set cannot be read directly and is copied to a local temporary folder, every part is copied with its `.1`/`.2` marker, so decompression cannot run on a truncated set.
- **GOD `.data` folders can be hashed** - the Explorer hash command accepts a GOD/SVOD `.data` directory as well as the header and image files.
- **CCI integrity testing honors sharing** - CCI validation opens the container with write sharing, matching the Explorer and the other image formats.

### Tests

- 1,671 tests passing across Windows, Linux and macOS.

### Dependencies

- XISOSharp 1.9.0, CCISharp 1.1.0, StfsSharp 1.0.0, ZArchiveSharp 1.4.0, CHDSharp 1.6.3, SharpCompress 0.50.8, Avalonia 12.1.5 and Serilog 4.4.0.

### Upgrading

Download the archive for your platform and replace the previous files. There are no configuration,
format or workflow changes - 3.2.0 is a drop-in replacement for 3.1.2, and the new Decompress view
and GOD/SVOD support are additive.

## 3.1.2

*October 2026*

> **A reliability patch for the Explorer drag-and-drop path and temporary storage.** A single
> session produced 31 bug reports: 7 were *"Invalid drag source"* crashes on Linux/X11 and 24 were
> disk-full failures while preparing a drag because `/tmp` was full. The drag trigger is now
> re-rooted when its row is rebuilt, free space is checked on the filesystem that actually hosts the
> temp folder, and a full system temp falls back to a writable per-user folder. Failed extractions
> also remove their partial output, and expected input or environmental failures are no longer
> uploaded as application defects.

### Bug Fixes

- **Drag-and-drop no longer crashes with "Invalid drag source".** Avalonia X11 rejects a drag whose
  `PointerPressedEventArgs` source is no longer attached to a top level. Between the press and the
  drag threshold, a DataGrid row can be detached by virtualization or an items refresh. The Explorer
  now checks whether the pressed visual is still attached and, when it is not, re-roots the trigger
  event at the window. Drag state is also cleared on `PointerReleased` and `PointerCaptureLost`, only
  the primary button starts a drag, and each press starts at most one drag operation.
- **Full Linux temp filesystems are detected correctly.** `PathHelper.ResolveTempDirectory` inspected
  `Path.GetPathRoot(Path.GetTempPath())`, which is `/`. On Linux `/tmp` is frequently a separate
  tmpfs with a much smaller capacity, so an extraction could be approved against the root drive and
  then fail with `No space left on device`. The check now queries the filesystem that actually hosts
  the temp folder through `IDiskMonitorService.GetAvailableFreeSpace`.
- **Per-user fallback when the system temp is full.** When the system temp filesystem lacks room, the
  resolver tries a writable per-user data folder before falling back to local drive roots. Mount
  roots are usually owned by root and are commonly not writable by a regular user; the per-user
  folder is on the same filesystem as the user profile and is writable.
- **Failed extractions leave no partial files.** XISOSharp 1.4.4 removes a partially written
  destination after a failed or canceled copy in `CopyOutFile` and `ExtractFile`. XISOStudio uses the
  fixed package for Explorer drag/drop and open-with-default-application extraction.
- **Fewer false bug reports for the Explorer.** `ImageErrorClassifier.IsEnvironmentalIoError` now
  walks the inner-exception chain, so XISOSharp's `ExtractFileException` wrapping an `IOException`
  (including disk-full write failures) is classified as environmental. `XisoImageExplorer` logs
  expected input and environmental failures at Information instead of Error, and the drag handler
  treats truncated or corrupt entries as input problems rather than defects.
- **Dead drag state is discarded.** If the primary button is no longer pressed on a pointer move (for
  example after a capture change), the stored press is cleared instead of being reused by a later
  gesture.

### Dependencies

- **XISOSharp 1.4.4** - removes partial extraction output after a failed or canceled copy and adds
  `IFilesystem.DeleteFile` for custom destination stores.
- **CHDSharp 1.5.2** - dependency refresh.
- **SharpCompress 0.50.7** - dependency refresh.
- **Meziantou.Analyzer 3.0.316** - build-time only.

### Tests

- 1,512 tests passing. The solution builds with zero warnings and has no ReSharper InspectCode
  findings.

### Upgrading

Download the archive for your platform and replace the previous files. There are no configuration,
format, or workflow changes - 3.1.2 is a drop-in replacement for 3.1.1.

---

## 3.1.1

*October 2026*

> **A reliability patch for the archive pipeline.** A single Xbox Redump batch generated 373 bug
> reports while its archives were still downloading, incomplete, corrupt, or locked. SharpCompress
> format/header/deflate failures are now classified as user input, every failed archive is retried
> with the bundled 7-Zip CLI regardless of format, and locked or missing files are explained instead
> of uploaded. The release also hardens CI, validates every bundle, and publishes the documentation
> to both the wiki and GitHub Pages with a shared side menu.

### Bug Fixes

- **373 false archive reports eliminated.** SharpCompress reports *"Cannot determine compressed
  stream type. Supported Archive Formats: Zip, Rar, Tar, GZip, 7Zip"* when it cannot identify a
  file, *"Failed to locate the Zip Header"* for a truncated ZIP, and `ZlibException` *"Bad state
  (invalid block type / invalid stored block lengths / incomplete dynamic bit lengths tree)"* for
  corrupt compressed data. These are conditions of the input file, not defects in the application.
  They are now logged at Information; previously each one was logged at Warning and uploaded.
- **No duplicate reports for one archive.** A failed analysis produced one Warning inside
  `FileExtractorService.GetArchiveInfoAsync` and a second in `OrchestratorService.ProcessArchiveAsync`.
  Both paths now classify archive-input failures, so a bad file produces zero reports instead of two.
- **7-Zip fallback for every archive format.** `ExtractArchiveAsync` previously handed only `.7z`
  archives (and entries with an unsupported compression method) to the CLI. Any `.zip`, `.rar`,
  `.tar`, `.gz`, or `.7z` that SharpCompress cannot open or decompress is now retried with the
  bundled 7-Zip CLI, which handles many large or unusually packaged Xbox images. The temporary folder
  is cleared first so a partially written image cannot be treated as a successful extraction.
- **Locked archives are recognized and retried.** The lock probe opens the file with
  `FileShare.ReadWrite | FileShare.Delete`, so a download client holding the file for writing is not
  mistaken for an exclusive lock. The friendly *"The file ... is currently in use by another
  process"* message is now matched by `PathHelper.IsFileInUseError` (previously it missed the
  `"in use by"` wording and was logged at Error, which uploaded a report). The wait is about 30
  seconds before the archive is skipped as failed.
- **Missing archives are explained.** A file moved or deleted after the folder was scanned now logs
  at Information - *"no longer exists at the expected location"* - instead of an Error report.

### Dependencies

- **SharpCompress 0.50.6** - archive detection and extraction fixes.
- **Meziantou.Analyzer 3.0.315** - build-time only.

### Documentation and CI

- **Shared side menu** - the GitHub wiki (`docs/_Sidebar.md`) and GitHub Pages
  (`docs/_layouts/default.html`) render the same navigation, now including the
  [CI & Releases](CI-and-Releases.md) page.
- **InspectCode is gating** - the CI job now fails when the SARIF report contains any finding, and
  the successful report is uploaded as an artifact.
- **Documentation validation** - CI checks internal documentation links and builds the Jekyll site.
- **Deployment verification** - the wiki sync verifies the published wiki page, and a Pages job waits
  for the build of the pushed commit and checks the live site.
- **Release validation** - bundles are checked for the six expected names, the complete file list,
  and the Unix execute bit on `XISOStudio` and the 7-Zip helper.

### Bundles

Framework-dependent single-file builds for `win-x64`, `win-arm64`, `linux-x64`, `linux-arm64`,
`osx-x64`, and `osx-arm64`. Each `release_3.1.1_<rid>.zip` contains the executable, the matching
7-Zip fallback, `7-Zip-License.txt`, `ReadMe.md`, `WhatsNew.md`, and `LICENSE.txt` at the root. The
naming matches the update checker, which reads the numeric version from the release tag.

### Tests

- 1,509 tests passing. New coverage covers the archive-input classifier, archive-format analysis
  failures, corrupt-archive extraction classification, and the *"in use by another process"* wording.

### Upgrading

Download the archive for your platform and replace the previous files. There are no configuration,
format, or workflow changes - 3.1.1 is a drop-in replacement for 3.1.0.

---

## 3.1.0

*October 2026*

> **Three more expected conditions stop generating bug reports, and the explorer can open images
> another program is using.** Game-specific Xbox game archives that no generic extractor can open
> (XMem LZX ZIPs), images held open by another program, and extracted files with no registered
> application are now explained and logged below the automatic report threshold. The explorer
> opens images with read/write sharing, so browsing works while a sync client or antivirus keeps
> the image open. The release also refreshes the dependency and analyzer baseline and completes
> the release pipeline (three-platform test matrix, tag/version guard, coverage and InspectCode
> build reports).

### Bug Fixes

- **Game-specific Xbox archives are recognized as user input.** ZIP archives that use the Xbox
  *XMem LZX* compression (ZIP method 21, used by Xbox 360 titles such as Forza Horizon) are not
  standard ZIPs: no general-purpose tool, including the bundled 7-Zip, can decode them. They are
  now skipped with a clear log message instead of starting a fallback that cannot succeed and
  uploading two bug reports per file.
- **Handled compression fallbacks are no longer reported.** When the built-in extractor cannot
  decode a ZIP entry but the 7-Zip CLI can still extract the archive, the handoff is logged at
  Information; when even the CLI cannot extract it, the archive is skipped quietly. The handled
  SharpCompress-to-7-Zip handoff for `.7z` archives logs at Information too.
- **An image held open by another program can still be browsed.** The explorer now opens images
  with read/write sharing, so a running copy is browsed even while a cloud-sync client, antivirus,
  or download manager keeps the image open for writing. Split `.1.cso` part sets are covered too
  (XISOSharp 1.4.3 threads the share mode to every part file). If another program holds the file
  exclusively, the explorer explains that the image is in use instead of uploading a bug report.
- **Extracted files with no default application are revealed, not reported.** Xbox `.xex`
  executables, `*.pak.xen` assets, and extension-less files have no registered Windows
  application. The explorer now explains the situation and selects the extracted file in the
  file manager (or opens the containing folder on Linux/macOS), logging at Information instead of
  uploading a bug report.

### Dependencies

- **XISOSharp updated to 1.4.3.** Split CISO part sets now honor the caller's file share mode, so
  the read/write sharing used by the Explorer reaches the individual `*.1.cso` part files. No API
  changes for the application.
- **CHDSharp 1.4.3 → 1.5.0**, **Microsoft.Extensions.\* 10.0.12 → 10.0.13**, and
  **System.Diagnostics.PerformanceCounter 10.0.12 → 10.0.13**; **Meziantou.Analyzer 3.0.297 →
  3.0.303** and **Microsoft.NET.Test.Sdk 18.10.1 → 18.11.0** are build-time only.

### Internal

- **Zero ReSharper InspectCode findings.** The 95 findings first reported by the analyzer were all
  addressed: async overloads are awaited, blocking file I/O in the tests uses async APIs, dead
  service methods were removed, and the few remaining warnings are suppressed with documented
  justifications where a real consumer (Avalonia's XAML previewer, reflection contracts) needs the
  member.
- **Complete release pipeline.** The Release workflow runs the test suite on Windows, Linux, and
  macOS before building the six bundles and fails early when the release tag does not match the
  project version; the CI workflow publishes a code-coverage artifact and an informational
  InspectCode report.

### Tests

- 11 new unit tests cover the XMem LZX detection, the graceful skip paths, browsing an image
  that another process keeps open (plain and split CISO), and the split-part share plumbing
  (1,494 tests passing).

---

## 3.0.3

*October 2026*

> **Expected input problems stop generating bug reports.** Opening a file that is not an Xbox
> image (a CD/GD-ROM CHD, a PS5 package, a corrupt ISO) and folder-picker failures are now
> recognized as user-input or environmental conditions: they are logged below the automatic
> report threshold and explained with a clear message. Drag-and-drop and extract-to-temp
> operations now skip drives that cannot be written instead of failing.

### Bug Fixes

- **Invalid or unsupported images are no longer reported as defects.** Opening a `.chd` whose
  media type is CD or GD-ROM (for example Sega Chihiro arcade dumps), or a file without an Xbox
  filesystem (a PS5 `.pkg`, a truncated download, a renamed ISO), threw from the explorer and was
  logged at Error, so the automatic reporter uploaded it as an application bug. The explorer now
  classifies these with the shared `ImageErrorClassifier`, logs at Information, and shows
  "The selected file is not a valid Xbox or Xbox 360 image, or it cannot be read" with the
  underlying reason. The same classification covers directory-listing failures on corrupt images
  and the `ImageExplorerFactory` trace.
- **Folder-picker failures no longer generate bug reports.** When the picker returns a folder
  that no longer exists (deleted, disconnected drive, unavailable network share), Avalonia throws
  while wrapping the result. `SelectFolderAsync` now logs at Information and tells the user the
  folder is no longer available instead of uploading a Warning-level report.
- **Drag-and-drop and extract-to-temp skip unwritable drives.** `PathHelper.ResolveTempDirectory`
  now creates the candidate folder immediately and moves on to the next drive when creation fails
  (ACL-restricted roots, BitLocker-locked or read-only volumes). The new
  `IDiskMonitorService.FindDrivesWithFreeSpace` returns every eligible drive, and
  `DiskMonitorService` skips individual drives that fail inspection instead of aborting the whole
  search. Environmental I/O failures during drag and extract are logged at Information with a
  friendly message.
- **Closing during a long operation no longer generates a bug report.** The "Operation did not
  complete within timeout. Closing anyway." message is a normal exit path and is now logged at
  Information.

### Internal

- **Shared `ImageErrorClassifier`** — the duplicated invalid-image predicates in
  `XisoSharpService` and `ChdService` were consolidated into one classifier, now also used by the
  explorer, with unit tests for invalid-image, missing/unreadable, and environmental I/O errors.

### Dependencies

- **Avalonia 12.1.3 → 12.1.4**, **SharpCompress 0.50.4 → 0.50.5**, **Meziantou.Analyzer
  3.0.294 → 3.0.297**, **xunit.runner.visualstudio 4.0.0 → 4.0.1**. Analyzer and test-runner
  updates are build-time only.

### Tests

- 1,483 tests: new coverage for `ImageErrorClassifier` (XisoFormatException, InvalidDataException,
  EndOfStreamException, "Read error" IOExceptions, missing/unreadable files), the multi-drive temp
  resolution (`PathHelper.ResolveTempDirectory` creates folders, falls back across drives, and
  fails with a clear error when none is writable), and `FindDrivesWithFreeSpace`.

### Upgrading

Download the archive for your platform and replace the previous files. There are no configuration,
format, or workflow changes — 3.0.3 is a drop-in replacement for 3.0.2. The application reports
version **3.0.3** (`AssemblyVersion`/`FileVersion`).

---

## 3.0.2

*October 2026*

> **Fewer false bug reports and a conversion-engine update.** Fatal device hardware errors from a
> failing drive are recognized as environmental (with drive-health guidance), locked output and
> source files no longer upload bug reports, and XISOSharp 1.4.2's new failure result for invalid
> ZAR inputs is mapped back to *invalid image*.

### Bug Fixes

- **Fatal device hardware errors are classified as environmental.** Windows reports a failing or
  disconnected drive as `ERROR_DEVICE_HARDWARE_ERROR` (Win32 483, `0x800701E3`, "The request failed
  due to a fatal device hardware error"). `PathHelper.IsDeviceIoError` now recognizes that code in
  addition to `ERROR_IO_DEVICE` (`0x45D`), and the localized Italian message from the reports, so:
  - `FileExtractorService` stops the batch with a drive-health message instead of retrying the read
    as a transient network glitch (`IsTransientIoError` no longer matches the English message's
    generic "device" network pattern), and
  - archive analysis/extraction failures are logged at Information, so a failing disk no longer
    files one bug report per archive (`FileExtractorService`, `OrchestratorService`).
- **Locked output files no longer generate bug reports.** `XisoSharpService.ConvertIsoAsync` and
  `ChdService.ConvertIsoToChdAsync` used to log a Warning — and therefore file a bug report — when a
  pre-existing result could not be deleted because another process held it (an emulator, antivirus,
  or Explorer preview). The new shared `PathHelper.TryDeleteExistingFileWithRetryAsync` retries
  briefly (three attempts with short delays), then logs an actionable message at Information and
  returns a failed status. The same classification covers deleting the originals when
  **Delete Originals** is enabled (`OrchestratorService`).
- **Archive analysis failures from offline devices or network drops** are logged at Information
  while still falling back to the default temp path, instead of one Warning per file.
- **XISOSharp 1.4.2 ZAR invalid-input classification.** XISOSharp 1.4.2 maps a structurally invalid
  image to the documented `false` result of `XisoZarchive.CreateZar` instead of throwing. A failed
  ZAR pack now audits the source (`XisoReader.AuditXiso`, tag not required) so genuinely invalid
  inputs are still reported as **invalid image**; audit failures (I/O errors, missing files) keep
  the generic failed status so environmental problems are not misreported.

### Dependencies

- **XISOSharp 1.4.1 → 1.4.2** (namespace note for developers: `UnpackOptions`,
  `ProcessRunResult`, `ExplorerNode`, and `XisoExplorerOptions` moved to `XISOSharp.Models`).
- **Meziantou.Analyzer 3.0.290 → 3.0.294**, **Roslynator.Analyzers 5.0.0 → 5.0.1** (the separate
  `Roslynator.CodeAnalysis.Analyzers` and `Roslynator.Formatting.Analyzers` references were
  consolidated into the meta package). Build-time only.

### Tests

- 1,452 tests: new coverage for `ERROR_DEVICE_HARDWARE_ERROR` (message and HResult), file-in-use
  classification, transient-error exclusion, and locked-output conversions for XISO and CHD (the
  lock tests skip on non-Windows hosts).

### Upgrading

Download the archive for your platform and replace the previous files. There are no configuration,
format, or workflow changes — 3.0.2 is a drop-in replacement for 3.0.1. The application reports
version **3.0.2** (`AssemblyVersion`/`FileVersion`).

---

## 3.0.1

*October 2026*

> **The reliability patch for 3.0.0.** Environmental failures — files held open by antivirus,
> download managers, or cloud sync, and unreadable system mounts on Linux/macOS — no longer
> auto-upload bug reports, and CSO/ZAR/CHD progress is reported synchronously so percentages are
> monotonic and in order.

### Bug Fixes

- **Locked files no longer generate bug reports.** A tested image whose move to `_success`/`_failed`
  fails with a sharing violation is still reported as failed and the batch continues, but the event
  is logged at Information level instead of Error, so the bug-report sink (which forwards Warning and
  above) no longer uploads it as an application defect. The same classification now applies when the
  source cannot be opened for testing and the cloud-copy fallback also fails with a sharing violation
  (`OrchestratorService.TestEntriesCoreAsync`, `OrchestratorService.CopyFileWithCloudRetryAsync`).
- **Inaccessible temp roots are skipped without a warning on Linux/macOS.** `DriveInfo.GetDrives()`
  returns system mounts (`/root`, `/.snapshots`, `/sys/kernel/tracing`, …) that the current user cannot
  read; the startup cleanup scan logged each `UnauthorizedAccessException` at Warning, so every launch
  auto-uploaded several bogus reports. `TempFolderCleanupHelper.FindOrphanedWorkDirectories` now logs
  them at Debug and skips the remaining patterns for that root.
- **Progress reports are delivered in order.** The CSO, ZAR, and CHD progress adapters used
  `Progress<T>`, which posts callbacks to the thread pool when no UI synchronization context is
  present. Concurrent callbacks raced on the "last reported percentage" and could emit values out of
  order (for example `54%` before `49%`). All adapters now use the new synchronous
  `SynchronousProgress<T>` (`XisoSharpService`, `ChdService`, `XisoIntegrityService`), so percentages
  are monotonic and every step is delivered in order on the reporting thread.
- **Platform-dependent tests fixed.** Windows-only cases (drive letters, file-locking retry behavior)
  are skipped on Unix, the disk-monitor exclusion test compares roots exactly (the Unix `/` root trims
  to an empty string), and the deep-ZAR test accepts a macOS path-too-long failure; CI is green on
  Windows, Linux, and macOS again.

### Upgrading

Download the archive for your platform and replace the previous files. There are no configuration,
format, or workflow changes — 3.0.1 is a drop-in replacement for 3.0.0. The application reports
version **3.0.1** (`AssemblyVersion`/`FileVersion`).

---

## 3.0.0

*September 2026*

> **The cross-platform CHD & logging release.** The application was ported from WPF to
> **Avalonia** and now runs on Windows, Linux, and macOS (x64 and ARM64), and
> [CHDSharp](https://github.com/purelogiccode/CHDSharp) is integrated as a second in-process engine:
> Xbox and Xbox 360 ISOs can be converted to CHD v5, and Xbox DVD CHD files can be integrity-tested
> and explored without extraction. All logging runs through [Serilog](https://serilog.net/) with
> automatic bug reporting, and the Convert and Test views now offer per-file selection lists with
> XISO/ZAR/CSO/CHD output formats.

### New Features

- **Cross-platform UI** — WPF replaced with **Avalonia** (same dark theme, colors, fonts, layout,
  and control styling) with one `net10.0` codebase. Six release archives are produced:
  `win-x64`/`win-arm64`, `linux-x64`/`linux-arm64`, and `osx-x64`/`osx-arm64`. All imaging
  libraries are pure managed code, so conversion, integrity testing, and exploration work
  identically everywhere. Windows-only integrations degrade gracefully: the read/write speed
  monitor shows `N/A` (Windows performance counters), file/folder pickers and links use the OS-native
  dialogs, and the 7-Zip CLI fallback is bundled for every platform — `7za.exe`/`7za_arm64.exe` on
  Windows, `7zz_linux_x64`/`7zz_linux_arm64` on Linux, and the universal `7zz_osx` on macOS — with a
  system `7z` on `PATH` as a further fallback.
- **CHD output format** — the Convert tab's Output Format selector gains **CHD** (`.chd`,
  Compressed Hunks of Data). The optimized game partition is encoded by `ChdEncoder.EncodeRaw`
  (CHDSharp) with the chdman `createdvd` preset — 4096-byte hunks, 2048-byte units, the
  `lzma,zlib,huff,flac` codec list, and the `DVD ` metadata tag. Non-optimized (Redump) inputs are
  rewritten to the game partition first, so `Skip $SystemUpdate` and `Delete Originals` work exactly
  as they do for XISO/ZAR/CSO. `Check Output Integrity` deep-verifies the new CHD — every hunk is
  decompressed and every checksum and hash is validated — before the conversion is reported as
  successful.
- **CHD integrity testing** — `.chd` files are testable, limited to Xbox DVD images. The container
  is verified with `Chd.CheckFile` (header-only, or every hunk and checksum with `Perform Deep
  Scan`), and the Xbox filesystem is audited over the decompressed image through XISOSharp
  (`AuditXiso(IBlockDevice)`). CD/GD-ROM/hard-disk CHDs and differential child CHDs are rejected
  with a clear message.
- **CHD exploration** — the Explorer opens `.chd` files through a keep-open `ChdImageStream`
  (hunks decompressed on demand) and lists and copies out entries with the XISOSharp stream APIs.
  Both game-partition-only CHDs (produced by this app) and full Redump-image CHDs (produced by
  `chdman createdvd`) are supported — partition offsets are auto-detected.
- **Serilog logging pipeline** — three sinks: the on-screen log viewer (`UiLogSink`), a rolling daily
  file log (`%LocalAppData%\XISOStudio\logs\log-*.txt`, 10 MB per file, 14 files retained),
  and a bug-report sink (`BugReportSink`) that forwards every Warning-or-higher event to the Bug
  Report API. Avalonia's internal diagnostics are routed through the same pipeline
  (`AvaloniaSerilogSink`) instead of the Trace-based default. The custom `ILogger`/`LoggerService`
  abstraction was removed.
- **Complete bug reports** — every report contains `=== Environment Details ===` (date, application
  name/version, OS version, architecture, bitness, Windows version, processor count, base directory,
  temp path), `=== Error Details ===`, and — when an exception is attached — `=== Exception Details ===`
  (type, message, source, and stack trace, including nested and aggregate exceptions). The API's
  `environment` and `stackTrace` fields are populated as well.
- **Fatal-error reporting** — global handlers (`AppDomain.UnhandledException`,
  `DispatcherUnhandledException`, `TaskScheduler.UnobservedTaskException`) report through the same
  pipeline, and fatal shutdown paths send a blocking report before the process exits.
- **Selectable file lists** — after choosing an input folder, the Convert view lists every supported
  file (`.iso`, `.zip`, `.7z`, `.rar`) and the Test view lists every ISO, each with a
  **Select** checkbox, file name (relative to the input folder), and formatted size. Only ticked
  files are processed. **Select All** / **Deselect All** buttons toggle the whole list in one click,
  and toggling **Search Subfolders** refreshes the list immediately (the list also refreshes after
  each batch so it reflects deleted originals and files moved to `_success`/`_failed`).
- **Compressed output formats** — the Convert tab now produces **ZAR** (`.zar`, ZArchive/zstd,
  loadable directly in Xenia canary) and **CSO** (`.cso`, CISO v2/LZ4, byte-identical to
  `xdvdfs compress`) in addition to optimized XISO. ZAR streams the game-partition tree straight
  into the archive; CSO repacks non-optimized inputs to a temporary XISO first. `Skip $SystemUpdate`,
  `Delete Originals`, and integrity checking apply to all formats, and the file list stays
  ISO/archive-only.

### Improvements

- **Every catch block now logs** — previously silent cleanup, retry, and ignore paths log at an
  appropriate level, and public service methods log failures with context.
- **Fewer false reports** — expected user/environmental problems (corrupt or password-protected
  archives, missing files, unsupported images, disk-space/network errors) are logged at Information
  level so they never generate bug reports; genuine failures are logged at Warning/Error/Fatal.
- **Diagnostics on disk** — the rolling log file records the startup version and the full session log
  for troubleshooting.
- **Single source of truth for supported files** — the `SupportedFiles` filter is shared by the UI
  lists and the orchestrator folder scans, so the UI can never offer a file the converter cannot handle.
- **Responsive with large folders** — list items are added in chunks of 100 on the UI thread, so
  folders with thousands of files stay responsive.
- **New orchestrator API** — `IOrchestratorService.ConvertFilesAsync` and `TestFilesAsync` process an
  explicit file list; the folder-scanning `ConvertAsync`/`TestAsync` remain for compatibility.
- **Side-by-side layout** — the Convert and Test views (folder pickers, options, and the selectable
  file list) now occupy the left panel, while the log viewer / XISO explorer fills the right panel,
  with a draggable splitter between them. On the Explorer tab the file picker and the explorer list
  share the full window width and the log panel is hidden.
- **Collapsible Options** — the Options panel on both tabs is an `Expander` styled to match the
  theme; click its header to collapse or expand it and give the file list more room.
- **Theme-consistent list styling** — new `FileListDataGridStyle` and related styles match the dark
  terminal theme.
- **Bundled 7-Zip fallback on every platform** — the 7-Zip CLI fallback is no longer Windows-only:
  release archives now ship the official 7-Zip console binary for the matching platform
  (`7za.exe`/`7za_arm64.exe`, `7zz_linux_x64`/`7zz_linux_arm64`, or the universal `7zz_osx`), with
  `7-Zip-License.txt`, so complex/unsupported archives extract out of the box on Linux and macOS
  too; a system `7z` on `PATH` remains as a further fallback.

### Breaking Changes

- **CUE/BIN input support was removed.** The bundled `bchunk.exe` and the `.cue` file type are gone:
  the application now supports only `.iso` (Redump full-disc images) and already-optimized XISO
  files, plus the archive formats (`.zip`, `.7z`, `.rar`). `.cue`/`.bin` files are no longer listed
  or processed. The application and test projects report version **3.0.0**
  (`AssemblyVersion`/`FileVersion`) so the update checker sees this release over 2.8.0.

### Bug Fixes

A full review of the `XISOStudio` and `XISOStudio.Tests` projects found and fixed
**38 verified defects**. The most significant ones:

**Data safety**

- **Archive deletion predicate was too loose** — an archive could be deleted when only one of its
  images was converted, losing the unprocessed contents. The extractor now reports skipped entries
  (`ArchiveExtractionResult`), and the archive is removed only when every entry was extracted *and*
  every extracted image was converted or explicitly skipped by the user.
- **Same-named inputs overwrote each other** — two inputs sharing a base name (for example
  `Disc1/game.iso` and `Disc2/game.iso`) mapped to one output path; the engines delete a pre-existing
  output, so the second conversion destroyed the first and both originals were then deleted. Output
  paths are now reserved per batch (`game.iso`, `game (2).iso`, …).
- **Invalid inputs were treated as failures and could count toward deletion** — engines now return a
  distinct `FileProcessingStatus.InvalidInput`, which never deletes the source and keeps archives alive.
- **Test temp copies leaked** when the cloud copy failed or the user canceled the cloud retry; the
  cleanup `finally` now covers every exit path.

**Conversion correctness**

- **`Skip $SystemUpdate` was ignored for already-optimized inputs written as CSO/CHD** — those inputs
  are now rewritten through the `$SystemUpdate` filter before compression.
- **Wrong XGD partition offset** for Redump-type-5 images with an unknown/unreadable video PVD — the
  dead `GetXgdType` fallback is now reachable, so XGD2 offsets are selected correctly.
- **Split CISO cloud copies dropped the `.1` part marker** and only copied part 1; every part is now
  copied with its original numbering, and a split set is recognized as such.
- **Free-space pre-checks used the uncompressed size for compressed outputs**, rejecting conversions
  that would easily fit; compressed formats now use a size-aware estimate.
- **Temp-path and zip-slip path comparisons were case-insensitive on case-sensitive file systems**;
  they now follow the platform (`PathHelper.PathComparison`).
- **7-Zip arguments were built by string interpolation**, so quotes in paths could split or inject
  arguments; the fallback now uses `ProcessStartInfo.ArgumentList`.
- **Required-space arithmetic could overflow** for extreme sizes; the buffer addition now saturates at
  `long.MaxValue`.

**Robustness**

- **One unreadable file aborted the whole integrity-test batch** — each test iteration now has the
  same per-file error handling as conversion.
- **File-list scans failed entirely if one file vanished or locked mid-scan** — sizes are read through
  a safe helper.
- **Concurrent file-list refreshes could clear or overwrite the current list** — stale scans are
  discarded with a generation counter.
- **Temp cleanup deleted any `XISOStudio_*` folder** (no ownership or age check); it now removes
  only app-created GUID work folders older than six hours, so user folders and another instance's
  active folders are left alone.
- **Canceled cleanup could mask the original error** — `finally` cleanup passes
  `CancellationToken.None` and the retry helper swallows cancellation.
- **Explorer could be disposed while a background copy-out was using it** — copy-outs now hold an
  explorer lease (`SemaphoreSlim`) and disposal is deferred until they finish.
- **Exit button bypassed the close confirmation** (`desktop.Shutdown()` forces the window closed even
  when `Closing` cancels); it now calls `Close()`, and the closing flow is reentrancy-guarded so two
  prompts cannot appear and discarded-task exceptions are observed.
- **Completion dialogs appeared for canceled or never-started batches** and the UI could stay disabled
  if a dialog failed; operation state is reset before summaries and the summary is tailored to the
  outcome.
- **Failed explorer opens kept a disposed explorer and stale UI**; the reference is cleared before
  opening and the grid is emptied on failure.
- **Same-second screenshots overwrote each other** — names now include milliseconds plus a collision
  probe.
- **Non-DVD CHDs were accepted by the explorer** and only failed later; they are now rejected at open
  time via `Chd.Classify`, matching the integrity service.
- **Disk-monitor error status was erased immediately** by `StopMonitoring()`, and a
  `PerformanceCounter` could leak when priming failed; both are fixed.
- **UNC paths never reached the network-status branch** because `GetDriveLetter` returns `null` for
  them and `CurrentDriveLetter` starts as `null`.

**Logging and reporting**

- **Environmental/transient events (locked files, full disks, offline networks, permission problems,
  update checks, URL opening, performance counters) were logged at Warning/Error and auto-uploaded**
  as bug reports. They now log at Information, and retries only retry genuinely transient I/O errors.
- **Cloud-file error codes were wrong/dead** (`0x80070146` instead of `0x8007016A`, and a raw Win32
  code compared against a full HRESULT); detection now compares the masked HRESULT.
- **Bug-report send failures were completely silent** — they are now recorded in the log at
  Information level.
- **Fatal-error reporting blocked the UI for a full 5 seconds and could fail to send** — the HTTP call
  uses `ConfigureAwait(false)` so the report completes while the UI thread is waiting.

**Platform and infrastructure**

- **Constructors mutated the injected `HttpClient`** (timeout, default headers); headers and timeouts
  are now applied per request, so a shared or reused client cannot be corrupted.
- **`ProcessTerminatorHelper` could throw from its initial `HasExited` probe** — it now also catches
  `Win32Exception`.
- **The "Invalid ISO" counter counted every failure** (disk errors, access denied, move failures);
  engines and the integrity service now report a dedicated `InvalidIsoCount`, so the "Many files were
  not valid Xbox ISOs" warning only counts genuinely invalid images.

**Pre-release review follow-up**

- **Drag-out and open-from-image extraction blocked the UI thread** — the explorer lease helper invoked
  its action inline, so dragging large entries out of an image (or opening them) decompressed on the
  UI thread and froze the window. Explorer actions now run on the thread pool while the lease is held.
- **Drag-and-drop temp files were deleted before the drop target copied them** — Windows Explorer and
  some Linux/macOS file managers copy the dropped files asynchronously after the drop returns, so the
  immediate `Directory.Delete` could truncate the copy. Extracted drag sources are now kept for a few
  minutes and the startup cleanup collects anything left behind.
- **Failed or canceled explorer extractions leaked their temp folders** — `%TEMP%\ImageExplorer` and
  `%TEMP%\ImageExplorer_DragDrop` work folders are now removed after a failed copy-out, and
  `TempFolderCleanupHelper` also scans those folders (GUID children older than six hours).
- **Split CISO continuation parts used a hard-coded lowercase extension** — on case-sensitive file
  systems (Linux/macOS) `game.2.CSO` was never found when moving a set to `_success`/`_failed`; the
  original extension casing is preserved now.
- **Cross-volume detection was wrong on Linux/macOS** — `Path.GetPathRoot` always returns `/`, so moves
  between mount points were treated as same-volume renames and skipped the destination free-space
  guard. The actual mount point is resolved through `DriveInfo.GetDrives()` (longest matching root).
- **Background open-from-image could read a disposed `CancellationTokenSource`** — the token is now
  captured before the task is queued, so closing the window cannot race the extraction.
- **The re-entrancy guard in the Start handlers tore down the running operation** — the guard sat
  inside the `try` whose `finally` finishes the operation; it now runs before the `try`.
- **Avalonia platform-startup diagnostics were dropped** — the Serilog pipeline and the
  `AvaloniaSerilogSink` are now configured in `Program.Main` before the Avalonia platform subsystems
  initialize (the constructor call is idempotent).
- **Avalonia framework warnings were auto-reported as bug reports** — `BugReportSink` now skips events
  whose `SourceContext` is `Avalonia`; they are still written to the on-screen viewer and log file.
- **The on-screen log viewer could feed failures back into the logging pipeline** — the UI sink has a
  re-entrancy guard and viewer failures are written to `Serilog.Debugging.SelfLog` instead of Serilog.

**Final review follow-up**

- **A failed test with a failed move was counted twice** — the test-failure report was emitted before the
  `_failed` move, and a move exception reported the same file again. The failure path now moves first
  (mirroring the success path) and reports the failure once.
- **A cross-volume move skipped for lack of space was reported as a successful move** —
  `FileMoverService` returned normally when the destination lacked free space, so the test view could
  report "passed" while the file was still in the input folder. Insufficient space now throws
  `IOException`, matching the `IFileMover` contract, and the file is reported as failed.
- **An archive could be deleted while it still held a lone split-CISO continuation part** — the
  archive-retention check used the testable-image filter, which hides `*.2.cso` parts; the new
  `SupportedFiles.IsImage` predicate counts every image extension (continuation parts included), so the
  archive is kept.
- **A missing `.zar`/`.chd` file counted toward the "not valid Xbox ISOs" warning** — like the ISO path,
  the ZAR/CHD paths now only report an invalid image when the file still exists, so vanished files are
  treated as missing rather than invalid.
- **A mis-routed CHD conversion could silently produce an XISO** — `XisoSharpService` fell through to
  the XISO path for `OutputFormat.Chd`; the unsupported format now throws
  `ArgumentOutOfRangeException` instead of writing a mislabeled file (CHD encoding lives in
  `ChdService`).
- **macOS folder validation used a Windows-only case comparison** — input/output folder equality and the
  subfolder guard, plus `FileMoverService`'s cross-volume detection, now use
  `PathHelper.PathComparison` (case-insensitive on Windows and macOS, ordinal on Linux).
- **Cancel and Exit were ignored during the pre-operation temp-folder scan** — the cleanup now receives
  the batch cancellation token, so a long cleanup no longer delays cancellation or shutdown.
- **`ImagePaths.GetParent` returned an unnormalized path for interior repeated slashes** — `"/a//b"`
  returned `"/a/"`; trailing separators are now trimmed, so the returned parent is always normalized.
- **The on-screen log viewer could freeze the window during conversion** — every log line queued its
  own UI callback and the text control grew without bound, so a chatty conversion (XISOSharp's
  per-character backspace progress animation) froze the window and hid the Cancel button. Log lines
  now go through a bounded buffer (`LogViewBuffer`, newest 2,000 lines, 500 lines flushed per 100 ms),
  and the library's chunked console output is reassembled into complete, sanitized lines
  (`LibraryOutputLineBuffer`), so the `[xiso]` control-character noise never reaches the viewer and
  the UI stays responsive to Cancel and Exit.
- **Log messages are rendered as plain text** — Serilog 4 renders string properties with JSON-style
  quotes by default (`Successfully converted '"game.iso"'`); the on-screen viewer and bug reports now
  use the literal format, so names and paths appear as written (`Successfully converted 'game.iso'`),
  matching the rolling file log.
- **The batch summary could undercount the last file** — `Progress<T>` delivers its callbacks through
  the dispatcher queue, and the batch could finish (inline on the UI thread) before the last queued
  result was processed, so a 2-file batch could report "Successfully converted: 1 files". The finish
  path now drains the dispatcher queue before reading the counters, so the summary and the statistics
  panel always include the last file.
- **CHD conversion was silent in the log** — the encoding and verification phases only reported a
  status-bar percentage, so a minutes-long CHD encode showed nothing in the log pane. CHD conversion
  now logs each phase (prepare, encode, verify) and every 5% progress step, matching the XISO/ZAR/CSO
  output.

### Internal

- Added `Models/ArchiveExtractionResult` (extraction success + skipped entries), the
  `FileProcessingStatus.InvalidInput` value, `BatchOperationProgress.InvalidIsoCount`, and
  `PathHelper.PathComparison`/`PathHelper.AddSafetyBuffer`.
- `IFileExtractor.ExtractArchiveAsync` now returns `ArchiveExtractionResult` instead of a bool.
- The xUnit suite grew to **1,432 tests**, including regression tests for every fixed defect. Test
  parallelization is disabled (`CollectionBehavior(DisableTestParallelization = true)`) because
  XISOSharp uses process-wide static state and the process working directory during extract/pack.
- Ported `MainWindow`, `AboutWindow`, `App`, and theming from XAML/WPF to Avalonia
  (`Program.cs`, `App.axaml`, `MainWindow.axaml`, `AboutWindow.axaml`); added
  `Dialogs/MessageBoxWindow` (cross-platform modal dialogs replacing `System.Windows.MessageBox`)
  and rewrote the screenshot service with `RenderTargetBitmap`.
- `IMessageBoxService` is now async (`ShowAsync`/`ShowErrorAsync`/`ShowWarningAsync`) with
  framework-neutral result/button/icon enums; file and folder pickers use Avalonia's
  `StorageProvider`; drag-out of explorer entries uses the Avalonia `DataTransfer` API.
- Platform guards: `DiskMonitorService` returns `N/A` on non-Windows (the `System.Diagnostics.PerformanceCounter`
  package is referenced but only used under `OperatingSystem.IsWindows()`), and the bundled 7-Zip CLI
  fallback is copied per platform (`7za.exe`/`7za_arm64.exe` on Windows,
  `7zz_linux_x64`/`7zz_linux_arm64` on Linux, `7zz_osx` on macOS), with a system `7z`/`7za`/`7zz`
  on `PATH` as a further fallback.
- Retargeted both projects from `net10.0-windows` to `net10.0`; CI now builds/tests on
  `windows-latest`, `ubuntu-latest`, and `macos-latest` and publishes all six RIDs.
- Added the **CHDSharp** 1.4.3 package (pure managed code, no native dependencies).
- New `IChdService`/`ChdService` (conversion and deep verification), `ChdImageExplorer`,
  `OutputFormat.Chd`, `.chd` filters in `SupportedFiles`, and a `ChdBlockDevice` adapter
  (`IBlockDevice` over `ChdImageStream`) for the XISOSharp filesystem audit.
- Tests for the new service (valid/optimized/non-optimized inputs, cancellation-safe cleanup,
  invalid images), CHD integrity testing (valid, deep scan, non-DVD rejection, corruption), the CHD
  explorer (listing, copy-out, missing paths, invalid files), and orchestrator CHD routing.
- Added `Serilog` 4.4.0 and `Serilog.Sinks.File` 7.0.0, plus `UiLogSink`, `BugReportSink`,
  `AvaloniaSerilogSink`, and `LoggingSinkExtensions` (`WriteTo.Ui()` / `WriteTo.BugReport()`
  configuration).
- Services and windows inject `Serilog.ILogger`; `Interfaces/ILogger` and `Services/LoggerService`
  were deleted.
- Tests migrated from `Mock<ILogger>` to a capturing `TestLogger` sink; added `BugReportSinkTests`.
- Added `Models/FileItem` (selectable list item with `INotifyPropertyChanged`) and
  `Services/SupportedFiles` (shared extension filters), plus `MainWindow.FileSelection.cs` for
  scanning/populating the lists.
- Removed `ExternalToolService`/`IExternalToolService`, the `GetReferencedBinFilesFromCue` parser,
  and the `ProcessCueAsync`/`ProcessCueInternalAsync` pipeline; the archive extraction loop now
  filters with `SupportedFiles.IsIso`.
- `IXisoSharpService.ConvertIsoAsync` replaces `ConvertIsoToXisoAsync` and dispatches to
  `XisoReader.Rewrite` (XISO), `XisoZarchive.CreateZar` (ZAR), or `CisoWriter.CompressToCso` (CSO);
  new `OutputFormat` enum, Redump partition-offset detection via `XgdTables`, and throttled progress
  adapters. `IOrchestratorService.ConvertAsync`/`ConvertFilesAsync` take the format and derive the
  `.iso`/`.zar`/`.cso` output name.
- Added tests for `FileItem`, `SupportedFiles`, the new `ConvertFilesAsync`/`TestFilesAsync`
  orchestrator overloads (file-list filtering, empty lists, pass/fail moves), ZAR/CSO output
  (round-trip extraction/decompression, `$SystemUpdate` exclusion, format/extension plumbing).
- Enabled XML documentation generation for the application project; every public type and member
  is documented and the build reports zero warnings.

**Full Changelog**: <https://github.com/purelogiccode/XISOStudio/compare/release_2.8.0...release_3.0.0>

---

## 2.8.0

> **The XISOSharp release.** All XISO encoding, decoding, integrity testing, and exploration now
> run in-process through the [XISOSharp](https://github.com/purelogiccode/XISOSharp) library.
> The bundled `extract-xiso.exe`/`xdvdfs.exe` engines and the in-repo XDVDFS implementation were removed.

### New Features

- **In-process XISOSharp conversion engine** — `XisoSharpService` converts via `XisoReader.Rewrite`.
  Redump/XGD1/XGD2/XGD3 and hybrid partition offsets are auto-detected; video partitions, padding, and
  inter-file gaps are removed. Already-optimized images (optimized tag present) are skipped automatically.
- **XISOSharp integrity service** — `XisoIntegrityService` performs a deep structural audit of the
  XDVDFS tree (`XisoReader.AuditXiso`) and reports per-entry issues, plus the optional sequential
  deep surface scan.
- **Explorer migrated to `XisoExplorer`** — browsing, double-click to open, and drag-and-drop
  extraction now use `XisoExplorer`/`ExplorerNode`, with ordinal-ignore-case sorting.
- **Smaller distribution** — `extract-xiso.exe` (40 KB) and `xdvdfs.exe` (3.6 MB) are no longer bundled.

### Improvements

- **ARM64 CUE/BIN handling now matches the documentation** — `.cue`/`.bin` inputs are skipped with a
  clear message on ARM64 (the bundled `bchunk.exe` is x64-only), instead of attempting to launch it.
  The ARM64 bundle therefore no longer ships `bchunk.exe`.
- Output free-space and FAT32 4 GB limit pre-checks before conversion, with partial-output cleanup on failure.
- Output integrity check (when enabled) validates the produced XISO before reporting success.
- Device I/O errors (`ERROR_IO_DEVICE` and localized variants) stop the batch with a drive-health
  message and are excluded from automatic bug reports.
- Locked archives are retried with exponential backoff (antivirus/download-client locks).
- Cross-volume file moves fall back to copy + delete when a direct move fails.
- Local file moves now use the same retry/backoff logic as network moves.
- More languages in network/disk-space/device error detection (English, German, French, Spanish,
  Italian, and Czech device-not-ready from bug reports).

### Bug Fixes

- **The main window is no longer delayed by drive probing** — startup cleanup used to run before the
  window was shown; probing every drive with `DriveInfo.IsReady` can block for ~20 seconds while an
  idle/spinning disk wakes up, which made the app look like it never started. Cleanup now runs after
  the window is visible and off the UI thread (the same fix removes the pause before each batch, since
  the pre-operation cleanup shares the code path).
- **Cloud/OneDrive files keep their original name** — when the source is a temporary working copy,
  the converted XISO is written using the original file name instead of the internal temporary name.
- **Skipped (already-optimized) inputs no longer delete an existing output file** — the optimized
  check now runs before the output is touched.
- **Replace Originals no longer loses data on skipped conversions** — `.iso`, archive, and CUE/BIN
  originals are deleted only when a converted file was actually produced. Cloud-backed originals are
  now deleted too (previously they were always kept, so Replace Originals silently did nothing for them).
- **Device I/O errors are no longer misclassified as network errors** — localized "I/O device error"
  messages now fall through to the drive-health path instead of the network retry path.
- **Temp-folder cleanup failures no longer mask the original error** — a folder that remains locked
  after all retries logs a warning instead of throwing from `finally` blocks.
- **The 7-Zip CLI fallback for unsupported ZIP compression honors cancellation** — the shared async
  helper terminates the child process when the batch is cancelled.
- **FAT32 and access-denied move failures** are reported with actionable guidance.
- **Better `DirectoryNotFoundException`/cloud-provider handling** across conversion and extraction.

### UI Changes

- The **Conversion Method** radio buttons were removed; conversion is always performed by XISOSharp.
- The Convert tab shows a **Conversion Engine — Powered by XISOSharp** panel with a link to the project.
- About window, instructions, and links updated to the XISOSharp engine and the new repository URL.

### Breaking Changes

- `extract-xiso.exe`, `xdvdfs.exe`, the native XISO writer, and the in-repo XDVDFS parser were removed.
- The application and test projects report version **2.8.0** (`AssemblyVersion`/`FileVersion`) so the
  update checker sees this release over 2.7.x. The file layout is otherwise the same.

### Documentation

- Documentation reorganized into the [docs folder](index.md) and published as the repository wiki.
- New [What's New](https://github.com/purelogiccode/XISOStudio/blob/master/WhatsNew.md) and Release Notes pages.
- Release ZIPs now include `LICENSE.txt`, `ReadMe.md`, and `WhatsNew.md` alongside the application and bundled tools.
- [Repository](Repository.md), [Architecture](Architecture.md), [Conversion Methods](Conversion-Methods.md),
  [Usage Guide](Usage-Guide.md), [Installation](Installation.md), and
  [Troubleshooting & FAQ](Troubleshooting-and-FAQ.md) updated for the single-engine design.

### Internal

- Added `.editorconfig` and enabled Meziantou/Roslynator analyzers on both projects; project builds
  with zero warnings.
- Renamed services for clarity: `ExtractFiles` → `FileExtractorService`, `MoveFiles` → `FileMoverService`,
  `Logger` → `LoggerService`.
- Consolidated interfaces: `IXisoSharpService`, `IXisoIntegrityService`; removed `IExtractXisoService`,
  `IXdvdfsService`, `INativeIsoIntegrityService`.
- Test suite reorganized around the new services (`XisoSharpServiceTests`, `XisoIntegrityServiceTests`).

**Full Changelog**: <https://github.com/purelogiccode/XISOStudio/compare/release_2.7.1...release_2.8.0>

---

## 2.7.1

*July 2026*

### New Features

- Added unit tests for `DiskMonitorService`, `FileExtractorService`, `OrchestratorService`, and `StatsService`.

### Improvements

- Better `DirectoryNotFoundException` handling in `ExtractXisoService` (clear message for missing drive/path).
- Better `EndOfStreamException` handling in `ExtractFiles` (corrupt/incomplete archives suggest re-download).
- Better xdvdfs error messages for non-zero exit codes (invalid/corrupt ISO hint, no bug report).
- Encrypted archives no longer trigger bug reports; treated as environmental.
- `CancellationToken` is passed to temporary-folder cleanup.

### UI Changes

- Terminal text color changed from green to white; Start button green → cyan; Exit button slate gray → purple.

### Internal

- `static` annotations on eligible lambdas; `Microsoft.NET.Test.Sdk` 18.6.0 → 18.7.0.

**Full Changelog**: <https://github.com/purelogiccode/XISOStudio/compare/release_2.7.0...release_2.7.1>

---

## 2.7.0

*June 2026*

### Improved ISO Compatibility

- Detection of XDVDFS volumes at **Sector 0** for rebuilt XISO images without a video-partition header.
- Secondary signature validation at `+0x7EC`, matching extract-xiso/xdvdfs reference behavior.
- Relaxed partition validation to reduce false negatives (accept empty root directories, removed
  overly aggressive first-entry checks).
- Expanded fallback signature scan range to **64 KB–512 MB** (was 8 MB–512 MB), catching XGD3
  partitions closer to the start of the file.
- **Windows-1252 filename decoding** so accented Xbox filenames (`é`, `ü`, `ñ`) display correctly.

### Disk Space & Error Handling

- Centralized `IsDiskSpaceError`/`IsNetworkError` in `PathHelper`, with inner-exception checks.
- Multilingual network error detection (German, French, Spanish, Italian).
- Device-not-ready (`ERROR_NOT_READY`) no longer misclassified as a network error.
- Centralized `PathHelper.ResolveTempDirectory` used by orchestrator and conversion services.

### Cancellation, Memory & Performance

- `TaskCompletionSource`-based shutdown detection, safer CTS disposal, corrected cancellation tokens
  for process termination.
- `ArrayPool<byte>` buffers for surface scans and file verification.
- `Stopwatch`-based elapsed-time measurement.
- `IHttpClientFactory` for bug reports, stats, and update checks (connection pooling/DNS refresh).

### UI Improvements

- Subfolder search option added to the Test tab.
- Responsive XISO Explorer Name column and delayed (30 s) temp-file cleanup.
- Async log reading in bug reporting to avoid UI-thread deadlocks.

### Code Quality

- Fixed `Utils.WriteBytes` buffer-offset bug, output filename for renamed files, `Math.Abs` on HResult,
  `JsonContent`/`HttpResponseMessage` disposal, `BinaryReader` leave-open, Zip Slip false positives,
  `AggregateException` formatting, and sharing-violation detection.
- 222 tests passing with zero warnings.

**Full Changelog**: <https://github.com/purelogiccode/XISOStudio/compare/release_2.6.1...release_2.7.0>

---

## 2.6.1

*June 2026*

### Features

- Support for multiple Xbox disc formats (XGD1, XGD2, XGD3, and an additional variant) by trying
  multiple known partition offsets when reading the XDVDFS volume descriptor.

### Bug Fixes

- Added the missing `0x89D80000` offset to the fallback signature scan, matching the offset used
  for Redump type 5 ISOs.
- Added a ToolTip style to prevent white-on-white text in the dark theme.

**Full Changelog**: <https://github.com/purelogiccode/XISOStudio/compare/release_2.6.0...release_2.6.1>

---

## 2.6.0

*June 2026*

### New Features

- **7-Zip CLI fallback** for ZIP archives using unsupported compression methods (e.g. ZSTD/method 21),
  with install guidance when 7-Zip is not found.
- Multilingual network error detection.
- `ResolveTempDirectory` automatically searches for alternative temp drives with free space.
- `TempFolderCleanupHelper` scans all fixed drives for orphaned temp folders.

### Bug Fixes

- Fixed bug #56363 (7-Zip fallback) and #56306 (archive path validation).
- Improved disk-space detection for negative HResults, inner exceptions, and French messages.
- Retry logic with exponential backoff for transient I/O errors during copy and directory enumeration.
- `EndOfStreamException` in XDVDFS traversal returns partial results for corrupted ISOs.

### Dependencies

- `Microsoft.Extensions.DependencyInjection` 10.0.9; `SharpCompress` 0.49.1.

**Full Changelog**: <https://github.com/purelogiccode/XISOStudio/compare/release_2.5.0...release_2.6.0>

---

Older releases are available on the [Releases page](https://github.com/purelogiccode/XISOStudio/releases).
