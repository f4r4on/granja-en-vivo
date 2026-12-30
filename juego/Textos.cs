using System;
using StardewValley;

namespace GranjaEnVivo
{
    /// <summary>El idioma de los textos que salen de esta parte. Lo manda el mod con Enlace.Idioma.</summary>
    public static class Textos
    {
        public static string Forzado;
        public static string Codigo { get { return Forzado == "es" || Forzado == "en" ? Forzado : LocalizedContentManager.CurrentLanguageCode == LocalizedContentManager.LanguageCode.es ? "es" : "en"; } }
        public static string T(string es, string en) { return Codigo == "es" ? es : en; }
    }
}
