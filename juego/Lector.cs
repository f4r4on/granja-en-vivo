using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Characters;
using StardewValley.GameData.Crops;
using StardewValley.Locations;
using StardewValley.Objects;
using StardewValley.Quests;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;
using SObject = StardewValley.Object;

namespace GranjaEnVivo
{
    public class Resumen { public int Total, Listas, PorRegar, Muertas; }

    /// <summary>Lee la partida abierta y la resume. No modifica nada. Debe llamarse desde el hilo del juego.</summary>
    public class Lector
    {
        private readonly Dictionary<string, int> precios = new Dictionary<string, int>();
        private readonly Action<string, Exception> error;

        public Lector(Action<string, Exception> error) { this.error = error; }

        /// <summary>Cambia cuando hay una lista nueva de objetos y vecinos de otros mods, para que el panel la vuelva a pedir.</summary>
        public string Sello = "";

        /// <summary>Se lee en marcha: escrito como Game1.version, el compilador podría dejar fija la versión con la que se compiló.</summary>
        private static object Version() { return typeof(Game1).GetField("version").GetValue(null); }

        /* ---------- cultivos ---------- */

        /// <summary>Noches de crecimiento que faltan si se riega cada día; 0 = lista.</summary>
        public static int DiasQueFaltan(Crop c)
        {
            int ultima = c.phaseDays.Count - 1;
            if (c.fullyGrown.Value) return Math.Max(0, c.dayOfCurrentPhase.Value);
            if (c.currentPhase.Value >= ultima) return 0;
            int dias = -c.dayOfCurrentPhase.Value;
            for (int i = c.currentPhase.Value; i < ultima; i++) dias += c.phaseDays[i];
            return Math.Max(1, dias);
        }

        /// <summary>Si necesita que la riegues hoy.</summary>
        public static bool PideAgua(HoeDirt t)
        {
            return t.crop != null && !t.crop.dead.Value && !t.isWatered() && t.needsWatering() && !(t.hasPaddyCrop() && t.paddyWaterCheck(false));
        }

        private static IEnumerable<HoeDirt> Tierras(GameLocation l)
        {
            foreach (TerrainFeature f in l.terrainFeatures.Values)
            {
                var t = f as HoeDirt;
                if (t != null && t.crop != null) yield return t;
            }
            foreach (SObject o in l.objects.Values)
            {
                var m = o as IndoorPot;
                if (m != null && m.hoeDirt.Value != null && m.hoeDirt.Value.crop != null) yield return m.hoeDirt.Value;
            }
        }

        private static List<GameLocation> Lugares()
        {
            var r = new List<GameLocation>();
            Utility.ForEachLocation(delegate(GameLocation l) { r.Add(l); return true; }, true, false);
            return r;
        }

        /// <summary>Solo cuentan los cultivos del jugador: fuera quedan las plantas de adorno del pueblo.</summary>
        private static bool EsCultivable(GameLocation l) { return l.IsFarm || l.IsGreenhouse || !(l is Town); }

        public Resumen Contar()
        {
            var r = new Resumen();
            foreach (GameLocation l in Lugares())
            {
                if (!EsCultivable(l)) continue;
                foreach (HoeDirt t in Tierras(l))
                {
                    if (t.crop.forageCrop.Value) continue;
                    if (t.crop.dead.Value) { r.Muertas++; continue; }
                    r.Total++;
                    if (t.readyForHarvest()) r.Listas++;
                    if (PideAgua(t)) r.PorRegar++;
                }
            }
            return r;
        }

