#!/usr/bin/env bash
# Prueba el instalador de Windows con wine en un prefijo temporal: una copia que no sirve se rechaza (código 4), con la buena (/ADF=) importa los datos, el juego
# abre sin volver a pedirla (headless), desinstala con /PURGAR y comprueba que no queda nada.
#   herramientas/probar-instalador-windows.sh [COPIA_ORIGINAL]      (carpeta o .zip; por omisión $ORIGINAL o ~/.arsenal/)
set -u
RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
source "$RAIZ/herramientas/remake-cfg.sh"
INST="$RAIZ/dist/instaladores/OpenArsenal-$("$RAIZ/herramientas/version.sh")-windows-x64.exe"
[ -f "$INST" ] || { echo "[probar-instalador-windows] falta el instalador (herramientas/instalador-windows.sh)" >&2; exit 3; }
command -v wine >/dev/null || { echo "[probar-instalador-windows] falta wine" >&2; exit 3; }
COPIA="${1:-${ORIGINAL:-$HOME/.arsenal}}"
export LC_ALL=C.UTF-8   # sin UTF-8 (una sesión ssh) wine no crea los mapas con acentos
export WINEPREFIX="$(mktemp -d)"; export WINEDEBUG=-all WINEARCH=win64
# wine toma la pantalla al arrancar: va una desde el principio (DISPLAY_PRUEBA, por omisión Xvfb en :95) para la actualización, que enseña su ventana
export DISPLAY="${DISPLAY_PRUEBA:-:95}"; XPID=""
[ -e "/tmp/.X11-unix/X${DISPLAY#:}" ] || { Xvfb "$DISPLAY" -screen 0 1280x1024x24 >/dev/null 2>&1 & XPID=$!; sleep 2; }
trap 'wineserver -k 2>/dev/null; [ -n "$XPID" ] && kill "$XPID"; rm -rf "$WINEPREFIX"' EXIT
FALLOS=0; ok() { echo "  OK    $1"; }; mal() { echo "  FALLA $1"; FALLOS=$((FALLOS+1)); }
wine wineboot -i >/dev/null 2>&1
DEST='C:\Programs\OpenArsenal'; REAL="$WINEPREFIX/drive_c/Programs/OpenArsenal"
DATOS() { find "$WINEPREFIX/drive_c/users" -path "*Roaming/OpenArsenal/$1" 2>/dev/null | head -1; }
echo "no es un adf" > "$WINEPREFIX/drive_c/malo.adf"
wine "$INST" /S '/ADF=C:\malo.adf' "/D=$DEST" >/dev/null 2>&1; rc=$?
[ $rc = 4 ] && [ -z "$(DATOS original.txt)" ] && ok "una copia que no sirve se rechaza (código 4, sin datos)" || mal "copia mala: código $rc"
if [ -e "$COPIA" ]; then
  [ -d "$COPIA" ] && [ -f "$COPIA/arsenal2.adf" ] && COPIA="$COPIA/arsenal2.adf"
  wine "$INST" /S "/ADF=$(winepath -w "$COPIA" 2>/dev/null | tr -d '\r')" "/D=$DEST" >/dev/null 2>&1; rc=$?
  [ $rc = 0 ] && [ -n "$(DATOS original.txt)" ] && [ -n "$(DATOS datos)" ] && ok "instala e importa la copia" || mal "instalar con la copia (código $rc)"
