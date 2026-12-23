# Troubleshooting & FAQ

| Getting Started | Using the App | Technical Reference | Project |
|---|---|---|---|
| [Home](index.md) | [Usage Guide](Usage-Guide.md) | [Architecture](Architecture.md) | [Repository](Repository.md) |
| [Installation](Installation.md) | [Conversion Methods](Conversion-Methods.md) | [XDVDFS Technical Docs](XDVDFS-Technical-Documentation.md) | [Building from Source](Building-from-Source.md) |
| | [XISO Explorer](XISO-Explorer.md) | [**Troubleshooting & FAQ**](Troubleshooting-and-FAQ.md) | [Release Notes](Release-Notes.md) |

---

## Common Messages and How to Resolve Them

### Not enough disk space

**Message pattern:** *"Not enough disk space ... Required: ... Available: ..."*

The output or temporary drive does not have room for the converted file or extracted archive (the check includes a safety margin). When the data itself fits but the full margin does not, extraction still proceeds; a real full-disk condition during the write is reported and partial files are cleaned up.

- Free up space on the output or temporary drive, or
- Select a different output folder on another drive.

The application checks the output drive **before** converting, so a full disk skips the file with this message instead of failing halfway and leaving a corrupt partial file. If a write does still hit a full disk (for example, another program filled the drive concurrently), any partial output file is deleted automatically.

### File is too large for FAT32

**Message pattern:** *"parameter is incorrect"* on move, or a FAT32 limit message.

FAT32 cannot store files larger than 4 GB. Modern game images routinely exceed this.

- Use an **NTFS** or **exFAT** drive as the output destination.

Conversion and decompression pre-check the destination's filesystem before writing, so a FAT32
output is refused with a clear message instead of failing after the 4 GB mark. Since **3.3.4**
archive extraction also checks the largest entry in the archive up front, and late file-too-large
failures are handled for CHD encoding, compression and decompression as well as archives. This is
an environmental condition: it is logged at Information level and does **not** generate a bug report.

### Converted `.xbe` checksum differs / output validation fails

By default, **Apply XBE media-enable patch** is enabled on the Convert tab, matching extract-xiso
behavior for modded/softmod Xbox HDD use. It changes only `.xbe` files containing the exact 8-byte
media-check pattern (`E8 CA FD FF FF 85 C0 7D`), rewriting the final byte of each matching occurrence
from `7D` to `EB`. Xbox 360 `.xex` files, `.xbe` files without the pattern, and already-patched files
are untouched. Emulators
generally do not need the patch; uncheck the option if you want byte-identical output for strict
archival or raw checksum comparisons. Decompression, salvage and repair operations never apply the
patch.

When **Check integrity of the output file** is enabled, the exact deterministic `.xbe` patch is
accepted as an expected difference while the option is enabled; any other content difference still
fails validation. With the option unchecked, `.xbe` files must match their source byte-for-byte. If
validation fails in either mode, the conversion or the source is genuinely different (for example a
corrupt image, a truncated write, or an unexpected file change), so check the log and the source
image.

### Access to the path is denied

The output folder (or the application folder itself) does not grant write permission.

- Do **not** run the application from, or write output to, protected folders such as `C:\Program Files`, `/usr`, or `/Applications`.
- Pick a normal user-writable folder (for example `D:\Games\Out` or `~/Games/Out`).
- If you must write to a protected location, adjust the folder's permissions — running the application as administrator/root is not required for normal use.
- This is an environmental condition: it is logged at Information level and does **not** generate a bug report.

### File locked / being used by another process

Another program (most commonly antivirus real-time scanning, a cloud-sync client, or an indexer) temporarily holds the file.

