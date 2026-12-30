# CI & Releases

| Getting Started | Using the App | Technical Reference | Project |
|---|---|---|---|
| [Home](index.md) | [Usage Guide](Usage-Guide.md) | [Architecture](Architecture.md) | [Repository](Repository.md) |
| [Installation](Installation.md) | [Conversion Methods](Conversion-Methods.md) | [XDVDFS Technical Docs](XDVDFS-Technical-Documentation.md) | [Building from Source](Building-from-Source.md) |
| | [XISO Explorer](XISO-Explorer.md) | [Troubleshooting & FAQ](Troubleshooting-and-FAQ.md) | [**CI & Releases**](CI-and-Releases.md) |

---

This page describes how XISO Studio is built, tested, documented, and released. Everything runs in
GitHub Actions; no local machine is required to cut a release.

- **Repository:** <https://github.com/purelogiccode/XISOStudio>
- **Actions:** <https://github.com/purelogiccode/XISOStudio/actions>
- **Releases:** <https://github.com/purelogiccode/XISOStudio/releases>
- **Wiki:** <https://github.com/purelogiccode/XISOStudio/wiki>
- **Documentation site:** <https://purelogiccode.github.io/XISOStudio/>

---

## Workflows

| Workflow | File | Trigger | Purpose |
|:---|:---|:---|:---|
| **CI** | `.github/workflows/ci.yml` | Push / pull request to `master`, manual | Restore, build in Release, test on Windows x64/ARM64, Linux x64/ARM64 and macOS, collect coverage, run InspectCode (gating), validate documentation, and build the Windows ZIP/MSI, Linux tar.gz/AppImage and macOS arm64 DMG packages |
| **Release** | `.github/workflows/release.yml` | Push of a `release_MAJOR.MINOR.PATCH` tag, manual dispatch | Re-run the five-platform tests, verify the tag matches the project version, build and validate all installer/portable packages, and create or update the GitHub release |
| **Update Wiki** | `.github/workflows/wiki.yml` | Push to `docs/**`, manual | Copy `docs/*.md` into the GitHub wiki, rewrite `.md` links, and verify the published page |
| **Deploy Pages** | `.github/workflows/pages.yml` | Push to `docs/**`, manual | Build the Jekyll site with GitHub Pages and deploy it through the Pages environment |

### CI stages

1. **Build & test matrix** - `windows-latest`, `windows-11-arm`, `ubuntu-latest`,
   `ubuntu-24.04-arm`, and `macos-15-intel` restore and build the solution in Release, then run the
   full xUnit suite on each platform. The macOS jobs use the Intel runner because GitHub's arm64
   macOS hosted runners are frequently not acquired within the queue time limit; the Intel runner
   still cross-publishes the `osx-arm64` package. The Ubuntu x64 leg also collects `XPlat Code Coverage`
   as JSON and uploads it as the `coverage` artifact. JSON is used because Avalonia 12.2's XAML
   compiler emits generated type names containing control characters, which Coverlet's Cobertura XML
   reporter rejects.
2. **InspectCode** - installs the pinned JetBrains command-line tools, runs
   `jb inspectcode --swea`, uploads the SARIF report, and **fails when the report contains any
   finding**. The solution is expected to stay at zero.
3. **Documentation** - verifies that every documentation page is reachable from the side menus and
   that internal `.md` links resolve, then builds the Jekyll site to catch Liquid or layout errors.
4. **Package** - three platform jobs build the final release artifacts:
   - Windows x64/ARM64: portable ZIP and native MSI (WiX).
   - Linux x64/ARM64: portable `.tar.gz` and AppImage.
   - macOS Apple Silicon: `.app` bundle inside a DMG.

### Release stages

1. **Test** - runs the suite on Windows x64/ARM64, Linux x64/ARM64 and macOS (Intel runner) against
   the tagged commit.
2. **Version guard** - the tag must match every one of `<Version>`, `<AssemblyVersion>` and
   `<FileVersion>` in `XISOStudio/XISOStudio.csproj` (exactly those three entries are required). A
   mismatch fails the release before anything is published.
