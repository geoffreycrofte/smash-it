#!/usr/bin/env bash
# Builds the Smash It app (Avalonia, src/SmashIt.Desktop) for macOS (Apple Silicon) or Linux (x64) into artifacts/:
#
#   SmashIt-macos-arm64.zip     "Smash It.app", signed ad hoc (no Apple Developer ID: see docs/cross-platform-plan.md)
#   SmashIt-linux-x64.tar.gz    one "smash-it" folder: the app, run with ./smash-it/SmashIt.Desktop
#
# Self-contained (no .NET to install), with the bundled tools and the licenses. A test build for now: the .dmg, the
# AppImage and the Homebrew cask come with phase 3 of the plan.
#
#   bash tools/package-desktop.sh [version]      version defaults to the <Version> in Directory.Build.props
set -euo pipefail

root=$(cd "$(dirname "$0")/.." && pwd)
artifacts="$root/artifacts"

case "$(uname -s)-$(uname -m)" in
  Darwin-arm64) platform=macos-arm64; rid=osx-arm64 ;;
  Linux-x86_64) platform=linux-x64; rid=linux-x64 ;;
  *) echo "Système non pris en charge : $(uname -s) $(uname -m) (macOS Apple Silicon ou Linux x64)."; exit 1 ;;
esac

version=${1:-$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' "$root/Directory.Build.props" | head -n 1)}
if ! [[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?$ ]]; then
  echo "Version invalide : '$version' (attendu : 1.2.3 ou 1.2.3-beta.1)."; exit 1
fi
echo "Smash It $version, app ($platform)"

# 1. Bundled tools (the same check as the command line's archive).
pwsh -NoProfile -File "$root/tools/fetch-tools.ps1"
tools="oxipng pngquant gifsicle oxvg jpegtran cwebp avifenc qpdf/bin/qpdf"
for tool in $tools; do
  [ -x "$root/tools/bin/$tool" ] || { echo "Outil manquant : $tool."; exit 1; }
done

# 2. The app, self-contained, with the licenses (libvips's too, from its NuGet package).
stage="$artifacts/publish/app-$platform"
app="$stage/app"
rm -rf "$stage"
dotnet publish "$root/src/SmashIt.Desktop" -c Release -r "$rid" --self-contained -o "$app" \
  -p:Version="$version" -nologo -v quiet
find "$app" -name '*.pdb' -delete
for tool in $tools; do chmod +x "$app/tools/$tool"; done
chmod +x "$app/SmashIt.Desktop"
cp "$root/LICENSE" "$app/LICENSE.txt"
cp "$root/THIRD-PARTY-NOTICES.md" "$app/"
vips_version=$(sed -n 's:.*"NetVips.Native" Version="\([^"]*\)".*:\1:p' "$root/src/SmashIt.Core/SmashIt.Core.csproj")
packages=$(dotnet nuget locals global-packages --list | sed 's/^global-packages: *//')
mkdir -p "$app/tools/licenses"
cp "$packages/netvips.native.$rid/$vips_version/THIRD-PARTY-NOTICES.md" "$app/tools/licenses/libvips-THIRD-PARTY-NOTICES.md"

if [ "$platform" = macos-arm64 ]; then
  # 3. The bundle: the program in Contents/MacOS (the tools land next to it, where Smash It looks for them),
  #    the icon (the mascot's head) in Contents/Resources.
  bundle="$stage/Smash It.app"
  mkdir -p "$bundle/Contents/Resources"
  mv "$app" "$bundle/Contents/MacOS"
  iconset="$stage/SmashIt.iconset"
  mkdir -p "$iconset"
  for size in 16 32 128 256 512; do
    sips -z $size $size "$root/assets/branding/mascot-head.png" --out "$iconset/icon_${size}x${size}.png" > /dev/null
    sips -z $((size * 2)) $((size * 2)) "$root/assets/branding/mascot-head.png" --out "$iconset/icon_${size}x${size}@2x.png" > /dev/null
  done
  iconutil -c icns "$iconset" -o "$bundle/Contents/Resources/SmashIt.icns"
  rm -rf "$iconset"
  cat > "$bundle/Contents/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleName</key><string>Smash It</string>
  <key>CFBundleDisplayName</key><string>Smash It</string>
  <key>CFBundleIdentifier</key><string>com.geoffreycrofte.smashit</string>
  <key>CFBundleExecutable</key><string>SmashIt.Desktop</string>
  <key>CFBundleIconFile</key><string>SmashIt.icns</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>$version</string>
  <key>CFBundleVersion</key><string>$version</string>
  <key>CFBundleDevelopmentRegion</key><string>en</string>
  <key>CFBundleLocalizations</key><array><string>en</string><string>fr</string></array>
  <key>LSMinimumSystemVersion</key><string>15.0</string>
  <key>NSHighResolutionCapable</key><true/>
  <key>LSApplicationCategoryType</key><string>public.app-category.utilities</string>
</dict>
</plist>
EOF
  # Apple Silicon runs nothing unsigned: an ad hoc signature, then a check of the whole bundle.
  codesign --force --deep --sign - "$bundle"
  codesign --verify --deep --strict "$bundle"
  archive="$artifacts/SmashIt-macos-arm64.zip"
  rm -f "$archive"
  # ditto keeps the bundle's permissions and signature, which zip would not.
  ditto -c -k --keepParent "$bundle" "$archive"
else
  mv "$app" "$stage/smash-it"
  archive="$artifacts/SmashIt-linux-x64.tar.gz"
  rm -f "$archive"
  tar -czf "$archive" -C "$stage" smash-it
fi

(cd "$artifacts" && shasum -a 256 "$(basename "$archive")" > "SHA256SUMS-app-$platform.txt")
echo "✔ $(basename "$archive") ($(du -h "$archive" | cut -f1))"
