# Repository

| Getting Started | Using the App | Technical Reference | Project |
|---|---|---|---|
| [Home](index.md) | [Usage Guide](Usage-Guide.md) | [Architecture](Architecture.md) | [**Repository**](Repository.md) |
| [Installation](Installation.md) | [Conversion Methods](Conversion-Methods.md) | [XDVDFS Technical Docs](XDVDFS-Technical-Documentation.md) | [Building from Source](Building-from-Source.md) |
| | [XISO Explorer](XISO-Explorer.md) | [Troubleshooting & FAQ](Troubleshooting-and-FAQ.md) | [**Release Notes**](Release-Notes.md) |

---

This page describes the repository itself: where things live, how releases are managed, and how to contribute.

- **Repository:** <https://github.com/purelogiccode/XISOStudio>
- **Issues:** <https://github.com/purelogiccode/XISOStudio/issues>
- **Releases:** <https://github.com/purelogiccode/XISOStudio/releases>
- **Website:** <https://www.purelogiccode.com>
- **License:** [GNU GPL v3.0](https://github.com/purelogiccode/XISOStudio/blob/master/LICENSE.txt)

---

## Repository Layout

```text
├── docs/                                  This documentation (repository wiki + GitHub Pages)
│   ├── index.md                           Home page
│   ├── Installation.md
│   ├── Usage-Guide.md
│   ├── Conversion-Methods.md
│   ├── XISO-Explorer.md
│   ├── Troubleshooting-and-FAQ.md
│   ├── Architecture.md
│   ├── XDVDFS-Technical-Documentation.md
│   ├── Building-from-Source.md
│   ├── Release-Notes.md                   Full version history
│   ├── Repository.md                      This page
│   ├── CI-and-Releases.md                 CI pipeline, bundles, and deployment
│   ├── _Sidebar.md                        Side menu (GitHub wiki)
│   ├── _config.yml                        GitHub Pages configuration (title, theme)
│   └── _layouts/default.html              GitHub Pages layout with the side menu
├── .github/workflows/                     CI, release, wiki, and Pages workflows
├── XISOStudio/                 Main Avalonia application project
│   ├── Program.cs                         Entry point (Avalonia AppBuilder)
│   ├── App.axaml(.cs)                     Theme/styles + DI composition
│   ├── MainWindow.axaml(.cs)              Shell window
│   ├── MainWindow*.cs                     Partial classes for the main window
│   ├── AboutWindow.axaml(.cs)             About dialog
│   ├── Dialogs/                           Cross-platform message box dialog
│   ├── Interfaces/                        Service contracts
│   ├── Models/                            DTOs and enums
│   ├── Services/                          All business logic
│   │   ├── XisoSharpService.cs            XISO/ZAR/CSO/CCI conversion via the XISOSharp library
│   │   ├── ChdService.cs                  CHD conversion via chdman (Windows) with CHDSharp fallback
│   │   ├── ImageConversionService.cs      CSO/CCI/ZAR/CHD/GOD decompression back to ISO
│   │   ├── ConversionValidationService.cs Source-vs-output tree/size/SHA-256 comparison
│   │   ├── ImageHashService.cs            Whole-image and xdvdfs tree checksums
│   │   ├── XisoRecoveryService.cs         In-place repair and salvage-to-ISO
│   │   ├── XisoSplitService.cs            FATX split/join for plain ISO images
│   │   ├── XisoIntegrityService.cs        Integrity validation via XISOSharp / CCISharp / ZArchiveSharp / CHDSharp
│   │   ├── UpdateChecker.cs               GitHub release update checks and asset metadata
│   │   ├── UpdateService.cs               Downloads, verifies (SHA-256) and stages automatic updates
│   │   ├── UpdateApplier.cs               Detached --apply-update helper that replaces files and relaunches
│   │   ├── UpdateEnvironment.cs           Platform/architecture/installation-layout detection for updates
│   │   ├── UpdatePackageExtractor.cs      Safe ZIP and tar.gz payload extraction
│   │   ├── ImageExplorerFactory.cs        Explorer over ISO/XISO/IMG/CISO/CCI/GOD, ZAR or CHD (resolves GOD header/.data/parent paths)
│   │   ├── ChdImageExplorer.cs            Explorer over CHD via CHDSharp + XISOSharp
│   │   ├── StfsImageExplorer.cs           Explorer over XBLA/XBLIG STFS packages via StfsSharp
│   │   └── XisoImageExplorer.cs           Explorer over ISO/XISO/IMG/CISO/CCI/GOD via XisoImage + title/XBE metadata
│   ├── 7za*.exe, 7zz_linux_*, 7zz_osx    Bundled 7-Zip CLI fallback (one binary per platform/architecture)
│   ├── chdman*.exe                       Bundled Windows chdman CHD encoder (primary on Windows; CHDSharp fallback)
│   └── XISOStudio.csproj
├── XISOStudio.Tests/           xUnit + Moq test project
├── packaging/                  Windows MSI, Linux AppImage/tar.gz and macOS DMG scripts
├── CSharp_XISOStudio.sln       Solution file
├── global.json                            Pins the .NET SDK version
├── ReadMe.md                              Repository front page
├── WhatsNew.md                            Highlights of the latest release
├── LICENSE.txt                            GNU GPL v3.0
└── screenshot*.png                        Screenshots used by the ReadMe
```

## Branching and Releases

- The primary branch is **`master`**.
- **Releases** are tagged on GitHub and published on the [Releases](https://github.com/purelogiccode/XISOStudio/releases) page with Windows ZIP/MSI, Linux tar.gz/AppImage and macOS Apple Silicon DMG packages.
- **Versioning:** `MAJOR.MINOR.PATCH` (currently 3.4.0, December 2026). Releases are tagged `release_MAJOR.MINOR.PATCH` (for example `release_3.4.0`), and release assets use the `XISOStudio-<MAJOR.MINOR.PATCH>-<rid>.<ext>` naming (ZIP/MSI, tar.gz/AppImage, or DMG). The application's update checker extracts the numeric version from the latest release tag, so keep the `MAJOR.MINOR.PATCH` part intact.

## Contributing

Contributions are welcome!

### Reporting Bugs

1. Check [Troubleshooting & FAQ](Troubleshooting-and-FAQ.md) first — many reported issues are environmental (disk space, permissions, antivirus locks) and already handled with clear messages.
2. Search existing [issues](https://github.com/purelogiccode/XISOStudio/issues) to avoid duplicates.
3. Open a new issue including:
   - Application version (visible in the About window)
   - Operating system, version, and architecture (x64/ARM64)
   - The input format used (`.iso`, `.cso`, `.cci`, `.zar`, `.chd`, or archive)
   - The relevant lines from the in-application log

### Submitting Changes

1. Fork the repository and create a feature branch from `master`.
2. Follow the existing code style — the build enforces **Meziantou** and **Roslynator** analyzer rules as warnings; keep the build clean.
3. Add or update tests in `XISOStudio.Tests` for behavioral changes.
4. Verify with:

   ```bash
   dotnet build CSharp_XISOStudio.sln
   dotnet test CSharp_XISOStudio.sln
   ```

5. Open a pull request describing the motivation and the change.

### Coding Conventions

- Services live behind interfaces in `Interfaces/` and are registered in `App.ConfigureServices` (dependency injection — no manual `new` in UI code).
- UI code (partial `MainWindow` classes) contains no business logic; it orchestrates services and updates the UI.
- User-facing error messages should be actionable; environmental errors (disk space, network, device/hardware failures, locked files) must not be sent as automatic bug reports.

## Documentation

The `docs/` folder is the single source for both documentation destinations, and each destination
gets a side menu:

- **GitHub wiki** — `docs/_Sidebar.md` is the side menu (GitHub renders `_Sidebar.md` next to every
  wiki page automatically). The [Update Wiki workflow](https://github.com/purelogiccode/XISOStudio/blob/master/.github/workflows/wiki.yml)
  copies the pages into the wiki and rewrites internal links on every push to `docs/`.
- **GitHub Pages** (<https://purelogiccode.github.io/XISOStudio/>) - `docs/_layouts/default.html`
  renders the side menu (mirroring `_Sidebar.md`) for every page, and `docs/_config.yml` holds the
  site title, description, and theme. The *Deploy Pages* workflow builds the Jekyll site and deploys
  it through the `github-pages` environment on every push to `docs/`.

Every page also embeds the same navigation table at the top so the documentation is fully navigable
when browsed inside the repository. When adding or renaming a page, update all four navigation
locations: `_Sidebar.md`, `_layouts/default.html`, the page's top table, and the documentation map
in `index.md`.

When adding features, please update the relevant documentation pages in the same pull request.

## Continuous Integration

| Workflow | Trigger | Purpose |
|:---|:---|:---|
| **CI** (`.github/workflows/ci.yml`) | Push / PR to `master` | Restores, builds in Release, and runs the xUnit suite on **Windows, Linux, and macOS** (the Linux leg also collects code coverage as a workflow artifact), validates documentation links and the Jekyll build, builds and uploads the Windows ZIP/MSI, Linux tar.gz/AppImage and macOS DMG packages for `win-x64`, `win-arm64`, `linux-x64`, `linux-arm64` and `osx-arm64`, and **fails on any ReSharper InspectCode finding** while uploading the SARIF report |
| **Release** (`.github/workflows/release.yml`) | Push of a `release_MAJOR.MINOR.PATCH` tag (or manual dispatch with an existing tag) | Runs the test suite on all five runner targets (Windows x64/ARM64, Linux x64/ARM64 and macOS), verifies the tag matches `<Version>`, `<AssemblyVersion>` and `<FileVersion>` in `XISOStudio.csproj`, builds the Windows ZIP/MSI, Linux tar.gz/AppImage and macOS DMG packages, validates every package name and archive contents, writes the release notes from the matching section of the [Release Notes](Release-Notes.md) page, and creates or updates the GitHub release with the packages and `SHA256SUMS.txt` |
| **Update Wiki** (`.github/workflows/wiki.yml`) | Push to `docs/**` (or manual) | Copies the documentation into the GitHub wiki, rewrites internal links, and verifies the published wiki page. Requires a `WIKI_TOKEN` repository secret (PAT with `repo` scope); skips the sync with a notice when the secret is absent |
| **Deploy Pages** (`.github/workflows/pages.yml`) | Push to `docs/**` (or manual) | Builds the Jekyll site from `docs/` and deploys it to <https://purelogiccode.github.io/XISOStudio/> through the `github-pages` environment |

**GitHub Pages source:** set **Settings → Pages → Build and deployment → Source** to
**GitHub Actions** once; the *Deploy Pages* workflow then handles every deployment. The workflow can
also be dispatched manually after the setting is changed.

The `master` branch is protected: pull requests require the three **Build & Test** checks to pass, and force-pushes and branch deletion are blocked. Enforcement is deliberately off for administrators, so the release routine ("commit and push `master`") keeps working; anyone else must open a pull request with green CI.

## License

This project is licensed under the **GNU General Public License v3.0** — see [LICENSE.txt](https://github.com/purelogiccode/XISOStudio/blob/master/LICENSE.txt) for the full text. By contributing, you agree that your contributions are licensed under the same license.

## Acknowledgements

- **[Avalonia](https://avaloniaui.net/)** — cross-platform UI framework powering the Windows/Linux/macOS interface
- **[XISOSharp](https://github.com/purelogiccode/XISOSharp)** — XISO/XDVDFS library powering XISO/ZAR/CSO/CCI conversion, decompression, recovery, validation, hashing, integrity testing, and exploration
- **[CCISharp](https://github.com/purelogiccode/CCISharp)** — CCI/CCIM reader used for CCI validation and integrity testing
- **[ZArchiveSharp](https://github.com/purelogiccode/ZArchiveSharp)** — ZArchive/zstd library powering ZAR output and reading
- **[StfsSharp](https://github.com/purelogiccode/STFSSharp)** — Xbox 360 STFS/GOD reader used directly for SVOD fragment mapping and XContent title metadata
- **[CHDSharp](https://github.com/purelogiccode/CHDSharp)** — CHD reading, verification, and creation powering CHD conversion, testing, and exploration
- **[MAME chdman](https://www.mamedev.org/)** — bundled Windows `chdman` executable used as the primary CHD encoder (CHDSharp fallback)
- **[7-Zip](https://7-zip.org/)** — bundled console fallback used when SharpCompress cannot extract an archive
- **[SharpCompress](https://github.com/adamhathcock/sharpcompress)** — archive extraction
