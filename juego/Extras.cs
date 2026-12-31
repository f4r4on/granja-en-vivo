using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Netcode;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Buffs;
using StardewValley.Menus;
using StardewValley.Quests;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;

namespace GranjaEnVivo
{
    /// <summary>Efectos activos, mariposa prismática, tablones y maestrías. Solo lee.</summary>
    public static class Extras
    {
        /* ---------- efectos ---------- */

        /// <summary>min: segundos que quedan, o -1 si dura todo el día. ef: lo que suma cada efecto, con el nombre que le da el juego.</summary>
        public static object Bufos(Farmer j)
        {
            var r = new List<object>();
            foreach (Buff b in j.buffs.AppliedBuffs.Values.ToList())
            {
                if (!b.visible) continue;
                var ef = new Obj();
                if (b.effects != null)
                    foreach (FieldInfo f in typeof(BuffEffects).GetFields(BindingFlags.Public | BindingFlags.Instance))
                    {
                        var v = f.GetValue(b.effects) as NetFloat;
                        if (v != null && Math.Abs(v.Value) > 0.0001f) ef[f.Name] = v.Value;
                    }
                string d = b.description ?? "";
                if (b.id == "statue_of_blessings_3") d = d.Replace("{0}", j.stats.Get("blessingOfWaters").ToString());
                r.Add(new Obj().Con("id", b.id).Con("n", Primero(b.displayName, b.displaySource, b.source, b.id)).Con("d", d)
                    .Con("de", b.displaySource).Con("s", b.millisecondsDuration == Buff.ENDLESS ? -1 : b.millisecondsDuration / 1000).Con("ef", ef));
            }
            return r;
        }

        private static string Primero(params string[] textos) { return textos.FirstOrDefault(t => !string.IsNullOrEmpty(t)); }

        /* ---------- mariposa prismática ---------- */

        private const string Bendicion = "statue_of_blessings_6";
        /// <summary>En el mismo orden que GameLocation.tryAddPrismaticButterfly: el sorteo depende de él.</summary>
        public static readonly string[] Zonas = { "Forest", "Town", "Beach", "Mountain", "Woods", "BusStop", "Backwoods" };

        /// <summary>
        /// Dónde está hoy. Si el jugador está en la zona, la posición real, porque vuela; si no, la casilla en la que aparecerá al entrar.
        /// Repite el sorteo del juego, que depende del día, de la partida y del jugador. null si no hay bendición o ya se ha atrapado.
        /// </summary>
        public static object Mariposa(Farmer j)
        {
            if (!j.hasBuff(Bendicion)) return null;
            GameLocation aqui = j.currentLocation;
            if (aqui != null && aqui.critters != null)
                foreach (Critter c in aqui.critters)
                {
                    var m = c as Butterfly;
                    if (m != null && m.isPrismatic) return new Obj().Con("l", aqui.Name == "BeachNightMarket" ? "Beach" : aqui.Name).Con("x", (int)(m.position.X / 64f)).Con("y", (int)(m.position.Y / 64f)).Con("vista", true);
                }
            Random r = Utility.CreateDaySaveRandom(j.UniqueMultiplayerID % 10000, 0.0, 0.0);
            string zona = Zonas[r.Next(Zonas.Length)];
            var o = new Obj().Con("l", zona).Con("vista", false);
            GameLocation l = Game1.getLocationFromName(zona);
            if (l == null || l.Map == null) return o;
            Vector2 p = l.getRandomTile(r);
            for (int i = 0; i < 32 && !l.isTileLocationOpen(p); i++) p = l.getRandomTile(r);
            return o.Con("x", (int)p.X).Con("y", (int)p.Y);
        }

        /* ---------- tablones ---------- */

        /// <summary>La petición de «Necesito ayuda» de hoy y las que ya estén aceptadas.</summary>
        public static object Ayuda(Farmer j)
        {
            Quest hoy = Game1.questOfTheDay;
            var activas = new List<object>();
            foreach (Quest q in j.questLog) if (q != null && q.dailyQuest.Value) activas.Add(Peticion(q).Con("dias", q.GetDaysLeft()).Con("hecho", q.completed.Value));
            return new Obj().Con("hoy", hoy == null || string.IsNullOrEmpty(hoy.questDescription) ? null : Peticion(hoy)).Con("aceptada", j.acceptedDailyQuest.Value).Con("activas", activas);
        }

