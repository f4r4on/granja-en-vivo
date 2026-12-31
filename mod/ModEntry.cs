using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace GranjaEnVivo
{
    public class Config
    {
        public int Puerto { get; set; }
        /// <summary>Abrir el panel en el navegador al arrancar el juego.</summary>
        public bool AbrirPanel { get; set; }
        /// <summary>Botones del menú de inicio y del inventario.</summary>
        public bool BotonesEnElJuego { get; set; }
        public bool AvisosEnElJuego { get; set; }
        /// <summary>Hora del segundo aviso si queda algo por regar (formato del juego: 1800 = 18:00). 0 lo desactiva.</summary>
        public int HoraRecordatorio { get; set; }
        /// <summary>Rehacer la guía cuando el juego cambie de versión.</summary>
        public bool AdaptarAlJuego { get; set; }
        /// <summary>Al arrancar, mirar en GitHub si hay una versión nueva del mod e instalarla.</summary>
        public bool ActualizarSolo { get; set; }
        /// <summary>"es", "en" o "auto": el idioma del juego si es español, y si no inglés.</summary>
        public string Idioma { get; set; }
        public Config() { this.Idioma = "auto"; this.AdaptarAlJuego = true; this.ActualizarSolo = true; this.Puerto = 8732; this.AbrirPanel = true; this.BotonesEnElJuego = true; this.AvisosEnElJuego = true; this.HoraRecordatorio = 1800; }
    }

    public class ModEntry : Mod
    {
        private const string SinPartida = "{\"listo\":false}", SinLectura = "{\"listo\":false,\"error\":true}";
        private Config config;
        private IModHelper ayuda;
        private Servidor servidor;
        private Guardado guardado;
        /// <summary>null si no se pudo cargar la parte que lee el juego.</summary>
        private Juego juego;
        private OtrosMods otros;
        private readonly HashSet<string> avisados = new HashSet<string>();
        /// <summary>Cómo se abre una página. Las pruebas lo cambian para no abrir el navegador.</summary>
        public static Action<string> Abrir = delegate(string url) { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); };
        /// <summary>Las pruebas lo cambian para no tocar el escritorio.</summary>
        public static string Escritorio = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

        /// <summary>Las pruebas lo cambian para no abrir nada.</summary>
        public static Action<string, string> Adaptar = Actualizador.Lanzar;
        /// <summary>Igual, para las versiones nuevas del mod.</summary>
        public static Action<string, string> Renovar = delegate(string mod, string juego) { Actualizador.Lanzar(mod, juego, true); };

        public override void Entry(IModHelper helper)
        {
            this.ayuda = helper; this.config = helper.ReadConfig<Config>(); Idioma.Forzado = this.config.Idioma;
            this.Intentar("idioma", delegate { Idioma.Recordar(helper.DirectoryPath); });
            this.Intentar(Idioma.T("cargar la parte que lee el juego", "load the part that reads the game"), delegate { this.juego = new Juego(helper.DirectoryPath, this.Fallo); });
            if (this.juego != null) this.juego.Idioma(this.config.Idioma);
            this.guardado = new Guardado(helper.DirectoryPath, Constants.SavesPath);
            this.Intentar(Idioma.T("comprobar la versión del juego", "check the game version"), delegate
            {
                Actualizador.Limpiar(helper.DirectoryPath);
                string nueva = this.config.AdaptarAlJuego ? Actualizador.HaceFalta(helper.DirectoryPath, Actualizador.VersionJuego(Constants.GamePath)) : null;
                // Adaptarse ya descarga la última versión del mod, así que no se hacen las dos cosas a la vez
                if (nueva == null) { if (this.config.ActualizarSolo) this.BuscarVersion(helper.DirectoryPath, Constants.GamePath); return; }
                this.Monitor.Log(Idioma.T("El juego ha cambiado a la versión " + nueva + ": se adapta la guía en segundo plano.", "The game changed to version " + nueva + ": adapting the guide in the background."), LogLevel.Info);
                Adaptar(helper.DirectoryPath, Constants.GamePath);
            });
            this.Intentar(Idioma.T("reunir los guardados", "gather the saves"), this.guardado.Reunir);
            this.servidor = new Servidor(this.config.Puerto, helper.DirectoryPath, this.guardado.Archivo, this.Avisar);
            try
            {
                this.servidor.Iniciar();
                this.Monitor.Log(Idioma.T("Panel en vivo", "Live panel") + ": http://localhost:" + this.config.Puerto + "/", LogLevel.Info);
                this.abrirAlEmpezar = this.config.AbrirPanel;
            }
            catch (Exception e)
            {
                this.Monitor.Log(Idioma.T("No se pudo abrir el panel en el puerto " + this.config.Puerto + ". Cambia Puerto en config.json. ", "Could not open the panel on port " + this.config.Puerto + ". Change Puerto in config.json. ") + e.Message, LogLevel.Error);
            }
            helper.Events.GameLoop.OneSecondUpdateTicked += this.PrimerosSegundos;
            if (this.juego == null) { this.servidor.Estado = SinLectura; return; } // quedan la guía y los guardados
            if (this.config.BotonesEnElJuego) this.Intentar(Idioma.T("poner los botones", "add the buttons"), delegate { this.juego.Botones(helper, this.AbrirNavegador, this.Fallo); });
            this.otros = new OtrosMods(helper.DirectoryPath, this.juego);
            helper.Events.GameLoop.OneSecondUpdateTicked += this.CadaSegundo;
            helper.Events.GameLoop.DayStarted += this.NuevoDia;
            helper.Events.GameLoop.TimeChanged += this.CambioHora;
            helper.Events.GameLoop.ReturnedToTitle += this.AlTitulo;
        }

        private const int Espera = 5;
        private int segundos;
        private bool abrirAlEmpezar;

        /// <summary>El juego lee en qué idioma está un segundo después de empezar a funcionar: lo que depende de eso espera un poco más.</summary>
        private void PrimerosSegundos(object s, OneSecondUpdateTickedEventArgs e)
        {
            if (++this.segundos < Espera) return;
            this.ayuda.Events.GameLoop.OneSecondUpdateTicked -= this.PrimerosSegundos;
            if (this.juego != null) Idioma.DelJuego = delegate { return this.juego.Idioma(this.config.Idioma); };
            this.Intentar(Idioma.T("crear el acceso directo", "create the shortcut"), delegate
            {
                string acceso = AccesoDirecto.CrearSiEsLaPrimeraVez(this.ayuda.DirectoryPath, Escritorio);
                if (acceso != null) this.Monitor.Log(Idioma.T("Acceso directo creado: ", "Shortcut created: ") + acceso, LogLevel.Info);
            });
            this.AnotarIdioma();
            // Si ya hay un panel abierto de antes, a estas alturas se ha reconectado solo y no se abre otro
            if (this.abrirAlEmpezar && !this.servidor.AlguienMira) this.AbrirNavegador();
        }

        private void AnotarIdioma() { if (this.segundos >= Espera) this.Intentar(Idioma.T("anotar el idioma", "record the language"), delegate { Idioma.Anotar(this.ayuda.DirectoryPath); }); }

        /// <summary>En otro hilo: sin internet tarda, y el arranque no debe esperar.</summary>
        private void BuscarVersion(string carpetaMod, string carpetaJuego)
        {
            var hilo = new Thread(delegate()
            {
                try
                {
                    string nueva = Actualizador.HayNueva(Actualizador.VersionMod(carpetaMod));
                    if (nueva == null || !Actualizador.PuedeActualizar(carpetaMod, nueva)) return;
                    this.Monitor.Log(Idioma.T("Hay una versión nueva, la " + nueva + ". Se instala en segundo plano y se usará la próxima vez que abras el juego.", "There is a new version, " + nueva + ". It is being installed in the background and will be used the next time you open the game."), LogLevel.Info);
                    Renovar(carpetaMod, carpetaJuego);
                }
                catch (Exception e) { this.Monitor.Log(Idioma.T("No se ha podido buscar una versión nueva: ", "Could not check for a new version: ") + e.GetBaseException().Message, LogLevel.Trace); }
            });
            hilo.IsBackground = true; hilo.Start();
        }

        /// <summary>En otro hilo, para que el juego no se pare mientras el sistema abre el navegador.</summary>
        private void AbrirNavegador()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { Abrir("http://localhost:" + this.config.Puerto + "/"); }
                catch (Exception e) { this.Monitor.Log(Idioma.T("No se pudo abrir el navegador: ", "Could not open the browser: ") + e.Message, LogLevel.Warn); }
            });
        }

        private void CadaSegundo(object s, OneSecondUpdateTickedEventArgs e)
        {
            this.AnotarIdioma();
            if (!Context.IsWorldReady) return;
            this.Intentar(Idioma.T("reunir lo que añaden otros mods", "gather what other mods add"), this.otros.Seguir);
            if (this.servidor.AlguienMira) this.Actualizar();
        }

        private void NuevoDia(object s, DayStartedEventArgs e)
        {
            this.Intentar(Idioma.T("reunir lo que añaden otros mods", "gather what other mods add"), this.otros.Empezar);
            // No se anota un estado a medias encima de un guardado bueno: si la lectura falla del todo, Actualizar devuelve false
            if (this.Actualizar()) this.Intentar(Idioma.T("anotar el guardado", "record the save"), delegate { this.guardado.Anotar(this.juego.Partida(), this.servidor.Estado); });
            if (!this.config.AvisosEnElJuego) return;
            this.Intentar(Idioma.T("avisar al empezar el día", "show the start-of-day messages"), delegate
            {
                int[] r = this.juego.Contar();
                if (r[0] > 0) this.juego.Mensaje(Idioma.T("Tienes que regar " + r[0] + (r[0] == 1 ? " planta" : " plantas"), "You need to water " + r[0] + (r[0] == 1 ? " plant" : " plants")));
                if (r[1] > 0) this.juego.Mensaje(Idioma.T(r[1] == 1 ? "1 planta lista para recoger" : r[1] + " plantas listas para recoger", r[1] + (r[1] == 1 ? " plant" : " plants") + " ready to harvest"));
            });
        }

        private void CambioHora(object s, TimeChangedEventArgs e)
        {
            if (!this.config.AvisosEnElJuego || this.config.HoraRecordatorio <= 0 || e.NewTime != this.config.HoraRecordatorio) return;
            this.Intentar(Idioma.T("recordar el riego", "show the watering reminder"), delegate
            {
                int n = this.juego.Contar()[0];
                if (n > 0) this.juego.Mensaje(Idioma.T((n == 1 ? "Queda 1 planta" : "Quedan " + n + " plantas") + " por regar", n + (n == 1 ? " plant" : " plants") + " still to water"));
            });
        }

        private void AlTitulo(object s, ReturnedToTitleEventArgs e) { this.servidor.Estado = SinPartida; }

        private bool Actualizar()
        {
            bool bien = false;
            this.Intentar(Idioma.T("leer la partida", "read the save"), delegate { this.servidor.Estado = this.juego.Leer(); bien = true; });
            if (!bien) this.servidor.Estado = SinLectura;
            return bien;
        }

        /// <summary>Un fallo nunca debe afectar a la partida: se anota y se sigue.</summary>
        private void Intentar(string que, Action a)
        {
            try { a(); } catch (Exception e) { this.Fallo(que, e); }
        }

        /// <summary>Una sola vez por cada cosa, para no llenar el registro.</summary>
        private void Fallo(string que, Exception e)
        {
            if (!this.avisados.Add(que)) return;
            this.Monitor.Log(Idioma.T("No funciona en esta versión o ha fallado: " + que + ". El resto sigue. ", "Not working in this version, or failed: " + que + ". Everything else keeps running. ") + e.GetType().Name + ": " + e.Message, LogLevel.Warn);
            this.Monitor.Log(e.ToString(), LogLevel.Trace);
        }

        private void Avisar(string m) { this.Monitor.Log("Panel: " + m, LogLevel.Debug); }
    }
}
