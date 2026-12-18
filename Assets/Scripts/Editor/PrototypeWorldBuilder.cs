using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using RPG.Combat;
using RPG.Dialogue;
using RPG.Gameplay;
using RPG.Prototype;

namespace RPG.EditorTools
{
    /// Buduje cały prototyp jako obiekty w otwartej scenie (zapisane w pliku sceny):
    /// zaprojektowaną mapę (trakt, obóz, posąg, polana), drużynę, NPC, wrogów, skrzynie, znajdźki i kamerę.
    /// Interfejs w stylu BG3 buduje PrototypeUiBuilder.
    public static partial class PrototypeWorldBuilder
    {
        public const string VersionMarker = "Prototyp_v6";
        public const int MapSize = 64;

        private const string ElfController = "Assets/IsometricElfFreeVer/animations/elf_fighter/elf_fighter.controller";
        private const string DialogueFolder = "Assets/Dialogues";
        private const string M64 = "Assets/Mythryl/Pixel Terrain/64px/";
        private const string FreeSprites = "Assets/Free 2D Isometric Tiles/Sprites/";

        /// Klatki elfa mają pivot na środku (32 px przy PPU 64 = 0.5 jednostki). Ciało przesuwamy o połowę klatki w górę,
        /// żeby stopy stały dokładnie na środku pola (korzeń postaci).
        private const float ElfBodyOffset = 0.25f;
        private const float ElfScale = 1.6f;
        private const float WolfScale = 0.7f;
        private const float AlphaWolfScale = 0.9f;

        private static readonly string[] RootNames =
        {
            "IsoWorld", "Druzyna", "Postacie", "Wrogowie", "GameManagers", "UI",
            // nazwy z wcześniejszych wersji prototypu
            "Bohater", "Brenn", "Sylwa", "Orvin", "Elara", "DialogueCanvas", "CombatCanvas", "HudCanvas", "PostacCanvas", "EventSystem"
        };

        // Punkty orientacyjne mapy (komórki siatki)
        private static readonly Vector2Int Start = new Vector2Int(20, 16);
        private static readonly Vector2Int CampChest = new Vector2Int(22, 13);
        private static readonly Vector2Int ElaraCell = new Vector2Int(24, 19);
        /// Kupiec Tobiasz stoi przy swoim kramie na targu (część Town).
        private static readonly Vector2Int MerchantCell = new Vector2Int(43, 12);
        private static readonly Vector2Int StatueCell = new Vector2Int(28, 24);
        private static readonly Vector2Int StatueChest = new Vector2Int(29, 23);
        private static readonly Vector2Int Glade = new Vector2Int(33, 31);
        private static readonly Vector2Int GladeChest = new Vector2Int(36, 34);
        private static readonly Vector2Int BanditCamp = new Vector2Int(8, 16);

        // Kolory minimapy
        private static readonly Color MapGrass = new Color(0.26f, 0.38f, 0.19f, 1f);
        private static readonly Color MapRoad = new Color(0.52f, 0.43f, 0.29f, 1f);
        private static readonly Color MapTree = new Color(0.11f, 0.2f, 0.1f, 1f);
        private static readonly Color MapBush = new Color(0.2f, 0.31f, 0.15f, 1f);
        private static readonly Color MapStone = new Color(0.45f, 0.45f, 0.43f, 1f);

        /// Komórki z rekwizytami (do minimapy).
        private static readonly Dictionary<Vector2Int, Color> MapMarks = new Dictionary<Vector2Int, Color>();

        /// Sprite'y użyte do budowy świata.
        private class Art
        {
            public TileBase[] Grass;
            public TileBase[] Dirt;
            public Sprite[] Pine;
            public Sprite[] PineShadow;
            public Sprite[] CommonTree;
            public Sprite[] CommonTreeShadow;
            public Sprite[] Bush;
            public Sprite[] BushShadow;
            public Sprite[] Rock;
            public Sprite[] RockShadow;
            public Sprite[] Flowers;
            public Sprite[] FlowersShadow;
            public Sprite[] BigTrees;
            public Sprite Statue;
            public Sprite Statue2;
            public Sprite Stump;
            public Sprite Crystals;
            public Sprite Skull;
            public Sprite[] DeadTrees;
            public Sprite ChestClosed;
            public Sprite ChestOpen;
            public Sprite Wolf;
            public Sprite WolfAlpha;
            public RuntimeAnimatorController Elf;
            public TownArt Town;
        }

