#!/bin/bash
# Granja en vivo: instalador para macOS. También es el Actualizar.command que queda en la carpeta del mod.
# Consigue Node.js y la última versión del mod, y le pasa el trabajo a instalar.js, que viene dentro del mod. No necesita permisos de administrador.
# Opciones: --adaptar y --actualizar (las usa el mod), --juego <carpeta>, --idioma es|en, --origen <GranjaEnVivo-Mac.zip>, --sin-ventanas

NODE_VERSION="v22.24.0"
NODE_ARM="3c50870c74752340f1413be9b5005f1b1d71dbbe8e1a890a9425568614a75b5b"
NODE_X64="c31d8e8e0312aa534472f9bbc08745cc00df11ec32038a29a52c34a486478741"
WEB="https://github.com/f4r4on/granja-en-vivo"

t() { if [ "$GRANJA_IDIOMA" = es ]; then printf '%s\n' "$1"; else printf '%s\n' "$2"; fi; }

falla() {
  echo; echo "✖ $1"
  if [ -z "$ADAPTANDO" ] && [ -z "$SIN_VENTANAS" ]; then
    osascript -e 'on run a' -e 'display dialog (item 1 of a) with title (item 2 of a) buttons {"OK"} default button 1 with icon caution' -e 'end run' "$1" "$(t 'Granja en vivo' 'Live farm')" >/dev/null 2>&1
  fi
  exit 1
}

bajar() { curl -fsSL --retry 3 --connect-timeout 30 -A GranjaEnVivo-Instalador -o "$2" "$1" </dev/null; }

# Todo dentro de una función: así, con «curl | bash», no se ejecuta nada si la descarga se corta a medias
principal() {
  export GRANJA_IDIOMA=""; ADAPTANDO=""; ACTUALIZANDO=""; SIN_VENTANAS=""; ORIGEN=""
  local args=("$@") i=0
  while [ $i -lt $# ]; do
    case "${args[$i]}" in
      --adaptar) ADAPTANDO=1 ;;
      --actualizar) ACTUALIZANDO=1 ;;
      --sin-ventanas) SIN_VENTANAS=1 ;;
      --idioma) i=$((i+1)); GRANJA_IDIOMA="${args[$i]}" ;;
      --origen) i=$((i+1)); ORIGEN="${args[$i]}" ;;
    esac
    i=$((i+1))
  done
  if [ "$GRANJA_IDIOMA" != es ] && [ "$GRANJA_IDIOMA" != en ]; then
    if defaults read -g AppleLanguages 2>/dev/null | sed -n 2p | grep -q '"*es'; then GRANJA_IDIOMA=es; else GRANJA_IDIOMA=en; fi
  fi

  local casa="$HOME/Library/Application Support/GranjaEnVivo"
  export GRANJA_RESERVA="$casa/herramientas"
  mkdir -p "$GRANJA_RESERVA" || falla "$(t 'No se puede escribir en' 'Cannot write to') $casa"
  # Lo abre el mod con el juego en marcha: sigue aunque se cierre el juego, y deja un registro
  if [ -n "$ADAPTANDO" ]; then trap '' HUP; exec >"$casa/registro.txt" 2>&1; date; fi

  [ "$(uname)" = Darwin ] || falla "$(t 'Este instalador es para macOS.' 'This installer is for macOS.')"
  local mac; mac="$(sw_vers -productVersion)"
  [ "${mac%%.*}" -ge 12 ] || falla "$(t "Tienes macOS $mac. Hace falta macOS 12 o posterior." "You have macOS $mac. macOS 12 or later is required.")"
  # uname -m miente si el terminal funciona con Rosetta
  local huella
  if [ "$(sysctl -n hw.optional.arm64 2>/dev/null)" = 1 ]; then export GRANJA_ARQ=arm64; huella="$NODE_ARM"; else export GRANJA_ARQ=x64; huella="$NODE_X64"; fi

  export GRANJA_TMP; GRANJA_TMP="$(mktemp -d "${TMPDIR:-/tmp}/granja.XXXXXX")" || falla "mktemp"
  trap 'rm -rf "$GRANJA_TMP"' EXIT

  t '→ Preparando las herramientas…' '→ Getting the tools ready…'
  local n="node-$NODE_VERSION-darwin-$GRANJA_ARQ" f
  f="$GRANJA_RESERVA/$n.tar.gz"
  if ! echo "$huella  $f" | shasum -a 256 -c - >/dev/null 2>&1; then
    bajar "https://nodejs.org/dist/$NODE_VERSION/$n.tar.gz" "$GRANJA_TMP/node.tar.gz" || falla "$(t 'No se ha podido descargar Node.js. Comprueba tu conexión a internet.' 'Could not download Node.js. Check your internet connection.')"
    echo "$huella  $GRANJA_TMP/node.tar.gz" | shasum -a 256 -c - >/dev/null 2>&1 || falla "$(t 'La descarga de Node.js no coincide con la original.' 'The Node.js download does not match the original.')"
    rm -f "$GRANJA_RESERVA"/node-*.tar.gz; mv "$GRANJA_TMP/node.tar.gz" "$f"
  fi
  tar -xzf "$f" -C "$GRANJA_TMP" "$n/bin/node" || falla "tar"

  t '→ Descargando la última versión del mod…' '→ Downloading the latest version of the mod…'
  local zip="$GRANJA_TMP/mod.zip"
  if [ -n "$ORIGEN" ]; then cp "$ORIGEN" "$zip" || falla "$ORIGEN"
  elif ! bajar "$WEB/releases/latest/download/GranjaEnVivo-Mac.zip" "$zip"; then
    if [ -n "$ACTUALIZANDO" ] || [ ! -f "$GRANJA_RESERVA/GranjaEnVivo-Mac.zip" ]; then falla "$(t 'No se ha podido descargar el mod. Comprueba tu conexión a internet.' 'Could not download the mod. Check your internet connection.')"; fi
    t '  Sin conexión: uso la última que se descargó en este Mac.' '  No connection: using the last one downloaded on this Mac.'
    cp "$GRANJA_RESERVA/GranjaEnVivo-Mac.zip" "$zip"
  fi
  unzip -qo "$zip" -d "$GRANJA_TMP/mod" </dev/null && [ -f "$GRANJA_TMP/mod/instalador/mac/instalar.js" ] || falla "$(t 'El mod descargado está incompleto. Vuelve a intentarlo.' 'The downloaded mod is incomplete. Please try again.')"
  cp "$zip" "$GRANJA_RESERVA/GranjaEnVivo-Mac.zip"

  unset NODE_OPTIONS DYLD_LIBRARY_PATH DYLD_INSERT_LIBRARIES
  "$GRANJA_TMP/$n/bin/node" "$GRANJA_TMP/mod/instalador/mac/instalar.js" "$@" </dev/null
}
principal "$@"