        private List<object> Cultivos(List<GameLocation> lugares)
        {
            var grupos = new Dictionary<string, Obj>();
            foreach (GameLocation l in lugares)
            {
                if (!EsCultivable(l)) continue;
                bool sinEstacion = !l.IsOutdoors || l.SeedsIgnoreSeasonsHere();
                foreach (HoeDirt t in Tierras(l))
                {
                    Crop c = t.crop;
                    if (c.forageCrop.Value) continue;
                    bool muerta = c.dead.Value;
                    int dias = muerta ? -1 : t.readyForHarvest() ? 0 : DiasQueFaltan(c);
                    CropData datos = c.GetData();
                    bool marchita = false;
                    if (!muerta && !sinEstacion && datos != null && datos.Seasons != null && dias > 28 - Game1.dayOfMonth)
                        marchita = !datos.Seasons.Contains(SiguienteEstacion(l.GetSeason()));
                    // las semillas silvestres no tienen cosecha fija: se muestran por su semilla
                    string q = "(O)" + (string.IsNullOrEmpty(c.indexOfHarvest.Value) ? c.netSeedIndex.Value : c.indexOfHarvest.Value);
                    string clave = l.NameOrUniqueName + "|" + q + "|" + dias + "|" + (marchita ? 1 : 0);
                    Obj g;
                    if (!grupos.TryGetValue(clave, out g))
                    {
                        g = new Obj().Con("l", l.NameOrUniqueName).Con("ln", NombreLugar(l)).Con("q", q).Con("n", Nombre(q)).Con("dias", dias)
                            .Con("num", 0).Con("seco", 0).Con("marchita", marchita).Con("rebrota", c.RegrowsAfterHarvest()).Con("precio", Precio(q));
                        grupos[clave] = g;
                    }
                    g["num"] = (int)g["num"] + 1;
                    if (PideAgua(t)) g["seco"] = (int)g["seco"] + 1;
                }
            }
            return grupos.Values.OrderBy(g => (int)g["dias"]).Cast<object>().ToList();
        }

        private static Season SiguienteEstacion(Season s) { return (Season)(((int)s + 1) % 4); }

        /* ---------- energía y riego ---------- */

        private static WateringCan Regadera(Farmer j)
        {
            WateringCan mejor = null;
            foreach (Item i in j.Items)
            {
                var r = i as WateringCan;
                if (r != null && (mejor == null || r.UpgradeLevel > mejor.UpgradeLevel)) mejor = r;
            }
            return mejor;
        }

        private static Obj DatosRiego(Farmer j)
        {
            WateringCan r = Regadera(j);
            if (r == null) return null;
            bool eficiente = r.isEfficient.Value || r.hasEnchantmentOfType<StardewValley.Enchantments.EfficientToolEnchantment>();
            bool sinFondo = r.IsBottomless || j.hasWateringCanEnchantment;
            int max = Math.Min(Riego.Casillas.Length - 1, r.UpgradeLevel + (r.hasEnchantmentOfType<StardewValley.Enchantments.ReachingToolEnchantment>() ? 1 : 0));
            var modos = new List<object>();
            for (int p = 0; p <= max; p++)
            {
                double coste = Riego.Coste(p, j.FarmingLevel, eficiente);
                int usos = j.hasBuff("statue_of_blessings_2") ? -1 : Riego.Usos(j.Stamina, coste); // Bendición de la Energía: no baja
                modos.Add(new Obj().Con("casillas", Riego.Casillas[p]).Con("coste", coste).Con("usos", usos).Con("plantas", usos < 0 ? -1 : usos * Riego.Casillas[p]).Con("agua", p + 1));
            }
            return new Obj().Con("nombre", r.DisplayName).Con("q", r.QualifiedItemId).Con("nivel", r.UpgradeLevel).Con("agua", r.WaterLeft).Con("aguaMax", r.waterCanMax).Con("sinFondo", sinFondo).Con("modos", modos);
        }

        /* ---------- dinero ---------- */

