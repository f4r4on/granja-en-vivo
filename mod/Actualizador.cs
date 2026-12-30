using System;
using System.Diagnostics;
using System.IO;

namespace GranjaEnVivo
{
    /// <summary>
    /// Si el juego ha cambiado de versión desde que se instaló el mod, abre Actualizar.exe, que rehace la guía con los datos del juego nuevo.
    /// El instalador deja en version.txt la versión del juego con la que preparó todo; sin ese archivo (mod compilado a mano) no se hace nada.
    /// </summary>
    public static class Actualizador
    {
        public const int MaxIntentos = 3;

        public static string VersionJuego(string carpetaJuego)
        {
            FileVersionInfo v = FileVersionInfo.GetVersionInfo(Path.Combine(carpetaJuego, "Stardew Valley.dll"));
            return v.FileMajorPart + "." + v.FileMinorPart + "." + v.FileBuildPart;
        }

        /// <returns>La versión nueva si hay que adaptar el mod, o null.</returns>
        public static string HaceFalta(string carpetaMod, string version)
        {
            string marca = Path.Combine(carpetaMod, "version.txt"), intentos = Path.Combine(carpetaMod, "intentos.txt");
            if (!File.Exists(marca) || !File.Exists(Path.Combine(carpetaMod, "Actualizar.exe"))) return null;
            if (File.ReadAllText(marca).Trim() == version) { if (File.Exists(intentos)) File.Delete(intentos); return null; }
            // Sin internet o con un error que se repite, no se insiste en cada arranque para siempre
            string[] p = File.Exists(intentos) ? File.ReadAllText(intentos).Trim().Split(' ') : new string[0];
            int n = 0; if (p.Length == 2 && p[0] == version) int.TryParse(p[1], out n);
            if (n >= MaxIntentos) return null;
            File.WriteAllText(intentos, version + " " + (n + 1));
            return version;
        }

        public static void Lanzar(string carpetaMod, string carpetaJuego)
        {
            var i = new ProcessStartInfo(Path.Combine(carpetaMod, "Actualizar.exe"), "--adaptar --juego \"" + carpetaJuego.TrimEnd('\\', '/') + "\"");
            i.UseShellExecute = true; i.WorkingDirectory = carpetaMod;
            Process.Start(i);
        }

        /// <summary>Una actualización con el juego abierto aparta los archivos en uso con otro nombre; aquí se borran.</summary>
        public static void Limpiar(string carpetaMod)
        {
            foreach (string f in Directory.GetFiles(carpetaMod, "*.viejo")) try { File.Delete(f); } catch (Exception) { }
        }
    }
}
