#!/usr/bin/env bash
# Arma el instalador de Linux x64 de OpenArsenal: un solo .sh autoextraíble con el juego exportado y nada de datos originales.
#
#   herramientas/instalador-linux.sh [--exportar] [--version X]      → dist/instaladores/OpenArsenal-<versión>-linux-x64.sh
#
# El instalador (sin root):  ./OpenArsenal-<v>-linux-x64.sh [--prefix DIR]   instala en ~/.local/opt/OpenArsenal, el lanzador ~/.local/bin/openarsenal y la entrada de menú
#                            ./OpenArsenal-<v>-linux-x64.sh --desinstalar [--purgar]   (--purgar borra también los datos importados y la configuración)
# En el primer arranque el juego pide la carpeta (o el zip) de ARSENAL — Extended Power (V2.0D, V2.0H o la final), verifica arsenal2.adf y importa lo que lee a
# ~/.local/share/OpenArsenal/datos. Entrada: dist/godot/linux-x64/juego/ (herramientas/exportar-godot.sh --solo linux-x64).
set -eu
RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$RAIZ"
VERSION="$("$RAIZ/herramientas/version.sh")"; EXPORTAR=0
while [ $# -gt 0 ]; do
  case "$1" in
    --exportar) EXPORTAR=1; shift;;
    --version) VERSION="$2"; shift 2;;
    *) echo "[instalador-linux] argumento desconocido: $1" >&2; exit 2;;
  esac
done
[ "$EXPORTAR" = 1 ] && herramientas/exportar-godot.sh --solo linux-x64 --sin-verificar >/dev/null
JUEGO=dist/godot/linux-x64/juego
[ -x "$JUEGO/OpenArsenal.x86_64" ] || { echo "[instalador-linux] falta $JUEGO (herramientas/exportar-godot.sh --solo linux-x64, o --exportar)" >&2; exit 3; }
herramientas/version.sh de dist/godot/linux-x64/juego >/dev/null

# nada de datos originales dentro del instalador
if find "$JUEGO" -type f | grep -qiE '\.(agf|asf|acf|sbk|pcx|adf|rgb|pak|gam|eng|nam|mmp)$|/originales/'; then
  echo "[instalador-linux] el exporte trae datos originales; no se empaqueta" >&2; exit 4
fi
if grep -qa "banco-sprites\|arsfonts\|arsenal2.adf" "$JUEGO/OpenArsenal.pck" 2>/dev/null && grep -qa "banco-sprites" "$JUEGO/OpenArsenal.pck"; then
  echo "[instalador-linux] OpenArsenal.pck trae atlas originales; no se empaqueta" >&2; exit 4
fi

SAL=dist/instaladores; mkdir -p "$SAL"
OUT="$SAL/OpenArsenal-$VERSION-linux-x64.sh"
TMP="$(mktemp -d)"; trap 'rm -rf "$TMP"' EXIT
mkdir -p "$TMP/OpenArsenal"
cp -r "$JUEGO"/. "$TMP/OpenArsenal/"
cp herramientas/instalador/openarsenal.svg "$TMP/OpenArsenal/openarsenal.svg"
echo "$VERSION" > "$TMP/OpenArsenal/VERSION"
tar -C "$TMP" -czf "$TMP/carga.tgz" OpenArsenal

cat > "$OUT" <<'CABECERA'
#!/usr/bin/env bash
# Instalador de OpenArsenal (Linux x64). Sin root. Uso: ./este.sh [--prefix DIR] | --desinstalar [--purgar] [--prefix DIR]
set -eu
PREFIJO="${HOME}/.local/opt/OpenArsenal"; DESINSTALAR=0; PURGAR=0
while [ $# -gt 0 ]; do
  case "$1" in
    --prefix) PREFIJO="$2"; shift 2;;
    --desinstalar) DESINSTALAR=1; shift;;
    --purgar) PURGAR=1; shift;;
    -h|--help) sed -n '2,3p' "$0"; exit 0;;
    *) echo "[OpenArsenal] argumento desconocido: $1" >&2; exit 2;;
  esac
