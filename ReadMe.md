# XISO Studio

[![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20Linux%20%7C%20macOS-lightgrey.svg)](https://github.com/purelogiccode/XISOStudio/releases)
[![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6.svg?logo=windows&logoColor=white)](https://www.microsoft.com/windows)
[![Linux](https://img.shields.io/badge/Linux-x64%20%7C%20ARM64-FCC624.svg?logo=linux&logoColor=black)](https://github.com/purelogiccode/XISOStudio/releases)
[![macOS](https://img.shields.io/badge/macOS-Apple%20Silicon-000000.svg?logo=apple&logoColor=white)](https://github.com/purelogiccode/XISOStudio/releases)
[![.NET 11.0](https://img.shields.io/badge/.NET-11.0-blue.svg)](https://dotnet.microsoft.com/download/dotnet/11.0)
[![Avalonia](https://img.shields.io/badge/UI-Avalonia-8A2BE2.svg)](https://avaloniaui.net/)
[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE.txt)
[![GitHub release](https://img.shields.io/github/v/release/purelogiccode/XISOStudio)](https://github.com/purelogiccode/XISOStudio/releases)
[![GitHub release date](https://img.shields.io/github/release-date/purelogiccode/XISOStudio)](https://github.com/purelogiccode/XISOStudio/releases)
[![Downloads](https://img.shields.io/github/downloads/purelogiccode/XISOStudio/total)](https://github.com/purelogiccode/XISOStudio/releases)
[![GitHub stars](https://img.shields.io/github/stars/purelogiccode/XISOStudio?style=social)](https://github.com/purelogiccode/XISOStudio/stargazers)
[![GitHub forks](https://img.shields.io/github/forks/purelogiccode/XISOStudio?style=social)](https://github.com/purelogiccode/XISOStudio/forks)
[![GitHub issues](https://img.shields.io/github/issues/purelogiccode/XISOStudio)](https://github.com/purelogiccode/XISOStudio/issues)
[![GitHub last commit](https://img.shields.io/github/last-commit/purelogiccode/XISOStudio)](https://github.com/purelogiccode/XISOStudio/commits/master)
[![Repo size](https://img.shields.io/github/repo-size/purelogiccode/XISOStudio)](https://github.com/purelogiccode/XISOStudio)
[![Top language](https://img.shields.io/github/languages/top/purelogiccode/XISOStudio)](https://github.com/purelogiccode/XISOStudio)
[![CI](https://github.com/purelogiccode/XISOStudio/actions/workflows/ci.yml/badge.svg)](https://github.com/purelogiccode/XISOStudio/actions/workflows/ci.yml)
[![Docs](https://img.shields.io/badge/docs-purelogiccode.github.io-blue)](https://purelogiccode.github.io/XISOStudio/)
[![Wiki](https://img.shields.io/badge/wiki-GitHub-181717?logo=github)](https://github.com/purelogiccode/XISOStudio/wiki)
[![Powered by XISOSharp](https://img.shields.io/badge/Powered%20by-XISOSharp-8A2BE2.svg)](https://github.com/purelogiccode/XISOSharp)
[![Powered by CHDSharp](https://img.shields.io/badge/Powered%20by-CHDSharp-8A2BE2.svg)](https://github.com/purelogiccode/CHDSharp)
[![Powered by ZArchiveSharp](https://img.shields.io/badge/Powered%20by-ZArchiveSharp-8A2BE2.svg)](https://github.com/purelogiccode/ZArchiveSharp)
[![Powered by SharpCompress](https://img.shields.io/badge/Powered%20by-SharpCompress-8A2BE2.svg)](https://github.com/adamhathcock/sharpcompress)
[![Formats](https://img.shields.io/badge/formats-ISO%20%7C%20XISO%20%7C%20ZAR%20%7C%20CSO%20%7C%20CCI%20%7C%20CHD%20%7C%20GOD-orange.svg)](#supported-formats)
[![Tests](https://img.shields.io/badge/tests-1841%20passing-brightgreen.svg)](https://github.com/purelogiccode/XISOStudio/actions/workflows/ci.yml)
[![Code analyzers](https://img.shields.io/badge/analyzers-Meziantou%20%7C%20Roslynator-blueviolet)](docs/Architecture.md)
[![Made with C#](https://img.shields.io/badge/Made%20with-C%23-239120.svg?logo=csharp&logoColor=white)](https://dotnet.microsoft.com/languages/csharp)
[![Nullable](https://img.shields.io/badge/nullable-enabled-blue.svg)](https://learn.microsoft.com/dotnet/csharp/nullable-references)
[![SemVer](https://img.shields.io/badge/SemVer-2.0.0-blue.svg)](https://semver.org/)
[![Conventional Commits](https://img.shields.io/badge/Conventional%20Commits-1.0.0-yellow.svg?logo=conventionalcommits&logoColor=white)](https://conventionalcommits.org)
[![Contributors](https://img.shields.io/github/contributors/purelogiccode/XISOStudio)](https://github.com/purelogiccode/XISOStudio/graphs/contributors)
[![Commit activity](https://img.shields.io/github/commit-activity/m/purelogiccode/XISOStudio)](https://github.com/purelogiccode/XISOStudio/commits/master)
[![Code style](https://img.shields.io/badge/code%20style-.editorconfig-ff69b4.svg)](https://editorconfig.org/)
[![Maintenance](https://img.shields.io/badge/maintenance-active-brightgreen.svg)](https://github.com/purelogiccode/XISOStudio/commits/master)
[![PRs Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg)](docs/Repository.md#contributing)

A high-performance, cross-platform desktop utility for the Xbox preservation and emulation community, running on **Windows, Linux, and macOS**. Convert, verify, and explore Xbox and Xbox 360 images and packages (ISO, XISO, CSO, CCI, ZAR, CHD, GOD/SVOD and STFS/XBLA), powered by the XISOSharp, CCISharp, StfsSharp and CHDSharp libraries.

---

## 📋 Table of Contents

- [Overview](#overview)
- [What's New](#whats-new)
- [Screenshots](#screenshots)
- [Key Features](#key-features)
- [Installation](#installation)
- [Usage](#usage)
- [Supported Formats](#supported-formats)
- [Architecture](#architecture)
- [System Requirements](#system-requirements)
- [Safety & Reliability](#safety--reliability)
- [Acknowledgements](#acknowledgements)
- [License](#license)

---

## Overview

**XISO Studio** streamlines the process of converting standard Xbox and Xbox 360 ISOs into the optimized, trimmed **XISO** format (or compressed ZAR, CSO, CCI, and CHD images). Encoding and decoding is delegated to the **[XISOSharp](https://github.com/purelogiccode/XISOSharp)** library, which repacks the XDVDFS game partition, and to **[CHDSharp](https://github.com/purelogiccode/CHDSharp)** for CHD decoding/verification and Linux/macOS CHD compression; Windows primarily uses the bundled MAME `chdman` executable as its faster CHD encoder with CHDSharp as the fallback, delivering superior performance and modern features like real-time disk write monitoring.

Whether you're managing a large collection of Xbox game backups or verifying the integrity of your dumps, this application provides a user-friendly interface with powerful batch processing capabilities.

---

## What's New

### v3.4.0 - bundled chdman, universal archive fallback and deep-review fixes

- **Faster Windows CHD conversion** - Windows builds bundle MAME `chdman` (`chdman.exe` / `chdman_arm64.exe`) as the primary CHD encoder with the `createdvd` preset; if it fails or produces an invalid CHD, the managed CHDSharp encoder is used automatically. Linux/macOS continue to use CHDSharp only.
- **Archive fallback for every format** - bundled Windows 7-Zip updated to 26.02; any internal SharpCompress extraction failure now clears partial output and retries the bundled 7-Zip CLI. Unsafe entries remain tracked before fallback, entry copies honor cancellation and the CLI process is drained after cancel.
- **Integrity and hashing fixes** - ZAR conversion/copy-out reject truncated data, malformed ZAR entries fail integrity tests, ZAR open failures keep host errors distinct, corrupt CHD reads classify as invalid input, locked STFS packages are detected and hashed share-aware, empty-volume tree hashes fall back cleanly, XISO/CHD audits honor cancellation and disc layout reads use shared access.
- **Explorer, UI and updater hardening** - explorer opens off the UI thread; environmental I/O and dialog failures stay at Information; salvage uses unique names; split/join/repair/salvage expose Cancel; disk-monitor status no longer overwrites progress; log setup failure falls back gracefully; failed updates clean staged files and MSI failures relaunch custom installs; stale update dirs and descendant-written temp folders are handled safely.
- **Dependencies and tests** - XISOSharp 2.3.0, CHDSharp 1.7.9, Meziantou.Analyzer 3.0.362 and `actions/upload-pages-artifact@v5`; 1,841 tests pass, the solution builds with 0 warnings and InspectCode reports 0 findings.

### v3.3.6 - configurable XBE media-enable patch and deep-review fixes

- **Configurable `.xbe` media-enable patch (on by default)** - the Convert tab now defaults to the extract-xiso-compatible patch (`7D` -> `EB` on each occurrence of `E8 CA FD FF FF 85 C0 7D` in `.xbe` files); uncheck **Apply XBE media-enable patch** for byte-identical archival output. It applies to every output format (XISO, ZAR, CSO, CCI and CHD), while decompression, repair and salvage stay byte-preserving. Output validation accepts the exact deterministic patch only while the option is enabled.
- **More accurate and consistent conversion** - `Skip $SystemUpdate` now removes folders named exactly `$SystemUpdate` at any depth and preserves similarly named folders such as `$SystemUpdateBackup`; ZAR filtering is consistent regardless of the media-patch setting; STFS packages can also be converted to CHD through a temporary optimized XISO.
- **Reliability and safety fixes** - valid images held open by a writer (ISO/CISO/CCI/ZAR/CHD/STFS) are read with shared access across conversion, testing, hashing and exploration; archive entries with unsafe Windows names are rejected safely; encrypted/malformed archive classification and logging are quieter; automatic updates now re-verify staged payload hashes, handle MSI timeouts/exit codes, roll back partial portable updates, clean up cancelled/failed staging, preserve root paths and resolve AppImage symlinks; startup update checks no longer race running batches; lock/file-system and update-helper diagnostics stay out of bug reports unless genuinely unexpected.
- **Dependencies and maintenance** - XISOSharp 2.2.1, Meziantou.Analyzer 3.0.359, expanded regression coverage, and refreshed documentation.
- **Tests** - 1,835 tests pass, the solution builds with 0 warnings and InspectCode reports 0 findings.

### v3.3.5 - verified automatic updates

- **In-place automatic updates** - at startup XISO Studio can download the matching release package, verify its SHA-256 checksum against `SHA256SUMS.txt`, install it after closing, and restart automatically.
- **Every package layout covered** - Windows portable ZIP and Linux portable tar.gz update in place, Windows MSI upgrades through Windows Installer (UAC prompt expected), Linux AppImages are replaced atomically, and macOS app bundles are replaced from the DMG.
- **Safe and cancellable** - packages download over HTTPS from `github.com`, payloads are safely extracted (no path traversal or links), progress appears in the shared progress area, and Cancel stops the update without closing the app.
- **Clear fallback** - read-only folders, development builds, missing packages/checksums, or download failures fall back to the release page and stay out of bug reports.
- **Dependencies** - GitHub Actions workflow actions and Meziantou.Analyzer 3.0.358 updated via Dependabot.
- **Tests** - 1,811 tests pass, the solution builds with 0 warnings and InspectCode reports 0 findings.

### v3.3.4 - lossless `.xbe` preservation and reliability fixes

- **`.xbe` files stay byte-identical (issue #5)** - XISOSharp's optional media-enable patch is disabled for conversions, decompression, repair and salvage, so source-vs-output checksum validation no longer fails on Redump images containing the patch pattern.
- **Locked images remain fully browsable** - metadata, container details, XBE previews and GOD/SVOD folder resolution use share-aware reads and generation guards, including GOD titles while a writer keeps the header open.
- **Safer split sets, GOD containers and cloud files** - `.1.iso` sets decompress as one image and continuation parts stay out of the Convert list; cloud copies preserve part/GOD layout; Replace Originals removes all parts and GOD fragments; multi-part moves pre-check collisions and roll back on failure; extensionless STFS packages convert from explicit lists; join writes a temporary file before replacing an existing image.
- **Recovery, explorer and startup hardening** - repair/salvage/split/join respect Cancel and window-close waits, unsafe entry names are refused in temp extractions, stale explorer/hash/XBE results are discarded, XBE preview streams are released, and startup failures exit cleanly.
- **Fewer false reports and packaging/CI fixes** - cloud-provider and Unix `ENOSPC` handling, FAT32 archive entry pre-checks, nested `$SystemUpdate` validation, unavailable vs. invalid integrity outcomes, duplicate fatal reports removed, HTTP/HTTPS-only URL opener, symlink-aware temp checks, and stricter release version validation.
- **Tests** - 1,764 tests pass, the solution builds with 0 warnings and InspectCode reports 0 findings.

### v3.3.3 - large-dictionary 7z archives and Unix size limits

- **Large-dictionary `.7z` archives extract** - archives compressed with an LZMA2 dictionary larger than SharpCompress supports (for example 2 GB) are recognized as a valid input variant and handed to the bundled 7-Zip CLI automatically. They no longer fail after a partial extraction or generate bug reports.
- **Unix file-size limits are explained** - when the destination filesystem rejects a write with `EFBIG` (*"Specified file length was too large for the file system"*), the app recognizes the environmental limit, deletes the partial output, and explains that the output needs a filesystem that supports large files.
- **Dependencies** - CHDSharp 1.7.4 (read-path parity fixes) and Meziantou.Analyzer 3.0.354.
- **Tests** - 1,732 tests pass, the solution builds with 0 warnings and InspectCode reports 0 findings.

### v3.3.2 - every disc in an archive, faster startup

- **All discs convert** - `.zip`/`.7z`/`.rar` archives no longer stop after the first ISO; every ISO/XISO/IMG inside is extracted and converted. Multi-disc archives produce one output per disc, and split ISO sets are read through their first part.
- **Archive-based output names** - a single-image archive names its output after the archive (for example `Outlaw Volleyball (Europe) (Beta).chd`) instead of the internal short name (`dnl-ovp.chd`); multi-image archives keep entry names so discs stay distinct.
- **Fast temporary-folder cleanup** - startup and pre-operation cleanup now check a drive's type before asking whether it is ready, so a disconnected mapped network drive no longer adds 20-60 seconds to every batch. Only fixed drives are probed.
- **Background cleanup is visible** - the log reports the scan duration, the orphaned-folder count, removed folders, and the pre-operation duration, so a slow cleanup is no longer silent.
- **Dependencies** - Meziantou.Analyzer 3.0.346, Microsoft.NET.Test.Sdk 18.13.0, Microsoft.Extensions.DependencyInjection/Http 11.0.1 and System.Diagnostics.PerformanceCounter 11.0.1.
- **Tests** - 1,725 tests pass, the solution builds with 0 warnings and InspectCode reports 0 findings.

### v3.3.1 - damaged installs and vanished sources stay quiet

- **Damaged installations no longer crash the explorer** - a missing `XISOSharp`/`ZArchiveSharp`/`CHDSharp` assembly is classified as an installation problem in browse, drag-out, open, navigate, split and join, and in the dispatcher, background and startup handlers. The app shows reinstall guidance once per session instead of an unhandled-exception report.
- **Vanished source folders stay quiet** - if a source file, folder or drive disappears while **Replace Originals** runs, the failed delete is logged at Information instead of generating a bug report.
- **Reliable CHD reads** - CHDSharp 1.7.3's background read-ahead is disabled in the hash, explorer, integrity and decompression paths after it intermittently returned `Chderrinvaliddata`/`Chderrdecompressionerror` for valid CHDs under concurrent load; the 32-hunk cache remains enabled.
- **Library updates** - XISOSharp 2.2.0, ZArchiveSharp 1.5.0, Avalonia 12.2.1, Serilog 4.4.2/Serilog.Sinks.File 8.0.0, Meziantou.Analyzer 3.0.344 and xunit.runner.visualstudio 4.0.2.
- **Tests** - 1,718 tests pass, the solution builds with 0 warnings and InspectCode reports 0 findings.

### v3.3.0 - native installers, AppImages and a leaner platform matrix

- **Windows installers** - in addition to the portable ZIPs, `win-x64` and `win-arm64` now ship native MSI installers with Start Menu/desktop shortcuts and a standard uninstaller.
- **Linux AppImages** - `linux-x64` and `linux-arm64` now ship both a portable `.tar.gz` and an AppImage with a desktop entry and bundled icon.
- **macOS DMG** - Apple Silicon users get a proper `XISO Studio.app` inside a DMG that can be dragged into Applications. The app is ad-hoc signed (not notarized).
- **Leaner platform matrix** - Windows x64/ARM64, Linux x64/ARM64 and macOS Apple Silicon only. The macOS Intel build has been retired.
- **Application name** - the macOS menu bar now shows **XISO Studio** instead of the Avalonia default.
- **Tests** - 1,717 tests pass, the solution builds with 0 warnings and InspectCode reports 0 findings.

### v3.2.3 - quieter bug reports and safer environment handling

- **Locked temp files stay quiet** - a temp folder that cannot be deleted because antivirus, an indexer, or a viewer still holds an extracted ISO is retried and logged at Information; it is no longer uploaded as a bug report and is left for the age-based cleanup.
- **Disconnected and not-ready drives are environmental** - `ERROR_NOT_READY`, unplugged USB/optical drives, and vanished drives are recognized across archive analysis, extraction, conversion, decompression, folder scans, and batch processing, with a clear reconnect/insert-media message.
- **Damaged CCI data is input, not a defect** - `CCI read failed at sector ...` now marks the image as corrupt/unsupported and logs at Information instead of reporting an application failure.
- **Missing engine assemblies are installation problems** - a missing or quarantined `XISOSharp`/`ZArchiveSharp`/`CHDSharp` component now shows reinstall guidance and stays out of the bug-report pipeline, including metadata, directory, hash, preview, and extraction paths.
- **Join accepts only `.1.iso`** - selecting a continuation part, plain ISO, or compressed container such as `.zar` shows an explanation instead of failing inside the joiner.
- **Dependencies** - Avalonia 12.2.0, SharpCompress 0.50.12 (includes the latest security fix), CHDSharp 1.7.3, Serilog 4.4.1 and Meziantou.Analyzer 3.0.343.
- **Tests** - 1,717 tests pass, the solution builds with 0 warnings and InspectCode reports 0 findings.

### v3.2.2 - .NET 11 and C# 15

- **.NET 11** - the application and test suite target `net11.0`; install the [.NET 11.0 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0) before launching a framework-dependent bundle.
- **C# 15** - both projects compile with `<LangVersion>15</LangVersion>`.
- **CI on .NET 11** - the CI and Release workflows use `dotnet-version: '11.0.x'` on Windows, Linux, and macOS.
- **No behavioural changes** - all 3.2.1 features and fixes are included unchanged; 1,687 tests pass and InspectCode is clean.

### v3.2.1 - STFS conversion and safer large-file output

- **STFS packages convert** - single-file XBLA/XBLIG packages now convert to XISO, CSO, CCI or ZAR from the Convert tab. Extensionless packages are accepted directly, and the `$SystemUpdate` filter works for packages too.
- **FAT32 is checked up front** - the Decompress and Convert views detect a FAT32 destination that cannot hold the output and explain that NTFS or exFAT is required. A late host file-too-large failure is also treated as an environmental condition.
- **Truncated images stay quiet** - extracting a file whose data lies past the end of the image is expected input, logged at Information, and does not upload a report.
- **CCI I/O failures are environmental** - disconnected, full or failing drives during CCI compression are explained at Information.
- **Dependencies** - XISOSharp 2.1.0, CHDSharp 1.7.0, Avalonia 12.1.6, SharpCompress 0.50.9 and Microsoft.Extensions 11.0.0.
- **Tests** - 1,687 tests.

### v3.2.0 - the format-complete release

- **CCI output** - the Convert tab writes a single `.cci` file (LZ4 level 9) from the same optimized packing pipeline as CSO; `.cci` images remain fully browsable and testable.
- **Decompress tab** - turn CSO, CCI, ZAR, Xbox DVD CHD and GOD/SVOD headers back into plain ISO files, with optional output audit and safe source deletion (split sets and GOD `.data` fragments are removed as a whole).
- **Real conversion validation** - the output integrity option compares the converted file tree with the source (paths, sizes and per-file SHA-256), ignoring only a deliberately removed `$SystemUpdate` folder.
- **Image checksums** - the Explorer computes CRC-32, MD5, SHA-1, SHA-256, SHA3-256 and the xdvdfs-compatible sorted-path SHA3-256 tree hash, with a one-click copy.
- **STFS/XBLA packages** - single-file XBLA/XBLIG packages open in the Explorer (file tree, title metadata, XDBF artwork, checksums, extract-all) and pass through the Test Integrity tab, which verifies the package SHA-1 hash tree.
- **Repair and salvage** - failed images can be repaired in place (always with a `.old` backup) or rebuilt into a fresh `.salvaged.iso`.
- **Extract all, split and join** - whole-image extraction with resume and safe names, plus FATX-sized split and join for plain ISO files.
- **Broader input support** - `.xiso`/`.img` files and split `.1.iso` sets; ZAR entries with extended names are decoded, and CHD browsing uses an LRU hunk cache with background read-ahead.
- **Xbox 360 GOD/SVOD and title metadata** - GOD/SVOD containers open in the Explorer (header, `.data` folder or parent folder) and the Decompress view (header); the title panel shows name, ID, region, disc, version, publisher, developer, genre and description, and XBE logo/title/save images plus XDBF thumbnails render in-process.
- **Tests** - 1,671 tests.

### v3.1.2 - reliable drag-and-drop and correct temp-space detection

- **No more "Invalid drag source" crashes** - dragging files out of the Explorer now re-roots the drag trigger at the window when the pressed row was detached by DataGrid virtualization or an items refresh, clears the stored press on release or capture loss, and starts at most one drag per press.
- **Full temp filesystems are detected correctly** - on Linux, `/tmp` is often a separate tmpfs; free space is now checked on the filesystem that actually hosts the temp folder instead of the root drive, with a writable per-user fallback when it is full.
- **Failed extractions leave no partial files** - XISOSharp 1.4.4 removes a partially written destination after a failed or canceled copy, for local disk and custom destination stores.
- **Fewer false reports** - disk-full, access-denied, truncated, and corrupt entries are classified as expected conditions and logged at Information; only unexpected failures reach the bug-report pipeline.
- **Maintenance** - XISOSharp 1.4.4, CHDSharp 1.5.2, SharpCompress 0.50.7, and Meziantou.Analyzer 3.0.316; the solution remains ReSharper InspectCode-clean with 1,512 tests passing.

### v3.1.1 - unreadable and locked archives no longer generate bug reports

- **373 false reports eliminated** - a single Xbox Redump batch produced 373 reports when archives were still downloading, truncated, corrupt, or locked. SharpCompress format/header/deflate failures (*"Cannot determine compressed stream type"*, *"Failed to locate the Zip Header"*, *"Bad state..."*) are now recognized as user input and logged at Information.
- **7-Zip fallback for every archive format** - when the built-in extractor cannot open or decompress a `.zip`, `.rar`, `.tar`, `.gz`, or `.7z` archive, the bundled 7-Zip CLI is tried automatically. Partial output from the failed attempt is cleared first.
- **Locked archives are handled** - a file held open by a download client or sync app is detected with a permissive share probe, retried for about 30 seconds, and then explained as failed. The *"currently in use by another process"* message is no longer logged at Error.
- **No duplicate reports** - one bad archive used to upload a report during analysis and another during extraction; neither is uploaded now.
- **Docs, CI, and bundles** - the wiki and Pages documentation now share the same side menu, CI enforces zero InspectCode findings and validates the docs build, and all six release bundles are verified for contents, naming, and Unix execute bits.

### v3.1.0 - fewer false bug reports for game archives, locked images, and unopenable files

- **Game-specific Xbox archives are recognized as user input** - ZIPs using the Xbox *XMem LZX* compression (method 21, e.g. Forza Horizon) cannot be decoded by any general-purpose tool, including the bundled 7-Zip, and are now skipped with a clear message instead of uploading two bug reports per file.
- **An image held open by another program can still be browsed** - the Explorer now opens images with read/write sharing - including split `.1.cso` part sets via XISOSharp 1.4.3 - so a sync client, antivirus, or another process keeping the image open no longer blocks browsing; an exclusively locked file is explained instead of reported.
- **Extracted files with no default application are revealed, not reported** - opening a file with no registered handler (Xbox `.xex` executables, game assets) now selects it in your file manager and logs at Information.
- **Handled compression fallbacks log at Information** - a ZIP that the built-in extractor cannot decode but the 7-Zip CLI can still extract no longer uploads a report; the handled `.7z` fallback is quieter too.
- **Maintenance** - dependency refresh (XISOSharp 1.4.3, CHDSharp 1.5.0, analyzers and test tooling); the solution is ReSharper InspectCode-clean; CI now runs the release test matrix on Windows/Linux/macOS with a tag/version guard, coverage, and an InspectCode report.

### v3.0.3 - fewer false bug reports for expected input problems

- **Invalid or unsupported images are recognized as user input** — a `.chd` that is a CD/GD-ROM image (for example Sega Chihiro arcade dumps), a PS5 `.pkg`, a truncated download, or a renamed ISO is now logged at Information and explained with a clear message instead of being uploaded as an application bug.
- **Folder-picker failures no longer generate bug reports** — a selected folder that no longer exists (deleted, disconnected drive, unavailable network share) is logged at Information with a friendly message.
- **Drag-and-drop and extract-to-temp skip unwritable drives** — the temp-folder resolver creates the candidate folder up front and falls back to the next drive when a root cannot be written (ACL restrictions, BitLocker-locked or read-only volumes), and environmental I/O failures are logged at Information.
- **Closing during a long operation no longer generates a bug report** — the timeout exit path is normal behavior and now logs at Information.
- Avalonia 12.1.4, SharpCompress 0.50.5, and analyzer/test-runner updates (build-time only).

### v3.0.2 — post-3.0.1 fixes

- **Fewer false bug reports from failing drives** — a drive reporting a *fatal device hardware error* (`ERROR_DEVICE_HARDWARE_ERROR`, Win32 483 / `0x800701E3`) during archive analysis or extraction now stops the batch with the same drive-health guidance as other hardware I/O errors, and is logged at Information instead of Error, so a dying disk no longer uploads one bug report per file.
- **Locked output files no longer generate bug reports** — overwriting an existing result briefly retries the delete while another process holds it (an emulator, antivirus, or Explorer preview); a file that stays locked is reported as failed with guidance to close the application using it. The same applies when **Delete Originals** cannot remove a locked source.
- **XISOSharp 1.4.2** — invalid ZAR inputs are still classified as *invalid image* even though the library now returns a failure result instead of throwing, and device/network failures during archive analysis log at Information.
- Analyzer packages updated (Meziantou 3.0.294, Roslynator 5.0.1) — build-time only.

### v3.0.1 — reliability patch

- **Fewer false bug reports** — a tested file whose move to `_success`/`_failed` fails because another process holds it (antivirus, download manager, cloud sync) is still reported as failed and the batch continues, but it is logged at Information instead of Error, so it is no longer auto-uploaded as an application bug. The same applies when the source cannot be opened and the cloud-copy fallback hits a sharing violation. Unreadable Linux/macOS system mounts (`/root`, `/.snapshots`, `/sys/kernel/tracing`) are skipped at Debug during the startup temp scan instead of warning once per mount point.
- **In-order progress reporting** — the CSO, ZAR, and CHD progress adapters now report synchronously (`SynchronousProgress<T>`) instead of posting callbacks to the thread pool, so percentages can no longer race and appear out of order or move backwards.
- **Green CI on all platforms** — platform-dependent tests skip correctly on Linux/macOS, and the full suite passes on Windows, Linux, and macOS.

### v3.0.0 — cross-platform Avalonia port, CHD support & structured logging

- **Cross-platform UI** — the application was ported from WPF to **[Avalonia](https://avaloniaui.net/)** and now runs on **Windows, Linux, and macOS** (x64 and ARM64) with the same dark theme and layout. All image libraries (XISOSharp, ZArchiveSharp, CHDSharp, SharpCompress) are pure managed code with no native dependencies, and the optional 7-Zip CLI fallback is bundled for every platform (`7za.exe`/`7za_arm64.exe`, `7zz_linux_x64`/`7zz_linux_arm64`, or the universal `7zz_osx`).
- **CHD output format** — convert Xbox and Xbox 360 ISOs to **CHD** (`.chd`, CHD v5 with the chdman `createdvd` preset) alongside XISO/ZAR/CSO.
- **CHD integrity testing** — test Xbox DVD CHD files, including an optional deep scan that verifies every hunk and checksum plus the Xbox filesystem structure.
- **CHD explorer** — browse and extract files from CHD images directly, with hunk decompression on demand.
- **Serilog logging pipeline** — all logging now runs through [Serilog](https://serilog.net/): the on-screen viewer, a rolling daily log file (`%LocalAppData%\XISOStudio\logs`), and automatic forwarding of every Warning-or-higher event to the bug report API.
- **Complete bug reports** — every report includes Environment Details (app name/version, OS and Windows version, architecture, bitness, processor count, base directory, temp path), Error Details, and Exception Details (type, message, source, stack trace, including nested exceptions).
- **Selectable file lists** — after choosing an input folder, the Convert and Test views list every supported file with a **Select** checkbox, file name, and size. Tick the files you want and click **Start**; only ticked files are processed. **Select All** / **Deselect All** toggle the whole list in one click, and **Search Subfolders** rescans the list immediately.
- **Compressed output formats** — the Convert tab produces **ZAR** (`.zar`, ZArchive/zstd, loadable in Xenia canary) and **CSO** (`.cso`, CISO v2/LZ4, byte-identical to `xdvdfs compress`) in addition to optimized XISO; pick the format in the Options panel.
- **ISO/XISO only** — the bundled `bchunk.exe` and `.cue`/`.bin` input support were removed; supported inputs are `.iso` (Redump full-disc images or optimized XISO files) and archives (`.zip`, `.7z`, `.rar`).
- **Reliability pass** — 38 verified defects fixed across the pipeline: archives are deleted only when every entry was converted, same-named inputs can no longer overwrite each other, `Skip $SystemUpdate` is honored for already-optimized CSO/CHD inputs, split CISO cloud copies keep their part markers, a single unreadable file no longer aborts a batch, and environmental errors no longer generate bug reports. A pre-release review added further fixes: explorer extraction runs off the UI thread, drag-and-drop sources survive until the drop target finishes copying, failed extractions clean up their temp folders, split CISO sets keep their extension casing on case-sensitive file systems, and cross-mount-point moves on Linux/macOS check free space. A final pre-release review closed the remaining edge cases: a failed test whose `_failed` move also failed is no longer counted twice, an out-of-space cross-volume move is reported as a failure instead of a success, archives holding a lone split-CISO continuation part are kept, missing `.zar`/`.chd` files no longer count as invalid images, a mis-routed CHD request can no longer produce an XISO under a `.chd` name, macOS folder checks respect case-insensitive volumes, and Cancel/Exit are honored during the pre-operation cleanup scan. The on-screen log viewer is bounded and throttled (newest 2,000 lines), and XISOSharp's chunked console output is reassembled into clean lines, so heavy logging can no longer freeze the window or hide the **Cancel** button. Log messages render as plain text (no JSON-style quotes), and the batch summary drains pending UI updates first, so the last file is always included in the success/fail counts.

### v2.8.0 — powered entirely by XISOSharp

- **One conversion engine** — all ISO → XISO conversion runs in-process through [XISOSharp](https://github.com/purelogiccode/XISOSharp); the bundled `extract-xiso.exe`, `xdvdfs.exe`, and the native writer were removed (smaller download, no external processes).
- **Integrity testing and XISO Explorer** are now backed by the same library (`AuditXiso` and `XisoExplorer`).
- **Fixes** — the main window now appears immediately (startup drive probing no longer blocks it); cloud/OneDrive sources keep their original output name; already-optimized files no longer delete an existing output; **Replace Originals** no longer deletes originals (including archives) when a conversion was skipped; device I/O errors stop the batch with a drive-health message.
- **Hardening** — free-space/FAT32 pre-checks, partial-output cleanup, cross-volume move fallback, locked-archive retries.
- **Bundles** — release ZIPs include `LICENSE.txt`, `ReadMe.md`, and `WhatsNew.md`.

Read the full [What's New](WhatsNew.md) or browse the [Release Notes](docs/Release-Notes.md).

---

## Screenshots

![Convert Tab](screenshot.png)
*Batch conversion interface with real-time progress monitoring*

![Test Tab](screenshot2.png)
*ISO integrity testing with batch organization*

![Explorer Tab](screenshot3.png)
*XISO file browser*

---

## Key Features

### 🔄 Batch Conversion
- **Conversion Engines**: All conversion is performed in-process by [XISOSharp](https://github.com/purelogiccode/XISOSharp) for XISO/ZAR/CSO/CCI and by [CHDSharp](https://github.com/purelogiccode/CHDSharp) for CHD decoding/verification and Linux/macOS CHD encoding. Windows bundles MAME `chdman` as the primary CHD encoder (faster) and falls back to CHDSharp if needed
- **Output Formats**: Optimized **XISO** (`.iso`), **ZAR** (`.zar`, ZArchive/zstd - Xenia canary loads it directly), **CSO** (`.cso`, CISO v2/LZ4), **CCI** (`.cci`, single file), or **CHD** (`.chd`, CHD v5 with the chdman `createdvd` preset) - selected per batch on the Convert tab
- **Decompression**: Turn CSO, CCI, ZAR, Xbox DVD CHD and GOD/SVOD images back into plain ISO files, with optional output audit and safe source deletion
- **Smart Processing**: Removes video partitions and padding, converting Redump ISOs to playable XISO format
- **Archive Support**: Process `.zip`, `.7z`, and `.rar` files directly with high-performance extraction via SharpCompress; if internal extraction fails for any archive format, partial output is cleared and the bundled 7-Zip CLI retries automatically
- **Encrypted Archive Detection**: Automatically detects password-protected archives and provides clear guidance for manual extraction, preventing cryptic extraction failures
- **System Update Removal**: Option to skip folders named exactly `$SystemUpdate` for additional space savings (similarly named folders are preserved)
- **XBE Media-Enable Patch**: Extract-xiso-compatible checkbox (on by default) that changes the final byte (`7D` -> `EB`) of each matching occurrence of the exact media-check pattern in `.xbe` files so games can run from HDD on modded/softmod Xbox; `.xex` files and non-matching/already-patched `.xbe` files are untouched. Emulators do not need it; uncheck for byte-identical output. Applies to every output format, and integrity validation accepts the exact intentional patch while enabled.
- **Skip Already Optimized**: Images that already carry the optimized XISO tag are detected and skipped unless **Skip $SystemUpdate** is enabled or **Apply XBE media-enable patch** is checked (with the default-on patch option, already-optimized images are rewritten so qualifying `.xbe` files can be patched; uncheck it to allow skipping).

### ✅ Integrity Testing
- **Structural Validation**: Deep traversal of the XDVDFS file tree (ISO, CSO, CCI, and the Xbox filesystem inside CHD images), the ZAR archive tree, or the SHA-1 hash tree of an XBLA/XBLIG STFS package
- **Deep Surface Scan**: Optional sequential read of the entire image - every sector for ISO/CSO, every LZ4 sector for CCI, every decompressed block for ZAR, every CHD hunk and checksum for CHD, every STFS data block and hash table - to detect physical data corruption or bad sectors
- **All Output Formats**: Test the optimized `.iso`, `.cso`, `.zar`, and `.chd` files this app produces (split `.1.cso` part sets are recognized too)
- **Batch Organization**: Automatically organize "Passed" or "Failed" images into dedicated subfolders
- **STFS/XBLA Validation**: Verify an XBLA/XBLIG package's SHA-1 hash tree (data blocks, file chains, level tables, top hash and header hash)
- **Repair and Salvage**: Fix safely patchable defects in place (always with a `.old` backup) or rebuild every reachable file from a damaged image into a fresh `.salvaged.iso`

### 🔍 Image Explorer
- **Native Browsing**: Open any Xbox ISO, XISO, IMG, CSO, CCI, CHD, ZAR or GOD/SVOD container (header or `.data` folder), or an XBLA/XBLIG STFS package, to browse files and directories without extraction
- **Title and Container Details**: Image format, disc layout, XGD generation, Redump-size match, partitions, layer break, security sectors, split parts, compression ratio, codecs and SHA-1, plus title name/ID, region, disc number/count, version, publisher, developer, genre and description
- **Artwork**: Render the Microsoft logo, `$$XTIMAGE` title image and `$$XSIMAGE` save image from an XBE, or the XDBF thumbnail of an Xbox 360 `default.xex`
- **Checksums**: CRC-32, MD5, SHA-1, SHA-256, SHA3-256 and the xdvdfs tree hash, with one-click copy
- **Extract All**: Extract a whole image with safe names, per-file error containment and optional resume
- **Split / Join**: Split a plain ISO into FATX-sized parts and reassemble it later
- **Metadata View**: View file sizes, attributes, and directory structures directly in the UI
- **Double-Click to Open**: Open files directly from the image with their default associated applications
- **Drag & Drop Extraction**: Drag files out of the explorer to extract them to any folder (your file manager, Desktop, etc.)

### 📊 Advanced Monitoring
- **Real-time Statistics**: Track success/fail counts, elapsed time, and processed files
- **Disk Monitor**: Live monitoring of read/write speeds and drive activity to identify hardware bottlenecks (Windows performance counters; shows N/A on Linux/macOS)
- **Cloud-Aware**: Automatic detection and handling of cloud-stored files (e.g., OneDrive)
- **Automatic Updates**: Checks GitHub at startup, downloads the matching package, verifies its SHA-256 checksum, installs it in place after exit and restarts (portable ZIP/tar.gz, MSI, AppImage and macOS app bundle), with release-page fallback
- **Structured Logging**: [Serilog](https://serilog.net/) pipeline with an on-screen viewer, a rolling daily log file, and automatic bug-report forwarding for Warning-or-higher events

---

## Installation

### Prerequisites
- **Operating System**: Windows 10 (version 1809) or later / Windows 11, a modern x64/ARM64 Linux distribution, or macOS 12+ (Apple Silicon)
- **Runtime**: [.NET 11.0 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0)
- **Architecture Support**:
    - **Windows**: x64 and ARM64.
    - **Linux**: x64 and ARM64.
    - **macOS**: Apple Silicon (ARM64) only. Intel Macs are no longer built.

### Steps
1. Download the package for your platform from the [Releases](https://github.com/purelogiccode/XISOStudio/releases) page:
    - **Windows**: `XISOStudio-<version>-win-x64.zip` or `.msi`, and `XISOStudio-<version>-win-arm64.zip` or `.msi`. The MSI installs to `Program Files`, adds Start Menu and desktop shortcuts, and registers an uninstaller.
    - **Linux**: `XISOStudio-<version>-linux-x64.AppImage` / `.tar.gz`, and the matching `linux-arm64` files. Mark the AppImage executable and run it; the `.tar.gz` contains a portable folder.
    - **macOS**: `XISOStudio-<version>-macos-arm64.dmg` (Apple Silicon). Open the DMG and drag **XISO Studio** to Applications.
2. Windows portable: extract the ZIP to any folder. Linux portable: extract the `.tar.gz`.
3. Run the application:
    - **Windows**: `XISOStudio.exe` or the installed Start Menu shortcut.
    - **Linux**: `./XISOStudio` inside the extracted folder, or `./XISOStudio-<version>-linux-<arch>.AppImage` (run `chmod +x` first).
    - **macOS**: launch **XISO Studio** from Applications.

The ZIP and tar.gz packages are portable. The Windows MSI, Linux AppImage and macOS DMG add a normal desktop installation experience; all packages are framework-dependent and require the .NET 11.0 Runtime.

### Updating
XISO Studio checks GitHub for a newer release at startup. When automatic updating is available for
your installation it offers to download and install the update:

- The matching package for your platform is downloaded over HTTPS from `github.com` and verified
  against the release's `SHA256SUMS.txt` before anything is replaced.
- Progress is shown in the shared progress area; **Cancel** stops the update without closing the app.
- After staging, the app closes, a detached helper waits for the process to exit, replaces the files
  and relaunches the updated version.
- Windows portable ZIP, Linux tar.gz, Linux AppImage, macOS app bundle and Windows MSI installations
  are all supported (Windows Installer may ask for administrator permission).
- If the installation folder is read-only, the app is a development build, a package or checksum is
  missing, or a download fails, XISO Studio offers to open the [Releases](https://github.com/purelogiccode/XISOStudio/releases)
  page for a manual update instead.

---

## Usage

### Converting ISOs
1. Launch the application
2. Click **"Select Input Folder"** and choose the directory containing your ISO files
3. Click **"Select Output Folder"** to specify where converted files will be saved
4. Configure options:
    - **Apply XBE media-enable patch**: Checked by default for extract-xiso-compatible output; uncheck for byte-identical archival copies
    - **Skip $SystemUpdate**: Omit folders named exactly `$SystemUpdate` (at any depth) to save space
    - **Delete original files after successful conversion**: Remove inputs after conversion succeeds (and after validation when enabled)
    - **Check integrity of the output file**: Validate each converted output before reporting success
5. Click **"Start Conversion"** to start the batch process

### Testing Image Integrity
1. Switch to the **"Test Integrity"** tab
2. Select your input folder containing `.iso`, `.cso`, `.zar`, or `.chd` files
3. Enable **"Move Passed Files"** and/or **"Move Failed Files"** to organize results
4. Click **"Start Integrity Test"** to begin validation

### Exploring Image Contents
1. Switch to the **"Explorer"** tab
2. Click **"Browse..."** and select an Xbox `.iso`, `.xiso`, `.img`, `.cso`, `.cci`, `.zar`, `.chd` or GOD/SVOD header file, an XBLA/XBLIG STFS package, or **"Folder..."** for a GOD `.data`/parent folder
3. Browse the file tree to view contents without extraction
4. **Open Files**: Double-click any file to open it with its default application
5. **Extract Files**: Drag and drop files from the explorer to your file manager, Desktop, or any folder to extract them

---

## Conversion Engine

All conversion is performed by the **[XISOSharp](https://github.com/purelogiccode/XISOSharp)** library, with CHD output encoded by **[CHDSharp](https://github.com/purelogiccode/CHDSharp)** on Linux/macOS and by the bundled MAME `chdman` executable on Windows (with CHDSharp as fallback):

- **Approach**: Repack — reads the XDVDFS game partition and writes a new optimized XISO with files packed tightly together
- **Output Size**: Smallest — video partition, padding, and inter-file gaps are removed
- **No External Tool**: The engine is a managed library bundled with the application
- **Redump-Aware**: Automatically detects XGD1/XGD2/XGD3 and hybrid partition offsets
- **Already Optimized**: Images carrying the optimized tag are skipped automatically unless **Skip $SystemUpdate** is enabled or **Apply XBE media-enable patch** is checked (the patch option is on by default, so already-optimized images are rewritten while it is enabled)
- **XBE Media-Enable Patch**: Extract-xiso-compatible patch for qualifying `.xbe` files (on by default) so games can run from HDD on modded/softmod Xbox; uncheck for byte-identical output

### What Gets Removed

- ✅ **Video Partition** (DVD movie/demonstration) - **~7-387 MB removed**
- ✅ **End Padding** (empty sectors after last file) - **Variable**
- ✅ **System Update** (optional) - **~100-300 MB removed**

### Visual Comparison

```
Redump ISO (Original):
[Video Partition][XDVDFS: Header][Dir][File A][gap][File B][gap][File C][Padding]

XISOSharp Output:
[XDVDFS: Header][Dir][File A][File B][File C] (gaps removed, tightly packed)
                      ↑    ↑    ↑
                 Files repositioned for maximum compression
```

---

## Supported Formats

| Operation        | Supported Formats                              |
|:-----------------|:-----------------------------------------------|
| **Conversion**   | `.iso`, `.xiso`, `.img` (Redump or optimized XISO), `.zip`, `.7z`, `.rar`, XBLA/XBLIG STFS packages |
| **Output**       | `.iso` (XISO), `.zar` (ZAR), `.cso` (CSO), `.cci` (CCI), `.chd` (CHD) |
| **Decompression** | `.cso`, `.cci`, `.zar`, `.chd` (Xbox DVD CHDs), GOD/SVOD → `.iso` |
| **Testing**      | `.iso`, `.xiso`, `.img`, `.cso` (CISO, incl. split `.1.cso` part sets), `.cci` (CCI, incl. split sets), `.zar` (ZAR), `.chd` (Xbox DVD CHDs), GOD/SVOD headers (with their `.data` folders), XBLA/XBLIG STFS packages |
| **Explorer**     | `.iso`, `.xiso`, `.img`, `.cso` (CISO), `.cci` (CCI), `.zar` (ZAR), `.chd` (Xbox DVD CHDs), GOD/SVOD headers and `.data` folders, XBLA/XBLIG STFS packages |

---

## Architecture

The application follows modern software engineering principles with a clean, maintainable architecture based on **Dependency Injection** and **Service-Oriented Design**.

### Dependency Injection
Utilizes `Microsoft.Extensions.DependencyInjection` for comprehensive service management. All core logic is decoupled from the UI, enabling easier testing and modular updates.

### Logging
Logging runs through a single [Serilog](https://serilog.net/) pipeline with three sinks: the on-screen log viewer (`UiLogSink`), a rolling daily file log (`%LocalAppData%\XISOStudio\logs`), and a bug-report sink (`BugReportSink`) that forwards every **Warning-or-higher** event to the Bug Report API. Reports include complete environment, error, and exception sections; expected user/environmental errors are logged at Information level so they never generate noise.

### Testing
A comprehensive [xUnit](https://xunit.net/) test suite (`XISOStudio.Tests`) covers models, services, and image services with 1,841 tests, using [Moq](https://github.com/devlooped/moq) for mocking.

### Technical Documentation
For a deep dive into the XDVDFS format, binary file structures, and the conversion algorithm, see the [XDVDFS Technical Documentation](docs/XDVDFS-Technical-Documentation.md). The full documentation (including installation, usage, troubleshooting, architecture, and [release notes](docs/Release-Notes.md)) lives in the [docs folder](docs/index.md) and is published both as the repository wiki and as the [GitHub Pages site](https://purelogiccode.github.io/XISOStudio/) — the wiki uses `docs/_Sidebar.md` and the Pages site uses `docs/_layouts/default.html`, so both get the same side menu. Highlights of the latest release are summarized in [What's New](WhatsNew.md).

---

## System Requirements

| Component    | Minimum Requirement                                                   |
|:-------------|:----------------------------------------------------------------------|
| OS           | Windows 10 (1809)+ / Windows 11, modern Linux (x64/ARM64), macOS 12+ (Apple Silicon) |
| .NET Runtime | .NET 11.0 Runtime                                                     |
| Processor    | x64 or ARM64 architecture                                             |
| RAM          | 4 GB recommended                                                      |
| Storage      | Varies based on ISO collection size                                   |

---

## Safety & Reliability

- **Atomic Operations**: Converted files are verified before originals are deleted
- **Archive-Safe Replace Originals**: an archive is deleted only when every entry was extracted and every extracted image was converted; skipped or unprocessed entries keep the archive
- **Automatic Cleanup**: [`TempFolderCleanupHelper`](XISOStudio/Services/TempFolderCleanupHelper.cs) removes orphaned temporary files on startup or after crashes — only app-created GUID work folders older than six hours, so user folders with the same prefix and another instance's active folders are never touched
- **Concurrency-Safe Explorer and Shutdown**: background copy-outs hold an explorer lease so the image can't be disposed mid-extraction, and the close confirmation can't be bypassed or shown twice
- **Fallback Temp Drives**: Automatically searches alternative local drives when the system temp drive lacks sufficient space for archive extraction
- **Robust Error Handling**: Comprehensive exception handling with [Serilog](https://serilog.net/) structured logging; every Warning-or-higher event is automatically forwarded to the bug report API with full environment and exception details
- **Network Resilience**: Full support for UNC paths and mapped network drives with automatic retry logic for transient network failures
- **Cloud-Aware Retry**: Automatic retries with exponential backoff for cloud-synced files (OneDrive, etc.)
- **Encrypted Archive Handling**: Gracefully detects password-protected and encrypted archives, providing clear user guidance instead of cryptic errors
- **Process Isolation**: The 7-Zip CLI archive fallback and Windows `chdman` CHD encoder run as isolated child processes with cancellation support
- **Verified Automatic Updates**: Release packages are downloaded over HTTPS and checked against the published `SHA256SUMS.txt`; a detached helper waits for the app to exit, replaces the files and restarts, or offers the release page when in-place updating is unavailable

---

## Acknowledgements

- **[Avalonia](https://avaloniaui.net/)** - Cross-platform .NET UI framework the application is built on
- **[XISOSharp](https://github.com/purelogiccode/XISOSharp)** - XISO/XDVDFS reading, writing, and conversion library that powers XISO/ZAR/CSO/CCI conversion, decompression, recovery, validation, hashing, integrity testing, and exploration
- **[CCISharp](https://github.com/purelogiccode/CCISharp)** - CCI/CCIM container reader used for CCI validation and integrity testing
- **[ZArchiveSharp](https://github.com/purelogiccode/ZArchiveSharp)** - ZArchive/zstd compression library used for ZAR output and reading
- **[StfsSharp](https://github.com/purelogiccode/STFSSharp)** - Xbox 360 STFS/GOD reader used for SVOD fragment mapping, XContent title metadata, STFS package exploration/extraction and SHA-1 hash-tree validation
- **[CHDSharp](https://github.com/purelogiccode/CHDSharp)** - CHD (Compressed Hunks of Data) reading, verification, and creation, used for CHD decoding/verification, Linux/macOS CHD output, Windows fallback encoding, and Xbox CHD testing/exploration
- **[MAME chdman](https://www.mamedev.org/)** - Bundled Windows `chdman` executable used as the primary CHD encoder
- **[Serilog](https://serilog.net/)** - Structured logging pipeline (log viewer, rolling file log, and bug report sinks)
- **[SharpCompress](https://github.com/adamhathcock/sharpcompress)** - High-performance archive extraction
- **[7-Zip](https://7-zip.org/)** - Bundled console fallback used when SharpCompress cannot extract an archive (any format, not only `.7z`)

---

## License

This project is licensed under the GNU General Public License v3.0 – see the [LICENSE.txt](LICENSE.txt) file for details.

---

<p>
  ⭐ <strong>If you find this tool useful, please give us a Star on GitHub!</strong> ⭐
</p>

<p>
  <a href="https://www.purelogiccode.com">Pure Logic Code</a>
</p>