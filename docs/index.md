# XISO Studio — Documentation

| Getting Started | Using the App | Technical Reference | Project |
|---|---|---|---|
| **Home** | [Usage Guide](Usage-Guide.md) | [Architecture](Architecture.md) | [Repository](Repository.md) |
| [Installation](Installation.md) | [Conversion Methods](Conversion-Methods.md) | [XDVDFS Technical Docs](XDVDFS-Technical-Documentation.md) | [Building from Source](Building-from-Source.md) |
| | [XISO Explorer](XISO-Explorer.md) | [Troubleshooting & FAQ](Troubleshooting-and-FAQ.md) | [Release Notes](Release-Notes.md) |

---

Welcome to the official documentation for **XISO Studio** — a high-performance, cross-platform (Avalonia) utility built for the Xbox preservation and emulation community. Convert, verify, and explore Xbox and Xbox 360 images (ISO, CSO, CCI, ZAR, CHD and GOD/SVOD), powered by the XISOSharp, CCISharp, StfsSharp and CHDSharp libraries.

- **Repository:** <https://github.com/purelogiccode/XISOStudio>
- **Website:** <https://www.purelogiccode.com>
- **License:** GNU General Public License v3.0
- **Current version:** 3.4.0 (December 2026) - see the [Release Notes](Release-Notes.md#340)
- **Platform:** Windows x64/ARM64, Linux x64/ARM64, and macOS Apple Silicon, .NET 11.0 Runtime

---

## What This Tool Does

**XISO Studio** streamlines the process of converting standard Xbox and Xbox 360 disc images (Redump ISOs) into the optimized, trimmed **XISO** format used by original Xbox consoles, emulators, and FTP transfer tools.

The application combines:

1. The **[XISOSharp](https://github.com/purelogiccode/XISOSharp)** conversion engine, which repacks the XDVDFS game partition into an optimized, tightly packed XISO (and its ZAR, CSO and CCI containers), and **[CHDSharp](https://github.com/purelogiccode/CHDSharp)**, which reads/verifies CHD images and encodes CHD on Linux/macOS; Windows uses the bundled MAME `chdman` executable as the primary CHD encoder with CHDSharp as fallback.
2. A **Decompress** view that turns any of those containers — plus GOD/SVOD — back into a plain ISO.
3. An **integrity tester** that deeply validates the XDVDFS filesystem structure (ISO/CSO/CCI, and the Xbox filesystem inside CHD images), the ZAR archive tree or an XBLA/XBLIG STFS package's SHA-1 hash tree, with an optional deep scan for physical media or block errors, and in-place repair or salvage of failed images.
4. A built-in **Image Explorer** that browses the contents of an Xbox ISO, XISO, IMG, CSO, CCI, ZAR, CHD or GOD/SVOD container, or an XBLA/XBLIG STFS package, without extracting it, with title metadata, container details, checksums, XBE/XDBF artwork, whole-image extraction and split/join tools.

Whether you are managing a large collection of game backups, preparing files for an Xbox hard drive, or verifying the integrity of your dumps, the application provides a user-friendly interface with powerful batch processing capabilities.

---

## Feature Highlights

| Area | Capabilities |
|---|---|
| **Batch Conversion** | XISOSharp and CHDSharp conversion engines (with bundled chdman as the Windows primary CHD encoder), XISO/ZAR/CSO/CCI/CHD output formats, ISO/XISO/IMG input (Redump full-disc images or optimized XISO files), XBLA/XBLIG STFS package input, archive input (`.zip`, `.7z`, `.rar`), optional `$SystemUpdate` removal, configurable extract-xiso-compatible `.xbe` media-enable patch (on by default; uncheck for byte-identical output), replace-originals mode, source-vs-output validation with per-file SHA-256 |
| **Decompression** | CSO, CCI, ZAR, Xbox DVD CHD and GOD/SVOD back to plain ISO, with optional output audit and safe removal of the source (split sets deleted as a whole) |
| **Integrity Testing** | Structural XDVDFS validation for ISO/XISO/IMG/CSO/CCI and the Xbox filesystem inside CHD images, ZAR archive validation, STFS/XBLA package SHA-1 hash-tree validation, optional deep scan, in-place repair (with `.old` backup) and salvage to a fresh ISO, automatic move of passed/failed files into organized subfolders |
| **Image Explorer** | Native browsing inside ISO/XISO/IMG/CSO/CCI/ZAR/CHD/GOD-SVOD images and XBLA/XBLIG STFS packages, title metadata and container details, image/XDBF artwork, CRC-32/MD5/SHA-1/SHA-256/SHA3-256 and xdvdfs tree hashes, whole-image extraction with resume, FATX split/join, file metadata, double-click to open, drag-and-drop extraction |
| **Monitoring** | Real-time success/fail/skip counters, per-drive read/write speed indicators (Windows), elapsed-time tracking, memory usage |
| **Reliability** | Configurable `.xbe` media-enable patching (extract-xiso-compatible, on by default; disable for byte-identical output and strict checksum validation), verified automatic updates, atomic replace-originals workflow (archives are deleted only when every entry was converted), per-file error isolation, age-checked temp-folder cleanup, fallback temp drives, network path (UNC) support with retry logic, cloud-aware (OneDrive) retries, encrypted-archive detection, lease-guarded explorer and close handling |
| **Support** | In-app bug reporting and verified automatic updates (download, SHA-256 check, in-place install and restart) with release-page fallback |

---

## Screenshots

| | |
|---|---|
| ![Convert Tab](https://raw.githubusercontent.com/purelogiccode/XISOStudio/master/screenshot.png) | ![Test Tab](https://raw.githubusercontent.com/purelogiccode/XISOStudio/master/screenshot2.png) |
| *Batch conversion with real-time monitoring* | *Integrity testing with batch organization* |
| ![Explorer Tab](https://raw.githubusercontent.com/purelogiccode/XISOStudio/master/screenshot3.png) | |
| *XISO file browser* | |

---

## Documentation Map

| Page | Contents |
|---|---|
| [Installation](Installation.md) | System requirements, download, first run, upgrading |
| [Usage Guide](Usage-Guide.md) | Complete walkthrough of every tab (Convert, Test Integrity, Decompress, Explorer), option and indicator |
| [Conversion Methods](Conversion-Methods.md) | How the XISOSharp conversion engine works, the output formats, and decompression |
| [XISO Explorer](XISO-Explorer.md) | Browsing, opening, extracting, hashing, splitting and joining inside an ISO, XISO, IMG, CSO, CCI, ZAR, CHD or GOD/SVOD container, plus title metadata and artwork |
| [Troubleshooting & FAQ](Troubleshooting-and-FAQ.md) | Common errors, known issues, frequently asked questions |
| [Architecture](Architecture.md) | Codebase design, services, dependency injection, data flow |
| [XDVDFS Technical Docs](XDVDFS-Technical-Documentation.md) | Binary format internals and the XISO conversion algorithm |
| [Building from Source](Building-from-Source.md) | Prerequisites, build, and test instructions |
| [Repository](Repository.md) | Repository layout, releases, contributing, and license |
| [CI & Releases](CI-and-Releases.md) | Build pipeline, bundle contents, wiki/Pages deployment |
| [Release Notes](Release-Notes.md) | Version history and detailed release notes |
| [What's New](https://github.com/purelogiccode/XISOStudio/blob/master/WhatsNew.md) | Highlights of the latest release |

---

## Quick Start

1. **Download** the package for your platform from the [Releases](https://github.com/purelogiccode/XISOStudio/releases) page: Windows ZIP or MSI, Linux AppImage or tar.gz, or the macOS DMG. The ZIP/tar.gz packages are portable; the MSI and DMG add desktop installation.
2. **Launch** `XISOStudio.exe` on Windows or `./XISOStudio` on Linux/macOS (requires the [.NET 11.0 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0)).
3. On the **Convert** tab, select an **input folder** containing your ISO files and an **output folder** for the converted XISOs.
4. Optionally enable **Skip $SystemUpdate**; **Check integrity of the output file** is enabled by default. **Apply XBE media-enable patch** is also checked by default for extract-xiso-compatible output (uncheck it for byte-identical archival copies). Click **Start Conversion** and monitor progress in real time.

---

## Acknowledgements

- **[Avalonia](https://avaloniaui.net/)** — cross-platform .NET UI framework the application is built on
- **[XISOSharp](https://github.com/purelogiccode/XISOSharp)** — XISO/XDVDFS reading, writing, and conversion library that powers XISO/ZAR/CSO/CCI conversion, decompression, recovery, validation, hashing, integrity testing, and exploration
- **[CCISharp](https://github.com/purelogiccode/CCISharp)** — CCI/CCIM container reader used for CCI validation and integrity testing
- **[ZArchiveSharp](https://github.com/purelogiccode/ZArchiveSharp)** — ZArchive/zstd compression library used for ZAR output and reading
- **[StfsSharp](https://github.com/purelogiccode/STFSSharp)** — Xbox 360 STFS/GOD reader used for SVOD fragment mapping, XContent title metadata, STFS package exploration/extraction and SHA-1 hash-tree validation
- **[CHDSharp](https://github.com/purelogiccode/CHDSharp)** - CHD (Compressed Hunks of Data) reading, verification, and creation for CHD output and Xbox CHD testing/exploration
- **[MAME chdman](https://www.mamedev.org/)** - bundled Windows `chdman` executable used as the primary CHD encoder, with CHDSharp as fallback
- **[SharpCompress](https://github.com/adamhathcock/sharpcompress)** - high-performance archive extraction
- **[7-Zip](https://7-zip.org/)** - bundled console fallback used when SharpCompress cannot extract an archive

---

*If you find this tool useful, please give the repository a star on GitHub!*

---

*This documentation is published automatically to the [GitHub wiki](https://github.com/purelogiccode/XISOStudio/wiki) and [GitHub Pages](https://purelogiccode.github.io/XISOStudio/) on every change. Both destinations show the same side menu: the wiki renders [`_Sidebar.md`](https://github.com/purelogiccode/XISOStudio/blob/master/docs/_Sidebar.md), and the Pages site renders [`_layouts/default.html`](https://github.com/purelogiccode/XISOStudio/blob/master/docs/_layouts/default.html).*
