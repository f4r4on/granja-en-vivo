using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace InstaladorGranja
{
    public class Aviso : Exception { public Aviso(string m) : base(m) { } }

    /// <summary>Hace la instalación. No sabe nada de la ventana: informa con Paso y Avance.</summary>
    public class Motor
    {
        /// <summary>Versión del juego para la que están escritas la guía y las lecturas del mod.</summary>
        public const string Referencia = "1.6.15", Minima = "1.6.0";
        public const string Web = "https://github.com/f4r4on/granja-en-vivo";
        // Herramientas temporales: se usan para crear la guía y se borran al acabar. La huella evita ejecutar algo distinto de lo publicado.
        private const string NodeUrl = "https://nodejs.org/dist/v22.24.0/node-v22.24.0-win-x64.zip", NodeSha256 = "4263b6f719b291ceec663d4416100e745429f3981e76eb97d362409e635e3366";
        private const string NetUrl = "https://builds.dotnet.microsoft.com/dotnet/Runtime/8.0.34/dotnet-runtime-8.0.34-win-x64.zip", NetSha512 = "d86d165a29dcdb71df23dd150a3fc5db6386fa55da5cb18c0c22889a0dab5071a3a2d852572e6cebfecf12b489870ac76243ae35665a746ed5b1011e7c68979d";
        private const string SmapiFijo = "4.5.2";
        private static readonly string[] Datos = { "config.json", "guardado.js", "acceso-directo-creado.txt", "partidas" };

        public string Juego, Origen = Web + "/releases/latest/download/GranjaEnVivo.zip";
        /// <summary>Adaptando: lo abre el mod, sin tocar SMAPI. Actualizando: además, solo interesa si se consigue la versión nueva. Relevo: ya es el instalador más nuevo.</summary>
        public bool ConVortex, Adaptando, Actualizando, Relevo;
        public Action<string> Paso = delegate { };
        public Action<double> Avance = delegate { };
        public readonly List<string> Notas = new List<string>();
        public readonly StringBuilder Registro = new StringBuilder();
        public string VersionMod = "";
        private string tmp;

        // Son dos programas distintos (publicar.ps1 compila uno con SIN_CONEXION): el normal nunca mira la carpeta «archivos» y el otro nunca usa internet
#if SIN_CONEXION
        public static readonly bool SinConexion = true;
#else
        public static readonly bool SinConexion = false;
#endif
        /// <summary>Lo que acompaña a la versión sin conexión.</summary>
        public static readonly string Archivos = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "archivos");
        public static bool FaltanArchivos { get { return SinConexion && !File.Exists(Path.Combine(Archivos, NombreMod)); } }
        public const string AvisoFaltan = "Falta la carpeta «archivos».\n\nHaz clic derecho en el zip, elige «Extraer todo» y abre el instalador desde la carpeta extraída.";
        /// <summary>Las herramientas se guardan aquí: así una versión nueva del mod son solo unos KB, y adaptarse al juego no necesita internet.</summary>
        public static readonly string Reserva = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GranjaEnVivo", "herramientas");
        public static bool HayReserva { get { return File.Exists(Path.Combine(Reserva, Nombre(NodeUrl))) && File.Exists(Path.Combine(Reserva, Nombre(NetUrl))); } }
        private const string NombreMod = "GranjaEnVivo.zip";
        private static string Nombre(string url) { return url.Substring(url.LastIndexOf('/') + 1); }

        public string VersionJuego { get { return Version3.DeArchivo(Path.Combine(this.Juego, "Stardew Valley.dll")); } }
        public string CarpetaMod { get { return Path.Combine(this.Juego, "Mods", "GranjaEnVivo"); } }
        public string VersionSmapi { get { string f = Path.Combine(this.Juego, "StardewModdingAPI.dll"); return File.Exists(f) ? Version3.DeArchivo(Real(f)) : null; } }
        public static bool Soportada(string version) { return Version3.Comparar(version, Minima) >= 0; }

        public bool SePuedeEscribir()
        {
            try { string f = Path.Combine(this.Juego, "granja-prueba.tmp"); File.WriteAllText(f, ""); File.Delete(f); return true; } catch (UnauthorizedAccessException) { return false; } catch (IOException) { return false; }
        }

        public void Instalar()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12; ServicePointManager.DefaultConnectionLimit = 8;
            string version = this.VersionJuego;
            if (!Soportada(version)) throw new Aviso("Tienes Stardew Valley " + version + ". El mod necesita la " + Minima + " o posterior: actualiza el juego y vuelve a abrir el instalador.");
            this.tmp = Path.Combine(Path.GetTempPath(), "GranjaEnVivo-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(this.tmp);
            try
            {
                this.Anotar("Juego " + version + " en " + this.Juego);
                if (this.Descargar(version)) return;
                string obra = Path.Combine(this.tmp, "mod"), dist = Path.Combine(obra, "dist", "GranjaEnVivo");
                this.Avance(.55);
                bool otra = Version3.Comparar(version, Referencia) != 0;
                if (otra) this.Convertir(obra, dist, version);
                this.Avance(.62); this.Paso("Creando la guía con los datos de tu juego…");
                try { this.Guia(obra, version); }
                catch (Exception e)
                {
                    // El mod sirve igual sin la guía: se instala con el panel básico y se dice
                    this.Anotar("La guía falló: " + e.Message);
                    string anterior = Path.Combine(this.CarpetaMod, "panel.html"), panel = Path.Combine(dist, "panel.html");
                    if (File.Exists(anterior)) { File.Copy(anterior, panel, true); this.Notas.Add("No se ha podido rehacer la guía para la " + version + ". Conservas la que tenías; el panel en directo funciona."); }
                    else { File.Copy(Path.Combine(obra, "web", "basico.html"), panel, true); this.Notas.Add("No se ha podido crear la guía para la " + version + ". Tienes un panel básico con tu partida en directo."); }
                    if (this.Adaptando) throw; // se volverá a intentar en el próximo arranque
                }
                this.Avance(.9); this.Paso("Copiando el mod…");
                File.WriteAllText(Path.Combine(dist, "version.txt"), version);
                if (!File.Exists(Path.Combine(dist, "Actualizar.exe"))) File.Copy(Assembly.GetExecutingAssembly().Location, Path.Combine(dist, "Actualizar.exe"));
                this.VersionMod = Regex.Match(File.ReadAllText(Path.Combine(dist, "manifest.json")), "\"Version\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
                if (this.ConVortex) this.AVortex(dist); else Copiar(dist, this.CarpetaMod);
                this.Avance(1); this.Paso("Listo"); this.Anotar("Instalado el mod " + this.VersionMod);
            }
            finally { try { Directory.Delete(this.tmp, true); } catch (Exception) { } }
        }

        // ---------- Descargas ----------
        /// <returns>true si la versión descargada trae un instalador más nuevo y ha terminado él la instalación.</returns>
        private bool Descargar(string version)
        {
            this.Paso(SinConexion ? "Preparando el mod…" : "Descargando la última versión del mod…");
            string mod = Path.Combine(this.tmp, "mod.zip");
            string obra = Path.Combine(this.tmp, "mod");
            if (File.Exists(this.Origen)) File.Copy(this.Origen, mod); else this.ElMod(mod);
            Descomprimir(mod, obra, null);
            if (!File.Exists(Path.Combine(obra, "dist", "GranjaEnVivo", "GranjaEnVivo.dll"))) throw new Aviso("El archivo del mod descargado no está completo. Vuelve a intentarlo.");
            this.Avance(.05);
            if (this.Relevar(Path.Combine(obra, "dist", "GranjaEnVivo", "Actualizar.exe"), mod)) return true;

            string smapi = this.Adaptando ? null : this.QueSmapi(version);
            this.Paso((SinConexion || HayReserva && smapi == null ? "Preparando" : "Descargando") + " las herramientas para crear la guía" + (smapi != null ? " y SMAPI" : "") + "…");
            var partes = new double[3]; object llave = new object();
            Func<int, Action<double>> parte = i => p => { lock (llave) { partes[i] = p; this.Avance(.05 + .4 * (smapi == null ? (partes[0] + partes[1]) / 2 : partes.Sum() / 3)); } };
            var t = new List<Task>
            {
                Task.Run(() => { string z = Path.Combine(this.tmp, "node.zip"); this.Conseguir(NodeUrl, z, NodeSha256, parte(0)); Descomprimir(z, Path.Combine(this.tmp, "node"), n => n.EndsWith("/node.exe")); }),
                Task.Run(() => { string z = Path.Combine(this.tmp, "net.zip"); this.Conseguir(NetUrl, z, NetSha512, parte(1)); Descomprimir(z, Path.Combine(this.tmp, "net"), null); })
            };
            if (smapi != null) t.Add(Task.Run(() => { string z = Path.Combine(this.tmp, "smapi.zip"); this.Conseguir("https://github.com/Pathoschild/SMAPI/releases/download/" + smapi + "/SMAPI-" + smapi + "-installer.zip", z, null, parte(2)); Descomprimir(z, Path.Combine(this.tmp, "smapi"), null); }));
            try { Task.WaitAll(t.ToArray()); } catch (AggregateException e) { throw e.InnerException is Aviso ? e.InnerException : new Aviso("No se ha podido descargar todo: " + e.InnerException.Message); }
            this.Avance(.47);
            if (smapi != null) this.InstalarSmapi(smapi);
            return false;
        }

        /// <summary>El mod: de la carpeta «archivos», o la última versión publicada. Sin internet vale la última que se descargó, salvo que se quiera actualizar.</summary>
        private void ElMod(string destino)
        {
            if (FaltanArchivos) throw new Aviso(AvisoFaltan);
            string guardado = Path.Combine(Reserva, NombreMod);
            if (SinConexion) File.Copy(Path.Combine(Archivos, NombreMod), destino);
            else
                try { this.Bajar(this.Origen, destino, null, null); }
                catch (Aviso)
                {
                    if (this.Actualizando || !File.Exists(guardado)) throw;
                    File.Copy(guardado, destino, true); this.Anotar("Sin conexión: se usa el mod guardado");
                    this.Notas.Add("No hay conexión: he usado la última versión del mod que se descargó en este PC.");
                }
            this.Guardar(destino, NombreMod);
        }

        /// <summary>Un archivo que no cambia nunca: de «archivos», de la reserva o de internet, por ese orden.</summary>
        private void Conseguir(string url, string destino, string huella, Action<double> avance)
        {
            string n = Nombre(url);
            foreach (string c in SinConexion ? new[] { Archivos, Reserva } : new[] { Reserva })
            {
                string f = Path.Combine(c, n); if (!File.Exists(f)) continue;
                File.Copy(f, destino, true);
                if (huella != null && !Coincide(destino, huella)) { this.Anotar("No coincide con el original: " + f); continue; }
                this.Anotar("Usado " + f); if (huella != null && c == Archivos) this.Guardar(destino, n); return;
            }
            if (SinConexion) throw new Aviso("Falta un archivo en esta versión sin conexión, o está dañado: " + n + ".\n\nDescárgalo en otro equipo y déjalo en la carpeta «archivos», junto al instalador:\n" + url);
            this.Bajar(url, destino, huella, avance); if (huella != null) this.Guardar(destino, n);
        }

        /// <summary>Si no se puede guardar no pasa nada: la próxima vez se descarga.</summary>
        private void Guardar(string f, string nombre)
        {
            try
            {
                Directory.CreateDirectory(Reserva); string d = Path.Combine(Reserva, nombre), t = d + "." + Guid.NewGuid().ToString("N") + ".tmp";
                File.Copy(f, t); File.Delete(d); File.Move(t, d);
                var valen = new[] { NombreMod, Nombre(NodeUrl), Nombre(NetUrl) };
                foreach (string v in Directory.GetFiles(Reserva, "*.zip")) if (!valen.Contains(Path.GetFileName(v))) File.Delete(v);
            }
            catch (Exception e) { this.Anotar("No se ha guardado " + nombre + ": " + e.Message); }
        }

        /// <summary>Si el mod descargado trae un instalador más nuevo que este, instala él: así este archivo sirve siempre.</summary>
        private bool Relevar(string nuevo, string mod)
        {
            if (this.Relevo || !File.Exists(nuevo) || Version3.Comparar(Version3.DeArchivo(nuevo), Version3.DeArchivo(Assembly.GetExecutingAssembly().Location)) <= 0) return false;
            string reg = Path.Combine(this.tmp, "relevo.txt");
            this.Avance(.1); this.Paso("Instalando la versión " + Version3.DeArchivo(nuevo) + "…"); this.Anotar("Sigue el instalador " + Version3.DeArchivo(nuevo));
            string args = (this.Adaptando ? "--adaptar" : "--instalar") + (this.ConVortex ? " --vortex" : "") + " --relevo --juego \"" + this.Juego + "\" --origen \"" + mod + "\" --registro \"" + reg + "\"";
            using (Process p = Process.Start(new ProcessStartInfo(nuevo, args) { UseShellExecute = false }))
            {
                double v = .1; while (!p.WaitForExit(1000)) this.Avance(v = Math.Min(.95, v + .01));
                string[] l = File.Exists(reg) ? File.ReadAllLines(reg) : new string[0];
                foreach (string s in l) if (s.StartsWith("NOTA ")) this.Notas.Add(s.Substring(5)); else this.Anotar("  " + s);
                if (p.ExitCode != 0) { string m = l.LastOrDefault(s => s.StartsWith("ERROR ")); throw new Aviso(m == null ? "No ha terminado el instalador de la versión nueva." : m.Substring(6)); }
            }
            this.VersionMod = Version3.DeArchivo(nuevo); this.Avance(1); this.Paso("Listo"); return true;
        }

        private void Bajar(string url, string destino, string huella, Action<double> avance)
        {
            if (SinConexion) throw new Aviso("Esta versión no usa internet.");
            for (int intento = 1; ; intento++)
                try
                {
                    var r = (HttpWebRequest)WebRequest.Create(url); r.UserAgent = "GranjaEnVivo-Instalador"; r.Timeout = 30000; r.ReadWriteTimeout = 60000;
                    using (var p = (HttpWebResponse)r.GetResponse()) using (Stream e = p.GetResponseStream()) using (FileStream s = File.Create(destino))
                    {
                        var b = new byte[81920]; long total = p.ContentLength, van = 0; int n;
                        while ((n = e.Read(b, 0, b.Length)) > 0) { s.Write(b, 0, n); van += n; if (avance != null && total > 0) avance((double)van / total); }
                        if (total > 0 && van != total) throw new IOException("descarga incompleta");
                    }
                    if (huella != null && !Coincide(destino, huella)) throw new IOException("el archivo no coincide con el original");
                    this.Anotar("Descargado " + url); return;
                }
                catch (Exception x)
                {
                    this.Anotar("Intento " + intento + " de " + url + ": " + x.Message);
                    if (intento == 3) throw new Aviso("No se ha podido descargar " + new Uri(url).Host + ". Comprueba tu conexión a internet y vuelve a intentarlo.\n\n" + x.Message);
                    System.Threading.Thread.Sleep(1500 * intento);
                }
        }

        private static bool Coincide(string f, string huella) { return Huella(f, huella.Length == 64 ? (HashAlgorithm)SHA256.Create() : SHA512.Create()).Equals(huella, StringComparison.OrdinalIgnoreCase); }
        private static string Huella(string f, HashAlgorithm h) { using (h) using (FileStream s = File.OpenRead(f)) return BitConverter.ToString(h.ComputeHash(s)).Replace("-", ""); }

        private static void Descomprimir(string zip, string destino, Func<string, bool> cuales)
        {
            string raiz = Path.GetFullPath(destino) + Path.DirectorySeparatorChar;
            using (ZipArchive z = ZipFile.OpenRead(zip))
                foreach (ZipArchiveEntry e in z.Entries)
                {
                    if (e.Name == "" || cuales != null && !cuales(e.FullName)) continue;
                    string f = Path.GetFullPath(Path.Combine(raiz, cuales != null ? e.Name : e.FullName));
                    if (!f.StartsWith(raiz, StringComparison.OrdinalIgnoreCase)) throw new Aviso("El archivo descargado no es válido.");
                    Directory.CreateDirectory(Path.GetDirectoryName(f)); e.ExtractToFile(f, true);
                }
        }

        // ---------- SMAPI ----------
        /// <summary>La versión de SMAPI que hay que instalar, o null si la que hay sirve.</summary>
        public string QueSmapi(string version)
        {
            string hay = this.VersionSmapi, hace = SmapiPara(version);
            if (hay != null && Version3.Comparar(version, Referencia) <= 0) return SmapiSirve(hay, version) ? null : EsEnlace(Path.Combine(this.Juego, "StardewModdingAPI.dll")) ? this.EnVortex(hace) : hace;
            if (Version3.Comparar(version, "1.6.14") >= 0) hace = this.UltimoSmapi() ?? hace;
            if (hay == null) return hace;
            if (Version3.Comparar(hay, hace) >= 0) return null;
            return EsEnlace(Path.Combine(this.Juego, "StardewModdingAPI.dll")) ? this.EnVortex(hace) : hace;
        }

        private string EnVortex(string hace) { this.Notas.Add("Tu SMAPI lo gestiona Vortex: ponlo en la versión " + hace + " desde Vortex."); return null; }

        // Primera y última versión de SMAPI para cada tramo del juego, según el mínimo que declara cada una
        public static string SmapiPara(string v) { return Version3.Comparar(v, "1.6.14") >= 0 ? SmapiFijo : Version3.Comparar(v, "1.6.10") >= 0 ? "4.1.6" : Version3.Comparar(v, "1.6.9") >= 0 ? "4.1.1" : Version3.Comparar(v, "1.6.4") >= 0 ? "4.0.8" : "4.0.6"; }
        public static bool SmapiSirve(string smapi, string v) { return Version3.Comparar(smapi, "4.0.0") >= 0 && (Version3.Comparar(v, "1.6.14") >= 0 ? Version3.Comparar(smapi, "4.1.7") >= 0 : Version3.Comparar(smapi, SmapiPara(v)) <= 0); }

        private string UltimoSmapi()
        {
            if (SinConexion) return null;
            try
            {
                string f = Path.Combine(this.tmp, "smapi.json"); this.Bajar("https://api.github.com/repos/Pathoschild/SMAPI/releases/latest", f, null, null);
                Match m = Regex.Match(File.ReadAllText(f), "\"tag_name\"\\s*:\\s*\"(\\d+\\.\\d+\\.\\d+)\""); return m.Success ? m.Groups[1].Value : null;
            }
            catch (Exception) { return null; }
        }

        private void InstalarSmapi(string v)
        {
            this.Paso("Instalando SMAPI " + v + "…");
            string exe = Directory.GetFiles(Path.Combine(this.tmp, "smapi"), "SMAPI.Installer.exe", SearchOption.AllDirectories).FirstOrDefault();
            if (exe == null) throw new Aviso("El instalador de SMAPI no contiene lo esperado. Instálalo desde https://smapi.io y vuelve a abrir este instalador.");
            // Necesita una consola de verdad (sin ella falla), así que se le da una oculta
            var i = new ProcessStartInfo(exe, "--install --no-prompt --game-path \"" + this.Juego + "\"") { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden };
            using (Process p = Process.Start(i)) if (!p.WaitForExit(120000)) { this.Anotar("El instalador de SMAPI no termina"); try { p.Kill(); } catch (Exception) { } }
            if (this.VersionSmapi == null || !File.Exists(Path.Combine(this.Juego, "StardewModdingAPI.exe"))) { throw new Aviso("No se ha podido instalar SMAPI. Instálalo desde https://smapi.io y vuelve a abrir este instalador."); }
        }

        // ---------- Adaptar a otra versión del juego ----------
        /// <summary>
        /// Vuelve a compilar contra el juego instalado la parte que lo lee: así encaja aunque hayan cambiado sus clases por dentro.
        /// Si algo ya no existe no se puede compilar, y se usa la ya compilada, que al ejecutarse se salta solo lo que falte.
        /// </summary>
        private void Convertir(string obra, string dist, string version)
        {
            this.Paso("Adaptando el mod a Stardew Valley " + version + "…");
            string csc = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Microsoft.NET\Framework64\v4.0.30319\csc.exe"), salida = Path.Combine(this.tmp, "GranjaEnVivo.Juego.dll");
            try
            {
                var l = new StringBuilder("/nologo /nostdlib /optimize /target:library /nowarn:1701,1702 \"/out:" + salida + "\"\r\n");
                foreach (string d in Directory.GetFiles(this.Juego, "*.dll")) { string n = Path.GetFileName(d); if (Regex.IsMatch(n, @"^(System\.|Microsoft\.Win32|netstandard|MonoGame\.Framework|Stardew Valley|StardewValley\.GameData|xTile|Lidgren|StardewModdingAPI\.dll)") && !Regex.IsMatch(n, "Native|VisualBasic")) l.AppendLine("\"/r:" + d + "\""); }
                foreach (string c in Directory.GetFiles(Path.Combine(obra, "juego"), "*.cs")) l.AppendLine("\"" + c + "\"");
                string rsp = Path.Combine(this.tmp, "csc.rsp"); File.WriteAllText(rsp, l.ToString(), new UTF8Encoding(true));
                string s = this.Ejecutar(csc, "/noconfig \"@" + rsp + "\"", this.tmp, 120, true);
                File.Copy(salida, Path.Combine(dist, "GranjaEnVivo.Juego.dll"), true); this.Anotar("Compilado para la " + version);
            }
            catch (Exception e)
            {
                this.Anotar("No se pudo compilar para la " + version + ", se usa la parte ya compilada. " + e.Message);
                this.Notas.Add("Tu versión del juego (" + version + ") no tiene algo que el mod usa: esa parte del panel dirá «No se ha podido leer». El resto funciona.");
            }
        }

        private void Guia(string obra, string version)
        {
            string g = Path.Combine(obra, "generador-guia"), t = Path.Combine(g, "trabajo"), node = Path.Combine(this.tmp, "node", "node.exe");
            foreach (string d in new[] { "json", "tex", "view" }) Directory.CreateDirectory(Path.Combine(t, d));
            foreach (string f in new[] { "MonoGame.Framework.dll", "StardewValley.GameData.dll" }) File.Copy(Path.Combine(this.Juego, f), Path.Combine(t, f), true);
            foreach (string f in Directory.GetFiles(g)) if (!f.EndsWith("lista.txt")) File.Copy(f, Path.Combine(t, Path.GetFileName(f)), true);
            this.Anotar(this.Ejecutar(Path.Combine(this.tmp, "net", "dotnet.exe"), "Extraer.dll \"" + Path.Combine(this.Juego, "Content") + "\" \"" + t + "\" \"" + Path.Combine(g, "lista.txt") + "\"", t, 180, true));
            this.Avance(.72); this.Ejecutar(node, "medidas.js", t, 120, true);
            this.Avance(.76); string s = this.Ejecutar(node, "build.js", t, 180, true);
            foreach (Match m in Regex.Matches(s, "OMITIDO.*|logro (sin guía|que ya no existe).*")) this.Anotar(m.Value.Trim());
            this.Avance(.85); this.Ejecutar(node, "empaquetar.js " + version + " \"" + Path.Combine(t, "index.html") + "\"", t, 60, true);
            this.Ejecutar(node, "\"" + Path.Combine(obra, "web", "crear-panel.js") + "\" \"" + Path.Combine(t, "index.html") + "\"", obra, 60, true);
        }

        private string Ejecutar(string exe, string args, string carpeta, int segundos, bool exigir)
        {
            var i = new ProcessStartInfo(exe, args) { WorkingDirectory = carpeta, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
            i.EnvironmentVariables["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"; i.EnvironmentVariables.Remove("NODE_OPTIONS");
            var s = new StringBuilder();
            using (var p = new Process { StartInfo = i })
            {
                DataReceivedEventHandler d = (o, e) => { if (e.Data != null) lock (s) s.AppendLine(e.Data); };
                p.OutputDataReceived += d; p.ErrorDataReceived += d; p.Start(); p.StandardInput.Close(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
                if (!p.WaitForExit(segundos * 1000)) { try { p.Kill(); } catch (Exception) { } throw new Exception(Path.GetFileName(exe) + " no termina"); }
                p.WaitForExit(); string r; lock (s) r = s.ToString();
                if (exigir && p.ExitCode != 0) { this.Anotar(r); throw new Exception(Path.GetFileName(exe) + " ha fallado: " + r.Substring(0, Math.Min(400, r.Length))); }
                return r;
            }
        }

        // ---------- Copiar ----------
        /// <summary>Lo que esté en uso (el juego abierto) se aparta con otro nombre; el mod lo borra al arrancar.</summary>
        public static void Copiar(string de, string a)
        {
            Directory.CreateDirectory(a);
            foreach (string f in Directory.GetFiles(de))
            {
                string d = Path.Combine(a, Path.GetFileName(f));
                try { File.Copy(f, d, true); }
                catch (Exception e)
                {
                    if (!(e is IOException) && !(e is UnauthorizedAccessException) || !File.Exists(d)) throw;
                    File.Move(d, d + "." + DateTime.Now.Ticks + ".viejo"); File.Copy(f, d);
                }
            }
        }

        private void AVortex(string dist)
        {
            string vortex = Tiendas.Vortex(); if (vortex == null) throw new Aviso("No encuentro Vortex en este PC.");
            string zip = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GranjaEnVivo", "Granja en vivo " + this.VersionMod + ".zip");
            Directory.CreateDirectory(Path.GetDirectoryName(zip)); File.Delete(zip);
            ZipFile.CreateFromDirectory(dist, zip, CompressionLevel.Optimal, true);
            // Una instalación directa anterior chocaría con la de Vortex: se quitan sus programas y se dejan los datos del jugador
            if (Directory.Exists(this.CarpetaMod)) foreach (string f in Directory.GetFiles(this.CarpetaMod)) if (!Datos.Contains(Path.GetFileName(f)) && !EsEnlace(f)) File.Delete(f);
            this.Paso("Pasando el mod a Vortex…");
            Process.Start(new ProcessStartInfo(vortex, "--game stardewvalley --install-archive \"" + zip + "\"") { UseShellExecute = false });
            this.Notas.Add("Termina en Vortex: cuando aparezca «Granja en vivo», pulsa Activar y después Implementar mods.");
        }

        public static bool EsEnlace(string f) { return (File.GetAttributes(f) & FileAttributes.ReparsePoint) != 0; }
        /// <summary>FileVersionInfo sigue los enlaces por su cuenta; se deja aparte por si un enlace está roto.</summary>
        private static string Real(string f) { return f; }

        public void Anotar(string s) { lock (this.Registro) this.Registro.AppendLine(s); }
    }
}
