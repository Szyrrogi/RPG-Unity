using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using RPG.Dialogue;
using RPG.Prototype;
using Wall = RPG.Prototype.ProceduralSprites.WallStyle;
using Window = RPG.Prototype.ProceduralSprites.WallWindow;

namespace RPG.EditorTools
{
    /// Wschodnia część mapy: karczma Pod Złotym Kuflem (start drużyny), targ ze straganami przy trakcie
    /// i las na północy z legowiskiem niedźwiedzia. Grafiki rekwizytów: Assets/Generated/Karczma (wygenerowane AI),
    /// ściany i podłoga karczmy rysowane w kodzie (ProceduralSprites).
    public static partial class PrototypeWorldBuilder
    {
        private const string TownArtFolder = "Assets/Generated/Karczma/";

        // Karczma: ściany na obwodzie prostokąta, w środku podłoga. Drzwi w ścianie od traktu.
        private static readonly RectInt Tavern = new RectInt(50, 19, 10, 10); // x 50..59, y 19..28
        private static readonly Vector2Int[] TavernDoor = { new Vector2Int(54, 19), new Vector2Int(55, 19) };
        private static readonly Vector2Int PartyStart = new Vector2Int(54, 22);
        private static readonly Vector2Int BarmanCell = new Vector2Int(53, 27);

        // Targ przy trakcie, na zachód od karczmy
        private static readonly Vector2Int Plaza = new Vector2Int(45, 16);
        private static readonly Vector2Int SmithStall = new Vector2Int(40, 19);
        private static readonly Vector2Int SmithCell = new Vector2Int(42, 19);
        private static readonly Vector2Int AlchemistStall = new Vector2Int(46, 20);
        private static readonly Vector2Int AlchemistCell = new Vector2Int(48, 20);
        private static readonly Vector2Int GoodsStall = new Vector2Int(41, 11);

        // Las na północy: ścieżka od targu do legowiska niedźwiedzia
        private static readonly Vector2Int TrailStart = new Vector2Int(44, 21);
        private static readonly Vector2Int TrailEnd = new Vector2Int(45, 47);
        private static readonly Vector2Int Lair = new Vector2Int(46, 51);
        private static readonly Vector2Int LairCave = new Vector2Int(45, 53);
        private static readonly Vector2Int BearCell = new Vector2Int(46, 50);
        private static readonly Vector2Int LairChest = new Vector2Int(48, 52);

        private static readonly Color MapFloor = new Color(0.5f, 0.34f, 0.19f, 1f);
        private static readonly Color MapWall = new Color(0.24f, 0.15f, 0.09f, 1f);
        private static readonly Color MapStall = new Color(0.62f, 0.5f, 0.3f, 1f);

        /// Komórki z drewnianą podłogą (wnętrze karczmy).
        private static readonly HashSet<Vector2Int> TavernFloor = new HashSet<Vector2Int>();
        /// Komórki ubitej ziemi poza traktem (plac targowy, ścieżka do legowiska, ganek karczmy).
        private static readonly HashSet<Vector2Int> TownDirt = new HashSet<Vector2Int>();
        /// Bez wysokich drzew (tylko krzaki i kwiaty), żeby korony nie zasłaniały ścieżki, targu i legowiska.
        private static readonly HashSet<Vector2Int> TownSparse = new HashSet<Vector2Int>();

        private class TownArt
        {
            public TileBase[] Floor;
            public Sprite Wall;
            public Sprite WallBrace;
            public Sprite WallWindowLeft;
            public Sprite WallWindowRight;
            public Sprite LowWall;
            public Sprite Counter;
            public Sprite Barrel;
            public Sprite Fireplace;
            public Sprite Shelf;
            public Sprite Table;
            public Sprite Crates;
            public Sprite Well;
            public Sprite SmithStall;
            public Sprite PotionStall;
            public Sprite GoodsStall;
            public Sprite Cave;
            public Sprite Bear;
        }

