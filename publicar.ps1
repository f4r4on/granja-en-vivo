# Prepara los dos archivos de una version para GitHub: el instalador y el mod que descarga. No llevan graficos ni textos del juego.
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
# Entrada a entrada para separar las carpetas con /, como pide el formato: PowerShell 5 pone \
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$z = [IO.Compression.ZipFile]::Open("$s\GranjaEnVivo.zip", 'Create')
Get-ChildItem $o -Recurse -File | ForEach-Object { [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $_.FullName, $_.FullName.Substring($o.Length + 1).Replace('\', '/')) }
$z.Dispose()
$cs = Get-ChildItem "$raiz\instalador" -Filter *.cs | ForEach-Object FullName
& $csc /nologo /optimize /warn:4 /target:winexe /platform:anycpu "/out:$s\Instalar-Granja-en-vivo.exe" "/win32icon:$raiz\acceso\icono.ico" "/win32manifest:$raiz\instalador\instalador.manifest" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll $cs "$s\version.cs"
if ($LASTEXITCODE) { throw 'Fallo al compilar el instalador' }
Remove-Item "$s\version.cs"; Remove-Item $o -Recurse -Force
Get-ChildItem $s | Select-Object Name, Length
