# What's New in XISO Studio

<!-- Keep this file focused on the newest release. Full history lives in docs/Release-Notes.md. -->

## Version 3.4.0

**Release date:** December 2026

Version 3.4.0 adds the bundled Windows **chdman** CHD encoder, broadens the
archive-extraction fallback to every internal SharpCompress failure, refreshes
the imaging libraries, and applies a deep-review pass across conversion,
archives, hashing, integrity testing, the explorer, the updater and the UI.

### Highlights

- **Faster CHD encoding on Windows** - `chdman.exe` / `chdman_arm64.exe` are now
  bundled as the primary Windows CHD encoder using the `createdvd` preset
  (4096-byte hunks, `lzma,zlib,huff,flac`). If `chdman` is missing, fails or
  produces an invalid CHD, the managed CHDSharp encoder is used automatically.
  Linux and macOS continue to use CHDSharp as their only CHD encoder.
- **Archive fallback for every extraction failure** - the bundled 7-Zip CLI is
  updated to 26.02 and is now tried whenever internal SharpCompress extraction
  fails for any archive format, not only `.7z` or unsupported compression
  methods. Partial output is cleared first, unsafe entries remain tracked so
  archives are not deleted prematurely, SharpCompress entry copies observe
  cancellation, and the 7-Zip fallback drains its process before returning on
  cancel.
- **Data integrity and hashing** - ZAR-to-ISO conversion and ZAR copy-out now
  verify exact entry lengths instead of silently accepting truncated data;
  malformed ZAR directory entries fail integrity tests; ZAR open failures
  distinguish missing/access/I/O conditions from corrupt archives; corrupt CHD
  hunks are classified as invalid input; locked STFS packages are detected,
  rejected as non-ISO input and hashed through a write-shared package reader;
  empty-volume tree hashes return whole-image hashes cleanly; XISO and CHD
  structural audits honor cancellation; disc-layout metadata is read through a
  write-shared stream.
- **Explorer and UI reliability** - images open off the UI thread with
  cancellation and generation guards; environmental explorer I/O is logged at
  Information; salvage outputs never overwrite existing files; split, join,
  repair and salvage show the Cancel control; failed dialog/shutdown races no
  longer report as errors; the disk-monitor status no longer overwrites live
  progress text; preview feedback shows when no image is open; temporary
  extraction names reject trailing dots/spaces and `CONIN$`/`CONOUT$`; file-open
  failures use OS-neutral wording.
- **Updater and startup hardening** - log-sink setup failures fall back to a
  minimal logger so startup and the update helper still run; failed updates
  clean staged files and AppImage copies; failed MSI updates relaunch the
  original executable for custom folders; stale update staging directories are
  cleaned at startup; update package extraction and helper staging observe
  cancellation; duplicate startup error reports and environmental Warning logs
  are fixed.
- **Dependencies** - XISOSharp 2.3.0, CHDSharp 1.7.9,
  Meziantou.Analyzer 3.0.362 and `actions/upload-pages-artifact@v5`.
- **Tests** - 1,841 tests pass, the solution builds with 0 warnings and
  InspectCode reports 0 findings.

## Version 3.3.6

**Release date:** December 2026

Version 3.3.6 makes the extract-xiso-compatible **XBE media-enable patch**
configurable and enabled by default, and applies a deep-review pass across the
conversion, archive, updater and image-handling pipelines.

### Highlights

- **Configurable `.xbe` media-enable patch** - the Convert tab's **Apply XBE
  media-enable patch** checkbox is checked by default. Only `.xbe` files
  containing the exact 8-byte media-check pattern (`E8 CA FD FF FF 85 C0 7D`)
  change, with the final byte of each matching occurrence rewritten from `7D` to
  `EB`; `.xex` files and non-matching/already-patched files stay untouched.
  Uncheck it for byte-identical archival output. Conversion validation accepts
  only the exact deterministic patch while the option is enabled, and
  decompression, repair and salvage remain byte-preserving.
- **Consistent conversion behavior** - the patch applies to all five output
  formats (XISO, ZAR, CSO, CCI and CHD). `Skip $SystemUpdate` now removes only
  folders named exactly `$SystemUpdate` at any depth, preserving similarly named
  folders such as `$SystemUpdateBackup`; ZAR filtering behaves the same whether
  the patch option is on or off; XBLA/XBLIG STFS packages can also be converted
  to CHD through a temporary optimized XISO. XISOSharp 2.2.1 adds the validation
  support and fixes.
- **Share-aware image handling** - valid ISO/CISO/CCI/ZAR/CHD/STFS images held
  open by a sync client, antivirus scanner or another reader/writer can still be
  converted, decompressed, hashed, tested and explored. CHD files are opened
  with a shared stream and classified/media-checked through the open instance.
- **Safer archives and clearer reporting** - archive entries with unsafe Windows
  names (traversal, invalid characters, reserved device names, trailing dots or
  spaces) are skipped instead of failing extraction or creating alternate data
  streams; encrypted and malformed archives are classified as input conditions
  without automatic bug reports, and archive-info scans honor cancellation.
- **Updater hardening** - staged file payloads are re-verified against their
  SHA-256 hash before applying, MSI upgrades check exit codes and time out
  instead of hanging, portable updates roll back on mid-copy failure, cancelled
  or failed launches clean up staged files, root install paths and AppImage
  symlinks are handled correctly, Program Files installations stay MSI-managed
  even when elevated, and startup update checks cannot overlap a running batch.
- **Dependencies and tests** - XISOSharp 2.2.1 and Meziantou.Analyzer 3.0.359;
  1,835 tests pass, the solution builds with 0 warnings and InspectCode reports
  0 findings.

## Version 3.3.5

**Release date:** December 2026

Version 3.3.5 adds **verified automatic updates**. When a newer GitHub release is
available, XISO Studio can now download the matching package, verify its
SHA-256 checksum, install it in place after closing, and restart itself -
while still offering the release page as a fallback.

### Highlights