- The application **waits and retries automatically** with exponential backoff (about 30 seconds) before giving up.
- Since **3.1.1** the probe shares the file for read, write, and delete, so a download client holding the archive for writing is not mistaken for an exclusive lock; the *"currently in use by another process"* message is classified as environmental and never uploaded.
- If the message persists, add your working folders to your antivirus exclusion list or close the program that holds the file - including the download client if the file is still being downloaded.
- Files created moments ago are especially prone to this while the antivirus scans them; the retry logic exists precisely for this case.
- A file that stays locked after the retries is reported as failed (or left in place) but is **not sent as an automatic bug report** - since 3.0.1 the application treats persistent locks as environmental and logs them at Information level.
- The same applies to an existing output file that must be replaced: the delete is retried briefly, and if the file stays locked (for example, an emulator is still running the previous result) the conversion is reported as failed with guidance to close the program using it. Locked outputs are never uploaded as bugs.
- In the Explorer, an image or GOD/SVOD header held open for writing by a sync client or antivirus can still be browsed with full metadata, container details and XBE previews - since **3.3.4** these reads share the file for read/write and the GOD title reader falls back to a share-aware header read.

### The existing output file is in use

**Message pattern:** *"The existing output file ... is in use by another process ..."*

The conversion needs to replace (or delete) an existing result, but another program still has it open — most often an emulator (for example Xenia loading the previous `.zar`/`.iso`), a media player, antivirus scanning, or an Explorer preview.

- Close the program that is using the file and run the conversion again.
- The delete is retried automatically a few times before giving up; if the file is held continuously, the retry cannot succeed.
- This is an environmental condition: it is logged at Information level and does **not** generate a bug report.

A related case is the source itself disappearing during the batch: if the file, its folder, or its drive is moved or disconnected while **Delete original files after successful conversion** runs, the failed delete (`FileNotFoundException`/`DirectoryNotFoundException`, device-not-ready or network errors) is logged at Information as well. The converted output is kept and the batch continues; remove the original manually once the drive is back.

### A required image engine component could not be loaded

**Message pattern:** *"XISO Studio could not load one of its image engine components ... Please reinstall ..."*

The release is a framework-dependent single-file build: the managed image engines (`XISOSharp`, `StfsSharp`, `CCISharp`, `ZArchiveSharp`, and `CHDSharp`) are stored inside the executable. A truncated download, a disk error, or an antivirus tool that quarantined part of the application can prevent one of them from loading.

- Download the release archive again from the official GitHub release page and extract it to a fresh, writable folder. Do not run the executable from inside the ZIP.
- Verify the archive against the published `SHA256SUMS.txt` before running it.
- Make sure the [.NET 11.0 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0) is installed; the framework-dependent build cannot start without it.
- If the message persists after a clean download, reinstall the application.

Since **3.3.1** the same guidance appears for every explorer action that needs an engine — browsing, drag-out, opening an item, navigating, splitting and joining — and from the global dispatcher, background-task and startup handlers. It is shown once per session, so repeated attempts on a damaged installation do not open the dialog again.

This is an installation problem rather than an image-input problem or an application defect, so it is logged at Information level and is **not** sent as an automatic bug report.

### Network errors (UNC paths and mapped drives)

Network paths are fully supported. Transient network failures are retried automatically with exponential backoff.

- Use wired connections for large batches.
- Ensure the share stays reachable (no scheduled disconnects/sleep) during the run.

### Cloud files (OneDrive / Dropbox)

Files stored in cloud-sync folders may not be physically present on disk (online-only).

- The application detects this and retries with exponential backoff while the provider hydrates the file.
- Since **3.3.4**, cloud copies preserve split-set part names (`.1.iso`/`.2.iso`) and GOD/SVOD
  header/data layout, and a stopped cloud provider is detected even when its error is wrapped in an
  inner exception. **Delete original files after successful conversion** removes all split parts and GOD fragments, and canceling a
  batch dismisses any pending cloud retry prompt immediately.
- For very large batches, right-click the folder in Explorer and choose **Always keep on this device** first.

### Encrypted or password-protected archives

**Message pattern:** an encrypted-archive notice; the file is skipped.

The archive cannot be extracted without the password.

- Extract the archive manually with 7-Zip/WinRAR, then run the application on the extracted ISO.

### A game archive fails with an "unsupported compression" notice

**Message pattern:** *"... uses the game-specific Xbox XMem LZX compression (ZIP method 21) ... skipping it."*

