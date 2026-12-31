# Prueba el desinstalador en un juego de mentira, con los archivos de verdad de SMAPI. No toca el juego, el escritorio ni las carpetas reales.
$raiz = Split-Path $PSScriptRoot; $s = "$PSScriptRoot\salida\quitar"; if (Test-Path $s) { cmd /c rmdir /s /q $s }; New-Item -ItemType Directory -Force "$s\smapi", "$s\tmp" | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem
$z = [IO.Compression.ZipFile]::OpenRead("$raiz\dist\publicar\sin-conexion\GranjaEnVivo-sin-conexion.zip")
$z.Entries | Where-Object Name -like 'SMAPI-*-installer.zip' | ForEach-Object { [IO.Compression.ZipFileExtensions]::ExtractToFile($_, "$s\i.zip") }; $z.Dispose()
$z = [IO.Compression.ZipFile]::OpenRead("$s\i.zip"); $z.Entries | Where-Object FullName -like '*/windows/install.dat' | ForEach-Object { [IO.Compression.ZipFileExtensions]::ExtractToFile($_, "$s\d.zip") }; $z.Dispose()
[IO.Compression.ZipFile]::ExtractToDirectory("$s\d.zip", "$s\smapi")
$csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo "/out:$s\Prueba.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll "$PSScriptRoot\quitar\Prueba.cs" "$raiz\instalador\Quitar.cs" "$raiz\instalador\Motor.cs" "$raiz\instalador\Tiendas.cs" "$raiz\instalador\Tx.cs"
if ($LASTEXITCODE) { exit 1 }
$env:TMP = $env:TEMP = "$s\tmp"; & "$s\Prueba.exe" "$s\r" "$s\smapi"; exit $LASTEXITCODE