3. **Build packages** - publishes each RID with `--self-contained false -p:PublishSingleFile=true
   -p:IncludeNativeLibrariesForSelfExtract=true`, then runs the platform packaging scripts:
   `packaging/windows/package.ps1`, `packaging/linux/package.sh` and `packaging/macos/package.sh`.
4. **Validate packages** - checks the nine expected asset names and the complete file list in the
   Windows ZIPs and Linux tarballs before checksums are written.
5. **Publish** - writes the release notes from the matching section of
   [Release Notes](Release-Notes.md), creates or updates the GitHub release, and uploads all packages
   plus `SHA256SUMS.txt`.

---

## Release Packages

Every release publishes nine assets. The names are stable across releases:

```text
XISOStudio-<version>-win-x64.zip
XISOStudio-<version>-win-x64.msi
XISOStudio-<version>-win-arm64.zip
XISOStudio-<version>-win-arm64.msi
XISOStudio-<version>-linux-x64.tar.gz
XISOStudio-<version>-linux-x64.AppImage
XISOStudio-<version>-linux-arm64.tar.gz
XISOStudio-<version>-linux-arm64.AppImage
XISOStudio-<version>-macos-arm64.dmg
```

`UpdateChecker` reads the latest release tag, extracts the numeric version, and compares it with the
running version. When a newer release exists, `UpdateService` downloads the matching asset for the
running platform/architecture and verifies it against `SHA256SUMS.txt` before installing it in place;
if automatic installation is unavailable it offers the release page instead. Keeping the
`MAJOR.MINOR.PATCH` tag format, the asset naming pattern above, and the `SHA256SUMS.txt` entry for
each package intact is therefore what makes the in-app updater work.

### Package contents

| Package | Contents |
|:---|:---|
| Windows ZIP | `XISOStudio.exe`, the matching `7za.exe`/`7za_arm64.exe`, the matching `chdman.exe`/`chdman_arm64.exe`, `7-Zip-License.txt`, `ReadMe.md`, `WhatsNew.md`, `LICENSE.txt` at the archive root |
| Windows MSI | Same files installed into `Program Files\XISO Studio`, Start Menu and desktop shortcuts, standard uninstaller |
| Linux `.tar.gz` | One top-level `XISOStudio-<version>-linux-<arch>/` folder with `XISOStudio`, `7zz_linux_x64`/`7zz_linux_arm64`, licenses and docs |
| Linux AppImage | `AppRun`, desktop entry, icon, `usr/bin/XISOStudio` and the matching 7-Zip helper, docs under `usr/share/doc/xiso-studio` |
| macOS DMG | `XISO Studio.app` (with `Contents/MacOS/XISOStudio`, `7zz_osx`, `AppIcon.icns` and docs) plus an `Applications` shortcut |

All packages are framework-dependent: the .NET 11 runtime is **not** embedded. The AppImage may need
`chmod +x` depending on the download method; the DMG app is ad-hoc signed but not notarized. Windows
MSIs are native x64/ARM64 packages.

### Local package archive

Finished packages are also kept in the repository working tree under `XISOStudio/bin/Release/`. That
folder is an append-only archive: existing files are never deleted, moved, or overwritten. New
packages are built in a temporary staging folder and only the final assets are copied in. This is why
the folder contains historical releases next to the current one.

---

## Documentation Publishing

`docs/` is the single source for two destinations, and both show the same side menu:

- **GitHub wiki** - `docs/_Sidebar.md` is the menu. The *Update Wiki* workflow clones the wiki
  repository, copies `docs/*.md`, renames `index.md` to `Home.md`, rewrites `.md` links, pushes, and
  checks the published `Home.md` for the current version.
- **GitHub Pages** - `docs/_layouts/default.html` renders the menu for every page, and
  `docs/_config.yml` holds the title, description, and theme. The *Deploy Pages* workflow builds the
  site with GitHub Pages and deploys it through the `github-pages` environment.

Every documentation page also starts with the same four-column navigation table, so the docs stay
navigable when read directly in the repository. When adding or renaming a page, update:

1. `docs/_Sidebar.md` (wiki menu)
2. `docs/_layouts/default.html` (Pages menu)
3. The page's top navigation table
4. `docs/index.md` (documentation map)

The wiki sync requires a repository secret named `WIKI_TOKEN` - a personal access token with `repo`
scope, because the default `GITHUB_TOKEN` cannot push to the wiki repository. When the secret is
absent, the sync step is skipped with a notice.

---

## Cutting a Release

1. Update `WhatsNew.md`, `ReadMe.md`, `docs/Release-Notes.md`, `docs/index.md`,
   `docs/Repository.md`, and `XISOStudio/XISOStudio.csproj` (and the test project) to the new version.
2. Run the full suite locally:

   ```bash
   dotnet build CSharp_XISOStudio.sln -c Release
   dotnet test CSharp_XISOStudio.sln -c Release --no-build
   jb inspectcode --output=InspectCode.sarif --swea CSharp_XISOStudio.sln
   ```

3. Optionally build and smoke-test the packages locally:
   - Windows: `packaging/windows/package.ps1` (requires WiX 5).
   - Linux: `packaging/linux/package.sh` (requires `curl`, `tar`; downloads appimagetool).
   - macOS: `packaging/macos/package.sh` (requires Xcode command-line tools).
4. Commit the release preparation and push `master`.
5. Tag and push:

   ```bash
   git tag release_3.4.0
   git push origin master
   git push origin release_3.4.0
   ```

6. The tag triggers the *Release* workflow, which tests, validates, builds all packages, and
   publishes the GitHub release. The docs push triggers the wiki sync and the Pages deployment.
7. Copy the released assets into the append-only local archive (`XISOStudio/bin/Release/`).

### Verifying a release

- **Actions:** all jobs green, including the InspectCode, documentation, and package validation steps.
- **Release assets:** the nine `XISOStudio-<version>-*` packages plus `SHA256SUMS.txt`.
- **Windows:** install the MSI on x64 and ARM64, verify shortcuts and uninstall.
- **Linux:** run the AppImage and the extracted tarball on x64 and ARM64.
- **macOS:** mount the DMG, copy the app to Applications, and launch it.
- **Update check:** launching the previous version should offer to download and install the new
  release automatically (or open the release page when in-place updating is unavailable); verify the
  `SHA256SUMS.txt` verification and restart flow on each package type when possible.
- **Wiki:** `Home.md` shows the new version.
- **Pages:** <https://purelogiccode.github.io/XISOStudio/> shows the new version on the home page.

---

## Troubleshooting the Pipeline

| Symptom | Cause | Fix |
|:---|:---|:---|
| Release fails with *"Tag release_X does not match the project version"* | The csproj version and the tag disagree | Update all three version fields in `XISOStudio.csproj`, commit, and re-tag |
| Wiki step logs *"WIKI_TOKEN is not set"* | Missing repository secret | Add a PAT with `repo` scope as `WIKI_TOKEN` |
| Pages deployment is skipped or fails | Pages source is not configured | Set **Settings → Pages → Build and deployment → Source** to **GitHub Actions** |
| Package validation fails | An expected asset is missing or a ZIP/tarball file list changed | Re-run the matching platform package job and compare the output with the expected list in `release.yml` |
| MSI build fails | WiX is missing or the source file list changed | Install WiX 5.0.2 (`dotnet tool install --global wix --version 5.0.2`) and check `packaging/windows/package.ps1` |
| AppImage build fails | appimagetool could not run or download | Check the `appimagetool` download and whether `--appimage-extract-and-run` is supported; the script falls back to extracting the tool |
| InspectCode fails | A new finding was introduced | Fix the finding and re-run `jb inspectcode CSharp_XISOStudio.sln` |
| A macOS job fails before any step with *"The job was not acquired by Runner of type hosted"* | GitHub's arm64 macOS hosted runners have limited capacity and queue past the acquisition limit | Keep the macOS jobs on `macos-15-intel`; the package still targets `osx-arm64` |

---

*See [Repository](Repository.md) for the repository layout and [Building from Source](Building-from-Source.md)
for local build and publish commands.*
