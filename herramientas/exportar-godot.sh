#!/usr/bin/env bash
# Exporta el juego (godot/) con los presets de godot/export_presets.cfg, headless, y comprueba cada binario.
#
#   herramientas/exportar-godot.sh [--solo <linux-x64|linux-arm64|windows-x64|macos-arm64>] [--ticks N] [--sin-verificar]
#
# Salida: dist/godot/<plataforma>/ con juego/ (binario, .pck y el runtime de .NET), originales/ (godot/originales, que genera godot-assets.py) y
# recursos/V2/ (mapas, datos, partidas, audio/source-audios, graficos/fuentes, graficos/paletas y graficos/fondos). Datos y binario no se mezclan: la carpeta de
# datos se busca hacia arriba desde el ejecutable (Datos.cs). dist/ no se versiona.
#
# Verificación (partida 04, sin ventana, N ticks, sale con 0 e imprime «[openarsenal] salida · tick N · datos sí · sonido sí»: sin los datos junto al binario no cuenta):
#   linux-x64 nativo · windows-x64 con wine (si está) · linux-arm64 con qemu-aarch64 y las librerías arm64 en $ARM64_ROOT (si están) ·
#   macos-arm64 nativo en un Mac con Apple Silicon (en Linux no se puede ejecutar: SKIP y solo el formato). Un SKIP no es OK: el resumen lo dice y la salida no es 0 solo por eso.
# Android: lo arma herramientas/instalador-android.sh (SDK en ~/Android/Sdk, JDK 21); aquí no se exporta.
#
# Requiere godot-mono ($GODOT; en macOS /Applications/Godot_mono.app/Contents/MacOS/Godot) y sus plantillas de exportación (~/.local/share/godot/export_templates/<versión>.mono, en macOS ~/Library/Application Support/Godot/export_templates/<versión>.mono; se bajan de
# https://github.com/godotengine/godot/releases/download/<v>-stable/Godot_v<v>-stable_mono_export_templates.tpz).
set -u
RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$RAIZ" || exit 1
source "$RAIZ/herramientas/remake-cfg.sh"
TICKS=100; SOLO=""; VERIFICAR=1
while [ $# -gt 0 ]; do
  case "$1" in
    --solo) SOLO="$2"; shift 2;;
    --ticks) TICKS="$2"; shift 2;;
    --sin-verificar) VERIFICAR=0; shift;;
    *) echo "[exportar-godot] argumento desconocido: $1" >&2; exit 2;;
  esac
done

GODOT=${GODOT:-godot-mono}
command -v "$GODOT" >/dev/null || { echo "[exportar-godot] falta $GODOT" >&2; exit 3; }
VERSION="$("$GODOT" --version | sed -E 's/^([0-9]+\.[0-9]+(\.[0-9]+)?\.stable\.mono).*/\1/')"
if [ "$(uname)" = Darwin ]; then PLANTILLAS="$HOME/Library/Application Support/Godot/export_templates/$VERSION"
else PLANTILLAS="$HOME/.local/share/godot/export_templates/$VERSION"; fi
[ -f "$PLANTILLAS/version.txt" ] || {
  echo "[exportar-godot] faltan las plantillas de exportación $VERSION en $PLANTILLAS" >&2
  echo "[exportar-godot] bájalas de https://github.com/godotengine/godot/releases (Godot_v*_mono_export_templates.tpz) y descomprime su carpeta templates/ ahí" >&2
  exit 3
}
PARTIDA=recursos/V2/partidas/partida04-unjordi.gam
SIN_DATOS=0
[ -d recursos/V2/mapas ] && [ -d godot/originales ] && [ -f "$PARTIDA" ] || SIN_DATOS=1
[ "$SIN_DATOS" = 0 ] || { VERIFICAR=0; echo "[exportar-godot] sin los datos del juego original: se exporta solo el juego, sin probarlo (los pone cada jugador al instalar)"; }

# plataforma|preset|archivo ejecutable (dentro de juego/)
PLATAFORMAS=(
  "linux-x64|Linux x64|OpenArsenal.x86_64"
  "linux-arm64|Linux arm64|OpenArsenal.arm64"
  "windows-x64|Windows x64|OpenArsenal.exe"
  "macos-arm64|macOS arm64|OpenArsenal.zip"
)

# el ícono (el kamikaze del original): los presets de Windows y macOS lo leen de dist/plantillas/
herramientas/icono-original.sh >/dev/null || echo "[exportar-godot] sin el ícono original: los binarios llevan el de Godot" >&2