        private static Obj CajaDeVentas(Farmer j, List<GameLocation> lugares)
        {
            var grupos = new Dictionary<string, Obj>(); long total = 0;
            Action<Item> sumar = delegate(Item i)
            {
                if (i == null) return;
                // mismo cálculo que ShippingMenu: incluye calidad y profesiones
                int cada = Math.Max(0, i.sellToStorePrice(-1L)); long suma = (long)cada * i.Stack; total += suma;
                string clave = i.QualifiedItemId + "|" + i.Quality + "|" + cada; Obj g;
                if (!grupos.TryGetValue(clave, out g)) grupos[clave] = g = new Obj().Con("q", i.QualifiedItemId).Con("n", i.DisplayName).Con("c", i.Quality).Con("num", 0).Con("cada", cada).Con("total", 0L);
                g["num"] = (int)g["num"] + i.Stack; g["total"] = (long)g["total"] + suma;
            };
            Farm granja = Game1.getFarm();
            if (granja != null) foreach (Item i in granja.getShippingBin(j)) sumar(i);
            foreach (GameLocation l in lugares)
                foreach (SObject o in l.objects.Values)
                {
                    var c = o as Chest;
                    if (c != null && c.SpecialChestType == Chest.SpecialChestTypes.MiniShippingBin)
                        foreach (Item i in c.GetItemsForPlayer(j.UniqueMultiplayerID)) sumar(i);
                }
            return new Obj().Con("total", total).Con("cosas", grupos.Values.OrderByDescending(g => (long)g["total"]).ToList());
        }

        /* ---------- máquinas, animales y cofres ---------- */

        private static List<object> Maquinas(List<GameLocation> lugares)
        {
            var grupos = new Dictionary<string, Obj>();
            foreach (GameLocation l in lugares)
                foreach (SObject o in l.objects.Values)
                {
                    SObject p = o.heldObject.Value;
                    if (!o.bigCraftable.Value || p == null || o is Chest || !(o.readyForHarvest.Value || o.MinutesUntilReady > 0)) continue;
                    int min = o.readyForHarvest.Value ? 0 : o.MinutesUntilReady;
                    string clave = l.NameOrUniqueName + "|" + o.QualifiedItemId + "|" + p.QualifiedItemId + "|" + min; Obj g;
                    if (!grupos.TryGetValue(clave, out g))
                        grupos[clave] = g = new Obj().Con("ln", NombreLugar(l)).Con("mq", o.QualifiedItemId).Con("mn", o.DisplayName).Con("q", p.QualifiedItemId).Con("n", p.DisplayName).Con("min", min).Con("num", 0);
                    g["num"] = (int)g["num"] + 1;
                }
            return grupos.Values.OrderBy(g => (int)g["min"]).Cast<object>().ToList();
        }

        private static List<object> Animales(List<GameLocation> lugares)
        {
            var r = new List<object>();
            foreach (GameLocation l in lugares)
                foreach (FarmAnimal a in l.animals.Values)
                    r.Add(new Obj().Con("n", a.displayName).Con("tipo", a.displayType).Con("casa", a.home != null && a.home.GetIndoors() != null ? NombreLugar(a.home.GetIndoors()) : NombreLugar(l)).Con("acariciado", a.wasPet.Value)
                        .Con("producto", a.currentProduce.Value == null ? null : Nombre("(O)" + a.currentProduce.Value)).Con("amistad", a.friendshipTowardFarmer.Value));
            return r;
        }

        private static List<object> Cofres(Farmer j, List<GameLocation> lugares)
        {
            var grupos = new Dictionary<string, Obj>();
            Action<Item, string> sumar = delegate(Item i, string donde)
            {
                if (i == null) return;
                string clave = i.QualifiedItemId + "|" + donde + "|" + i.Quality; Obj g;
                if (!grupos.TryGetValue(clave, out g)) grupos[clave] = g = new Obj().Con("q", i.QualifiedItemId).Con("n", i.DisplayName).Con("c", i.Quality).Con("ln", donde).Con("num", 0);
                g["num"] = (int)g["num"] + i.Stack;
            };
            foreach (Item i in j.Items) sumar(i, Textos.T("Mochila", "Backpack"));
            foreach (GameLocation l in lugares)
            {
                foreach (SObject o in l.objects.Values)
                {
                    var c = o as Chest;
                    if (c != null && c.playerChest.Value && c.SpecialChestType != Chest.SpecialChestTypes.MiniShippingBin)
                        foreach (Item i in c.GetItemsForPlayer(j.UniqueMultiplayerID)) sumar(i, Textos.T("Cofre · ", "Chest · ") + NombreLugar(l));
                }
                Chest nevera = l.GetFridge(false);
                if (nevera != null) foreach (Item i in nevera.Items) sumar(i, Textos.T("Nevera · ", "Fridge · ") + NombreLugar(l));
            }
            return grupos.Values.OrderBy(g => (string)g["n"], StringComparer.CurrentCultureIgnoreCase).Cast<object>().ToList();
        }

