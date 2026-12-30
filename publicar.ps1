# Prepara los tres archivos de una version para GitHub: el instalador, el mod que descarga y la version sin conexion. No llevan graficos ni textos del juego.
param([string]$Juego)
$ErrorActionPreference = 'Stop'
$raiz = $PSScriptRoot; $s = "$raiz\dist\publicar"; $o = "$s\contenido"; $csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$arg = @{}; if ($Juego) { $arg.Juego = $Juego }
& "$raiz\compilar.ps1" @arg
& "$raiz\generador-guia\generar.ps1" @arg   # deja compilado Extraer.dll
if (Test-Path $s) { Remove-Item $s -Recurse -Force }
New-Item -ItemType Directory -Force "$o\dist\GranjaEnVivo", "$o\acceso", "$o\web", "$o\generador-guia", "$o\juego" | Out-Null
foreach ($f in 'GranjaEnVivo.dll', 'GranjaEnVivo.Juego.dll', 'Mi granja.exe', 'icono.png', 'pestana.png', 'manifest.json') { Copy-Item "$raiz\dist\GranjaEnVivo\$f" "$o\dist\GranjaEnVivo" }
Copy-Item "$raiz\acceso\icono.ico" "$o\acceso"; Copy-Item "$raiz\web\*" "$o\web"; Copy-Item "$raiz\juego\*.cs" "$o\juego"
Copy-Item "$raiz\generador-guia\*.js", "$raiz\generador-guia\tpl.html", "$raiz\generador-guia\lista.txt", "$raiz\generador-guia\trabajo\Extraer.dll", "$raiz\generador-guia\trabajo\Extraer.runtimeconfig.json" "$o\generador-guia"
$v = (Get-Content "$raiz\mod\manifest.json" -Raw | ConvertFrom-Json).Version
"[assembly: System.Reflection.AssemblyVersion(`"$v`")] [assembly: System.Reflection.AssemblyFileVersion(`"$v`")]" | Out-File -Encoding utf8 "$s\version.cs"
# Dos programas: el normal descarga siempre lo ultimo; el otro no usa internet. Cada uno, con su descarga, en su carpeta
$con = "$s\con-internet"; $sin = "$s\sin-conexion"; New-Item -ItemType Directory -Force $con, $sin | Out-Null
$cs = Get-ChildItem "$raiz\instalador" -Filter *.cs | ForEach-Object FullName
function Crear-Instalador($exe, $mas) {
  & $csc /nologo /optimize /warn:4 /target:winexe /platform:anycpu "/out:$exe" @mas "/win32icon:$raiz\acceso\icono.ico" "/win32manifest:$raiz\instalador\instalador.manifest" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll $cs "$s\version.cs"
  if ($LASTEXITCODE) { throw 'Fallo al compilar el instalador' }
}
Crear-Instalador "$con\Instalar-Granja-en-vivo.exe" @()
# El mod lleva el instalador dentro: asi el que ya tiene cada uno se renueva solo
Copy-Item "$con\Instalar-Granja-en-vivo.exe" "$o\dist\GranjaEnVivo\Actualizar.exe"
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
# Entrada a entrada para separar las carpetas con /, como pide el formato: PowerShell 5 pone \
function Crear-Zip($carpeta, $zip) {
  $z = [IO.Compression.ZipFile]::Open($zip, 'Create')
  Get-ChildItem $carpeta -Recurse -File | ForEach-Object {
    $nivel = if ($_.Extension -eq '.zip') { 'NoCompression' } else { 'Optimal' }
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $_.FullName, $_.FullName.Substring($carpeta.Length + 1).Replace('\', '/'), $nivel)
  }
  $z.Dispose()
}
Crear-Zip $o "$con\GranjaEnVivo.zip"
Remove-Item $o -Recurse -Force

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
Copy-Item "$con\GranjaEnVivo.zip" "$n\archivos"
Crear-Instalador "$n\Instalar-sin-conexion.exe" @('/define:SIN_CONEXION')
Copy-Item "$raiz\instalador\LEEME-sin-conexion.txt" "$n\LEEME.txt"
Crear-Zip $n "$sin\GranjaEnVivo-sin-conexion.zip"
Remove-Item $n -Recurse -Force; Remove-Item "$s\version.cs"
Get-ChildItem $con, $sin | Select-Object Name, Length
