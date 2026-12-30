# Prueba el mod con una copia de una partida, sin ventana y con un SMAPI simulado (se compila aparte para no tocar dist).
# -Anotar <carpeta del mod>: en lugar de probar, anota esa partida como su ultimo guardado.
param([string]$Partida = "antojo", [string]$Juego, [string]$Anotar)
. "$PSScriptRoot\..\buscar-juego.ps1"; if (-not $Juego) { $Juego = Buscar-Juego }
$raiz = Split-Path $PSScriptRoot; $s = "$PSScriptRoot\salida"; $p = "$s\prueba"; $csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory -Force $p | Out-Null
$refs = Get-ChildItem $Juego -Filter *.dll | Where-Object { $_.Name -match '^(System\.|Microsoft\.Win32|netstandard|MonoGame\.Framework|Stardew Valley|StardewValley\.GameData|xTile|Lidgren)' -and $_.Name -notmatch 'Native|VisualBasic' } | ForEach-Object { "/r:`"$($_.FullName)`"" }
& $csc /nologo /nostdlib /noconfig /target:library "/out:$s\StardewModdingAPI.dll" @refs "$PSScriptRoot\stub\Smapi.cs"
if ($LASTEXITCODE) { exit 1 }
$cs = Get-ChildItem "$raiz\juego" -Filter *.cs | ForEach-Object { $_.FullName }
& $csc /nologo /nostdlib /noconfig /target:library /nowarn:1701,1702 "/out:$p\GranjaEnVivo.Juego.dll" @refs "/r:$s\StardewModdingAPI.dll" $cs
if ($LASTEXITCODE) { exit 1 }
$cs = Get-ChildItem "$raiz\mod" -Filter *.cs | ForEach-Object { $_.FullName }
& $csc /nologo /nostdlib /noconfig /target:library /nowarn:1701,1702 "/out:$p\GranjaEnVivo.dll" @refs "/r:$s\StardewModdingAPI.dll" $cs
if ($LASTEXITCODE) { exit 1 }
Copy-Item "$raiz\dist\GranjaEnVivo\panel.html", "$raiz\dist\GranjaEnVivo\Mi granja.exe" $p -Force
& $csc /nologo /nostdlib /noconfig /target:exe /nowarn:1701,1702 "/out:$s\Banco.dll" @refs "/r:$p\GranjaEnVivo.dll" "/r:$p\GranjaEnVivo.Juego.dll" "/r:$s\StardewModdingAPI.dll" "$PSScriptRoot\Banco.cs"
if ($LASTEXITCODE) { exit 1 }
'{"runtimeOptions":{"tfm":"net6.0","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' | Out-File -Encoding ascii "$s\Banco.runtimeconfig.json"
$datos = @($Juego, $p, "$s\partida\$Partida.xml", "$s\$Partida.json"); if ($Anotar) { $datos += $Anotar }
dotnet "$s\Banco.dll" @datos
exit $LASTEXITCODE