        private static TownArt LoadTownArt()
        {
            const int tall = 80;
            const int low = 12;
            return new TownArt
            {
                Floor = new[]
                {
                    GeneratedArt.EnsureTile("karczma_podloga_1", () => ProceduralSprites.FloorPlanks(11)),
                    GeneratedArt.EnsureTile("karczma_podloga_2", () => ProceduralSprites.FloorPlanks(12)),
                    GeneratedArt.EnsureTile("karczma_podloga_3", () => ProceduralSprites.FloorPlanks(13))
                },
                Wall = WallSprite("karczma_sciana_a", tall, Wall.Timber, Window.None, 2),
                WallBrace = WallSprite("karczma_sciana_b", tall, Wall.Timber, Window.None, 3),
                WallWindowLeft = WallSprite("karczma_sciana_okno_l", tall, Wall.Timber, Window.Left, 4),
                WallWindowRight = WallSprite("karczma_sciana_okno_p", tall, Wall.Timber, Window.Right, 5),
                LowWall = WallSprite("karczma_murek", low, Wall.Stone, Window.None, 6),
                Counter = WallSprite("karczma_lada", 24, Wall.Counter, Window.None, 7),
                Barrel = TownSprite("beczka", 0.15f),
                Fireplace = TownSprite("kominek", 0.23f),
                Shelf = TownSprite("regal", 0.2f),
                Table = TownSprite("stol", 0.27f),
                Crates = TownSprite("skrzynki", 0.25f),
                Well = TownSprite("studnia", 0.16f),
                SmithStall = TownSprite("stragan_bron", 0.22f),
                PotionStall = TownSprite("stragan_mikstury", 0.25f),
                GoodsStall = TownSprite("stragan_towary", 0.24f),
                Cave = TownSprite("legowisko", 0.27f),
                Bear = TownSprite("niedzwiedz", 0.06f)
            };
        }

        private static Sprite WallSprite(string name, int height, Wall style, Window window, int seed)
        {
            return GeneratedArt.Ensure(name, () => ProceduralSprites.WallBlock(height, style, window, seed), new Vector2(0.5f, 16f / (32f + height)));
        }

        private static Sprite TownSprite(string name, float pivotY)
        {
            return GeneratedArt.Imported($"{TownArtFolder}{name}.png", new Vector2(0.5f, pivotY));
        }

        // =================================================================== plan

        /// Wylicza podłogę karczmy i ścieżki z ubitej ziemi (przed budową ziemi i minimapy).
        private static void PlanTown()
        {
            TavernFloor.Clear();
            TownDirt.Clear();
            TownSparse.Clear();

            for (int x = Tavern.xMin; x < Tavern.xMax; x++)
            {
                for (int y = Tavern.yMin; y < Tavern.yMax; y++)
                {
                    TavernFloor.Add(new Vector2Int(x, y));
                }
            }

            // Plac targowy (koło wokół traktu) i ganek przed drzwiami karczmy
            for (int dx = -5; dx <= 5; dx++)
            {
                for (int dy = -5; dy <= 5; dy++)
                {
                    if (dx * dx + dy * dy <= 26) TownDirt.Add(new Vector2Int(Plaza.x + dx, Plaza.y + dy));
                }
            }
            for (int x = 49; x <= 56; x++) TownDirt.Add(new Vector2Int(x, 18));

            // Wąska ścieżka przez las do legowiska
            AddLine(TownDirt, TrailStart, TrailEnd);
            AddLine(TownDirt, TrailEnd, Lair);
            foreach (Vector2Int c in TavernFloor) TownDirt.Remove(c);

            // Przerzedzenie: pas wzdłuż ścieżki, polana legowiska, okolice targu i karczmy
            var trail = new HashSet<Vector2Int>();
            AddLine(trail, TrailStart, TrailEnd);
            AddLine(trail, TrailEnd, Lair);
            foreach (Vector2Int c in trail) ClearCircle(TownSparse, c, 4);
            ClearCircle(TownSparse, Lair, 8);
            ClearCircle(TownSparse, Plaza, 10);
            for (int x = Tavern.xMin - 3; x <= Tavern.xMax + 1; x++)
            {
                for (int y = Tavern.yMin - 4; y <= Tavern.yMin; y++) TownSparse.Add(new Vector2Int(x, y));
            }
        }

