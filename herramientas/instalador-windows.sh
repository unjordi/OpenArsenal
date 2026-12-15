#!/usr/bin/env bash
# Arma el instalador de Windows x64 de OpenArsenal con NSIS (makensis corre en Linux y en macOS): dist/instaladores/OpenArsenal-<versión>-windows-x64.exe.
# Por usuario (%LOCALAPPDATA%\Programs\OpenArsenal), sin administrador, sin datos originales: una página del instalador pide el arsenal2.adf del jugador y lo importa; entrada en el menú Inicio y en «Aplicaciones».
#
#   herramientas/instalador-windows.sh [--exportar] [--version X]
# Requiere makensis (macOS: brew install makensis · AUR: nsis) y el exporte dist/godot/windows-x64/juego/ (herramientas/exportar-godot.sh --solo windows-x64, o --exportar).
set -eu
RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$RAIZ"
VERSION="$("$RAIZ/herramientas/version.sh")"; EXPORTAR=0
while [ $# -gt 0 ]; do
  case "$1" in
    --exportar) EXPORTAR=1; shift;;
    --version) VERSION="$2"; shift 2;;
    *) echo "[instalador-windows] argumento desconocido: $1" >&2; exit 2;;
  esac
done
command -v makensis >/dev/null || { echo "[instalador-windows] falta makensis (NSIS): brew install makensis (macOS) o yay -S --needed nsis" >&2; exit 3; }
[ "$EXPORTAR" = 1 ] && herramientas/exportar-godot.sh --solo windows-x64 --sin-verificar >/dev/null
JUEGO=dist/godot/windows-x64/juego
[ -f "$JUEGO/OpenArsenal.exe" ] || { echo "[instalador-windows] falta $JUEGO (herramientas/exportar-godot.sh --solo windows-x64, o --exportar)" >&2; exit 3; }
herramientas/version.sh de dist/godot/windows-x64/juego >/dev/null
if find "$JUEGO" -type f | grep -qiE '\.(agf|asf|acf|sbk|pcx|adf|rgb|pak|gam|eng|nam|mmp)$|/originales/'; then
  echo "[instalador-windows] el exporte trae datos originales; no se empaqueta" >&2; exit 4
fi
mkdir -p dist/instaladores
SAL="$RAIZ/dist/instaladores/OpenArsenal-$VERSION-windows-x64.exe"
makensis -V2 -DVERSION="$VERSION" -DORIGEN="$RAIZ/$JUEGO" -DSALIDA="$SAL" herramientas/instalador/openarsenal.nsi
echo "[instalador-windows] $SAL ($(du -h "$SAL" | cut -f1)), sin datos originales"
