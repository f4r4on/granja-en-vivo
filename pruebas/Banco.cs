// Banco de pruebas: abre una COPIA de una partida con las clases reales del juego, sin ventana ni SMAPI.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Threading;
using GranjaEnVivo;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;

static class Arranque
{
    static int Main(string[] a)
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object s, ResolveEventArgs e)
        {
            string n = new AssemblyName(e.Name).Name + ".dll";
            foreach (string d in new[] { a[0], a[1] }) { string p = Path.Combine(d, n); if (File.Exists(p)) return Assembly.LoadFrom(p); }
            return null;
        };
        Directory.SetCurrentDirectory(a[0]);
        return Banco.Correr(a);
    }
}

static class Banco
{
    static int fallos;
    static void Ver(string que, bool bien, string extra = "") { if (!bien) fallos++; Console.WriteLine((bien ? "OK    " : "FALLO ") + que + " " + extra); }

    class Servicios : IServiceProvider { public object GetService(Type t) { return null; } }

    /// <summary>Sin tarjeta gráfica: las texturas se sustituyen por objetos vacíos.</summary>
    class Contenido : LocalizedContentManager
    {
        public Contenido(string r) : base(new Servicios(), r) { }
        static bool Tex(Type t) { return t == typeof(Microsoft.Xna.Framework.Graphics.Texture2D); }
        static T Vacia<T>() { object o = FormatterServices.GetUninitializedObject(typeof(T)); GC.SuppressFinalize(o);
            foreach (FieldInfo c in typeof(T).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) if (c.FieldType == typeof(int) && (c.Name == "width" || c.Name == "height" || c.Name == "ActualWidth" || c.Name == "ActualHeight" || c.Name.Contains("ActualWidth") || c.Name.Contains("ActualHeight"))) c.SetValue(o, 512);
            return (T)o; }
        public override T Load<T>(string n) { return Tex(typeof(T)) ? Vacia<T>() : base.Load<T>(n); }
        public override T Load<T>(string n, LanguageCode l) { return Tex(typeof(T)) ? Vacia<T>() : base.Load<T>(n, l); }
        public override LocalizedContentManager CreateTemporary() { return new Contenido(this.RootDirectory); }
    }

    class SinPantalla : xTile.Display.IDisplayDevice
    {
        public void LoadTileSheet(xTile.Tiles.TileSheet t) { } public void DisposeTileSheet(xTile.Tiles.TileSheet t) { }
        public void BeginScene(Microsoft.Xna.Framework.Graphics.SpriteBatch b) { } public void SetClippingRegion(xTile.Dimensions.Rectangle r) { }
        public void DrawTile(xTile.Tiles.Tile t, xTile.Dimensions.Location l, float d) { } public void EndScene() { }
    }

