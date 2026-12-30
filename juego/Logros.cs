using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;
using StardewValley.GameData.Objects;
using StardewValley.Extensions;
using StardewValley.Locations;
using SObject = StardewValley.Object;

namespace GranjaEnVivo
{
    /// <summary>Logros conseguidos en esta partida, cuánto llevas de cada uno y qué te falta. Usa los mismos recuentos que el juego (Stats.checkFor…Achievements).</summary>
    public static class Logros
    {
        // Libros que cuentan para «Erudito», según Stats.checkForBooksReadAchievement
        private static readonly string[] Libros = "Trash Crabbing Bombs Roe WildSeeds Woodcutting Defense Friendship Void Speed Marlon PriceCatalogue Diamonds Mystery AnimalCatalogue Speed2 Artifact Horse Grass".Split(' ').Select(s => "Book_" + s).ToArray();

        // Lo que no cambia durante la partida se calcula una vez: el estado se lee cada segundo
        private static List<KeyValuePair<string, string>> platos, fabricables; private static List<string> enviables, peces;

        private static void Preparar()
        {
            if (peces != null) return;
            platos = CraftingRecipe.cookingRecipes.Select(r => new KeyValuePair<string, string>(r.Key, Producto(r.Value, false))).ToList();
            fabricables = CraftingRecipe.craftingRecipes.Where(r => r.Key != "Wedding Ring").Select(r => new KeyValuePair<string, string>(r.Key, Producto(r.Value, true))).ToList();
            var objetos = ItemRegistry.GetObjectTypeDefinition().GetAllData().ToList();
            enviables = objetos.Where(d => d.Category != -7 && d.Category != -2 && SObject.isPotentialBasicShipped(d.ItemId, d.Category, d.ObjectType)).Select(d => d.ItemId).ToList();
            peces = objetos.Where(d => d.ObjectType == "Fish" && !(d.RawData is ObjectData && ((ObjectData)d.RawData).ExcludeFromFishingCollection)).Select(d => d.QualifiedItemId).ToList();
        }

        private static string Producto(string receta, bool fabricacion)
        {
            string[] c = receta.Split('/'); string id = c[2].Split(' ')[0];
            return id.StartsWith("(") ? id : (fabricacion && c.Length > 3 && c[3] == "true" ? "(BC)" : "(O)") + id;
        }

        private static Obj Cosa(string q) { var d = ItemRegistry.GetDataOrErrorItem(q); return new Obj().Con("q", d.QualifiedItemId).Con("n", d.DisplayName); }

        public static object Leer(Farmer j)
        {
            Preparar();
            var hechos = new List<string>(); var cuentas = new Obj(); var faltan = new Obj();
            foreach (int id in j.achievements) hechos.Add(id.ToString());
            Action<string, bool> marcar = delegate(string id, bool si) { if (si && !hechos.Contains(id)) hechos.Add(id); };
            Action<string, long, long> cuenta = delegate(string id, long van, long de) { cuentas[id] = new long[] { van, de }; };

            long oro = j.totalMoneyEarned; int[] metas = { 15000, 50000, 250000, 1000000, 10000000 };
            for (int i = 0; i < metas.Length; i++) cuenta(i.ToString(), oro, metas[i]);

            int cinco = 0, diez = 0;
            foreach (Friendship f in j.friendshipData.Values) { if (f.Points >= 1250) cinco++; if (f.Points >= 2500) diez++; }
            cuenta("6", cinco, 1); cuenta("11", cinco, 4); cuenta("12", cinco, 10); cuenta("13", cinco, 20); cuenta("7", diez, 1); cuenta("9", diez, 8);

            var sinCocinar = platos.Where(r => !(j.cookingRecipes.ContainsKey(r.Key) && j.recipesCooked.ContainsKey(r.Value.Substring(3)))).Select(r => r.Value).ToList();
            int cocinados = platos.Count - sinCocinar.Count; cuenta("15", cocinados, 10); cuenta("16", cocinados, 25); cuenta("17", cocinados, platos.Count);
            faltan["17"] = sinCocinar.Select(q => Cosa(q)).ToList();

