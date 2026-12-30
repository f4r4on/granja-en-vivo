using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;

namespace GranjaEnVivo
{
    /// <summary>
    /// Si el juego ha cambiado de versión desde que se instaló el mod, abre Actualizar.exe (Actualizar.command en macOS), que rehace la guía con los datos del juego nuevo.
    /// El instalador deja en version.txt la versión del juego con la que preparó todo; sin ese archivo (mod compilado a mano) no se hace nada.
    /// </summary>
    public static class Actualizador
    {
        public const int MaxIntentos = 3;
        private static string Programa(string carpetaMod) { return Path.Combine(carpetaMod, AccesoDirecto.Windows ? "Actualizar.exe" : "Actualizar.command"); }

        public static string VersionJuego(string carpetaJuego)
        {
            FileVersionInfo v = FileVersionInfo.GetVersionInfo(Path.Combine(carpetaJuego, "Stardew Valley.dll"));
            return v.FileMajorPart + "." + v.FileMinorPart + "." + v.FileBuildPart;
        }

        public static string VersionMod(string carpetaMod) { return Regex.Match(File.ReadAllText(Path.Combine(carpetaMod, "manifest.json")), "\"Version\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value; }

        /// <returns>La versión nueva si hay que adaptar el mod, o null.</returns>
        public static string HaceFalta(string carpetaMod, string version)
        {
            string marca = Path.Combine(carpetaMod, "version.txt"), intentos = Path.Combine(carpetaMod, "intentos.txt");
            if (!File.Exists(marca) || !File.Exists(Programa(carpetaMod))) return null;
            if (File.ReadAllText(marca).Trim() == version) { if (File.Exists(intentos)) File.Delete(intentos); return null; }
            return Insistir(intentos, version) ? version : null;
        }

        /// <summary>Sin internet o con un error que se repite, no se insiste en cada arranque para siempre.</summary>
        private static bool Insistir(string intentos, string version)
        {
            string[] p = File.Exists(intentos) ? File.ReadAllText(intentos).Trim().Split(' ') : new string[0];
            int n = 0; if (p.Length == 2 && p[0] == version) int.TryParse(p[1], out n);
            if (n >= MaxIntentos) return false;
            File.WriteAllText(intentos, version + " " + (n + 1));
            return true;
        }

        /// <summary>Dirección que redirige a la última versión publicada. No se envía ningún dato. Las pruebas la cambian.</summary>
        public static string Ultima = "https://github.com/f4r4on/granja-en-vivo/releases/latest";

        /// <summary>Consulta GitHub; se llama desde otro hilo.</summary>
        /// <returns>La versión publicada si es más nueva que la instalada, o null. Sin internet lanza una excepción.</returns>
        public static string HayNueva(string instalada)
        {
            using (var h = new HttpClientHandler { AllowAutoRedirect = false })
            using (var c = new HttpClient(h) { Timeout = TimeSpan.FromSeconds(10) })
            {
                c.DefaultRequestHeaders.UserAgent.ParseAdd("GranjaEnVivo");
                using (HttpResponseMessage r = c.GetAsync(Ultima, HttpCompletionOption.ResponseHeadersRead).Result)
                {
                    Match m = Regex.Match(r.Headers.Location == null ? "" : r.Headers.Location.ToString(), @"/tag/v(\d+\.\d+\.\d+)$");
                    return m.Success && new Version(m.Groups[1].Value) > new Version(instalada) ? m.Groups[1].Value : null;
                }
            }
        }

        /// <summary>Si se puede actualizar solo: lo puso el instalador y no ha fallado ya varias veces con esa versión.</summary>
        public static bool PuedeActualizar(string carpetaMod, string nueva)
        {
            return File.Exists(Path.Combine(carpetaMod, "version.txt")) && File.Exists(Programa(carpetaMod)) && Insistir(Path.Combine(carpetaMod, "intentos-mod.txt"), nueva);
        }

        public static void Lanzar(string carpetaMod, string carpetaJuego) { Lanzar(carpetaMod, carpetaJuego, false); }

        public static void Lanzar(string carpetaMod, string carpetaJuego, bool actualizar)
        {
            carpetaJuego = carpetaJuego.TrimEnd('\\', '/');
            if (!AccesoDirecto.Windows)
            {
                var m = new ProcessStartInfo("/bin/bash") { UseShellExecute = false, WorkingDirectory = carpetaMod };
                foreach (string a in new[] { Programa(carpetaMod), "--adaptar", "--idioma", Idioma.Codigo, "--juego", carpetaJuego }) m.ArgumentList.Add(a);
                if (actualizar) m.ArgumentList.Add("--actualizar");
                Process.Start(m); return;
            }
            var i = new ProcessStartInfo(Programa(carpetaMod), "--adaptar --idioma " + Idioma.Codigo + " " + (actualizar ? "--actualizar " : "") + "--juego \"" + carpetaJuego + "\"");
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
