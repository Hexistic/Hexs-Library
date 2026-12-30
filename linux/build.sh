#!/bin/sh
# Builds Hexs-Library-x86_64.AppImage. Needs the .NET 10 SDK, and gets the AppImage tool by itself.
set -e
cd "$(dirname "$0")"
out="${1:-$PWD/out}"
rm -rf "$out/app"
mkdir -p "$out/app/usr/bin"
dotnet publish hexs-library.csproj -c Release -o "$out/app/usr/bin"
cp hexs-library.desktop hex.png "$out/app/"
mv "$out/app/hex.png" "$out/app/hexs-library.png"
ln -sf hexs-library.png "$out/app/.DirIcon"
cp ../LICENSE ../LICENSES.txt "$out/app/"
curl -fsSL -o "$out/app/ICU-LICENSE.txt" https://raw.githubusercontent.com/unicode-org/icu/release-72-1/icu4c/LICENSE
notices="$(dirname "$(readlink -f "$(command -v dotnet)")")/ThirdPartyNotices.txt"
if [ -f "$notices" ]; then cp "$notices" "$out/app/DOTNET-NOTICES.txt"; fi
cat > "$out/app/AppRun" <<'END'
#!/bin/sh
exec "$(dirname "$(readlink -f "$0")")/usr/bin/hexs-library" "$@"
END
chmod +x "$out/app/AppRun" "$out/app/usr/bin/hexs-library"
if [ ! -x "$out/appimagetool" ]; then
  curl -fsSL -o "$out/appimagetool" https://github.com/AppImage/appimagetool/releases/download/continuous/appimagetool-x86_64.AppImage
  chmod +x "$out/appimagetool"
fi
ARCH=x86_64 APPIMAGE_EXTRACT_AND_RUN=1 "$out/appimagetool" --no-appstream "$out/app" "$out/Hexs-Library-x86_64.AppImage"
ls -l "$out/Hexs-Library-x86_64.AppImage"
