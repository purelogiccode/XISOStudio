# Building from Source

| Getting Started | Using the App | Technical Reference | Project |
|---|---|---|---|
| [Home](index.md) | [Usage Guide](Usage-Guide.md) | [Architecture](Architecture.md) | [Repository](Repository.md) |
| [Installation](Installation.md) | [Conversion Methods](Conversion-Methods.md) | [XDVDFS Technical Docs](XDVDFS-Technical-Documentation.md) | [**Building from Source**](Building-from-Source.md) |
| | [XISO Explorer](XISO-Explorer.md) | [Troubleshooting & FAQ](Troubleshooting-and-FAQ.md) | [Release Notes](Release-Notes.md) |

---

## Prerequisites

| Requirement | Notes |
|:---|:---|
| **Windows 10/11 (x64/ARM64), Linux (x64/ARM64), or macOS (Apple Silicon ARM64)** | Avalonia application; Intel macOS builds are retired |
| **.NET 11 SDK** | Matches the `net11.0` target; `global.json` pins the required SDK version |
| **Git** | To clone the repository |

Verify your SDK:

```bash
dotnet --version
```

## Cloning

```bash
git clone https://github.com/purelogiccode/XISOStudio.git
cd XISOStudio
```

## Building

Build the full solution (application + test project):

```bash
dotnet build CSharp_XISOStudio.sln
```

Or build and run the application directly:

```bash
dotnet run --project XISOStudio
```

### Bundled Helper Tools

XISO/ZAR/CSO/CCI conversion is performed by the `XISOSharp` NuGet package, and CHD decoding/verification plus Linux/macOS CHD encoding by the `CHDSharp` NuGet package. The application project bundles the official 7-Zip console binaries (archive fallback) and, on Windows, the matching MAME `chdman` executable as the primary CHD encoder, copied to the output directory for the matching platform/architecture:

- `7za.exe`, `7za_arm64.exe` - 7-Zip CLI fallback for Windows (x64/ARM64)
- `7zz_linux_x64`, `7zz_linux_arm64` - 7-Zip CLI fallback for Linux (static build)
- `7zz_osx` - 7-Zip CLI fallback for macOS (universal arm64/x86-64)
- `chdman.exe`, `chdman_arm64.exe` - Windows primary CHD encoder (x64/ARM64); CHDSharp is the fallback on Windows and the sole CHD encoder on Linux/macOS

These are committed to the repository, so no extra download steps are needed. A system `7z` on `PATH` (for example `sudo apt install 7zip` or `brew install sevenzip`) is used as a further fallback; SharpCompress handles `.zip`/`.rar`/most `.7z` archives without any of them. The bundled 7-Zip binaries are distributed under the 7-Zip license (`7-Zip-License.txt`).

## Running the Tests

The test suite uses xUnit with Moq:

```bash
dotnet test CSharp_XISOStudio.sln
```

The suite covers models, services (orchestrator, XISO conversion, integrity, extractor, movers, path helpers, update checker, and more).

## Code Analysis

Both projects enforce analyzer rules (**Meziantou.Analyzer**, **Roslynator**) as build warnings. Treat new warnings in changed code as errors in practice — keep the build clean.

## Publishing a Release Build

Example for a framework-dependent x64 publish (single file, with the native Avalonia/Skia
libraries embedded and extracted to a temporary folder on first run):

```bash
dotnet publish XISOStudio -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

The official release packages are always framework-dependent (`--self-contained false`) and require
the .NET 11.0 Runtime. A local self-contained publish is possible for development, but it is not
produced by the release workflow.

Supported runtime identifiers:

| Platform | RIDs |
|:---|:---|
| Windows | `win-x64`, `win-arm64` |
| Linux | `linux-x64`, `linux-arm64` |
| macOS | `osx-arm64` (Apple Silicon only) |

All RIDs can be cross-published from any OS (the native Avalonia/Skia assets come from NuGet). After extracting a Linux/macOS build, mark the executable runnable with `chmod +x XISOStudio`.

### Release Packages

The release workflow adds the license and documentation files and runs the platform packaging scripts:

```text
XISOStudio-<version>-win-x64.zip + .msi
XISOStudio-<version>-win-arm64.zip + .msi
XISOStudio-<version>-linux-x64.tar.gz + .AppImage
XISOStudio-<version>-linux-arm64.tar.gz + .AppImage
XISOStudio-<version>-macos-arm64.dmg
```

- Windows ZIPs contain the executable, the matching 7-Zip helper, the matching `chdman` helper, licenses and docs at the root.
- Windows MSIs install the same files with shortcuts and an uninstaller (WiX 5.0.2).
- Linux tarballs contain one top-level folder; AppImages contain an AppDir with `AppRun`, a desktop
  entry, icon, executable, 7-Zip helper and docs.
- macOS DMGs contain a `XISO Studio.app` bundle with the executable, 7-Zip helper, icon and docs.

The packages are framework-dependent: end users need the
[.NET 11.0 Runtime](https://dotnet.microsoft.com/download/dotnet/11.0). A local `SHA256SUMS.txt` is
published with every release. Finished packages are archived in `XISOStudio/bin/Release/` (or the
absolute path `D:\repo\CSharp_XISOStudio\XISOStudio\bin\Release\`); that folder is a permanent
append-only archive, so never delete, move, rename, or overwrite any existing package.

To build a package locally, run the matching script after `dotnet publish` + copying the docs:

```bash
# Linux x64
dotnet publish XISOStudio -c Release -r linux-x64 --self-contained false \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish/linux-x64
cp ReadMe.md WhatsNew.md LICENSE.txt publish/linux-x64/
packaging/linux/package.sh --version 3.3.6 --rid linux-x64 --arch x86_64 \
  --publish-dir publish/linux-x64 --output-dir packages --seven-zip 7zz_linux_x64

# Windows (PowerShell)
dotnet publish XISOStudio -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish/win-x64
Copy-Item ReadMe.md,WhatsNew.md,LICENSE.txt publish/win-x64/
packaging/windows/package.ps1 -Version 3.3.6 -Rid win-x64 -Arch x64 `
  -PublishDir publish/win-x64 -OutputDir packages

# macOS Apple Silicon
dotnet publish XISOStudio -c Release -r osx-arm64 --self-contained false \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish/osx-arm64
cp ReadMe.md WhatsNew.md LICENSE.txt publish/osx-arm64/
packaging/macos/package.sh --version 3.3.6 --publish-dir publish/osx-arm64 --output-dir packages
```

## Project Notes

- **Target framework:** `net11.0` with **Avalonia** (`Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`, `Avalonia.Controls.DataGrid`); C# 15.
- **Nullable + implicit usings** are enabled.
- The `References/` folder (vendored sources such as the xdvdfs Rust workspace, if present) is excluded from compilation.
- Version numbers are maintained in `XISOStudio.csproj` (`Version`, `AssemblyVersion` and `FileVersion`); the update checker compares against GitHub release tags.
- Windows-only features degrade gracefully on Linux/macOS: the disk read/write speed monitor shows `N/A`, the 7-Zip CLI fallback ships bundled for every platform (with a system `7z` as a further fallback), and the Windows `chdman` CHD encoder is not bundled there (CHDSharp remains the sole encoder).
