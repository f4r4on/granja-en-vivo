using System;
using System.Globalization;
using System.IO;

namespace GranjaEnVivo
{
    /// <summary>Español o inglés: lo que diga config.json, o si no el del juego (inglés para cualquier otro idioma).</summary>
    public static class Idioma
    {
        public static string Forzado;
        /// <summary>Lo pone el mod cuando el juego ya ha leído sus preferencias. Hasta entonces, o si falla, vale el de la última vez y, si no hay, el de Windows.</summary>
        public static Func<string> DelJuego;
        private static string anotado, anterior;

        public static string Codigo
        {
            get
            {
                if (Forzado == "es" || Forzado == "en") return Forzado;
                try { if (DelJuego != null) return DelJuego(); } catch (Exception) { }
                if (anterior != null) return anterior;
                return CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "es" ? "es" : "en";
            }
        }
        public static string T(string es, string en) { return Codigo == "es" ? es : en; }
        public static string Panel { get { return T("panel.html", "panel-en.html"); } }

        /// <summary>Con qué idioma se jugó la última vez.</summary>
        public static void Recordar(string carpetaMod)
        {
            string f = Path.Combine(carpetaMod, "idioma.txt"), c = File.Exists(f) ? File.ReadAllText(f).Trim() : "";
            anterior = c == "es" || c == "en" ? c : null; anotado = anterior;
        }

        /// <summary>Para que el acceso directo sepa qué panel abrir con el juego cerrado.</summary>
        public static void Anotar(string carpetaMod)
        {
            string c = Codigo; if (c == anotado) return;
            anotado = c; File.WriteAllText(Path.Combine(carpetaMod, "idioma.txt"), c);
        }
    }
}
