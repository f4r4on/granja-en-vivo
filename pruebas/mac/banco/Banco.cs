// Prueba en macOS las partes del mod que dependen del sistema: servidor, icono, guardados y actualización. Uso: Banco <carpeta del mod> <escritorio>
using System; using System.IO; using GranjaEnVivo;
static class Banco
{
    static int Main(string[] a)
    {
        string mod = a[0]; Idioma.Forzado = "es";
        string ruta = AccesoDirecto.CrearSiEsLaPrimeraVez(mod, a[1]); Console.WriteLine("ICONO " + ruta);
        if (AccesoDirecto.CrearSiEsLaPrimeraVez(mod, a[1]) != null) { Console.WriteLine("Lo crea dos veces"); return 1; }
        Console.WriteLine("JUEGO " + Actualizador.VersionJuego(Path.Combine(mod, "..", "..")) + " MOD " + Actualizador.VersionMod(mod));
        if (Actualizador.VersionJuego(Path.Combine(mod, "..", "..")) != "1.6.15") return 1;
        Console.WriteLine("HAY NUEVA " + (Actualizador.HayNueva("0.1.0") ?? "no"));
        Directory.CreateDirectory(Path.Combine(mod, "..", "Saves", "Prueba_123"));
        var g = new Guardado(mod, Path.Combine(mod, "..", "Saves")); g.Anotar("123", "{\"listo\":true}");
        if (!File.ReadAllText(g.Archivo).Contains("listo")) return 1;
        if (Actualizador.HaceFalta(mod, "1.6.15") != null || Actualizador.HaceFalta(mod, "1.7.0") != "1.7.0") { Console.WriteLine("No detecta el cambio de versión"); return 1; }
        var s = new Servidor(8732, mod, g.Archivo, Console.WriteLine); s.Iniciar(); Console.WriteLine("SERVIDOR"); Console.Out.Flush();
        System.Threading.Thread.Sleep(8000);
        Actualizador.Lanzar(mod, Path.GetFullPath(Path.Combine(mod, "..", "..")), true); Console.WriteLine("ACTUALIZANDO"); return 0;
    }
}
