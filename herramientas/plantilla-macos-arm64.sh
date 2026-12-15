#!/usr/bin/env bash
# Arma la plantilla de exportación de macOS solo Apple Silicon (dist/plantillas/macos-arm64.zip) desde la oficial de Godot, que solo trae binarios
# universales: lipo -thin arm64 y los nombres godot_macos_{debug,release}.arm64 que busca el exportador con binary_format/architecture="arm64"
# (Godot 4.7: https://github.com/godotengine/godot/issues/121170; desde 4.8 el exportador lo hace solo y este paso sobra).
#
#   herramientas/plantilla-macos-arm64.sh [--forzar]
#
# Lee macos.zip de las plantillas de la versión de godot-mono ($GODOT): ~/Library/Application Support/Godot/export_templates/<v> en macOS,
# ~/.local/share/godot/export_templates/<v> en Linux. Usa lipo (macOS) o llvm-lipo (Linux). Sin --forzar no rehace una plantilla de la misma versión.
set -euo pipefail
RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
GODOT=${GODOT:-godot-mono}
VERSION="$("$GODOT" --version | sed -E 's/^([0-9]+\.[0-9]+(\.[0-9]+)?\.stable\.mono).*/\1/')"
if [ "$(uname)" = Darwin ]; then ORIGEN="$HOME/Library/Application Support/Godot/export_templates/$VERSION/macos.zip"
else ORIGEN="$HOME/.local/share/godot/export_templates/$VERSION/macos.zip"; fi
[ -f "$ORIGEN" ] || { echo "[plantilla-macos-arm64] falta $ORIGEN (plantillas de exportación de Godot $VERSION)" >&2; exit 3; }
LIPO="$(command -v lipo || command -v llvm-lipo || true)"
[ -n "$LIPO" ] || { echo "[plantilla-macos-arm64] falta lipo (macOS) o llvm-lipo (Linux)" >&2; exit 3; }
SALIDA="$RAIZ/dist/plantillas/macos-arm64.zip"
MARCA="$RAIZ/dist/plantillas/macos-arm64.version"
if [ "${1:-}" != --forzar ] && [ -f "$SALIDA" ] && [ "$(cat "$MARCA" 2>/dev/null)" = "$VERSION" ]; then
  echo "[plantilla-macos-arm64] ya existe para $VERSION: $SALIDA"; exit 0
fi
tmp="$(mktemp -d)"; trap 'rm -rf "$tmp"' EXIT
( cd "$tmp" && unzip -q "$ORIGEN" )
bin="$tmp/macos_template.app/Contents/MacOS"
for m in debug release; do
  "$LIPO" "$bin/godot_macos_$m.universal" -thin arm64 -output "$bin/godot_macos_$m.arm64"
  rm "$bin/godot_macos_$m.universal"
done
mkdir -p "$(dirname "$SALIDA")"; rm -f "$SALIDA"
( cd "$tmp" && zip -qry "$SALIDA" macos_template.app )
echo "$VERSION" > "$MARCA"
echo "[plantilla-macos-arm64] $SALIDA ($VERSION, $(du -h "$SALIDA" | cut -f1))"
