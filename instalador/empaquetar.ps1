# Funciones comunes de publicar.ps1 y publicar-sin-conexion.ps1
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
function Crear-Instalador($exe, $mas) {
  $raiz = Split-Path $PSScriptRoot; $csc = "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
  $v = (Get-Content "$raiz\mod\manifest.json" -Raw | ConvertFrom-Json).Version; $vcs = "$exe.version.cs"
  "[assembly: System.Reflection.AssemblyVersion(`"$v`")] [assembly: System.Reflection.AssemblyFileVersion(`"$v`")]" | Out-File -Encoding utf8 $vcs
  $cs = Get-ChildItem "$raiz\instalador" -Filter *.cs | ForEach-Object FullName
  & $csc /nologo /optimize /warn:4 /target:winexe /platform:anycpu "/out:$exe" @mas "/win32icon:$raiz\acceso\icono.ico" "/win32manifest:$raiz\instalador\instalador.manifest" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll $cs $vcs
  $mal = $LASTEXITCODE; Remove-Item $vcs
  if ($mal) { throw 'Fallo al compilar el instalador' }
}
# Entrada a entrada para separar las carpetas con /, como pide el formato: PowerShell 5 pone \
function Crear-Zip($carpeta, $zip) {
  $z = [IO.Compression.ZipFile]::Open($zip, 'Create')
  Get-ChildItem $carpeta -Recurse -File | ForEach-Object {
    $nivel = if ($_.Extension -eq '.zip') { 'NoCompression' } else { 'Optimal' }
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($z, $_.FullName, $_.FullName.Substring($carpeta.Length + 1).Replace('\', '/'), $nivel)
  }
  $z.Dispose()
}
