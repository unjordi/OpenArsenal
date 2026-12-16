#!/usr/bin/env bash
# Prueba de punta a punta del instalador de Linux x64 en un HOME temporal y CON VENTANA (Xvfb): el caso de uso es que el jugador abre la app SIN argumentos.
#   · instala; el instalado no trae datos originales
#   · sin datos ni copia: la app muestra la pantalla que pide la copia y se queda abierta (sin errores)
#   · copia inexistente o ajena (OPENARSENAL_ORIGINAL): sale con 4 y dice el porqué; no deja datos
#   · primer arranque sin argumentos con la copia: importa y llega al menú principal del juego («[openarsenal] menú principal»), sin errores
#   · segundo arranque sin argumentos y SIN la copia: llega al menú sin pedirla y sin importar
#   · tercer paso: del menú al selector de partidas y a la primera ficha (menu_partida en [pruebas] de remake.cfg): la partida corre 100 ticks con ventana
#   · desinstala con --purgar y no queda nada
# [pruebas] perfil=<jugador> (remake.cfg, herramientas/remake-cfg.sh) siembra el perfil que el jugador real crea en su primer arranque (sin él, la app llega a la pantalla de alta del perfil).
#
#   herramientas/probar-instalador-linux.sh [COPIA_ORIGINAL]      (carpeta o .zip; por omisión $ORIGINAL o ~/.arsenal/)
# DISPLAY_PRUEBA (por omisión :99; si no hay servidor X ahí, levanta Xvfb en :97). Sale con 0 solo si todo pasa; sin copia original sale con 5.
set -u
RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
source "$RAIZ/herramientas/remake-cfg.sh"
INST="$RAIZ/dist/instaladores/OpenArsenal-$("$RAIZ/herramientas/version.sh")-linux-x64.sh"
[ -f "$INST" ] || { echo "[probar-instalador] falta el instalador (herramientas/instalador-linux.sh)" >&2; exit 3; }
COPIA="${1:-${ORIGINAL:-$HOME/.arsenal}}"
H="$(mktemp -d)"; XPID=""
limpiar() { [ -n "$XPID" ] && kill "$XPID" 2>/dev/null; rm -rf "$H" /tmp/openarsenal-prueba-malo; }
trap limpiar EXIT
export HOME="$H"; unset XDG_DATA_HOME XDG_CONFIG_HOME
PANTALLA="${DISPLAY_PRUEBA:-:99}"
if [ ! -e "/tmp/.X11-unix/X${PANTALLA#:}" ]; then PANTALLA=":97"; Xvfb "$PANTALLA" -screen 0 1280x1024x24 >/dev/null 2>&1 & XPID=$!; sleep 2; fi
FALLOS=0; SKIPS=0
ok() { echo "  OK    $1"; }
mal() { echo "  FALLA $1"; FALLOS=$((FALLOS+1)); }
OPT="$H/.local/opt/OpenArsenal"; DATOS="$H/.local/share/OpenArsenal"; B="$H/.local/bin/openarsenal"

# arrancar LOG ESPERA_HASTA «patrón» [VAR=valor…]: lanza la app sin argumentos con ventana, espera el patrón o el fin del proceso (tope en segundos) y la cierra; devuelve su código si salió sola
arrancar() {
  local log="$1" tope="$2" patron="$3"; shift 3
  env -u WAYLAND_DISPLAY -u XDG_SESSION_TYPE DISPLAY="$PANTALLA" "$@" stdbuf -oL -eL "$B" --rendering-driver opengl3 >"$log" 2>&1 &
  local pid=$! t=0 rc=""
  while [ $t -lt "$tope" ]; do
    grep -q "$patron" "$log" 2>/dev/null && break
    kill -0 $pid 2>/dev/null || { wait $pid; rc=$?; break; }
    sleep 1; t=$((t+1))
  done
  kill -0 $pid 2>/dev/null && { sleep 2; kill $pid 2>/dev/null; wait $pid 2>/dev/null; }
  return ${rc:-0}
}
# los avisos de Godot al cerrarlo con SIGTERM («Pages in use exist at exit», «Unreferenced static string», «leaked at exit») no es un error del juego
sin_errores() { ! grep -iE "^ERROR|SCRIPT ERROR|exception" "$1" | grep -qvE "Pages in use exist at exit|Unreferenced static string|leaked at exit|still in use"; }

"$INST" >/dev/null && [ -x "$OPT/OpenArsenal.x86_64" ] && [ -x "$B" ] && [ -f "$H/.local/share/applications/openarsenal.desktop" ] && ok "instala (juego, lanzador y entrada de menú)" || mal "instalación"
find "$OPT" -type f | grep -qiE '\.(agf|asf|sbk|pcx|adf|rgb|pak|gam|eng|nam|mmp|jpg)$|/originales/' && mal "el instalado trae datos originales" || ok "el instalado no trae datos originales"

arrancar /tmp/op-sin.log 25 "sin datos: pide" HOME="$H"
{ grep -q "sin datos: pide la copia original" /tmp/op-sin.log && sin_errores /tmp/op-sin.log; } && ok "sin datos ni copia: muestra la pantalla que pide la copia, sin errores" || mal "pantalla de la copia: $(tail -3 /tmp/op-sin.log)"

