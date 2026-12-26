#!/bin/bash
# Membuat dist/PPFApplierNET.app untuk Mac Apple Silicon.
# Pemakaian: ./scripts/build-app.sh
set -euo pipefail

cd "$(dirname "$0")/.."

NAME="PPFApplierNET"
PROJECT="src/PPFApplierNET/PPFApplierNET.vbproj"
BUNDLE_ID="io.github.aldirafa.PPFApplierNET"
APP="dist/$NAME.app"
PUBLISH_DIR="$(mktemp -d)"
trap 'rm -rf "$PUBLISH_DIR"' EXIT

VERSION="$(dotnet msbuild "$PROJECT" -getProperty:Version)"
echo "Membuat $NAME $VERSION…"

# self-contained: runtime .NET ikut dibungkus, jadi pengguna tidak perlu memasang .NET.
# PublishSingleFile: semua DLL digabung ke satu program supaya isi bundle bisa ditandatangani.
dotnet publish "$PROJECT" \
    --configuration Release \
    --runtime osx-arm64 \
    --self-contained true \
    --output "$PUBLISH_DIR" \
    --nologo --verbosity quiet \
    -p:PublishSingleFile=true \
    -p:DebugType=none

# Versi macOS minimum mengikuti yang diminta runtime .NET.
MIN_MACOS="$(vtool -show-build "$PUBLISH_DIR/$NAME" | awk '/minos/ { print $2; exit }')"

rm -rf "$APP"
mkdir -p "$APP/Contents/MacOS" "$APP/Contents/Resources"
cp "$PUBLISH_DIR/$NAME" "$PUBLISH_DIR"/*.dylib "$APP/Contents/MacOS/"
cp assets/AppIcon.icns "$APP/Contents/Resources/"

cat > "$APP/Contents/Info.plist" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key>
    <string>$NAME</string>
    <key>CFBundleDisplayName</key>
    <string>$NAME</string>
    <key>CFBundleIdentifier</key>
    <string>$BUNDLE_ID</string>
    <key>CFBundleExecutable</key>
    <string>$NAME</string>
    <key>CFBundleIconFile</key>
    <string>AppIcon</string>
    <key>CFBundlePackageType</key>
    <string>APPL</string>
    <key>CFBundleShortVersionString</key>
    <string>$VERSION</string>
    <key>CFBundleVersion</key>
    <string>$VERSION</string>
    <key>CFBundleDevelopmentRegion</key>
    <string>id</string>
    <key>LSApplicationCategoryType</key>
    <string>public.app-category.utilities</string>
    <key>LSMinimumSystemVersion</key>
    <string>$MIN_MACOS</string>
    <key>NSHighResolutionCapable</key>
    <true/>
</dict>
</plist>
EOF
plutil -lint -s "$APP/Contents/Info.plist"

# Tanda tangan "ad hoc" (-): cukup untuk Mac sendiri, tapi bukan pengganti Developer ID.
codesign --force --sign - "$APP"/Contents/MacOS/*.dylib
codesign --force --sign - "$APP"
codesign --verify --deep --strict "$APP"

echo "Selesai: $APP ($(du -sh "$APP" | cut -f1 | tr -d ' '), minimal macOS $MIN_MACOS)"
