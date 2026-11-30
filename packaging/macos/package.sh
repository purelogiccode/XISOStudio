#!/usr/bin/env bash
set -euo pipefail

usage() {
    echo "Usage: $0 --version VERSION --publish-dir DIR --output-dir DIR [--icon FILE]" >&2
    exit 2
}

version=""
publish_dir=""
output_dir=""
icon=""

while [[ $# -gt 0 ]]; do
    case "$1" in
        --version) version="$2"; shift 2 ;;
        --publish-dir) publish_dir="$2"; shift 2 ;;
        --output-dir) output_dir="$2"; shift 2 ;;
        --icon) icon="$2"; shift 2 ;;
        *) usage ;;
    esac
done

[[ -n "$version" && -n "$publish_dir" && -n "$output_dir" ]] || usage

script_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
repo_root="$(cd -- "$script_dir/../.." && pwd)"
icon="${icon:-$repo_root/XISOStudio/icon/icon.png}"

for file in XISOStudio 7zz_osx 7-Zip-License.txt ReadMe.md WhatsNew.md LICENSE.txt; do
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
work_dir="$(mktemp -d)"
trap 'rm -rf "$work_dir"' EXIT

app_name="XISO Studio.app"
app="$work_dir/$app_name"
contents="$app/Contents"
macos_dir="$contents/MacOS"
resources_dir="$contents/Resources"
mkdir -p "$macos_dir" "$resources_dir"

cp "$publish_dir/XISOStudio" "$macos_dir/XISOStudio"
cp "$publish_dir/7zz_osx" "$macos_dir/7zz_osx"
for file in 7-Zip-License.txt ReadMe.md WhatsNew.md LICENSE.txt; do
    cp "$publish_dir/$file" "$resources_dir/$file"
done
chmod 755 "$macos_dir/XISOStudio" "$macos_dir/7zz_osx"

iconset="$work_dir/AppIcon.iconset"
mkdir -p "$iconset"
for size in 16 32 128 256 512; do
    sips -z "$size" "$size" "$icon" --out "$iconset/icon_${size}x${size}.png" >/dev/null
    double=$((size * 2))
    sips -z "$double" "$double" "$icon" --out "$iconset/icon_${size}x${size}@2x.png" >/dev/null
done
iconutil -c icns "$iconset" -o "$resources_dir/AppIcon.icns"

cat > "$contents/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleDevelopmentRegion</key>
    <string>en</string>
    <key>CFBundleDisplayName</key>
    <string>XISO Studio</string>
    <key>CFBundleExecutable</key>
    <string>XISOStudio</string>
    <key>CFBundleIconFile</key>
    <string>AppIcon</string>
    <key>CFBundleIdentifier</key>
    <string>com.purelogiccode.xisostudio</string>
    <key>CFBundleInfoDictionaryVersion</key>
    <string>6.0</string>
    <key>CFBundleName</key>
    <string>XISO Studio</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleShortVersionString</key>
    <string>$version</string>
    <key>CFBundleVersion</key>
    <string>$version</string>
    <key>LSMinimumSystemVersion</key>
    <string>12.0</string>
    <key>NSHighResolutionCapable</key>
    <true/>
</dict>
</plist>
EOF

if command -v codesign >/dev/null 2>&1; then
    codesign --force --deep --sign - "$app"
    echo "Ad-hoc signed $app_name (not notarized)"
fi

stage="$work_dir/dmg"
mkdir -p "$stage"
cp -R "$app" "$stage/"
ln -s /Applications "$stage/Applications"

dmg_path="$output_dir/XISOStudio-${version}-macos-arm64.dmg"
rm -f "$dmg_path"
hdiutil create -volname "XISO Studio" -srcfolder "$stage" -ov -format UDZO "$dmg_path"
echo "Created $dmg_path"
