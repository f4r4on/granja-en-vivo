# Granja en vivo

Mod de Stardew Valley que muestra tu partida en tiempo real en un panel del navegador. Solo lee datos, nunca modifica la partida, y solo es accesible desde tu PC.

## Instalar

1. Instala **SMAPI** desde <https://smapi.io> (descarga, descomprime y ejecuta `install on Windows.bat`).
2. Ejecuta `instalar.ps1`, que copia `dist/GranjaEnVivo` a la carpeta `Mods` del juego.
3. Abre el juego con SMAPI (`StardewModdingAPI.exe`) y carga tu partida. Si instalaste SMAPI con Vortex mediante enlaces simbólicos, el doble clic en ese archivo no funciona: ábrelo desde Vortex, Steam o un terminal.
4. El panel se abre solo en el navegador unos segundos después de arrancar el juego. La primera vez, el mod crea además el acceso directo **Mi granja** en el escritorio.

## Acceso directo «Mi granja»

Detecta si el juego está abierto con el mod: si lo está, abre el panel en directo; si no, el último guardado. Sirve también para recuperar la pestaña si la cierras sin querer. Si lo borras no vuelve a aparecer, salvo que elimines `acceso-directo-creado.txt` de la carpeta del mod.

## Botones dentro del juego

Una casita abre el panel en el navegador al pulsarla: está en la esquina inferior izquierda del menú de inicio y tras la última pestaña del inventario.

## Con el juego cerrado

Muestra cada partida tal como quedó en su último guardado, junto con la guía completa. El mod lo anota al empezar cada día en `Mods/GranjaEnVivo/partidas`; lo que hagas después de dormir no cuenta hasta el siguiente guardado, igual que en el juego. Si juegas sin el mod, se queda en el último día jugado con él.

Para quitarlo, borra la carpeta `Mods/GranjaEnVivo`.

## Qué muestra

- **Hoy toca:** plantas por regar y por recoger, máquinas, animales, cumpleaños. Avisa al cambiar de día, también dentro del juego, y otra vez a las 18:00 si queda algo por regar.
- **Riego y energía:** cuántas plantas puedes regar con la energía que tienes.
- **Dinero:** el que tienes, el que cobrarás por la caja de ventas y el total de mañana.
- **Cultivos:** cuánto falta a cada uno y cuáles no llegan antes del cambio de estación.
- **Máquinas, animales, misiones y buscador de cofres.**
- **La guía completa**, sincronizada: fecha, corazones, escenas, peces, museo, lotes, herramientas y posición real de los vecinos en el mapa.

## Ajustes

SMAPI crea `config.json` en la carpeta del mod la primera vez: `Puerto` (8732), `AbrirPanel` (`true`: abrir el navegador al arrancar), `BotonesEnElJuego` (`true`), `AvisosEnElJuego` y `HoraRecordatorio` (1800; 0 lo desactiva).

## Versiones futuras del juego

- **Si el juego cambia algo que el mod lee**, falla solo ese bloque: su tarjeta dice que no se ha podido leer y el resto sigue. El registro de SMAPI indica cuál.
- **Si la versión no coincide con la de la guía**, el panel avisa y nombra los objetos que la guía no conoce.
- **Cómo funciona:** SMAPI rechaza un mod entero si su código menciona algo que el juego ya no tiene. Por eso todo lo que usa clases del juego está en `GranjaEnVivo.Juego.dll`, que el mod carga por su cuenta y con cada lectura protegida. `GranjaEnVivo.dll` se compila sin referencias al juego.
- **Límite:** si cambian SMAPI, lo imprescindible (fecha e identificador de la partida) o el significado de un dato sin quitarlo, hay que actualizar el mod.
- **Para poner al día la guía:** `generador-guia`.

## Desarrollo

| Carpeta o archivo | Contenido |
|---|---|
| `mod/` | Arranque, servidor y guardados (C#, sin depender del juego) |
| `juego/` | Todo lo que lee o dibuja en el juego (C#) |
| `acceso/` | Lanzador del acceso directo (`Abrir.cs`) y su icono |
| `generador-guia/` | Crea la guía a partir del juego instalado; tiene su propio README |
| `web/` | Pestaña «En vivo»; `node web/crear-panel.js` la añade a una copia de `../guia-stardew/index.html` |
| `pruebas/` | `probar.ps1` abre una copia de una partida con las clases del juego, sin ventana. Con `-Anotar <carpeta del mod>` la registra como último guardado. Espera `pruebas/salida/partida/antojo.xml` (copia de tu partida sin el bloque `<options>`) |
| `compilar.ps1` | Compila con el compilador incluido en Windows. |

`dist/` no se sube a GitHub: el panel lleva gráficos y textos del juego, que son de ConcernedApe.
