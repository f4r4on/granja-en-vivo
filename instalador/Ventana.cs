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
        private bool trabajando;
        private int y;

        public Ventana(Opciones o)
        {
            this.motor.Juego = o.Juego; this.motor.Adaptando = o.Adaptar; this.motor.Actualizando = o.Actualizar; this.motor.ConVortex = o.Vortex; this.tienda = o.Tienda; if (o.Origen != null) this.motor.Origen = o.Origen;
            this.SuspendLayout();
            this.AutoScaleDimensions = new SizeF(96, 96); this.AutoScaleMode = AutoScaleMode.Dpi; this.Font = new Font("Segoe UI", 10f);
            this.Text = "Instalador de Granja en vivo" + (Motor.SinConexion ? " (sin conexión)" : ""); this.ClientSize = new Size(620, 470); this.FormBorderStyle = FormBorderStyle.FixedSingle; this.MaximizeBox = false; this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Crema; this.ForeColor = Marron; this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            var barra = new Panel { Bounds = new Rectangle(0, 0, 620, 70), BackColor = Naranja };
            barra.Controls.Add(new PictureBox { Image = new Icon(this.Icon, 48, 48).ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(18, 13, 44, 44) });
            this.titulo.Bounds = new Rectangle(74, 0, 530, 70); this.titulo.TextAlign = ContentAlignment.MiddleLeft; this.titulo.ForeColor = Color.White; this.titulo.Font = new Font("Segoe UI Semibold", 15f); barra.Controls.Add(this.titulo);
            this.cuerpo.Bounds = new Rectangle(28, 86, 564, 318); this.cuerpo.AutoScroll = true;
            this.pie.Bounds = new Rectangle(0, 412, 620, 58); this.pie.BackColor = Color.FromArgb(246, 227, 184);
            Boton(this.seguir, new Rectangle(462, 12, 136, 34), true); Boton(this.atras, new Rectangle(330, 12, 122, 34), false); this.atras.Text = "Atrás";
            this.seguir.Click += delegate { if (this.alSeguir != null) this.alSeguir(); }; this.atras.Click += delegate { if (this.alVolver != null) this.alVolver(); };
            this.pie.Controls.Add(this.seguir); this.pie.Controls.Add(this.atras); this.AcceptButton = this.seguir;
            this.Controls.Add(barra); this.Controls.Add(this.cuerpo); this.Controls.Add(this.pie);
            this.ResumeLayout(false); this.PerformAutoScale();
            this.FormClosing += delegate(object s, FormClosingEventArgs e) { if (this.trabajando && e.CloseReason == CloseReason.UserClosing && MessageBox.Show(this, "La instalación no ha terminado. ¿Quieres salir?", this.Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No) e.Cancel = true; };
            if (o.Actualizar) this.WindowState = FormWindowState.Minimized; // no debe taparle el juego a nadie
            if (o.Directo || o.Adaptar) this.Shown += delegate { this.Instalar(); }; else this.PaginaTienda();
        }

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
            this.Pagina("¿En qué tienda tienes Stardew Valley?", "Siguiente", null, null);
            Texto("Así encuentro el juego y te explico cómo abrirlo con el mod.", false, Suave);
            var o = new[] { Opcion("Steam", null, this.tienda == Tienda.Steam), Opcion("GOG", null, this.tienda == Tienda.Gog), Opcion("Xbox o Game Pass", null, this.tienda == Tienda.Xbox), Opcion("Otra, o prefiero elegir la carpeta", null, this.tienda == Tienda.Otra) };
            this.alSeguir = delegate { this.tienda = (Tienda)Array.FindIndex(o, r => r.Checked); this.motor.Juego = Tiendas.Buscar(this.tienda); if (this.motor.Juego == null && !this.Elegir()) return; this.PaginaJuego(); };
            this.seguir.Visible = this.seguir.Enabled = true;
        }

        private bool Elegir()
        {
            if (this.motor.Juego == null && this.tienda != Tienda.Otra) MessageBox.Show(this, "No encuentro el juego de " + Tiendas.Nombre(this.tienda) + ". Elige su carpeta en la ventana siguiente: es la que contiene «Stardew Valley.dll».", this.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            using (var d = new FolderBrowserDialog { Description = "Carpeta donde está instalado Stardew Valley", ShowNewFolderButton = false, SelectedPath = this.motor.Juego ?? "" })
                while (d.ShowDialog(this) == DialogResult.OK)
                {
                    string c = new[] { d.SelectedPath, Path.Combine(d.SelectedPath, "Stardew Valley"), Path.Combine(d.SelectedPath, "Content") }.FirstOrDefault(Tiendas.EsJuego);
                    if (c != null) { this.motor.Juego = c; return true; }
                    if (File.Exists(Path.Combine(d.SelectedPath, "Stardew Valley.exe"))) MessageBox.Show(this, "Ese juego es anterior a la 1.6 y el mod no funciona con él. Actualízalo primero.", this.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    else MessageBox.Show(this, "Ahí no está Stardew Valley. Busca la carpeta que contiene «Stardew Valley.dll».", this.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            return false;
        }

        // ---------- 2. Versión ----------
        private void PaginaJuego()
        {
            string v = this.motor.VersionJuego, s = this.motor.VersionSmapi; int c = Version3.Comparar(v, Motor.Referencia); bool vale = Motor.Soportada(v);
            this.Pagina("Tu juego", "Siguiente", vale ? this.PaginaForma : (Action)null, this.PaginaTienda);
            Texto("Stardew Valley " + v, true, null, 2); Texto(this.motor.Juego, false, Suave, 14);
            if (!vale) Texto("El mod necesita la versión " + Motor.Minima + " o posterior: las anteriores guardan los datos de otra forma. Actualiza el juego y vuelve a abrir el instalador.", true, Color.Firebrick);
            else if (c == 0) Texto("✓  Es la versión para la que está hecho el mod.", true, Color.DarkGreen);
            else if (c > 0) Texto("Es más nueva que la del mod (" + Motor.Referencia + "). Lo adaptaré: la guía se crea con los datos de tu juego, así que incluirá lo nuevo que pueda leer.", true, Naranja);
            else Texto("Es más antigua que la del mod (" + Motor.Referencia + "). Lo adaptaré: la guía solo tendrá lo que existe en tu versión.", true, Naranja);
            if (vale) Texto(s == null ? "Falta SMAPI, el programa que carga los mods. Lo instalaré también" + (Motor.SinConexion ? "." : ", desde su página oficial.") : "✓  SMAPI " + s + ", el programa que carga los mods, ya está instalado.", false, s == null ? Marron : Color.DarkGreen, 14);
            if (Directory.Exists(this.motor.CarpetaMod)) Texto("Ya tienes el mod: se actualizará sin perder tu configuración ni tus guardados.", false, Suave, 14);
            BotonAqui("Cambiar carpeta…", 150, delegate { if (this.Elegir()) this.PaginaJuego(); });
        }

        // ---------- 3. Cómo ----------
        private void PaginaForma()
        {
            bool hay = Tiendas.Vortex() != null; Button b = this.seguir;
            this.Pagina("¿Cómo quieres instalarlo?", "Instalar", null, this.PaginaJuego);
            RadioButton directa = Opcion("Instalación directa (recomendada)", (Motor.SinConexion ? "Lo dejo listo" : "Descargo la última versión de GitHub y la dejo lista") + " en la carpeta Mods del juego. No tienes que hacer nada más.", !this.motor.ConVortex);
            RadioButton vortex = Opcion("Con Vortex, el gestor de Nexus Mods", hay ? (Motor.SinConexion ? "Se lo paso a Vortex." : "Descargo la última versión de GitHub y se la paso a Vortex.") + " Allí tendrás que activarlo e implementarlo. El mod todavía no está publicado en la web de Nexus." : "No encuentro Vortex en este PC.", this.motor.ConVortex && hay, hay);
            Texto(Motor.SinConexion ? "Versión sin conexión: no se usa internet. Suele tardar menos de un minuto."
                : Motor.HayReserva ? "Las herramientas ya están en este PC de la otra vez" + (this.motor.VersionSmapi == null ? ": solo se descargan el mod y SMAPI (42 MB)." : ": solo se descarga el mod, menos de 1 MB.")
                : "Se descargan unos 70 MB de herramientas" + (this.motor.VersionSmapi == null ? " y 42 MB de SMAPI" : "") + ". Suele tardar menos de dos minutos. Las herramientas se guardan para que las próximas actualizaciones sean casi inmediatas.", false, Suave);
            this.alSeguir = delegate { this.motor.ConVortex = vortex.Checked; this.Instalar(); };
            this.seguir.Visible = this.seguir.Enabled = true;
        }

        // ---------- 4. Progreso ----------
        private static bool JuegoAbierto() { return Process.GetProcessesByName("Stardew Valley").Length + Process.GetProcessesByName("StardewModdingAPI").Length > 0; }

        private async void Instalar()
        {
            if (!this.motor.Adaptando) while (JuegoAbierto()) if (MessageBox.Show(this, "Stardew Valley está abierto. Guarda la partida, ciérralo y pulsa Reintentar.", this.Text, MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning) == DialogResult.Cancel) { if (this.alSeguir == null) this.PaginaForma(); return; }
            if (!this.motor.SePuedeEscribir()) { this.ComoAdministrador(); return; }
            this.Pagina(this.motor.Actualizando ? "Actualizando el mod…" : this.motor.Adaptando ? "Adaptando a tu versión del juego" : "Instalando…", "", null, null);
            if (this.motor.Actualizando) Texto("Hay una versión nueva de Granja en vivo. Puedes seguir jugando: se usará la próxima vez que abras el juego.", false, Suave, 20);
            else if (this.motor.Adaptando) Texto("El juego ha cambiado a la versión " + this.motor.VersionJuego + ". Rehago la guía con sus datos: puedes seguir jugando.", false, Suave, 20); else this.y = this.E(50);
            Label paso = Texto("Empezando…", true); paso.AutoSize = false; paso.Size = new Size(this.cuerpo.Width, this.E(28));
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
            if (Program.EsAdministrador()) { this.PaginaError(new Aviso("No se puede escribir en la carpeta del juego:\n" + this.motor.Juego)); return; }
            MessageBox.Show(this, "La carpeta del juego está protegida por Windows. Ahora te pedirá permiso para continuar.", this.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            try { Process.Start(new ProcessStartInfo(Application.ExecutablePath, Opciones.Escribir(this.tienda, this.motor)) { UseShellExecute = true, Verb = "runas" }); this.Close(); }
            catch (System.ComponentModel.Win32Exception) { this.PaginaError(new Aviso("Sin ese permiso no puedo copiar el mod en la carpeta del juego.")); }
        }

        private void PaginaError(Exception e)
        {
            this.motor.Anotar(e.ToString()); string f = Path.Combine(Path.GetTempPath(), "granja-en-vivo-instalador.txt"); try { File.WriteAllText(f, this.motor.Registro.ToString()); } catch (Exception) { }
            this.Pagina(this.motor.Actualizando ? "No se ha podido actualizar" : this.motor.Adaptando ? "No se ha podido adaptar" : "No se ha podido instalar", "Reintentar", this.Instalar, this.motor.Adaptando ? (Action)null : this.PaginaTienda);
            Texto(e is Aviso ? e.Message : "Ha fallado un paso: " + e.Message, true, Color.Firebrick, 14);
            Texto("Tu partida no se ha tocado. Si vuelve a pasar, el detalle ayuda a arreglarlo.", false, Suave, 12);
            BotonAqui("Ver el detalle", 130, delegate { try { Process.Start(f); } catch (Exception) { } });
        }

        private void PaginaAdaptado()
        {
            this.Pagina(this.motor.Actualizando ? "Mod actualizado" : "Mod adaptado", "Cerrar", this.Close, null); Texto(this.motor.Actualizando ? "✓  Ya tienes la versión " + this.motor.VersionMod + "." : "✓  La guía ya es de la versión " + this.motor.VersionJuego + ".", true, Color.DarkGreen);
            Texto("Recarga el panel del navegador para verla. Lo demás se aplica la próxima vez que abras el juego.", false, null, 14); foreach (string n in this.motor.Notas) Texto("•  " + n, false, Naranja);
        }

        // ---------- 5. Cómo abrir el juego ----------
        private void PaginaFin()
        {
            this.Pagina(this.motor.ConVortex ? "Casi listo: termina en Vortex" : "¡Instalado! Falta un paso", "Terminar", this.Close, null);
            foreach (string n in this.motor.Notas) Texto("•  " + n, true, Naranja, 6);
            Texto(this.tienda == Tienda.Steam ? "Para que Steam abra el juego con el mod:" : "Para abrir el juego con el mod" + (this.tienda == Tienda.Otra ? "" : " en " + Tiendas.Nombre(this.tienda)) + ":", true, null, 4);
            Texto(Tiendas.Pasos(this.tienda), false, null, 10);
            string t = Tiendas.Parametros(this.tienda, this.motor.Juego);
            var caja = new TextBox { Text = t, ReadOnly = true, BackColor = Color.White, ForeColor = Marron, Font = new Font("Consolas", 9.5f), Bounds = new Rectangle(0, this.y, this.cuerpo.Width, this.E(26)) }; this.cuerpo.Controls.Add(caja); this.y = caja.Bottom + this.E(8);
            Button copiar = null; copiar = BotonAqui("Copiar", 100, delegate { try { Clipboard.SetText(t); copiar.Text = "Copiado ✓"; } catch (Exception) { caja.Focus(); caja.SelectAll(); } });
            if (this.tienda == Tienda.Steam) BotonAqui("Abrir Propiedades en Steam", 210, delegate { Abrir("steam://gameproperties/413150"); }, 110);
            else BotonAqui("Ver la carpeta", 130, delegate { Process.Start("explorer.exe", "/select,\"" + t + "\""); }, 110);
            this.y += this.E(42); Texto("El panel se abre solo al arrancar el juego. La primera vez crea el icono «Mi granja» en tu escritorio.", false, Suave);
            this.ActiveControl = copiar;
        }
        private static void Abrir(string u) { try { Process.Start(new ProcessStartInfo(u) { UseShellExecute = true }); } catch (Exception) { } }
    }
}
