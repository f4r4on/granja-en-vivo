using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace InstaladorGranja
{
    /// <summary>Asistente: tienda, comprobación del juego, forma de instalar, progreso y cómo abrir el juego.</summary>
    public class Ventana : Form
    {
        private static readonly Color Crema = Color.FromArgb(255, 246, 222), Marron = Color.FromArgb(74, 37, 8), Naranja = Color.FromArgb(178, 84, 20), Suave = Color.FromArgb(122, 74, 32);
        private readonly Motor motor = new Motor();
        private readonly Panel cuerpo = new Panel(), pie = new Panel();
        private readonly Label titulo = new Label();
        private readonly Button atras = new Button(), seguir = new Button();
        private Action alSeguir, alVolver;
        private Tienda tienda;
        private bool trabajando, quitando, conSmapi;
        private int y;

        public Ventana(Opciones o)
        {
            this.motor.Juego = o.Juego; this.motor.Adaptando = o.Adaptar; this.motor.Actualizando = o.Actualizar; this.motor.ConVortex = o.Vortex; this.tienda = o.Tienda; if (o.Origen != null) this.motor.Origen = o.Origen; this.quitando = o.Quitar; this.conSmapi = o.ConSmapi;
            this.SuspendLayout();
            this.AutoScaleDimensions = new SizeF(96, 96); this.AutoScaleMode = AutoScaleMode.Dpi; this.Font = new Font("Segoe UI", 10f);
            this.Rotular(); this.ClientSize = new Size(620, 470); this.FormBorderStyle = FormBorderStyle.FixedSingle; this.MaximizeBox = false; this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Crema; this.ForeColor = Marron; this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            var barra = new Panel { Bounds = new Rectangle(0, 0, 620, 70), BackColor = Naranja };
            barra.Controls.Add(new PictureBox { Image = new Icon(this.Icon, 48, 48).ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(18, 13, 44, 44) });
            this.titulo.Bounds = new Rectangle(74, 0, 530, 70); this.titulo.TextAlign = ContentAlignment.MiddleLeft; this.titulo.ForeColor = Color.White; this.titulo.Font = new Font("Segoe UI Semibold", 15f); barra.Controls.Add(this.titulo);
            this.cuerpo.Bounds = new Rectangle(28, 86, 564, 318); this.cuerpo.AutoScroll = true;
            this.pie.Bounds = new Rectangle(0, 412, 620, 58); this.pie.BackColor = Color.FromArgb(246, 227, 184);
            Boton(this.seguir, new Rectangle(462, 12, 136, 34), true); Boton(this.atras, new Rectangle(330, 12, 122, 34), false);
            this.seguir.Click += delegate { if (this.alSeguir != null) this.alSeguir(); }; this.atras.Click += delegate { if (this.alVolver != null) this.alVolver(); };
            this.pie.Controls.Add(this.seguir); this.pie.Controls.Add(this.atras); this.AcceptButton = this.seguir;
            this.Controls.Add(barra); this.Controls.Add(this.cuerpo); this.Controls.Add(this.pie);
            this.ResumeLayout(false); this.PerformAutoScale();
            this.FormClosing += delegate(object s, FormClosingEventArgs e) { if (this.trabajando && e.CloseReason == CloseReason.UserClosing && MessageBox.Show(this, Tx.T("La instalación no ha terminado. ¿Quieres salir?", "The installation has not finished. Do you want to quit?"), this.Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No) e.Cancel = true; };
            if (o.Actualizar) this.WindowState = FormWindowState.Minimized; // no debe taparle el juego a nadie
            if (!o.Quitar && (o.Directo || o.Adaptar)) this.Shown += delegate { this.Instalar(); }; else if (o.Quitar && o.Directo) this.Shown += delegate { this.HacerQuitar(); }; else this.PaginaTienda();
        }

        private void Rotular() { this.Text = (this.quitando ? Tx.T("Desinstalador de Granja en vivo", "Granja en vivo uninstaller") : Tx.T("Instalador de Granja en vivo", "Granja en vivo installer")) + (Motor.SinConexion ? Tx.T(" (sin conexión)", " (offline)") : ""); this.atras.Text = Tx.T("Atrás", "Back"); }

        // ---------- Piezas ----------
        private static void Boton(Button b, Rectangle r, bool principal)
        {
            b.Bounds = r; b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Naranja; b.FlatAppearance.BorderSize = 1; b.BackColor = principal ? Naranja : Color.White; b.ForeColor = principal ? Color.White : Marron; b.Cursor = Cursors.Hand; b.UseVisualStyleBackColor = false;
        }
        private int E(int v) { return (int)Math.Round(v * this.CurrentAutoScaleDimensions.Width / 96f); }
        private void Pagina(string t, string boton, Action si, Action no)
        {
            foreach (Control c in this.cuerpo.Controls.Cast<Control>().ToList()) c.Dispose();
            this.cuerpo.Controls.Clear(); this.titulo.Text = t; this.y = 0;
            this.alSeguir = si; this.alVolver = no; this.seguir.Text = boton; this.seguir.Visible = this.seguir.Enabled = si != null; this.atras.Visible = no != null;
        }
        private Label Texto(string t, bool fuerte = false, Color? color = null, int margen = 10)
        {
            var l = new Label { Text = t, AutoSize = true, MaximumSize = new Size(this.cuerpo.Width, 0), Location = new Point(0, this.y), ForeColor = color ?? Marron, UseMnemonic = false };
            if (fuerte) l.Font = new Font("Segoe UI Semibold", 11f);
            this.cuerpo.Controls.Add(l); this.y = l.Bottom + this.E(margen); return l;
        }
        private RadioButton Opcion(string t, string detalle, bool marcada, bool activa = true)
        {
            var r = new RadioButton { Text = t, Checked = marcada, Enabled = activa, AutoSize = true, Location = new Point(this.E(4), this.y), Font = new Font("Segoe UI Semibold", 11f), UseMnemonic = false };
            this.cuerpo.Controls.Add(r); this.y = r.Bottom;
            if (detalle != null) { var l = new Label { Text = detalle, AutoSize = true, MaximumSize = new Size(this.cuerpo.Width - this.E(24), 0), Location = new Point(this.E(22), this.y), ForeColor = Suave, UseMnemonic = false }; l.Click += delegate { if (activa) r.Checked = true; }; this.cuerpo.Controls.Add(l); this.y = l.Bottom; }
            this.y += this.E(10); return r;
        }
        private Button BotonAqui(string t, int ancho, Action a, int x = 0)
        {
            var b = new Button { Text = t }; Boton(b, new Rectangle(this.E(x), this.y, this.E(ancho), this.E(32)), false); b.Click += delegate { a(); }; this.cuerpo.Controls.Add(b); return b;
        }

        // ---------- 1. Tienda ----------
        private void PaginaTienda()
        {
            this.Pagina(Tx.T("¿En qué tienda tienes Stardew Valley?", "Which store is your Stardew Valley from?"), Tx.T("Siguiente", "Next"), null, null);
            Texto(this.quitando ? Tx.T("Voy a desinstalar el mod. Antes necesito encontrar el juego.", "I am going to uninstall the mod. First I need to find the game.") : Tx.T("Así encuentro el juego y te explico cómo abrirlo con el mod.", "This lets me find the game and explain how to open it with the mod."), false, Suave);
            var o = new[] { Opcion("Steam", null, this.tienda == Tienda.Steam), Opcion("GOG", null, this.tienda == Tienda.Gog), Opcion(Tx.T("Xbox o Game Pass", "Xbox or Game Pass"), null, this.tienda == Tienda.Xbox), Opcion(Tx.T("Otra, o prefiero elegir la carpeta", "Another one, or let me choose the folder"), null, this.tienda == Tienda.Otra) };
            this.alSeguir = delegate { this.tienda = (Tienda)Array.FindIndex(o, r => r.Checked); this.motor.Juego = Tiendas.Buscar(this.tienda); if (this.motor.Juego == null && !this.Elegir()) return; if (this.quitando) this.PaginaQuitar(); else this.PaginaJuego(); };
            BotonAqui(Tx.T("English", "Español"), 110, delegate { this.tienda = (Tienda)Math.Max(0, Array.FindIndex(o, r => r.Checked)); Tx.Ingles = !Tx.Ingles; this.Rotular(); this.PaginaTienda(); });
            BotonAqui(this.quitando ? Tx.T("Prefiero instalarlo", "Install it instead") : Tx.T("Desinstalar el mod…", "Uninstall the mod…"), 170, delegate { this.tienda = (Tienda)Math.Max(0, Array.FindIndex(o, r => r.Checked)); this.quitando = !this.quitando; this.Rotular(); this.PaginaTienda(); }, 120);
            this.seguir.Visible = this.seguir.Enabled = true;
        }

        private bool Elegir()
        {
            if (this.motor.Juego == null && this.tienda != Tienda.Otra) MessageBox.Show(this, Tx.T("No encuentro el juego de ", "I can't find the game from ") + Tiendas.Nombre(this.tienda) + Tx.T(". Elige su carpeta en la ventana siguiente: es la que contiene «Stardew Valley.dll».", ". Choose its folder in the next window: it is the one containing “Stardew Valley.dll”."), this.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            using (var d = new FolderBrowserDialog { Description = Tx.T("Carpeta donde está instalado Stardew Valley", "Folder where Stardew Valley is installed"), ShowNewFolderButton = false, SelectedPath = this.motor.Juego ?? "" })
                while (d.ShowDialog(this) == DialogResult.OK)
                {
                    string c = new[] { d.SelectedPath, Path.Combine(d.SelectedPath, "Stardew Valley"), Path.Combine(d.SelectedPath, "Content") }.FirstOrDefault(Tiendas.EsJuego);
                    if (c != null) { this.motor.Juego = c; return true; }
                    if (File.Exists(Path.Combine(d.SelectedPath, "Stardew Valley.exe"))) MessageBox.Show(this, Tx.T("Ese juego es anterior a la 1.6 y el mod no funciona con él. Actualízalo primero.", "That game is older than 1.6 and the mod does not work with it. Update it first."), this.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    else MessageBox.Show(this, Tx.T("Ahí no está Stardew Valley. Busca la carpeta que contiene «Stardew Valley.dll».", "Stardew Valley is not there. Look for the folder containing “Stardew Valley.dll”."), this.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            return false;
        }

        // ---------- 2. Versión ----------
        private void PaginaJuego()
        {
            string v = this.motor.VersionJuego, s = this.motor.VersionSmapi; int c = Version3.Comparar(v, Motor.Referencia); bool vale = Motor.Soportada(v);
            this.Pagina(Tx.T("Tu juego", "Your game"), Tx.T("Siguiente", "Next"), vale ? this.PaginaForma : (Action)null, this.PaginaTienda);
            Texto("Stardew Valley " + v, true, null, 2); Texto(this.motor.Juego, false, Suave, 14);
            if (!vale) Texto(Tx.T("El mod necesita la versión ", "The mod needs version ") + Motor.Minima + Tx.T(" o posterior: las anteriores guardan los datos de otra forma. Actualiza el juego y vuelve a abrir el instalador.", " or later: older ones store their data differently. Update the game and open the installer again."), true, Color.Firebrick);
            else if (c == 0) Texto(Tx.T("✓  Es la versión para la que está hecho el mod.", "✓  This is the version the mod was made for."), true, Color.DarkGreen);
            else if (c > 0) Texto(Tx.T("Es más nueva que la del mod (", "It is newer than the mod's (") + Motor.Referencia + Tx.T("). Lo adaptaré: la guía se crea con los datos de tu juego, así que incluirá lo nuevo que pueda leer.", "). I will adapt it: the guide is created from your game's data, so it will include whatever new content it can read."), true, Naranja);
            else Texto(Tx.T("Es más antigua que la del mod (", "It is older than the mod's (") + Motor.Referencia + Tx.T("). Lo adaptaré: la guía solo tendrá lo que existe en tu versión.", "). I will adapt it: the guide will only have what exists in your version."), true, Naranja);
            if (vale) Texto(s == null ? Tx.T("Falta SMAPI, el programa que carga los mods. Lo instalaré también", "SMAPI, the program that loads mods, is missing. I will install it too") + (Motor.SinConexion ? "." : Tx.T(", desde su página oficial.", ", from its official page.")) : "✓  SMAPI " + s + Tx.T(", el programa que carga los mods, ya está instalado.", ", the program that loads mods, is already installed."), false, s == null ? Marron : Color.DarkGreen, 14);
            if (Directory.Exists(this.motor.CarpetaMod)) Texto(Tx.T("Ya tienes el mod: se actualizará sin perder tu configuración ni tus guardados.", "You already have the mod: it will be updated, keeping your settings and saves."), false, Suave, 14);
            BotonAqui(Tx.T("Cambiar carpeta…", "Change folder…"), 150, delegate { if (this.Elegir()) this.PaginaJuego(); });
        }

        // ---------- 3. Cómo ----------
        private void PaginaForma()
        {
            bool hay = Tiendas.Vortex() != null; Button b = this.seguir;
            this.Pagina(Tx.T("¿Cómo quieres instalarlo?", "How do you want to install it?"), Tx.T("Instalar", "Install"), null, this.PaginaJuego);
            RadioButton directa = Opcion(Tx.T("Instalación directa (recomendada)", "Direct installation (recommended)"), (Motor.SinConexion ? Tx.T("Lo dejo listo", "I will put it") : Tx.T("Descargo la última versión de GitHub y la dejo lista", "I download the latest version from GitHub and put it")) + Tx.T(" en la carpeta Mods del juego. No tienes que hacer nada más.", " in the game's Mods folder, ready to use. Nothing else to do."), !this.motor.ConVortex);
            RadioButton vortex = Opcion(Tx.T("Con Vortex, el gestor de Nexus Mods", "With Vortex, the Nexus Mods manager"), hay ? (Motor.SinConexion ? Tx.T("Se lo paso a Vortex.", "I hand it over to Vortex.") : Tx.T("Descargo la última versión de GitHub y se la paso a Vortex.", "I download the latest version from GitHub and hand it over to Vortex.")) + Tx.T(" Allí tendrás que activarlo e implementarlo. El mod todavía no está publicado en la web de Nexus.", " You will have to enable and deploy it there. The mod is not on the Nexus website yet.") : Tx.T("No encuentro Vortex en este PC.", "Vortex was not found on this PC."), this.motor.ConVortex && hay, hay);
            Texto(Motor.SinConexion ? Tx.T("Versión sin conexión: no se usa internet. Suele tardar menos de un minuto.", "Offline version: the internet is not used. It usually takes less than a minute.")
                : Motor.HayReserva ? Tx.T("Las herramientas ya están en este PC de la otra vez", "The tools are already on this PC from last time") + (this.motor.VersionSmapi == null ? Tx.T(": solo se descargan el mod y SMAPI (42 MB).", ": only the mod and SMAPI (42 MB) are downloaded.") : Tx.T(": solo se descarga el mod, menos de 1 MB.", ": only the mod is downloaded, less than 1 MB."))
                : Tx.T("Se descargan unos 70 MB de herramientas", "About 70 MB of tools") + (this.motor.VersionSmapi == null ? Tx.T(" y 42 MB de SMAPI", " and 42 MB of SMAPI") : "") + Tx.T(". Suele tardar menos de dos minutos. Las herramientas se guardan para que las próximas actualizaciones sean casi inmediatas.", " will be downloaded. It usually takes less than two minutes. The tools are kept so that future updates are almost instant."), false, Suave);
            this.alSeguir = delegate { this.motor.ConVortex = vortex.Checked; this.Instalar(); };
            this.seguir.Visible = this.seguir.Enabled = true;
        }

        // ---------- 4. Progreso ----------
        private static bool JuegoAbierto() { return Process.GetProcessesByName("Stardew Valley").Length + Process.GetProcessesByName("StardewModdingAPI").Length > 0; }

        private async void Instalar()
        {
            if (!this.motor.Adaptando) while (JuegoAbierto()) if (MessageBox.Show(this, Tx.T("Stardew Valley está abierto. Guarda la partida, ciérralo y pulsa Reintentar.", "Stardew Valley is open. Save your game, close it and click Retry."), this.Text, MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning) == DialogResult.Cancel) { if (this.alSeguir == null) this.PaginaForma(); return; }
            if (!this.motor.SePuedeEscribir()) { this.ComoAdministrador(); return; }
            this.Pagina(this.motor.Actualizando ? Tx.T("Actualizando el mod…", "Updating the mod…") : this.motor.Adaptando ? Tx.T("Adaptando a tu versión del juego", "Adapting to your game version") : Tx.T("Instalando…", "Installing…"), "", null, null);
            if (this.motor.Actualizando) Texto(Tx.T("Hay una versión nueva de Granja en vivo. Puedes seguir jugando: se usará la próxima vez que abras el juego.", "There is a new version of Granja en vivo. You can keep playing: it will be used the next time you open the game."), false, Suave, 20);
            else if (this.motor.Adaptando) Texto(Tx.T("El juego ha cambiado a la versión ", "The game changed to version ") + this.motor.VersionJuego + Tx.T(". Rehago la guía con sus datos: puedes seguir jugando.", ". I am rebuilding the guide from its data: you can keep playing."), false, Suave, 20); else this.y = this.E(50);
            Label paso = Texto(Tx.T("Empezando…", "Starting…"), true); paso.AutoSize = false; paso.Size = new Size(this.cuerpo.Width, this.E(28));
            var p = new ProgressBar { Bounds = new Rectangle(0, this.y, this.cuerpo.Width, this.E(24)), Maximum = 1000, Style = ProgressBarStyle.Continuous }; this.cuerpo.Controls.Add(p);
            this.motor.Paso = s => this.BeginInvoke((Action)(() => { if (!paso.IsDisposed) paso.Text = s; }));
            this.motor.Avance = v => this.BeginInvoke((Action)(() => { if (!p.IsDisposed) p.Value = Math.Max(p.Value, Math.Min(1000, (int)(v * 1000))); }));
            this.motor.Notas.Clear(); this.trabajando = true; Exception mal = null;
            try { await Task.Run((Action)this.motor.Instalar); } catch (Exception e) { mal = e; }
            this.trabajando = false; if (this.IsDisposed) return;
            if (this.motor.Actualizando && this.WindowState == FormWindowState.Minimized) { this.Close(); return; } // el mod lo vuelve a intentar si ha fallado
            if (mal != null) this.PaginaError(mal); else if (this.motor.Adaptando) this.PaginaAdaptado(); else this.PaginaFin();
        }

        private void ComoAdministrador()
        {
            if (Program.EsAdministrador()) { this.PaginaError(new Aviso(Tx.T("No se puede escribir en la carpeta del juego:\n", "Cannot write to the game folder:\n") + this.motor.Juego)); return; }
            MessageBox.Show(this, Tx.T("La carpeta del juego está protegida por Windows. Ahora te pedirá permiso para continuar.", "The game folder is protected by Windows. It will now ask for your permission to continue."), this.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, Opciones.Escribir(this.tienda, this.motor)) { UseShellExecute = true, Verb = "runas" }); this.Close(); }
            catch (System.ComponentModel.Win32Exception) { this.PaginaError(new Aviso(Tx.T("Sin ese permiso no puedo copiar el mod en la carpeta del juego.", "Without that permission I cannot copy the mod into the game folder."))); }
        }

        private void PaginaError(Exception e)
        {
            this.motor.Anotar(e.ToString()); string f = Path.Combine(Path.GetTempPath(), "granja-en-vivo-instalador.txt"); try { File.WriteAllText(f, this.motor.Registro.ToString()); } catch (Exception) { }
            this.Pagina(this.motor.Actualizando ? Tx.T("No se ha podido actualizar", "The update failed") : this.motor.Adaptando ? Tx.T("No se ha podido adaptar", "The adaptation failed") : Tx.T("No se ha podido instalar", "The installation failed"), Tx.T("Reintentar", "Retry"), this.Instalar, this.motor.Adaptando ? (Action)null : this.PaginaTienda);
            Texto(e is Aviso ? e.Message : Tx.T("Ha fallado un paso: ", "A step failed: ") + e.Message, true, Color.Firebrick, 14);
            Texto(Tx.T("Tu partida no se ha tocado. Si vuelve a pasar, el detalle ayuda a arreglarlo.", "Your save was not touched. If it happens again, the details help to fix it."), false, Suave, 12);
            BotonAqui(Tx.T("Ver el detalle", "View details"), 130, delegate { try { Process.Start(f); } catch (Exception) { } });
        }

        private void PaginaAdaptado()
        {
            this.Pagina(this.motor.Actualizando ? Tx.T("Mod actualizado", "Mod updated") : Tx.T("Mod adaptado", "Mod adapted"), Tx.T("Cerrar", "Close"), this.Close, null); Texto(this.motor.Actualizando ? Tx.T("✓  Ya tienes la versión ", "✓  You now have version ") + this.motor.VersionMod + "." : Tx.T("✓  La guía ya es de la versión ", "✓  The guide is now for version ") + this.motor.VersionJuego + ".", true, Color.DarkGreen);
            Texto(Tx.T("Recarga el panel del navegador para verla. Lo demás se aplica la próxima vez que abras el juego.", "Reload the panel in your browser to see it. Everything else applies the next time you open the game."), false, null, 14); foreach (string n in this.motor.Notas) Texto("•  " + n, false, Naranja);
        }

        // ---------- 5. Cómo abrir el juego ----------
        private void PaginaFin()
        {
            this.Pagina(this.motor.ConVortex ? Tx.T("Casi listo: termina en Vortex", "Almost done: finish in Vortex") : Tx.T("¡Instalado! Falta un paso", "Installed! One step left"), Tx.T("Terminar", "Finish"), this.Close, null);
            foreach (string n in this.motor.Notas) Texto("•  " + n, true, Naranja, 6);
            Texto(this.tienda == Tienda.Steam ? Tx.T("Para que Steam abra el juego con el mod:", "To have Steam open the game with the mod:") : Tx.T("Para abrir el juego con el mod", "To open the game with the mod") + (this.tienda == Tienda.Otra ? "" : Tx.T(" en ", " on ") + Tiendas.Nombre(this.tienda)) + ":", true, null, 4);
            Texto(Tiendas.Pasos(this.tienda), false, null, 10);
            string t = Tiendas.Parametros(this.tienda, this.motor.Juego);
            var caja = new TextBox { Text = t, ReadOnly = true, BackColor = Color.White, ForeColor = Marron, Font = new Font("Consolas", 9.5f), Bounds = new Rectangle(0, this.y, this.cuerpo.Width, this.E(26)) }; this.cuerpo.Controls.Add(caja); this.y = caja.Bottom + this.E(8);
            Button copiar = null; copiar = BotonAqui(Tx.T("Copiar", "Copy"), 100, delegate { try { Clipboard.SetText(t); copiar.Text = Tx.T("Copiado ✓", "Copied ✓"); } catch (Exception) { caja.Focus(); caja.SelectAll(); } });
            if (this.tienda == Tienda.Steam) BotonAqui(Tx.T("Abrir Propiedades en Steam", "Open Properties in Steam"), 210, delegate { Abrir("steam://gameproperties/413150"); }, 110);
            else BotonAqui(Tx.T("Ver la carpeta", "Show the folder"), 130, delegate { Process.Start("explorer.exe", "/select,\"" + t + "\""); }, 110);
            this.y += this.E(42); Texto(Tx.T("El panel se abre solo al arrancar el juego. La primera vez crea el icono «Mi granja» en tu escritorio.", "The panel opens by itself when the game starts. The first time, it creates the “My farm” icon on your desktop."), false, Suave);
            this.ActiveControl = copiar;
        }

        // ---------- Desinstalar ----------
        private void PaginaQuitar()
        {
            var q = new Quitar(this.motor.Juego); var l = q.Mod(); bool smapi = q.HaySmapi; var otros = smapi ? q.OtrosMods() : new System.Collections.Generic.List<string>();
            this.Pagina(Tx.T("Desinstalar", "Uninstall"), Tx.T("Desinstalar", "Uninstall"), null, this.PaginaTienda);
            Texto(this.motor.Juego, false, Suave, 10);
            if (l.Count == 0) Texto(Tx.T("El mod no está instalado aquí.", "The mod is not installed here."), true, Naranja);
            else { Texto(Tx.T("Se quitará el mod, con sus ajustes y el último guardado que muestra el panel:", "This removes the mod, with its settings and the last save shown in the panel:"), true, null, 4); Texto(string.Join("\n", l.Select(f => "•  " + f)), false, Suave, 12); }
            CheckBox c = null;
            if (smapi)
            {
                c = new CheckBox { Text = Tx.T("Quitar también SMAPI, el programa que carga los mods", "Also remove SMAPI, the program that loads mods"), Checked = this.conSmapi, AutoSize = true, Location = new Point(this.E(4), this.y), Font = new Font("Segoe UI Semibold", 11f), UseMnemonic = false }; this.cuerpo.Controls.Add(c); this.y = c.Bottom + this.E(4);
                Texto(otros.Count == 0 ? Tx.T("No tienes otros mods. El juego queda como recién instalado.", "You have no other mods. The game is left as freshly installed.") : Tx.T("Tienes otros mods, que no se borran pero dejarán de funcionar: ", "You have other mods. They are not deleted, but will stop working: ") + string.Join(", ", otros.Take(6)) + (otros.Count > 6 ? "…" : "."), false, otros.Count == 0 ? Suave : Color.Firebrick, 12);
            }
            Texto(Tx.T("Tus partidas no se tocan.", "Your saves are not touched."), false, Color.DarkGreen);
            this.alSeguir = delegate { this.conSmapi = c != null && c.Checked; this.HacerQuitar(); };
            this.seguir.Visible = this.seguir.Enabled = l.Count > 0 || smapi;
        }

        private void HacerQuitar()
        {
            while (JuegoAbierto()) if (MessageBox.Show(this, Tx.T("Stardew Valley está abierto. Guarda la partida, ciérralo y pulsa Reintentar.", "Stardew Valley is open. Save your game, close it and click Retry."), this.Text, MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning) == DialogResult.Cancel) { if (this.alSeguir == null) this.PaginaQuitar(); return; }
            if (!this.motor.SePuedeEscribir() && !Program.EsAdministrador())
            {
                MessageBox.Show(this, Tx.T("La carpeta del juego está protegida por Windows. Ahora te pedirá permiso para continuar.", "The game folder is protected by Windows. It will now ask for your permission to continue."), this.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--quitar --instalar" + (this.conSmapi ? " --con-smapi" : "") + " --idioma " + Tx.Codigo + " --tienda " + this.tienda + " --juego \"" + this.motor.Juego + "\"") { UseShellExecute = true, Verb = "runas" }); this.Close(); } catch (System.ComponentModel.Win32Exception) { this.PaginaQuitar(); }
                return;
            }
            var q = new Quitar(this.motor.Juego); Exception mal = null; try { q.Hacer(this.conSmapi); } catch (Exception e) { mal = e; }
            this.Pagina(mal != null ? Tx.T("No se ha podido quitar todo", "Not everything could be removed") : Tx.T("Desinstalado", "Uninstalled"), Tx.T("Cerrar", "Close"), this.Close, null);
            if (mal != null) Texto(mal.Message, true, Color.Firebrick); else Texto(this.conSmapi ? Tx.T("✓  El mod y SMAPI ya no están. Tus partidas siguen igual.", "✓  The mod and SMAPI are gone. Your saves are unchanged.") : Tx.T("✓  El mod ya no está. Tus partidas siguen igual.", "✓  The mod is gone. Your saves are unchanged."), true, Color.DarkGreen);
            foreach (string n in q.Notas) Texto("•  " + n, false, Naranja, 6);
            if (this.conSmapi)
            {
                if (this.tienda == Tienda.Steam) { Texto(Tx.T("Importante: si pusiste la línea de SMAPI en los parámetros de lanzamiento de Steam, bórrala. Con ella, el botón Jugar no funcionará.", "Important: if you added the SMAPI line to Steam's launch options, delete it. With it, the Play button will not work."), true, null, 6); BotonAqui(Tx.T("Abrir Propiedades en Steam", "Open Properties in Steam"), 210, delegate { Abrir("steam://gameproperties/413150"); }); this.y += this.E(42); }
                else Texto(Tx.T("Si tu tienda abría el juego con StardewModdingAPI.exe, vuelve a poner el ejecutable de siempre.", "If your store opened the game with StardewModdingAPI.exe, set it back to the usual executable."), true);
            }
            Texto(Tx.T("Solo queda lo que marcaste en la guía, que lo guarda tu navegador: se borra con los datos de navegación.", "All that remains is what you ticked in the guide, stored by your browser: it goes away with your browsing data."), false, Suave);
        }

        private static void Abrir(string u) { try { Process.Start(new ProcessStartInfo(u) { UseShellExecute = true }); } catch (Exception) { } }
    }
}
