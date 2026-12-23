# Installation

| Getting Started | Using the App | Technical Reference | Project |
|---|---|---|---|
| [**Home**](index.md) | [Usage Guide](Usage-Guide.md) | [Architecture](Architecture.md) | [Repository](Repository.md) |
| [**Installation**](Installation.md) | [Conversion Methods](Conversion-Methods.md) | [XDVDFS Technical Docs](XDVDFS-Technical-Documentation.md) | [Building from Source](Building-from-Source.md) |
| | [XISO Explorer](XISO-Explorer.md) | [Troubleshooting & FAQ](Troubleshooting-and-FAQ.md) | [Release Notes](Release-Notes.md) |

---

## System Requirements

| Component | Minimum Requirement |
|:---|:---|
| Operating System | Windows 10 (1809)+ / Windows 11, modern Linux, or macOS 12+ |
| Runtime | [.NET 11.0 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0) |
| Architecture | x64 (64-bit) or ARM64 |
| RAM | 4 GB recommended |
| Storage | Varies based on ISO collection size |

### Architecture Notes

| Platform | Architectures |
|:---|:---|
| **Windows** | x64 and ARM64 — fully supported, with ZIP and MSI packages |
| **Linux** | x64 and ARM64 — fully supported, with AppImage and tar.gz packages |
| **macOS** | Apple Silicon (ARM64) only — the Intel build is retired |

---

## Installing the Application

All packages are framework-dependent: install the
[.NET 11.0 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0) first.

### Windows

