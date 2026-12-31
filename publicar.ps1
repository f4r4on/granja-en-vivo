# Prepara los archivos de una version para GitHub: el instalador, el mod que descarga y la version sin conexion. No llevan graficos ni textos del juego.
param([string]$Juego)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\instalador\empaquetar.ps1"
$raiz = $PSScriptRoot; $s = "$raiz\dist\publicar"; $o = "$s\contenido"; $csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$arg = @{}; if ($Juego) { $arg.Juego = $Juego }
& "$raiz\compilar.ps1" @arg
& "$raiz\generador-guia\generar.ps1" @arg   # deja compilado Extraer.dll
if (Test-Path $s) { Remove-Item $s -Recurse -Force }
New-Item -ItemType Directory -Force "$o\dist\GranjaEnVivo", "$o\acceso", "$o\web", "$o\generador-guia", "$o\juego" | Out-Null
foreach ($f in 'GranjaEnVivo.dll', 'GranjaEnVivo.Juego.dll', 'Mi granja.exe', 'icono.png', 'pestana.png', 'manifest.json') { Copy-Item "$raiz\dist\GranjaEnVivo\$f" "$o\dist\GranjaEnVivo" }
Copy-Item "$raiz\acceso\icono.ico", "$raiz\acceso\icono.icns" "$o\acceso"; Copy-Item "$raiz\web\*" "$o\web"; Copy-Item "$raiz\juego\*.cs" "$o\juego"
Copy-Item "$raiz\generador-guia\*.js", "$raiz\generador-guia\tpl.html", "$raiz\generador-guia\lista.txt", "$raiz\generador-guia\trabajo\Extraer.dll", "$raiz\generador-guia\trabajo\Extraer.runtimeconfig.json" "$o\generador-guia"
New-Item -ItemType Directory -Force "$o\generador-guia\idiomas" | Out-Null; Copy-Item "$raiz\generador-guia\idiomas\en" "$o\generador-guia\idiomas" -Recurse   # ya traducido por generar.ps1
# La parte del instalador de macOS que hace el trabajo va con el mod: asi se renueva con el. Con saltos de linea de Unix, o bash no la entiende
New-Item -ItemType Directory -Force "$o\instalador\mac" | Out-Null
foreach ($f in 'Instalar.command', 'mi-granja.sh', 'instalar.js') { [IO.File]::WriteAllText("$o\instalador\mac\$f", [IO.File]::ReadAllText("$raiz\instalador\mac\$f").Replace("`r`n", "`n")) }
# Dos programas: el normal descarga siempre lo ultimo; el otro no usa internet. Cada uno, con su descarga, en su carpeta
$con = "$s\con-internet"; New-Item -ItemType Directory -Force $con | Out-Null
Crear-Instalador "$con\Instalar-Granja-en-vivo.exe" @()
# El mod lleva el instalador dentro: asi el que ya tiene cada uno se renueva solo
Copy-Item "$con\Instalar-Granja-en-vivo.exe" "$o\dist\GranjaEnVivo\Actualizar.exe"
Crear-Zip $o "$con\GranjaEnVivo.zip"
# El de Mac, sin los programas de Windows
Remove-Item "$o\dist\GranjaEnVivo\*.exe"; Crear-Zip $o "$con\GranjaEnVivo-Mac.zip"
Remove-Item $o -Recurse -Force
# El mismo programa con otro nombre: asi se abre directamente para desinstalar
Copy-Item "$con\Instalar-Granja-en-vivo.exe" "$con\Desinstalar-Granja-en-vivo.exe"
node "$raiz\instalador\mac\crear-zip.js" "$con\Instalar-Granja-en-vivo-Mac.zip"; if ($LASTEXITCODE) { throw 'Fallo al crear el instalador de Mac' }
# En GitHub la crea la automatizacion .github/workflows/sin-conexion.yml con este mismo script
& "$raiz\publicar-sin-conexion.ps1" -Mod "$con\GranjaEnVivo.zip"
Get-ChildItem $con, "$s\sin-conexion" | Select-Object Name, Length
