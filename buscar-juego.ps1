# Devuelve la carpeta de Stardew Valley: mira las bibliotecas de Steam y la instalacion de GOG.
function Buscar-Juego {
  $rutas = @()
  $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
  if ($steam) {
    $rutas += $steam
    $vdf = "$steam\steamapps\libraryfolders.vdf"
    if (Test-Path $vdf) { $rutas += [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"') | ForEach-Object { $_.Groups[1].Value -replace '\\\\', '\' } }
  }
  $rutas = $rutas | ForEach-Object { "$_\steamapps\common\Stardew Valley" -replace '/', '\' }
  $gog = (Get-ItemProperty 'HKLM:\SOFTWARE\WOW6432Node\GOG.com\Games\1453375253' -ErrorAction SilentlyContinue).path
  if ($gog) { $rutas = @($rutas) + $gog }
  $r = $rutas | Where-Object { Test-Path "$_\Stardew Valley.dll" } | Select-Object -First 1
  if (-not $r) { Write-Host 'No encuentro Stardew Valley. Indica su carpeta con: -Juego "C:\ruta\Stardew Valley"'; exit 1 }
  $r
}