            var sinFabricar = fabricables.Where(r => !(j.craftingRecipes.ContainsKey(r.Key) && j.craftingRecipes[r.Key] > 0)).Select(r => r.Value).ToList();
            int fabricados = fabricables.Count - sinFabricar.Count; cuenta("20", fabricados, 15); cuenta("21", fabricados, 30); cuenta("22", fabricados, fabricables.Count);
            faltan["22"] = sinFabricar.Select(q => Cosa(q)).ToList();

            var sinPescar = peces.Where(q => !j.fishCaught.ContainsKey(q)).ToList(); int especies = peces.Count - sinPescar.Count;
            cuenta("24", especies, 10); cuenta("25", especies, 24); cuenta("26", especies, peces.Count);
            cuenta("27", peces.Where(q => j.fishCaught.ContainsKey(q)).Sum(q => (long)j.fishCaught[q][0]), 100); faltan["26"] = sinPescar.Select(q => Cosa(q)).ToList();

            cuenta("18", Math.Min(1, j.HouseUpgradeLevel), 1); cuenta("19", Math.Min(2, j.HouseUpgradeLevel), 2);
            int donado = Game1.netWorldState.Value.MuseumPieces.Length; cuenta("28", donado, 40); cuenta("5", donado, LibraryMuseum.totalArtifacts);
            cuenta("29", Game1.stats.QuestsCompleted, 10); cuenta("30", Game1.stats.QuestsCompleted, 40);

            int completos = 0, cultivos = 0; long mayor = 0; var pocos = new List<Obj>();
            foreach (var c in Game1.cropData.Values)
            {
                int n; j.basicShipped.TryGetValue(c.HarvestItemId, out n);
                if (c.CountForMonoculture && n > mayor) mayor = n;
                if (!c.CountForPolyculture) continue;
                cultivos++; if (n >= 15) completos++; else pocos.Add(Cosa("(O)" + c.HarvestItemId));
            }
            cuenta("31", completos, cultivos); cuenta("32", mayor, 300); faltan["31"] = pocos;

            var sinEnviar = enviables.Where(id => !j.basicShipped.ContainsKey(id)).ToList();
            cuenta("34", enviables.Count - sinEnviar.Count, enviables.Count); faltan["34"] = sinEnviar.Select(id => Cosa("(O)" + id)).ToList();

            var sinLeer = Libros.Where(l => j.stats.Get(l) == 0).ToList(); cuenta("35", Libros.Length - sinLeer.Count, Libros.Length); faltan["35"] = sinLeer.Select(l => Cosa("(O)" + l)).ToList();
            cuenta("39", Math.Min(8, Math.Max(0, Game1.netWorldState.Value.TimesFedRaccoons - 1)), 8);

            // Los que solo existen en Steam o GOG no quedan en la partida: se deducen con las condiciones del juego
            marcar("Achievement_LocalLegend", j.eventsSeen.Contains("191393")); marcar("Achievement_Joja", j.eventsSeen.Contains("502261"));
            marcar("Achievement_PrairieKing", j.stats.Get("completedPrairieKing") > 0); marcar("Achievement_FectorsChallenge", j.stats.Get("completedPrairieKingWithoutDying") > 0);
            marcar("Achievement_TheBottom", j.deepestMineLevel >= 120); if (j.deepestMineLevel < 120) cuenta("Achievement_TheBottom", j.deepestMineLevel, 120);
            marcar("Achievement_FullHouse", j.isMarriedOrRoommates() && j.getChildrenCount() >= 2);
            marcar("Achievement_KeeperOfTheMysticRings", j.hasCompletedAllMonsterSlayerQuests.Value); marcar("Achievement_Stardrop", Utility.foundAllStardrops(j));
            int[] niveles = { j.farmingLevel.Value, j.fishingLevel.Value, j.foragingLevel.Value, j.miningLevel.Value, j.combatLevel.Value };
            int alDiez = niveles.Count(n => n >= 10); marcar("Achievement_SingularTalent", alDiez > 0); marcar("Achievement_MasterOfTheFiveWays", alDiez == 5);
            cuenta("Achievement_SingularTalent", niveles.Max(), 10); cuenta("Achievement_MasterOfTheFiveWays", alDiez, 5);

            return new Obj().Con("hechos", hechos).Con("cuentas", cuentas).Con("faltan", faltan);
        }
    }
}
