#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p build
# Convert the bundled PWA artwork to the size and opaque RGB format required by AppIcon.
sips -z 1024 1024 -s format bmp ../../../src/Hub/icon5-512.png --out build/AppIcon.bmp
sips -s format png build/AppIcon.bmp --out App/Assets.xcassets/AppIcon.appiconset/AppIcon.png
args=(-project LumaWake.xcodeproj -scheme LumaWake -configuration Release -derivedDataPath "$PWD/build/Derived")
case "${1:-simulator}" in
  simulator)
    xcodebuild "${args[@]}" -destination "generic/platform=iOS Simulator" CODE_SIGNING_ALLOWED=NO build
    ditto -c -k --keepParent build/Derived/Build/Products/Release-iphonesimulator/LumaWake.app build/LumaWake-simulador.zip
    ;;
  device)
    xcodebuild "${args[@]}" -destination "generic/platform=iOS" CODE_SIGNING_ALLOWED=NO build
    ;;
  export)
    : "${WAKE_TEAM:?Define el equipo de Apple}" "${WAKE_APP_ID:?Define el identificador con Multicast}" "${WAKE_EXPORT_PLIST:?Define las opciones de distribución}"
    test -f "$WAKE_EXPORT_PLIST"
    xcodebuild "${args[@]}" -destination "generic/platform=iOS" DEVELOPMENT_TEAM="$WAKE_TEAM" PRODUCT_BUNDLE_IDENTIFIER="$WAKE_APP_ID" -archivePath "$PWD/build/LumaWake.xcarchive" archive
    app=build/LumaWake.xcarchive/Products/Applications/LumaWake.app
    codesign --verify --deep --strict "$app"
    codesign -d --entitlements :- "$app" > build/entitlements.plist
    test "$(/usr/libexec/PlistBuddy -c 'Print :com.apple.developer.networking.multicast' build/entitlements.plist)" = true
    xcodebuild -exportArchive -archivePath "$PWD/build/LumaWake.xcarchive" -exportPath "$PWD/build/export" -exportOptionsPlist "$WAKE_EXPORT_PLIST"
    ;;
  *) echo "Usa simulator, device o export" >&2; exit 2;;
esac
