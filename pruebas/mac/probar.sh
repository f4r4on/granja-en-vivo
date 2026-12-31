#!/bin/bash
# Prueba el instalador y las partes del mod propias de macOS. Uso, en un Mac: probar.sh <GranjaEnVivo-Mac.zip> <Instalar-Granja-en-vivo-Mac.zip>
A="$(cd "$(dirname "$0")" && pwd)"; ZIP="$1"; F="$(mktemp -d)"; M="$F/Stardew Valley.app/Contents/MacOS"; G="$M/Mods/GranjaEnVivo"; MAL=0; FOTOS="${FOTOS:-$F}"
ver() { if eval "$2" >/dev/null 2>&1; then echo "OK    $1"; else echo "FALLA $1"; MAL=1; fi; }
sw_vers; uname -m
bash "$A/juego-falso.sh" "$F" || exit 1
ditto -xk "$2" "$F/bajado"; I="$F/bajado/Instalar Granja en vivo.command"
ver "el instalador se puede ejecutar" '[ -x "$I" ]'
echo "--- instalación"; time "$I" --sin-ventanas --idioma es --juego "$F/Stardew Valley.app" --origen "$ZIP"; R=$?
ver "termina bien" '[ $R = 0 ]'
ver "SMAPI instalado" '[ -f "$M/StardewModdingAPI.dll" ] && grep -q SMAPI "$M/StardewValley" && [ -x "$M/StardewValley" ]'
ver "conserva el original" 'grep -q original "$M/StardewValley-original"'
ver "mod completo" '[ -f "$G/GranjaEnVivo.dll" ] && [ -f "$G/panel.html" ] && [ -f "$G/panel-en.html" ] && [ -x "$G/Actualizar.command" ] && [ "$(cat "$G/version.txt")" = 1.6.15 ]'
ver "sin programas de Windows" '! ls "$G"/*.exe'
ver "sin temporales" '! ls -d "${TMPDIR:-/tmp}"/granja.*'
ver "nada en cuarentena" '! xattr -r "$F/Stardew Valley.app" | grep quarantine'
echo "--- otra vez, con las herramientas guardadas y como «curl | bash»"
cat "$I" | bash -s -- --sin-ventanas --idioma en --juego "$F" --origen "$ZIP" | tee "$F/dos.txt"
ver "segunda vez sin repetir SMAPI" 'grep -q "is installed" "$F/dos.txt" && ! grep -q "SMAPI" "$F/dos.txt"'
echo "--- extractor"
H="$HOME/Library/Application Support/GranjaEnVivo/herramientas"; mkdir -p "$F/net" "$F/e/json" "$F/e/tex" "$F/z"; tar -xzf "$H"/dotnet-runtime-*.tar.gz -C "$F/net"; unzip -qo "$ZIP" -d "$F/z"
cp "$F/z/generador-guia/Extraer.dll" "$F/z/generador-guia/Extraer.runtimeconfig.json" "$M/MonoGame.Framework.dll" "$M/StardewValley.GameData.dll" "$F/e/"
"$F/net/dotnet" "$F/e/Extraer.dll" "$F/Stardew Valley.app/Contents/Resources/Content" "$F/e" "$F/z/generador-guia/lista.txt" | grep Achiev
cat "$F/e/json/Data__Achievements.json"; echo
ver "lee los datos del juego" 'grep -q "Prueba ñ" "$F/e/json/Data__Achievements.json"'
echo "--- icono"
ver "sin juego, abre el guardado" '[ "$(bash "$G/mi-granja.sh" "$G" --decir)" = "$G/panel-en.html" ]'
echo es > "$G/idioma.txt"; ver "en español" '[ "$(bash "$G/mi-granja.sh" "$G" --decir)" = "$G/panel.html" ]'
echo "--- mod"; mkdir "$F/Escritorio"; cd "$A/banco" && MOD="$G" NET="$(dirname "$(find "$F/net" -name System.Private.CoreLib.dll)")" dotnet build -v q --nologo -o "$F/banco" && cp "$M/StardewModdingAPI.dll" "$F/banco/"
rm -f "$G/version.txt.no"; dotnet "$F/banco/Banco.dll" "$G" "$F/Escritorio" > "$F/banco.txt" 2>&1 & B=$!
for k in $(seq 40); do grep -q SERVIDOR "$F/banco.txt" && break; sleep .5; done
lsof -nP -iTCP:8732 -sTCP:LISTEN
ver "solo escucha en este Mac" 'lsof -nP -iTCP:8732 -sTCP:LISTEN | grep -q LISTEN && ! lsof -nP -iTCP:8732 -sTCP:LISTEN | grep -q "\*:8732"'
ver "panel por localhost" 'curl -s http://localhost:8732/ | grep -qi "<html\|<!doctype"'
ver "con el juego, abre el directo" '[ "$(bash "$G/mi-granja.sh" "$G" --decir)" = "http://localhost:8732/" ]'
P="$F/Escritorio/Mi granja.app"
ver "icono creado" '[ -x "$P/Contents/MacOS/abrir" ] && plutil -lint "$P/Contents/Info.plist"'
ver "dibujo válido" 'sips -g pixelWidth "$P/Contents/Resources/icono.icns" | grep -q 512'
open -W "$P"; R=$?; sleep 4; ver "la aplicación se abre" '[ $R = 0 ]'; screencapture -x "$FOTOS/navegador.png"
wait $B; R=$?; cat "$F/banco.txt"; ver "banco del mod" '[ $R = 0 ]'
for k in $(seq 90); do pgrep -f "Actualizar.command --adaptar" >/dev/null || break; sleep 1; done
echo "--- actualización lanzada por el mod"; cat "$HOME/Library/Application Support/GranjaEnVivo/registro.txt"
if [ -n "$PUBLICADO" ]; then ver "se actualiza desde GitHub" 'grep -q "✔" "$HOME/Library/Application Support/GranjaEnVivo/registro.txt"'; fi
echo "--- ventanas"
"$I" --idioma es --origen "$ZIP" > "$F/v1.txt" 2>&1 & sleep 20; screencapture -x "$FOTOS/tienda.png"; pgrep -fl osascript; ver "pregunta la tienda" 'pgrep -f "osascript.*tienda"'; pkill osascript; wait %% 2>/dev/null
"$I" --idioma es --origen "$ZIP" --juego "$F" > "$F/v2.txt" 2>&1 & V=$!; for k in $(seq 60); do pgrep -f "osascript.*instalado" >/dev/null && break; sleep 1; done; sleep 2; screencapture -x "$FOTOS/final.png"; ver "avisa al terminar" 'pgrep -f "osascript.*instalado"'; pkill osascript; wait $V; tail -5 "$F/v2.txt"
echo "--- desinstalador"; Q="$F/bajado/Desinstalar Granja en vivo.command"
mkdir -p "$M/Mods/Otro" "$M/save-backups"; echo '{"UniqueID": "alguien.Otro"}' > "$M/Mods/Otro/manifest.json"; touch "$M/save-backups/copia.zip"
"$Q" --sin-ventanas --idioma es --juego "$F/Stardew Valley.app"
ver "quita el mod y deja SMAPI" '[ -x "$Q" ] && [ ! -e "$G" ] && [ ! -e "$HOME/Library/Application Support/GranjaEnVivo" ] && [ -f "$M/StardewModdingAPI.dll" ]'
"$Q" --sin-ventanas --con-smapi --idioma en --juego "$F"
ver "quita SMAPI y devuelve el original" '[ ! -e "$M/StardewModdingAPI.dll" ] && [ ! -e "$M/smapi-internal" ] && grep -q original "$M/StardewValley" && [ -x "$M/StardewValley" ] && [ ! -e "$M/StardewValley-original" ]'
ver "deja otros mods y las copias" '[ -f "$M/Mods/Otro/manifest.json" ] && [ -f "$M/save-backups/copia.zip" ] && [ ! -e "$M/Mods/SaveBackup" ]'
[ $MAL = 0 ] && echo "TODO BIEN" || echo "HAY FALLOS"; exit $MAL