- **One-click in-place updates** - at startup the update prompt offers to
  download and install the new version instead of only opening the release
  page. Download and preparation progress appear in the shared progress area
  and can be canceled without closing the app.
- **Package selected for your installation** - Windows portable ZIP folders
  are updated in place, Windows MSI installations upgrade through Windows
  Installer (with the expected UAC prompt), Linux AppImages are replaced
  atomically, Linux portable tar.gz folders are updated in place, and macOS
  app bundles are replaced from the DMG.
- **Verified and safe** - packages are downloaded over HTTPS from
  `github.com` and checked against the release's `SHA256SUMS.txt`. ZIP and
  tar.gz payloads reject path traversal, links and device entries; update
  files are verified before the detached helper waits for the running app to
  exit, replaces files atomically, and relaunches the updated version.
- **Graceful fallback** - automatic updating is unavailable for development
  builds, read-only application folders, missing packages or missing/invalid
  checksums; those cases (and download failures) log at Information and offer
  the release page for a manual update instead of generating a bug report.
- **Dependencies** - GitHub Actions workflow actions and
  Meziantou.Analyzer 3.0.358 updated via Dependabot.
- **Tests** - 1,811 passing; InspectCode reports 0 findings; the solution
  builds with 0 warnings.

## Version 3.3.4

**Release date:** December 2026

