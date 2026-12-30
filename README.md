# Granja en vivo

Mod de Stardew Valley que muestra tu partida en tiempo real en un panel del navegador, junto con una guía completa del juego en español. Solo lee datos, nunca modifica la partida, y solo es accesible desde tu PC.

## Requisitos

| Qué | Versión | Para qué |
|---|---|---|
| Windows | 10 u 11 | El mod se compila con el compilador que ya trae |
| Stardew Valley para PC (Steam o GOG) | 1.6.15 | Es la versión con la que está probado. [Qué pasa con otras](#versiones-futuras-del-juego) |
| [SMAPI](https://smapi.io) | 4.0 o posterior | Carga los mods |
| [Node.js](https://nodejs.org) | 18 o posterior | Crea la guía y el panel. Solo al instalar |
| [.NET Runtime](https://dotnet.microsoft.com/download) | 6 o posterior | Extrae los datos del juego. Solo al instalar |

El repositorio no incluye gráficos ni textos del juego: se sacan del que tengas instalado. Por eso no hay un mod ya montado para descargar.

## Instalar

1. Instala **SMAPI**: descárgalo de <https://smapi.io>, descomprímelo y ejecuta `install on Windows.bat`.
2. Descarga este repositorio (**Code → Download ZIP** y descomprímelo, o `git clone`).
3. Abre un terminal en su carpeta y ejecuta:

   ```powershell
   powershell -ExecutionPolicy Bypass -File preparar.ps1
   ```

   Encuentra el juego por su cuenta. Si no lo consigue, añade `-Juego "C:\ruta\Stardew Valley"`.
4. Configura Steam como se explica abajo, abre el juego y carga tu partida.

El panel se abre solo unos segundos después de arrancar el juego, en <http://localhost:8732/>. La primera vez, el mod crea además el acceso directo **Mi granja** en el escritorio.

Para quitarlo, borra la carpeta `Mods\GranjaEnVivo` del juego y el acceso directo.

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
- **Máquinas, animales, misiones y buscador de cofres.**
- **Logros:** los 49, con sus requisitos, cómo conseguirlos, cuánto llevas y qué te falta.
- **La guía completa**, sincronizada con tu partida: precios, objetos, aldeanos, mapa, peces, museo, Centro Cívico, misiones, festivales y mejoras.

### Acceso directo «Mi granja»

Si el juego está abierto con el mod, abre el panel en directo; si no, el último guardado. Sirve también para recuperar la pestaña si la cierras sin querer. Si lo borras no vuelve a aparecer, salvo que elimines `acceso-directo-creado.txt` de la carpeta del mod.

### Botones dentro del juego

Una casita abre el panel en el navegador al pulsarla: está en la esquina inferior izquierda del menú de inicio y tras la última pestaña del inventario.

### Con el juego cerrado

Muestra cada partida tal como quedó en su último guardado, junto con la guía. El mod lo anota al empezar cada día en `Mods/GranjaEnVivo/partidas`; lo que hagas después de dormir no cuenta hasta el siguiente guardado, igual que en el juego. Si juegas sin el mod, se queda en el último día jugado con él.

## Ajustes

SMAPI crea `config.json` en la carpeta del mod la primera vez:

| Ajuste | Por defecto | Qué hace |
|---|---|---|
| `Puerto` | `8732` | Dirección del panel |
| `AbrirPanel` | `true` | Abre el navegador al arrancar |
| `BotonesEnElJuego` | `true` | Muestra los botones de la casita |
| `AvisosEnElJuego` | `true` | Avisa dentro del juego al cambiar de día |
| `HoraRecordatorio` | `1800` | Hora del segundo aviso; `0` lo desactiva |

## Limitaciones

- No está probado en multijugador ni en consolas, móvil, Linux o macOS.
- Los botones del juego son para ratón; con mando, el cursor no salta a ellos.
- Los nombres de los logros que solo existen en Steam o GOG no se guardan en la partida: el mod los deduce con las mismas condiciones que usa el juego.

## Versiones futuras del juego

- **Si el juego cambia algo que el mod lee**, falla solo ese bloque: su tarjeta dice que no se ha podido leer y el resto sigue. El registro de SMAPI indica cuál.
- **Si la versión no coincide con la de la guía**, el panel avisa y nombra los objetos que la guía no conoce. Vuelve a ejecutar `preparar.ps1` para rehacerla.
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
| `preparar.ps1` | Hace los cuatro pasos: guía, compilar, panel e instalar |
| `compilar.ps1`, `instalar.ps1` | Los pasos por separado |

`dist/` y `generador-guia/trabajo/` no se suben a GitHub: llevan gráficos y textos del juego.

## Aviso

Proyecto personal no oficial, sin relación con ConcernedApe. Stardew Valley, sus gráficos y sus textos pertenecen a ConcernedApe.