        /* ---------- vecinos, encargos y progreso ---------- */

        private static Obj Vecinos(Farmer j)
        {
            var r = new Obj();
            Utility.ForEachVillager(delegate(NPC n)
            {
                if (r.ContainsKey(n.Name)) return true;
                Friendship f; j.friendshipData.TryGetValue(n.Name, out f);
                Point p = n.TilePoint;
                r[n.Name] = new Obj().Con("l", n.currentLocation == null ? null : n.currentLocation.NameOrUniqueName).Con("x", p.X).Con("y", p.Y).Con("andando", n.isMoving())
                    .Con("puntos", f == null ? -1 : f.Points).Con("rel", f == null ? "" : f.Status.ToString())
                    .Con("hablado", f != null && f.TalkedToToday).Con("regalosHoy", f == null ? 0 : f.GiftsToday).Con("regalosSemana", f == null ? 0 : f.GiftsThisWeek);
                return true;
            }, true);
            return r;
        }

        private static List<object> Encargos(Farmer j)
        {
            var r = new List<object>();
            foreach (Quest q in j.questLog)
                if (q != null && !q.IsHidden() && !q.dailyQuest.Value) r.Add(new Obj().Con("n", q.GetName()).Con("o", string.Join(" ", q.GetObjectiveDescriptions())).Con("dias", q.IsTimedQuest() ? q.GetDaysLeft() : -1).Con("hecho", q.completed.Value));
            return r;
        }

        /// <summary>Mejor nivel de cada herramienta, en la mochila o en un cofre.</summary>
        private static object Herramientas(Farmer j, List<GameLocation> lugares)
        {
            var herr = new Dictionary<string, int>();
            Action<Item> ver = delegate(Item i)
            {
                string k = i is Pickaxe ? "Pickaxe" : i is Axe ? "Axe" : i is Hoe ? "Hoe" : i is WateringCan ? "WateringCan" : i is Pan ? "Pan" : null;
                if (k == null) return; int n = ((Tool)i).UpgradeLevel, v;
                if (!herr.TryGetValue(k, out v) || n > v) herr[k] = n;
            };
            foreach (Item i in j.Items) ver(i);
            foreach (GameLocation l in lugares) foreach (SObject o in l.objects.Values) { var c = o as Chest; if (c != null) foreach (Item i in c.Items) ver(i); }
            herr["Trash"] = j.trashCanLevel;
            return herr;
        }

        private static object Mejorando(Farmer j)
        {
            Tool t = j.toolBeingUpgraded.Value;
            return t == null ? null : new Obj().Con("n", t.DisplayName).Con("q", t.QualifiedItemId).Con("dias", j.daysLeftForToolUpgrade.Value);
        }

        private static object Museo()
        {
            var r = new HashSet<string>();
            foreach (string s in Game1.netWorldState.Value.MuseumPieces.Values) r.Add("(O)" + s);
            return r;
        }

        private static object Lotes()
        {
            var r = new Obj();
            foreach (KeyValuePair<int, bool[]> b in Game1.netWorldState.Value.Bundles.Pairs) r[b.Key.ToString()] = b.Value;
            return r;
        }

