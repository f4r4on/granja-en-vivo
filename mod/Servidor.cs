using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;

namespace GranjaEnVivo
{
    /// <summary>Servidor web mínimo. Escucha solo en localhost y solo responde lecturas: nada puede cambiar la partida.</summary>
    public class Servidor
    {
        private readonly HttpListener escucha = new HttpListener();
        private readonly string carpeta, guardado;
        private readonly Action<string> error;
        private long ultimaPeticion;
        /// <summary>Último estado, ya convertido a texto por el hilo del juego.</summary>
        public volatile string Estado = "{\"listo\":false}";

        public Servidor(int puerto, string carpetaPaneles, string rutaGuardado, Action<string> error)
        {
            this.carpeta = carpetaPaneles; this.guardado = rutaGuardado; this.error = error;
            this.escucha.Prefixes.Add("http://localhost:" + puerto + "/");
        }

        /// <summary>Si hay algún panel abierto; si no, el mod no gasta tiempo leyendo la partida.</summary>
        public bool AlguienMira
        {
            get { return DateTime.UtcNow.Ticks - Interlocked.Read(ref this.ultimaPeticion) < TimeSpan.TicksPerSecond * 10; }
        }

        public void Iniciar()
        {
            this.escucha.Start();
            var hilo = new Thread(this.Bucle); hilo.IsBackground = true; hilo.Name = "GranjaEnVivo"; hilo.Start();
        }

        public void Parar() { try { this.escucha.Close(); } catch (Exception) { } }

        private void Bucle()
        {
            while (this.escucha.IsListening)
            {
                HttpListenerContext c;
                try { c = this.escucha.GetContext(); }
                catch (Exception) { return; }
                try { this.Responder(c); }
                catch (HttpListenerException) { /* el navegador cerró la conexión */ }
                catch (Exception e) { this.error(e.Message); }
                finally { try { c.Response.Close(); } catch (Exception) { } }
            }
        }

        private void Responder(HttpListenerContext c)
        {
            var r = c.Response;
            r.Headers["X-Content-Type-Options"] = "nosniff";
            r.Headers["Cache-Control"] = "no-store";
            if (c.Request.HttpMethod != "GET") { r.StatusCode = 405; return; }
            switch (c.Request.Url.AbsolutePath)
            {
                case "/estado":
                    Interlocked.Exchange(ref this.ultimaPeticion, DateTime.UtcNow.Ticks);
                    Enviar(r, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(this.Estado));
                    break;
                case "/guardado.js":
                    Enviar(r, "text/javascript; charset=utf-8", File.Exists(this.guardado) ? File.ReadAllBytes(this.guardado) : new byte[0]);
                    break;
                case "/otros.js":
                    string otros = Path.Combine(this.carpeta, OtrosMods.Nombre);
                    Enviar(r, "text/javascript; charset=utf-8", File.Exists(otros) ? File.ReadAllBytes(otros) : new byte[0]);
                    break;
                case "/": case "/panel.html": case "/panel-en.html":
                    string n = c.Request.Url.AbsolutePath.Substring(1), panel = Path.Combine(this.carpeta, n == "" ? Idioma.Panel : n);
                    if (!File.Exists(panel)) panel = Path.Combine(this.carpeta, "panel.html");
                    if (File.Exists(panel)) Enviar(r, "text/html; charset=utf-8", File.ReadAllBytes(panel));
                    else { r.StatusCode = 404; Enviar(r, "text/plain; charset=utf-8", Encoding.UTF8.GetBytes(Idioma.T("Falta panel.html en la carpeta del mod.", "panel.html is missing from the mod folder."))); }
                    break;
                default: r.StatusCode = 404; break;
            }
        }

        private static void Enviar(HttpListenerResponse r, string tipo, byte[] datos)
        {
            r.ContentType = tipo; r.ContentLength64 = datos.Length; r.OutputStream.Write(datos, 0, datos.Length);
        }
    }
}
