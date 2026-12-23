#!/bin/bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")" && pwd)"
UNITY_BIN="/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity"
PROJECT="$ROOT/UnityProject"
BUILD_APP="$PROJECT/Builds/macOS/KanoAyu WGMT.app"
DIST_DIR="$ROOT/Distribution"
DMG_PATH="$DIST_DIR/KanoAyu_WGMT_macOS.dmg"
ZIP_PATH="$DIST_DIR/KanoAyu_WGMT_Mac_Distribution.zip"

mkdir -p "$DIST_DIR"

echo "[1/4] Running Unity 6 macOS Apple Silicon + Metal build..."
"$UNITY_BIN" -batchmode -quit \
  -projectPath "$PROJECT" \
  -executeMethod KanoAyuWGMT.Editor.ProjectSetupBuilder.BuildMacOSMetal \
  -logFile "$PROJECT/Builds/build_macos.log"

echo "[2/4] Ad-hoc signing .app bundle..."
codesign --force --deep --sign - "$BUILD_APP"

echo "[3/4] Creating DMG image..."
rm -f "$DMG_PATH"
STAGE_DMG="$(mktemp -d)"
cp -R "$BUILD_APP" "$STAGE_DMG/"
ln -s /Applications "$STAGE_DMG/Applications"
hdiutil create -volname "KanoAyu WGMT" -srcfolder "$STAGE_DMG" -ov -format UDZO "$DMG_PATH"
rm -rf "$STAGE_DMG"
hdiutil verify "$DMG_PATH"

echo "[4/4] Creating distribution ZIP archive..."
rm -f "$ZIP_PATH"
STAGE_ZIP="$(mktemp -d)"
cp "$DMG_PATH" "$STAGE_ZIP/"
for doc in Readme.txt LICENSE THIRD_PARTY_NOTICES.txt プロジェクト概要.md 要件定義書.md 仕様書.md 作業ステータス.md; do
  if [ -f "$ROOT/$doc" ]; then
    cp "$ROOT/$doc" "$STAGE_ZIP/"
  fi
done
(cd "$STAGE_ZIP" && zip -r "$ZIP_PATH" .)
rm -rf "$STAGE_ZIP"

echo "DONE: $DMG_PATH and $ZIP_PATH"