        // =================================================================== wejście

        [MenuItem("RPG/Przebuduj prototyp w scenie")]
        public static void Rebuild()
        {
            RebuildScene(EditorSceneManager.GetActiveScene());
        }

        /// Dla trybu wsadowego (Unity -batchmode -executeMethod): otwiera SampleScene i ją przebudowuje.
        public static void RebuildSampleScene()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity", OpenSceneMode.Single);
            RebuildScene(scene);
        }

        /// Usuwa poprzedni prototyp ze sceny, buduje go od nowa i zapisuje scenę.
        public static void RebuildScene(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (RootNames.Contains(root.name) || root.name.StartsWith("Prototyp_v")) Object.DestroyImmediate(root);
            }

            foreach (string name in new[] { "Elara", "Gorn", "Kupiec", "Karczmarz", "Kowal", "Alchemiczka" })
            {
                string path = $"{DialogueFolder}/{name}.asset";
                if (AssetDatabase.LoadAssetAtPath<DialogueAsset>(path) != null) AssetDatabase.DeleteAsset(path);
            }

            Build();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Prototyp zbudowany w scenie ({VersionMarker}).");
        }

        private static void Build()
        {
            Random.InitState(4242);
            MapMarks.Clear();
            PlanTown();

            Art art = LoadArt();
            DialogueAsset elara = EnsureDialogue("Elara", SampleDialogues.CreateElara);
            DialogueAsset gorn = EnsureDialogue("Gorn", SampleDialogues.CreateGorn);
            DialogueAsset merchant = EnsureDialogue("Kupiec", SampleDialogues.CreateMerchant);
            DialogueAsset innkeeper = EnsureDialogue("Karczmarz", SampleDialogues.CreateInnkeeper);
            DialogueAsset smith = EnsureDialogue("Kowal", SampleDialogues.CreateSmith);
            DialogueAsset alchemist = EnsureDialogue("Alchemiczka", SampleDialogues.CreateAlchemist);

            new GameObject(VersionMarker);

            Grid grid = BuildWorld(art, out Transform props);
            HashSet<Vector2Int> reserved = BuildPointsOfInterest(grid, props, art);
            BuildTown(grid, props, art, reserved);
            BuildNature(grid, props, art, reserved);

            BuildParty(grid, art);
            BuildNpcs(grid, art, elara, innkeeper, smith, alchemist, merchant);
            BuildEnemies(grid, art, gorn);
            BuildCamera(grid.GetCellCenterWorld(ToV3(PartyStart)));

            GameObject managers = new GameObject("GameManagers");
            managers.AddComponent<GameSession>();
            managers.AddComponent<Sfx>();
            managers.AddComponent<CombatManager>();

            PrototypeUiBuilder.Build(MinimapColors());
        }

        /// Kolor każdej komórki mapy (trawa, trakt, drzewa, kamienie) dla minimapy.
        private static Color[,] MinimapColors()
        {
            var cells = new Color[MapSize, MapSize];
            for (int x = 0; x < MapSize; x++)
            {
                for (int y = 0; y < MapSize; y++)
                {
                    var cell = new Vector2Int(x, y);
                    Color c = TavernFloor.Contains(cell) ? MapFloor : IsDirt(cell) ? MapRoad : MapGrass;
                    if (MapMarks.TryGetValue(cell, out Color mark)) c = mark;
                    // Lekki szum, żeby mapa nie była płaska
                    float n = Mathf.PerlinNoise(x * 0.35f, y * 0.35f) * 0.08f - 0.04f;
                    cells[x, y] = new Color(Mathf.Clamp01(c.r + n), Mathf.Clamp01(c.g + n), Mathf.Clamp01(c.b + n), 1f);
                }
            }
            return cells;
        }

        // =================================================================== zasoby

        private static Art LoadArt()
        {
            var art = new Art
            {
                Grass = LoadTiles(Enumerable.Range(1, 4).Select(i => $"{M64}ground/surfaces/grass/grass_{i}.asset")),
                Dirt = LoadTiles(Enumerable.Range(1, 4).Select(i => $"{M64}ground/surfaces/dirt/dirt_{i}.asset")),
                Pine = Sheet("pine-1"),
                PineShadow = Sheet("pine-1_shadow"),
                CommonTree = Sheet("common-tree-1"),
                CommonTreeShadow = Sheet("common-tree-1_shadow"),
                Bush = Sheet("bush-common"),
                BushShadow = Sheet("bush-common_shadow"),
                Rock = Sheet("rock-medium-1"),
                RockShadow = Sheet("rock-medium-1_shadow"),
                Flowers = Sheet("flower-patch-mixed"),
                FlowersShadow = Sheet("flower-patch-mixed_shadow"),
                BigTrees = new[] { "Tree-Big-2", "Tree-Big-4", "Tree-Big-15", "Tree-Big-16", "Tree-Big-17", "Tree-Medium-1", "Tree-Medium-6", "Tree-Medium-13", "Tree-Small-5", "Tree-Small-14" }
                    .Select(FreeSprite).Where(s => s != null).ToArray(),
                Statue = FreeSprite("Statue-01-right"),
                Statue2 = FreeSprite("Statue-03-left"),
                Stump = FreeSprite("Stump"),
                Crystals = FreeSprite("Crystals"),
                Skull = FreeSprite("Skull-left"),
                DeadTrees = new[] { "Tree-Dead-Small-1", "Tree-Dead-Small-4" }.Select(FreeSprite).Where(s => s != null).ToArray(),
                ChestClosed = GeneratedArt.Ensure("skrzynia_zamknieta", () => ProceduralSprites.Chest(false), new Vector2(0.5f, 0f)),
                ChestOpen = GeneratedArt.Ensure("skrzynia_otwarta", () => ProceduralSprites.Chest(true), new Vector2(0.5f, 0f)),
                Wolf = GeneratedArt.Ensure("wilk", () => ProceduralSprites.Wolf(new Color(0.58f, 0.57f, 0.6f, 1f), new Color(0.32f, 0.31f, 0.34f, 1f)), new Vector2(0.5f, 0f)),
                WolfAlpha = GeneratedArt.Ensure("wilk_alfa", () => ProceduralSprites.Wolf(new Color(0.33f, 0.3f, 0.3f, 1f), new Color(0.16f, 0.14f, 0.14f, 1f)), new Vector2(0.5f, 0f)),
                Elf = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ElfController),
                Town = LoadTownArt()
            };

            if (art.Grass.Length == 0) Debug.LogError("Brak kafelków trawy z paczki Mythryl.");
            if (art.Elf == null) Debug.LogWarning("Brak kontrolera animacji elfa. Postacie będą zastępcze.");
            return art;
        }

        private static Sprite[] Sheet(string name)
        {
            return AssetDatabase.LoadAllAssetsAtPath($"{M64}nature/sheets/{name}.png").OfType<Sprite>().OrderBy(s => s.name).ToArray();
        }

        private static Sprite FreeSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{FreeSprites}{name}.png");

        private static TileBase[] LoadTiles(IEnumerable<string> paths)
        {
            return paths.Select(p => AssetDatabase.LoadAssetAtPath<TileBase>(p)).Where(t => t != null).ToArray();
        }

        private static DialogueAsset EnsureDialogue(string name, System.Func<DialogueAsset> create)
        {
            string path = $"{DialogueFolder}/{name}.asset";
            DialogueAsset existing = AssetDatabase.LoadAssetAtPath<DialogueAsset>(path);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(DialogueFolder)) AssetDatabase.CreateFolder("Assets", "Dialogues");
            DialogueAsset asset = create();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            return asset;
        }

        // =================================================================== świat

        private static Grid BuildWorld(Art art, out Transform props)
        {
            GameObject root = new GameObject("IsoWorld");
            root.AddComponent<IsoWorld>();

            GameObject gridGo = new GameObject("IsoGrid");
            gridGo.transform.SetParent(root.transform, false);
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Isometric;
            grid.cellSize = new Vector3(1f, 0.5f, 1f);

            Tilemap ground = CreateTilemap("Ziemia", gridGo.transform, -10000);
            CreateTilemap("Podswietlenie", gridGo.transform, -9000);

            for (int x = 0; x < MapSize; x++)
            {
                for (int y = 0; y < MapSize; y++)
                {
                    var cell = new Vector2Int(x, y);
                    TileBase[] set = TavernFloor.Contains(cell) && art.Town.Floor.Length > 0 ? art.Town.Floor
                        : IsDirt(cell) && art.Dirt.Length > 0 ? art.Dirt
                        : art.Grass;
                    if (set.Length > 0) ground.SetTile(ToV3(cell), set[Random.Range(0, set.Length)]);
                }
            }

            GameObject propsGo = new GameObject("Rekwizyty");
            propsGo.transform.SetParent(root.transform, false);
            props = propsGo.transform;
            return grid;
        }

        private static Tilemap CreateTilemap(string name, Transform parent, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Tilemap map = go.AddComponent<Tilemap>();
            go.AddComponent<TilemapRenderer>().sortingOrder = sortingOrder;
            return map;
        }

        /// Trakt biegnie z zachodu na wschód (3 pola szerokości).
        private static bool IsRoad(Vector2Int c) => Mathf.Abs(c.y - Start.y) <= 1;

        /// Skrzynie, kwiaty i dekoracje. Zwraca komórki, które las ma zostawić wolne.
        private static HashSet<Vector2Int> BuildPointsOfInterest(Grid grid, Transform props, Art art)
        {
            var reserved = new HashSet<Vector2Int>();

            // Polany i ścieżki bez drzew
            ClearCircle(reserved, Start, 4);
            ClearCircle(reserved, CampChest, 2);
            ClearCircle(reserved, ElaraCell, 3);
            ClearCircle(reserved, StatueCell, 3);
            ClearCircle(reserved, Glade, 6);
            ClearCircle(reserved, BanditCamp, 4);
            Carve(reserved, ElaraCell, StatueCell);
            Carve(reserved, StatueCell, Glade);
            Carve(reserved, Start, ElaraCell);

            // Obóz: skrzynia i pniaki
            CreateChest(grid, props, art, CampChest, "Skrzynia podróżnika", "skrzynia_obozowisko", 0, null);
            CreateDecor(grid, props, art.Stump, new Vector2Int(23, 12), "Pniak", 0.4f, true);
            CreateDecor(grid, props, art.Stump, new Vector2Int(21, 11), "Pniak", 0.35f, true);

            // Stary posąg i zamknięta skrzynia (wytrych 12)
            CreateDecor(grid, props, art.Statue, StatueCell, "Stary posąg", 0.45f, true);
            CreateChest(grid, props, art, StatueChest, "Skrzynia pod posągiem", "skrzynia_posag", 12, null);
            CreateDecor(grid, props, art.Skull, new Vector2Int(26, 25), "Czaszka", 0.35f, false);

            // Polana wilków: kwiaty księżycowca, kryształy, skrzynia na klucz (albo wytrych 15)
            foreach (Vector2Int flower in new[] { new Vector2Int(35, 32), new Vector2Int(31, 34), new Vector2Int(36, 29) })
            {
                CreatePickup(grid, props, art, flower, "ksiezycowiec");
            }
            CreateChest(grid, props, art, GladeChest, "Okuta skrzynia", "skrzynia_wilki", 15, "zardzewialy_klucz");
            CreateDecor(grid, props, art.Crystals, new Vector2Int(37, 35), "Kryształy", 0.4f, true);
            CreateDecor(grid, props, art.Statue2, new Vector2Int(30, 36), "Posąg na polanie", 0.4f, true);
            CreateDecor(grid, props, art.Skull, new Vector2Int(32, 27), "Kości", 0.35f, false);

            // Obóz bandytów: pniaki przy trakcie
            CreateDecor(grid, props, art.Stump, new Vector2Int(10, 19), "Pniak", 0.4f, true);
            CreateDecor(grid, props, art.Stump, new Vector2Int(6, 13), "Pniak", 0.35f, true);

            foreach (Vector2Int c in new[] { CampChest, StatueCell, StatueChest, GladeChest, MerchantCell, new Vector2Int(37, 35), new Vector2Int(30, 36) })
            {
                reserved.Add(c);
            }
            return reserved;
        }

        private static void BuildNature(Grid grid, Transform props, Art art, HashSet<Vector2Int> reserved)
        {
            for (int x = 0; x < MapSize; x++)
            {
                for (int y = 0; y < MapSize; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (reserved.Contains(cell) || IsDirt(cell) || TavernFloor.Contains(cell)) continue;

                    float treeChance = ForestChance(cell);
                    float roll = Random.value;

                    if (roll < treeChance)
                    {
                        float pick = Random.value;
                        if (pick < 0.45f && art.Pine.Length > 0) CreateSheetProp(grid, props, art.Pine, art.PineShadow, cell, "Sosna", true, 1f);
                        else if (pick < 0.7f && art.CommonTree.Length > 0) CreateSheetProp(grid, props, art.CommonTree, art.CommonTreeShadow, cell, "Drzewo", true, 1f);
                        else if (art.BigTrees.Length > 0) CreateDecor(grid, props, art.BigTrees[Random.Range(0, art.BigTrees.Length)], cell, "Drzewo", Random.Range(0.36f, 0.46f), true);
                    }
                    else if (roll < treeChance + 0.025f && art.Rock.Length > 0)
                    {
                        CreateSheetProp(grid, props, art.Rock, art.RockShadow, cell, "Kamień", true, 1f);
                    }
                    else if (roll < treeChance + 0.08f && art.Bush.Length > 0)
                    {
                        CreateSheetProp(grid, props, art.Bush, art.BushShadow, cell, "Krzak", false, 1f);
                    }
                    else if (roll < treeChance + 0.11f && art.Flowers.Length > 0)
                    {
                        CreateSheetProp(grid, props, art.Flowers, art.FlowersShadow, cell, "Kwiaty", false, 1f);
                    }
                    else if (roll < treeChance + 0.115f && art.DeadTrees.Length > 0)
                    {
                        CreateDecor(grid, props, art.DeadTrees[Random.Range(0, art.DeadTrees.Length)], cell, "Martwe drzewo", 0.35f, true);
                    }
                }
            }
        }

        private static void ClearCircle(HashSet<Vector2Int> set, Vector2Int center, int radius)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (dx * dx + dy * dy <= radius * radius + 1) set.Add(new Vector2Int(center.x + dx, center.y + dy));
                }
            }
        }

        /// Wolna ścieżka (szerokość 3) między dwoma punktami.
        private static void Carve(HashSet<Vector2Int> set, Vector2Int a, Vector2Int b)
        {
            int steps = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
            for (int i = 0; i <= steps; i++)
            {
                float t = steps == 0 ? 0f : i / (float)steps;
                var c = new Vector2Int(Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t)), Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t)));
                ClearCircle(set, c, 1);
            }
        }

        /// Zapamiętuje kolor komórki dla minimapy.
        private static void Mark(Vector2Int cell, string name, bool blocks)
        {
            Color c = name == "Kamień" || name.Contains("Posąg") || name == "Kryształy" ? MapStone : blocks ? MapTree : MapBush;
            if (!blocks && name != "Krzak") return; // kwiaty i kości nie zmieniają minimapy
            MapMarks[cell] = c;
        }

        /// Rekwizyt z arkusza Mythryl: korona/bryła + cień, losowy obrót.
        private static void CreateSheetProp(Grid grid, Transform parent, Sprite[] sprites, Sprite[] shadows, Vector2Int cell, string name, bool blocks, float scale)
        {
            int index = Random.Range(0, sprites.Length);
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.position = grid.GetCellCenterWorld(ToV3(cell));
            root.transform.localScale = Vector3.one * scale;

            if (shadows != null && shadows.Length > index)
            {
                var shadow = new GameObject("Cien").AddComponent<SpriteRenderer>();
                shadow.transform.SetParent(root.transform, false);
                shadow.sprite = shadows[index];
                shadow.sortingOrder = 0;
            }

            var body = new GameObject("Cialo").AddComponent<SpriteRenderer>();
            body.transform.SetParent(root.transform, false);
            body.sprite = sprites[index];
            body.sortingOrder = 1;

            FinishProp(root, blocks);
            Mark(cell, name, blocks);
        }

        private static GameObject CreateDecor(Grid grid, Transform parent, Sprite sprite, Vector2Int cell, string name, float scale, bool blocks)
        {
            if (sprite == null) return null;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = grid.GetCellCenterWorld(ToV3(cell));
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<SpriteRenderer>().sprite = sprite;
            FinishProp(go, blocks);
            Mark(cell, name, blocks);
            return go;
        }

        private static void FinishProp(GameObject go, bool blocks)
        {
            DepthSort sort = go.AddComponent<DepthSort>();
            PrototypeUiBuilder.Bool(sort, "isStatic", true);
            IsoProp prop = go.AddComponent<IsoProp>();
            PrototypeUiBuilder.Bool(prop, "blocksMovement", blocks);
            DepthSort.ApplyNow(go);
        }

        private static void CreateChest(Grid grid, Transform parent, Art art, Vector2Int cell, string name, string lootTable, int lockDc, string keyId)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = grid.GetCellCenterWorld(ToV3(cell));
            go.AddComponent<SpriteRenderer>().sprite = art.ChestClosed;
            PrototypeUiBuilder.Bool(go.AddComponent<DepthSort>(), "isStatic", true);

            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.8f, 0.65f);
            box.offset = new Vector2(0f, 0.3f);

            Chest chest = go.AddComponent<Chest>();
            PrototypeUiBuilder.Str(chest, "displayName", name);
            PrototypeUiBuilder.Str(chest, "lootTable", lootTable);
            PrototypeUiBuilder.Int(chest, "lockDifficulty", lockDc);
            PrototypeUiBuilder.Str(chest, "keyItemId", keyId ?? "");
            PrototypeUiBuilder.Ref(chest, "openSprite", art.ChestOpen);
            DepthSort.ApplyNow(go);
        }

        private static void CreatePickup(Grid grid, Transform parent, Art art, Vector2Int cell, string itemId)
        {
            if (art.Flowers.Length == 0) return;
            GameObject go = new GameObject("Księżycowiec");
            go.transform.SetParent(parent, false);
            go.transform.position = grid.GetCellCenterWorld(ToV3(cell));
            go.transform.localScale = Vector3.one * 1.25f;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = art.Flowers[0];
            sr.color = new Color(0.75f, 0.85f, 1f, 1f);
            PrototypeUiBuilder.Bool(go.AddComponent<DepthSort>(), "isStatic", true);

            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.8f, 0.5f);
            box.offset = new Vector2(0f, 0.15f);

            Pickup pickup = go.AddComponent<Pickup>();
            PrototypeUiBuilder.Str(pickup, "itemId", itemId);
            PrototypeUiBuilder.Int(pickup, "count", 1);
            DepthSort.ApplyNow(go);
        }

        // =================================================================== postacie

        /// Elf (drużyna, NPC, bandyci): korzeń na środku pola, ciało przesunięte tak, by stopy stały na środku.
        private static GameObject CreateElf(Transform parent, Grid grid, Art art, string name, Vector2Int cell, Color tint, Color clothing)
        {
            GameObject go = Unit.CreateBody(name, tint, clothing, art.Elf, ElfBodyOffset);
            go.transform.SetParent(parent, false);
            go.transform.position = grid.GetCellCenterWorld(ToV3(cell));
            go.transform.localScale = Vector3.one * ElfScale;
            return go;
        }

        private static void BuildParty(Grid grid, Art art)
        {
            Transform root = new GameObject("Druzyna").transform;

            // Drużyna zaczyna w karczmie Pod Złotym Kuflem
            GameObject hero = CreateElf(root, grid, art, "Bohater", PartyStart, Color.white, new Color(0.2f, 0.45f, 0.9f));
            PrototypeUiBuilder.Int(hero.AddComponent<PartyMember>(), "order", 0);
            DepthSort.ApplyNow(hero);

            string[] names = { "Brenn", "Sylwa", "Orvin" };
            Color[] tints = { new Color(1f, 0.85f, 0.85f, 1f), new Color(0.9f, 0.85f, 1f, 1f), new Color(1f, 1f, 0.85f, 1f) };
            Vector2Int[] offsets = { new Vector2Int(-1, -1), new Vector2Int(-2, 0), new Vector2Int(0, -2) };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject go = CreateElf(root, grid, art, names[i], PartyStart + offsets[i], tints[i], Color.white);
                PrototypeUiBuilder.Int(go.AddComponent<PartyMember>(), "order", i + 1);
                DepthSort.ApplyNow(go);
            }
        }

        private static void BuildNpcs(Grid grid, Art art, DialogueAsset elaraDialogue, DialogueAsset innkeeper, DialogueAsset smith,
            DialogueAsset alchemist, DialogueAsset merchantDialogue)
        {
            Transform root = new GameObject("Postacie").transform;

            GameObject elara = CreateElf(root, grid, art, "Elara", ElaraCell, new Color(0.8f, 1f, 0.8f, 1f), Color.white);
            AddBodyCollider(elara);

            Interactable npc = elara.AddComponent<Interactable>();
            PrototypeUiBuilder.Str(npc, "displayName", "Elara, zielarka");
            PrototypeUiBuilder.Ref(npc, "dialogue", elaraDialogue);
            PrototypeUiBuilder.SetColor(npc, "portraitColor", new Color(0.35f, 0.65f, 0.4f, 1f));
            DepthSort.ApplyNow(elara);

            // Karczmarz i sprzedawcy z targu (w tym Tobiasz) z oknami handlu
            BuildTownNpcs(root, grid, art, innkeeper, smith, alchemist, merchantDialogue);
        }

        private static void BuildEnemies(Grid grid, Art art, DialogueAsset gornDialogue)
        {
            Transform root = new GameObject("Wrogowie").transform;

            // Wataha na polanie: atakuje, gdy drużyna podejdzie na 4 pola
            GameObject pack = new GameObject("Wataha");
            pack.transform.SetParent(root, false);
            EncounterGroup wolves = pack.AddComponent<EncounterGroup>();
            PrototypeUiBuilder.Str(wolves, "groupId", "wilki");
            PrototypeUiBuilder.Int(wolves, "triggerRadius", 4);
            PrototypeUiBuilder.Str(wolves, "completesQuest", "wilki");
            PrototypeUiBuilder.Str(wolves, "displayName", "Wataha");

            CreateBeast(pack.transform, grid, art.Wolf, "Wilk", "wilk", new Vector2Int(31, 30), WolfScale);
            CreateBeast(pack.transform, grid, art.Wolf, "Wilczyca", "wilk", new Vector2Int(33, 28), WolfScale);
            CreateBeast(pack.transform, grid, art.WolfAlpha, "Basior", "wilk_alfa", new Vector2Int(34, 31), AlphaWolfScale);

            // Banda Gorna na trakcie: herszt zagaduje drużynę z 5 pól
            GameObject band = new GameObject("BandaGorna");
            band.transform.SetParent(root, false);
            EncounterGroup bandits = band.AddComponent<EncounterGroup>();
            PrototypeUiBuilder.Str(bandits, "groupId", "bandyci");
            PrototypeUiBuilder.Int(bandits, "talkRadius", 5);
            PrototypeUiBuilder.Str(bandits, "completesQuest", "myto");
            PrototypeUiBuilder.Str(bandits, "displayName", "Banda Gorna");

            GameObject gorn = CreateHumanEnemy(band.transform, grid, art, "Gorn", "gorn", new Vector2Int(9, 16), new Color(1f, 0.6f, 0.5f, 1f));
            Interactable talk = gorn.AddComponent<Interactable>();
            PrototypeUiBuilder.Str(talk, "displayName", "Gorn, herszt bandy");
            PrototypeUiBuilder.Ref(talk, "dialogue", gornDialogue);
            PrototypeUiBuilder.SetColor(talk, "portraitColor", new Color(0.6f, 0.35f, 0.25f, 1f));
            PrototypeUiBuilder.Ref(bandits, "speaker", talk);

            CreateHumanEnemy(band.transform, grid, art, "Zbir Dorn", "bandyta", new Vector2Int(8, 17), new Color(0.85f, 0.7f, 0.6f, 1f));
            CreateHumanEnemy(band.transform, grid, art, "Zbir Wit", "bandyta", new Vector2Int(8, 15), new Color(0.85f, 0.7f, 0.6f, 1f));
            CreateHumanEnemy(band.transform, grid, art, "Kusznik Ryk", "kusznik", new Vector2Int(6, 16), new Color(0.75f, 0.8f, 0.6f, 1f));

            // Niedźwiedź z zadania karczmarza, przed jaskinią w lesie na północ od targu
            BuildBear(root, grid, art);
        }

        /// Wilk: sprite z pivotem u dołu (łapy na środku pola), szerokość ok. 0.7 pola, żeby nie wchodził na sąsiednie.
        private static void CreateBeast(Transform parent, Grid grid, Sprite sprite, string name, string statsId, Vector2Int cell, float scale)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = grid.GetCellCenterWorld(ToV3(cell));
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<SpriteRenderer>().sprite = sprite;
            go.AddComponent<DepthSort>();

            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.9f, 0.65f);
            box.offset = new Vector2(0f, 0.33f);

            Unit unit = go.AddComponent<Unit>();
            PrototypeUiBuilder.Str(unit, "statsId", statsId);
            PrototypeUiBuilder.Bool(unit, "hostile", true);
            DepthSort.ApplyNow(go);
        }

        private static GameObject CreateHumanEnemy(Transform parent, Grid grid, Art art, string name, string statsId, Vector2Int cell, Color tint)
        {
            GameObject go = CreateElf(parent, grid, art, name, cell, tint, new Color(0.4f, 0.25f, 0.2f));
            AddBodyCollider(go);

            Unit unit = go.AddComponent<Unit>();
            PrototypeUiBuilder.Str(unit, "statsId", statsId);
            PrototypeUiBuilder.Bool(unit, "hostile", true);
            DepthSort.ApplyNow(go);
            return go;
        }

        /// Kolider na całą postać (stopy na korzeniu, wysokość klatki 0.5 jednostki przed skalą).
        private static void AddBodyCollider(GameObject go)
        {
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.4f, 0.48f);
            box.offset = new Vector2(0f, 0.24f);
        }

        private static void BuildCamera(Vector3 target)
        {
            Camera cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null)
            {
                var go = new GameObject("Main Camera");
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }

            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.11f, 0.07f, 1f);
            cam.transform.position = new Vector3(target.x, target.y + 0.4f, -10f);
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            if (cam.GetComponent<IsometricCamera>() == null) cam.gameObject.AddComponent<IsometricCamera>();
        }

        private static Vector3Int ToV3(Vector2Int c) => new Vector3Int(c.x, c.y, 0);
    }

    /// Po kompilacji: jeśli otwarta SampleScene nie ma aktualnego prototypu, buduje go i zapisuje scenę.
    [InitializeOnLoad]
    internal static class PrototypeAutoBuild
    {
        static PrototypeAutoBuild()
        {
            EditorApplication.delayCall += TryBuild;
        }

        private static void TryBuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;

            Scene scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.name != "SampleScene") return;
            if (GameObject.Find(PrototypeWorldBuilder.VersionMarker) != null) return;

            PrototypeWorldBuilder.RebuildScene(scene);
        }
    }
}