    static void Poner(Type t, string campo, object v, object en = null)
    {
        FieldInfo f = t.GetField(campo, BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (f == null) throw new Exception("sin campo " + campo); f.SetValue(en, v);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int Correr(string[] a)
    {
        var g = (Game1)FormatterServices.GetUninitializedObject(typeof(Game1));
        GC.SuppressFinalize(g);
        Game1.game1 = g;
        var locs = new List<GameLocation>(); Poner(typeof(Game1), "_locations", locs, g);
        Game1.content = new Contenido(Path.Combine(a[0], "Content"));
        LocalizedContentManager.CurrentLanguageCode = LocalizedContentManager.LanguageCode.es;
        Game1.netWorldState = new Netcode.NetRoot<StardewValley.Network.NetWorldState>(new StardewValley.Network.NetWorldState());
        foreach (string m in new[] { "objectData", "bigCraftableData", "cropData", "characterData", "toolData", "buildingData", "farmAnimalData", "weaponData", "shirtData", "pantsData", "mannequinData", "fruitTreeData", "floorPathData", "jukeboxTrackData", "petData", "locationData" })
        {
            try
            {
                FieldInfo f = typeof(Game1).GetField(m, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                string cargador = new Dictionary<string, string> { { "objectData", "Objects" }, { "bigCraftableData", "BigCraftables" }, { "cropData", "Crops" }, { "characterData", "Characters" }, { "toolData", "Tools" }, { "buildingData", "Buildings" }, { "farmAnimalData", "FarmAnimals" }, { "weaponData", "Weapons" }, { "shirtData", "Shirts" }, { "pantsData", "Pants" }, { "mannequinData", "Mannequins" }, { "fruitTreeData", "FruitTrees" }, { "floorPathData", "FloorsAndPaths" }, { "jukeboxTrackData", "JukeboxTracks" }, { "petData", "Pets" }, { "locationData", "Locations" } }[m];
                f.SetValue(null, typeof(DataLoader).GetMethod(cargador).Invoke(null, new object[] { Game1.content }));
            }
            catch (Exception e) { Console.WriteLine("  datos " + m + ": " + (e.InnerException ?? e).Message); }
        }
        typeof(ItemRegistry).GetMethod("RegisterItemTypes", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, null);
        CraftingRecipe.InitShared();
        Poner(typeof(Game1), "_player", new Farmer());
        g.xTileContent = new Contenido(Path.Combine(a[0], "Content")); Game1.mapDisplayDevice = new SinPantalla();
        Game1.random = new Random(1); Poner(typeof(Game1), "locationContextData", DataLoader.LocationContexts(Game1.content));
        SaveGame sg;
        using (var s = File.OpenRead(a[2])) sg = (SaveGame)SaveGame.serializer.Deserialize(s);
        Console.WriteLine("Partida: " + sg.player.Name + " / " + sg.player.farmName.Value + ", dia " + sg.dayOfMonth + " " + sg.currentSeason + " año " + sg.year + ", " + sg.locations.Count + " lugares");
        locs.AddRange(sg.locations);
        Poner(typeof(Game1), "_player", sg.player);
        try { Game1.serverHost = new StardewValley.Network.NetFarmerRoot(sg.player); } catch (Exception e) { Console.WriteLine("  serverHost: " + e.Message); }
        Game1.dayOfMonth = sg.dayOfMonth; Game1.year = sg.year; Game1.season = (Season)Enum.Parse(typeof(Season), sg.currentSeason, true); Game1.timeOfDay = 600; Game1.uniqueIDForThisGame = sg.uniqueIDForThisGame;
        Game1.buffsDisplay = (StardewValley.Menus.BuffsDisplay)FormatterServices.GetUninitializedObject(typeof(StardewValley.Menus.BuffsDisplay));
        foreach (GameLocation l in locs) foreach (NPC n in l.characters) n.currentLocation = l;
        Farmer yo = Game1.player; yo.buffs.SetOwner(yo); yo.currentLocation = Game1.getLocationFromName("Farm");
        var lector = new Lector(delegate(string q, Exception e) { fallos++; Console.WriteLine("FALLO " + q + " " + e); });
        string json = lector.Leer();
        File.WriteAllText(a[3], json);
        Console.WriteLine("estado: " + json.Length + " bytes");
        if (a.Length > 4)
        {
            // Solo anotar el guardado: probar.ps1 -Anotar <carpeta del mod>
            // El banco no arranca el tiempo ni la suerte del día: se toman del archivo. El tiempo de mañana no se anota.
            string tiempo = sg.isLightning ? "Storm" : sg.isRaining ? "Rain" : sg.isSnowing ? "Snow" : sg.isDebrisWeather ? "Wind" : "Sun";
            json = System.Text.RegularExpressions.Regex.Replace(json, "\"tiempo\":\"[^\"]*\"", "\"tiempo\":\"" + tiempo + "\"");
            json = System.Text.RegularExpressions.Regex.Replace(json, "\"suerte\":[-0-9.]+", "\"suerte\":" + sg.dailyLuck.ToString(System.Globalization.CultureInfo.InvariantCulture));
            new Guardado(a[4], Program.GetSavesFolder()).Anotar(Game1.uniqueIDForThisGame.ToString(), json);
            Console.WriteLine("Guardado anotado en " + a[4]); return 0;
        }
        Pruebas(lector, a);
        Console.WriteLine(fallos == 0 ? "TODO BIEN" : fallos + " FALLOS");
        return fallos;
    }

    static HoeDirt Plantar(GameLocation l, int x, int y, string semilla, int agua, int noches)
    {
        var t = new HoeDirt(agua, l); var p = new Vector2(x, y);
        l.terrainFeatures.Remove(p); l.objects.Remove(p); l.terrainFeatures.Add(p, t);
        t.crop = new Crop(semilla, x, y, l);
        for (int i = 0; i < noches; i++) t.crop.newDay(1);
        return t;
    }

    static void Pruebas(Lector lector, string[] a)
    {
        Farmer yo = Game1.player; GameLocation inv = Game1.getLocationFromName("Greenhouse"); Farm granja = Game1.getFarm();
        // 1. Crecimiento: el juego hace crecer cada cultivo y debe madurar justo el día anunciado
        int n = 0, mal = 0; string cuales = "";
        foreach (var par in Game1.cropData)
        {
            var t = Plantar(inv, 5, 5, par.Key, 1, 0);
            if (t.crop == null || t.crop.phaseDays.Count == 0) continue;
            if (t.crop.isWildSeedCrop() || t.crop.replaceWithObjectOnFullGrown.Value != null) continue;
            for (int parcial = 0; parcial < 40; parcial++)
            {
                int dicho = t.readyForHarvest() ? 0 : Lector.DiasQueFaltan(t.crop), real = 0;
                if (dicho == 0) break;
                var copia = Plantar(inv, 6, 5, par.Key, 1, parcial);
                while (!copia.readyForHarvest() && real < 60) { copia.crop.newDay(1); real++; }
                n++; if (real != dicho) { mal++; cuales += par.Key + "@" + parcial + ":" + dicho + "/" + real + " "; }
                t.crop.newDay(1);
            }
            if (t.crop.RegrowsAfterHarvest())
            {
                t.crop.fullyGrown.Value = true; t.crop.dayOfCurrentPhase.Value = t.crop.GetData().RegrowDays;
                int dicho = Lector.DiasQueFaltan(t.crop), real = 0; while (!t.readyForHarvest() && real < 60) { t.crop.newDay(1); real++; }
                n++; if (real != dicho) { mal++; cuales += par.Key + " rebrote "; }
            }
        }
        inv.terrainFeatures.Clear();
        Ver("dias que faltan (" + n + " casos)", mal == 0 && n > 200, cuales);

        Game1.currentLocation = granja;
        // 2. Recuento
        granja.terrainFeatures.Clear();
        for (int i = 0; i < 12; i++) Plantar(granja, 60 + i, 20, "472", 0, 1);          // chirivías secas
        for (int i = 0; i < 5; i++) Plantar(granja, 60 + i, 21, "474", 1, 2);           // coliflor regada
        for (int i = 0; i < 8; i++) Plantar(granja, 60 + i, 22, "472", 0, 4);           // chirivías listas
        for (int i = 0; i < 3; i++) Plantar(granja, 60 + i, 23, "472", 0, 1).crop.dead.Value = true;
        for (int i = 0; i < 6; i++) Plantar(inv, 5 + i, 6, "479", 0, 3);                // melones en invernadero
        var maceta = new StardewValley.Objects.IndoorPot(new Vector2(3, 3)); inv.objects.Remove(new Vector2(3, 3)); inv.objects.Add(new Vector2(3, 3), maceta);
        maceta.hoeDirt.Value.crop = new Crop("472", 3, 3, inv); maceta.hoeDirt.Value.state.Value = 0;
        Resumen r = lector.Contar();
        Ver("recuento", r.Total == 32 && r.Listas == 8 && r.PorRegar == 12 + 6 + 1 && r.Muertas == 3, r.Total + " total, " + r.Listas + " listas, " + r.PorRegar + " por regar, " + r.Muertas + " muertas");

        // 3. Caja de ventas: calidad y profesiones
        var caja = granja.getShippingBin(yo); caja.Clear();
        caja.Add(ItemRegistry.Create("(O)24", 10)); caja.Add(ItemRegistry.Create("(O)24", 5, 2)); caja.Add(ItemRegistry.Create("(O)190", 2));
        Ver("caja sin profesion", lector.Leer().Contains("\"caja\":{\"total\":960,"), "10x35 + 5x52 + 2x175 = 960");
        yo.professions.Add(Farmer.tiller);
        Ver("caja con Labrador (+10 %)", lector.Leer().Contains("\"caja\":{\"total\":1049,") || lector.Leer().Contains("\"caja\":{\"total\":1054,"), Trozo(lector.Leer(), "\"caja\"", 40));
        yo.professions.Remove(Farmer.tiller);

        // 4. Energía: 270 a 2 por uso son 135 usos, y el 135 deja la energía a 0
        Ver("energia regadera basica", Riego.Usos(270, Riego.Coste(0, 0, false)) == 134);
        Ver("energia nivel 10", Riego.Usos(270, Riego.Coste(0, 10, false)) == 269);
        Ver("energia iridio cargada", Riego.Usos(270, Riego.Coste(4, 10, false)) == 29 && Riego.Coste(4, 10, false) == 9);
        Ver("energia eficiente", Riego.Usos(5, Riego.Coste(0, 0, true)) == -1 && Riego.Usos(0, 2) == 0);
        var regadera = (WateringCan)yo.Items.First(i => i is WateringCan);
        MethodInfo casillas = typeof(Tool).GetMethod("tilesAffected", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        bool iguales = true;
        for (int p = 0; p < 6; p++) iguales &= ((List<Vector2>)casillas.Invoke(regadera, new object[] { new Vector2(20, 20), p, yo })).Count == Riego.Casillas[p];
        Ver("casillas por carga, segun el juego", iguales);

        // 5. Escena de ejemplo para el panel
        regadera.UpgradeLevel = 2; regadera.WaterLeft = 23; yo.Stamina = 61; yo.Money = 3480; Game1.timeOfDay = 940; Game1.weatherForTomorrow = "Rain"; Game1.dayOfMonth = 24;
        Plantar(granja, 70, 25, "474", 0, 1);
        File.WriteAllText(a[3].Replace(".json", "-ejemplo.json"), lector.Leer());
        var reloj = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 50; i++) lector.Leer();
        Ver("lectura rapida", reloj.ElapsedMilliseconds / 50.0 < 16, (reloj.ElapsedMilliseconds / 50.0) + " ms");

        // 6. Servidor
        string panel = Path.Combine(a[1], "panel.html"); var s = new Servidor(8799, a[1], Path.Combine(a[1], "no-existe.js"), Console.WriteLine); s.Iniciar(); s.Estado = "{\"listo\":true}";
        Ver("nadie mira al empezar", !s.AlguienMira);
        using (var c = new System.Net.Http.HttpClient())
        {
            Ver("GET /estado", c.GetStringAsync("http://localhost:8799/estado").Result == "{\"listo\":true}" && s.AlguienMira);
            Ver("POST rechazado", (int)c.PostAsync("http://localhost:8799/estado", new System.Net.Http.StringContent("x")).Result.StatusCode == 405);
            Ver("sin guardado", c.GetStringAsync("http://localhost:8799/guardado.js").Result == "");
            Ver("ruta rara", (int)c.GetAsync("http://localhost:8799/..%2fmanifest.json").Result.StatusCode >= 400);
            Ver("panel", !File.Exists(panel) || c.GetStringAsync("http://localhost:8799/").Result.Contains("vivo"));
            var m = new System.Net.Http.HttpRequestMessage(System.Net.Http.HttpMethod.Get, "http://localhost:8799/estado"); m.Headers.Host = "otra.web";
            Ver("otro host rechazado", (int)c.SendAsync(m).Result.StatusCode >= 400);
        }
        s.Parar();

        // Logros: los recuentos deben coincidir con los del propio juego
        // unas cuantas cosas de cada tipo, incluidas algunas que el juego no cuenta (alga, receta no aprendida, anillo de boda)
        foreach (string p in "(O)145 (O)142 (O)152 (O)372 (O)898 (O)159".Split(' ')) yo.fishCaught[p] = new int[] { 3, 10 };
        foreach (string p in "24 254 16 388 771 145 270 433 74 218".Split(' ')) yo.basicShipped[p] = p == "24" ? 20 : 2;
        yo.cookingRecipes["Pancakes"] = 0; yo.recipesCooked["211"] = 1; yo.recipesCooked["194"] = 2; yo.cookingRecipes["Fried Egg"] = 0; yo.recipesCooked["222"] = 1;
        yo.craftingRecipes["Chest"] = 3; yo.craftingRecipes["Wedding Ring"] = 1; yo.craftingRecipes["Torch"] = 9;
        var lo = (Obj)Logros.Leer(yo); var cu = (Obj)lo["cuentas"]; Func<string, double> pct = delegate(string id) { var v = (long[])cu[id]; return Math.Round((double)v[0] / v[1], 4); };
        Ver("logros: platos", pct("17") == Math.Round((double)Utility.getCookedRecipesPercent(yo), 4), pct("17").ToString());
        Ver("logros: fabricacion", pct("22") == Math.Round((double)Utility.getCraftedRecipesPercent(yo), 4), pct("22").ToString());
        Ver("logros: pescado", pct("26") == Math.Round((double)Utility.getFishCaughtPercent(yo), 4), pct("26").ToString());
        Ver("logros: envios", pct("34") == Math.Round((double)Utility.getFarmerItemsShippedPercent(yo), 4), pct("34").ToString());
        Console.WriteLine("  logros " + Json.Texto(lo["hechos"]) + " " + Json.Texto(cu));

        PruebasExtras(lector, yo, a);

        // 7. El mod completo con un SMAPI simulado
        var h = new Ayudante { DirectoryPath = Path.Combine(Path.GetDirectoryName(a[3]), "mod") }; Directory.CreateDirectory(h.DirectoryPath);
        string yaEstaba = Path.Combine(h.DirectoryPath, "guardado.js"); if (File.Exists(yaEstaba)) File.Delete(yaEstaba);
        string abierta = null; ModEntry.Abrir = delegate(string u) { abierta = u; }; StardewModdingAPI.Mod.M = h; Game1.hudMessages = new List<HUDMessage>();
        string esc = Path.Combine(h.DirectoryPath, "Escritorio de prueba"); Directory.CreateDirectory(esc); ModEntry.Escritorio = esc;
        string lnk = Path.Combine(esc, AccesoDirecto.Nombre); File.Delete(lnk); File.Delete(Path.Combine(h.DirectoryPath, "acceso-directo-creado.txt"));
        File.Copy(Path.Combine(a[1], "GranjaEnVivo.Juego.dll"), Path.Combine(h.DirectoryPath, "GranjaEnVivo.Juego.dll"), true);
        File.Copy(Path.Combine(a[1], "Mi granja.exe"), Path.Combine(h.DirectoryPath, "Mi granja.exe"), true);
        File.Delete(Path.Combine(h.DirectoryPath, "idioma.txt")); File.WriteAllText(Path.Combine(h.DirectoryPath, "panel.html"), "vivo ES"); File.WriteAllText(Path.Combine(h.DirectoryPath, "panel-en.html"), "vivo EN");
        var mod = new ModEntry(); mod.Entry(h); for (int k = 0; k < 4; k++) h.Segundo();
        Ver("espera a saber el idioma", !File.Exists(Path.Combine(h.DirectoryPath, "idioma.txt")) && !File.Exists(lnk) && abierta == null); h.Segundo();
        Ver("acceso directo creado", File.Exists(lnk)); File.Delete(lnk);
        {
            // Juego actualizado: se pide adaptar como mucho tres veces por versión, y nunca si se compiló a mano
            string m = Path.Combine(h.DirectoryPath, "version.txt"), x = Path.Combine(h.DirectoryPath, "Actualizar.exe");
            Ver("sin version.txt no se adapta", Actualizador.HaceFalta(h.DirectoryPath, "1.7.0") == null);
            File.WriteAllText(m, "1.6.15"); File.WriteAllText(x, "");
            Ver("misma versión, no se adapta", Actualizador.HaceFalta(h.DirectoryPath, "1.6.15") == null);
            int veces = 0; for (int k = 0; k < 6; k++) if (Actualizador.HaceFalta(h.DirectoryPath, "1.7.0") == "1.7.0") veces++;
            Ver("versión nueva, se adapta y no insiste", veces == 3);
            Ver("otra versión vuelve a contar", Actualizador.HaceFalta(h.DirectoryPath, "1.7.1") == "1.7.1");
            // Versión nueva del mod en GitHub, con un servidor de mentira que redirige igual
            using (var l = new System.Net.HttpListener())
            {
                l.Prefixes.Add("http://localhost:8797/"); l.Start(); string va = "v0.9.0";
                var hs = new Thread(delegate() { try { while (true) { var c = l.GetContext(); c.Response.StatusCode = 302; c.Response.Headers["Location"] = "https://ejemplo/releases/tag/" + va; c.Response.Close(); } } catch (Exception) { } }); hs.IsBackground = true; hs.Start();
                string antes = Actualizador.Ultima; Actualizador.Ultima = "http://localhost:8797/";
                Ver("ve la versión nueva del mod", Actualizador.HayNueva("0.8.0") == "0.9.0");
                Ver("misma versión o anterior, nada", Actualizador.HayNueva("0.9.0") == null && Actualizador.HayNueva("0.10.0") == null);
                va = "raro"; Ver("respuesta rara, nada", Actualizador.HayNueva("0.8.0") == null);
                l.Stop(); bool fallo = false; try { Actualizador.HayNueva("0.8.0"); } catch (Exception) { fallo = true; } Ver("sin conexión lo dice y no se cuelga", fallo);
                Actualizador.Ultima = antes;
            }
            veces = 0; for (int k = 0; k < 6; k++) if (Actualizador.PuedeActualizar(h.DirectoryPath, "0.9.0")) veces++;
            Ver("actualizar no insiste", veces == 3); File.Delete(Path.Combine(h.DirectoryPath, "intentos-mod.txt"));
            File.Delete(m); File.Delete(x); File.Delete(Path.Combine(h.DirectoryPath, "intentos.txt"));
        }
        Ver("no reaparece si se borra", AccesoDirecto.CrearSiEsLaPrimeraVez(h.DirectoryPath, esc) == null && !File.Exists(lnk));
        for (int k = 0; k < 40 && abierta == null; k++) Thread.Sleep(50);
        Ver("abre el panel al arrancar", abierta == "http://localhost:8731/", abierta);
        File.WriteAllText(Path.Combine(h.DirectoryPath, "config.json"), "{ \"Puerto\": 8731 }"); // otro puerto: el 8732 puede tener una pestaña real mirando
        Ver("lanzador con el juego abierto", Lanzador(h.DirectoryPath) == "http://localhost:8731/");
        File.WriteAllText(Path.Combine(h.DirectoryPath, "config.json"), "{ \"Puerto\": 8799 }");
        Ver("lanzador con el juego cerrado", Lanzador(h.DirectoryPath).EndsWith("panel.html")); File.Delete(Path.Combine(h.DirectoryPath, "config.json"));
        h.Inicio();
        Ver("avisos al empezar el dia", Game1.hudMessages.Count == 2, string.Join(" / ", Game1.hudMessages.Select(m => m.message)));
        using (var c = new System.Net.Http.HttpClient())
        {
            string e = c.GetStringAsync("http://localhost:8731/estado").Result;
            Ver("estado publicado por el mod", e.StartsWith("{\"listo\":true") && e.Contains("\"porRegar\":20"));
            yo.Money = 99; h.Segundo(); Ver("se actualiza cada segundo", c.GetStringAsync("http://localhost:8731/estado").Result.Contains("\"dinero\":99,"));
            string gu = c.GetStringAsync("http://localhost:8731/guardado.js").Result;
            Ver("guardado al empezar el dia", gu.StartsWith("window.GUARDADAS=[{\"guardado\":\"") && gu.Contains("\"porRegar\":20") && !gu.Contains("\"dinero\":99,"));
            h.Titulo(); Ver("al volver al titulo", c.GetStringAsync("http://localhost:8731/estado").Result == "{\"listo\":false}");
        }
        Game1.timeOfDay = 1750; h.Hora(); Ver("sin aviso antes de hora", Game1.hudMessages.Count == 2);
        Game1.timeOfDay = 1800; h.Hora(); Ver("recordatorio de las 18:00", Game1.hudMessages.Count == 3, Game1.hudMessages.Last().message);
        // 8. En inglés: lo mismo, siguiendo el idioma del juego
        using (var c = new System.Net.Http.HttpClient())
        {
            Func<string, string> pide = delegate(string ruta) { return c.GetStringAsync("http://localhost:8731/" + ruta).Result; };
            Ver("panel español", pide("") == "vivo ES" && pide("panel-en.html") == "vivo EN" && File.ReadAllText(Path.Combine(h.DirectoryPath, "idioma.txt")) == "es");
            Idioma.Forzado = "en"; Textos.Forzado = "en"; Idioma.DelJuego = null; int van = Game1.hudMessages.Count; h.Segundo();
            Ver("panel inglés", pide("") == "vivo EN" && pide("panel.html") == "vivo ES");
            File.WriteAllText(Path.Combine(h.DirectoryPath, "config.json"), "{ \"Puerto\": 8799 }");
            Ver("lanzador en inglés", Lanzador(h.DirectoryPath).EndsWith("panel-en.html")); File.Delete(Path.Combine(h.DirectoryPath, "config.json"));
            h.Inicio(); Ver("avisos en inglés", Game1.hudMessages.Skip(van).All(m => m.message.StartsWith("You need to water ") || m.message.EndsWith(" ready to harvest")), string.Join(" / ", Game1.hudMessages.Skip(van).Select(m => m.message)));
            string e = lector.Leer(); Ver("lectura en inglés", e.Contains("\"ln\":\"Farm\"") && !e.Contains("\"ln\":\"Granja\"") && !e.Contains("Mochila"));
            Ver("acceso directo en inglés", AccesoDirecto.Nombre == "My farm.lnk"); Idioma.Forzado = "es"; Textos.Forzado = "es";
        }
        Ver("sin errores en el registro", h.Errores == 0);
    }

    /// <summary>Efectos, mariposa, tablones, maestrías, amistad y contenido de otros mods.</summary>
    static void PruebasExtras(Lector lector, Farmer yo, string[] a)
    {
        // Mariposa: el propio juego la coloca y debe estar donde dice el panel
        Ver("sin bendición no hay mariposa", lector.Leer().Contains("\"mariposa\":null"));
        if (Game1.buffsDisplay == null) Game1.buffsDisplay = (StardewValley.Menus.BuffsDisplay)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(StardewValley.Menus.BuffsDisplay));
        foreach (FieldInfo c in typeof(StardewValley.Menus.BuffsDisplay).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            if (c.FieldType.GetConstructor(Type.EmptyTypes) != null && c.FieldType.IsGenericType && c.GetValue(Game1.buffsDisplay) == null) c.SetValue(Game1.buffsDisplay, Activator.CreateInstance(c.FieldType));
        foreach (Buff b in new[] { new Buff("statue_of_blessings_6"), new Buff("statue_of_blessings_3"), new Buff("dwarfStatue_2") }) yo.applyBuff(b);
        MethodInfo poner = typeof(GameLocation).GetMethod("tryAddPrismaticButterfly", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        foreach (string z in Extras.Zonas)
        {
            GameLocation l = Game1.getLocationFromName(z); l.mapPath.Value = "Maps\\" + z; l.map = new Contenido(Path.Combine(a[0], "Content")).Load<xTile.Map>(l.mapPath.Value);
            Poner(typeof(GameLocation), "loadedMapPath", l.mapPath.Value, l);
        }
        GameLocation donde = yo.currentLocation; uint antes = Game1.stats.DaysPlayed; int bien = 0, dias = 60; string mal = ""; var vistas = new HashSet<string>();
        for (int d = 1; d <= dias; d++)
        {
            Game1.stats.DaysPlayed = (uint)d; yo.currentLocation = donde; var p = (Obj)Extras.Mariposa(yo); int puestas = 0; bool ok = true; string real = "";
            foreach (string z in Extras.Zonas)
            {
                GameLocation l = Game1.getLocationFromName(z); l.critters = new List<StardewValley.BellsAndWhistles.Critter>(); poner.Invoke(l, null);
                foreach (var c in l.critters)
                {
                    puestas++; real = "" + c.position / 64; ok &= z == (string)p["l"] && (int)(c.position.X / 64) == (int)p["x"] && (int)(c.position.Y / 64) == (int)p["y"];
                    yo.currentLocation = l; var v = (Obj)Extras.Mariposa(yo); ok &= (bool)v["vista"] && (string)v["l"] == z; vistas.Add(z);
                }
                l.critters = null;
            }
            if (ok && puestas == 1) bien++; else mal += d + ":" + p["l"] + "/" + puestas + " " + p["x"] + "," + p["y"] + " juego " + real + "; ";
        }
        Game1.stats.DaysPlayed = antes; yo.currentLocation = donde;
        Ver("mariposa: zona y casilla como el juego (" + dias + " días, " + vistas.Count + " zonas)", bien == dias, mal);
        string e = lector.Leer();
        Ver("efectos de las estatuas", e.Contains("\"id\":\"statue_of_blessings_3\"") && e.Contains("\"id\":\"dwarfStatue_2\"") && !e.Contains("{0}"), Trozo(e, "\"bufos\"", 420));
        yo.applyBuff(new Buff("statue_of_blessings_0")); yo.applyBuff(new Buff("statue_of_blessings_1")); e = lector.Leer();
        Ver("lo que suma cada efecto", e.Contains("\"Speed\":") && e.Contains("\"LuckLevel\":1"));
        yo.applyBuff(new Buff("statue_of_blessings_2")); Ver("energía infinita al regar", lector.Leer().Contains("\"usos\":-1"), Trozo(lector.Leer(), "\"riego\"", 200)); yo.buffs.Remove("statue_of_blessings_2");
        yo.buffs.Remove("statue_of_blessings_6"); Ver("mariposa atrapada, desaparece", lector.Leer().Contains("\"mariposa\":null"));

        // Tablones
        yo.questLog.Clear(); var q = new StardewValley.Quests.ItemDeliveryQuest(); q.target.Value = "Penny"; q.ItemId.Value = "(O)24"; q.number.Value = 2; q.dailyQuest.Value = true; q.daysLeft.Value = 2;
        q.parts.Clear(); q.dialogueparts.Clear(); Poner(typeof(StardewValley.Quests.Quest), "_loadedDescription", true, q); q.questTitle = "Encargo"; q.questDescription = "Trae chirivías"; q.currentObjective = "Lleva 2"; Poner(typeof(StardewValley.Network.NetWorldState), "<QuestOfTheDay>k__BackingField", q, Game1.netWorldState.Value); e = lector.Leer();
        Ver("necesito ayuda", e.Contains("\"quien\":\"Penny\",\"q\":\"(O)24\"") && e.Contains("\"aceptada\":false"), Trozo(e, "\"ayuda\"", 300));
        yo.questLog.Add(q); yo.acceptedDailyQuest.Value = true; e = lector.Leer();
        Ver("petición aceptada, fuera del diario", e.Contains("\"aceptada\":true,\"activas\":[{") && e.Contains("\"encargos\":[]"));
        yo.team.availableSpecialOrders.Clear(); yo.team.availableSpecialOrders.Add(StardewValley.SpecialOrders.SpecialOrder.GetSpecialOrder("Clint", 1)); yo.team.availableSpecialOrders.Add(StardewValley.SpecialOrders.SpecialOrder.GetSpecialOrder("Willy", 1));
        yo.team.AddSpecialOrder("Robin2", 1, false); e = lector.Leer();
        Ver("pedidos especiales", e.Contains("\"k\":\"Clint\"") && e.Contains("\"k\":\"Willy\"") && e.Contains("\"k\":\"Robin2\""), Trozo(e, "\"pedidos\"", 900));

        // Maestrías
        yo.stats.Set("MasteryExp", 26000); yo.stats.Set("mastery_1", 1); e = lector.Leer();
        Ver("maestrías", e.Contains("\"exp\":26000,\"nivel\":2,") && e.Contains("\"hechas\":[false,true,false,false,false]"), Trozo(e, "\"maestrias\"", 160));

        // Amistad: sube y baja con el juego
        if (!yo.friendshipData.ContainsKey("Penny")) yo.friendshipData.Add("Penny", new Friendship(0));
        NPC penny = Game1.getCharacterFromName("Penny"); yo.friendshipData["Penny"].Points = 1000; yo.changeFriendship(20, penny); Ver("la amistad sube", yo.friendshipData["Penny"].Points > 1000 && lector.Leer().Contains("\"Penny\":" + yo.friendshipData["Penny"].Points));
        yo.changeFriendship(-300, penny); Ver("la amistad baja", yo.friendshipData["Penny"].Points < 1000 && lector.Leer().Contains("\"Penny\":" + yo.friendshipData["Penny"].Points));
        Game1.NPCGiftTastes = DataLoader.NpcGiftTastes(Game1.content);
        Item soso = null; foreach (string id in new[] { "(O)388", "(O)390", "(O)286", "(O)176", "(O)16", "(O)334" }) { Item i = ItemRegistry.Create(id); if (penny.getGiftTasteForThisItem(i) == 8) soso = i; }
        Console.WriteLine("  neutro para Penny: " + (soso == null ? "-" : soso.DisplayName));

        // Sin otros mods, nada del juego debe parecer de otro mod
        var co = new HashSet<string>(); var cv = new HashSet<string>(); OtrosMods.Conocidos(File.ReadAllText(Path.Combine(a[1], "panel.html")), co, cv);
        var limpio = new Otros(co.ToList(), cv.ToList()); string nada = null; int vl = 0; while (nada == null && vl++ < 5000) nada = limpio.Seguir(10);
        Ver("sin otros mods, nada de más (" + co.Count + " objetos, " + cv.Count + " vecinos)", nada != null && nada.StartsWith("{\"items\":[],") && nada.EndsWith("\"vecinos\":[]}"), (nada ?? "nulo").Substring(0, Math.Min(900, (nada ?? "nulo").Length)));

        // Otros mods: un objeto, uno roto y un vecino que la guía no conoce
        Game1.objectData["Prueba.Mod_Baya"] = new StardewValley.GameData.Objects.ObjectData { Name = "Prueba.Mod_Baya", DisplayName = "Baya lunar", Description = "De otro mod", Type = "Basic", Category = -79, Price = 123, Edibility = 20 };
        Game1.objectData["Prueba.Mod_Rota"] = new StardewValley.GameData.Objects.ObjectData { Name = null, DisplayName = null, Texture = "No\\Existe" };
        var ficha = new StardewValley.GameData.Characters.CharacterData { DisplayName = "Luna", BirthSeason = Season.Summer, BirthDay = 9, CanBeRomanced = true }; Game1.characterData["Prueba.Mod_Luna"] = ficha;
        ItemRegistry.ResetCache();
        var ob = new List<string>(); foreach (var t in ItemRegistry.ItemTypes) foreach (string id in t.GetAllIds()) if (!id.StartsWith("Prueba")) ob.Add(t.Identifier + id);
        var otros = new Otros(ob, Game1.characterData.Keys.Where(k => k != "Prueba.Mod_Luna").ToList()); string r = null; int vueltas = 0; while (r == null && vueltas++ < 2000) r = otros.Seguir(10);
        Ver("objeto de otro mod", r != null && r.Contains("\"n\":\"Baya lunar\"") && r.Contains("\"p\":123"), (r ?? "").Substring(0, Math.Min(400, (r ?? "").Length)));
        Ver("vecino de otro mod", r != null && r.Contains("\"id\":\"Prueba.Mod_Luna\",\"n\":\"Luna\",\"bs\":1,\"bd\":9"));
        File.WriteAllText(a[3].Replace(".json", "-otros.js"), "window.OTROS={\"sello\":\"prueba\"," + r.Substring(1) + ";");
        yo.addItemToInventory(ItemRegistry.Create("(O)Prueba.Mod_Baya", 3)); Ver("la partida se lee igual con otros mods", lector.Leer().Contains("\"fallos\":[]"), Trozo(lector.Leer(), "\"fallos\"", 200));
        lector.Sello = "prueba"; yo.applyBuff(new Buff("statue_of_blessings_6")); File.WriteAllText(a[3].Replace(".json", "-ejemplo.json"), lector.Leer());
        foreach (string id in yo.buffs.AppliedBuffs.Keys.ToList()) yo.buffs.Remove(id);
    }

    class Ayudante : StardewModdingAPI.IModHelper, StardewModdingAPI.IMonitor, StardewModdingAPI.Events.IModEvents, StardewModdingAPI.Events.IGameLoopEvents, StardewModdingAPI.IInputHelper, StardewModdingAPI.Events.IDisplayEvents, StardewModdingAPI.Events.IInputEvents
    {
        public string DirectoryPath { get; set; } public int Errores;
        public StardewModdingAPI.Events.IModEvents Events { get { return this; } }
        public StardewModdingAPI.Events.IGameLoopEvents GameLoop { get { return this; } }
        public StardewModdingAPI.IInputHelper Input { get { return this; } } public void Suppress(StardewModdingAPI.SButton b) { }
        StardewModdingAPI.Events.IInputEvents StardewModdingAPI.Events.IModEvents.Input { get { return this; } } public StardewModdingAPI.Events.IDisplayEvents Display { get { return this; } }
        public event EventHandler<StardewModdingAPI.Events.RenderedActiveMenuEventArgs> RenderedActiveMenu; public event EventHandler<StardewModdingAPI.Events.ButtonPressedEventArgs> ButtonPressed;
        public T ReadConfig<T>() where T : class, new() { T c = new T(); ((Config)(object)c).Puerto = 8731; return c; }
        public void Log(string m, StardewModdingAPI.LogLevel n) { if (n >= StardewModdingAPI.LogLevel.Warn) Errores++; Console.WriteLine("  [mod] " + m); }
        public event EventHandler<StardewModdingAPI.Events.OneSecondUpdateTickedEventArgs> OneSecondUpdateTicked;
        public event EventHandler<StardewModdingAPI.Events.DayStartedEventArgs> DayStarted;
        public event EventHandler<StardewModdingAPI.Events.TimeChangedEventArgs> TimeChanged;
        public event EventHandler<StardewModdingAPI.Events.ReturnedToTitleEventArgs> ReturnedToTitle;
        public void Inicio() { DayStarted(this, null); } public void Segundo() { OneSecondUpdateTicked(this, null); }
        public void Hora() { TimeChanged(this, new StardewModdingAPI.Events.TimeChangedEventArgs()); } public void Titulo() { ReturnedToTitle(this, null); }
    }

    static string Lanzador(string carpeta)
    {
        string f = Path.Combine(carpeta, "destino.txt"); File.Delete(f);
        System.Diagnostics.Process.Start(Path.Combine(carpeta, "Mi granja.exe"), "--decir \"" + f + "\"").WaitForExit(15000);
        return File.Exists(f) ? File.ReadAllText(f) : "";
    }

    static string Trozo(string s, string de, int n) { int i = s.IndexOf(de); return i < 0 ? "" : s.Substring(i, Math.Min(n, s.Length - i)); }
}
