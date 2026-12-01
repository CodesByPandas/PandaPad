#!/usr/bin/env bash
# Builds the iPhone/iPad app for release, on a Mac: a clean build from scratch.
#
#   ./release-ios.sh            (once: chmod +x release-ios.sh, or run it as: bash release-ios.sh)
#
# The version comes from pubspec.yaml, set on Windows by release.ps1. Upload to App Store
# Connect from Xcode (Product > Archive). Nothing Apple-related goes on GitHub releases.
set -euo pipefail

if [[ "$(uname)" != "Darwin" ]]; then
  echo "This script builds the iOS app and only runs on a Mac (Xcode is needed)." >&2
  exit 1
fi

root="$(cd "$(dirname "$0")" && pwd)"
cd "$root/PandaPad_mobile"

version="$(sed -n 's/^version:[[:space:]]*//p' pubspec.yaml | head -n 1 | tr -d '\r')"
echo "Building PandaPad for iOS, version ${version:-unknown}..."
echo

flutter clean
flutter build ios --release

echo
echo "PandaPad ${version:-} for iOS is built: PandaPad_mobile/build/ios/iphoneos/Runner.app"
echo "Upload it to App Store Connect from Xcode (Product > Archive)."
