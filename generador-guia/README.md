# Generador de la guía

Crea la guía en español (`trabajo/index.html`) y en inglés (`trabajo/index-en.html`) a partir del juego instalado. Tarda unos segundos.

```powershell
.\generar.ps1                                        # la crea en trabajo\index.html
.\generar.ps1 -Salida C:\ruta\guia.html              # la guarda donde quieras
node ..\web\crear-panel.js           # después, rehace los dos paneles del mod (y ejecuta instalar.ps1)
```

Necesita Node y .NET Runtime 6 o posterior. Si el juego está en otra carpeta: `-Juego <carpeta>`.

## En inglés

Los nombres y descripciones del juego salen de sus propios textos en inglés. Lo escrito a mano se traduce con `idiomas/en.json`: `idiomas/traducir.js` cambia cada texto del código por el del diccionario y deja el resultado en `idiomas/en/`. **Si cambias o añades un texto en español, añade también su traducción**: si le falta a uno con tildes o signos españoles, `generar.ps1` se para y dice cuál. Para ver todos los que faltan (la lista incluye también nombres internos):

```powershell
node --expose-internals idiomas\traducir.js en --lista
```

## Tras una actualización del juego

- **Se actualiza solo:** precios, objetos, recetas, gustos, peces, rutinas, cumpleaños, lotes, retratos e iconos.
- **Hay que revisarlo a mano**, porque está escrito: misiones y consejos (`quests.js`), logros (`logros.js`; avisa de los nuevos y los ya retirados), formas de conseguir objetos (`how.js`), títulos de escenas y lugares del mapa (`geo.js`), y festivales (`tpl.html`).
- Los archivos nuevos del juego se añaden a `lista.txt` (`T:` delante si es una imagen o un mapa).
- Los avisos de cada paso quedan en `trabajo\build.js.log`. Si el juego cambia el formato de sus datos, habrá que adaptar `build.js`.

| Archivo | Qué hace |
|---|---|
| `Extraer.cs` | Saca datos e imágenes de `Content`; añade por su cuenta los archivos nuevos de vecinos, textos e imágenes |
| `leer.js` | Lee los datos y se salta lo que no exista en esa versión del juego (sale como «OMITIDO») |
| `medidas.js`, `tbin.js`, `rend.js`, `size.js`, `img.js` | Mapas e imágenes |
| `build.js`, `geo.js`, `how.js`, `quests.js`, `logros.js` | Datos de la guía |
| `tpl.html` | Página: diseño y funcionamiento |
| `empaquetar.js` | Lo une todo en un HTML |

`trabajo/` no se sube a GitHub: contiene gráficos y textos del juego, que son de ConcernedApe.
