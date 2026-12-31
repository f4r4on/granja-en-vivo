# Granja en vivo

**Español** · [English](README.en.md)

Mod de Stardew Valley que muestra tu partida en tiempo real en un panel del navegador, junto con una guía completa del juego. En español y en inglés. Solo lee datos, nunca modifica la partida, y solo es accesible desde tu PC. Para Windows y, de forma experimental, para Mac.

## Instalar

Elige **una** descarga:

| Tu equipo | Descarga | Tamaño |
|---|---|---|
| **Windows con internet** (recomendada) | **[Instalar-Granja-en-vivo.exe](https://github.com/f4r4on/granja-en-vivo/releases/latest/download/Instalar-Granja-en-vivo.exe)** | Menos de 1 MB; el resto lo descarga él |
| **Windows sin internet** | **[GranjaEnVivo-sin-conexion.zip](https://github.com/f4r4on/granja-en-vivo/releases/download/v1.1.0-sin-conexion/GranjaEnVivo-sin-conexion.zip)** | 111 MB, con todo dentro. [Cómo se usa](#sin-conexión-a-internet) |
| **Mac** (experimental) | **[Instalar-Granja-en-vivo-Mac.zip](https://github.com/f4r4on/granja-en-vivo/releases/latest/download/Instalar-Granja-en-vivo-Mac.zip)** | Menos de 1 MB; el resto lo descarga él. [Cómo se usa](#mac) |

El mod es el mismo con todas. Los archivos `GranjaEnVivo.zip` y `GranjaEnVivo-Mac.zip` que verás en la página de versiones los usan los instaladores: no hace falta descargarlos.

En Windows:

1. Abre `Instalar-Granja-en-vivo.exe`. Empieza en el idioma de tu Windows; en la primera pantalla hay un botón para cambiarlo.
2. Elige tu tienda (Steam, GOG, Xbox u otra) y sigue los pasos. El instalador encuentra el juego, comprueba su versión, instala SMAPI si falta, descarga la última versión del mod y crea la guía con los datos de tu juego.
3. Al acabar te dice qué poner en tu tienda para que el juego se abra con el mod.

**Si Windows muestra una ventana azul** («Windows protegió su PC»), pulsa **Más información → Ejecutar de todas formas**. Sale porque el programa no tiene un certificado de firma, que es de pago. El código está en [`instalador/`](instalador).

**Si el antivirus lo bloquea**, mira [qué hacer](#si-el-antivirus-lo-bloquea).

Se puede instalar directamente o con **Vortex**. El mod todavía no está en la web de Nexus Mods: en los dos casos se descarga de GitHub.

### Mac

**Experimental:** el instalador está probado en Mac con Apple Silicon y con Intel, pero no con el juego de verdad, porque no tengo un Mac con Stardew Valley. Si lo pruebas, [cuéntame cómo ha ido](https://github.com/f4r4on/granja-en-vivo/issues).

Necesita macOS 12 o posterior, internet y el juego de Steam o GOG. Las versiones de la App Store y de Apple Arcade no admiten mods.

1. Descarga el zip, ábrelo y haz doble clic en **Instalar Granja en vivo**.
2. macOS dirá que no puede verificarlo, porque no está firmado con un certificado de Apple, que es de pago. Cierra el aviso, ve a **Ajustes del Sistema → Privacidad y seguridad**, baja hasta el nombre del archivo y pulsa **Abrir igualmente**. En macOS 14 o anterior: clic derecho en el archivo → **Abrir**.
3. Elige tu tienda y espera. Instala SMAPI si falta y crea la guía con los datos de tu juego.
4. Abre el juego como siempre: en Mac no hay que poner parámetros de lanzamiento. Se abre también una ventana de Terminal; no la cierres mientras juegas.

Si prefieres no usar el archivo, abre **Terminal** y pega esta línea, que hace lo mismo:

```bash
curl -fsSL https://raw.githubusercontent.com/f4r4on/granja-en-vivo/main/instalador/mac/Instalar.command | bash
```

- **Permiso para el escritorio:** la primera vez que juegues, macOS lo pide para crear el icono «Mi granja».
- **Si el juego se actualiza y se abre sin mods:** la actualización ha quitado SMAPI. Abre otra vez el instalador.
- **Si no puede escribir en la carpeta del juego:** activa Terminal en **Ajustes del Sistema → Privacidad y seguridad → Gestión de apps**.
- **Dónde está:** en `Contents/MacOS/Mods/GranjaEnVivo`, dentro de la carpeta o la aplicación del juego. Para actualizar a mano, abre ahí `Actualizar.command`.
- **Quitarlo:** en el mismo zip viene **Desinstalar Granja en vivo**. Se abre igual que el instalador, y puede quitar también SMAPI.
- **Diferencias con Windows:** no hay versión sin conexión ni opción de Vortex, y con otra versión del juego el mod no se vuelve a compilar: el panel dice qué no se puede leer.

### Idioma

El panel, los avisos del juego y el icono del escritorio siguen el idioma del juego: español si juegas en español e inglés en cualquier otro. Para usar siempre uno, pon `Idioma` en `es` o `en` en [`config.json`](#ajustes). El botón **ES/EN** de arriba cambia solo el panel. Los textos de las misiones salen siempre en el idioma del juego.

### Sin conexión a internet

Descarga el zip en otro equipo. Lleva dentro el mod, SMAPI y todo lo necesario, y su instalador nunca usa internet.

1. Clic derecho en el zip → **Extraer todo**. No abras el instalador desde dentro del zip.
2. Copia la carpeta extraída al equipo sin internet, por ejemplo con un USB.
3. Abre `Instalar-sin-conexion.exe` y sigue los mismos pasos. No borres la carpeta `archivos`.

Incluye el SMAPI para Stardew Valley 1.6.14 o posterior. Con la 1.6.0 a la 1.6.13, el instalador dice qué SMAPI descargar y en qué carpeta dejarlo.

### Juego fuera de una tienda

Si tienes la copia sin DRM de GOG instalada sin Galaxy, o has movido el juego de sitio:

1. En la primera pantalla elige **Otra, o prefiero elegir la carpeta**.
2. Señala la carpeta que contiene `Stardew Valley.dll`.
3. Al terminar, abre el juego con `StardewModdingAPI.exe`, que está en esa misma carpeta, en lugar del acceso directo de siempre. Puedes crear uno: clic derecho → **Mostrar más opciones → Enviar a → Escritorio**.

### Si el antivirus lo bloquea

El instalador es un programa sin firma, poco conocido y que descarga archivos. Por eso algunos antivirus pueden confundirlo con un virus (falso positivo). Le pasó a la versión 0.8.0 con Microsoft Defender, que la marcó como `Wacatac.H!ml`: el final `!ml` indica que lo decide un modelo automático, no que reconozca un virus concreto. Desde la 0.8.1 el instalador ya no ejecuta otros instaladores del mod descargados, y Defender no detectó nada al analizarla antes de publicarla.

Si te ocurre:

1. Comprueba que lo has descargado de [este GitHub](https://github.com/f4r4on/granja-en-vivo/releases) y no de otra web, y que es la última versión.
2. Compara su huella con la que GitHub muestra junto a cada archivo de la versión. Si no coincide, no lo abras:

   ```powershell
   Get-FileHash "$env:USERPROFILE\Downloads\Instalar-Granja-en-vivo.exe"
   ```

3. Si coincide y decides confiar en él, permite **solo ese archivo**: **Seguridad de Windows → Protección contra virus y amenazas → Historial de protección**, abre el aviso y elige **Acciones → Permitir** o **Restaurar**. No hace falta desactivar el antivirus.
4. Si prefieres no ejecutar el instalador, puedes [compilarlo tú mismo](#compilarlo-tú-mismo) a partir del código.

Si te pasa con la última versión, [avísame aquí](https://github.com/f4r4on/granja-en-vivo/issues) con el nombre que da el antivirus.

### Requisitos en Windows

| Qué | Versión |
|---|---|
| Windows | 10 u 11, de 64 bits |
| Stardew Valley para PC | 1.6.0 o posterior. Probado con la 1.6.15; [qué pasa con otras](#otras-versiones-del-juego) |
| Conexión a internet | La primera vez, unos 70 MB de herramientas y 42 MB de SMAPI si no lo tienes. Después, solo para buscar versiones nuevas del mod (menos de 1 MB). También hay [versión sin conexión](#sin-conexión-a-internet) |

No hace falta instalar nada más. El instalador usa copias de [Node.js](https://nodejs.org) y [.NET](https://dotnet.microsoft.com), de sus páginas oficiales, sin instalarlas. Las guarda en `%LOCALAPPDATA%\GranjaEnVivo` (unos 70 MB) para no volver a descargarlas; puedes borrar esa carpeta cuando quieras. El mod publicado no incluye gráficos ni textos del juego: se sacan del que tienes instalado.

### Actualizar y quitar

- **Actualizar el mod:** se hace solo. Al abrir el juego mira en este GitHub si hay una versión nueva, la instala en segundo plano y la usa la próxima vez que juegues. No envía ningún dato tuyo. Conserva tu configuración y tus guardados. Para desactivarlo, pon `ActualizarSolo` en `false`.
- **Actualizar a mano:** abre `Actualizar.exe`, en la carpeta del mod, o el instalador que ya tengas. Siempre buscan la última versión, no hay que volver a descargarlos.
- **Desde la 0.7.0:** esa versión aún no se actualiza sola; abre el instalador una vez más.
- **Si se actualiza el juego:** el mod lo detecta al arrancar y rehace la guía solo.
- **Quitarlo:** abre [Desinstalar-Granja-en-vivo.exe](https://github.com/f4r4on/granja-en-vivo/releases/latest/download/Desinstalar-Granja-en-vivo.exe), o el instalador y pulsa **Desinstalar el mod…**. Te enseña lo que va a borrar y pregunta si quieres quitar también SMAPI. No toca tus partidas, las copias de seguridad de SMAPI ni otros mods. Si quitas SMAPI y usas Steam, borra después la línea de los parámetros de lanzamiento: con ella, Jugar no funciona.

### Compilarlo tú mismo

Con SMAPI, Node.js 18+ y .NET Runtime 6+ instalados, descarga el repositorio y ejecuta:

```powershell
powershell -ExecutionPolicy Bypass -File preparar.ps1
```

Si no encuentra el juego, añade `-Juego "C:\ruta\Stardew Valley"`.

## Parámetros de lanzamiento de Steam

Steam abre por defecto el juego sin mods. Para que el botón **Jugar** use SMAPI, y así conservar los logros y las horas de juego:

1. En la biblioteca de Steam, haz clic derecho en **Stardew Valley → Administrar → Ver archivos locales**. Se abre la carpeta del juego: copia su ruta de la barra de direcciones.
2. Clic derecho en **Stardew Valley → Propiedades → General → Parámetros de lanzamiento**.
3. Pega esta línea, con las comillas, cambiando la ruta por la tuya:

   ```text
   "C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley\StardewModdingAPI.exe" %command%
   ```

4. Cierra la ventana y pulsa **Jugar**. Se abre una consola con texto de SMAPI antes que el juego: es normal, no la cierres.

| Si pasa esto | Prueba esto |
|---|---|
| El juego se abre sin consola y sin panel | La línea no está guardada o le falta algo: revisa las comillas y `%command%` |
| Al pulsar Jugar no ocurre nada | La ruta no es correcta: comprueba que en esa carpeta está `StardewModdingAPI.exe` |
| Quieres jugar sin mods | Borra la línea de los parámetros de lanzamiento |

- **GOG:** en Galaxy, **Administrar instalación → Configurar → Ejecutables personalizados**, y elige `StardewModdingAPI.exe`.
- **Vortex:** si instalaste SMAPI con Vortex mediante enlaces simbólicos, el doble clic en `StardewModdingAPI.exe` no funciona. Ábrelo desde Vortex, Steam o un terminal.

## Qué muestra

- **Hoy toca:** plantas por regar y por recoger, máquinas, animales, cumpleaños. Avisa al cambiar de día, también dentro del juego, y otra vez a las 18:00 si queda algo por regar.
- **Riego y energía:** cuántas plantas puedes regar con la energía que tienes.
- **Dinero:** el que tienes, el que cobrarás por la caja de ventas y el total de mañana.
- **Cultivos:** cuánto falta a cada uno y cuáles no llegan antes del cambio de estación.
- **Qué pide la gente:** la petición de «Necesito ayuda», los pedidos especiales y tus misiones, con lo que llevas de cada uno.
- **Efectos:** los que tienes activos, qué suman y cuánto les queda. Si te toca la Bendición de la Mariposa, dónde está la mariposa prismática.
- **Máquinas, animales y buscador de cofres.**
- **Logros:** los 49, con sus requisitos, cómo conseguirlos, cuánto llevas y qué te falta. Y una lista de easter eggs, tapada para no destripar nada.
- **La guía completa**, sincronizada con tu partida: precios, objetos, aldeanos, mapa, peces, museo, Centro Cívico, misiones, festivales y mejoras.

### Acceso directo «Mi granja»

Con el juego en inglés se llama «My farm». Si el juego está abierto con el mod, abre el panel en directo; si no, el último guardado. Sirve también para recuperar la pestaña si la cierras sin querer. Si lo borras no vuelve a aparecer, salvo que elimines `acceso-directo-creado.txt` de la carpeta del mod.

### Botones dentro del juego

Una casita abre el panel en el navegador al pulsarla: está en la esquina inferior izquierda del menú de inicio y tras la última pestaña del inventario.

### Con el juego cerrado

Muestra cada partida tal como quedó en su último guardado, junto con la guía. El mod lo anota al empezar cada día en `Mods/GranjaEnVivo/partidas`; lo que hagas después de dormir no cuenta hasta el siguiente guardado, igual que en el juego. Si juegas sin el mod, se queda en el último día jugado con él.

## Ajustes

SMAPI crea `config.json` en la carpeta del mod la primera vez:

| Ajuste | Por defecto | Qué hace |
|---|---|---|
| `Idioma` | `auto` | Idioma: `auto` (el del juego), `es` o `en` |
| `Puerto` | `8732` | Dirección del panel |
| `AbrirPanel` | `true` | Abre el navegador al arrancar |
| `BotonesEnElJuego` | `true` | Muestra los botones de la casita |
| `AvisosEnElJuego` | `true` | Avisa dentro del juego al cambiar de día |
| `ActualizarSolo` | `true` | Busca e instala versiones nuevas del mod al arrancar |
| `AdaptarAlJuego` | `true` | Rehace la guía si el juego cambia de versión |
| `HoraRecordatorio` | `1800` | Hora del segundo aviso; `0` lo desactiva |

## Limitaciones

- No está probado en multijugador ni en Linux. En macOS falta probarlo con el juego de verdad. No funciona en consolas ni en móvil.
- Los botones del juego son para ratón; con mando, el cursor no salta a ellos.
- Los nombres de los logros que solo existen en Steam o GOG no se guardan en la partida: el mod los deduce con las mismas condiciones que usa el juego.

## Con otros mods

- **Objetos y vecinos de otros mods:** el mod los detecta al cargar la partida y los añade a la guía, con su dibujo, precio, cumpleaños, casa y gustos. Salen marcados como «De otro mod».
- **Lo que no aparece:** sus rutinas, sus escenas, dónde se consiguen los objetos y los planos de lugares nuevos.
- **Si otro mod cambia algo que ya existía** (un precio, un gusto), la guía sigue mostrando lo del juego original. El panel «En vivo» sí usa los datos de tu partida.
- **Probado con contenido simulado**, incluido un objeto defectuoso, no con mods concretos.

## Otras versiones del juego

- **Más nueva que la 1.6.15:** la guía incluye los objetos, vecinos y logros nuevos que pueda leer. El mod se vuelve a compilar contra tu juego.
- **Más antigua (de la 1.6.0 a la 1.6.14):** la guía solo tiene lo que existe en tu versión, y se instala el SMAPI que le corresponde.
- **Anterior a la 1.6:** no funciona, porque guarda los datos de otra forma.
- **Si el juego cambia algo que el mod lee**, falla solo ese bloque: su tarjeta dice que no se ha podido leer y el resto sigue. El registro de SMAPI indica cuál.
- **Lo escrito a mano** (misiones, consejos y ubicaciones) no se actualiza solo: hay que esperar a una versión nueva del mod.
- **Probado con versiones simuladas**, no con copias reales de otras versiones: ver `pruebas/versiones.js`.
- **Cómo funciona:** SMAPI rechaza un mod entero si su código menciona algo que el juego ya no tiene. Por eso todo lo que usa clases del juego está en `GranjaEnVivo.Juego.dll`, que el mod carga por su cuenta y con cada lectura protegida. `GranjaEnVivo.dll` se compila sin referencias al juego.
- **Límite:** si cambian SMAPI, lo imprescindible (fecha e identificador de la partida) o el significado de un dato sin quitarlo, hay que actualizar el mod.

## Desarrollo

| Carpeta o archivo | Contenido |
|---|---|
| `mod/` | Arranque, servidor y guardados (C#, sin depender del juego) |
| `juego/` | Todo lo que lee o dibuja en el juego (C#) |
| `acceso/` | Lanzador del acceso directo (`Abrir.cs`) y su icono |
| `generador-guia/` | Crea la guía a partir del juego instalado; tiene su propio README |
| `web/` | Pestaña «En vivo»; `node web/crear-panel.js` la añade a una copia de la guía |
| `pruebas/` | `probar.ps1` abre una copia de una partida con las clases del juego, sin ventana. Con `-Anotar <carpeta del mod>` la registra como último guardado. Espera `pruebas/salida/partida/<nombre>.xml` (copia de tu partida sin el bloque `<options>`) |
| `instalador/` | Instalador y desinstalador para Windows (C#, usa el .NET Framework que ya trae) |
| `instalador/mac/` | Instalador para macOS (`Instalar.command` y `instalar.js`), desinstalador (`Desinstalar.command`) e icono del escritorio (`mi-granja.sh`) |
| `pruebas/mac/` | Pruebas en macOS con un juego de mentira; se ejecutan [en GitHub](.github/workflows/mac.yml) |
| `publicar.ps1` | Crea en `dist/publicar` las descargas de cada versión. Los cinco archivos de `con-internet` se publican en la release `vX.Y.Z`; al hacerlo, [una automatización](.github/workflows/sin-conexion.yml) monta la descarga sin conexión y la publica aparte, en `vX.Y.Z-sin-conexion`. Después hay que cambiar su enlace en los dos README |
| `pruebas/versiones.js` | Quita y añade datos del juego y comprueba que la guía se sigue creando |
| `pruebas/probar-quitar.ps1` | Prueba el desinstalador en un juego de mentira |
| `preparar.ps1` | Hace los cuatro pasos: guía, compilar, panel e instalar |
| `compilar.ps1`, `instalar.ps1` | Los pasos por separado |

`dist/` y `generador-guia/trabajo/` no se suben a GitHub: llevan gráficos y textos del juego.

## Aviso

Proyecto personal no oficial, sin relación con ConcernedApe. Stardew Valley, sus gráficos y sus textos pertenecen a ConcernedApe.
