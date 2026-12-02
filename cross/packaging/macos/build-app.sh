#!/usr/bin/env bash
# Builds a macOS .app bundle and a portable tar.gz from a self-contained publish.
# Usage: VERSION=1.3.0 ARCH=arm64 PUBLISH=/path/to/publish OUT=/path/to/dist ./build-app.sh
# ARCH is arm64 or x64. CODESIGN_IDENTITY can override the default ad-hoc "-" identity.
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "$HERE/../../.." && pwd)"
VERSION="${VERSION:-1.3.0}"
PUBLISH="${PUBLISH:-$ROOT/cross/publish/osx-arm64}"
OUT="${OUT:-$ROOT/dist/macos}"
ICON="${ICON:-$ROOT/cross/Sc880.Desktop/Assets/icon.icns}"
IDENTITY="${CODESIGN_IDENTITY:--}"
APP_NAME="Brauberg SC-880"
APP="$OUT/$APP_NAME.app"

if [ "${ARCH:-}" != "arm64" ] && [ "${ARCH:-}" != "x64" ]; then
  case "$(uname -m)" in
    arm64) ARCH="arm64" ;;
    x86_64) ARCH="x64" ;;
    *) echo "error: set ARCH to arm64 or x64" >&2; exit 1 ;;
  esac
fi

if [ ! -x "$PUBLISH/BraubergSC880" ]; then
  echo "error: publish directory '$PUBLISH' does not contain BraubergSC880" >&2
  echo "run: dotnet publish cross/Sc880.Desktop -c Release -r osx-$ARCH --self-contained true -o $PUBLISH" >&2
  exit 1
fi
if [ ! -f "$ICON" ]; then
  echo "error: icon not found at '$ICON'" >&2
  exit 1
fi

rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"

if command -v ditto >/dev/null 2>&1; then
  ditto "$PUBLISH" "$APP/Contents/MacOS"
else
  cp -a "$PUBLISH/." "$APP/Contents/MacOS/"
fi
cp "$ICON" "$APP/Contents/Resources/icon.icns"
chmod +x "$APP/Contents/MacOS/BraubergSC880"

sed "s/@VERSION@/$VERSION/g" "$HERE/Info.plist" > "$APP/Contents/Info.plist"
printf 'APPL????' > "$APP/Contents/PkgInfo"

if command -v plutil >/dev/null 2>&1; then
  plutil -lint "$APP/Contents/Info.plist" >/dev/null
fi

xattr -cr "$APP" 2>/dev/null || true
if command -v codesign >/dev/null 2>&1; then
  codesign --force --deep --sign "$IDENTITY" "$APP"
  codesign --verify --deep --strict "$APP"
else
  echo "warning: codesign not available, bundle is unsigned" >&2
fi

mkdir -p "$OUT"
TAR="$OUT/brauberg-sc880-$VERSION-macos-$ARCH.tar.gz"
COPYFILE_DISABLE=1 tar -C "$OUT" -czf "$TAR" "$APP_NAME.app"
echo "$TAR"