        private static object Amistad(Farmer j)
        {
            var r = new Obj();
            foreach (KeyValuePair<string, Friendship> f in j.friendshipData.Pairs) r[f.Key] = f.Value.Points;
            return r;
        }

        private static object Puente() { var playa = Game1.getLocationFromName("Beach") as Beach; return playa != null && playa.bridgeFixed.Value; }

        private Obj Progreso(Farmer j, Func<List<GameLocation>> lugares, List<string> fallos)
        {
            var o = new Obj(); Func<Farmer> dueno = delegate { return Game1.MasterPlayer ?? j; };
            this.Bloque(o, fallos, "herramientas", delegate { return Herramientas(j, lugares()); });
            this.Bloque(o, fallos, "mejorando", delegate { return Mejorando(j); });
            this.Bloque(o, fallos, "peces", delegate { return j.fishCaught.Keys.ToList(); });
            this.Bloque(o, fallos, "museo", delegate { return Museo(); });
            this.Bloque(o, fallos, "lotes", delegate { return Lotes(); });
            this.Bloque(o, fallos, "lotesNormales", delegate { return Game1.bundleType == Game1.BundleType.Default; });
            this.Bloque(o, fallos, "escenas", delegate { return j.eventsSeen.ToList(); });
            this.Bloque(o, fallos, "profesiones", delegate { return j.professions.ToList(); });
            this.Bloque(o, fallos, "amistad", delegate { return Amistad(j); });
            this.Bloque(o, fallos, "cc", delegate { return dueno().hasCompletedCommunityCenter(); });
            this.Bloque(o, fallos, "bus", delegate { return dueno().mailReceived.Contains("ccVault") || dueno().mailReceived.Contains("jojaVault"); });
            this.Bloque(o, fallos, "puente", delegate { return Puente(); });
            this.Bloque(o, fallos, "logros", delegate { return Logros.Leer(j); });
            this.Bloque(o, fallos, "maestrias", delegate { return Extras.Maestrias(j); });
            this.Bloque(o, fallos, "isla", delegate { return dueno().mailReceived.Contains("willyBoatFixed"); });
            this.Bloque(o, fallos, "alcantarillas", delegate { return j.hasRustyKey; });
            this.Bloque(o, fallos, "enano", delegate { return j.canUnderstandDwarves; });
            this.Bloque(o, fallos, "leo", delegate { return dueno().mailReceived.Contains("leoMoved"); });
            return o;
        }

        /* ---------- conjunto ---------- */

        /// <summary>Añade un dato. Si falla (por ejemplo, porque una versión nueva del juego lo cambió), queda en null y se apunta en «fallos»; los demás siguen.</summary>
        private void Bloque(Obj o, List<string> fallos, string clave, Func<object> leer)
        {
            try { o[clave] = leer(); }
            catch (Exception e) { o[clave] = null; fallos.Add(clave); this.error("leer «" + clave + "»", e); }
        }

