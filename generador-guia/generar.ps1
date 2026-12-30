# Crea la guia a partir del juego instalado: extrae datos e imagenes, los procesa y los une en un HTML.
# La deja en trabajo\index.html, o donde indiques con -Salida, y al lado la inglesa (index-en.html)
param([string]$Juego, [string]$Salida = "$PSScriptRoot\trabajo\index.html")
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\..\buscar-juego.ps1"; if (-not $Juego) { $Juego = Buscar-Juego }
if (-not (Test-Path "$Juego\Stardew Valley.dll")) { Write-Host "No encuentro el juego en $Juego. Usa: generar.ps1 -Juego <carpeta>"; exit 1 }
$Salida = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Salida)
$v = (Get-Item "$Juego\Stardew Valley.dll").VersionInfo.FileVersion; $version = ($v -split '\.')[0..2] -join '.'
$t = "$PSScriptRoot\trabajo"; $csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory -Force "$t\json", "$t\tex", "$t\view" | Out-Null
$refs = Get-ChildItem $Juego -Filter *.dll | Where-Object { $_.Name -match '^(System\.|MonoGame\.Framework)' -and $_.Name -notmatch 'Native' } | ForEach-Object { "/r:`"$($_.FullName)`"" }
& $csc /nologo /nostdlib /noconfig /nowarn:1701,1702 /target:exe "/out:$t\Extraer.dll" @refs "$PSScriptRoot\Extraer.cs"
if ($LASTEXITCODE) { throw 'Fallo al compilar el extractor' }
Copy-Item "$Juego\MonoGame.Framework.dll", "$Juego\StardewValley.GameData.dll" $t -Force
'{"runtimeOptions":{"tfm":"net6.0","rollForward":"Major","framework":{"name":"Microsoft.NETCore.App","version":"6.0.0"}}}' | Out-File -Encoding ascii "$t\Extraer.runtimeconfig.json"
Write-Host "Extrayendo datos de Stardew Valley $version..."
dotnet "$t\Extraer.dll" "$Juego\Content" $t "$PSScriptRoot\lista.txt"
if ($LASTEXITCODE) { throw 'Fallo al extraer' }
Copy-Item "$PSScriptRoot\*.js", "$PSScriptRoot\tpl.html" $t -Force
Push-Location $t
try { 
  foreach ($paso in 'medidas.js', 'build.js') { cmd /c "node $paso < nul > $paso.log"; if ($LASTEXITCODE) { throw "Fallo en $paso" } }; node empaquetar.js $version $Salida; if ($LASTEXITCODE) { throw 'Fallo al empaquetar' }
  # En ingles: los mismos datos con los programas traducidos (idiomas\en.json)
  node --expose-internals "$PSScriptRoot\idiomas\traducir.js" en "$PSScriptRoot\idiomas\en"; if ($LASTEXITCODE) { throw 'Fallo al traducir' }
  Copy-Item "$PSScriptRoot\idiomas\en\guia\*" $t -Force; $env:IDIOMA = 'en'
  cmd /c "node build.js < nul > build-en.log"; if ($LASTEXITCODE) { throw 'Fallo en build.js en ingles' }
  node empaquetar.js $version ($Salida -replace '\.html$', '-en.html'); if ($LASTEXITCODE) { throw 'Fallo al empaquetar en ingles' }
}
finally { Pop-Location; Remove-Item Env:IDIOMA -ErrorAction SilentlyContinue }
