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
        public Config() { this.AdaptarAlJuego = true; this.ActualizarSolo = true; this.Puerto = 8732; this.AbrirPanel = true; this.BotonesEnElJuego = true; this.AvisosEnElJuego = true; this.HoraRecordatorio = 1800; }
    }

    public class ModEntry : Mod
    {
        private const string SinPartida = "{\"listo\":false}", SinLectura = "{\"listo\":false,\"error\":true}";
        private Config config;
        private Servidor servidor;
        private Guardado guardado;
        /// <summary>null si no se pudo cargar la parte que lee el juego.</summary>
        private Juego juego;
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
            this.config = helper.ReadConfig<Config>();
            this.guardado = new Guardado(helper.DirectoryPath, Constants.SavesPath);
            this.Intentar("comprobar la versión del juego", delegate
            {
                Actualizador.Limpiar(helper.DirectoryPath);
                string nueva = this.config.AdaptarAlJuego ? Actualizador.HaceFalta(helper.DirectoryPath, Actualizador.VersionJuego(Constants.GamePath)) : null;
                // Adaptarse ya descarga la última versión del mod, así que no se hacen las dos cosas a la vez
                if (nueva == null) { if (this.config.ActualizarSolo) this.BuscarVersion(helper.DirectoryPath, Constants.GamePath); return; }
                this.Monitor.Log("El juego ha cambiado a la versión " + nueva + ": se abre Actualizar.exe para adaptar la guía.", LogLevel.Info);
                Adaptar(helper.DirectoryPath, Constants.GamePath);
            });
            this.Intentar("reunir los guardados", this.guardado.Reunir);
            this.servidor = new Servidor(this.config.Puerto, Path.Combine(helper.DirectoryPath, "panel.html"), this.guardado.Archivo, this.Avisar);
            try
            {
                this.servidor.Iniciar();
                this.Monitor.Log("Panel en vivo: http://localhost:" + this.config.Puerto + "/", LogLevel.Info);
                if (this.config.AbrirPanel) this.AbrirSiHaceFalta();
            }
            catch (Exception e)
            {
                this.Monitor.Log("No se pudo abrir el panel en el puerto " + this.config.Puerto + ". Cambia Puerto en config.json. " + e.Message, LogLevel.Error);
            }
            this.Intentar("crear el acceso directo", delegate
            {
                string acceso = AccesoDirecto.CrearSiEsLaPrimeraVez(helper.DirectoryPath, Escritorio);
                if (acceso != null) this.Monitor.Log("Acceso directo creado: " + acceso, LogLevel.Info);
            });
            this.Intentar("cargar la parte que lee el juego", delegate { this.juego = new Juego(helper.DirectoryPath, this.Fallo); });
            if (this.juego == null) { this.servidor.Estado = SinLectura; return; } // quedan la guía y los guardados
            if (this.config.BotonesEnElJuego) this.Intentar("poner los botones", delegate { this.juego.Botones(helper, this.AbrirNavegador, this.Fallo); });
            helper.Events.GameLoop.OneSecondUpdateTicked += this.CadaSegundo;
            helper.Events.GameLoop.DayStarted += this.NuevoDia;
            helper.Events.GameLoop.TimeChanged += this.CambioHora;
            helper.Events.GameLoop.ReturnedToTitle += this.AlTitulo;
        }

        /// <summary>En otro hilo: sin internet tarda, y el arranque no debe esperar.</summary>
        private void BuscarVersion(string carpetaMod, string carpetaJuego)
        {
            var hilo = new Thread(delegate()
            {
                try
                {
                    string nueva = Actualizador.HayNueva(Actualizador.VersionMod(carpetaMod));
                    if (nueva == null || !Actualizador.PuedeActualizar(carpetaMod, nueva)) return;
                    this.Monitor.Log("Hay una versión nueva, la " + nueva + ". Se instala en segundo plano y se usará la próxima vez que abras el juego.", LogLevel.Info);
                    Renovar(carpetaMod, carpetaJuego);
                }
                catch (Exception e) { this.Monitor.Log("No se ha podido buscar una versión nueva: " + e.GetBaseException().Message, LogLevel.Trace); }
            });
            hilo.IsBackground = true; hilo.Start();
        }

        /// <summary>Si ya hay un panel abierto de antes, se reconecta solo en unos segundos y no se abre otro.</summary>
        private void AbrirSiHaceFalta()
        {
            var hilo = new Thread(delegate()
            {
                Thread.Sleep(4000);
                if (this.servidor.AlguienMira) return;
                this.AbrirNavegador();
            });
            hilo.IsBackground = true; hilo.Start();
        }

        /// <summary>En otro hilo, para que el juego no se pare mientras Windows abre el navegador.</summary>
        private void AbrirNavegador()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { Abrir("http://localhost:" + this.config.Puerto + "/"); }
                catch (Exception e) { this.Monitor.Log("No se pudo abrir el navegador: " + e.Message, LogLevel.Warn); }
            });
        }

        private void CadaSegundo(object s, OneSecondUpdateTickedEventArgs e)
        {
            if (Context.IsWorldReady && this.servidor.AlguienMira) this.Actualizar();
        }

        private void NuevoDia(object s, DayStartedEventArgs e)
        {
            // No se anota un estado a medias encima de un guardado bueno: si la lectura falla del todo, Actualizar devuelve false
            if (this.Actualizar()) this.Intentar("anotar el guardado", delegate { this.guardado.Anotar(this.juego.Partida(), this.servidor.Estado); });
            if (!this.config.AvisosEnElJuego) return;
            this.Intentar("avisar al empezar el día", delegate
            {
                int[] r = this.juego.Contar();
                if (r[0] > 0) this.juego.Mensaje("Tienes que regar " + r[0] + (r[0] == 1 ? " planta" : " plantas"));
                if (r[1] > 0) this.juego.Mensaje(r[1] == 1 ? "1 planta lista para recoger" : r[1] + " plantas listas para recoger");
            });
        }

        private void CambioHora(object s, TimeChangedEventArgs e)
        {
            if (!this.config.AvisosEnElJuego || this.config.HoraRecordatorio <= 0 || e.NewTime != this.config.HoraRecordatorio) return;
            this.Intentar("recordar el riego", delegate
            {
                int n = this.juego.Contar()[0];
                if (n > 0) this.juego.Mensaje((n == 1 ? "Queda 1 planta" : "Quedan " + n + " plantas") + " por regar");
            });
        }

        private void AlTitulo(object s, ReturnedToTitleEventArgs e) { this.servidor.Estado = SinPartida; }

        private bool Actualizar()
        {
            bool bien = false;
            this.Intentar("leer la partida", delegate { this.servidor.Estado = this.juego.Leer(); bien = true; });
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
            this.Monitor.Log("No funciona en esta versión o ha fallado: " + que + ". El resto sigue. " + e.GetType().Name + ": " + e.Message, LogLevel.Warn);
            this.Monitor.Log(e.ToString(), LogLevel.Trace);
        }

        private void Avisar(string m) { this.Monitor.Log("Panel: " + m, LogLevel.Debug); }
    }
}
