#!/usr/bin/env bash
# Baja Godot .NET y sus plantillas de exportación para el CI de OpenArsenal, con su huella comprobada, y deja $GODOT en el entorno del job.
#   herramientas/godot-para-ci.sh <linux|macos>      ($GODOT_V = la versión; guarda las descargas en ~/godot-descargas)
set -eu
V="${GODOT_V:?}"; D="$HOME/godot-descargas"; U="https://github.com/godotengine/godot/releases/download/$V-stable"; mkdir -p "$D"; cd "$D"
case "$1" in
  linux) Z="Godot_v$V-stable_mono_linux_x86_64.zip"; T="$HOME/.local/share/godot/export_templates/$V.stable.mono"; SUMA="sha512sum";;
  macos) Z="Godot_v$V-stable_mono_macos.universal.zip"; T="$HOME/Library/Application Support/Godot/export_templates/$V.stable.mono"; SUMA="shasum -a 512";;
  *) echo "[godot-ci] linux o macos" >&2; exit 2;;
esac
P="Godot_v$V-stable_mono_export_templates.tpz"
[ -f SHA512-SUMS.txt ] || curl -fsSLO "$U/SHA512-SUMS.txt"
for f in "$Z" "$P"; do
  [ -f "$f" ] || curl -fsSLO --retry 3 "$U/$f"
  grep "  $f\$" SHA512-SUMS.txt | $SUMA -c - || { rm -f "$f"; echo "[godot-ci] $f no coincide con su huella" >&2; exit 1; }
done
S="$(mktemp -d)"; unzip -q "$Z" -d "$S"; unzip -q "$P" -d "$S/p"; mkdir -p "$T"; mv "$S"/p/templates/* "$T/"
if [ "$1" = macos ]; then G="$S/Godot_mono.app/Contents/MacOS/Godot"; else G="$(ls "$S"/*/Godot_v*linux*)"; fi
[ -x "$G" ] || chmod +x "$G"; "$G" --version --headless
echo "GODOT=$G" >>"${GITHUB_ENV:-/dev/null}"
