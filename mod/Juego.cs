using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using StardewModdingAPI;

namespace GranjaEnVivo
{
    /// <summary>
    /// Carga GranjaEnVivo.Juego.dll, donde está todo lo que depende de Stardew Valley. Este proyecto no hace referencia al juego
    /// (compilar.ps1 lo garantiza), así que el panel y los guardados siguen funcionando aunque esa parte falle.
    /// </summary>
    public class Juego
    {
        public readonly Func<string> Leer, Partida;
        public readonly Func<int[]> Contar;
        public readonly Func<string, string> Idioma;
        public readonly Action<string> Mensaje, Sello;
        public readonly Func<ICollection<string>, ICollection<string>, string> Otros;
        public readonly Action<IModHelper, Action, Action<string, Exception>> Botones;

        public Juego(string carpeta, Action<string, Exception> error)
        {
            Type t = Assembly.LoadFrom(Path.Combine(carpeta, "GranjaEnVivo.Juego.dll")).GetType("GranjaEnVivo.Enlace", true);
            this.Leer = Metodo<Func<string>>(t, "Leer"); this.Partida = Metodo<Func<string>>(t, "Partida");
            this.Contar = Metodo<Func<int[]>>(t, "Contar"); this.Mensaje = Metodo<Action<string>>(t, "Mensaje");
            this.Botones = Metodo<Action<IModHelper, Action, Action<string, Exception>>>(t, "Botones");
            this.Idioma = Metodo<Func<string, string>>(t, "Idioma");
            this.Otros = Metodo<Func<ICollection<string>, ICollection<string>, string>>(t, "Otros"); this.Sello = Metodo<Action<string>>(t, "Sello");
            Metodo<Action<Action<string, Exception>>>(t, "Iniciar")(error);
        }

        private static T Metodo<T>(Type t, string nombre) where T : class { return (T)(object)Delegate.CreateDelegate(typeof(T), t, nombre); }
    }
}