Some Xbox 360 titles (for example Forza Horizon) ship game data in `*.zip` files whose entries use the
Xbox *XMem LZX* codec (ZIP method 21). Despite the extension, these are not standard ZIP archives and
**no general-purpose extractor — including 7-Zip — can decode them**; they also do not contain an ISO to
convert.

- Since **3.1.0** these files are skipped with this explanation and do **not** generate a bug report;
  remove them from the input list (the application converts game images, not game asset archives).
- Unsupported compression methods that the bundled 7-Zip CLI can handle (for example Zstandard) still
  extract normally through the automatic fallback.

### An archive cannot be opened or extracted

**Message patterns:** *"Cannot determine compressed stream type. Supported Archive Formats: Zip, Rar,
Tar, GZip, 7Zip"*, *"Failed to locate the Zip Header"*, *"Bad state (invalid block type / invalid
stored block lengths / invalid literal/length code)"*, *"Data Error"* (corrupt LZMA/LZMA2 data in a
`.7z` archive).

The built-in extractor could not identify the file, find the ZIP central directory, or decompress
the data. The usual causes are:

- **The archive is still downloading.** Torrent clients and download managers preallocate the file
  and write pieces out of order, so the header or the end-of-central-directory record may not exist
  yet even though the file appears in the folder.
- **The download is incomplete or interrupted.** A truncated ZIP has no central directory - that is
  exactly the *"Failed to locate the Zip Header"* message.
- **The file is corrupt.** Deflate *"Bad state"* errors mean the compressed data itself is damaged.
- **The file is not the archive its extension claims.** A renamed ISO or a partial download from
  another format fails detection.

What the application does since **3.1.1**:

- It logs the condition at **Information** and does **not** upload a bug report. (Previously one bad
  file produced two reports, one during analysis and one during extraction.)
- It retries with the bundled **7-Zip CLI for every archive format** - `.zip`, `.rar`, `.tar`, `.gz`,
  and `.7z` - after clearing any partial output from the failed attempt. Many large or unusually
  packaged Xbox images extract successfully this way even when SharpCompress cannot open them.
- Since **3.3.3**, a valid `.7z` that uses an LZMA2 dictionary larger than SharpCompress supports
  (for example 2 GB) is also recognized as input and extracted by the bundled 7-Zip CLI
  automatically, instead of failing after a partial extraction or generating a bug report.
- If both the built-in extractor and the 7-Zip CLI fail, the archive is probably corrupt or
  incomplete. It is counted as failed, the batch continues, and the original is kept when
  **Delete Originals** is enabled.

What you can do:

1. Wait until the download reports **100%** and no `.part`, `.!qB`, or temporary file remains.
2. Pause the download client (or close it) while converting if it keeps the files open.
3. Test the archive with 7-Zip's **Test** command; re-download it if the test reports CRC or header
   errors.

### Not a valid Xbox ISO image

The file was read, but no XDVDFS volume descriptor with the `MICROSOFT*XBOX*MEDIA` signature was found at any known partition offset.

- Verify the file is an Xbox or Xbox 360 game image (not a PC/DVD/Blu-ray ISO).
- Re-dump or re-download the image if it came from an unreliable source; a truncated dump fails validation.
- Test the image on the **Test Integrity** tab for a more detailed diagnosis.

The **"High Rate of Invalid ISOs Detected"** warning counts only images that failed format validation — disk errors, access-denied errors, and move failures do not count toward it.

The explorer shows the same message when you open a file that is not an Xbox image:

- A `.chd` whose media type is **CD** or **GD-ROM** (for example Sega Chihiro arcade dumps) is a valid
  CHD file, but it is not an Xbox DVD image. The explorer only parses the Xbox XDVDFS filesystem, so
  it rejects the file and names the detected media type (`cd`, `gd-rom`) in the message.
- Files for other consoles (a PS5 `.pkg`, a renamed PC ISO) and truncated downloads are rejected the
  same way.
- Since **3.0.3**, these expected rejections are logged at Information and are **not** uploaded as
  bug reports; the message explains what to select instead.

