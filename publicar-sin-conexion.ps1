# Monta la descarga para equipos sin internet a partir de un GranjaEnVivo.zip ya hecho. No necesita el juego.
param([Parameter(Mandatory)][string]$Mod)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\instalador\empaquetar.ps1"
$raiz = $PSScriptRoot; $s = "$raiz\dist\publicar"; $sin = "$s\sin-conexion"
if (Test-Path $sin) { Remove-Item $sin -Recurse -Force }; New-Item -ItemType Directory -Force $sin | Out-Null
# Version sin conexion: su instalador y todo lo que descargaria, sacado de las mismas direcciones que usa el
$n = "$s\contenido"; New-Item -ItemType Directory -Force "$n\archivos", "$raiz\pruebas\salida\descargas" | Out-Null
$motor = Get-Content "$raiz\instalador\Motor.cs" -Raw -Encoding UTF8
$sm = [regex]::Match($motor, 'SmapiFijo = "([^"]+)"').Groups[1].Value
$urls = @([regex]::Match($motor, 'NodeUrl = "([^"]+)"').Groups[1].Value, [regex]::Match($motor, 'NetUrl = "([^"]+)"').Groups[1].Value, "https://github.com/Pathoschild/SMAPI/releases/download/$sm/SMAPI-$sm-installer.zip")
foreach ($u in $urls) {
  $f = "$raiz\pruebas\salida\descargas\" + $u.Substring($u.LastIndexOf('/') + 1)
  if (-not (Test-Path $f)) { & curl.exe -sSfL -o "$f.tmp" $u; if ($LASTEXITCODE) { throw "No se ha podido descargar $u" }; Move-Item "$f.tmp" $f }
  Copy-Item $f "$n\archivos"
}
foreach ($c in @(,@('NodeSha256', 0, 'SHA256')) + @(,@('NetSha512', 1, 'SHA512'))) {
  $f = "$n\archivos\" + $urls[$c[1]].Substring($urls[$c[1]].LastIndexOf('/') + 1)
  if ((Get-FileHash $f -Algorithm $c[2]).Hash -ne [regex]::Match($motor, $c[0] + ' = "([^"]+)"').Groups[1].Value) { throw "$f no coincide con su huella" }
}
Copy-Item $Mod "$n\archivos"
Crear-Instalador "$n\Instalar-sin-conexion.exe" @('/define:SIN_CONEXION')
Copy-Item "$raiz\instalador\LEEME-sin-conexion.txt" "$n\LEEME.txt"
Crear-Zip $n "$sin\GranjaEnVivo-sin-conexion.zip"
Remove-Item $n -Recurse -Force
