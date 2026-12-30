# Copia el mod ya compilado a la carpeta Mods del juego. Necesita SMAPI instalado.
param([string]$Juego)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\buscar-juego.ps1"; if (-not $Juego) { $Juego = Buscar-Juego }
if (-not (Test-Path "$Juego\Stardew Valley.dll")) { Write-Host "No encuentro el juego en $Juego. Usa: instalar.ps1 -Juego <carpeta>"; exit 1 }
if (-not (Test-Path "$Juego\StardewModdingAPI.dll")) { Write-Host "Falta SMAPI. Instalalo desde https://smapi.io y vuelve a ejecutar esto."; exit 1 }
if (-not (Test-Path "$PSScriptRoot\dist\GranjaEnVivo\GranjaEnVivo.dll")) { Write-Host "Falta compilar: ejecuta compilar.ps1"; exit 1 }
New-Item -ItemType Directory -Force "$Juego\Mods\GranjaEnVivo" | Out-Null
Copy-Item "$PSScriptRoot\dist\GranjaEnVivo\*" "$Juego\Mods\GranjaEnVivo" -Force
Write-Host "Instalado. La primera vez que abras el juego con SMAPI, el mod creara el acceso directo 'Mi granja' en el escritorio."
