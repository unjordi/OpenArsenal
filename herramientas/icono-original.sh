#!/usr/bin/env bash
# Los tamaños del ícono del juego desde su SVG (recursos/V2/graficos/icono/arsenal2.svg: el kamikaze del exe original, APPICON de
# arsenal2_game.exe, vectorizado fiel píxel por píxel con pixel-a-svg.py --suavizado 0):
#   dist/plantillas/arsenal2.ico (16, 24, 32, 48, 64, 128, 256; preset de Windows) · dist/plantillas/arsenal2.png (1024; preset de macOS)
#
#   herramientas/icono-original.sh [--forzar]
#
# Requiere ImageMagick (magick). El SVG del original no está en el repo público: ahí, o con ICONO_PROPIO=1, sale el de OpenArsenal (instalador/openarsenal.svg).
set -euo pipefail
RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
SVG="$RAIZ/recursos/V2/graficos/icono/arsenal2.svg"
SAL="$RAIZ/dist/plantillas"
[ -f "$SVG" ] && [ -z "${ICONO_PROPIO:-}" ] || SVG="$RAIZ/herramientas/instalador/openarsenal.svg"   # sin el del original (o con ICONO_PROPIO=1), el de OpenArsenal
command -v magick >/dev/null || { echo "[icono-original] falta ImageMagick (magick)" >&2; exit 3; }
if [ "${1:-}" != --forzar ] && [ "$SAL/arsenal2.ico" -nt "$SVG" ] && [ "$SAL/arsenal2.png" -nt "$SVG" ]; then
  echo "[icono-original] al día: $SAL/arsenal2.{ico,png}"; exit 0
fi
mkdir -p "$SAL"
magick -background none -density 3200 "$SVG" -resize 1024x1024 PNG32:"$SAL/arsenal2.png"
magick "$SAL/arsenal2.png" -define icon:auto-resize=256,128,64,48,32,24,16 "$SAL/arsenal2.ico"
echo "[icono-original] $SAL/arsenal2.ico · $SAL/arsenal2.png (desde $SVG)"
