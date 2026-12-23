#!/bin/bash
# Signerar Mac-programmet, på en Mac.
#
#     bash tools/signera_mac.sh Hallonkriget-0.9.0-mac-osignerad.zip Hallonkriget-0.9.0-mac.zip
#
# Signaturen är ad hoc: den säger att ingenting i programmet är ändrat, men inte vem som har gjort det. En Mac med
# Apple-processor startar inget utan den, och den som Godot gör på Linux duger inte (programmet dödas vid starten).
# Därför görs allt om här. macOS frågar fortfarande första gången, se docs/installera.md.
set -euo pipefail

from=$(cd "$(dirname "$1")" && pwd)/$(basename "$1")
to=$(cd "$(dirname "$2")" && pwd)/$(basename "$2")
texts=$(cd "$(dirname "$0")" && pwd)/paket
room=$(mktemp -d)
trap 'rm -rf "$room"' EXIT

unzip -q "$from" -d "$room"
app="$room/Hallonkriget.app"
main="$app/Contents/MacOS/Hallonkriget"
cp "$texts/Licenser.txt" "$app/Contents/Resources/"
chmod +x "$main"
xattr -cr "$app"

# Biblioteken var för sig (de ligger i Resources, och dit går inte signaturen av hela programmet), sedan programmet.
find "$app/Contents/Resources" -type f \( -name '*.dylib' -o -perm +111 \) -print0 | xargs -0 codesign --force --sign -
codesign --force --deep --sign - "$app"
codesign --verify --deep --strict --verbose=2 "$app"

# Båda processorerna ska finnas och vara signerade, i programmet och i .NET.
lipo "$main" -verify_arch x86_64 arm64
for cpu in x86_64 arm64; do
  codesign --verify --architecture "$cpu" "$main"
  runtime="$app/Contents/Resources/data_Hallonkriget_macos_$cpu/libcoreclr.dylib"
  lipo "$runtime" -verify_arch "$cpu"
  codesign --verify --strict "$runtime"
done

rm -f "$to"
ditto -c -k --keepParent "$app" "$to"
echo "Signerat: $to"
