# Lo hace todo: crea la guia desde tu juego, compila el mod, monta el panel y lo instala.
param([string]$Juego)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\buscar-juego.ps1"; if (-not $Juego) { $Juego = Buscar-Juego }
Write-Host "Juego: $Juego"
if (-not (Get-Command node -ErrorAction SilentlyContinue)) { Write-Host 'Falta Node.js. Instalalo desde https://nodejs.org y vuelve a ejecutar esto.'; exit 1 }
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { Write-Host 'Falta .NET Runtime 6 o posterior. Instalalo desde https://dotnet.microsoft.com/download y vuelve a ejecutar esto.'; exit 1 }
if (-not (Test-Path "$Juego\StardewModdingAPI.dll")) { Write-Host 'Falta SMAPI. Instalalo desde https://smapi.io y vuelve a ejecutar esto.'; exit 1 }
& "$PSScriptRoot\generador-guia\generar.ps1" -Juego $Juego
& "$PSScriptRoot\compilar.ps1" -Juego $Juego
node "$PSScriptRoot\web\crear-panel.js" "$PSScriptRoot\generador-guia\trabajo\index.html"
if ($LASTEXITCODE) { throw 'Fallo al crear el panel' }
& "$PSScriptRoot\instalar.ps1" -Juego $Juego
