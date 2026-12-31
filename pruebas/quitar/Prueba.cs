using System; using System.IO; using System.Linq; using InstaladorGranja;
// Prueba Quitar.cs en un juego de mentira. Uso: probar-quitar.ps1
static class Prueba
{
    static int mal; static void Ver(string n, bool b) { Console.WriteLine((b ? "OK    " : "FALLO ") + n); if (!b) mal++; }
    static void F(string f, string t = "x") { Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllText(f, t); }
    static string M(string id) { return "{ \"UniqueID\": \"" + id + "\" }"; }
    static int Main(string[] a)
    {
        string r = a[0], real = a[1], j = Path.Combine(r, "juego"), e = Path.Combine(r, "escritorio"), l = Path.Combine(r, "local"), d = Path.Combine(r, "datos"), t = Path.GetTempPath();
        Action montar = delegate
        {
            foreach (string f in Directory.GetFiles(real, "*", SearchOption.AllDirectories)) { string x = Path.Combine(j, f.Substring(real.Length + 1)); Directory.CreateDirectory(Path.GetDirectoryName(x)); File.Copy(f, x, true); } // SMAPI de verdad
            F(j + @"\smapi-internal\config.json"); F(j + @"\Stardew Valley.dll"); F(j + @"\Stardew Valley.exe"); F(j + @"\Content\a.xnb"); F(j + @"\save-backups\copia.zip");
            F(j + @"\Mods\GranjaEnVivo\manifest.json", M("f4r4on.GranjaEnVivo")); F(j + @"\Mods\GranjaEnVivo\partidas\1.js"); F(j + @"\Mods\GranjaEnVivo\solo-lectura.txt"); File.SetAttributes(j + @"\Mods\GranjaEnVivo\solo-lectura.txt", FileAttributes.ReadOnly);
            F(j + @"\Mods\grupo\Con otro nombre\manifest.json", M("f4r4on.GranjaEnVivo"));
            F(e + @"\Mi granja.lnk", "\0C:\\Mods\\GranjaEnVivo\\Mi granja.exe"); F(e + @"\My farm.lnk", "otra cosa"); F(l + @"\GranjaEnVivo\herramientas\node.zip"); F(l + @"\Otro\a.txt");
            F(d + @"\StardewValley\Saves\Antojo\Antojo"); F(d + @"\StardewValley\ErrorLogs\SMAPI-latest.txt"); F(d + @"\StardewValley\ErrorLogs\otro.txt"); F(d + @"\StardewValley\.smapi\x");
            F(t + @"\GranjaEnVivo-0a1b2c3d\x"); F(t + @"\GranjaEnVivo-mio\x");
        };
        Func<Quitar> q = delegate { return new Quitar(j) { Escritorio = e, Local = l, Datos = d }; };
        montar(); F(r + @"\ajena\importante.txt"); System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd", "/c mklink /J \"" + j + "\\Mods\\GranjaEnVivo\\enlace\" \"" + r + "\\ajena\"") { UseShellExecute = false }).WaitForExit();
        F(j + @"\Mods\OtroMod\manifest.json", M("alguien.Otro"));
        Ver("hay enlace de prueba", File.Exists(j + @"\Mods\GranjaEnVivo\enlace\importante.txt"));
        var x1 = q(); Ver("reconoce otros mods", x1.HaySmapi && x1.OtrosMods().SequenceEqual(new[] { "OtroMod" }));
        x1.Hacer(false); Console.Write(x1.Registro); foreach (string n in x1.Notas) Console.WriteLine("NOTA " + n);
        Ver("mod fuera, también con otro nombre", !Directory.Exists(j + @"\Mods\GranjaEnVivo") && !Directory.Exists(j + @"\Mods\grupo\Con otro nombre"));
        Ver("no toca lo que hay tras un enlace", File.Exists(r + @"\ajena\importante.txt"));
        Ver("icono y herramientas fuera", !File.Exists(e + @"\Mi granja.lnk") && !Directory.Exists(l + @"\GranjaEnVivo") && !Directory.Exists(t + @"\GranjaEnVivo-0a1b2c3d"));
        Ver("no toca lo ajeno", File.Exists(e + @"\My farm.lnk") && File.Exists(l + @"\Otro\a.txt") && Directory.Exists(t + @"\GranjaEnVivo-mio") && File.Exists(j + @"\Mods\OtroMod\manifest.json"));
        Ver("SMAPI sigue si no se pide", File.Exists(j + @"\StardewModdingAPI.exe") && Directory.Exists(j + @"\Mods\SaveBackup") && x1.Notas.Count == 0);
        montar(); var x2 = q(); x2.Hacer(true);
        Ver("SMAPI fuera, el otro mod sigue", !x2.HaySmapi && !Directory.Exists(j + @"\Mods\SaveBackup") && !Directory.Exists(j + @"\Mods\ConsoleCommands") && File.Exists(j + @"\Mods\OtroMod\manifest.json"));
        Directory.Delete(j + @"\Mods\OtroMod", true); Directory.Delete(j + @"\Mods\grupo", true); montar(); Directory.Delete(j + @"\Mods\grupo", true); var x3 = q(); x3.Hacer(true); foreach (string n in x3.Notas) Console.WriteLine("NOTA " + n);
        string[] queda = Directory.GetFiles(j, "*", SearchOption.AllDirectories).Select(f => f.Substring(j.Length + 1)).OrderBy(f => f, StringComparer.Ordinal).ToArray(); Console.WriteLine("queda: " + string.Join(", ", queda));
        Ver("el juego queda limpio", queda.Length == 4 && !Directory.Exists(j + @"\Mods") && Directory.Exists(j + @"\save-backups"));
        Ver("partidas intactas", File.Exists(d + @"\StardewValley\Saves\Antojo\Antojo") && File.Exists(d + @"\StardewValley\ErrorLogs\otro.txt") && !Directory.Exists(d + @"\StardewValley\.smapi"));
        montar(); F(j + @"\Mods\vortex.deployment.json", "GranjaEnVivo"); using (File.Open(j + @"\Mods\GranjaEnVivo\manifest.json", FileMode.Open, FileAccess.Read, FileShare.Read)) { var x4 = q(); x4.Hacer(false); Ver("avisa de Vortex y de lo que no puede borrar", x4.Notas.Count == 2 || x4.Notas.Count == 3); foreach (string n in x4.Notas) Console.WriteLine("NOTA " + n); }
        Console.WriteLine(mal == 0 ? "TODO BIEN" : mal + " FALLOS"); return mal;
    }
}
