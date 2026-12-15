#!/usr/bin/env bash
# La versión de OpenArsenal, 0.ÉPICA.BUILD: la del repo, las descargas y los instaladores. Dentro del juego la misma sale como la siguiente del original,
# v2.ÉPICA.BUILD con la letra D o H de la copia del jugador (0.2.1 → v2.2.1D: godot/VersionJuego.cs).
#   herramientas/version.sh              la imprime (0.2.1)
#   herramientas/version.sh siguiente    sube el build (0.2.1 → 0.2.2)
#   herramientas/version.sh 0.3.0        la fija
#   herramientas/version.sh de CARPETA   la imprime y sale con error si el exporte de esa carpeta (su version.txt) es de otra
# Vive en config/version de godot/project.godot; el código de Android (version/code de export_presets.cfg, que solo puede subir) sale de ella: 0.2.1 → 201.
set -eu
RAIZ="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
P="$RAIZ/godot/project.godot"; X="$RAIZ/godot/export_presets.cfg"
V="$(sed -n 's/^config\/version="\([0-9.]*\)"$/\1/p' "$P")"
[ -n "$V" ] || { echo "[version] falta config/version en $P" >&2; exit 1; }
[ $# -gt 0 ] || { echo "$V"; exit 0; }
if [ "$1" = de ]; then
  E="$(cat "$2/version.txt" 2>/dev/null || true)"
  [ "${E%% *}" = "$V" ] || { echo "[version] el exporte de $2 es «${E:-sin version.txt}» y el repo va en $V: vuelve a exportar" >&2; exit 3; }
  echo "$V"; exit 0
fi
N="$1"; [ "$N" = siguiente ] && N="${V%.*}.$((${V##*.}+1))"
[[ "$N" =~ ^0\.[0-9]{1,2}\.[0-9]{1,2}$ ]] || { echo "[version] «${N}» no es 0.ÉPICA.BUILD" >&2; exit 2; }
codigo() { local a b c; IFS=. read -r a b c <<<"$1"; echo $((a*10000+b*100+c)); }
[ "$(codigo "$N")" -gt "$(codigo "$V")" ] || { echo "[version] $N no es mayor que $V" >&2; exit 2; }
sed -i.antes "s/^config\/version=.*/config\/version=\"$N\"/" "$P"; sed -i.antes "s/^version\/code=.*/version\/code=$(codigo "$N")/" "$X"; rm -f "$P.antes" "$X.antes"
echo "$N"