done
BIN="${HOME}/.local/bin"; APPS="${XDG_DATA_HOME:-$HOME/.local/share}/applications"; ICONOS="${XDG_DATA_HOME:-$HOME/.local/share}/icons/hicolor/scalable/apps"
DATOS="${XDG_DATA_HOME:-$HOME/.local/share}/OpenArsenal"; CONFIG="${XDG_CONFIG_HOME:-$HOME/.config}/OpenArsenal"
if [ "$DESINSTALAR" = 1 ]; then
  rm -rf "$PREFIJO"; rm -f "$BIN/openarsenal" "$APPS/openarsenal.desktop" "$ICONOS/openarsenal.svg"
  [ "$PURGAR" = 1 ] && rm -rf "$DATOS" "$CONFIG"
  echo "[OpenArsenal] desinstalado de $PREFIJO$([ "$PURGAR" = 1 ] && echo ' (y sus datos importados y configuración)')"
  exit 0
fi
[ "$(uname -m)" = x86_64 ] || { echo "[OpenArsenal] este instalador es para x86_64" >&2; exit 3; }
mkdir -p "$BIN" "$APPS" "$ICONOS"
# se descomprime al lado y se cambia al final: si falla a medias, queda el juego que había
PREFIJO="${PREFIJO%/}"; rm -rf "$PREFIJO.nuevo"; mkdir -p "$PREFIJO.nuevo"
sed '1,/^__CARGA__$/d' "$0" | tar -xz -C "$PREFIJO.nuevo" --strip-components=1 || { rm -rf "$PREFIJO.nuevo"; echo "[OpenArsenal] no se pudo descomprimir (¿falta espacio?)" >&2; exit 4; }
rm -rf "$PREFIJO"; mv "$PREFIJO.nuevo" "$PREFIJO"
cp "$PREFIJO/openarsenal.svg" "$ICONOS/openarsenal.svg"
cat > "$BIN/openarsenal" <<L
#!/usr/bin/env bash
exec "$PREFIJO/OpenArsenal.x86_64" "\$@"
L
chmod +x "$BIN/openarsenal"
cat > "$APPS/openarsenal.desktop" <<D
[Desktop Entry]
Type=Application
Name=OpenArsenal
Comment=Remake de ARSENAL — Extended Power
Exec=$PREFIJO/OpenArsenal.x86_64
Icon=openarsenal
Categories=Game;StrategyGame;
Terminal=false
D
# el desinstalador propio no depende del .sh original
cat > "$PREFIJO/desinstalar.sh" <<U
#!/usr/bin/env bash
set -eu
PURGAR=0; [ "\${1:-}" = "--purgar" ] && PURGAR=1
rm -f "$BIN/openarsenal" "$APPS/openarsenal.desktop" "$ICONOS/openarsenal.svg"
[ "\$PURGAR" = 1 ] && rm -rf "$DATOS" "$CONFIG"
echo "[OpenArsenal] desinstalado de $PREFIJO\$([ "\$PURGAR" = 1 ] && echo ' (y sus datos importados y configuración)')"
rm -rf "$PREFIJO"
U
chmod +x "$PREFIJO/desinstalar.sh"
echo "[OpenArsenal] instalado en $PREFIJO ($(cat "$PREFIJO/VERSION")). Ejecuta «openarsenal» (o la entrada del menú); en el primer arranque pide tu copia de ARSENAL — Extended Power (V2.0D, V2.0H o la final)."
exit 0
__CARGA__
CABECERA
cat "$TMP/carga.tgz" >> "$OUT"
chmod +x "$OUT"
echo "[instalador-linux] $OUT ($(du -h "$OUT" | cut -f1)), sin datos originales"