echo "[exportar-godot] importando el proyecto"
( cd godot && "$GODOT" --headless --import >/dev/null 2>&1 )

declare -A RESULTADO
FALLOS=0
for fila in "${PLATAFORMAS[@]}"; do
  IFS='|' read -r plat preset binario <<<"$fila"
  [ -n "$SOLO" ] && [ "$SOLO" != "$plat" ] && continue
  dest="dist/godot/$plat"
  rm -rf "$dest"; mkdir -p "$dest/juego"
  echo "$("$RAIZ/herramientas/version.sh") $(git -C "$RAIZ" rev-parse --short HEAD)" >"$dest/juego/version.txt"   # lo que el instalador comprueba antes de ponerle su nombre
  # macOS solo Apple Silicon: la plantilla oficial de Godot 4.7 solo trae binarios universales y el preset apunta a la arm64 que arma este script
  if [ "$plat" = macos-arm64 ]; then
    GODOT="$GODOT" herramientas/plantilla-macos-arm64.sh >/dev/null || { RESULTADO[$plat]="FALLA: sin plantilla arm64"; FALLOS=$((FALLOS+1)); continue; }
  fi
  echo "[exportar-godot] $plat: exportando ($preset)"
  salida="$( cd godot && "$GODOT" --headless --export-release "$preset" 2>&1 )"
  if echo "$salida" | grep -qE "^ERROR: (Export|System|Failed|Cannot|Template)|no export template|No export template" || [ ! -f "$dest/juego/$binario" ]; then
    echo "$salida" | grep -E "^ERROR" | head -5 >&2
    RESULTADO[$plat]="FALLA: no se exportó"; FALLOS=$((FALLOS+1)); continue
  fi
  # datos junto al binario
  if [ "$SIN_DATOS" = 0 ]; then
    mkdir -p "$dest/recursos/V2/audio" "$dest/recursos/V2/graficos"
    cp -r godot/originales "$dest/originales"
    for d in mapas datos partidas; do cp -r "recursos/V2/$d" "$dest/recursos/V2/"; done
    cp -r recursos/V2/audio/source-audios "$dest/recursos/V2/audio/"
    cp -r recursos/V2/graficos/fuentes recursos/V2/graficos/paletas recursos/V2/graficos/fondos "$dest/recursos/V2/graficos/"   # fondos: los JPG de la intro y los menús (FlujoJuego.Jpg)
  fi
  if [ "$plat" = macos-arm64 ]; then
    ( cd "$dest/juego" && unzip -q -o OpenArsenal.zip && rm OpenArsenal.zip )
    # un solo .app: los datos van en Contents/ (Datos.cs los busca subiendo desde Contents/MacOS); el instalador los quita
    [ "$SIN_DATOS" = 1 ] || mv "$dest/originales" "$dest/recursos" "$dest/juego/OpenArsenal.app/Contents/"
    # meter archivos invalida la firma ad hoc del export: se vuelve a firmar (en Linux no hay codesign; lo firma instalador-macos.sh en un Mac)
    [ "$(uname)" = Darwin ] && codesign --force --deep -s - "$dest/juego/OpenArsenal.app" 2>/dev/null
    binario_real="OpenArsenal.app/Contents/MacOS/OpenArsenal"
  else
    binario_real="$binario"
  fi
  [ "$VERIFICAR" = 1 ] || { RESULTADO[$plat]="exportado (sin verificar)"; continue; }

  # se prueba una copia fuera del repo: dentro de él, Datos.cs encontraría recursos/V2 del propio repo y la prueba no diría nada de los datos exportados
  copia="$(mktemp -d /var/tmp/exportar-godot.XXXXXX)"; trap 'rm -rf "$copia"' EXIT   # a disco: /tmp puede ser RAM
  cp -r "$dest/." "$copia/"
  [ -n "${PROBAR_SIN_DATOS:-}" ] && rm -rf "$copia/recursos" "$copia/originales" "$copia/juego/OpenArsenal.app/Contents/recursos" "$copia/juego/OpenArsenal.app/Contents/originales"   # solo para comprobar que la prueba falla sin ellos
  part="$copia/recursos/V2/partidas/partida04-unjordi.gam"
  [ "$plat" = macos-arm64 ] && part="$copia/juego/OpenArsenal.app/Contents/recursos/V2/partidas/partida04-unjordi.gam"
  [ -f "$part" ] || part="$copia/partida04-ausente.gam"
  log="$(mktemp)"
  # los ganchos de la prueba van en la sección [pruebas] del remake.cfg de una carpeta de usuario propia (godot/Pruebas/BanderasPruebas.cs)
  case "$plat" in
    linux-x64)
      remake_cfg_linux "$copia/usuario" partida="$part" ticks="$TICKS" salir=1
      ( cd "$copia/juego" && XDG_DATA_HOME="$copia/usuario" timeout 300 "./$binario_real" --headless ) >"$log" 2>&1; rc=$?;;
    windows-x64)
      if command -v wine >/dev/null; then
        export WINEPREFIX="$copia/wine" WINEARCH=win64; WINEDEBUG=-all wine wineboot -i >/dev/null 2>&1
        remake_cfg_wine "$WINEPREFIX" partida="$(winepath -w "$part" 2>/dev/null || echo "$part")" ticks="$TICKS" salir=1
        ( cd "$copia/juego" && WINEDEBUG=-all timeout 600 wine "./$binario_real" --headless ) >"$log" 2>&1; rc=$?
        wineserver -k 2>/dev/null; unset WINEPREFIX WINEARCH
      else rc=SKIP; fi;;
    linux-arm64)
      if command -v qemu-aarch64 >/dev/null && [ -d "${ARM64_ROOT:-/usr/aarch64-linux-gnu}/lib" ]; then
        remake_cfg_linux "$copia/usuario" partida="$part" ticks="$TICKS" salir=1
        ( cd "$copia/juego" && XDG_DATA_HOME="$copia/usuario" timeout 600 qemu-aarch64 -L "${ARM64_ROOT:-/usr/aarch64-linux-gnu}" "./$binario_real" --headless ) >"$log" 2>&1; rc=$?
      else rc=SKIP; fi;;
    macos-arm64)
      if [ "$(uname)" = Darwin ] && [ "$(uname -m)" = arm64 ]; then
        remake_cfg_macos "$copia/usuario" partida="$part" ticks="$TICKS" salir=1
        ( cd "$copia/juego" && HOME="$copia/usuario" timeout 300 "./$binario_real" --headless ) >"$log" 2>&1; rc=$?
      else rc=SKIP; fi;;
    *) rc=SKIP;;
  esac
  if [ "$rc" = SKIP ]; then
    rm -rf "$copia"
    # sin poder ejecutarlo: al menos el formato del binario y su .pck
    tipo="$(file -b "$dest/juego/$binario_real")"
    case "$plat" in
      linux-arm64) formato_ok=$(echo "$tipo" | grep -c "ELF 64-bit.*ARM aarch64"); pck="$dest/juego/OpenArsenal.pck";;
      macos-arm64) formato_ok=$(echo "$tipo" | grep -c "Mach-O 64-bit executable arm64"); pck="$dest/juego/OpenArsenal.app/Contents/Resources/OpenArsenal.pck";;
      *) formato_ok=1; pck=/dev/null;;
    esac
    if [ "$formato_ok" = 0 ] || [ ! -e "$pck" ]; then
      RESULTADO[$plat]="FALLA: el binario exportado no tiene el formato esperado ($tipo)"; FALLOS=$((FALLOS+1)); continue
    fi
    RESULTADO[$plat]="exportado y con el formato esperado; SKIP la ejecución (no se puede correr aquí)"
  elif [ "$rc" = 0 ] && grep -q "\[openarsenal\] salida · tick $TICKS · datos sí · sonido sí" "$log"; then
    RESULTADO[$plat]="OK: arranca la partida 04 y sale con 0 en el tick $TICKS ($(grep -o 'edificios [0-9]*' "$log" | head -1))"
  else
    RESULTADO[$plat]="FALLA: código $rc (log $log, copia $copia)"; FALLOS=$((FALLOS+1)); continue
  fi
  rm -f "$log"
  rm -rf "$copia"
done

echo
echo "[exportar-godot] resumen (dist/godot/):"
for fila in "${PLATAFORMAS[@]}"; do
  IFS='|' read -r plat _ _ <<<"$fila"
  [ -n "${RESULTADO[$plat]:-}" ] && printf '  %-16s %s\n' "$plat" "${RESULTADO[$plat]}"
done
echo "  android          no se exporta aquí: herramientas/instalador-android.sh"
[ "$FALLOS" = 0 ] || exit 1
