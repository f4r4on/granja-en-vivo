#!/bin/bash
# Granja en vivo: desinstalador para macOS. Quita el mod y, si se pide, SMAPI. Nunca toca partidas, copias de seguridad ni otros mods.
# Opciones: --juego <carpeta o aplicación>, --con-smapi, --idioma es|en, --sin-ventanas

t() { if [ "$IDIOMA" = es ]; then printf '%s\n' "$1"; else printf '%s\n' "$2"; fi; }
# Devuelve el botón pulsado; nada si se cancela. El último es el que se elige con Intro
preguntar() {
  osascript -e 'on run a' -e 'tell me to activate' -e 'display dialog (item 1 of a) with title (item 2 of a) buttons (items 3 thru -1 of a) default button (count of items 3 thru -1 of a)' -e 'return button returned of result' -e 'end run' "$1" "$(t 'Granja en vivo' 'Live farm')" "${@:2}" 2>/dev/null
}
fin() { echo; echo "$1"; [ -n "$SIN_VENTANAS" ] || preguntar "$1" OK >/dev/null; exit "$2"; }
juego_en() { local d; for d in "$1" "$1/Contents/MacOS" "$1/Stardew Valley.app/Contents/MacOS"; do if [ -f "$d/Stardew Valley.dll" ]; then (cd "$d" && pwd); return; fi; done; return 1; }
id_de() { sed -n 's/.*"[Uu]nique[Ii][Dd]"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' "$1" 2>/dev/null | head -1; }
# rm no entra en los enlaces: quita el enlace y deja lo que hay detrás
borrar() { [ -e "$1" ] || [ -L "$1" ] || return 0; if rm -rf "$1" 2>/dev/null && [ ! -e "$1" ]; then echo "  - $1"; else QUEDA="$QUEDA
$1"; fi; }

principal() {
  IDIOMA=""; SIN_VENTANAS=""; SMAPI=""; QUEDA=""; local juego="" i=0 args=("$@")
  while [ $i -lt $# ]; do
    case "${args[$i]}" in
      --sin-ventanas) SIN_VENTANAS=1 ;;
      --con-smapi) SMAPI=1 ;;
      --idioma) i=$((i+1)); IDIOMA="${args[$i]}" ;;
      --juego) i=$((i+1)); juego="${args[$i]}" ;;
    esac
    i=$((i+1))
  done
  if [ "$IDIOMA" != es ] && [ "$IDIOMA" != en ]; then
    if defaults read -g AppleLanguages 2>/dev/null | sed -n 2p | grep -q '"*es'; then IDIOMA=es; else IDIOMA=en; fi
  fi

  # Dónde está el juego: lo que se diga, Steam (en cualquier disco) o GOG
  local M="" c s="$HOME/Library/Application Support/Steam"
  if [ -n "$juego" ]; then M="$(juego_en "$juego")"
  else
    while IFS= read -r c; do
      [ -n "$c" ] && M="$(juego_en "$c")" && break
    done <<L
$s/steamapps/common/Stardew Valley
$(sed -n 's/.*"path"[[:space:]]*"\([^"]*\)".*/\1/p' "$s/steamapps/libraryfolders.vdf" 2>/dev/null | sed 's#$#/steamapps/common/Stardew Valley#')
/Applications/Stardew Valley.app
$HOME/Applications/Stardew Valley.app
/Applications/GOG Games/Stardew Valley.app
$HOME/GOG Games/Stardew Valley.app
L
  fi
  if [ -z "$M" ] && [ -z "$SIN_VENTANAS" ]; then
    c="$(osascript -e 'on run a' -e 'tell me to activate' -e 'POSIX path of (choose folder with prompt (item 1 of a) with showing package contents)' -e 'end run' "$(t 'No encuentro Stardew Valley. Elige su carpeta o su aplicación.' 'Stardew Valley was not found. Choose its folder or its app.')" 2>/dev/null)" || exit 0
    M="$(juego_en "$c")"
  fi
  [ -n "$M" ] || fin "$(t 'No encuentro Stardew Valley.' 'Stardew Valley was not found.')" 1

  # Los mods, por su identificador
  local mods="$M/Mods" m d id nuestros=() suyos=() otros=()
  while IFS= read -r m; do
    [ -n "$m" ] || continue; d="$(dirname "$m")"; id="$(id_de "$m")"
    case "$id" in f4r4on.GranjaEnVivo) nuestros+=("$d") ;; SMAPI.ConsoleCommands|SMAPI.SaveBackup|SMAPI.ErrorHandler) suyos+=("$d") ;; ?*) otros+=("$(basename "$d")") ;; esac
  done <<L
