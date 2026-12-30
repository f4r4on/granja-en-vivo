using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Mi granja")]

/// <summary>Lo que abre el acceso directo: el panel en directo si el juego está abierto, o el último guardado si no.</summary>
static class Abrir
{
    [STAThread]
    static int Main(string[] a)
    {
        string carpeta = a.Length == 1 && Directory.Exists(a[0]) ? a[0] : AppDomain.CurrentDomain.BaseDirectory, panel = Path.Combine(carpeta, En(carpeta) ? "panel-en.html" : "panel.html");
        if (!File.Exists(panel)) panel = Path.Combine(carpeta, "panel.html");
        int puerto = Puerto(Path.Combine(carpeta, "config.json"));
        string destino = EnDirecto(puerto) ? "http://localhost:" + puerto + "/" : panel;
        if (a.Length == 2 && a[0] == "--decir") { File.WriteAllText(a[1], destino); return 0; } // para las pruebas
        if (destino == panel && !File.Exists(panel)) { Error(T("Falta panel.html en la carpeta del mod:\n", "panel.html is missing from the mod folder:\n") + carpeta); return 1; }
        try { Process.Start(new ProcessStartInfo(destino) { UseShellExecute = true }); return 0; }
        catch (Exception e) { Error(T("No se pudo abrir el navegador.\n", "Could not open the browser.\n") + e.Message); return 1; }
    }

    private static bool ingles;
    static string T(string es, string en) { return ingles ? en : es; }
    /// <summary>El mod deja su idioma en idioma.txt; hasta que se abre el juego por primera vez, vale el de Windows.</summary>
    static bool En(string carpeta)
    {
        ingles = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "es";
        try { ingles = File.ReadAllText(Path.Combine(carpeta, "idioma.txt")).Trim() == "en"; } catch (Exception) { }
        return ingles;
    }

    static void Error(string m) { MessageBox.Show(m, T("Mi granja", "My farm"), MessageBoxButtons.OK, MessageBoxIcon.Warning); }

    static int Puerto(string config)
    {
        try
        {
            Match m = Regex.Match(File.ReadAllText(config), "\"Puerto\"\\s*:\\s*(\\d+)");
            if (m.Success) return int.Parse(m.Groups[1].Value);
        }
        catch (Exception) { }
        return 8732;
    }

    static bool EnDirecto(int puerto)
    {
        try
        {
            // Mirar antes si alguien escucha evita esperar a que falle la conexión
            if (!IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(p => p.Port == puerto)) return false;
            var r = (HttpWebRequest)WebRequest.Create("http://localhost:" + puerto + "/estado"); r.Timeout = 3000; r.Proxy = null;
            using (var s = new StreamReader(r.GetResponse().GetResponseStream())) return s.ReadToEnd().StartsWith("{\"listo\"");
        }
        catch (Exception) { return false; }
    }
}
