#!/usr/bin/env bash
set -euo pipefail

usage() {
    echo "Usage: $0 --version VERSION --rid linux-x64|linux-arm64 --arch x86_64|aarch64 \\" >&2
    echo "          --publish-dir DIR --output-dir DIR --seven-zip FILE [--icon FILE]" >&2
    exit 2
}

version=""
rid=""
arch=""
publish_dir=""
output_dir=""
seven_zip=""
icon=""

while [[ $# -gt 0 ]]; do
    case "$1" in
        --version) version="$2"; shift 2 ;;
        --rid) rid="$2"; shift 2 ;;
        --arch) arch="$2"; shift 2 ;;
        --publish-dir) publish_dir="$2"; shift 2 ;;
        --output-dir) output_dir="$2"; shift 2 ;;
        --seven-zip) seven_zip="$2"; shift 2 ;;
        --icon) icon="$2"; shift 2 ;;
        *) usage ;;
    esac
done

[[ -n "$version" && -n "$rid" && -n "$arch" && -n "$publish_dir" && -n "$output_dir" && -n "$seven_zip" ]] || usage
[[ "$rid" == "linux-x64" || "$rid" == "linux-arm64" ]] || usage
[[ "$arch" == "x86_64" || "$arch" == "aarch64" ]] || usage

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
repo_root="$(cd -- "$script_dir/../.." && pwd)"
icon="${icon:-$repo_root/XISOStudio/icon/icon.png}"

for file in XISOStudio "$seven_zip" 7-Zip-License.txt ReadMe.md WhatsNew.md LICENSE.txt; do
    if [[ ! -f "$publish_dir/$file" ]]; then
        echo "Required publish file not found: $publish_dir/$file" >&2
        exit 1
    fi
done

if [[ ! -f "$icon" ]]; then
    echo "Application icon not found: $icon" >&2
    exit 1
fi

mkdir -p "$output_dir"
# appimagetool's fallback runs from a temporary directory, so the output path must be absolute.
output_dir="$(cd -- "$output_dir" && pwd)"
work_dir="$(mktemp -d)"
trap 'rm -rf "$work_dir"' EXIT

package_name="XISOStudio-${version}-${rid}"

# Portable tar.gz with a single top-level folder.
tar_root="$work_dir/$package_name"
mkdir -p "$tar_root"
for file in XISOStudio "$seven_zip" 7-Zip-License.txt ReadMe.md WhatsNew.md LICENSE.txt; do
    cp "$publish_dir/$file" "$tar_root/$file"
done
chmod 755 "$tar_root/XISOStudio" "$tar_root/$seven_zip"
tar -C "$work_dir" -czf "$output_dir/$package_name.tar.gz" "$package_name"
echo "Created $output_dir/$package_name.tar.gz"

# AppImage: AppDir layout expected by appimagetool.
appdir="$work_dir/XISOStudio.AppDir"
mkdir -p "$appdir/usr/bin" "$appdir/usr/share/doc/xiso-studio"
cp "$publish_dir/XISOStudio" "$appdir/usr/bin/XISOStudio"
cp "$publish_dir/$seven_zip" "$appdir/usr/bin/$seven_zip"
for file in 7-Zip-License.txt ReadMe.md WhatsNew.md LICENSE.txt; do
    cp "$publish_dir/$file" "$appdir/usr/share/doc/xiso-studio/$file"
done
chmod 755 "$appdir/usr/bin/XISOStudio" "$appdir/usr/bin/$seven_zip"
cp "$icon" "$appdir/xiso-studio.png"

cat > "$appdir/AppRun" <<'EOF'
#!/bin/sh
set -eu
here="$(dirname "$(readlink -f "$0")")"
if [ -z "${DOTNET_ROOT:-}" ] && [ -d "$HOME/.dotnet" ]; then
    export DOTNET_ROOT="$HOME/.dotnet"
fi
exec "$here/usr/bin/XISOStudio" "$@"
EOF
chmod 755 "$appdir/AppRun"

cat > "$appdir/xiso-studio.desktop" <<'EOF'
[Desktop Entry]
Type=Application
Name=XISO Studio
Comment=Convert, verify, and explore Xbox and Xbox 360 images
Exec=XISOStudio
Icon=xiso-studio
Categories=Utility;FileTools;
Terminal=false
EOF

cat > "$appdir/usr/share/doc/xiso-studio/README.AppImage" <<'EOF'
XISO Studio AppImage
====================

This is a framework-dependent build. Install the .NET 11.0 Runtime before
launching the application:
https://dotnet.microsoft.com/download/dotnet/11.0

The AppImage contains the bundled 7-Zip CLI helper and documentation.
EOF

appimagetool_version="1.9.1"
appimagetool="$work_dir/appimagetool-$arch.AppImage"
appimagetool_url="https://github.com/AppImage/appimagetool/releases/download/${appimagetool_version}/appimagetool-${arch}.AppImage"
echo "Downloading $appimagetool_url"
curl --fail --location --retry 3 --output "$appimagetool" "$appimagetool_url"
chmod 755 "$appimagetool"

appimage_path="$output_dir/$package_name.AppImage"
rm -f "$appimage_path"
export ARCH="$arch"
if ! "$appimagetool" --appimage-extract-and-run --no-appstream "$appdir" "$appimage_path"; then
    echo "Direct appimagetool run failed; retrying with extracted runtime." >&2
    rm -f "$appimage_path"
    (cd "$work_dir" && rm -rf squashfs-root && "$appimagetool" --appimage-extract >/dev/null)
    (cd "$work_dir" && ARCH="$arch" ./squashfs-root/AppRun --no-appstream "$appdir" "$appimage_path")
fi
chmod 755 "$appimage_path"
echo "Created $appimage_path"