arrancar /tmp/op-ruta.log 60 "importando" HOME="$H" OPENARSENAL_ORIGINAL=/tmp/no-existe-openarsenal; rc=$?
{ [ $rc = 4 ] && grep -q "no existe" /tmp/op-ruta.log; } && ok "copia inexistente: sale con 4 y lo dice" || mal "copia inexistente (rc $rc)"
mkdir -p /tmp/openarsenal-prueba-malo; head -c 100000 /dev/urandom > /tmp/openarsenal-prueba-malo/arsenal2.adf
arrancar /tmp/op-malo.log 60 "importando" HOME="$H" OPENARSENAL_ORIGINAL=/tmp/openarsenal-prueba-malo; rc=$?
{ [ $rc = 4 ] && grep -qE "no es el de ARSENAL|dañado|le faltan" /tmp/op-malo.log; } && ok "arsenal2.adf ajeno: se rechaza con su porqué" || mal "adf ajeno (rc $rc)"
[ -d "$DATOS/datos" ] && mal "una copia mala dejó datos importados" || ok "una copia mala no deja datos"

if [ -e "$COPIA" ]; then
  remake_cfg_linux "$H/.local/share" perfil=Prueba
  arrancar /tmp/op-1.log 240 "\[openarsenal\] menú principal" HOME="$H" OPENARSENAL_ORIGINAL="$COPIA"
  { grep -q "importando" /tmp/op-1.log && grep -q "\[openarsenal\] menú principal" /tmp/op-1.log && sin_errores /tmp/op-1.log; } \
    && ok "primer arranque sin argumentos con la copia: importa y llega al menú principal, sin errores" || { mal "primer arranque"; tail -4 /tmp/op-1.log; }
  [ -f "$DATOS/datos/importado.txt" ] && [ -f "$H/.config/OpenArsenal/original.txt" ] && ok "queda la marca del import y la ruta de la copia" || mal "marca del import"
  [ "$(ls "$DATOS/datos/originales/unidades" 2>/dev/null | wc -l)" = 304 ] && [ "$(ls "$DATOS/datos/originales/fuentes" 2>/dev/null | wc -l)" = 14 ] && ok "originales/unidades (304: 19 por 16 rumbos) y fuentes (14) importados" || mal "unidades o fuentes sin importar"
  rm -f "$H/.local/share/godot/app_userdata/OpenArsenal/remake.cfg"   # el jugador real: sin ganchos de prueba
  arrancar /tmp/op-2.log 120 "\[openarsenal\] menú principal" HOME="$H"
  { grep -q "\[openarsenal\] menú principal" /tmp/op-2.log && ! grep -q "importando\|sin datos" /tmp/op-2.log && sin_errores /tmp/op-2.log; } \
    && ok "segundo arranque sin argumentos y sin la copia: llega al menú sin pedirla ni importar" || { mal "segundo arranque"; tail -4 /tmp/op-2.log; }
  # tercer paso: del menú al selector de partidas y a la primera ficha; la partida corre 100 ticks con ventana (el camino de originales/unidades/ y los bancos de sprites)
  remake_cfg_linux "$H/.local/share" menu_partida=1 ticks=100 salir=1
  arrancar /tmp/op-3.log 150 "salida · tick" HOME="$H"; rc=$?
  { [ $rc = 0 ] && grep -q "\[openarsenal\] menú principal" /tmp/op-3.log && grep -q "selector: abre la ficha" /tmp/op-3.log && grep -q "salida · tick 100 · datos sí" /tmp/op-3.log && sin_errores /tmp/op-3.log; } \
    && ok "menú → selector → ficha: la partida corre 100 ticks con ventana (datos sí), sin errores" || { mal "abrir una partida desde el menú (rc $rc)"; grep -v "^\s*$" /tmp/op-3.log | tail -5 | cut -c1-160; }
  # cuarto paso: el cierre del programa (FUN_00408489) graba la configuración: el hook la borra antes de salir del menú
  CFG=$(find "$H" -name arsenal2.cfg -path "*OpenArsenal*" 2>/dev/null | head -1)
  [ -n "$CFG" ] || CFG=$(find "$H" -name arsenal2.cfg 2>/dev/null | head -1)
  remake_cfg_linux "$H/.local/share" menu_salir=1
  arrancar /tmp/op-4.log 120 "salida del programa" HOME="$H"; rc=$?
  { [ $rc = 0 ] && grep -q "salida del programa · configuración grabada" /tmp/op-4.log && [ -s "$CFG" ] && sin_errores /tmp/op-4.log; } \
    && ok "el cierre del programa termina el proceso y graba la configuración (borrada antes por la prueba)" || { mal "cierre del programa (rc $rc, config $CFG)"; tail -4 /tmp/op-4.log; }
else
  echo "  SKIP  no hay copia original ($COPIA): sin primer ni segundo arranque ni partida"; SKIPS=1
fi

"$OPT/desinstalar.sh" --purgar >/dev/null
{ [ ! -e "$OPT" ] && [ ! -e "$B" ] && [ ! -e "$H/.local/share/applications/openarsenal.desktop" ] && [ ! -e "$DATOS" ] && [ ! -e "$H/.config/OpenArsenal" ]; } && ok "desinstala (con --purgar no queda nada)" || mal "desinstalación"
echo "[probar-instalador] $FALLOS fallas, $SKIPS sin ejecutar"
[ "$FALLOS" = 0 ] || exit 1
[ "$SKIPS" = 0 ] || exit 5