### A CHD reports "CHD read failed ... Chderrinvaliddata"

CHDSharp 1.7.3's background read-ahead could intermittently return
`Chderrinvaliddata`/`Chderrdecompressionerror` for a valid CHD when several CHD
operations ran at once. Since **3.3.1** the application disables read-ahead for
hashing, integrity testing, exploration and decompression while keeping the 32-hunk
decompressed cache, so valid CHDs read reliably. If the error persists on a freshly
downloaded file, the CHD itself is likely corrupt or is not an Xbox DVD image;
re-create it with `chdman createdvd` or check it on the **Test Integrity** tab.

### The test fails: should I repair or salvage the image?

Both recovery actions are on the **Test Integrity** tab, below the start button. The right choice
depends on what failed:

- **Repair selected** fixes the audit's safely patchable issues in place: reserved attribute bits, a
  missing optimized tag, and separators inside file names. Every change is length-preserving, the
  image size never changes, and a `<name>.old` backup is always written first. Truncated or
  structurally broken images are reported but never modified. Only plain `.iso`/`.xiso` images can be
  repaired — decompress CISO/CCI first.
- **Salvage selected** rebuilds the image: every entry reachable without tripping a structural gate is
  copied into a fresh `<name>.salvaged.iso`, and every skipped entry is listed with its reason. The
  source is only read, never written, and CISO/CCI input is accepted.

If salvage reports that the rebuilt image still fails the audit, the damage is in the directory
structure itself, not the file data. Keep the report and, if the image came from a download, fetch a
fresh copy.

### I converted to ZAR/CSO/CCI/CHD and now need a plain ISO again

Use the **Decompress** tab. It turns CSO, CCI, ZAR, Xbox DVD CHD and GOD/SVOD images back into a
plain ISO:

- CSO and CCI are decoded directly.
- ZAR is a file tree, so it is repacked; the xdvdfs tree hash is preserved even though the sector
  layout may differ.
- CHD and GOD/SVOD images are read through their decompressed logical view.

Enable **Check integrity of the output file** to audit each result, and **Delete original files**
to remove the source (including every part of a split set) only after a successful decompression.
Plain `.iso`/`.xiso`/`.img` inputs are listed but skipped as already uncompressed.

### Font / rendering error at startup

**Message pattern:** a startup error mentioning fonts or rendering.

This happens when required system fonts are missing or the rendering backend cannot initialize.

- Windows: run `sfc /scannow` to repair system files; ensure *Segoe UI* and *Arial* are installed.
- Linux: install a font package (for example `ttf-dejavu` or `ttf-mscorefonts-installer`) and make sure the graphics driver supports Skia/OpenGL.
- macOS: fonts ship with the OS; a missing GPU/rendering backend is usually the cause.

### The application seems not to start / the main window takes a long time to appear

In versions before **2.8.0**, startup ran temporary-folder cleanup before showing the main window.
That cleanup probes every drive, and waking an idle spinning disk can take ~20 seconds — making the
app look like it never started (the process was running with no window). It also caused a pause before
each batch (pre-operation cleanup).

- **Update to 2.8.0 or later** — cleanup now runs after the window is shown, on a background thread.
- On older versions, wait ~30 seconds on first launch; subsequent launches are fast while the disk
  remains spun up.

### Pre-operation cleanup takes a long time / the log pauses before a batch starts

The log lines `Performing pre-operation cleanup of temporary folders...` and
`Temporary folder scan finished in ...` show how long the startup/pre-operation scan took and how
many orphaned work folders it found or removed.

- **Unreachable mapped network drives:** older builds asked every drive whether it was ready before
  checking its type. A mapped drive whose server is offline can take 20–60 seconds to answer, even
  though network drives are never scanned. Newer builds check the drive type first and skip
  network/removable drives without probing them. If the pause persists, disconnect stale mapped
  drives or update to the latest build.
- **Actual orphans:** when the scan reports one or more folders found, the pause is the deletion of
  temp data left by an interrupted conversion or explorer extraction. That is expected; the archive
  conversion itself is unaffected.

### The drive reported a hardware I/O error

