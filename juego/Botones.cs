using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace GranjaEnVivo
{
    /// <summary>Botones dentro del juego que abren el panel: en una esquina del menú de inicio y junto a las pestañas del inventario.</summary>
    public class Botones
    {
        private static string Ayuda { get { return Textos.T("Ver mi granja en el navegador", "View my farm in the browser"); } }
        private static readonly BindingFlags Campos = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly IModHelper helper;
        private readonly Action abrir;
        private readonly Action<string, Exception> error;
        private bool averiado;
        private Texture2D casa, casaPestana;

        public Botones(IModHelper helper, Action abrir, Action<string, Exception> error)
        {
            this.helper = helper; this.abrir = abrir; this.error = error;
            helper.Events.Display.RenderedActiveMenu += delegate(object s, RenderedActiveMenuEventArgs e) { this.Probar(delegate { this.Dibujar(e); }); };
            helper.Events.Input.ButtonPressed += delegate(object s, ButtonPressedEventArgs e) { this.Probar(delegate { this.AlPulsar(e); }); };
        }

        /// <summary>Si los menús del juego cambian y esto falla, los botones desaparecen sin molestar.</summary>
        private void Probar(Action a)
        {
            if (this.averiado) return;
            try { a(); } catch (Exception e) { this.averiado = true; this.error("dibujar los botones", e); }
        }

        /// <summary>Dónde va el botón en el menú abierto, o null si ahí no toca. En coordenadas de interfaz.</summary>
        public static Rectangle? Sitio(IClickableMenu menu)
        {
            var titulo = menu as TitleMenu;
            if (titulo != null)
            {
                // Igual que los demás botones del inicio: solo cuando el título ha terminado de colocarse
                if (TitleMenu.subMenu != null || !Campo(titulo, "titleInPosition") || Campo(titulo, "isTransitioningButtons") || Campo(titulo, "transitioningCharacterCreationMenu")) return null;
                return new Rectangle(32, Game1.uiViewport.Height - 32 - 72, 72, 72);
            }
            var juego = menu as GameMenu;
            if (juego != null && !juego.invisible && juego.tabs.Count > 0 && juego.GetChildMenu() == null)
            {
                Rectangle ultima = juego.tabs.OrderBy(t => t.bounds.Right).Last().bounds;
                return new Rectangle(ultima.Right, ultima.Y, 64, 64);
            }
            return null;
        }

        private static bool Campo(object o, string nombre)
        {
            FieldInfo f = o.GetType().GetField(nombre, Campos);
            return f != null && (bool)f.GetValue(o);
        }

        private static bool Encima(Rectangle r) { return r.Contains(Game1.getMouseX(true), Game1.getMouseY(true)); }

        private void Dibujar(RenderedActiveMenuEventArgs e)
        {
            IClickableMenu menu = Game1.activeClickableMenu;
            Rectangle? sitio = Sitio(menu);
            if (sitio == null) return;
            Rectangle r = sitio.Value; SpriteBatch b = e.SpriteBatch; bool encima = Encima(r);
            if (this.casa == null) { this.casa = this.Cargar("icono.png"); this.casaPestana = this.Cargar("pestana.png"); }
            if (menu is TitleMenu)
            {
                IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9), r.X, r.Y, r.Width, r.Height, encima ? Color.Wheat : Color.White, 4f, false);
                b.Draw(this.casa, new Rectangle(r.X + 12, r.Y + 12, 48, 48), Color.White);
            }
            else
            {
                b.Draw(Game1.mouseCursors, new Vector2(r.X, r.Y), new Rectangle(32, 368, 16, 16), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 0.0001f);
                b.Draw(this.casaPestana, new Rectangle(r.X + (r.Width - this.casaPestana.Width * 4) / 2, r.Y + 20, this.casaPestana.Width * 4, this.casaPestana.Height * 4), Color.White);
            }
            if (encima) IClickableMenu.drawHoverText(b, Ayuda, Game1.smallFont);
            menu.drawMouse(b); // el puntero, por encima del botón
        }

        private void AlPulsar(ButtonPressedEventArgs e)
        {
            if (e.Button != SButton.MouseLeft && e.Button != SButton.ControllerA) return;
            Rectangle? sitio = Sitio(Game1.activeClickableMenu);
            if (sitio == null || !Encima(sitio.Value)) return;
            this.helper.Input.Suppress(e.Button); // que el menú de debajo no reciba también el clic
            Game1.playSound("bigSelect");
            this.abrir();
        }

        private Texture2D Cargar(string archivo)
        {
            using (var f = File.OpenRead(Path.Combine(this.helper.DirectoryPath, archivo))) return Texture2D.FromStream(Game1.graphics.GraphicsDevice, f);
        }
    }
}
