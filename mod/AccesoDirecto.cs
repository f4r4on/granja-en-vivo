using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace GranjaEnVivo
{
    /// <summary>Crea una sola vez el acceso directo del escritorio. Si después se borra, no vuelve a aparecer.</summary>
    public static class AccesoDirecto
    {
        public static string Nombre { get { return Idioma.T("Mi granja.lnk", "My farm.lnk"); } }

        /// <returns>La ruta creada, o null si no tocaba crearlo.</returns>
        public static string CrearSiEsLaPrimeraVez(string carpetaMod, string escritorio)
        {
            string marca = Path.Combine(carpetaMod, "acceso-directo-creado.txt"), programa = Path.Combine(carpetaMod, "Mi granja.exe");
            if (File.Exists(marca) || !File.Exists(programa) || !Directory.Exists(escritorio)) return null;
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return null;
            string ruta = Path.Combine(escritorio, Nombre);
            object shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
            object l = Llamar(shell, "CreateShortcut", BindingFlags.InvokeMethod, ruta);
            Llamar(l, "TargetPath", BindingFlags.SetProperty, programa);
            // Con Vortex el programa es un enlace a otra carpeta, y no sabría por su cuenta cuál es la del mod
            Llamar(l, "Arguments", BindingFlags.SetProperty, "\"" + carpetaMod.TrimEnd('\\', '/') + "\"");
            Llamar(l, "WorkingDirectory", BindingFlags.SetProperty, carpetaMod);
            Llamar(l, "Description", BindingFlags.SetProperty, Idioma.T("Tu granja: en directo si estás jugando, o el último guardado", "Your farm: live while you play, or your last save"));
            Llamar(l, "Save", BindingFlags.InvokeMethod);
            File.WriteAllText(marca, Idioma.T("El mod ya creó el acceso directo del escritorio. Borra este archivo para que lo cree otra vez.", "The mod already created the desktop shortcut. Delete this file to have it created again.") + "\r\n");
            return ruta;
        }

        private static object Llamar(object o, string miembro, BindingFlags que, params object[] args)
        {
            return o.GetType().InvokeMember(miembro, que, null, o, args);
        }
    }
}
