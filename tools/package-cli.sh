#!/usr/bin/env bash
# Builds the Smash It command line for macOS (Apple Silicon) or Linux (x64) into artifacts/:
#
#   smashit-macos-arm64.tar.gz | smashit-linux-x64.tar.gz   one "smashit" folder: the program (self-contained, no
#                                                           .NET to install), its bundled tools and the licenses
#   SHA256SUMS-<platform>.txt
#
# File names carry no version, like the Windows zip. The archives are built and checked by CI; they are published
# with the macOS and Linux app (phase 3 of docs/cross-platform-plan.md), not before.
#
# Run it on the system it builds for: the tools are fetched for the running system, and the archive is unpacked and
# run once (help, then a PNG compressed and converted to WebP) before it counts as built.
#
#   bash tools/package-cli.sh [version]      version defaults to the <Version> in Directory.Build.props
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
echo "Smash It $version, ligne de commande ($platform)"

# 1. Bundled tools, all those this system has: a build without them would only resize and convert images.
pwsh -NoProfile -File "$root/tools/fetch-tools.ps1"
bin="$root/tools/bin"
for tool in oxipng pngquant gifsicle oxvg jpegtran cwebp avifenc qpdf/bin/qpdf; do
  [ -x "$bin/$tool" ] || { echo "Outil manquant pour une archive : $tool."; exit 1; }
done

# 2. The CLI, self-contained. The bundled tools land in tools/ (SmashIt.Core.csproj).
stage="$artifacts/publish/cli-$platform"
folder="$stage/smashit"
rm -rf "$stage"
dotnet publish "$root/src/SmashIt.Cli" -c Release -f net10.0 -r "$rid" --self-contained -o "$folder" \
  -p:Version="$version" -nologo -v quiet
find "$folder" -name '*.pdb' -delete
# MSBuild's copy does not always keep the executable bit.
for tool in oxipng pngquant gifsicle oxvg jpegtran cwebp avifenc qpdf/bin/qpdf; do chmod +x "$folder/tools/$tool"; done

# 3. Licenses, and the `smashit` command. The program keeps its assembly name, SmashIt.Cli: the script follows the
#    symbolic link it is usually called through (~/.local/bin/smashit) back to this folder.
cp "$root/LICENSE" "$folder/LICENSE.txt"
cp "$root/THIRD-PARTY-NOTICES.md" "$folder/"
# libvips ships with the libraries it is built with: their licenses come from its NuGet package.
vips_version=$(sed -n 's:.*"NetVips.Native" Version="\([^"]*\)".*:\1:p' "$root/src/SmashIt.Core/SmashIt.Core.csproj")
packages=$(dotnet nuget locals global-packages --list | sed 's/^global-packages: *//')
vips_notices="$packages/netvips.native.$rid/$vips_version/THIRD-PARTY-NOTICES.md"
[ -f "$vips_notices" ] || { echo "Licences de libvips introuvables : $vips_notices"; exit 1; }
mkdir -p "$folder/tools/licenses"
cp "$vips_notices" "$folder/tools/licenses/libvips-THIRD-PARTY-NOTICES.md"
cat > "$folder/smashit" <<'EOF'
#!/bin/sh
# Smash It command line. To run "smashit" from anywhere: ln -s "$PWD/smashit" ~/.local/bin/smashit
exec "$(dirname "$(readlink -f "$0")")/SmashIt.Cli" "$@"
EOF
chmod +x "$folder/smashit" "$folder/SmashIt.Cli"

# 4. The archive, then a run of what it holds (not of the folder it was made from).
archive="$artifacts/smashit-$platform.tar.gz"
rm -f "$archive"
tar -czf "$archive" -C "$stage" smashit

check=$(mktemp -d)
trap 'rm -rf "$check"' EXIT
tar -xzf "$archive" -C "$check"
mkdir -p "$check/link" "$check/files"
ln -s "$check/smashit/smashit" "$check/link/smashit"
"$check/link/smashit" --help > /dev/null
# Scaled down and lossy, so each result is always smaller and written: libvips, pngquant and oxipng, then cwebp.
cp "$root/docs/screenshots/files.png" "$check/files/resized.png"
cp "$root/docs/screenshots/files.png" "$check/files/converted.png"
"$check/link/smashit" --keep -q 60 --max-size 400 "$check/files/resized.png"
"$check/link/smashit" --keep -q 60 --to webp "$check/files/converted.png"
[ -s "$check/files/resized-compressed.png" ] || { echo "PNG réduit absent de la vérification."; exit 1; }
[ -s "$check/files/converted-compressed.webp" ] || { echo "WebP converti absent de la vérification."; exit 1; }

# 5. Checksums, so people can verify what they downloaded (shasum exists on macOS and Linux, sha256sum only on Linux).
(cd "$artifacts" && shasum -a 256 "smashit-$platform.tar.gz" > "SHA256SUMS-$platform.txt")
echo "✔ $(basename "$archive") ($(du -h "$archive" | cut -f1))"
