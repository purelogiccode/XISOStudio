# AGENTS.md

Guidance for AI coding agents working in this repository. Read the linked documentation before
making larger changes; `docs/Repository.md` is the human-facing source of truth for the layout and
contribution workflow.

## Project overview

XISO Studio is a cross-platform desktop application for the Xbox preservation and emulation
community. It converts, verifies, and explores Xbox and Xbox 360 disc images (ISO/XISO, CSO, ZAR,
and CHD). The UI is **Avalonia** on **.NET 11** with **C# 15**, and the conversion engines are the managed
**XISOSharp**, **ZArchiveSharp**, and **CHDSharp** libraries. The application runs on Windows,
Linux, and macOS (x64 and ARM64).

- Repository: <https://github.com/purelogiccode/XISOStudio>
- Documentation: <https://purelogiccode.github.io/XISOStudio/>
- License: GNU GPL v3.0 (`LICENSE.txt`)

## Repository layout

```text
XISOStudio/              Avalonia application (UI, services, interfaces, models)
XISOStudio.Tests/        xUnit + Moq test project
docs/                    Documentation source for the GitHub wiki and Pages site
.github/workflows/       CI, release, wiki, and Pages workflows
XISOStudio/bin/Release/  Append-only local archive of release bundles
```

## Build and test

Run `dotnet` commands from the repository root (`global.json` pins the .NET 11 SDK).

- Build: `dotnet build CSharp_XISOStudio.sln -c Release`
- Test: `dotnet test CSharp_XISOStudio.sln -c Release --no-build`

Both projects enable nullable reference types and implicit usings. **Meziantou.Analyzer** and
**Roslynator** run as build warnings; keep the build clean. CI also runs ReSharper InspectCode and
fails on any finding. Add or update tests in `XISOStudio.Tests` for behavioral changes.

## Coding conventions

- Keep business logic in services behind interfaces in `Interfaces/`, registered through
  `App.ConfigureServices`; UI code should not construct services manually.
- UI partial classes (`MainWindow*.cs`) orchestrate services and update the UI; they contain no
  business logic.
- User-facing error messages must be actionable. Environmental failures (disk space, permissions,
  locked files, network/device errors, invalid user input) are expected conditions and are logged at
  **Information**, not Warning or higher — every Warning-or-higher Serilog event is forwarded to the
  bug-report API.
- Preserve the existing architecture, naming, and formatting. Avoid unrelated refactors.
- Never commit secrets, tokens, personal paths, or user data.

## Documentation

`docs/` is the single source for both the GitHub wiki and the Pages site. When adding, renaming, or
removing a page, update all navigation locations: `docs/_Sidebar.md`, `docs/_layouts/default.html`,
the page's top navigation table, and `docs/index.md`. Update the relevant documentation in the same
change as the code.

## Release packages (do not delete)

- **NEVER delete, move, rename, or overwrite any file inside
  `D:\repo\CSharp_XISOStudio\XISOStudio\bin\Release\`** (or `XISOStudio/bin/Release/` in any
  checkout, including all of its subfolders). That folder is the permanent archive of every
  released package; packages from previous versions are kept there on purpose. A previous session
  deleted them and they had to be recovered from GitHub.
- Always add new packages alongside the existing ones. Never clean the folder, never `rm`/`Remove-Item`
  a glob there, and never publish directly into it.
- Build to a staging folder outside the repository (for example
  `%TEMP%\opencode\xiso-publish\<rid>`) and only copy the final release assets into
  `XISOStudio/bin/Release/`.
- Package naming pattern for the five supported RIDs:
  - Windows: `XISOStudio-<MAJOR.MINOR.PATCH>-<rid>.zip` and `.msi` for `win-x64` and `win-arm64`.
  - Linux: `XISOStudio-<MAJOR.MINOR.PATCH>-<rid>.tar.gz` and `.AppImage` for `linux-x64` and
    `linux-arm64`.
  - macOS: `XISOStudio-<MAJOR.MINOR.PATCH>-macos-arm64.dmg` for Apple Silicon only.
- Windows ZIPs contain the executable, the matching `7za.exe`/`7za_arm64.exe`, the matching
  `chdman.exe`/`chdman_arm64.exe`, `7-Zip-License.txt`, `ReadMe.md`, `WhatsNew.md`, and `LICENSE.txt`
  at the root. MSIs install the same files into `Program Files\XISO Studio` with Start Menu/desktop
  shortcuts and an uninstaller.
- Linux tarballs contain one top-level folder with the executable, the matching `7zz_linux_*`, and the
  docs/licenses. AppImages contain an AppDir with `AppRun`, a desktop entry, icon, executable,
  matching `7zz_linux_*`, and docs.
- macOS DMGs contain `XISO Studio.app` (`Contents/MacOS` with `XISOStudio` and `7zz_osx`,
  `Contents/Resources` with the icon and docs) and an `Applications` shortcut. The app is ad-hoc signed,
  not notarized.
- The packages are framework-dependent (`--self-contained false`, do not embed the .NET runtime) and
  single-file (`-p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`). End users
  need the .NET 11.0 Runtime.
- The packaging scripts live in `packaging/windows`, `packaging/linux`, and `packaging/macos`; CI and
  the Release workflow run the same scripts.
- The macOS Intel (`osx-x64`) build is retired; do not reintroduce it without an explicit request.

## Releases

Releases are cut from `master` with a `release_MAJOR.MINOR.PATCH` tag. The tag must match
`<Version>`, `<AssemblyVersion>`, and `<FileVersion>` in `XISOStudio/XISOStudio.csproj`; the release
workflow refuses to publish otherwise. The application's update checker parses the numeric part of
the latest release tag, so keep the `MAJOR.MINOR.PATCH` format intact. Do not bump the version or
create a tag unless the task explicitly asks for a release.

See `docs/CI-and-Releases.md` for the complete pipeline and `docs/Building-from-Source.md` for local
publish commands.

## Security

Report vulnerabilities privately as described in `SECURITY.md`; never open a public issue for a
security problem. Do not include exploit details, credentials, or personal data in commits, logs, or
test fixtures.