fi
[ -f "$REAL/OpenArsenal.exe" ] && [ -f "$REAL/desinstalar.exe" ] && ok "instala en silencio (juego y desinstalador)" || mal "instalación"
find "$REAL" -type f | grep -qiE '\.(agf|asf|sbk|pcx|adf|rgb|pak|gam|eng|nam|mmp)$|/originales/' && mal "el instalado trae datos originales" || ok "el instalado no trae datos originales"
wine reg query 'HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\OpenArsenal' >/dev/null 2>&1 && ok "entrada en Aplicaciones (desinstalar)" || mal "registro de desinstalación"
if [ -e "$COPIA" ]; then
  remake_cfg_wine "$WINEPREFIX" perfil=Prueba menu_partida=1 ticks=100 salir=1   # con un perfil sembrado: del menú al selector, la primera ficha y 100 ticks de partida
  salida=$(timeout 280 wine "$REAL/OpenArsenal.exe" --headless 2>&1); rc=$?
  [ $rc = 0 ] && echo "$salida" | grep -q "salida · tick 100 · datos sí" && ! echo "$salida" | grep -q "pide la copia" && ok "el juego abre sin pedir la copia y juega una partida" || mal "abrir y jugar (rc $rc)"
  V="2$("$RAIZ/herramientas/version.sh" | sed 's/^[0-9]*//')"   # 0.2.1 es la 2.2.1 dentro del juego
  echo "$salida" | grep -q "versión ${V}[DH] " && ok "el registro dice la versión con la letra de la copia ($(echo "$salida" | grep -o "versión ${V}[DH]"))" || mal "versión en el registro: $(echo "$salida" | grep -o "versión [^ ]*")"
  # actualizar: el instalador encima, sin decirle dónde está la copia, conserva lo del jugador y el juego abre sin pedirla
  U="$(dirname "$(DATOS original.txt)")/../Godot/app_userdata/OpenArsenal"; mkdir -p "$U/partidas"; echo mia > "$U/partidas/mia.gam"; touch -t 202001010000 "$REAL/OpenArsenal.exe"
  wine "$INST" /S "/D=$DEST" >/dev/null 2>&1; rc=$?
  salida=$(timeout 280 wine "$REAL/OpenArsenal.exe" --headless 2>&1)
  [ $rc = 0 ] && [ "$(cat "$U/partidas/mia.gam")" = mia ] && [ "$(date -r "$REAL/OpenArsenal.exe" +%Y)" != 2020 ] && echo "$salida" | grep -q "salida · tick 100 · datos sí" \
    && ok "actualizar encima: cambia el juego, conserva partidas y datos, y abre sin pedir la copia" || mal "actualizar encima (código $rc)"
  # la actualización desde el menú (/ACTUALIZAR=PID, con ventana): con el juego abierto espera; al cerrarse instala sin preguntar, conserva lo del jugador y lo vuelve a abrir
  LOG="$U/logs/godot.log"; FECHA() { date -r "$REAL/OpenArsenal.exe" +%Y; }; PIDS() { winedbg --command "info proc" 2>/dev/null | tr -d '\r' | awk '/OpenArsenal.exe/ {sub(/^[=> ]+/, ""); print $1}'; }
  ESPERAR() { local n="$1"; shift; for _ in $(seq "$n"); do "$@" && return 0; sleep 1; done; return 1; }
  remake_cfg_wine "$WINEPREFIX" perfil=Prueba; touch -t 202001010000 "$REAL/OpenArsenal.exe"; rm -f "$LOG"
  wine "$REAL/OpenArsenal.exe" --headless >/dev/null 2>&1 & JUEGO=$!
  ESPERAR 120 grep -q "menú principal" "$LOG" 2>/dev/null
  P=$(PIDS | head -1); wine "$INST" "/ACTUALIZAR=$((16#${P:-0}))" >/dev/null 2>&1 & 
  sleep 12; ESPERO=$(FECHA); wine taskkill /F /PID $((16#${P:-0})) >/dev/null 2>&1; wait $JUEGO 2>/dev/null
  CAMBIO() { [ "$(FECHA)" != 2020 ]; }; ABRIO() { [ -n "$(PIDS)" ] && grep -q "versión" "$LOG" 2>/dev/null; }
  rm -f "$LOG"; ESPERAR 90 CAMBIO; ESPERAR 90 ABRIO; rc=$?
  [ -n "$P" ] && [ "$ESPERO" = 2020 ] && CAMBIO && [ $rc = 0 ] && ! grep -q "pide la copia" "$LOG" && [ "$(cat "$U/partidas/mia.gam")" = mia ] \
    && ok "actualizar desde el menú: espera a que el juego se cierre, instala sin preguntar, conserva lo del jugador y lo vuelve a abrir" || mal "actualizar desde el menú (proceso ${P:-?}, con el juego abierto $ESPERO, después $(FECHA), reabrir $rc)"
  for P in $(PIDS); do wine taskkill /F /PID $((16#$P)) >/dev/null 2>&1; done; sleep 2
else
  echo "  SKIP  no hay copia original ($COPIA)"
fi
wine "$REAL/desinstalar.exe" /S /PURGAR _?="$DEST" >/dev/null 2>&1
[ ! -f "$REAL/OpenArsenal.exe" ] && ok "desinstala" || mal "desinstalación"
echo "[probar-instalador-windows] $FALLOS fallas"
[ "$FALLOS" = 0 ]
