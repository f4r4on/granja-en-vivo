using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace InstaladorGranja
{
    /// <summary>Quita el mod y, si se pide, SMAPI. Solo borra lo que ponen ellos: nunca partidas, copias de seguridad ni otros mods.</summary>
    public class Quitar
    {
        private const string Id = "f4r4on.GranjaEnVivo";
        // Lo que copia el instalador de SMAPI en la carpeta del juego (install.dat), más lo que dejaban versiones anteriores
        private static readonly string[] ArchivosSmapi = { "StardewModdingAPI.exe", "StardewModdingAPI.dll", "StardewModdingAPI.exe.config", "StardewModdingAPI.runtimeconfig.json", "StardewModdingAPI.deps.json", "StardewModdingAPI.xml", "StardewModdingAPI.pdb", "StardewModdingAPI.metadata.json", "steam_appid.txt" };
        private static readonly string[] ModsSmapi = { "SMAPI.ConsoleCommands", "SMAPI.SaveBackup", "SMAPI.ErrorHandler" };

        public readonly string Juego; public readonly List<string> Notas = new List<string>(); public readonly StringBuilder Registro = new StringBuilder();
        public string Escritorio = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Datos = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        public Quitar(string juego) { this.Juego = juego; }

        private string Mods { get { return Path.Combine(this.Juego, "Mods"); } }
        public bool HaySmapi { get { return File.Exists(Path.Combine(this.Juego, "StardewModdingAPI.dll")) || File.Exists(Path.Combine(this.Juego, "StardewModdingAPI.exe")) || Directory.Exists(Path.Combine(this.Juego, "smapi-internal")); } }
        /// <summary>Las carpetas del mod: se reconoce por su identificador, porque Vortex puede darle otro nombre.</summary>
        public List<string> CarpetasMod() { return this.Buscar(id => id == Id).Union(new[] { Path.Combine(this.Mods, "GranjaEnVivo") }.Where(Directory.Exists), StringComparer.OrdinalIgnoreCase).ToList(); }
        /// <summary>Nombres de los demás mods, que dejan de funcionar sin SMAPI.</summary>
        public List<string> OtrosMods() { return this.Buscar(id => id != Id && !ModsSmapi.Contains(id)).Select(Path.GetFileName).ToList(); }
        public bool ConVortex
        {
            get
            {
                foreach (string c in new[] { this.Juego, this.Mods }) if (Directory.Exists(c)) foreach (string f in Directory.GetFiles(c, "vortex.deployment*.json"))
                    try { if (Regex.IsMatch(File.ReadAllText(f), "GranjaEnVivo|StardewModdingAPI")) return true; } catch (IOException) { }
                return false;
            }
        }

        private List<string> Buscar(Func<string, bool> cual) { var r = new List<string>(); this.Buscar(this.Mods, 0, cual, r); return r; }
        private void Buscar(string c, int nivel, Func<string, bool> cual, List<string> r)
        {
            if (!Directory.Exists(c)) return;
            foreach (string d in Directory.GetDirectories(c))
            {
                string m = Path.Combine(d, "manifest.json");
                if (!File.Exists(m)) { if (nivel < 3 && !EsEnlace(d)) this.Buscar(d, nivel + 1, cual, r); continue; }
                string id; try { id = Regex.Match(File.ReadAllText(m), "\"UniqueID\"\\s*:\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase).Groups[1].Value; } catch (IOException) { continue; }
                if (cual(id)) r.Add(d);
            }
        }

        /// <summary>Lo que se va a quitar del mod, para enseñarlo antes.</summary>
        public List<string> Mod()
        {
            var r = this.CarpetasMod(); string h = Path.Combine(this.Local, "GranjaEnVivo"); if (Directory.Exists(h)) r.Add(h);
            if (Directory.Exists(this.Escritorio)) foreach (string n in new[] { "Mi granja.lnk", "My farm.lnk" }) { string f = Path.Combine(this.Escritorio, n); if (File.Exists(f) && EsNuestro(f)) r.Add(f); }
            string t = Path.GetTempPath(); r.AddRange(Directory.GetDirectories(t, "GranjaEnVivo-*").Where(d => Regex.IsMatch(Path.GetFileName(d), "^GranjaEnVivo-[0-9a-f]{8}$")));
            string i = Path.Combine(t, "granja-en-vivo-instalador.txt"); if (File.Exists(i)) r.Add(i);
            return r;
        }

        public List<string> Smapi()
        {
            var r = ArchivosSmapi.Select(n => Path.Combine(this.Juego, n)).Where(File.Exists).ToList();
            string s = Path.Combine(this.Juego, "smapi-internal"); if (Directory.Exists(s)) r.Add(s);
            r.AddRange(this.Buscar(id => ModsSmapi.Contains(id)));
            string c = Path.Combine(this.Datos, "StardewValley"), x = Path.Combine(c, ".smapi"), e = Path.Combine(c, "ErrorLogs");
            if (Directory.Exists(x)) r.Add(x); if (Directory.Exists(e)) r.AddRange(Directory.GetFiles(e, "SMAPI-*.txt"));
            return r;
        }

        public void Hacer(bool conSmapi)
        {
            bool vortex = this.ConVortex; var l = this.Mod(); if (conSmapi) l.AddRange(this.Smapi());
            foreach (string f in l) this.Borrar(f);
            // La carpeta Mods la crea SMAPI: se quita solo si ya no hay nada dentro
            if (conSmapi && Directory.Exists(this.Mods) && !EsEnlace(this.Mods) && !Directory.EnumerateFileSystemEntries(this.Mods).Any()) { Directory.Delete(this.Mods); this.Anotar("Borrado " + this.Mods); }
            foreach (string f in l.Where(f => File.Exists(f) || Directory.Exists(f))) this.Notas.Add(Tx.T("No se ha podido borrar, bórralo a mano: ", "Could not be deleted, delete it by hand: ") + f);
            if (vortex) this.Notas.Add(Tx.T("Vortex también lo tenía: quítalo en Vortex o volverá a ponerlo.", "Vortex had it too: remove it in Vortex or it will put it back."));
            string copias = Path.Combine(this.Juego, "save-backups"); if (conSmapi && Directory.Exists(copias)) this.Notas.Add(Tx.T("He dejado las copias de seguridad de tus partidas que hizo SMAPI: ", "I left the backups of your saves made by SMAPI: ") + copias);
        }

        private void Borrar(string f)
        {
            if (File.Exists(f)) this.Archivo(f); else if (Directory.Exists(f)) this.Carpeta(f);
            if (!File.Exists(f) && !Directory.Exists(f)) this.Anotar("Borrado " + f);
        }
        private void Archivo(string f) { try { File.SetAttributes(f, FileAttributes.Normal); } catch (Exception) { } try { File.Delete(f); } catch (Exception e) { this.Anotar("No se pudo borrar " + f + ": " + e.Message); } }
        /// <summary>Nunca entra en un enlace a otra carpeta: quita el enlace y deja lo que hay detrás.</summary>
        private void Carpeta(string d)
        {
            if (!EsEnlace(d))
            {
                foreach (string f in Directory.GetFiles(d)) if (EsEnlace(f)) { try { File.Delete(f); } catch (Exception e) { this.Anotar(f + ": " + e.Message); } } else this.Archivo(f);
                foreach (string s in Directory.GetDirectories(d)) this.Carpeta(s);
            }
            try { Directory.Delete(d); } catch (Exception e) { this.Anotar("No se pudo borrar " + d + ": " + e.Message); }
        }
        /// <summary>El acceso directo guarda dentro la ruta de nuestro programa.</summary>
        private static bool EsNuestro(string lnk) { try { byte[] b = File.ReadAllBytes(lnk); return Encoding.Unicode.GetString(b).Contains("GranjaEnVivo") || Encoding.Unicode.GetString(b, 1, b.Length - 1).Contains("GranjaEnVivo") || Encoding.Default.GetString(b).Contains("GranjaEnVivo"); } catch (IOException) { return false; } }
        private static bool EsEnlace(string f) { return Motor.EsEnlace(f); }
        private void Anotar(string s) { this.Registro.AppendLine(s); }
    }
}