Version 3.3.4 fixes conversion validation failures caused by XISOSharp's
optional `.xbe` media-enable patch (GitHub issue #5) and applies a deep-review
pass across file handling, explorer metadata, UI state, packaging, and bug
reporting. Converted images are now byte-identical to their source, split sets
and GOD containers are handled consistently on cloud and move paths, and
expected environmental conditions stay out of automatic bug reports.

### Highlights

- **`.xbe` files are preserved byte-for-byte (issue #5)** - XISOSharp's optional
  media-enable patch is disabled for every conversion, decompression, salvage
  and repair operation through `XisoLibraryScope`. Sources that contain the
  patch pattern are no longer rewritten, so source-vs-output validation no
  longer reports checksum mismatches.
- **Locked images remain fully browsable** - metadata, container details, XBE
  previews and GOD/SVOD folder resolution use share-aware reads, including a
  fallback for GOD titles while a writer holds the header open. Explorer loads,
  directory navigation, XBE previews and hash jobs use generation guards so
  stale results cannot overwrite a newer image.
- **Safer multi-part and cloud workflows** - split `.1.iso` sets are
  decompressed as one image and hidden continuation parts no longer appear as
  convertible files. Cloud copies preserve `.1.iso` names and GOD header/data
  layout, Replace Originals removes every part and GOD fragment, extensionless
  STFS packages convert from explicit file lists, and multi-part moves reject
  destination collisions before moving anything and roll back on failure.
- **Safer explorer and recovery actions** - join writes to a temporary file
  before replacing an existing image, repair/salvage/split/join participate in
  window-close waits and Cancel, unsafe image entry names are refused in
  temporary extractions, duplicate drag names are made unique, XBE preview
  streams are released, and the startup failure path exits instead of hanging.
- **Quieter, more accurate error handling** - cloud provider errors are detected
  through inner exceptions, disk-full detection handles Unix `ENOSPC`, archives
  pre-check FAT32 4 GB limits per entry, and file-too-large catches cover CHD,
  compression and decompression. Locked or missing ZAR/CHD/STFS images count as
  unavailable rather than invalid, nested `$SystemUpdate` folders are ignored by
  validation, and picker/dialog/link failures log at Information.
- **Bug reports, packaging and CI hardening** - fatal shutdown paths no longer
  send duplicate reports, the URL opener accepts only HTTP/HTTPS, temp-path
  checks canonicalize symlinks, the Linux packaging script uses an absolute
  output path with partial-AppImage cleanup, and the release workflow requires
  exactly matching `Version`, `AssemblyVersion` and `FileVersion` fields.
- **Tests** - 1,764 passing; InspectCode reports 0 findings; the solution builds
  with 0 warnings.

## Version 3.3.3

**Release date:** December 2026

Version 3.3.3 is a reliability patch for archive extraction and destination
filesystem limits. Valid `.7z` archives that use a very large LZMA2 dictionary
now extract through the bundled 7-Zip CLI instead of failing, and the Unix
`EFBIG` file-size limit is recognized as an environmental condition with an
actionable message.

### Highlights

- **Large-dictionary 7z archives extract** - SharpCompress rejects 7z archives
  whose LZMA/LZMA2 dictionary is larger than its decoder supports (for example
  7-Zip's 2 GB dictionary) with an internal `InvalidParamException`. That
  condition is now classified as a valid input variant instead of an
  application defect, and extraction automatically retries with the bundled
  7-Zip CLI. Archives no longer fail after a partial extraction or generate a
  bug report.
- **Unix file-size limits are explained** - .NET maps the Unix `EFBIG` error to
  `ArgumentOutOfRangeException` with the message *"Specified file length was
  too large for the file system."*, which previously reached the generic error
  path. It is now recognized as a destination filesystem limit: the partial
  output is deleted, the event is logged at Information, and the message
  explains that the output folder must be on a filesystem that supports large
  files.
- **Dependencies** - CHDSharp 1.7.4 (read-path parity fixes) and
  Meziantou.Analyzer 3.0.354.
- **Tests** - 1,732 passing; InspectCode reports 0 findings; the solution builds
  with 0 warnings.

## Version 3.3.2

**Release date:** December 2026

Version 3.3.2 fixes archive conversion for multi-image and split-image
archives, names outputs after the archive, and removes the long pause that an
unreachable mapped network drive could add to startup and to every batch.

### Highlights

- **Every image in an archive converts** - `.zip`, `.7z` and `.rar` inputs no
  longer stop after the first ISO. Every ISO/XISO/IMG inside is extracted and
  converted, so multi-disc archives produce one output per disc. Split ISO sets
  (`game.1.iso` + `game.2.iso`) are read as a whole through their first part
  instead of being converted as two independent images.
- **Outputs keep the archive name** - a single-image archive names its output
  after the archive (for example `Outlaw Volleyball (Europe) (Beta).chd`)
  instead of the short internal image name (`dnl-ovp.chd`). Multi-image
  archives keep each entry's name so the discs remain distinguishable.
- **Temporary-folder cleanup no longer stalls** - the cleanup scan checks a
  drive's type before asking Windows whether it is ready. Disconnected mapped
  network and optical drives are skipped without probing, so they no longer
  add 20-60 seconds to startup or to the pre-operation cleanup before a batch.
  The same ordering fix applies to the disk monitor's fallback drive search.
- **Cleanup progress is logged** - the log now shows the scan start, elapsed
  time, orphaned-folder count, removed folders, and the pre-operation duration,
  so a long cleanup is no longer silent.
- **Dependencies** - Meziantou.Analyzer 3.0.346, Microsoft.NET.Test.Sdk
  18.13.0, Microsoft.Extensions.DependencyInjection/Http 11.0.1 and
  System.Diagnostics.PerformanceCounter 11.0.1.
- **Tests** - 1,725 passing; InspectCode reports 0 findings; the solution builds
  with 0 warnings.

## Version 3.3.1

**Release date:** December 2026

Version 3.3.1 is a reliability patch for damaged installations and vanished source
paths, bundled with the XISOSharp 2.2.0 and ZArchiveSharp 1.5.0 library updates.

### Highlights

- **Damaged installations stay quiet** - a missing or quarantined `XISOSharp`,
  `ZArchiveSharp` or `CHDSharp` assembly is treated as an installation problem in
  every explorer path (browse, drag-out, open, navigate, split and join) and in the
  dispatcher, background-task and startup handlers. The app shows the reinstall
  guidance once per session instead of producing an unhandled-exception bug report.
- **Vanished sources stay quiet** - when the source file or its folder disappears
  mid-batch (moved folder, unplugged drive), a failed *Replace Originals* delete is
  logged at Information and no longer generates an automatic bug report.
- **Reliable CHD reads** - CHDSharp 1.7.3's background read-ahead is disabled in the
  hash, explorer, integrity and decompression paths because it could intermittently
  return `Chderrinvaliddata`/`Chderrdecompressionerror` for valid images under
  concurrent load. The 32-hunk cache stays enabled, so repeated reads remain fast.
- **Library updates** - XISOSharp 2.2.0, ZArchiveSharp 1.5.0, Avalonia 12.2.1,
  Serilog 4.4.2, Serilog.Sinks.File 8.0.0, Meziantou.Analyzer 3.0.344 and
  xunit.runner.visualstudio 4.0.2.
- **Tests** - 1,718 passing; InspectCode reports 0 findings; the solution builds
  with 0 warnings.

## Version 3.3.0

**Release date:** November 2026

Version 3.3.0 modernizes the distribution: Windows gains native MSI installers,
Linux gains AppImages, macOS moves to a drag-to-Applications DMG, and the
macOS Intel build is retired.

### Highlights

- **Windows x64 and ARM64** - each architecture ships a portable ZIP and a native
  MSI installer. The MSI installs into `Program Files`, creates Start Menu and
  desktop shortcuts, and registers a standard uninstaller.
- **Linux x64 and ARM64** - each architecture ships a portable `.tar.gz` and an
  AppImage with a desktop entry and icon. The AppImage can be run directly after
  `chmod +x`.
- **macOS Apple Silicon** - the DMG contains a proper `XISO Studio.app` bundle;
  open the DMG and drag the app into Applications. The app is ad-hoc signed but
  not notarized, so Gatekeeper may ask for confirmation on first launch.
- **Platform matrix** - Windows x64/ARM64, Linux x64/ARM64 and macOS Apple
  Silicon only. The macOS Intel (`osx-x64`) build has been retired.
- **Runtime** - every package remains framework-dependent and requires the
  [.NET 11.0 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0).
- **Tests** - 1,717 passing; InspectCode clean; solution builds with 0 warnings.

## Version 3.2.3

**Release date:** November 2026

Version 3.2.3 is a reliability patch for the 3.2 line. It removes the remaining
automatic bug reports for expected environmental and input conditions, validates
split-image joins before calling the engine, and refreshes the dependency set.

### Highlights

- **Locked temp folders stay quiet** - a folder held open by antivirus, an indexer,
  or a viewer is retried and logged at Information. It is left for the age-based
  cleanup instead of being uploaded as a defect.
- **Not-ready and disconnected drives are environmental** - `ERROR_NOT_READY`,
  unplugged USB/optical drives, and vanished drives are recognized during archive
  analysis, extraction, conversion, decompression, folder scans, and batch
  processing, with reconnect/insert-media guidance.
- **Damaged CCI data is invalid input** - a CCISharp `CCI read failed at sector ...`
  error marks the image as corrupt or unsupported instead of reporting an
  application failure.
- **Missing engine assemblies are installation problems** - a missing or
  quarantined `XISOSharp`, `ZArchiveSharp`, or `CHDSharp` component now gives
  reinstall guidance and stays out of the bug-report pipeline in the explorer's
  metadata, directory, hash, preview, and extraction paths.
- **Join validates the first part** - only `<name>.1.iso` can start a join;
  continuation parts, plain ISOs, and compressed containers such as `.zar`/`.cso`/
  `.cci` show an explanation instead of an engine exception.
- **Dependencies** - Avalonia 12.2.0, SharpCompress 0.50.12 (security fix),
  CHDSharp 1.7.3, Serilog 4.4.1, and Meziantou.Analyzer 3.0.343.
- **Tests** - 1,717 passing; InspectCode clean; solution builds with 0 warnings.

## Version 3.2.2

**Release date:** November 2026

Version 3.2.2 moves the application to **.NET 11** and **C# 15**. It is a
platform update only: every feature, format, and reliability fix from 3.2.1 is
unchanged, and the same six platform bundles are published.

### Highlights

- **.NET 11 runtime** - the application and its test suite now target
  `net11.0`. Install the [.NET 11.0 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0)
  before launching the framework-dependent bundles.
- **C# 15** - the projects compile with `<LangVersion>15</LangVersion>` on the
  .NET 11 SDK.
- **CI on .NET 11** - the CI and Release workflows use `dotnet-version: '11.0.x'`
  for every platform job.
- **No behavioural changes** - 3.2.1's STFS conversion, FAT32 pre-flight,
  truncated-image and CCI I/O handling are all included as-is.
- **Tests** - 1,687 tests passing; InspectCode remains clean.

## Version 3.2.1

**Release date:** November 2026

Version 3.2.1 is a reliability patch for the 3.2 line. It adds STFS package
conversion, refuses FAT32 destinations before a 4 GB write, and keeps truncated
images and expected CCI I/O failures out of the bug-report pipeline.

### Highlights

- **STFS packages convert** - single-file XBLA/XBLIG packages can now be converted
  to XISO, CSO, CCI or ZAR from the Convert tab. Extensionless packages are
  accepted directly, and the `$SystemUpdate` filter works for packages too.
- **FAT32 is checked up front** - the Decompress and Convert views detect a FAT32
  destination that cannot hold the output and explain that NTFS or exFAT is
  required. A late host `ERROR_FILE_TOO_LARGE`/`EFBIG` failure is also reported as
  an environmental condition instead of a bug report.
- **Truncated images stay quiet** - extracting a file whose data lies past the end
  of the image is treated as expected input, logged at Information, and does not
  upload a report.
- **CCI I/O failures are environmental** - disconnected, full or failing drives
  during CCI compression are explained and logged at Information.
- **Dependencies** - XISOSharp 2.1.0, CHDSharp 1.7.0, Avalonia 12.1.6,
  SharpCompress 0.50.9 and Microsoft.Extensions 11.0.0.
- **Tests** - 1,687 tests passing; InspectCode remains clean.

## Version 3.2.0

**Release date:** November 2026

Version 3.2.0 is the **format-complete release**: CCI output, a Decompress view, real conversion
validation, image checksums, STFS/XBLA packages, repair and salvage, whole-image extraction, FATX
split/join, GOD/SVOD exploration and XBE metadata/previews.

### Highlights

- **CCI output** - the Convert tab writes a single `.cci` file (LZ4 level 9) from the same optimized
  packing pipeline as CSO; `.cci` images remain fully browsable and testable.
- **Decompress tab** - turn CSO, CCI, ZAR, Xbox DVD CHD and GOD/SVOD images back into plain ISO
  files, with optional output audit and safe source deletion (split sets and GOD `.data` fragments
  are removed as a whole).
- **Real conversion validation** - the output integrity option compares the converted file tree with
  the source (paths, sizes and per-file SHA-256), ignoring only a deliberately removed
  `$SystemUpdate` folder. CHD keeps its full hunk/checksum deep verification.
- **Image checksums** - the Explorer computes CRC-32, MD5, SHA-1, SHA-256, SHA3-256 and the
  xdvdfs-compatible sorted-path SHA3-256 tree hash, with a one-click copy.
- **Container details** - the Explorer reports disc layout, XGD generation, Redump-size match,
  partitions, layer break, security sectors, split parts, compression ratio, codecs and SHA-1.
- **STFS/XBLA packages** - single-file XBLA/XBLIG packages open in the Explorer (file tree, title
  metadata, XDBF artwork, checksums, extract-all) and pass through the Test Integrity tab, which
  verifies the package SHA-1 hash tree.
- **GOD/SVOD and title metadata** - Xbox 360 Games-on-Demand containers open in the Explorer (header,
  `.data` folder or parent folder) and the Decompress view (header); the details panel shows image
  format/size, title name/ID, region, disc, version, publisher, developer, genre and description,
  and renders XBE logo/title/save images or XDBF thumbnails in-process.
- **Repair and salvage** - failed images can be repaired in place (always with a `.old` backup) or
  rebuilt into a fresh `.salvaged.iso`.
- **Extract all, split and join** - whole-image extraction with resume and safe names, plus
  FATX-sized split and join for plain ISO files.
- **Broader input support** - `.xiso`/`.img` files and split `.1.iso` sets everywhere, extensionless
  GOD headers in the Decompress view, and extensionless GOD/STFS containers in the Explorer and Test
  views; ZAR entries with extended names are decoded, and CHD browsing uses an LRU hunk cache with
  background read-ahead.

### Fixes

- **GOD/SVOD decompression is reachable** - extensionless GOD headers are now listed in the
  Decompress view instead of being filtered out by the plain-image check.
- **Delete originals removes GOD data** - deleting a decompressed GOD/SVOD source now removes the
  header and every `DataNNNN` fragment (and the empty `.data` folder), not just the header.
- **Split sets survive cloud hydration** - when a split CISO/CCI/ISO set has to be copied to a local
  temporary folder, every part is copied with its `.1`/`.2` marker, so decompression cannot run on a
  truncated set.
- **GOD `.data` folders can be hashed** - the Explorer hash command accepts a GOD/SVOD `.data`
  directory as well as the header and image files.
- **CCI integrity testing honors sharing** - CCI validation opens the container with write sharing,
  matching the Explorer and the other image formats.

### Dependencies

- **XISOSharp 1.9.0**, **CCISharp 1.1.0**, **StfsSharp 1.0.0**, **ZArchiveSharp 1.4.0**,
  **CHDSharp 1.6.3**, **SharpCompress 0.50.8**, **Avalonia 12.1.5**, **Serilog 4.4.0**.
- The solution remains free of ReSharper InspectCode findings and builds with zero warnings.

### Tests

- 1,671 tests passing across Windows, Linux and macOS.

### Upgrading

Download the archive for your platform and replace the previous files. There are no configuration or
format changes; existing 3.1.2 workflows and outputs continue to work. The new Decompress view and
GOD/SVOD support are additive.

## Version 3.1.2

**Release date:** October 2026

Version 3.1.2 is a **reliability patch for the Explorer drag-and-drop path and temporary storage**.
Dragging files out of an open image no longer crashes on Linux/X11 when the pressed row is rebuilt
before the drag starts, and a full `/tmp` filesystem is detected before extraction instead of failing
partway through. Failed extractions also remove their partial output, and expected input or
environmental failures stay out of the automatic bug reports.

### Fixes

#### Explorer drag-and-drop
- **No more "Invalid drag source" crashes.** Avalonia X11 rejects a drag whose trigger event belongs
  to a visual that is no longer attached to a window. The Explorer now re-roots the trigger at the
  window when the pressed row was detached by DataGrid virtualization or an items refresh, and clears
  the stored press on release or pointer-capture loss. Only the primary button can start a drag, and
  each press starts at most one drag operation.
- **Drag preparation failures are explained instead of reported.** Disk-full, access-denied, and
  truncated or corrupt entries now show a clear message and log at Information; only unexpected
  failures reach the bug-report pipeline.

#### Temporary storage
- **Full temp filesystems are detected correctly.** On Linux, `/tmp` is often a separate tmpfs with a
  much smaller capacity than `/`. The free-space check now queries the filesystem that actually hosts
  the temp folder instead of the root drive, so an extraction is not approved against the wrong
  volume.
- **Per-user fallback when the system temp is full.** If the system temp filesystem has no room, the
  app falls back to a writable per-user data folder before scanning other drives, which regular users
  usually cannot write to at their mount roots.
- **Failed extractions leave no partial files.** XISOSharp 1.4.4 removes a partially written
  destination after a failed or canceled copy, for both the local disk and custom
  `IFilesystem` destinations.

#### Dependencies
- **XISOSharp 1.4.4** - removes partial extraction output after a failed or canceled copy; adds
  `IFilesystem.DeleteFile` for custom destination stores.
- **CHDSharp 1.5.2**, **SharpCompress 0.50.7**, and **Meziantou.Analyzer 3.0.316** - dependency and
  analyzer refresh.

### Tests
- 1,512 tests passing; the solution remains free of ReSharper InspectCode findings and builds with
  zero warnings.

### Upgrading
Download the archive for your platform and replace the previous files. There are no configuration,
format, or workflow changes - 3.1.2 is a drop-in replacement for 3.1.1.

---

## Version 3.1.1

**Release date:** October 2026

Version 3.1.1 is a **reliability patch for 3.1.0** that closes the largest remaining source of false
bug reports. A single Xbox Redump batch produced **373 reports** when archives were still downloading,
incomplete, corrupt, or locked by another process. Those conditions are now recognised as user input,
retried with the bundled 7-Zip CLI regardless of archive format, and never uploaded as application
defects.

### Fixes

#### Archive handling
- **Unreadable Xbox archives are user input, not bugs.** SharpCompress failures such as *"Cannot
  determine compressed stream type"*, *"Failed to locate the Zip Header"*, and *"Bad state (invalid
  block type)"* now log at Information instead of Warning. A file that is still downloading, was
  truncated, or is corrupt no longer creates one report during analysis and a second during extraction.
- **Every archive format gets the 7-Zip fallback.** When the built-in extractor cannot open or
  decompress an archive, the bundled 7-Zip CLI is tried for `.zip`, `.rar`, `.tar`, `.gz`, and `.7z` -
  not just `.7z`. Many archives that SharpCompress cannot identify, including very large Xbox images
  and unusual ZIP variants, now extract successfully.
- **Failed partial extractions are cleared first.** Before the 7-Zip fallback writes into the temporary
  folder, files left by the failed attempt are removed, so a partial image cannot be mistaken for a
  successful extraction.
- **Locked archives are recognised and retried.** The lock probe now shares the file for read, write,
  and delete, so a download client or cloud-sync process holding the archive for writing is no longer
  mistaken for an exclusive lock. The friendly *"currently in use by another process"* message is now
  classified correctly (it was previously logged at Error and uploaded as a bug). The app waits about
  30 seconds before skipping the archive, then reports it as failed with guidance.
- **Missing archives are explained.** A file moved or deleted between scanning and processing now logs
  at Information with a clear message instead of uploading an Error report.

#### Dependencies
- **SharpCompress 0.50.6** - archive detection and extraction fixes.
- **Meziantou.Analyzer 3.0.315** - build-time only.

#### Documentation, CI, and bundles
- **Documentation** - the `docs/` folder remains the single source for the GitHub wiki and GitHub
  Pages. Every page has the same side menu (wiki `_Sidebar.md`, Pages `_layouts/default.html`), and a
  new [CI & Releases](docs/CI-and-Releases.md) page documents the pipeline and bundle contents.
- **CI and release pipeline** - ReSharper InspectCode findings now fail CI, the documentation is built
  and link-checked, release bundles are verified (file list, names, and Unix execute bits), and the
  wiki plus Pages deployments are checked after every documentation push.
- **Bundles** - all six framework-dependent single-file bundles (`win-x64`, `win-arm64`, `linux-x64`,
  `linux-arm64`, `osx-x64`, `osx-arm64`) include `LICENSE.txt`, `ReadMe.md`, `WhatsNew.md`, and
  `7-Zip-License.txt`, and are named `release_3.1.1_<rid>.zip` for the update checker.

### Tests
- 1,509 tests passing across Windows, Linux, and macOS; the solution is free of ReSharper InspectCode
  findings and builds with zero warnings.

### Upgrading
Download the archive for your platform and replace the previous files. There are no configuration,
format, or workflow changes - 3.1.1 is a drop-in replacement for 3.1.0.

---

## Version 3.1.0

**Release date:** October 2026

Version 3.1.0 is a **reliability release for 3.0.3**. It stops three more classes of expected conditions - game-specific Xbox archives that no general-purpose extractor can open, images held open by another program, and extracted files with no registered application - from being uploaded as bug reports, lets the Explorer open an image while another program keeps it open, and refreshes the dependency and tooling baseline.

### Fixes

#### Fewer false bug reports
- **Game-specific Xbox archives are recognized as user input.** ZIP archives using the Xbox *XMem LZX* compression (ZIP method 21, found in Xbox 360 titles such as Forza Horizon) are not standard ZIPs and cannot be decoded by any general-purpose tool - including the bundled 7-Zip - so they are now skipped with a clear log message instead of starting a futile 7-Zip fallback and uploading two bug reports per file.
- **Handled compression fallbacks are no longer reported.** A ZIP that the built-in extractor cannot decode but the 7-Zip CLI can still extract is logged at Information; when even the CLI cannot extract the archive, it is skipped quietly. The handled SharpCompress-to-7-Zip handoff for `.7z` archives logs at Information too.
- **An image held open by another program is explained, not reported.** If an image file is locked exclusively by another program, the Explorer tells you to close it instead of uploading a bug report.
- **Extracted files with no default application are revealed, not reported.** Opening a file with no registered handler (Xbox `.xex` executables, `*.pak.xen` game assets) now reveals the extracted copy in your file manager with an explanatory message and logs at Information.

#### Explorer
- **Images can be browsed while another program keeps them open.** The Explorer now opens images with read/write sharing - including split `*.1.cso` part sets via XISOSharp 1.4.3 - so a cloud-sync client, antivirus, or download manager holding the image open for writing no longer blocks browsing.

#### Dependencies
- **XISOSharp 1.4.3** - split CISO part sets honor the caller's file share mode (the fix above); no API changes.
- **CHDSharp 1.5.0**, **Microsoft.Extensions.\* 10.0.13**, and **System.Diagnostics.PerformanceCounter 10.0.13** - library updates; **Meziantou.Analyzer 3.0.303** and **Microsoft.NET.Test.Sdk 18.11.0** are build-time only.

#### Internal
- **Zero analyzer findings** - the entire solution is now free of ReSharper InspectCode findings (95 cleaned up), and the test suite's blocking file I/O uses async APIs.
- **Complete release pipeline** - releases now run the test suite on Windows, Linux, and macOS before bundling, fail early when the tag does not match the project version, and publish code coverage plus an InspectCode report as build artifacts.

### Upgrading
Download the archive for your platform and replace the previous files. There are no configuration, format, or workflow changes - 3.1.0 is a drop-in replacement for 3.0.3.

---

## Version 3.0.3

**Release date:** October 2026

Version 3.0.3 is a **reliability patch for 3.0.2**. It stops expected input problems - files that are not Xbox images (CD/GD-ROM CHD dumps, PS5 packages, corrupt or renamed ISOs) and folder-picker failures - from being uploaded as bug reports, and makes drag-and-drop and extract-to-temp skip drives that cannot be written.

### Fixes

#### Fewer false bug reports
- **Invalid or unsupported images are recognized as user input.** Opening a `.chd` that is a CD or GD-ROM image (for example Sega Chihiro arcade dumps), or a file that is not an Xbox image at all (a PS5 `.pkg`, a truncated download, a renamed ISO), is now logged at Information and explained with a clear message - "The selected file is not a valid Xbox or Xbox 360 image, or it cannot be read" - instead of being uploaded as an application bug.
- **Folder-picker failures no longer generate bug reports.** When the selected folder no longer exists (deleted, disconnected drive, unavailable network share), the app now logs at Information and tells you the folder is no longer available instead of reporting a defect.
- **Closing during a long operation no longer generates a bug report.** The "did not complete within timeout" exit path is normal behavior and is now logged at Information.

#### More reliable drag-and-drop and extraction
- **Unwritable drives are skipped.** The temp-folder resolver now creates the candidate folder immediately and moves on to the next drive when creation fails (ACL-restricted roots, BitLocker-locked or read-only volumes), instead of failing the whole drag or extraction. Environmental I/O failures are logged at Information with a friendly message.
- **Drive search is resilient.** A drive that fails inspection while the app looks for free space is skipped instead of aborting the whole search.

#### Dependencies
- **Avalonia 12.1.4**, **SharpCompress 0.50.5**, **Meziantou.Analyzer 3.0.297**, **xunit.runner.visualstudio 4.0.1** - analyzer and test-runner updates are build-time only.

### Upgrading
Download the archive for your platform and replace the previous files. There are no configuration, format, or workflow changes - 3.0.3 is a drop-in replacement for 3.0.2.

---

## Version 3.0.2

**Release date:** October 2026

Version 3.0.2 is a **post-3.0.1 reliability patch**. It recognizes fatal device hardware errors from a failing drive, stops locked output and source files from being uploaded as bug reports, and updates the XISOSharp engine to 1.4.2 while keeping invalid ZAR inputs classified as invalid images.

### Fixes

#### Fewer false bug reports
- **Fatal device hardware errors are recognized.** A drive that reports `ERROR_DEVICE_HARDWARE_ERROR` (Win32 483, `0x800701E3` — "The request failed due to a fatal device hardware error") during archive analysis or extraction is now treated like a failing drive: the batch stops with a drive-health message (check the cable, run `chkdsk`, copy the files to a healthy drive) and the event is logged at Information, so a dying disk no longer uploads one bug report per file. The existing `ERROR_IO_DEVICE` (`0x45D`) handling is unchanged, and the localized Italian message from the reports is recognized as well.
- **Locked output files no longer generate bug reports.** Before overwriting an existing result, the application briefly retries the delete while another process holds the file (an emulator playing the previous output, antivirus, or an Explorer preview). A file that stays locked is reported as failed with guidance to close the application using it, and is logged at Information instead of Warning. The same classification now covers deleting the originals when **Delete Originals** is enabled.
- **Device and network failures during archive analysis** are logged at Information while falling back to the default temp path, instead of one Warning per file.

#### Conversion engine
- **XISOSharp updated to 1.4.2** (from 1.4.1). XISOSharp 1.4.2 now returns its documented failure result for a structurally invalid image instead of throwing, so a failed ZAR pack audits the source and still reports genuinely invalid inputs as **invalid image** rather than a generic unconverted failure.
- Analyzer packages updated (Meziantou 3.0.294, Roslynator 5.0.1) — build-time only, no runtime impact.

### Upgrading
Download the archive for your platform and replace the previous files. There are no configuration, format, or workflow changes — 3.0.2 is a drop-in replacement for 3.0.1.

---

## Version 3.0.1

**Release date:** October 2026

Version 3.0.1 is a **reliability patch for 3.0.0**. It stops environmental problems — files locked by antivirus or a download manager, and inaccessible system folders on Linux/macOS — from being uploaded as bug reports, and fixes a progress-reporting race that could show percentages out of order during CSO, ZAR, and CHD encoding.

### Fixes

#### Fewer false bug reports
- **Locked files no longer generate bug reports.** When a tested image cannot be moved to `_success`/`_failed` because another process still holds it, the file is still reported as failed and the batch continues, but the event is now logged at Information level instead of Error, so it is no longer auto-uploaded as an application bug. The same applies when the source cannot be opened for testing and the cloud-copy fallback also fails with a sharing violation.
- **Inaccessible temp roots are skipped silently on Linux and macOS.** `DriveInfo.GetDrives()` returns system mounts (`/root`, `/.snapshots`, `/sys/kernel/tracing`, …) that the current user cannot read. The startup cleanup scan now logs each one at Debug level and skips it instead of emitting a Warning per mount point, which previously auto-uploaded several bogus reports on every launch.

#### Correct progress reporting
- **Progress is now reported in order.** The CSO, ZAR, and CHD progress adapters used `Progress<T>`, which posts callbacks to the thread pool when no UI synchronization context is present. Concurrent callbacks could race on the "last reported percentage" and deliver values out of order (for example `54%` before `49%`), making the progress bar appear to move backwards. The adapters now run synchronously on the reporting thread, so percentages are monotonic and every step is delivered in order.

#### Tests and CI
- Platform-dependent tests now skip correctly on Linux and macOS instead of failing (drive-letter cases, Windows file-locking retry tests, and macOS path-length limits), and the CI matrix is green on Windows, Linux, and macOS again.

### Upgrading
Download the archive for your platform and replace the previous files. There are no configuration, format, or workflow changes — 3.0.1 is a drop-in replacement for 3.0.0.

---

## Version 3.0.0

**Release date:** September 2026

Version 3.0.0 is the **CHD, cross-platform & logging release**: the application was ported from WPF to **Avalonia** and now runs on **Windows, Linux, and macOS**, the [CHDSharp](https://github.com/purelogiccode/CHDSharp) library is now built in, so Xbox and Xbox 360 images can be converted to **CHD** (`.chd`, Compressed Hunks of Data) and Xbox DVD CHD files can be integrity-tested and explored without extraction, and all logging runs through [Serilog](https://serilog.net/) with automatic bug reporting.

### Highlights

#### Cross-platform: Windows, Linux, and macOS
- The UI was ported from WPF to **[Avalonia](https://avaloniaui.net/)** with the same dark theme, colors, fonts, layout, and controls — one codebase now produces binaries for **Windows, Linux, and macOS** on **x64 and ARM64** (six release archives).
- All imaging libraries (XISOSharp, ZArchiveSharp, CHDSharp, SharpCompress) are pure managed code with no native dependencies, so every feature — conversion, testing, and exploration — works identically on all three platforms.
- Windows-specific integrations degrade gracefully: the disk read/write speed monitor uses Windows performance counters and shows **N/A** on Linux/macOS, links/pickers use the native OS dialogs, and the 7-Zip CLI fallback is bundled for every platform (`7za.exe`/`7za_arm64.exe` on Windows, `7zz_linux_x64`/`7zz_linux_arm64` on Linux, `7zz_osx` on macOS) with a system `7z` on `PATH` as a further fallback.
- CI now builds and tests on **Windows, Linux, and macOS** and publishes all six platform archives.

#### CHD output format
- The Convert tab's **Output Format** selector now includes **CHD** (`.chd`, CHD v5). The optimized game partition is encoded with the chdman `createdvd` preset — 4096-byte hunks, 2048-byte units, and the `lzma,zlib,huff,flac` codec list — and tagged as a DVD image.
- Non-optimized (Redump) inputs are rewritten to the game partition first, so **Skip $SystemUpdate** and **Delete Originals** work exactly as they do for XISO/ZAR/CSO.
- **Check Output Integrity** deep-verifies the new CHD — every hunk is decompressed and every checksum and hash is validated — before the conversion is reported as successful.

#### Test Xbox CHD files
- The Test tab now accepts `.chd` files, limited to Xbox DVD images: CD/GD-ROM/hard-disk CHDs and differential child CHDs are rejected with a clear message.
- The CHD container is verified first (header-only, or every hunk and checksum with **Perform Deep Scan**), and the Xbox filesystem structure inside the decompressed image is then audited with XISOSharp.

#### Explore Xbox CHD files
- The Explorer opens `.chd` files, decompressing hunks on demand, and browses and copies out entries through XISOSharp just like ISO/CSO/ZAR.
- Both game-partition-only CHDs (produced by this app) and full Redump-image CHDs (produced by `chdman createdvd`) are supported — partition offsets are auto-detected.

#### Structured logging with automatic bug reports
- All logging now runs through [Serilog](https://serilog.net/): the on-screen log viewer, a rolling daily file log (`%LocalAppData%\XISOStudio\logs`), and a bug-report sink that forwards every **Warning-or-higher** event to the Bug Report API.
- Reports include complete Environment, Error, and Exception sections (type, message, source, and stack trace, including nested exceptions); expected user/environmental errors are logged at Information level so they never generate noise.
- Every `catch` block logs at an appropriate level, Avalonia's internal diagnostics are routed through the same pipeline, and global handlers (`AppDomain.UnhandledException`, `DispatcherUnhandledException`, `TaskScheduler.UnobservedTaskException`) report through the same path.

#### Pick exactly which files to process
- After choosing an input folder, the Convert view lists every supported file (`.iso`, `.zip`, `.7z`, `.rar`) and the Test view lists every ISO, with a **Select** checkbox, file name, and size.
- Use **Select All** / **Deselect All** to toggle the whole list, then click **Start** — only ticked files are processed.
- **Search Subfolders** now rescans the list immediately when toggled, and the list refreshes automatically after each batch (for example after originals are deleted or tested files are moved to `_success`/`_failed`).

#### Choose the output format
- A new **Output Format** selector on the Convert tab produces **XISO** (default), **ZAR** (`.zar`, ZArchive/zstd — Xenia canary loads it directly), **CSO** (`.cso`, CISO v2/LZ4, byte-identical to `xdvdfs compress`), or **CHD** (`.chd`).
- **Skip $SystemUpdate**, **Delete Originals**, and integrity checking work for all formats — for ZAR/CSO the integrity check validates the source image that gets packed.

#### Consistent, responsive lists
- The lists use the same dark terminal styling as the rest of the app and load in chunks, so folders with thousands of files stay responsive.
- The Convert and Test panels (folder pickers, options, and file list) now sit on the **left**, with the log viewer / XISO explorer on the **right** and a draggable splitter between them — the same layout used by the other BatchConvert tools.
- The **Explorer** tab shows the file picker at the top with the explorer list directly below it and uses the full window width — the log panel is hidden on this tab.
- The **Options** panel on both tabs is collapsible: click its header to hide the checkboxes and give the file list more room.
- File names are shown relative to the selected input folder (subfolders included), and sizes are formatted for readability.
- The engine applies the same extension filters as the lists, so the UI can never offer a file the converter cannot handle.

#### ISO/XISO only (CUE/BIN support removed)
- The bundled `bchunk.exe` and `.cue` input support were removed. The application now supports only `.iso` (Redump full-disc images) and already-optimized XISO files, plus archives (`.zip`, `.7z`, `.rar`). CUE/BIN images are no longer listed or converted.

#### Reliability and bug fixes
- **No more silent data loss** — with **Delete Originals** enabled, an archive is removed only when every entry was extracted and every extracted image was converted; skipped entries (extra ISOs, non-ISO images, already-optimized files) keep the archive.
- **No output collisions** — two inputs with the same file name (for example `Disc1/game.iso` and `Disc2/game.iso`) now produce `game.iso` and `game (2).iso` instead of overwriting each other.
- **`Skip $SystemUpdate` works everywhere** — already-optimized inputs are rewritten through the filter before CSO/CHD packing, so the option is honored for every output format.
- **Cloud and split images are handled correctly** — split CISO sets copied to a temporary working folder keep their `.1.cso`/`.2.cso` part markers and travel together; the cloud-failure path cleans up its temporary folder.
- **One bad file no longer aborts a batch** — files that vanish, lock, or cannot be read mid-scan or mid-test are reported individually and the remaining files continue.
- **Fewer false bug reports** — locked files, full disks, offline networks, permission problems, and update-check failures log at Information level; retries only retry genuinely transient errors.
- **Safer cleanup and shutdown** — temporary-folder cleanup only removes app-created GUID work folders older than six hours, the Exit confirmation can't be bypassed or shown twice, and the explorer is never disposed while a copy-out is still reading from it.
- **Cross-platform correctness** — path comparisons respect case-sensitive file systems, 7-Zip arguments are escaped per platform, and compressed outputs use a size-aware free-space estimate instead of the uncompressed size.
- **A pre-release review added more fixes** — explorer extractions run off the UI thread again, drag-and-drop files are kept until the drop target finishes copying, failed extractions clean up their temp folders, split CISO sets keep their original extension casing when moved, and cross-mount-point moves on Linux/macOS check destination free space. The Serilog pipeline is now configured before Avalonia starts (capturing platform-startup diagnostics), Avalonia framework warnings are no longer auto-reported, and the log viewer can no longer feed failures back into the logging pipeline.
- **A final pre-release review closed the remaining edge cases** — a failed test whose "move failed files" move also failed was counted twice; a cross-volume move skipped for lack of destination space was reported as a successful move; an archive could be deleted even though it still held a lone split-CISO continuation part (for example `disc.2.cso`); a missing `.zar`/`.chd` file counted toward the "not valid Xbox ISOs" warning; a mis-routed CHD conversion could silently produce an XISO under a `.chd` name; and macOS folder validation treated folders that differ only by letter case as distinct. **Cancel** and **Exit** are now honored during the pre-operation temporary-folder scan, and the image explorers always return a normalized parent path. The on-screen log viewer is now bounded and throttled (newest 2,000 lines, 500 flushed every 100 ms), and XISOSharp's chunked console output — including its backspace progress animation that produced floods of `[xiso]` noise — is reassembled into clean, complete lines, so heavy logging can no longer freeze the window or hide the **Cancel** button. Log messages are also rendered as plain text (no Serilog 4 JSON-style quotes around file names and paths), and the finish path drains pending UI updates before reading the summary counters, so the batch summary always includes the last file (a 2-file batch can no longer report 1 success). CHD conversion now logs its prepare/encode/verify phases and a 5% progress line, so the log pane shows activity during the minutes-long encode like the other formats.

### Upgrading
Download the archive that matches your platform and architecture. No action is required for existing Windows users — the portable layout and all existing formats keep working unchanged. Version 3.0.0 adds the Serilog logging pipeline, per-file selection lists, ZAR/CSO output, and CHD support (the **CHDSharp** 1.4.3 package, pure managed code), and changes the framework the window is drawn with (WPF → Avalonia). CUE/BIN images are no longer supported — convert them to ISO with another tool first. The workflow changed slightly: previously everything found in the folder was processed automatically; now tick the files you want (all files are ticked by default).

---

See the complete history in [docs/Release-Notes.md](docs/Release-Notes.md).