**Message pattern:** *"The drive reported a hardware I/O error ..."*, an `I/O device error`
(`ERROR_IO_DEVICE`, `0x45D`), or a *fatal device hardware error* (`ERROR_DEVICE_HARDWARE_ERROR`,
Win32 483 / `0x800701E3`, for example the Italian *"Richiesta non riuscita a causa di un errore
hardware del dispositivo irreversibile"*).

The read or write request failed at the hardware level — the drive is failing, was disconnected, or is
power-cycling. External USB drives with a bad cable/port or bad sectors are a common cause. The batch
is stopped deliberately because continuing could produce corrupt output.

- Check the cable/connection and the drive's health (for example, run `chkdsk`, or check S.M.A.R.T. status).
- Copy the source files to a healthy local drive and retry.
- These errors are treated as environmental: they are logged at Information level with the drive-health
  guidance and are not sent as automatic bug reports. Archive extraction does not retry them as if they
  were transient network glitches.

### The device is not ready / the drive disappeared

**Message pattern:** *"The device is not ready"* (`ERROR_NOT_READY`, Win32 `0x15`), *"A device which does
not exist was specified"*, or a removable drive that vanishes while a folder is being scanned.

The drive or device exists but cannot be read: a USB drive was unplugged, an optical drive has no disc,
a card reader has no card inserted, or the drive is still powering up.

- Reconnect the drive, insert the media, and wait for it to appear in File Explorer/Finder before retrying.
- Copy the source files to a local fixed drive for large batches.
- These are environmental conditions: they are logged at Information level and do **not** generate an
  automatic bug report. The batch stops or skips the affected file instead of retrying as a network glitch.

### The output file is missing or the conversion failed after antivirus activity

Antivirus software can quarantine or delete the freshly created XISO during conversion. XISOSharp writes
the output directly to the requested path; if the file cannot be found or read back afterwards, the
conversion is reported as failed and the partial output is removed. Check your antivirus quarantine
list and consider excluding the input/output folders from real-time scanning.

### A source file disappears during a batch

**Message pattern:** *"Error: Source file not found ... Skipping."* or *"Copy failed: the source file no
longer exists ..."*.

The file was moved or deleted after the batch started (for example by a download client that renames
completed downloads, a sync client, or another tool managing the folder), or its drive was disconnected.
The file is counted as failed and the batch continues with the next entry.

- Let the program that manages the folder finish before starting a batch, and avoid moving or renaming
  files while a conversion or test is running.
- A vanished source is an input condition: it is logged at Information level and does **not** generate
  a bug report.

---

## Frequently Asked Questions

**Which conversion engine is used?**
All conversion is performed by the [XISOSharp](https://github.com/purelogiccode/XISOSharp) library, with CHD output encoded by [CHDSharp](https://github.com/purelogiccode/CHDSharp) on Linux/macOS and on Windows as a fallback; Windows primarily uses the bundled MAME `chdman` executable. See [Conversion Methods](Conversion-Methods.md) for how it works.

**Does the tool modify my source files?**
Only when **Delete original files after successful conversion** is enabled - and even then, originals are removed only after conversion succeeds (and passes output validation when **Check integrity of the output file** is enabled). Archives are removed only when every entry was extracted and every extracted image was converted; if an entry was skipped or an image was not converted, the archive is kept.

**Are Xbox 360 images supported?**
Xbox and Xbox 360 disc images are supported; conversion repacks the game partition of Redump-style dumps into an optimized XISO. The Explorer also opens Xbox 360 GOD/SVOD containers (header, `.data` folder or parent folder) and single-file XBLA/XBLIG STFS packages, showing title metadata and XDBF artwork. STFS packages are a file table rather than a disc image, so they can be browsed, extracted, hashed and hash-tree validated. The Convert view can also turn them into any supported output format (XISO, ZAR, CSO, CCI or CHD) through a temporary optimized XISO.

**Where are temporary files stored?**
In the system temp folder, in dedicated subfolders. They are cleaned automatically after each file and at startup (orphaned leftovers from crashes are removed too). The free-space check uses the filesystem that actually hosts the temp folder, and if it lacks space, a writable per-user data folder is tried before other local drives (since **3.1.2**). Startup cleanup only removes app-created work folders (GUID-named children of `XISOStudio_*` folders) that are older than six hours, so unrelated folders and another instance's active work folders are never deleted.

**Does the application run on Linux and macOS?**
Yes. The UI is built with Avalonia, and all image libraries are pure managed code, so builds are provided for Windows x64/ARM64, Linux x64/ARM64, and macOS Apple Silicon (ARM64). The disk read/write speed monitor uses Windows performance counters and shows `N/A` on other platforms; the 7-Zip CLI fallback used for complex archives is bundled in every release archive (`7za*.exe`, `7zz_linux_*`, or `7zz_osx`), with a system `7z` on `PATH` as a further fallback.

**Where is the log file?**
The app writes a rolling log under the per-user application-data folder — `%LocalAppData%\XISOStudio\logs\log-*.txt` on Windows, `~/.local/share/XISOStudio/logs` or `~/Library/Application Support/XISOStudio/logs` elsewhere (10 MB per file, 14 files retained). It contains the same messages shown in the log pane, with levels and full exception details.

**Does the application collect my data?**
It sends an anonymous usage ping and, for warnings and errors, an automatic bug report containing the message, environment details, and exception details. Expected environmental errors (disk space, network, device/hardware failures, locked files) are logged at Information level and are never reported. No personal data or file contents are collected.

**How do I report a bug?**
Warnings and errors are reported automatically with environment and exception details. For anything else, open an issue at <https://github.com/purelogiccode/XISOStudio/issues> and include the relevant lines from the log pane or the log file (under the per-user application-data folder, see above).

**Where do I download new versions?**
From the [Releases](https://github.com/purelogiccode/XISOStudio/releases) page, or let the application update itself. At startup it checks for a newer version and, when supported for the current installation, offers to download, verify and install it automatically and restart. When automatic updating is unavailable it offers to open the release page instead.

**Automatic update did not start or failed**

Automatic updating installs the matching release package in place after verifying its SHA-256
checksum. When it cannot run, the app still offers to open the release page for a manual update.
Common reasons and fixes:

- **Read-only installation folder** - a portable ZIP/tar.gz or AppImage folder that the current user
  cannot write to cannot be replaced in place. Move the application to a writable folder (for example
  your home folder) or update manually from the release page. On macOS the folder containing
  `XISO Studio.app` (usually `/Applications`) must be writable.
- **Windows MSI** - the downloaded MSI is started with Windows Installer and may show a User Account
  Control prompt. Confirm it to finish the upgrade; if it is canceled, the previous version is
  relaunched.
- **Offline, timeout or HTTP error** - the update check or download failed; check your connection and
  restart the app to try again. Failures are logged at Information and are not sent as bug reports.
- **Checksum or package validation failed** - the download was incomplete, corrupted, or the release
  does not publish a valid `SHA256SUMS.txt` entry. The staged files are deleted; retry later or use
  the release page.
- **Cancel was clicked or the window was closed** - the download is canceled and the app stays on
  the current version (closing the window during a download cancels it and exits).
- **Development build** - automatic installation is only available for published single-file
  builds (`XISOStudio.exe` / `XISOStudio`), not for `dotnet run` or framework-dependent folder builds.
- Update staging folders live under the per-user application-data folder (`XISOStudio/updates`) and
  are cleaned automatically after two days. Check the log file for lines starting with
  `Automatic update` or `Update helper` for details.

**Is there an installer?**
Yes. Windows x64/ARM64 have MSI installers alongside the portable ZIPs; Linux has AppImages alongside the portable tar.gz packages; macOS ships a DMG with a `XISO Studio.app` bundle. See [Installation](Installation.md).

**Can I run multiple instances at once?**
Not recommended: parallel instances compete for disk bandwidth and the replace-originals workflow becomes risky if they share folders. Temporary-folder cleanup is age-based (six hours) and only removes app-created GUID work folders, so one instance cannot delete another's active folders.
