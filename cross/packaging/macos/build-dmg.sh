#!/usr/bin/env bash
# Builds a DMG from an existing .app bundle. macOS only (uses hdiutil).
# Usage: VERSION=1.3.0 ARCH=arm64 APP="/path/Brauberg SC-880.app" OUT=/path/to/dist ./build-dmg.sh
set -euo pipefail

HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT="$(cd "$HERE/../../.." && pwd)"
VERSION="${VERSION:-1.3.0}"
OUT="${OUT:-$ROOT/dist/macos}"
ARCH="${ARCH:-}"
APP_NAME="Brauberg SC-880"
APP="${APP:-$OUT/$APP_NAME.app}"

if [ -z "$ARCH" ]; then
  echo "error: set ARCH to arm64 or x64" >&2
  exit 1
fi
if [ ! -d "$APP" ]; then
  echo "error: app bundle not found at '$APP'" >&2
  exit 1
fi
if ! command -v hdiutil >/dev/null 2>&1; then
  echo "error: hdiutil not found; DMG can only be built on macOS" >&2
  exit 1
fi

STAGE="$(mktemp -d)"
trap 'rm -rf "$STAGE"' EXIT

ditto "$APP" "$STAGE/$APP_NAME.app"
ln -s /Applications "$STAGE/Applications"

mkdir -p "$OUT"
DMG="$OUT/brauberg-sc880-$VERSION-macos-$ARCH.dmg"
rm -f "$DMG"
hdiutil create \
  -volname "$APP_NAME" \
  -srcfolder "$STAGE" \
  -ov \
  -format UDZO \
  "$DMG" >/dev/null
echo "$DMG"
