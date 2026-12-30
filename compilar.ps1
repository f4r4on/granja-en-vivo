# Compila el mod con el compilador que ya trae Windows (no hace falta el SDK de .NET).
param([string]$Juego)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\buscar-juego.ps1"; if (-not $Juego) { $Juego = Buscar-Juego }
$raiz = $PSScriptRoot; $csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$tmp = "$raiz\pruebas\salida"; $dist = "$raiz\dist\GranjaEnVivo"
New-Item -ItemType Directory -Force $tmp, $dist | Out-Null
$refs = Get-ChildItem $Juego -Filter *.dll | Where-Object {
  $_.Name -match '^(System\.|Microsoft\.Win32|netstandard|MonoGame\.Framework|Stardew Valley|StardewValley\.GameData|xTile|Lidgren)' -and $_.Name -notmatch 'Native|VisualBasic'
} | ForEach-Object { "/r:`"$($_.FullName)`"" }
$smapi = "$Juego\StardewModdingAPI.dll"
if (-not (Test-Path $smapi)) {
  $smapi = "$tmp\StardewModdingAPI.dll"
  & $csc /nologo /nostdlib /noconfig /target:library "/out:$smapi" @refs "$raiz\pruebas\stub\Smapi.cs"
  if ($LASTEXITCODE) { throw 'Fallo al compilar las firmas de SMAPI' }
}
# Lo que depende del juego va en un archivo aparte. El mod se compila sin referencias al juego a proposito: ver mod\Juego.cs
$cs = Get-ChildItem "$raiz\juego" -Filter *.cs | ForEach-Object { $_.FullName }
& $csc /nologo /nostdlib /noconfig /optimize /target:library /warn:3 /nowarn:1701,1702 "/out:$dist\GranjaEnVivo.Juego.dll" @refs "/r:$smapi" $cs
if ($LASTEXITCODE) { throw 'Fallo al compilar la parte del juego' }
$sistema = $refs | Where-Object { $_ -match '\\(System\.|Microsoft\.Win32|netstandard)[^\\]*$' }
$cs = Get-ChildItem "$raiz\mod" -Filter *.cs | ForEach-Object { $_.FullName }
& $csc /nologo /nostdlib /noconfig /optimize /target:library /warn:3 /nowarn:1701,1702 "/out:$dist\GranjaEnVivo.dll" @sistema "/r:$smapi" $cs
if ($LASTEXITCODE) { throw 'Fallo al compilar el mod' }
# Lanzador del acceso directo: usa el .NET Framework que ya trae Windows
& $csc /nologo /optimize /target:winexe "/out:$dist\Mi granja.exe" "/win32icon:$raiz\acceso\icono.ico" /r:System.Windows.Forms.dll "$raiz\acceso\Abrir.cs"
if ($LASTEXITCODE) { throw 'Fallo al compilar el lanzador' }
Copy-Item "$raiz\acceso\icono.png", "$raiz\acceso\pestana.png" $dist -Force
Copy-Item "$raiz\mod\manifest.json" $dist -Force
Write-Host "Mod compilado en $dist"
