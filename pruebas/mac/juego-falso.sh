#!/bin/bash
# Monta en $1 un «Stardew Valley.app» de mentira, sin nada del juego: lo justo para probar el instalador en un Mac que no lo tiene.
set -e
D="$1"; T="$(mktemp -d)"; J="$D/Stardew Valley.app/Contents"; mkdir -p "$J/MacOS" "$J/Resources/Content"
proyecto() { mkdir -p "$T/$2"; echo "public class ${2} {}" > "$T/$2/a.cs"
  cat > "$T/$2/$2.csproj" <<P
<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework><AssemblyName>$1</AssemblyName><RootNamespace>x</RootNamespace><FileVersion>1.6.15.24356</FileVersion><AssemblyVersion>1.6.15.24356</AssemblyVersion><CopyLocalLockFileAssemblies>true</CopyLocalLockFileAssemblies></PropertyGroup><ItemGroup>$3</ItemGroup></Project>
P
  dotnet build -v q --nologo -o "$T/sale$2" "$T/$2"; }
proyecto "Stardew Valley" Juego ""; proyecto "StardewValley.GameData" Datos '<PackageReference Include="MonoGame.Framework.DesktopGL" Version="3.8.1.303" />'
cp "$T/saleJuego/Stardew Valley.dll" "$T/saleDatos/StardewValley.GameData.dll" "$T/saleDatos/MonoGame.Framework.dll" "$J/MacOS/"
printf '#!/bin/bash\necho original\n' > "$J/MacOS/StardewValley"; chmod +x "$J/MacOS/StardewValley"
node "$(dirname "$0")/xnb.js" "$J/Resources/Content"
