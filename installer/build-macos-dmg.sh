#!/usr/bin/env bash
# Builds a self-contained macOS .app bundle and drag-to-Applications .dmg for IBC 716 Utility.
# Optionally signs with your Apple Developer ID Application certificate and notarizes with Apple.
#
# Usage (unsigned local test build):
#   ./installer/build-macos-dmg.sh
#
# Usage (signed + notarized):
#   SIGN_IDENTITY="Developer ID Application: Your Name (TEAMID)" \
#   NOTARY_PROFILE="ibc-notary" \
#   ./installer/build-macos-dmg.sh osx-arm64
#
# One-time setup for Apple notarization keychain profile:
#   xcrun notarytool store-credentials "ibc-notary" \
#     --apple-id "you@example.com" --team-id "YOURTEAMID" --password "app-specific-password"

set -euo pipefail

RID="${1:-osx-arm64}"           # osx-arm64 (Apple Silicon) or osx-x64 (Intel)
VERSION="${VERSION:-2.1.0}"
APP_NAME="IBC 716 Utility"
SIGN_IDENTITY="${SIGN_IDENTITY:-}"
NOTARY_PROFILE="${NOTARY_PROFILE:-}"

REPO_ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PROJECT="$REPO_ROOT/Ibc716Utility.Desktop/Ibc716Utility.Desktop.csproj"
ENTITLEMENTS="$REPO_ROOT/installer/entitlements.plist"
PUBLISH_DIR="$REPO_ROOT/publish/$RID"
STAGE_DIR="$REPO_ROOT/publish/dmg-stage-$RID"
APP_DIR="$STAGE_DIR/$APP_NAME.app"
OUT_DIR="$REPO_ROOT/installer/output"
DMG_PATH="$OUT_DIR/Ibc716Utility-$VERSION-$RID.dmg"

echo "==> Publishing $PROJECT for $RID (self-contained)..."
rm -rf "$PUBLISH_DIR" "$STAGE_DIR"
dotnet publish "$PROJECT" -c Release -r "$RID" --self-contained true -o "$PUBLISH_DIR"

echo "==> Creating '$APP_NAME.app' bundle..."
mkdir -p "$APP_DIR/Contents/MacOS" "$APP_DIR/Contents/Resources" "$OUT_DIR"
cp -R "$PUBLISH_DIR/"* "$APP_DIR/Contents/MacOS/"
chmod +x "$APP_DIR/Contents/MacOS/Ibc716Utility.Desktop"

cat > "$APP_DIR/Contents/Info.plist" << PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>CFBundleName</key><string>$APP_NAME</string>
    <key>CFBundleDisplayName</key><string>IBC 716/718 Converter Utility 2.0</string>
    <key>CFBundleIdentifier</key><string>com.ibc.716utility</string>
    <key>CFBundleVersion</key><string>$VERSION</string>
    <key>CFBundleShortVersionString</key><string>$VERSION</string>
    <key>CFBundleExecutable</key><string>Ibc716Utility.Desktop</string>
    <key>CFBundlePackageType</key><string>APPL</string>
    <key>LSMinimumSystemVersion</key><string>12.0</string>
    <key>NSHighResolutionCapable</key><true/>
</dict>
</plist>
PLIST

if [[ -n "$SIGN_IDENTITY" ]]; then
    echo "==> Code-signing embedded libraries and executables with '$SIGN_IDENTITY'..."
    find "$APP_DIR/Contents/MacOS" -type f \( -name "*.dylib" -o -name "*.so" -o -perm -111 \) | while read -r bin; do
        if file "$bin" | grep -q "Mach-O"; then
            codesign --force --options runtime --timestamp \
                --entitlements "$ENTITLEMENTS" \
                --sign "$SIGN_IDENTITY" "$bin"
        fi
    done

    echo "==> Code-signing '$APP_NAME.app' bundle..."
    codesign --force --options runtime --timestamp \
        --entitlements "$ENTITLEMENTS" \
        --sign "$SIGN_IDENTITY" "$APP_DIR"

    codesign --verify --deep --strict --verbose=2 "$APP_DIR"
else
    echo "==> SIGN_IDENTITY not set — building unsigned .app (set SIGN_IDENTITY to sign)."
fi

echo "==> Creating drag-to-Applications DMG at $DMG_PATH..."
ln -s /Applications "$STAGE_DIR/Applications"
rm -f "$DMG_PATH"
hdiutil create -volname "$APP_NAME $VERSION" \
    -srcfolder "$STAGE_DIR" \
    -ov -format UDZO \
    "$DMG_PATH"

if [[ -n "$SIGN_IDENTITY" ]]; then
    echo "==> Code-signing DMG..."
    codesign --force --timestamp --sign "$SIGN_IDENTITY" "$DMG_PATH"
fi

if [[ -n "$NOTARY_PROFILE" ]]; then
    if [[ -z "$SIGN_IDENTITY" ]]; then
        echo "ERROR: NOTARY_PROFILE requires SIGN_IDENTITY to be set." >&2
        exit 1
    fi
    echo "==> Submitting DMG to Apple Notarization (profile: $NOTARY_PROFILE)..."
    xcrun notarytool submit "$DMG_PATH" --keychain-profile "$NOTARY_PROFILE" --wait
    echo "==> Stapling notarization ticket to DMG..."
    xcrun stapler staple "$DMG_PATH"
    xcrun stapler validate "$DMG_PATH"
fi

echo "==> Done! Output: $DMG_PATH"