        private static Obj Peticion(Quest q)
        {
            string quien = null, item = null, monstruo = null; int num = 0, llevas = 0, premio = q.GetMoneyReward();
            var e = q as ItemDeliveryQuest; var m = q as ResourceCollectionQuest; var p = q as FishingQuest; var s = q as SlayMonsterQuest;
            if (e != null)
            {
                quien = e.target.Value; item = e.ItemId.Value; num = e.number.Value;
                Item i = premio > 0 || item == null ? null : ItemRegistry.Create(item, 1, 0, true);
                if (i != null) premio = e.GetGoldRewardPerItem(i) * num;
            }
            else if (m != null) { quien = m.target.Value; item = m.ItemId.Value; num = m.number.Value; llevas = m.numberCollected.Value; premio = Math.Max(premio, m.reward.Value); }
            else if (p != null) { quien = p.target.Value; item = p.ItemId.Value; num = p.numberToFish.Value; llevas = p.numberFished.Value; premio = Math.Max(premio, p.reward.Value); }
            else if (s != null) { quien = s.target.Value; monstruo = s.monsterName.Value; num = s.numberToKill.Value; llevas = s.numberKilled.Value; premio = Math.Max(premio, s.reward.Value); }
            return new Obj().Con("n", q.GetName()).Con("d", q.GetDescription()).Con("o", string.Join(" ", q.GetObjectiveDescriptions())).Con("quien", quien)
                .Con("q", item == null ? null : ItemRegistry.QualifyItemId(item) ?? item).Con("m", monstruo).Con("num", num).Con("llevas", llevas).Con("premio", premio);
        }

        /// <summary>Pedidos especiales: los que se ofrecen esta semana y los que están en marcha. tipo: "" del pueblo, "Qi" del Sr. Qi.</summary>
        public static object Pedidos(Farmer j)
        {
            var hay = new List<object>(); var activos = new List<object>();
            foreach (SpecialOrder o in j.team.availableSpecialOrders) if (o != null) hay.Add(Pedido(o));
            foreach (SpecialOrder o in j.team.specialOrders) if (o != null) activos.Add(Pedido(o).Con("dias", o.GetDaysLeft()).Con("hecho", o.questState.Value == SpecialOrderStatus.Complete));
            return new Obj().Con("abierto", SpecialOrder.IsSpecialOrdersBoardUnlocked()).Con("aceptados", j.team.acceptedSpecialOrderTypes.ToList()).Con("hay", hay).Con("activos", activos);
        }

        private static Obj Pedido(SpecialOrder o)
        {
            var ob = new List<object>();
            List<string> textos = o.GetObjectiveDescriptions();
            foreach (OrderObjective x in o.objectives) ob.Add(new Obj().Con("t", ob.Count < textos.Count ? textos[ob.Count] : "").Con("llevas", x.GetCount()).Con("total", x.GetMaxCount()).Con("hecho", x.IsComplete()));
            var datos = o.GetData();
            return new Obj().Con("k", o.questKey.Value).Con("n", o.GetName()).Con("d", o.GetDescription()).Con("quien", o.requester.Value).Con("tipo", o.orderType.Value ?? "")
                .Con("plazo", datos == null ? null : datos.Duration.ToString()).Con("premio", Math.Max(0, o.GetMoneyReward())).Con("ob", ob);
        }

        /* ---------- maestrías ---------- */

        /// <summary>Por orden del juego: agricultura, pesca, recolección, minería y combate.</summary>
        public static object Maestrias(Farmer j)
        {
            var hechas = new List<object>();
            for (int i = 0; i < 5; i++) hechas.Add(j.stats.Get("mastery_" + i) > 0);
            return new Obj().Con("exp", (long)j.stats.Get("MasteryExp")).Con("nivel", MasteryTrackerMenu.getCurrentMasteryLevel()).Con("gastados", (int)j.stats.Get("masteryLevelsSpent"))
                .Con("hechas", hechas).Con("habilidades", new[] { j.farmingLevel.Value, j.fishingLevel.Value, j.foragingLevel.Value, j.miningLevel.Value, j.combatLevel.Value });
        }
    }
}
