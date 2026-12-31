using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.GameData.Characters;
using StardewValley.ItemTypeDefinitions;

namespace GranjaEnVivo
{
    /// <summary>
    /// Objetos y vecinos que la guía no conoce, casi siempre de otros mods: los reúne con nombre, precio, dibujo y gustos para que el panel los añada.
    /// Va a trozos, unos milisegundos cada vez, para que el juego no dé tirones con mods grandes. Un objeto roto se salta y los demás siguen.
    /// </summary>
    public class Otros
    {
        private static readonly HashSet<string> Tipos = new HashSet<string> { "(O)", "(BC)", "(F)", "(W)", "(B)", "(H)", "(S)", "(P)", "(TR)", "(T)" };
        private readonly HashSet<string> conocidos, vecinosConocidos;
        private readonly IEnumerator<bool> pasos;
        private string resultado;

        public Otros(ICollection<string> objetos, ICollection<string> vecinos)
        {
            this.conocidos = new HashSet<string>(objetos); this.vecinosConocidos = new HashSet<string>(vecinos); this.pasos = this.Reunir().GetEnumerator();
        }

        /// <returns>El JSON al terminar; null si aún falta.</returns>
        public string Seguir(int milisegundos)
        {
            var reloj = Stopwatch.StartNew();
            while (this.resultado == null && reloj.ElapsedMilliseconds < milisegundos) if (!this.pasos.MoveNext()) break;
            return this.resultado;
        }

        private IEnumerable<bool> Reunir()
        {
            var items = new List<object>(); var nuevos = new List<Item>(); var gustos = new Obj(); var gente = new List<object>();
            foreach (IItemDataDefinition tipo in ItemRegistry.ItemTypes.ToList())
            {
                if (!Tipos.Contains(tipo.Identifier)) continue;
                foreach (string id in tipo.GetAllIds().ToList())
                {
                    string q = tipo.Identifier + id;
                    if (this.conocidos.Contains(q)) continue;
                    Obj o = Objeto(q, nuevos); if (o != null) items.Add(o);
                    yield return true;
                }
            }
            // A quién le gusta cada objeto nuevo
            var vecinos = new List<NPC>();
            Utility.ForEachVillager(delegate(NPC n) { if (n.CanSocialize && !vecinos.Any(v => v.Name == n.Name)) vecinos.Add(n); return true; }, false);
            foreach (NPC n in vecinos.Where(n => this.vecinosConocidos.Contains(n.Name)))
            {
                var g = new Obj();
                foreach (Item i in nuevos) { int t = Gusto(n, i); if (t >= 0) g[i.QualifiedItemId] = t; }
                if (g.Count > 0) gustos[n.Name] = g;
                yield return true;
            }
            foreach (KeyValuePair<string, CharacterData> c in Game1.characterData.ToList())
            {
                if (this.vecinosConocidos.Contains(c.Key) || !Trata(c.Value)) continue;
                NPC n = vecinos.FirstOrDefault(v => v.Name == c.Key);
                Obj o = Vecino(c.Key, c.Value, n); if (o == null) continue;
                gente.Add(o); yield return true;
                if (n == null) continue;
                var g = new[] { new List<string>(), new List<string>(), new List<string>(), new List<string>(), new List<string>() }; int k = 0;
                foreach (string q in this.conocidos.Where(q => q.StartsWith("(O)")).Concat(nuevos.Select(i => i.QualifiedItemId)).ToList())
                {
                    int t = Gusto(n, Crear(q)); if (t >= 0) g[t].Add(q);
                    if (++k % 20 == 0) yield return true;
                }
                o["g"] = g;
            }
            this.resultado = Json.Texto(new Obj().Con("items", items).Con("gustos", gustos).Con("vecinos", gente));
        }

        /// <summary>Se le puede tratar: tiene ficha de amistad en el juego.</summary>
        private static bool Trata(CharacterData c) { return c != null && c.SocialTab != SocialTabBehavior.HiddenAlways && !string.Equals(c.CanSocialize, "FALSE", StringComparison.OrdinalIgnoreCase); }

        private static Item Crear(string q) { try { return ItemRegistry.Create(q, 1, 0, true); } catch (Exception) { return null; } }

        /// <returns>0 le encanta, 1 le gusta, 2 no le gusta, 3 lo odia, 4 le da igual, -1 no se puede regalar.</returns>
        private static int Gusto(NPC n, Item i)
        {
            var o = i as StardewValley.Object;
            if (o == null || o.bigCraftable.Value || !o.canBeGivenAsGift()) return -1;
            try { int t = n.getGiftTasteForThisItem(i); return t == 8 ? 4 : t >= 0 && t <= 6 ? t / 2 : -1; } catch (Exception) { return -1; }
        }

        private static Obj Objeto(string q, List<Item> nuevos)
        {
            try
            {
                ParsedItemData d = ItemRegistry.GetData(q);
                if (d == null || d.IsErrorItem || string.IsNullOrEmpty(d.DisplayName)) return null;
                Item i = Crear(q); if (i == null) return null;
                if (q.StartsWith("(O)")) nuevos.Add(i);
                string im = null; try { im = Dibujo(d.GetTexture(), d.GetSourceRect(0, null)); } catch (Exception) { }
                return new Obj().Con("q", q).Con("n", d.DisplayName).Con("d", d.Description).Con("k", d.Category).Con("cn", i.getCategoryName()).Con("p", Math.Max(0, i.sellToStorePrice(-1L))).Con("im", im);
            }
            catch (Exception) { return null; }
        }

        private static Obj Vecino(string id, CharacterData c, NPC n)
        {
            try
            {
                string im = null; if (n != null) try { im = Dibujo(n.Portrait, new Rectangle(0, 0, 64, 64)); } catch (Exception) { }
                object casa = null; if (c.Home != null && c.Home.Count > 0) { var h = c.Home[c.Home.Count - 1]; casa = new object[] { h.Location, h.Tile.X, h.Tile.Y }; }
                return new Obj().Con("id", id).Con("n", n != null ? n.displayName : StardewValley.TokenizableStrings.TokenParser.ParseText(c.DisplayName) ?? id).Con("bs", c.BirthSeason.HasValue ? (object)(int)c.BirthSeason.Value : null).Con("bd", c.BirthDay)
                    .Con("r", c.CanBeRomanced ? 1 : 0).Con("casa", casa).Con("esta", n != null).Con("im", im);
            }
            catch (Exception) { return null; }
        }

        /// <summary>Recorta un dibujo del juego como PNG para la página.</summary>
        private static string Dibujo(Texture2D t, Rectangle r)
        {
            if (t == null || Game1.graphics == null || r.Width <= 0 || r.Height <= 0 || r.Width * r.Height > 128 * 128 || !t.Bounds.Contains(r)) return null;
            var c = new Color[r.Width * r.Height]; t.GetData(0, r, c, 0, c.Length);
            using (var s = new Texture2D(Game1.graphics.GraphicsDevice, r.Width, r.Height)) using (var m = new MemoryStream())
            {
                s.SetData(c); s.SaveAsPng(m, r.Width, r.Height);
                return "data:image/png;base64," + Convert.ToBase64String(m.ToArray());
            }
        }
    }
}
