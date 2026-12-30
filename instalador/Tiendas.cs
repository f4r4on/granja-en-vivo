using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace InstaladorGranja
{
    public enum Tienda { Steam, Gog, Xbox, Otra }

    /// <summary>Dónde está el juego según la tienda, y cómo se abre con mods en cada una.</summary>
    public static class Tiendas
    {
        public static string Nombre(Tienda t) { return t == Tienda.Gog ? "GOG" : t == Tienda.Xbox ? "Xbox / Game Pass" : t == Tienda.Otra ? Tx.T("otra tienda", "another store") : "Steam"; }

        public static bool EsJuego(string c) { return !string.IsNullOrEmpty(c) && File.Exists(Path.Combine(c, "Stardew Valley.dll")) && Directory.Exists(Path.Combine(c, "Content")); }

        /// <returns>La carpeta del juego, o null si no aparece.</returns>
        public static string Buscar(Tienda t)
        {
            var rutas = new List<string>();
            if (t == Tienda.Steam)
            {
                foreach (string s in new[] { Reg(Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath"), Reg(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath") })
                {
                    if (s == null) continue;
                    rutas.Add(s);
                    string vdf = Path.Combine(s, "steamapps", "libraryfolders.vdf");
                    if (File.Exists(vdf)) foreach (Match m in Regex.Matches(File.ReadAllText(vdf), "\"path\"\\s+\"([^\"]+)\"")) rutas.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
                }
                rutas = rutas.ConvertAll(r => Path.Combine(r, "steamapps", "common", "Stardew Valley"));
            }
            else if (t == Tienda.Gog)
            {
                foreach (string k in new[] { @"SOFTWARE\WOW6432Node\GOG.com\Games\1453375253", @"SOFTWARE\GOG.com\Games\1453375253" }) { string r = Reg(Registry.LocalMachine, k, "path"); if (r != null) rutas.Add(r); }
                foreach (string u in Unidades()) { rutas.Add(u + @"GOG Games\Stardew Valley"); rutas.Add(u + @"Program Files (x86)\GOG Galaxy\Games\Stardew Valley"); }
            }
            else if (t == Tienda.Xbox) foreach (string u in Unidades()) rutas.Add(u + @"XboxGames\Stardew Valley\Content");
            foreach (string r in rutas) try { if (EsJuego(r)) return Path.GetFullPath(r); } catch (Exception) { }
            return null;
        }

        private static IEnumerable<string> Unidades() { foreach (DriveInfo d in DriveInfo.GetDrives()) if (d.DriveType == DriveType.Fixed) yield return d.Name; }
        private static string Reg(RegistryKey raiz, string clave, string valor)
        {
            try { using (RegistryKey k = raiz.OpenSubKey(clave)) return k == null ? null : k.GetValue(valor) as string; } catch (Exception) { return null; }
        }

        public static string Vortex()
        {
            string c = null;
            // La orden registrada para los enlaces de Nexus es la única que dice dónde está, sea cual sea la versión
            try { using (RegistryKey k = Registry.ClassesRoot.OpenSubKey(@"nxm\shell\open\command")) if (k != null) { Match m = Regex.Match((k.GetValue(null) as string) ?? "", "^\"([^\"]*\\\\Vortex\\.exe)\"", RegexOptions.IgnoreCase); if (m.Success) c = m.Groups[1].Value; } } catch (Exception) { }
            foreach (string r in new[] { c, @"C:\Program Files\Black Tree Gaming Ltd\Vortex\Vortex.exe", @"C:\Program Files\Vortex\Vortex.exe" }) if (r != null && File.Exists(r)) return r;
            return null;
        }

        /// <summary>El texto que hay que pegar en la tienda, si lo hay.</summary>
        public static string Parametros(Tienda t, string juego) { return t == Tienda.Steam ? "\"" + Path.Combine(juego, "StardewModdingAPI.exe") + "\" %command%" : Path.Combine(juego, "StardewModdingAPI.exe"); }

        public static string Pasos(Tienda t)
        {
            switch (t)
            {
                case Tienda.Steam: return Tx.T("1.  En tu biblioteca de Steam, haz clic derecho en Stardew Valley y elige Propiedades.\n2.  En General, busca «Parámetros de lanzamiento».\n3.  Pega ahí esta línea completa, con las comillas y %command%.\n4.  Cierra la ventana y pulsa Jugar.", "1.  In your Steam library, right-click Stardew Valley and choose Properties.\n2.  Under General, find “Launch Options”.\n3.  Paste this whole line there, including the quotes and %command%.\n4.  Close the window and click Play.");
                case Tienda.Gog: return Tx.T("Con GOG Galaxy:\n1.  Abre Stardew Valley en tu biblioteca y pulsa el botón de ajustes, junto a Jugar.\n2.  Elige Administrar instalación > Configurar.\n3.  Marca «Ejecutables personalizados», añade otro y elige este archivo.\n4.  Márcalo como predeterminado y pulsa Jugar.\n\nSin Galaxy: abre el juego con este archivo en lugar del acceso directo de siempre.", "With GOG Galaxy:\n1.  Open Stardew Valley in your library and click the settings button next to Play.\n2.  Choose Manage installation > Configure.\n3.  Tick “Custom executables”, add another one and pick this file.\n4.  Set it as default and click Play.\n\nWithout Galaxy: open the game with this file instead of the usual shortcut.");
                case Tienda.Xbox: return Tx.T("La aplicación de Xbox no permite añadir parámetros de lanzamiento.\nPara jugar con mods, abre el juego con este archivo en lugar de hacerlo desde Xbox.", "The Xbox app does not support launch options.\nTo play with mods, open the game with this file instead of from Xbox.");
                default: return Tx.T("Para jugar con mods, abre el juego con este archivo en lugar del acceso directo de siempre.\nSi tu tienda permite elegir el ejecutable del juego, indica este mismo.", "To play with mods, open the game with this file instead of the usual shortcut.\nIf your store lets you choose the game's executable, select this one.");
            }
        }
    }

    public static class Version3
    {
        public static int[] Leer(string v) { var r = new int[3]; int i = 0; foreach (Match m in Regex.Matches(v ?? "", @"\d+")) { if (i < 3) r[i++] = int.Parse(m.Value); } return r; }
        public static int Comparar(string a, string b) { int[] x = Leer(a), y = Leer(b); for (int i = 0; i < 3; i++) if (x[i] != y[i]) return x[i].CompareTo(y[i]); return 0; }
        public static string DeArchivo(string ruta) { FileVersionInfo v = FileVersionInfo.GetVersionInfo(ruta); return v.FileMajorPart + "." + v.FileMinorPart + "." + v.FileBuildPart; }
    }
}
