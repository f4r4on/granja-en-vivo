using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace GranjaEnVivo
{
    /// <summary>
    /// Guarda en la carpeta del mod cómo quedó cada partida en su último guardado, para verla con el juego cerrado.
    /// El juego guarda justo antes de empezar el día, así que el estado al empezar el día es el del guardado.
    /// No toca los archivos de la partida.
    /// </summary>
    public class Guardado
    {
        private readonly string carpeta, partidas;

        /// <param name="carpetaMod">Donde está panel.html.</param>
        /// <param name="partidasDelJuego">Carpeta Saves del juego; solo se miran los nombres.</param>
        public Guardado(string carpetaMod, string partidasDelJuego)
        {
            this.carpeta = Path.Combine(carpetaMod, "partidas"); this.partidas = partidasDelJuego;
            this.Archivo = Path.Combine(carpetaMod, "guardado.js");
        }

        /// <summary>Script que carga el panel. Es un .js porque una página abierta como archivo no puede leer un .json.</summary>
        public string Archivo { get; private set; }

        public void Anotar(string partida, string estado)
        {
            DateTime cuando = this.Fecha(partida);
            Directory.CreateDirectory(this.carpeta);
            Escribir(Path.Combine(this.carpeta, partida + ".json"),
                "{\"guardado\":\"" + cuando.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture) + "\",\"estado\":" + estado + "}");
            this.Reunir();
        }

        /// <summary>Junta todas las partidas que siguen existiendo en el juego.</summary>
        public void Reunir()
        {
            if (!Directory.Exists(this.carpeta)) return;
            var textos = new List<string>();
            foreach (string f in Directory.GetFiles(this.carpeta, "*.json"))
                if (this.Existe(Path.GetFileNameWithoutExtension(f))) textos.Add(File.ReadAllText(f, Encoding.UTF8));
            Escribir(this.Archivo, "window.GUARDADAS=[" + string.Join(",\n", textos) + "];\n");
        }

        /// <summary>Las partidas borradas, o las nuevas que aún no se han guardado nunca, no se muestran.</summary>
        private bool Existe(string partida)
        {
            return this.Carpeta(partida) != null;
        }

        private string Carpeta(string partida)
        {
            return Directory.Exists(this.partidas) ? Directory.GetDirectories(this.partidas).FirstOrDefault(d => d.EndsWith("_" + partida, StringComparison.Ordinal)) : null;
        }

        /// <summary>Cuándo guardó el juego la partida; al cargar una antigua no es ahora.</summary>
        private DateTime Fecha(string partida)
        {
            string c = this.Carpeta(partida), f = c == null ? null : Path.Combine(c, Path.GetFileName(c));
            return f != null && File.Exists(f) ? File.GetLastWriteTime(f) : DateTime.Now;
        }

        /// <summary>Escribe en un archivo aparte y lo cambia de golpe, para que un corte no lo deje a medias.</summary>
        private static void Escribir(string ruta, string texto)
        {
            File.WriteAllText(ruta + ".tmp", texto, new UTF8Encoding(false));
            File.Move(ruta + ".tmp", ruta, true);
        }
    }
}
