# Conversion Methods

| Getting Started | Using the App | Technical Reference | Project |
|---|---|---|---|
| [Home](index.md) | [**Usage Guide**](Usage-Guide.md) | [Architecture](Architecture.md) | [Repository](Repository.md) |
| [Installation](Installation.md) | [**Conversion Methods**](Conversion-Methods.md) | [XDVDFS Technical Docs](XDVDFS-Technical-Documentation.md) | [Building from Source](Building-from-Source.md) |
| | [XISO Explorer](XISO-Explorer.md) | [Troubleshooting & FAQ](Troubleshooting-and-FAQ.md) | [Release Notes](Release-Notes.md) |

---

All conversion is performed in-process by the **[XISOSharp](https://github.com/purelogiccode/XISOSharp)** library, with **[CHDSharp](https://github.com/purelogiccode/CHDSharp)** handling CHD decoding/verification and Linux/macOS CHD encoding. On Windows, the bundled MAME `chdman` executable is the primary CHD encoder for speed, with CHDSharp as the fallback. The Convert tab can produce optimized **XISO**, compressed **ZAR**, compressed **CSO**, compressed **CCI**, or compressed **CHD** output from the same packing pipeline. XBLA/XBLIG **STFS packages** are accepted as input and converted through a temporary optimized ISO (extensionless packages included), including CHD output. The **Decompress** tab turns the sector-image containers back into a plain ISO.

## How It Works

XISOSharp **repacks** the game partition into an optimized XISO:

1. The XDVDFS volume descriptor is located (auto-detecting Redump/XGD partition offsets).
2. The directory tree is read and the file data is copied into a new, tightly packed XISO.
3. Gaps between files are removed, and the optimized tag is written so later runs can detect already-converted files and skip them when no rewrite is needed.

## What Gets Removed

- **Video Partition** (DVD movie/demonstration content) — ~7–387 MB removed
- **End Padding** (empty sectors after the last file) — variable
- **System Update** (optional, when *Skip $SystemUpdate* is enabled) — ~100–300 MB removed

## Visual Comparison

```text
Redump ISO (Original):
[Video Partition][XDVDFS: Header][Dir][File A][gap][File B][gap][File C][Padding]

XISOSharp Output:
[XDVDFS: Header][Dir][File A][File B][File C]   (gaps removed, tightly packed)
                      ^    ^    ^
                 Files repositioned for maximum compression
```

## Features

- **Smallest output size** — files are packed tightly, with video partition and padding removed.
- **Self-contained engines** — the conversion engines (XISOSharp and CHDSharp) ship inside the application; Windows also bundles `chdman` as the primary CHD encoder with CHDSharp as its fallback.
- **Redump-aware** — automatically detects XGD1/XGD2/XGD3 and hybrid partition offsets.
- **Already-optimized files are skipped** - images carrying the optimized tag are not converted again for XISO output unless **Skip $SystemUpdate** or **Apply XBE media-enable patch** is enabled. The patch option is checked by default, so already-optimized XISOs are rewritten while it is enabled; uncheck it for skip-if-optimized behavior.
- **Optional `$SystemUpdate` skipping** for extra space savings - removes folders named exactly `$SystemUpdate` (at any depth) and is honored for already-optimized inputs written as CSO/CCI/CHD or ZAR (they are rewritten through the filter before packing). Similarly named folders such as `$SystemUpdateBackup` are preserved.
- **Configurable `.xbe` media-enable patch** - enabled by default, matching extract-xiso. Only `.xbe` files containing the exact 8-byte media-check pattern (`E8 CA FD FF FF 85 C0 7D`) are changed, with the final byte of each matching occurrence rewritten from `7D` to `EB`; Xbox 360 `.xex` files and `.xbe` files without the pattern are untouched. Uncheck **Apply XBE media-enable patch** for byte-identical output.
- **Optional output integrity check** - packed outputs first have their source/prepared XISO structurally audited, then every non-CHD output is compared with its source (file paths, sizes and per-file SHA-256 hashes). A deliberate `$SystemUpdate` removal is not counted as a mismatch, and when the media-enable patch is enabled the exact deterministic `.xbe` patch is accepted as expected while every other difference still fails.
- **Decompression, salvage and repair stay byte-preserving** - the media-enable patch applies only to conversion; those operations never rewrite `.xbe` files.
- Integrated with the application's progress reporting, cancellation, and disk monitoring.

## Output Formats

The Convert tab can produce five output formats from the same optimized packing pipeline:

| Format | Extension | Description |
|:---|:---|:---|
| **XISO** (default) | `.iso` | Optimized, tightly packed XISO image. Already-optimized inputs are skipped unless **Skip $SystemUpdate** or **Apply XBE media-enable patch** is enabled. |
| **ZAR** | `.zar` | ZArchive: the game-partition file tree packed with pure-C# zstd (level 6, 64 KiB blocks, raw fallback for incompressible blocks). Byte-compatible with `zarchive.exe`/xboxkit, and Xenia canary loads it directly. |
| **CSO** | `.cso` | CISO v2 (LZ4, byte-identical to `xdvdfs compress`), written as a single file. Redump/non-optimized inputs are first repacked to a temporary optimized XISO, then compressed. |
| **CCI** | `.cci` | CCI/CCIM (library supports LZ4 levels 0-12, including LZ4-HC at 10-12; this app writes level 9), written as a single file. Redump/non-optimized inputs are first repacked to a temporary optimized XISO, then compressed. |
| **CHD** | `.chd` | CHD v5 (Compressed Hunks of Data) written with the chdman `createdvd` preset: 4096-byte hunks, 2048-byte units, and the `lzma,zlib,huff,flac` codec list. Windows uses the bundled `chdman` executable as the primary encoder and falls back to CHDSharp; Linux/macOS use CHDSharp only. Redump/non-optimized inputs are first repacked to a temporary optimized XISO, then encoded with the `DVD ` metadata tag; the output is deep-verified against every hunk checksum. |

**Skip $SystemUpdate** applies to all five formats: XISO, CSO, CCI, CHD and ZAR omit folders named
exactly `$SystemUpdate` (at any depth) during the rewrite/preparation. **Apply XBE media-enable patch**
also applies to all five formats: XISO rewrites patch qualifying `.xbe` files directly, while CSO,
CCI, CHD and ZAR prepare a patched temporary optimized XISO first when the source would otherwise be
streamed or packed directly. **Check integrity of the output file** deep-verifies the newly created CHD (all hunks
and hashes); for XISO, CSO, CCI and ZAR it structurally audits the source/prepared XISO before packing
and then compares the output file tree with the source (paths, sizes and optional SHA-256 checksums)
through `XisoValidator`. A deliberately removed `$SystemUpdate` folder is ignored during that
comparison, and the exact media-enable patch is accepted while that option is enabled; with the
option off, `.xbe` checksums must match byte-for-byte.

The media-enable patch is the standard extract-xiso/XISOSharp behavior for helping games pass media
checks when run from HDD on modded or softmod Xbox consoles. Emulators generally do not require it,
and leaving the option unchecked preserves the original executable bytes for strict archival use.

## Decompression

The **Decompress** tab turns container images back into a plain sector image:

| Input | Method |
|:---|:---|
| `.cso` / split `.1.cso` | decompressed logical stream via `XisoImageSource.OpenRead` |
| `.cci` / split `.1.cci` | decompressed logical stream via `XisoImageSource.OpenRead` |
| `.zar` | shared ZAR reader extracts the tree to a temporary folder and repacks it as XISO (the tree hash is preserved while the sector layout may differ) |
| `.chd` | the decompressed `ChdImageStream` is copied to an ISO |
| GOD/SVOD header (its `.data` folder is resolved automatically) | the mapped logical image is copied to an ISO |

Plain `.iso`/`.xiso`/`.img` inputs are listed but skipped as already uncompressed; a split
`.1.iso` set is a logical image and is decompressed as a whole through its first part instead.
Single-file XBLA/XBLIG STFS packages are not sector images and are rejected with a pointer to the
Convert tab. Each result can be structurally audited before it is reported as successful, and
**Delete original files after successful decompression** removes the source image (including every
part of a split set or GOD/SVOD container) only after a successful decompression.

---

## Archive Support

`.zip`, `.7z`, and `.rar` archives are processed transparently:

1. The archive is extracted to a temporary folder (SharpCompress is used first; if internal extraction fails for any format, the partially written output is cleared and the bundled 7-Zip CLI retries).
2. Every ISO/XISO/IMG inside is converted to the selected output format with XISOSharp/CHDSharp, so multi-disc archives produce one output per disc. A single-image archive is named after the archive instead of the internal image name; non-ISO images and unsafe entries are reported as skipped.
3. Temporary files are cleaned up.

Encrypted or password-protected archives are detected up front and skipped with a clear message.
With **Delete original files after successful conversion** enabled, an archive is deleted only when
every entry was extracted and every extracted image was converted - skipped entries keep the archive.