$(find "$mods" -maxdepth 4 -name manifest.json 2>/dev/null)
L

  if [ -z "$SIN_VENTANAS" ]; then
    local si no solo todo r aviso=""
    no="$(t Cancelar Cancel)"; solo="$(t 'Solo el mod' 'Only the mod')"; todo="$(t 'El mod y SMAPI' 'The mod and SMAPI')"
    if [ ${#otros[@]} -gt 0 ]; then aviso="

$(t 'Tienes otros mods. No se borran, pero sin SMAPI dejarán de funcionar.' 'You have other mods. They are not deleted, but will stop working without SMAPI.')"; fi
    r="$(preguntar "$(t '¿Qué quieres quitar?

SMAPI es el programa que carga los mods. Tus partidas no se tocan.' 'What do you want to remove?

SMAPI is the program that loads mods. Your saves are not touched.')$aviso" "$no" "$todo" "$solo")"
    case "$r" in "$todo") SMAPI=1 ;; "$solo") ;; *) exit 0 ;; esac
    while pgrep -f 'MacOS/(StardewModdingAPI|Stardew Valley)' >/dev/null; do
      si="$(t Continuar Continue)"; [ "$(preguntar "$(t 'Stardew Valley está abierto. Guarda, ciérralo y pulsa Continuar.' 'Stardew Valley is open. Save, close it and click Continue.')" "$no" "$si")" = "$si" ] || exit 0
    done
  fi

  echo "$M"
  for d in ${nuestros[@]+"${nuestros[@]}"} "$mods/GranjaEnVivo" "$HOME/Library/Application Support/GranjaEnVivo"; do borrar "$d"; done
  for d in "$HOME/Desktop/Mi granja.app" "$HOME/Desktop/My farm.app"; do if grep -q granja-en-vivo "$d/Contents/Info.plist" 2>/dev/null; then borrar "$d"; fi; done
  if [ -n "$SMAPI" ]; then
    # SMAPI sustituye el programa que abre el juego y guarda el original al lado: primero, devolverlo
    if [ -f "$M/StardewValley-original" ]; then
      if grep -q SMAPI "$M/StardewValley" 2>/dev/null || [ ! -e "$M/StardewValley" ]; then mv -f "$M/StardewValley-original" "$M/StardewValley" && chmod +x "$M/StardewValley"; else borrar "$M/StardewValley-original"; fi
    fi
    for c in StardewModdingAPI StardewModdingAPI.dll StardewModdingAPI.exe StardewModdingAPI.runtimeconfig.json StardewModdingAPI.deps.json StardewModdingAPI.xml StardewModdingAPI.pdb StardewModdingAPI.metadata.json StardewModdingAPI-x64.exe steam_appid.txt smapi-internal; do borrar "$M/$c"; done
    for d in ${suyos[@]+"${suyos[@]}"} "$HOME/.config/StardewValley/.smapi" "$HOME/.config/StardewValley/ErrorLogs/SMAPI-latest.txt" "$HOME/.config/StardewValley/ErrorLogs/SMAPI-crash.txt"; do borrar "$d"; done
    rm -f "$mods/.DS_Store"; rmdir "$mods" 2>/dev/null
    if grep -q SMAPI "$M/StardewValley" 2>/dev/null; then fin "$(t 'SMAPI está quitado, pero no encuentro el programa original del juego. En Steam: Propiedades → Archivos instalados → Verificar integridad. En GOG: reparar.' 'SMAPI is removed, but the original game program was not found. On Steam: Properties → Installed Files → Verify integrity. On GOG: repair.')" 1; fi
  fi

  local fin_t; if [ -n "$SMAPI" ]; then fin_t="$(t 'El mod y SMAPI ya no están. Tus partidas siguen igual.' 'The mod and SMAPI are gone. Your saves are unchanged.')"; else fin_t="$(t 'El mod ya no está. Tus partidas siguen igual.' 'The mod is gone. Your saves are unchanged.')"; fi
  if [ -n "$SMAPI" ] && [ -d "$M/save-backups" ]; then fin_t="$fin_t

$(t 'He dejado las copias de seguridad que hizo SMAPI en:' 'I left the backups made by SMAPI in:') $M/save-backups"; fi
  if [ -n "$QUEDA" ]; then fin "$(t 'No se ha podido borrar, bórralo a mano:' 'Could not be deleted, delete it by hand:')$QUEDA" 1; fi
  fin "✔ $fin_t" 0
}
principal "$@"
