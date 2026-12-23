# Architecture

| Getting Started | Using the App | Technical Reference | Project |
|---|---|---|---|
| [Home](index.md) | [Usage Guide](Usage-Guide.md) | [**Architecture**](Architecture.md) | [Repository](Repository.md) |
| [Installation](Installation.md) | [Conversion Methods](Conversion-Methods.md) | [XDVDFS Technical Docs](XDVDFS-Technical-Documentation.md) | [Building from Source](Building-from-Source.md) |
| | [XISO Explorer](XISO-Explorer.md) | [Troubleshooting & FAQ](Troubleshooting-and-FAQ.md) | [Release Notes](Release-Notes.md) |

---

The application is a cross-platform **Avalonia** (.NET 11, `net11.0`, C# 15) desktop app — one codebase for Windows, Linux, and macOS — built on modern software engineering principles: dependency injection, service-oriented design, interface-driven contracts, and a comprehensive xUnit test suite.

## Solution Layout

```text
CSharp_XISOStudio.sln
├── XISOStudio/               Main Avalonia application
│   ├── Program.cs                       Entry point (Avalonia AppBuilder)
│   ├── App.axaml(.cs)                   Theme/styles + DI composition, global error handlers
│   ├── MainWindow.axaml(.cs)            Shell window + navigation
│   ├── MainWindow.ConversionAndTesting.cs   Convert/Test workflows (UI layer)
│   ├── MainWindow.FileSelection.cs      Folder scanning + selectable file lists (UI layer)
│   ├── MainWindow.XIsoExplorerLogic.cs  Explorer workflows (UI layer)
│   ├── MainWindow.CheckForUpdatesAsync.cs   Automatic update check, progress and restart
│   ├── MainWindow.UIHelpersAndWindowEvents.cs  UI helpers, links, window events
│   ├── AboutWindow.axaml(.cs)           About dialog
│   ├── Dialogs/                         MessageBoxWindow (cross-platform modal dialogs)
│   ├── Interfaces/                      One interface per service (IOrchestratorService, IXisoSharpService, ...)
│   ├── Models/                          DTOs and enums (FileProcessingStatus, FileItem, BatchOperationProgress, ...)
│   └── Services/                        All business logic
│       ├── OrchestratorService.cs       Batch pipeline coordination
│       ├── SupportedFiles.cs            Extension filters shared by the UI lists and folder scans
│       ├── XisoSharpService.cs          XISO/ZAR/CSO/CCI conversion via the XISOSharp library
│       ├── ChdService.cs                CHD conversion via chdman (Windows) with CHDSharp fallback
│       ├── ImageConversionService.cs    CSO/CCI/ZAR/CHD/GOD decompression back to plain ISO
│       ├── ConversionValidationService.cs  Source-vs-output tree/size/SHA-256 comparison
│       ├── XisoLibraryScope.cs          Serializes XISOSharp writes and applies the configured .xbe media-enable patch
│       ├── ImageHashService.cs          CRC-32/MD5/SHA-1/SHA-256/SHA3-256 and xdvdfs tree hashes
│       ├── XisoRecoveryService.cs       In-place repair and salvage-to-ISO
│       ├── XisoSplitService.cs          FATX split/join for plain ISO images
│       ├── XisoIntegrityService.cs      Structural audit + deep scan via XISOSharp / CCISharp / ZArchiveSharp / CHDSharp
│       ├── ImageExplorerFactory.cs      Opens the right IImageExplorer (XISO/CISO/CCI/GOD, ZAR or CHD)
│       ├── XisoImageExplorer.cs         IImageExplorer over ISO/CSO/CCI/GOD via XisoImage + metadata/XBE assets
│       ├── ZarImageExplorer.cs          IImageExplorer over ZAR via ZArchiveReader (zip-slip safe)
│       ├── ChdImageExplorer.cs          IImageExplorer over CHD via CHDSharp + XISOSharp (on-demand, LRU hunk cache)
│       ├── StfsImageExplorer.cs         IImageExplorer over XBLA/XBLIG STFS packages via StfsSharp
│       ├── ImagePaths.cs                Shared internal-path normalization helpers
│       ├── FileExtractorService.cs      Archive handling (zip/7z/rar), locked-file retries
│       ├── ArchiveErrorClassifier.cs    Classifies SharpCompress failures as user input
│       ├── FileMoverService.cs          File moves with network/lock retries
│       ├── DiskMonitorService.cs        Read/write speed and free-space monitoring
│       ├── BugReportService.cs          Automatic bug reporting client
│       ├── BugReportSink.cs             Serilog sink: forwards Warning+ events to the bug report API
│       ├── UiLogSink.cs                 Serilog sink: on-screen log pane
│       ├── SynchronousProgress.cs       In-order IProgress adapter for library progress callbacks
│       ├── StatsService.cs              Anonymous usage statistics client
│       ├── UpdateChecker.cs             GitHub release update checks and asset metadata
│       ├── UpdateService.cs             Downloads, verifies (SHA-256) and stages automatic updates
│       ├── UpdateApplier.cs             Detached --apply-update helper that replaces files and relaunches
│       ├── UpdateEnvironment.cs         Platform/architecture/installation-layout detection for updates
│       ├── UpdatePackageExtractor.cs    Safe ZIP and tar.gz payload extraction
│       ├── UpdateManifest.cs            Serialized instructions passed to the update helper
│       └── ...                          Formatting, path helpers, etc.
└── XISOStudio.Tests/         xUnit + Moq test suite
```

The bundled 7-Zip CLI fallback (`7za.exe`/`7za_arm64.exe` on Windows, `7zz_linux_x64`/`7zz_linux_arm64` on Linux, `7zz_osx` on macOS) is copied next to the executable and invoked as an isolated child process when internal SharpCompress extraction fails for any archive format (`.zip`, `.7z`, `.rar`, `.tar`, `.gz`, and others). Partial output from the failed attempt is cleared first, and `ArchiveErrorClassifier` recognises SharpCompress format, header, deflate, and LZMA parameter failures (including valid 7z archives with LZMA2 dictionaries larger than SharpCompress supports) as user input so they are logged at Information instead of being uploaded as bug reports. A system `7z` on `PATH` is used as a further fallback. Windows also bundles `chdman.exe`/`chdman_arm64.exe`, which `ChdService` runs as the primary CHD encoder; if it fails or produces an invalid CHD, the in-process `CHDSharp` encoder is used as the fallback. Linux and macOS always use `CHDSharp` for CHD encoding. All other XISO/ZAR/CSO/CCI/CHD encoding/decoding is performed in-process by the `XISOSharp`, `ZArchiveSharp`, `CCISharp`, `StfsSharp` and `CHDSharp` NuGet packages, and all image libraries are pure managed code with no native dependencies.

## Dependency Injection

`App.ConfigureServices` registers every service with `Microsoft.Extensions.DependencyInjection`. All core logic is decoupled from the UI behind interfaces, enabling the service layer to be unit-tested without the UI framework.

| Service | Lifetime | Responsibility |
|:---|:---|:---|
| Serilog `ILogger` | Singleton | Structured logging pipeline (UI, rolling file, and bug-report sinks) |
| `IDiskMonitorService` | Singleton | Drive throughput counters (Windows performance counters; `N/A` on Linux/macOS) and free-space queries |
| `IOrchestratorService` | Singleton | Batch pipeline: per-file dispatch for the selected files, progress, cancellation |
| `IXisoSharpService` | Singleton | XISO/ZAR/CSO/CCI conversion via the XISOSharp library |
| `IChdService` | Singleton | CHD conversion via bundled chdman on Windows with CHDSharp fallback, or CHDSharp only on Linux/macOS (rewrites non-optimized inputs through `IXisoSharpService`, then encodes and verifies) |
| `IImageConversionService` | Singleton | CSO/CCI/ZAR/CHD/GOD decompression back to plain ISO (Decompress view) |
| `IConversionValidationService` | Singleton | Compares each converted output with its source (paths, sizes, per-file SHA-256; ignores a deliberate `$SystemUpdate` removal and accepts the exact deterministic `.xbe` media-enable patch only when explicitly enabled for that validation) |
| `IImageHashService` | Singleton | Whole-image CRC-32/MD5/SHA-1/SHA-256/SHA3-256, xdvdfs tree hash and per-file sidecars (ISO/ZAR/STFS tree hashes) |
| `IXisoRecoveryService` | Singleton | In-place `XisoReader.Repair` (always with `.old` backup) and `XisoReader.Salvage` |
| `IXisoSplitService` | Singleton | `XisoReader.SplitXiso` / `JoinSplitXiso` with a post-join audit |
| `IXisoIntegrityService` | Singleton | Structural audit + deep scan via XISOSharp (ISO/XISO/IMG/CSO), CCISharp (CCI container + LZ4 sectors), ZArchiveSharp (ZAR), CHDSharp (CHD container + Xbox filesystem) and StfsSharp (STFS SHA-1 hash tree) |
| `IImageExplorer` | Per open image | Explorer over ISO/XISO/IMG/CSO/CCI/GOD (`XisoImage`), ZAR (`ZArchiveReader`), CHD (`ChdImageStream` + XISOSharp) or STFS (`StfsPackage`), built by `ImageExplorerFactory`; exposes title metadata, container details, XBE/XDBF assets and whole-image extraction |
| `IFileExtractor` | Transient | Archive extraction with fallbacks and lock retries |
| `IFileMover` | Transient | Move/copy operations with retry + backoff |
| `IBugReportService` | Singleton | Sends exception reports to the developer endpoint |
| `IStatsService` | Singleton | Anonymous usage statistics |
| `IUpdateChecker` | Singleton | Queries the GitHub releases API (version and downloadable assets) |
| `IUpdateService` | Singleton | Selects the platform package, downloads and verifies SHA-256, stages the payload and starts the detached update helper |
| `IMessageBoxService`, `IUrlOpener`, `IScreenshotService` | Singleton | UI-adjacent helpers kept testable |

HTTP clients are created through `IHttpClientFactory` with named clients and pooled-connection handlers.

## Conversion Pipeline

```text
MainWindow (Convert tab)
   ├─ scans the input folder for supported files (SupportedFiles filter, recursive option)
   ├─ user ticks the files to process (selectable DataGrid list)
   └─► OrchestratorService (ConvertFilesAsync)
         ├─ for each selected file:
          │    ├─ .zip/.7z/.rar ──► FileExtractorService ──► temp ISO ──► convert ──► cleanup
          │    └─ .iso/.xiso/.img ──► XisoSharpService (in-process: XISO / ZAR / CSO / CCI)
          │                             or ChdService (chdman on Windows with CHDSharp fallback + deep verify)
         ├─ after each file: optional integrity check, optional original deletion,
         │   file moves (retry-aware), progress + stats updates
         └─ final summary (success/fail/skip counts, elapsed time)
```

The requested output format and XBE media-enable option flow from the UI through
`ConvertFilesAsync`/`ConvertAsync` and the per-file dispatcher: **XISO**, **ZAR**, **CSO**, and
**CCI** go to `IXisoSharpService.ConvertIsoAsync` - XISO uses `XisoReader.Rewrite`, ZAR streams
the game-partition tree via `XisoZarchive.CreateZar` (Redump partition offsets detected with
`XgdTables`), CSO repacks non-optimized inputs to a temporary XISO and calls
`CisoWriter.CompressToCso` (CISO v2/LZ4), and CCI reuses the same preparation and calls
`XisoCci.CompressToCci` (single file, level 9). **CHD** goes to
`IChdService.ConvertIsoToChdAsync`, which reuses the optimized-XISO rewrite for non-optimized
inputs and then encodes the DVD CHD with the chdman `createdvd` preset (4096-byte hunks,
2048-byte units, `lzma,zlib,huff,flac`, `DVD ` metadata): on Windows the bundled `chdman`
executable is the primary encoder and `ChdEncoder.EncodeRaw` (CHDSharp) is the fallback; on Linux
and macOS CHDSharp is the only encoder. The output is followed by a header check and - when output
integrity is enabled - a full `Chd.CheckFile` deep verification.

`XisoLibraryScope` applies the selected `$SystemUpdate` filter and `.xbe` media-enable setting
around XISOSharp calls, so writes and validation see the same configuration. XISOSharp 2.3.0's
`XisoValidator` accepts only the exact deterministic media-enable patch while that setting is on
and requires byte-identical `.xbe` checksums when it is off; validation passes the option explicitly
rather than relying on ambient library state. Already-optimized inputs are skipped for XISO output
unless `$SystemUpdate` removal or the media-enable patch is enabled (the UI enables patching by
default, so already-optimized images are rewritten while it is checked). When the patch is enabled,
CSO/CCI/CHD rewrite already-optimized sources and ZAR prepares a patched temporary optimized XISO so
streaming/direct packing cannot silently skip the patch. `$SystemUpdate` removal deletes folders named
exactly `$SystemUpdate` at any depth and is honored consistently before every packed format,
preserving similarly named folders such as `$SystemUpdateBackup`. With output integrity enabled,
non-CHD formats are additionally compared with their source by `IConversionValidationService` (paths,
sizes and per-file SHA-256).

## Decompression Pipeline

```text
MainWindow (Decompress tab)
   └─► OrchestratorService (DecompressFilesAsync)
         └─ ImageConversionService.DecompressToIsoAsync
              ├─ CISO/CSO   ──► CisoReader.DecompressToIso
              ├─ CCI        ──► XisoCci.DecompressToIso
              ├─ ZAR        ──► XisoZarchive.ConvertZarToIso
              ├─ CHD        ──► ChdImageStream copy (read-ahead disabled, LRU hunk cache)
              └─ GOD/SVOD   ──► XisoImageSource.OpenRead copy
```

The orchestrator handles cloud hydration, split-set deletion (only after success), progress,
cancellation and temporary-folder cleanup, and optionally audits each produced ISO before
reporting success.

The folder-scanning `ConvertAsync`/`TestAsync` overloads remain available for callers that want the
orchestrator to discover files itself; the UI always passes the explicit list of ticked files.

The test pipeline (`TestAsync`/`TestFilesAsync` → `IXisoIntegrityService`) dispatches by extension:
`.iso`, `.xiso`, `.img` and `.cso` (single or split `.1.cso`) go through `XisoReader.AuditXiso(...,
requireOptimizedTag: false)` and, with the deep scan enabled, a sequential read of the whole
decompressed image; `.cci` is validated with `CciFile.Validate` (header/index, or every LZ4 sector
with the deep scan) before the same XDVDFS audit; `.zar` is opened, tree-walked, and (deep scan)
fully decompressed through `ZArchiveReader`; `.chd` (Xbox DVD images only) is verified with
`Chd.CheckFile` (header-only, or every hunk and checksum with the deep scan) and the Xbox filesystem
is audited through `XisoReader.AuditXiso(IBlockDevice)` over a `ChdImageStream`. Single-file
XBLA/XBLIG **STFS packages** are detected before the extension dispatch and validated through
`StfsPackage.Validate` (every data block, file chain, level table, top hash and header hash).
Split ISO/CISO/CCI continuation parts are hidden from the list and move together with part 1.
Recovery actions call `IXisoRecoveryService` directly from the test view: `Repair` mutates the
selected plain images in place (always writing a `.old` backup) and `Salvage` rebuilds a fresh
`<name>.salvaged.iso` without modifying the source.

Safety characteristics of the pipeline:

- **Pre-flight checks** — output-drive free space (size-aware for compressed formats) and FAT32 file-size limits are verified before conversion starts; failures skip the file with a clear message instead of failing late.
- **Environmental errors are surfaced, not reported** — disk-space, network, and device failures (including `ERROR_IO_DEVICE` `0x45D` and the fatal `ERROR_DEVICE_HARDWARE_ERROR` `0x800701E3`) stop or skip with actionable messages and are excluded from automatic bug reports.
- **Unreadable archives are input, not defects** — SharpCompress format/header/deflate failures, truncated downloads, and archives held open by another process are classified by `ArchiveErrorClassifier` and `PathHelper.IsFileInUseError`, logged at Information, and retried with the 7-Zip CLI before the file is marked failed.
- **Transient failures retry** — locked files and network hiccups use exponential backoff (see `FileExtractorService`, `FileMoverService`); permanent errors are not retried. A pre-existing output held open by another process is retried briefly before the conversion is reported as failed (`PathHelper.TryDeleteExistingFileWithRetryAsync`).
- **Atomic replace-originals** — deletion of inputs happens only after the converted file exists and (optionally) passes validation. An archive is removed only when every entry was extracted and every extracted image was converted; skipped entries or unconverted images keep the archive.
- **Unique output names** — output paths are reserved per batch, so two inputs with the same base name cannot overwrite each other.
- **Per-file isolation** — an unreadable, missing, or invalid file is reported individually and never aborts the remaining batch.
- **Age- and ownership-checked temp cleanup** — only app-created GUID work folders older than six hours are deleted, so user folders and another instance's active work folders are safe.
- **Lease-guarded explorer** - background copy-outs hold an explorer lease; the explorer is never disposed mid-extraction, loads and previews/hash jobs are generation-guarded, and the close flow is reentrancy-guarded.
- **Shared reads and scoped library state** - metadata, title/XBE reads and GOD folder resolution use share-aware streams (`FileShare.ReadWrite`), while `XisoLibraryScope` serializes XISOSharp write operations and applies the caller's `.xbe` media-enable setting so conversion and validation agree (and restores the previous static state afterward).
- **Cancellation is cooperative** — child processes and I/O loops observe a `CancellationToken`; cleanup runs with `CancellationToken.None` so it cannot mask the original error.

## Logging

Logging uses a single [Serilog](https://serilog.net/) pipeline configured by `App.ConfigureLogging()` — called from `Program.Main` before Avalonia initializes its platform subsystems, and idempotently from the `App` constructor — with three sinks:

1. **UI** (`UiLogSink`) — timestamped lines in the on-screen log pane. The window queues them in a bounded buffer (`LogViewBuffer`, newest 2,000 lines) and updates the viewer in throttled batches (500 lines per 100 ms), so a logging burst can neither queue one dispatcher callback per line nor grow the text control without limit; a re-entrancy guard keeps a failing viewer from feeding back into the pipeline. XISOSharp's chunked console output is reassembled into complete, sanitized lines (`LibraryOutputLineBuffer`) first, so its backspace/space progress animation never floods the viewer.
2. **File** — rolling daily log under the per-user application-data folder (`%LocalAppData%\XISOStudio\logs` on Windows, `~/.local/share/XISOStudio/logs` or `~/Library/Application Support/XISOStudio/logs` elsewhere) as `log-*.txt` (10 MB per file, 14 files retained) with level and exception details.
3. **Bug report** (`BugReportSink`) - every event at **Warning or higher** is forwarded to the bug report API (fire-and-forget, never throws). Avalonia framework events (`SourceContext = "Avalonia"`) and events already reported synchronously by a fatal shutdown path (`ReportedExternally`) are written to the viewer and log file but excluded from automatic reports.

Avalonia's own diagnostics are routed into the same pipeline by `AvaloniaSerilogSink`, which is installed before the platform subsystems start so startup warnings are captured too.

Services inject `Serilog.ILogger` and log with structured message templates. Expected user/environmental errors are logged at Information level so they do not generate bug reports; genuine defects log at Warning/Error/Fatal. Failed bug-report deliveries are recorded at Information level instead of being silently dropped.

## Error Handling and Reporting

Three layers of defense:

1. **Global handlers** in `App` (`AppDomain.UnhandledException`, `Dispatcher.UIThread.UnhandledException`, `TaskScheduler.UnobservedTaskException`) log through Serilog and keep the app alive where possible; fatal shutdown paths also send a blocking report once (the sink skips the duplicate) and shut down the desktop lifetime when startup cannot continue. A missing or damaged engine assembly is classified as an installation problem: it is logged at Information, shows the reinstall guidance once per session, and is never uploaded as an application defect - even when an async UI handler fails to compile before its own catches are active.
2. **Per-operation catches** translate known failure classes (disk full, access denied, FAT32 limits, locked files, invalid images, missing engine assemblies, vanished source paths) into user-facing messages and log at an appropriate level.
3. **Automatic bug reports** are sent by the Serilog `BugReportSink` for Warning+ events, with complete environment, error, and exception sections; expected environmental errors stay at Information level and are shown to the user instead.

## Automatic Update Pipeline

At startup `MainWindow.CheckForUpdatesAsync` calls `IUpdateChecker.CheckForUpdateWithDetailsAsync`
(GitHub `/releases/latest`); the numeric version extracted from the release tag is compared with the
running assembly version. When newer, `IUpdateService.CanAutoUpdate` selects the package for the
running OS/architecture and installation layout:

- Windows writable non-Program-Files folder -> portable `.zip`; otherwise `.msi` (Program Files
  installations stay MSI-managed even when the process can write there)
- Linux started from an AppImage (`APPIMAGE`) -> `.AppImage` (symlinks are resolved to their target);
  otherwise portable `.tar.gz`
- macOS app bundle -> `.dmg`

If automatic updating is unavailable (unsupported platform/architecture, non-single-file development
build, read-only target folder, missing asset, or missing/unsafe `SHA256SUMS.txt`), the UI offers the
release page. Otherwise, after confirmation, `DownloadAndLaunchInstallerAsync`:

1. downloads `SHA256SUMS.txt` and the RID package over HTTPS from `github.com`,
2. verifies the package size and SHA-256 hash while streaming the download to
   `<LocalAppData>/XISOStudio/updates/v<version>-<guid>/`,
3. safely extracts ZIP/tar.gz payloads (rejecting traversal, links and device entries), stages an
   AppImage copy beside the target, or keeps the downloaded MSI/DMG; writes `update.json`,
4. copies the running single-file executable into the update folder as the detached helper and starts
   it with `--apply-update <manifest>`.

`Program.Main` intercepts `--apply-update`, configures a separate helper log file, runs `UpdateApplier`
before initializing Avalonia, waits for the old process to exit, re-verifies the staged file payload
hash recorded in the manifest, then applies the plan (transactional file replacement with rollback,
replacing the AppImage, running `msiexec /passive` with elevation and timeout/exit checks, or mounting
the DMG with `hdiutil`/`ditto`) and relaunches the new version. Expected update failures (cancellation,
download/timeout, UAC cancellation, permissions, missing files) are logged at Information and fall back
to a manual release-page download; unexpected defects are logged at Error.

## Models

| Model | Purpose |
|:---|:---|
| `FileProcessingStatus` | Per-file outcome (converted/skipped/failed/already-optimized/invalid-input) |
| `BatchOperationProgress` | Progress snapshot used for UI updates, including the invalid-image count |
| `ArchiveExtractionResult` | Archive extraction outcome (success + skipped entries) used by the archive-deletion safety check |
| `IsoTestResultStatus` | Test-view outcome states |
| `ImageEntry` | One file/directory inside an image or archive (name, path, size, type) |
| `XisoExplorerItem` | Row model for the explorer list (wraps an `ImageEntry`) |
| `GitHubReleaseInfo` / `GitHubReleaseAsset` | Deserialized GitHub release payload and downloadable assets |
| `AvailableUpdate` / `UpdateCheckResult` | Detected newer release with its assets and check outcome |
| `UpdateProgress` | Download/preparation progress snapshot (status, bytes, percentage) |
| `UpdateException` | Expected update failure with a user-actionable message |
| `CloudRetryResult` | Result of a cloud-hydration retry |

## Testing

The `XISOStudio.Tests` project (xUnit, Moq) covers models, services, and helper utilities with
**1,841 tests**:

```bash
dotnet test CSharp_XISOStudio.sln
```

The suite includes service tests (e.g., `OrchestratorServiceTests`, `FileExtractorServiceTests`, `XisoSharpServiceTests`, `XisoIntegrityServiceTests`, `ImageConversionServiceTests`, `ConversionValidationServiceTests`, `ImageHashServiceTests`, `XisoRecoveryServiceTests`, `XisoSplitServiceTests`, `UpdateCheckerTests`, `UpdateServiceTests`, `UpdateApplierTests`) plus model and helper coverage. Tests run
sequentially (`CollectionBehavior(DisableTestParallelization = true)`) because XISOSharp uses
process-wide static state and the process working directory during extract/pack. Analyzers
(Meziantou, Roslynator) enforce code quality on both projects.