1. Download `XISOStudio-<version>-win-x64.msi` or `XISOStudio-<version>-win-arm64.msi` from the
   [Releases](https://github.com/purelogiccode/XISOStudio/releases) page.
2. Run the MSI and follow the wizard. It installs into `Program Files\XISO Studio` and creates Start
   Menu and desktop shortcuts.
3. Alternatively, use the matching portable ZIP and extract it anywhere; run `XISOStudio.exe`.

### Linux

1. Download `XISOStudio-<version>-linux-x64.AppImage` or `...-linux-arm64.AppImage`.
2. Make it executable and run it:

   ```bash
   chmod +x XISOStudio-<version>-linux-<arch>.AppImage
   ./XISOStudio-<version>-linux-<arch>.AppImage
   ```

   The AppImage includes a desktop entry and icon. To integrate it with the desktop menu, use your
   AppImage launcher or create a `.desktop` file.

3. Alternatively, extract the `.tar.gz` and run `./XISOStudio` from the extracted folder.

### macOS (Apple Silicon)

1. Download `XISOStudio-<version>-macos-arm64.dmg`.
2. Open the DMG and drag **XISO Studio** into Applications.
3. Launch it from Applications. The app is ad-hoc signed but not notarized, so Gatekeeper may ask for
   confirmation on first launch (right-click → **Open**, or allow it in **System Settings → Privacy &
   Security**).

> **Tip:** The portable Windows ZIP and Linux tar.gz can be placed anywhere writable. Avoid running
> from protected locations if you want the application to update itself in place or delete/move
> converted source files. Logs are stored in the per-user application-data folder. See
> [Troubleshooting - Access Denied](Troubleshooting-and-FAQ.md#access-to-the-path-is-denied).

---

## Deployed Files

The portable packages contain:

| File | Purpose |
|:---|:---|
| `XISOStudio` / `XISOStudio.exe` | The main application — a single framework-dependent executable with all conversion engines and the Avalonia/Skia rendering libraries bundled (the native libraries are extracted to a temporary folder on first run) |
| `7za.exe` or `7za_arm64.exe` | Windows: the matching bundled 7-Zip CLI fallback. A system 7-Zip installation is auto-detected as well |
| `chdman.exe` or `chdman_arm64.exe` | Windows: the matching bundled MAME `chdman` executable used as the primary CHD encoder. CHDSharp is the fallback; Linux/macOS use CHDSharp only |
| `7zz_linux_x64` / `7zz_linux_arm64` | Linux: the matching bundled 7-Zip CLI fallback. A system `7z` on `PATH` is used as a further fallback |
| `7zz_osx` | macOS: the bundled 7-Zip CLI fallback (universal build) |
| `7-Zip-License.txt` | License of the bundled 7-Zip binaries (LGPL + unRAR restriction) |
| `ReadMe.md`, `WhatsNew.md`, `LICENSE.txt` | Documentation and license |

The MSI installs the same files into `Program Files\XISO Studio`; the DMG keeps them inside
`XISO Studio.app` (`Contents/MacOS` for the executable and 7-Zip helper, `Contents/Resources` for the
documentation). The AppImage keeps the executable and 7-Zip helper in `usr/bin` and documentation in
`usr/share/doc/xiso-studio`.

Do not delete or rename the bundled helper files — the corresponding features will fail if they are
missing. On Linux/macOS the bundled 7-Zip helper must be executable. On macOS, Gatekeeper may quarantine
the unsigned helper; if archive extraction reports that 7-Zip is missing or cannot run, clear the
quarantine flag with `xattr -dr com.apple.quarantine "/Applications/XISO Studio.app"`.

---

## .NET Runtime

The application targets **.NET 11.0**. If it fails to start with a message about a missing runtime:

1. Download and install the **.NET 11.0 Runtime** for your platform and architecture from <https://dotnet.microsoft.com/download/dotnet/11.0>.
2. Re-launch the application.

All published packages are framework-dependent and require the **.NET 11.0 Runtime** on every platform; the runtime is not bundled.

---

## First Run

On first start the application:

1. **Cleans orphaned temporary folders** left behind by previous sessions or crashes (see [Safety & Reliability](#safety-and-reliability) below).
2. Sends an **anonymous usage statistic** ping and checks for a **newer version** on GitHub. If a new release exists and can be installed automatically, the application offers to download, verify, install and restart; otherwise it offers to open the release page. This can be declined; no personal data is collected.
3. Opens the main window with the **Convert** tab active.

---

## Upgrading

XISO Studio checks GitHub for a newer release at startup. When the update can be installed
automatically it offers **Download and install it now?**; after confirmation it downloads the
package for your platform, verifies its SHA-256 checksum, closes, replaces the application files
and restarts.

- **Windows ZIP:** the extracted folder is updated in place.
- **Windows MSI:** the new MSI is installed with Windows Installer (Windows may ask for administrator permission).
- **Linux AppImage:** the `.AppImage` file is replaced atomically (its folder must be writable).
- **Linux tar.gz:** the extracted folder is updated in place.
- **macOS:** the `XISO Studio.app` bundle is replaced from the new DMG (the containing folder must be writable).

If automatic updating is not supported for the current layout (for example a read-only folder or a
non-published development build) or a download fails, the app offers to open the release page for a
manual update instead:

- **Windows MSI:** install the new MSI; the previous version is upgraded and removed automatically.
- **Windows ZIP / Linux tar.gz:** close the app and replace the extracted folder.
- **Linux AppImage:** replace the old `.AppImage` file.
- **macOS:** open the DMG and drag the new **XISO Studio** into Applications, replacing the old copy.

The application does not store settings in the application folder, so replacing it is safe. Logs
and update working folders are stored under the per-user application-data folder
(`XISOStudio/logs` and `XISOStudio/updates`), and old working folders are cleaned automatically.

---

## Uninstalling

- **Windows MSI:** use **Settings → Apps → Installed apps** or **Add or remove programs**.
- **Windows ZIP:** delete the extracted folder.
- **Linux AppImage:** delete the `.AppImage` file and any desktop shortcut you created.
- **Linux tar.gz:** delete the extracted folder.
- **macOS:** move **XISO Studio** from Applications to the Trash.

The portable packages do not write to the registry or system folders. The app stores logs and
update working files under the user profile.

---

## Safety and Reliability

The installation is designed to be safe for long batch jobs:

- **Atomic operations** - originals are deleted only after conversion succeeds (and passes optional output validation when *Check integrity of the output file* is enabled).
- **Automatic cleanup** - orphaned temporary files from interrupted jobs are removed at startup.
- **Verified automatic updates** - update packages are downloaded over HTTPS from the GitHub release
  and verified against the published `SHA256SUMS.txt` before anything is replaced.
- **Fallback temp drives** — when the system temp drive lacks space for archive extraction, alternative local drives are used automatically.
- **Network resilience** — UNC paths and mapped drives are supported on Windows with automatic retry logic for transient failures.
- **Cloud-aware** — files stored in OneDrive or similar sync folders are handled with exponential-backoff retries while they hydrate.

See the [Usage Guide](Usage-Guide.md) and [Troubleshooting & FAQ](Troubleshooting-and-FAQ.md) for details.
