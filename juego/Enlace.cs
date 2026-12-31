using System;
using System.Collections.Generic;
using StardewModdingAPI;
using StardewValley;

namespace GranjaEnVivo
{
    /// <summary>
    /// Única puerta entre el mod y el juego. Todo lo que usa clases de Stardew Valley está en este archivo .dll aparte, que el mod
    /// carga por su cuenta: si una versión futura quita algo, falla solo el bloque que lo usa y no el mod entero.
    /// El mod llama a estos métodos por su nombre: no cambiarlos sin cambiar también mod/Juego.cs.
    /// </summary>
    public static class Enlace
    {
        private static Lector lector;

        public static void Iniciar(Action<string, Exception> error) { lector = new Lector(error); }
        /// <param name="forzado">"es" o "en"; con otra cosa manda el idioma del juego.</param>
        public static string Idioma(string forzado) { Textos.Forzado = forzado; return Textos.Codigo; }
        public static string Leer() { return lector.Leer(); }
        public static string Partida() { return Game1.uniqueIDForThisGame.ToString(); }
        /// <returns>Plantas por regar y plantas listas.</returns>
        public static int[] Contar() { Resumen r = lector.Contar(); return new[] { r.PorRegar, r.Listas }; }
        private static Otros otros;
        /// <summary>Reúne lo que la guía no conoce. Se llama una vez por segundo hasta que devuelve algo.</summary>
        /// <param name="objetos">Los que sí conoce, para empezar de nuevo; null para seguir.</param>
        public static string Otros(ICollection<string> objetos, ICollection<string> vecinos) { if (objetos != null) otros = new Otros(objetos, vecinos); return otros == null ? null : otros.Seguir(10); }
        public static void Sello(string sello) { lector.Sello = sello; }
        public static void Mensaje(string texto) { Game1.addHUDMessage(new HUDMessage(texto)); }
        public static void Botones(IModHelper helper, Action abrir, Action<string, Exception> error) { new Botones(helper, abrir, error); }
    }
}
