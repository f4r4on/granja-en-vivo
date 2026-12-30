#!/bin/bash
# Lo que abre el icono «Mi granja» en macOS: el panel en directo si el juego está abierto, o el último guardado si no.
#   mi-granja.sh <carpeta del mod>                      abre el panel   (--decir después: solo escribe qué abriría)
#   mi-granja.sh --crear <carpeta del mod> <ruta.app>   crea el icono
M="${1%/}"
if [ "$1" = --crear ]; then
  M="${2%/}"; A="$3"; N="$(basename "$A" .app)"
  mkdir -p "$A/Contents/MacOS" "$A/Contents/Resources" || exit 1
  printf '%s' "$M" > "$A/Contents/Resources/carpeta.txt"
  cp "$M/icono.icns" "$A/Contents/Resources/icono.icns"
  cat > "$A/Contents/Info.plist" <<P
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
<key>CFBundleName</key><string>$N</string>
<key>CFBundleIdentifier</key><string>io.github.f4r4on.granja-en-vivo</string>
<key>CFBundleExecutable</key><string>abrir</string>
<key>CFBundleIconFile</key><string>icono</string>
<key>CFBundlePackageType</key><string>APPL</string>
<key>CFBundleShortVersionString</key><string>1.0</string>
<key>LSUIElement</key><true/>
<key>LSArchitecturePriority</key><array><string>arm64</string><string>x86_64</string></array>
</dict></plist>
P
  cat > "$A/Contents/MacOS/abrir" <<'P'
#!/bin/bash
M="$(cat "$(dirname "$0")/../Resources/carpeta.txt")"
[ -f "$M/mi-granja.sh" ] && exec /bin/bash "$M/mi-granja.sh" "$M"
osascript -e 'display alert "Granja en vivo" message "No encuentro el mod / Mod not found"'
P
  chmod +x "$A/Contents/MacOS/abrir"; exit $?
fi

P="$(sed -n 's/.*"Puerto"[^0-9]*\([0-9][0-9]*\).*/\1/p' "$M/config.json" 2>/dev/null | head -1)"; P="${P:-8732}"
if [ "$(curl -s -m 3 --noproxy '*' "http://localhost:$P/estado" | head -c 8)" = '{"listo"' ]; then D="http://localhost:$P/"
else
  # El mod deja su idioma en idioma.txt; hasta que se abre el juego por primera vez, vale el del Mac
  L="$(cat "$M/idioma.txt" 2>/dev/null)"
  if [ -z "$L" ]; then if defaults read -g AppleLanguages 2>/dev/null | sed -n 2p | grep -q '"*es'; then L=es; else L=en; fi; fi
  D="$M/panel.html"; [ "$L" = en ] && [ -f "$M/panel-en.html" ] && D="$M/panel-en.html"
fi
if [ "$2" = --decir ]; then printf '%s\n' "$D"; else open "$D"; fi
