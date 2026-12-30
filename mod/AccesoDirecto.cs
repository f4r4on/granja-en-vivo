using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace GranjaEnVivo
{
    /// <summary>Crea una sola vez el acceso directo del escritorio. Si después se borra, no vuelve a aparecer.</summary>
    public static class AccesoDirecto
    {
        public static bool Windows { get { return RuntimeInformation.IsOSPlatform(OSPlatform.Windows); } }
        public static string Nombre { get { return Idioma.T("Mi granja", "My farm") + (Windows ? ".lnk" : ".app"); } }

        /// <returns>La ruta creada, o null si no tocaba crearlo.</returns>
        public static string CrearSiEsLaPrimeraVez(string carpetaMod, string escritorio)
        {
            string marca = Path.Combine(carpetaMod, "acceso-directo-creado.txt"), programa = Path.Combine(carpetaMod, Windows ? "Mi granja.exe" : "mi-granja.sh");
            if (File.Exists(marca) || !File.Exists(programa) || !Directory.Exists(escritorio)) return null;
            if (!Windows && !RuntimeInformation.IsOSPlatform(OSPlatform.OSX)) return null;
            string ruta = Path.Combine(escritorio, Nombre);
            if (Windows) CrearLnk(carpetaMod, programa, ruta); else CrearApp(carpetaMod, programa, ruta);
            File.WriteAllText(marca, Idioma.T("El mod ya creó el acceso directo del escritorio. Borra este archivo para que lo cree otra vez.", "The mod already created the desktop shortcut. Delete this file to have it created again.") + "\r\n");
            return ruta;
        }

        /// <summary>En macOS es una aplicación mínima. La primera vez, el sistema pide permiso para escribir en el escritorio.</summary>
        private static void CrearApp(string carpetaMod, string programa, string ruta)
        {
            var i = new ProcessStartInfo("/bin/bash") { UseShellExecute = false, RedirectStandardError = true };
            foreach (string a in new[] { programa, "--crear", carpetaMod, ruta }) i.ArgumentList.Add(a);
            using (Process p = Process.Start(i)) { string error = p.StandardError.ReadToEnd(); p.WaitForExit(); if (p.ExitCode != 0) throw new IOException(error.Trim()); }
        }

        private static void CrearLnk(string carpetaMod, string programa, string ruta)
        {
            object shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
            object l = Llamar(shell, "CreateShortcut", BindingFlags.InvokeMethod, ruta);
            Llamar(l, "TargetPath", BindingFlags.SetProperty, programa);
            // Con Vortex el programa es un enlace a otra carpeta, y no sabría por su cuenta cuál es la del mod
            Llamar(l, "Arguments", BindingFlags.SetProperty, "\"" + carpetaMod.TrimEnd('\\', '/') + "\"");
            Llamar(l, "WorkingDirectory", BindingFlags.SetProperty, carpetaMod);
            Llamar(l, "Description", BindingFlags.SetProperty, Idioma.T("Tu granja: en directo si estás jugando, o el último guardado", "Your farm: live while you play, or your last save"));
            Llamar(l, "Save", BindingFlags.InvokeMethod);
        }

        private static object Llamar(object o, string miembro, BindingFlags que, params object[] args)
        {
            return o.GetType().InvokeMember(miembro, que, null, o, args);
        }
    }
}
