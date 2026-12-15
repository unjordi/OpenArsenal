#!/usr/bin/env bash
# Arma la entrega de macOS arm64 (Apple Silicon) de OpenArsenal: un .zip con OpenArsenal.app (conserva permisos y enlaces) y, solo si corre en macOS, la firma ad hoc
# y un .dmg con el acceso directo a /Applications. Nada de datos originales dentro.
#
#   herramientas/instalador-macos.sh [--exportar] [--version X]      → dist/instaladores/OpenArsenal-<versión>-macos-arm64.zip (+ .dmg en macOS)
#
# El .app no lleva los datos del juego: en el primer arranque pide la carpeta (o el zip) de ARSENAL — Extended Power (V2.0D, V2.0H o la final) y los importa a
# ~/Library/Application Support/OpenArsenal/datos. Sin firma de desarrollador, Gatekeeper pide «Abrir» con clic derecho la primera vez
# (o: xattr -dr com.apple.quarantine /Applications/OpenArsenal.app).
set -eu
RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$RAIZ"
VERSION="$("$RAIZ/herramientas/version.sh")"; EXPORTAR=0
while [ $# -gt 0 ]; do
  case "$1" in
    --exportar) EXPORTAR=1; shift;;
    --version) VERSION="$2"; shift 2;;
    *) echo "[instalador-macos] argumento desconocido: $1" >&2; exit 2;;
  esac
done
[ "$EXPORTAR" = 1 ] && herramientas/exportar-godot.sh --solo macos-arm64 --sin-verificar >/dev/null
EXPORTADO=dist/godot/macos-arm64/juego/OpenArsenal.app
[ -d "$EXPORTADO/Contents/MacOS" ] || { echo "[instalador-macos] falta $EXPORTADO (herramientas/exportar-godot.sh --solo macos-arm64, o --exportar)" >&2; exit 3; }
herramientas/version.sh de dist/godot/macos-arm64/juego >/dev/null
# el exportado trae los datos del original en Contents/ (para probarlo); el instalador lleva solo el juego: los pide al jugador al arrancar
LIMPIO="$(mktemp -d)"; trap 'rm -rf "$LIMPIO"' EXIT
cp -R "$EXPORTADO" "$LIMPIO/"; APP="$LIMPIO/OpenArsenal.app"
rm -rf "$APP/Contents/originales" "$APP/Contents/recursos"
if find "$APP" -type f | grep -qiE '\.(agf|asf|acf|sbk|pcx|adf|rgb|pak|gam|eng|nam|mmp)$|/originales/'; then
  echo "[instalador-macos] el .app trae datos originales; no se empaqueta" >&2; exit 4
fi
SAL=dist/instaladores; mkdir -p "$SAL"
ZIP="$SAL/OpenArsenal-$VERSION-macos-arm64.zip"
rm -f "$ZIP"
if [ "$(uname -s)" = Darwin ]; then
  codesign --force --deep -s - "$APP"
fi
( cd "$LIMPIO" && zip -q -r -y -X "$RAIZ/$ZIP" "$(basename "$APP")" )
echo "[instalador-macos] $ZIP ($(du -h "$ZIP" | cut -f1)), sin datos originales"
if [ "$(uname -s)" = Darwin ]; then
  DMG="$SAL/OpenArsenal-$VERSION-macos-arm64.dmg"
  TMP="$(mktemp -d)"; trap 'rm -rf "$TMP" "$LIMPIO"' EXIT
  cp -R "$APP" "$TMP/"; ln -s /Applications "$TMP/Applications"
  rm -f "$DMG"; hdiutil create -quiet -volname OpenArsenal -srcfolder "$TMP" -ov -format UDZO "$DMG"
  echo "[instalador-macos] $DMG"
else
  echo "[instalador-macos] el .dmg se arma en macOS (hdiutil): vuelve a correr este script allí"
fi
