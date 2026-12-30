using System.Globalization;

namespace InstaladorGranja
{
    /// <summary>Los textos, en español o en inglés. Empieza en el idioma de Windows; se cambia con el botón de la primera página o con --idioma.</summary>
    public static class Tx
    {
        public static bool Ingles = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "es";
        public static string Codigo { get { return Ingles ? "en" : "es"; } }
        public static string T(string es, string en) { return Ingles ? en : es; }
    }
}