        private static void AddLine(HashSet<Vector2Int> set, Vector2Int a, Vector2Int b)
        {
            int steps = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 0f : i / (float)steps;
                var c = new Vector2Int(Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t)), Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t)));
                set.Add(c);
                // Lekkie poszerzenie co kilka kroków, żeby ścieżka nie była idealnie prosta
                if (i % 3 == 1) set.Add(c + Vector2Int.right);
            }
        }

        /// Ubita ziemia: trakt, plac, ścieżki.
        private static bool IsDirt(Vector2Int c) => IsRoad(c) || TownDirt.Contains(c);

        /// Las na północnym wschodzie jest gęstszy niż okolice obozu.
        private static float ForestChance(Vector2Int c)
        {
            if (c.x < 2 || c.y < 2 || c.x > MapSize - 3 || c.y > MapSize - 3) return 0.6f;
            if (TownSparse.Contains(c)) return 0f;
            if (c.x < 40 && c.y >= 40) return 0.45f;   // dzicz za starą mapą
            if (c.x >= 38 && c.y >= 24) return 0.3f;   // las niedźwiedzia
            if (c.x >= 40 && c.y < 11) return 0.3f;    // zagajnik za targiem
            return 0.17f;
        }

        // =================================================================== budowa

        /// Karczma, targ i legowisko. Dodaje do `reserved` komórki, których las ma nie zarastać.
        private static void BuildTown(Grid grid, Transform props, Art art, HashSet<Vector2Int> reserved)
        {
            TownArt town = art.Town;

            // Miejsca bez drzew: karczma z obejściem, targ, ścieżka i polana legowiska
            for (int x = Tavern.xMin - 1; x <= Tavern.xMax; x++)
            {
                for (int y = Tavern.yMin - 1; y <= Tavern.yMax; y++) reserved.Add(new Vector2Int(x, y));
            }
            ClearCircle(reserved, Plaza, 7);
            ClearCircle(reserved, new Vector2Int(40, 20), 2);
            Carve(reserved, TrailStart, TrailEnd);
            Carve(reserved, TrailEnd, Lair);
            ClearCircle(reserved, Lair, 5);

            Transform tavern = new GameObject("Karczma").transform;
            tavern.SetParent(props, false);
            BuildTavern(grid, tavern, town);

            Transform market = new GameObject("Targ").transform;
            market.SetParent(props, false);
            CreateBigProp(grid, market, town.SmithStall, SmithStall, new Vector2Int(2, 2), "Kuźnia polowa", 0.9f);
            CreateBigProp(grid, market, town.PotionStall, AlchemistStall, new Vector2Int(2, 2), "Stragan alchemiczki", 0.9f);
            CreateBigProp(grid, market, town.GoodsStall, GoodsStall, new Vector2Int(2, 2), "Kram Tobiasza", 0.9f);
            CreateTownProp(grid, market, town.Well, new Vector2Int(46, 12), "Studnia", 1f);
            CreateTownProp(grid, market, town.Crates, new Vector2Int(48, 12), "Skrzynki", 1f);
            CreateTownProp(grid, market, town.Crates, new Vector2Int(38, 19), "Skrzynki", 0.9f);
            CreateTownProp(grid, market, town.Barrel, new Vector2Int(49, 13), "Beczka", 1f);
            CreateTownProp(grid, market, town.Barrel, new Vector2Int(39, 13), "Beczka", 1f);
            CreateTownProp(grid, market, town.Barrel, new Vector2Int(49, 18), "Beczka", 1f);

            Transform lair = new GameObject("Legowisko").transform;
            lair.SetParent(props, false);
            CreateBigProp(grid, lair, town.Cave, LairCave, new Vector2Int(3, 3), "Jaskinia niedźwiedzia", 1f);
            CreateChest(grid, lair, art, LairChest, "Resztki drwala", "skrzynia_legowisko", 0, null);
            CreateDecor(grid, lair, art.Skull, new Vector2Int(43, 51), "Kości", 0.35f, false);
            CreateDecor(grid, lair, art.Skull, new Vector2Int(49, 49), "Kości", 0.3f, false);
            if (art.DeadTrees.Length > 0) CreateDecor(grid, lair, art.DeadTrees[0], new Vector2Int(42, 53), "Martwe drzewo", 0.35f, true);
            CreateDecor(grid, lair, art.Stump, new Vector2Int(50, 50), "Pniak", 0.4f, true);
            reserved.Add(LairChest);
        }

        private static void BuildTavern(Grid grid, Transform parent, TownArt town)
        {
            var door = new HashSet<Vector2Int>(TavernDoor);
            int index = 0;
            for (int x = Tavern.xMin; x < Tavern.xMax; x++)
            {
                for (int y = Tavern.yMin; y < Tavern.yMax; y++)
                {
                    bool edge = x == Tavern.xMin || x == Tavern.xMax - 1 || y == Tavern.yMin || y == Tavern.yMax - 1;
                    var cell = new Vector2Int(x, y);
                    if (!edge || door.Contains(cell)) continue;

                    // Tylne ściany (dalej od kamery) są wysokie, przednie to niski murek, żeby było widać wnętrze
                    bool back = y == Tavern.yMax - 1 || x == Tavern.xMax - 1;
                    Sprite sprite;
                    if (!back) sprite = town.LowWall;
                    else if (y == Tavern.yMax - 1 && (x == 52 || x == 56)) sprite = town.WallWindowRight;
                    else if (x == Tavern.xMax - 1 && (y == 21 || y == 24)) sprite = town.WallWindowLeft;
                    else sprite = index++ % 2 == 0 ? town.Wall : town.WallBrace;

                    CreateTownProp(grid, parent, sprite, cell, back ? "Ściana" : "Murek", 1f);
                    MapMarks[cell] = MapWall;
                }
            }

            // Bar: lada, za nią karczmarz między regałami i beczkami
            for (int x = 51; x <= 55; x++) CreateTownProp(grid, parent, town.Counter, new Vector2Int(x, 26), "Lada", 1f);
            CreateTownProp(grid, parent, town.Shelf, new Vector2Int(51, 27), "Regał", 1f);
            CreateTownProp(grid, parent, town.Barrel, new Vector2Int(52, 27), "Beczka", 1f);
            CreateTownProp(grid, parent, town.Barrel, new Vector2Int(54, 27), "Beczka", 1f);
            CreateTownProp(grid, parent, town.Shelf, new Vector2Int(55, 27), "Regał", 1f);

            // Kominek w tylnym rogu, stoły i zapasy
            CreateBigProp(grid, parent, town.Fireplace, new Vector2Int(57, 26), new Vector2Int(2, 2), "Kominek", 1f);
            CreateTownProp(grid, parent, town.Table, new Vector2Int(52, 21), "Stół", 0.9f);
            CreateTownProp(grid, parent, town.Table, new Vector2Int(57, 21), "Stół", 0.9f);
            CreateTownProp(grid, parent, town.Table, new Vector2Int(57, 24), "Stół", 0.9f);
            CreateTownProp(grid, parent, town.Barrel, new Vector2Int(58, 20), "Beczka", 1f);
            CreateTownProp(grid, parent, town.Crates, new Vector2Int(51, 24), "Skrzynki", 0.85f);
        }

        /// Rekwizyt na jedno pole (blokuje ruch).
        private static void CreateTownProp(Grid grid, Transform parent, Sprite sprite, Vector2Int cell, string name, float scale)
        {
            if (sprite == null) return;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = grid.GetCellCenterWorld(ToV3(cell));
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<SpriteRenderer>().sprite = sprite;
            FinishProp(go, true);
            if (!MapMarks.ContainsKey(cell)) MapMarks[cell] = MapStall;
        }

        /// Duży rekwizyt na kilka pól (stragan, kominek, jaskinia): sprite na środku obszaru,
        /// a każde pole obszaru blokuje niewidoczny klocek.
        private static void CreateBigProp(Grid grid, Transform parent, Sprite sprite, Vector2Int anchor, Vector2Int size, string name, float scale)
        {
            if (sprite == null) return;
            Vector3 first = grid.GetCellCenterWorld(ToV3(anchor));
            Vector3 last = grid.GetCellCenterWorld(ToV3(anchor + size - Vector2Int.one));

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = (first + last) * 0.5f;
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<SpriteRenderer>().sprite = sprite;
            PrototypeUiBuilder.Bool(go.AddComponent<DepthSort>(), "isStatic", true);
            DepthSort.ApplyNow(go);

            for (int x = 0; x < size.x; x++)
            {
                for (int y = 0; y < size.y; y++)
                {
                    var cell = new Vector2Int(anchor.x + x, anchor.y + y);
                    GameObject block = new GameObject("Blokada");
                    block.transform.SetParent(go.transform, true);
                    block.transform.position = grid.GetCellCenterWorld(ToV3(cell));
                    PrototypeUiBuilder.Bool(block.AddComponent<IsoProp>(), "blocksMovement", true);
                    MapMarks[cell] = MapStall;
                }
            }
        }

        // =================================================================== postacie

        /// Karczmarz w karczmie i trzech sprzedawców na targu.
        private static void BuildTownNpcs(Transform root, Grid grid, Art art, DialogueAsset innkeeper, DialogueAsset smith, DialogueAsset alchemist, DialogueAsset goods)
        {
            GameObject barman = CreateElf(root, grid, art, "Karczmarz", BarmanCell, new Color(1f, 0.88f, 0.8f, 1f), new Color(0.55f, 0.3f, 0.15f));
            AddBodyCollider(barman);
            Interactable talk = barman.AddComponent<Interactable>();
            PrototypeUiBuilder.Str(talk, "displayName", "Bartosz, karczmarz");
            PrototypeUiBuilder.Ref(talk, "dialogue", innkeeper);
            PrototypeUiBuilder.SetColor(talk, "portraitColor", new Color(0.7f, 0.45f, 0.25f, 1f));
            PrototypeUiBuilder.Int(talk, "interactRange", 2);
            DepthSort.ApplyNow(barman);

            CreateTrader(root, grid, art, "Kowal", SmithCell, new Color(1f, 0.82f, 0.75f, 1f), new Color(0.3f, 0.3f, 0.32f),
                "Bogumił, kowal", smith, new Color(0.45f, 0.45f, 0.5f, 1f), "kowal", 450,
                new[] { "miecz", "topor", "mlot", "noz", "kusza", "tarcza_drewniana", "tarcza_stalowa", "przeszywanica", "skorznia", "cwiekowana", "kolczuga", "helm_skorzany" },
                new[] { 2, 2, 1, 3, 1, 2, 1, 2, 1, 1, 1, 2 });

            CreateTrader(root, grid, art, "Alchemiczka", AlchemistCell, new Color(0.9f, 0.95f, 1f, 1f), new Color(0.25f, 0.4f, 0.75f),
                "Wiesława, alchemiczka", alchemist, new Color(0.35f, 0.5f, 0.85f, 1f), "alchemiczka", 300,
                new[] { "mikstura_leczenia", "mikstura_many", "srebrny_pierscien", "pierscien_ochrony", "amulet_ksiezyca" },
                new[] { 12, 8, 1, 1, 1 });

            CreateTrader(root, grid, art, "Kupiec", MerchantCell, new Color(1f, 0.92f, 0.78f, 1f), new Color(0.7f, 0.5f, 0.2f),
                "Tobiasz, kupiec wędrowny", goods, new Color(0.75f, 0.55f, 0.25f, 1f), "kupiec", 300,
                new[]
                {
                    "mikstura_leczenia", "mikstura_many", "noz", "topor", "kusza", "tarcza_stalowa", "przeszywanica",
                    "kolczuga", "helm_skorzany", "plaszcz_lesny", "rekawice_zlodzieja", "buty_traperskie",
                    "srebrny_pierscien", "pierscien_ochrony"
                },
                new[] { 6, 4, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 2, 1 });
        }

        private static void CreateTrader(Transform root, Grid grid, Art art, string objectName, Vector2Int cell, Color tint, Color clothing,
            string displayName, DialogueAsset dialogue, Color portrait, string merchantId, int gold, string[] stock, int[] counts)
        {
            GameObject go = CreateElf(root, grid, art, objectName, cell, tint, clothing);
            AddBodyCollider(go);
            Interactable talk = go.AddComponent<Interactable>();
            PrototypeUiBuilder.Str(talk, "displayName", displayName);
            PrototypeUiBuilder.Ref(talk, "dialogue", dialogue);
            PrototypeUiBuilder.SetColor(talk, "portraitColor", portrait);

            Merchant shop = go.AddComponent<Merchant>();
            PrototypeUiBuilder.Str(shop, "merchantId", merchantId);
            PrototypeUiBuilder.Str(shop, "displayName", displayName);
            PrototypeUiBuilder.Int(shop, "gold", gold);
            PrototypeUiBuilder.StrArray(shop, "stockIds", stock);
            PrototypeUiBuilder.IntArray(shop, "stockCounts", counts);
            DepthSort.ApplyNow(go);
        }

        /// Niedźwiedź przed jaskinią: atakuje, gdy drużyna podejdzie na 3 pola. Po walce flaga dla karczmarza.
        private static void BuildBear(Transform root, Grid grid, Art art)
        {
            GameObject groupGo = new GameObject("Niedzwiedz");
            groupGo.transform.SetParent(root, false);
            EncounterGroup group = groupGo.AddComponent<EncounterGroup>();
            PrototypeUiBuilder.Str(group, "groupId", "niedzwiedz");
            PrototypeUiBuilder.Int(group, "triggerRadius", 3);
            PrototypeUiBuilder.Str(group, "displayName", "Niedźwiedź");
            PrototypeUiBuilder.Str(group, "setsFlag", "niedzwiedz_ubity");
            PrototypeUiBuilder.Str(group, "defeatMessage", "Niedźwiedź padł. Wróć do karczmarza Bartosza po nagrodę.");

            Sprite sprite = art.Town.Bear;
            if (sprite == null) return;

            GameObject bear = new GameObject("Niedźwiedź");
            bear.transform.SetParent(groupGo.transform, false);
            bear.transform.position = grid.GetCellCenterWorld(ToV3(BearCell));
            bear.transform.localScale = Vector3.one * 0.85f;
            bear.AddComponent<SpriteRenderer>().sprite = sprite;
            bear.AddComponent<DepthSort>();

            var box = bear.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.3f, 1.1f);
            box.offset = new Vector2(0f, 0.6f);

            Unit unit = bear.AddComponent<Unit>();
            PrototypeUiBuilder.Str(unit, "statsId", "niedzwiedz");
            PrototypeUiBuilder.Bool(unit, "hostile", true);
            DepthSort.ApplyNow(bear);
        }
    }
}