        public string Leer()
        {
            Farmer j = Game1.player; var fallos = new List<string>(); List<GameLocation> todos = null;
            Func<List<GameLocation>> lugares = delegate { return todos ?? (todos = Lugares()); };
            // Lo imprescindible: sin esto no hay nada que mostrar, así que un fallo aquí sí detiene la lectura
            var o = new Obj().Con("listo", true).Con("idioma", Textos.Codigo).Con("partida", Game1.uniqueIDForThisGame.ToString())
                .Con("ano", Game1.year).Con("s", (int)Game1.season).Con("d", Game1.dayOfMonth).Con("t", Game1.timeOfDay / 100 * 60 + Game1.timeOfDay % 100);
            this.Bloque(o, fallos, "juego", delegate { return Version(); });
            this.Bloque(o, fallos, "granja", delegate { return j.farmName.Value; });
            this.Bloque(o, fallos, "jugador", delegate { return j.Name; });
            this.Bloque(o, fallos, "tiempo", delegate { return Tiempo(); });
            this.Bloque(o, fallos, "manana", delegate { return Game1.weatherForTomorrow; });
            this.Bloque(o, fallos, "suerte", delegate { return j.DailyLuck; });
            this.Bloque(o, fallos, "energia", delegate { return j.Stamina; });
            this.Bloque(o, fallos, "energiaMax", delegate { return j.MaxStamina; });
            this.Bloque(o, fallos, "salud", delegate { return j.health; });
            this.Bloque(o, fallos, "saludMax", delegate { return j.maxHealth; });
            this.Bloque(o, fallos, "dinero", delegate { return j.Money; });
            Resumen r = null;
            this.Bloque(o, fallos, "total", delegate { r = this.Contar(); return r.Total; });
            if (r != null) o.Con("listas", r.Listas).Con("porRegar", r.PorRegar).Con("muertas", r.Muertas);
            this.Bloque(o, fallos, "riego", delegate { return DatosRiego(j); });
            this.Bloque(o, fallos, "caja", delegate { return CajaDeVentas(j, lugares()); });
            this.Bloque(o, fallos, "cultivos", delegate { return this.Cultivos(lugares()); });
            this.Bloque(o, fallos, "maquinas", delegate { return Maquinas(lugares()); });
            this.Bloque(o, fallos, "animales", delegate { return Animales(lugares()); });
            this.Bloque(o, fallos, "cofres", delegate { return Cofres(j, lugares()); });
            this.Bloque(o, fallos, "vecinos", delegate { return Vecinos(j); });
            this.Bloque(o, fallos, "encargos", delegate { return Encargos(j); });
            this.Bloque(o, fallos, "ayuda", delegate { return Extras.Ayuda(j); });
            this.Bloque(o, fallos, "pedidos", delegate { return Extras.Pedidos(j); });
            this.Bloque(o, fallos, "bufos", delegate { return Extras.Bufos(j); });
            this.Bloque(o, fallos, "mariposa", delegate { return Extras.Mariposa(j); });
            this.Bloque(o, fallos, "granjaTipo", delegate { return Game1.whichFarm; });
            o.Con("otros", this.Sello);
            o.Con("progreso", this.Progreso(j, lugares, fallos)).Con("fallos", fallos);
            return Json.Texto(o);
        }

        private static string Tiempo()
        {
            if (Game1.isGreenRain) return "GreenRain";
            if (Game1.isLightning) return "Storm";
            if (Game1.isRaining) return "Rain";
            if (Game1.isSnowing) return "Snow";
            return Game1.isDebrisWeather ? "Wind" : "Sun";
        }

        private static string Nombre(string q)
        {
            var d = ItemRegistry.GetData(q);
            return d == null ? q : d.DisplayName;
        }

        private int Precio(string q)
        {
            int p;
            if (!this.precios.TryGetValue(q, out p)) { Item i = ItemRegistry.Create(q, 1, 0, true); this.precios[q] = p = i == null ? 0 : Math.Max(0, i.sellToStorePrice(-1L)); }
            return p;
        }

        private static string NombreLugar(GameLocation l)
        {
            string n = l.Name;
            switch (n)
            {
                case "Farm": return Textos.T("Granja", "Farm");
                case "Greenhouse": return Textos.T("Invernadero", "Greenhouse");
                case "FarmHouse": return Textos.T("Casa", "House");
                case "Cellar": return Textos.T("Sótano", "Cellar");
                case "FarmCave": return Textos.T("Cueva de la granja", "Farm cave");
                case "IslandWest": return Textos.T("Granja de la isla", "Island farm");
                case "IslandFarmHouse": return Textos.T("Casa de la isla", "Island house");
            }
            Building b = l.ParentBuilding;
            if (b != null) { var datos = b.GetData(); if (datos != null && datos.Name != null) return StardewValley.TokenizableStrings.TokenParser.ParseText(datos.Name); }
            return l.DisplayName ?? n;
        }
    }
}
