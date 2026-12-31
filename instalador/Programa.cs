using System;
using System.IO;
using System.Security.Principal;
using System.Windows.Forms;

// Para que Windows use el comportamiento actual (rutas del zip, cifrado de las descargas) y no el de .NET 4.0
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7.2", FrameworkDisplayName = ".NET Framework 4.7.2")]
[assembly: System.Reflection.AssemblyTitle("Instalador de Granja en vivo")]
[assembly: System.Reflection.AssemblyDescription("Granja en vivo, mod for Stardew Valley")]
[assembly: System.Reflection.AssemblyProduct("Granja en vivo")]
[assembly: System.Reflection.AssemblyCompany("f4r4on")]
[assembly: System.Reflection.AssemblyCopyright("https://github.com/f4r4on/granja-en-vivo")]

namespace InstaladorGranja
{
    public class Opciones
    {
        public string Juego, Origen, Registro; public bool Adaptar, Actualizar, Directo, Vortex, Quitar, ConSmapi; public Tienda Tienda = Tienda.Steam;

        public static Opciones Leer(string[] a)
        {
            var o = new Opciones();
            // La descarga «Desinstalar-Granja-en-vivo.exe» es este mismo programa con otro nombre
            if (Path.GetFileName(Application.ExecutablePath).StartsWith("Desinstalar", StringComparison.OrdinalIgnoreCase)) o.Quitar = true;
            for (int i = 0; i < a.Length; i++) switch (a[i])
                {
                    case "--adaptar": o.Adaptar = true; break;          // lo usa el mod cuando el juego cambia de versión
                    case "--actualizar": o.Actualizar = true; break;    // lo usa el mod, junto con --adaptar, cuando hay una versión nueva suya
                    case "--instalar": o.Directo = true; break;         // sin preguntas; lo usa al pedir permisos
                    case "--idioma": Tx.Ingles = a[++i] != "es"; break; // si no se dice, el de Windows
                    case "--vortex": o.Vortex = true; break;
                    case "--quitar": o.Quitar = true; break;            // desinstalar; con --con-smapi, también SMAPI
                    case "--con-smapi": o.ConSmapi = true; break;
                    case "--juego": o.Juego = a[++i].TrimEnd('\\', '"'); break;
                    case "--tienda": o.Tienda = (Tienda)Enum.Parse(typeof(Tienda), a[++i], true); break;
                    case "--origen": o.Origen = a[++i]; break;          // un GranjaEnVivo.zip de este PC, para probar antes de publicar
                    case "--registro": o.Registro = a[++i]; break;      // sin ventana: escribe ahí lo que ha hecho
                }
            if ((o.Adaptar || o.Directo) && o.Juego == null) o.Juego = Tiendas.Buscar(o.Tienda);
            return o;
        }
        public static string Escribir(Tienda t, Motor m) { return (m.Adaptando ? "--adaptar" : "--instalar") + (m.Actualizando ? " --actualizar" : "") + (m.ConVortex ? " --vortex" : "") + " --idioma " + Tx.Codigo + " --tienda " + t + " --juego \"" + m.Juego + "\"" + (File.Exists(m.Origen) ? " --origen \"" + m.Origen + "\"" : ""); }
    }

    static class Program
    {
        public static bool EsAdministrador() { using (WindowsIdentity i = WindowsIdentity.GetCurrent()) return new WindowsPrincipal(i).IsInRole(WindowsBuiltInRole.Administrator); }

        [STAThread]
        static int Main(string[] a)
        {
            Opciones o;
            try { o = Opciones.Leer(a); } catch (Exception) { MessageBox.Show(Tx.T("Opciones no válidas.", "Invalid options."), "Granja en vivo"); return 2; }
            if ((o.Adaptar || o.Directo) && !Tiendas.EsJuego(o.Juego)) { if (o.Registro != null) File.WriteAllText(o.Registro, Tx.T("No encuentro el juego", "Game not found")); else MessageBox.Show(Tx.T("No encuentro Stardew Valley. Abre el instalador con doble clic.", "Stardew Valley was not found. Open the installer with a double click."), "Granja en vivo"); return 1; }
            if (o.Registro != null && o.Quitar)
            {
                if (!Tiendas.EsJuego(o.Juego)) { File.WriteAllText(o.Registro, Tx.T("No encuentro el juego", "Game not found")); return 1; }
                var q = new Quitar(o.Juego); q.Hacer(o.ConSmapi); foreach (string n in q.Notas) q.Registro.AppendLine("NOTA " + n);
                File.WriteAllText(o.Registro, q.Registro.ToString()); return 0;
            }
            if (o.Registro != null)
            {
                var m = new Motor { Juego = o.Juego, Adaptando = o.Adaptar, ConVortex = o.Vortex, Actualizando = o.Actualizar }; if (o.Origen != null) m.Origen = o.Origen; int r = 0;
                m.Paso = m.Anotar;
                try { m.Instalar(); } catch (Exception e) { m.Anotar("ERROR " + (e is Aviso ? e.Message : e.ToString())); r = 1; }
                foreach (string n in m.Notas) m.Anotar("NOTA " + n);
                File.WriteAllText(o.Registro, m.Registro.ToString()); return r;
            }
            // Abierto desde dentro del zip, Windows solo extrae este archivo y faltaría todo lo demás
            if (!o.Quitar && Motor.FaltanArchivos) { MessageBox.Show(Motor.AvisoFaltan, "Granja en vivo", MessageBoxButtons.OK, MessageBoxIcon.Warning); return 2; }
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Ventana(o)); return 0;
        }
    }
}
