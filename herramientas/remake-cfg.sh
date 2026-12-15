#!/usr/bin/env bash
# Escribe la sección [pruebas] de remake.cfg (los ganchos de prueba del juego: godot/Pruebas/BanderasPruebas.cs, que documenta cada clave).
# Se usa con `source`; cada función sobrescribe el remake.cfg de esa carpeta de usuario y recibe pares clave=valor:
#   remake_cfg_linux  <XDG_DATA_HOME> clave=valor…     → <XDG_DATA_HOME>/godot/app_userdata/OpenArsenal/remake.cfg   (Linux y Android-x86; HOME/.local/share por omisión)
#   remake_cfg_macos  <HOME> clave=valor…              → <HOME>/Library/Application Support/Godot/app_userdata/OpenArsenal/remake.cfg
#   remake_cfg_wine   <WINEPREFIX> clave=valor…        → <WINEPREFIX>/drive_c/users/<usuario>/AppData/Roaming/Godot/app_userdata/OpenArsenal/remake.cfg
#   remake_cfg_archivo <archivo> clave=valor…          → ese archivo
# Un valor se escribe entre comillas con «\» y «"» escapados; sin pares deja la sección vacía (ningún gancho).
remake_cfg_archivo() {
  local f="$1" kv v; shift
  mkdir -p "$(dirname "$f")"
  { echo "[pruebas]"; echo
    for kv in "$@"; do
      v="${kv#*=}"; v="${v//\\/\\\\}"; v="${v//\"/\\\"}"
      printf '%s="%s"\n' "${kv%%=*}" "$v"
    done; } > "$f"
}
remake_cfg_linux() { local d="$1"; shift; remake_cfg_archivo "$d/godot/app_userdata/OpenArsenal/remake.cfg" "$@"; }
remake_cfg_macos() { local h="$1"; shift; remake_cfg_archivo "$h/Library/Application Support/Godot/app_userdata/OpenArsenal/remake.cfg" "$@"; }
remake_cfg_wine() {
  local p="$1" u; shift
  u="$(ls "$p/drive_c/users" 2>/dev/null | grep -vE '^(Public|All Users|Default)' | head -1)"; u="${u:-$USER}"
  remake_cfg_archivo "$p/drive_c/users/$u/AppData/Roaming/Godot/app_userdata/OpenArsenal/remake.cfg" "$@"
}
