using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace GranjaEnVivo
{
    /// <summary>
    /// Objetos y vecinos que la guía no trae, por ejemplo los de otros mods. Mira en panel.html qué conoce la guía, pide lo demás a la parte
    /// que lee el juego y lo deja en otros.js, junto al panel, para que también se vea con el juego cerrado.
    /// </summary>
    public class OtrosMods
    {
        public const string Nombre = "otros.js";
        private readonly string carpeta; private readonly Juego juego;
        private volatile List<string> objetos; private List<string> vecinos;
        private int fase; // 0 sin empezar, 1 leyendo panel.html, 2 preguntando al juego, 3 terminado

        public OtrosMods(string carpeta, Juego juego) { this.carpeta = carpeta; this.juego = juego; }

        /// <summary>Al empezar cada día: algún vecino puede haber llegado al pueblo.</summary>
        public void Empezar()
        {
            if (this.fase == 1 || this.fase == 2) return;
            if (this.objetos != null) { this.fase = 2; this.Preguntar(this.objetos); return; }
            this.fase = 1;
            var hilo = new Thread(this.LeerGuia); hilo.IsBackground = true; hilo.Start(); // son varios megas: fuera del hilo del juego
        }

        private void LeerGuia()
        {
            var o = new HashSet<string>(); var v = new HashSet<string>();
            try
            {
                string t = File.ReadAllText(Path.Combine(this.carpeta, "panel.html"), Encoding.UTF8);
                Conocidos(t, o, v);
            }
            catch (IOException) { }
            this.vecinos = new List<string>(v); this.objetos = new List<string>(o);
        }

        /// <summary>Lo que ya trae la guía, y lo que deja fuera a propósito.</summary>
        public static void Conocidos(string panel, ICollection<string> objetos, ICollection<string> vecinos)
        {
            foreach (Match m in Regex.Matches(panel, "\"(\\((?:O|BC|F|W|B|H|S|P|TR|T)\\)[^\"\\\\]+)\"")) objetos.Add(m.Groups[1].Value);
            foreach (Match m in Regex.Matches(panel, "\"id\":\"([^\"]+)\",\"bs\"")) vecinos.Add(m.Groups[1].Value);
        }

        /// <summary>Una vez por segundo.</summary>
        public void Seguir()
        {
            if (this.fase == 1 && this.objetos != null)
            {
                // Sin una guía reconocible todo parecería nuevo
                if (this.objetos.Count < 500 || this.vecinos.Count < 10) { this.fase = 3; return; }
                this.fase = 2; this.Preguntar(this.objetos);
            }
            else if (this.fase == 2) this.Preguntar(null);
        }

        private void Preguntar(List<string> desde)
        {
            string j;
            try { j = this.juego.Otros(desde, this.vecinos); } catch (Exception) { this.fase = 3; throw; }
            if (j == null) return;
            this.fase = 3; string ruta = Path.Combine(this.carpeta, Nombre);
            if (j.StartsWith("{\"items\":[],", StringComparison.Ordinal) && j.EndsWith("\"vecinos\":[]}", StringComparison.Ordinal))
            {
                // Sin otros mods que añadan nada: se quita la lista anterior, si la había
                if (File.Exists(ruta)) File.Delete(ruta);
                this.juego.Sello(""); return;
            }
            string sello; using (var md5 = System.Security.Cryptography.MD5.Create()) sello = BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(j))).Replace("-", "").Substring(0, 12);
            string texto = "window.OTROS={\"sello\":\"" + sello + "\"," + j.Substring(1) + ";\n";
            if (!File.Exists(ruta) || File.ReadAllText(ruta, Encoding.UTF8) != texto) Guardado.Escribir(ruta, texto);
            this.juego.Sello(sello);
        }
    }
}
