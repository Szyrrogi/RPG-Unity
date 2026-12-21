using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using RPG.Combat;
using RPG.Dialogue;
using RPG.Gameplay;
using RPG.Prototype;

namespace RPG.EditorTools
{
    /// Sceny właściwej gry (obiekty zapisane w plikach scen): kreator postaci, scenka komiksowa,
    /// nocna wioska w deszczu (las, ścieżka, rzeka, domy, karczma) i wnętrze karczmy z gośćmi.
    /// Menu: RPG / Zbuduj sceny gry. Tryb wsadowy: PrototypeWorldBuilder.BuildGameScenesBatch.
    public static partial class PrototypeWorldBuilder
    {
        private const string ScenesFolder = "Assets/Scenes/";
        private const string VillageArtFolder = "Assets/Generated/Wioska/";

        // Kolory światła
        private static readonly Color NightAmbient = new Color(0.36f, 0.44f, 0.8f, 1f);
        private static readonly Color LampLight = new Color(1f, 0.6f, 0.28f, 1f);

        /// Mnożnik jasności świateł punktowych w budowanej scenie (na zewnątrz słabsze, bo trawa mocno odbija).
        private static float _pointScale = 1f;
        private static readonly Color FireLight = new Color(1f, 0.55f, 0.22f, 1f);
        private static readonly Color WispLight = new Color(0.45f, 1f, 0.55f, 1f);
        private static readonly Color MapWater = new Color(0.2f, 0.32f, 0.55f, 1f);
        private static readonly Color MapCobble = new Color(0.45f, 0.43f, 0.4f, 1f);

        private class VillageArt
        {
            public Sprite Tavern;
            public Sprite LitHouse;
            public Sprite DarkHouse;
            public Sprite Lamp;
            public Sprite Cart;
            public Sprite Haystack;
            public Sprite Signpost;
            public Sprite Camp;
            public Sprite Firewood;
            public Sprite Bench;
            public Sprite Shrine;
            public Sprite FenceX;
            public Sprite FenceY;
            public Sprite DoorFrame;
            public Sprite Wisp;
            public Sprite Splash;
            public Sprite BurnedOak;
            public Sprite ClawLog;
            public Sprite Fur;
            public Sprite PawL;
            public Sprite PawR;
            public Sprite FootL;
            public Sprite FootR;
            public TileBase[] Cobble;
            public TileBase[] Puddles;
            public TileBase[] Water;
            public TileBase Shore;
            public TileBase DirtPath;
            public Material Rain;
        }

        // =================================================================== wejście

        [MenuItem("RPG/Zbuduj sceny gry (kreator, komiks, wioska, karczma)")]
        public static void BuildGameScenesMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildGameScenesBatch();
            EditorSceneManager.OpenScene(ScenesFolder + GameFlow.CreatorScene + ".unity", OpenSceneMode.Single);
        }

        /// Buduje wszystkie sceny gry od zera, zapisuje je i ustawia kolejność w ustawieniach budowania.
        public static void BuildGameScenesBatch()
        {
            BuildScene(GameFlow.CreatorScene, BuildCreatorContent);
            BuildScene(GameFlow.ComicScene, BuildComicContent);
            BuildScene(GameFlow.VillageScene, BuildVillageContent);
            BuildScene(GameFlow.TavernScene, BuildTavernContent);

            EditorBuildSettings.scenes = new[] { GameFlow.CreatorScene, GameFlow.ComicScene, GameFlow.VillageScene, GameFlow.TavernScene, "SampleScene" }
                .Select(n => new EditorBuildSettingsScene($"{ScenesFolder}{n}.unity", true))
                .ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Sceny gry zbudowane: kreator, komiks, wioska, karczma.");
        }

        private static void BuildScene(string name, System.Action build)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            build();
            EditorSceneManager.SaveScene(scene, $"{ScenesFolder}{name}.unity");
        }

        // =================================================================== kreator i komiks

        private static void BuildCreatorContent()
        {
            MenuCamera();
            new GameObject("GameManagers").AddComponent<Sfx>();
            PrototypeUiBuilder.BuildCreator();
        }

        private static void BuildComicContent()
        {
            MenuCamera();
            GameObject managers = new GameObject("GameManagers");
            managers.AddComponent<Sfx>();
            AudioSource rain = managers.AddComponent<AudioSource>();
            rain.playOnAwake = false;
            PrototypeUiBuilder.Flt(managers.AddComponent<RainAmbience>(), "volume", 0.25f);
            PrototypeUiBuilder.BuildComic();
        }

        private static void MenuCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            Camera cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            go.AddComponent<AudioListener>();
        }

        // =================================================================== wioska

        /// Mapa 100x100: wioska w dolnym rogu (jak dawniej), długa leśna droga w górę do miejsca ataku bestii.
        /// Pola dalej niż ForestReach od drogi (poza obszarem wioski) nie mają ziemi: tam jest ciemność lasu.
        private const int VillageSize = 100;
        private const int VillageArea = 60;
        private const float ForestReach = 15f;
        private static readonly Vector2Int Square = new Vector2Int(27, 24);
        /// Miejsce ataku: spalony dąb leży w poprzek drogi, drużyna budzi się tuż pod nim.
        private static readonly Vector2Int AttackCell = new Vector2Int(90, 89);
        private static readonly Vector2Int[] StartCells = { new Vector2Int(87, 87), new Vector2Int(86, 86), new Vector2Int(88, 86) };
        private static readonly Vector2Int[] FromTavernCells = { new Vector2Int(29, 22), new Vector2Int(28, 23), new Vector2Int(28, 21) };

        // Budynki: kotwica (najmniejsze x, y) i rozmiar podstawy w polach
        private static readonly RectInt TavernLot = new RectInt(31, 20, 5, 5);
        private static readonly Vector2Int TavernDoorCell = new Vector2Int(31, 22);
        private static readonly RectInt LitHouseLot = new RectInt(21, 27, 5, 3);
        private static readonly RectInt DarkHouseLot = new RectInt(31, 33, 3, 2);

        /// Kręta droga przez Krukawy Las (ok. 3 razy dłuższa niż pierwsza wersja).
        private static readonly Vector2Int[] ForestPath =
        {
            new Vector2Int(89, 88), new Vector2Int(84, 86), new Vector2Int(80, 82), new Vector2Int(80, 76), new Vector2Int(84, 71),
            new Vector2Int(85, 65), new Vector2Int(80, 61), new Vector2Int(73, 62), new Vector2Int(67, 64), new Vector2Int(62, 61),
            new Vector2Int(60, 55), new Vector2Int(62, 49), new Vector2Int(58, 44), new Vector2Int(52, 43), new Vector2Int(47, 45),
            new Vector2Int(43, 41), new Vector2Int(43, 38), new Vector2Int(40, 37), new Vector2Int(38, 34), new Vector2Int(36, 31),
            new Vector2Int(33, 29), new Vector2Int(29, 26)
        };

        /// Ślad od drogi w głąb lasu: wilcze łapy przechodzą w ludzkie stopy (co pół pola, w lewo na ekranie).
        private static readonly Vector2Int BeastTrailStart = new Vector2Int(82, 85);
        private const int BeastTrailCells = 8;
        private static readonly Vector2Int ClawLogCell = new Vector2Int(85, 89);
        private static readonly Vector2Int FurCell = new Vector2Int(84, 84);

        /// Czy pole należy do świata (ma ziemię): obszar wioski albo pas lasu wzdłuż drogi.
        private static bool InWorld(Vector2Int c)
        {
            if (c.x < 0 || c.y < 0 || c.x >= VillageSize || c.y >= VillageSize) return false;
            if (c.x < VillageArea && c.y < VillageArea) return true;
            return DistanceToPolyline(c, ForestPath) <= ForestReach || (c - AttackCell).sqrMagnitude <= 100;
        }
        private static readonly Vector2Int[] SouthRoad = { new Vector2Int(26, 22), new Vector2Int(24, 16), new Vector2Int(26, 8), new Vector2Int(28, 0) };
        private static readonly Vector2Int[] River =
        {
            new Vector2Int(-1, 45), new Vector2Int(5, 38), new Vector2Int(8, 30), new Vector2Int(10, 22),
            new Vector2Int(9, 14), new Vector2Int(12, 6), new Vector2Int(14, -1)
        };

        private static readonly HashSet<Vector2Int> RiverCells = new HashSet<Vector2Int>();
        private static readonly HashSet<Vector2Int> ShoreCells = new HashSet<Vector2Int>();
        private static readonly HashSet<Vector2Int> PathCells = new HashSet<Vector2Int>();
        private static readonly HashSet<Vector2Int> SquareCells = new HashSet<Vector2Int>();

        private static void BuildVillageContent()
        {
            Random.InitState(777);
            MapMarks.Clear();
            _pointScale = 0.62f;
            Art art = LoadArt();
            VillageArt va = LoadVillageArt();
            DialogueAsset watchman = EnsureDialogue("StraznikNocny", SampleDialogues.CreateNightWatchman);

            PlanVillage();

            // Ziemia, woda, ścieżki i kałuże
            GameObject root = new GameObject("IsoWorld");
            root.AddComponent<IsoWorld>();
            GameObject gridGo = new GameObject("IsoGrid");
            gridGo.transform.SetParent(root.transform, false);
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Isometric;
            grid.cellSize = new Vector3(1f, 0.5f, 1f);

            Tilemap ground = CreateTilemap("Ziemia", gridGo.transform, -10000);
            Tilemap water = CreateTilemap("Woda", gridGo.transform, -9960);
            Tilemap path = CreateTilemap("Sciezka", gridGo.transform, -9950);
            Tilemap puddles = CreateTilemap("Kaluze", gridGo.transform, -9940);
            CreateTilemap("Podswietlenie", gridGo.transform, -9000);
            Tilemap obstacles = new GameObject("Przeszkody").AddComponent<Tilemap>();
            obstacles.transform.SetParent(gridGo.transform, false);

            for (int x = 0; x < VillageSize; x++)
            {
                for (int y = 0; y < VillageSize; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!InWorld(cell)) continue;
                    Vector3Int c = ToV3(cell);
                    bool cobble = SquareCells.Contains(cell) && va.Cobble.Length > 0;
                    TileBase[] set = cobble ? va.Cobble : art.Grass;
                    ground.SetTile(c, set[Random.Range(0, set.Length)]);

                    if (RiverCells.Contains(cell))
                    {
                        water.SetTile(c, va.Water[Random.Range(0, va.Water.Length)]);
                        obstacles.SetTile(c, va.Water[0]);
                    }
                    else if (ShoreCells.Contains(cell) && va.Shore != null)
                    {
                        water.SetTile(c, va.Shore);
                    }

                    if (PathCells.Contains(cell) && !SquareCells.Contains(cell) && va.DirtPath != null) path.SetTile(c, va.DirtPath);
                    if ((PathCells.Contains(cell) || SquareCells.Contains(cell)) && va.Puddles.Length > 0 && Random.value < 0.1f)
                    {
                        puddles.SetTile(c, va.Puddles[Random.Range(0, va.Puddles.Length)]);
                    }
                }
            }

            GameObject propsGo = new GameObject("Rekwizyty");
            propsGo.transform.SetParent(root.transform, false);
            Transform props = propsGo.transform;
            Transform lights = new GameObject("Swiatla").transform;

            var reserved = new HashSet<Vector2Int>();
            BuildVillageBuildings(grid, props, lights, art, va, reserved);
            BuildAttackSite(grid, props, lights, va, reserved);
            BuildVillageNature(grid, props, art, reserved);
            BuildWisps(grid, props, lights, va);

            // Drużyna: bohater z kreatora i dwoje towarzyszy (z latarnią przy bohaterze)
            BuildGameParty(grid, art, StartCells, true);
            Transform people = new GameObject("Postacie").transform;
            GameObject guard = CreateNpc(people, grid, "Straznik", "npc_straznik", new Vector2Int(28, 19), false);
            Interactable talk = guard.AddComponent<Interactable>();
            PrototypeUiBuilder.Str(talk, "displayName", "Dobiesław, strażnik");
            PrototypeUiBuilder.Ref(talk, "dialogue", watchman);
            PrototypeUiBuilder.SetColor(talk, "portraitColor", new Color(0.55f, 0.45f, 0.3f, 1f));
            DepthSort.ApplyNow(guard);
            PointLight(guard.transform, guard.transform.position + new Vector3(0.15f, 0.55f, 0f), LampLight, 0.7f, 2.4f, 0.08f, "Latarnia straznika");

            Spawn("start", StartCells);
            Spawn("z_karczmy", FromTavernCells);

            GlobalLight(NightAmbient, 0.3f);
            Camera cam = GameCamera(grid.GetCellCenterWorld(ToV3(StartCells[0])), new Color(0.03f, 0.04f, 0.06f, 1f));
            BuildRain(cam, va);
            Atmosphere(cam, "Noc_las", true);

            GameObject managers = GameManagers(0.4f, false);
            managers.name = "GameManagers";

            PrototypeUiBuilder.Build(VillageMinimap(), "minimapa_wioska",
                "Krukawy Las, burzowa noc. Drużyna budzi się poraniona pod spalonym dębem. Rozejrzyj się: bestia zostawiła ślady. " +
                "Długa leśna droga prowadzi w dół do wioski, do karczmy Pod Złamanym Kłem (kliknij budynek, aby wejść).");
        }

        /// Ścieżki, plac, rzeka z brzegiem (przed budową ziemi i minimapy).
        private static void PlanVillage()
        {
            RiverCells.Clear();
            ShoreCells.Clear();
            PathCells.Clear();
            SquareCells.Clear();

            for (int x = 0; x < VillageSize; x++)
            {
                for (int y = 0; y < VillageSize; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!InWorld(cell)) continue;
                    if (DistanceToPolyline(cell, River) <= 1.6f) RiverCells.Add(cell);
                    if (DistanceToPolyline(cell, ForestPath) <= 1.15f || DistanceToPolyline(cell, SouthRoad) <= 1.15f) PathCells.Add(cell);
                    if ((cell - Square).sqrMagnitude <= 11) SquareCells.Add(cell);
                }
            }
            // Wąska dróżka od placu do drzwi karczmy
            for (int x = Square.x; x <= TavernDoorCell.x - 1; x++)
            {
                PathCells.Add(new Vector2Int(x, TavernDoorCell.y));
                PathCells.Add(new Vector2Int(x, TavernDoorCell.y - 1));
            }

            foreach (Vector2Int c in RiverCells)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        var n = new Vector2Int(c.x + dx, c.y + dy);
                        if (!RiverCells.Contains(n) && InWorld(n)) ShoreCells.Add(n);
                    }
                }
            }
            PathCells.ExceptWith(RiverCells);
        }

        private static float DistanceToPolyline(Vector2Int cell, Vector2Int[] points)
        {
            float best = float.MaxValue;
            Vector2 p = cell;
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[i + 1];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        private static void BuildVillageBuildings(Grid grid, Transform props, Transform lights, Art art, VillageArt va, HashSet<Vector2Int> reserved)
        {
            Transform village = new GameObject("Wioska").transform;
            village.SetParent(props, false);

            // Karczma (wejście = drzwi do sceny wnętrza)
            GameObject tavern = CreateLotProp(grid, village, va.Tavern, TavernLot, "Karczma Pod Złamanym Kłem", 1.25f);
            CreateTavernEntrance(grid, village, tavern, va);
            Vector3 tc = LotCenter(grid, TavernLot);
            PointLight(lights, tc + new Vector3(-1.45f, 0.35f, 0f), LampLight, 1.2f, 3.2f, 0.1f, "Okno karczmy");
            PointLight(lights, tc + new Vector3(0.9f, 0.1f, 0f), LampLight, 1.1f, 3f, 0.1f, "Okno karczmy");
            PointLight(lights, tc + new Vector3(-0.2f, 2.6f, 0f), LampLight, 0.7f, 2.6f, 0.08f, "Okno pietra");
            PointLight(lights, grid.GetCellCenterWorld(ToV3(TavernDoorCell + Vector2Int.left)) + new Vector3(0f, 0.6f, 0f), LampLight, 1.3f, 3.4f, 0.12f, "Lampa przy drzwiach");

            // Duży dom sołtysa ze światłem w oknach i ciemna, pusta chałupa przy drodze
            CreateLotProp(grid, village, va.LitHouse, LitHouseLot, "Dom sołtysa", 1.2f);
            Vector3 hc = LotCenter(grid, LitHouseLot);
            PointLight(lights, hc + new Vector3(0.6f, -0.2f, 0f), LampLight, 1.1f, 3.4f, 0.06f, "Okna domu");
            PointLight(lights, hc + new Vector3(-0.9f, 0.3f, 0f), LampLight, 0.9f, 3f, 0.06f, "Okna domu");
            PointLight(lights, hc + new Vector3(0.1f, 1.8f, 0f), LampLight, 0.6f, 2.4f, 0.06f, "Okna poddasza");
            GameObject dark = CreateLotProp(grid, village, va.DarkHouse, DarkHouseLot, "Pusta chałupa", 1.1f);
            dark.GetComponent<SpriteRenderer>().color = new Color(0.78f, 0.8f, 0.9f, 1f);
            CreateDarkHouseInspect(grid, village, dark);
            ClearCircle(reserved, new Vector2Int(32, 32), 3);

            foreach (RectInt lot in new[] { TavernLot, LitHouseLot, DarkHouseLot })
            {
                for (int x = lot.xMin - 1; x <= lot.xMax; x++)
                {
                    for (int y = lot.yMin - 1; y <= lot.yMax + 1; y++) reserved.Add(new Vector2Int(x, y));
                }
            }

            // Latarnie uliczne
            Vector2Int[] lamps = { new Vector2Int(30, 26), new Vector2Int(23, 22), new Vector2Int(31, 18), new Vector2Int(35, 27), new Vector2Int(26, 14) };
            foreach (Vector2Int cell in lamps)
            {
                CreateTownProp(grid, village, va.Lamp, cell, "Latarnia", 0.85f);
                PointLight(lights, grid.GetCellCenterWorld(ToV3(cell)) + new Vector3(0f, 1.35f, 0f), LampLight, 1.35f, 3.5f, 0.07f, "Latarnia");
                ClearCircle(reserved, cell, 1);
            }

            // Plac: studnia, ławka, beczki; obejście karczmy: wóz, drewno, skrzynki
            CreateTownProp(grid, village, art.Town.Well, new Vector2Int(26, 25), "Studnia", 0.9f);
            CreateTownProp(grid, village, va.Bench, new Vector2Int(29, 27), "Ławka", 0.8f);
            CreateTownProp(grid, village, art.Town.Barrel, new Vector2Int(30, 24), "Beczka", 1f);
            CreateTownProp(grid, village, art.Town.Barrel, new Vector2Int(30, 25), "Beczka", 1f);
            CreateTownProp(grid, village, art.Town.Crates, new Vector2Int(36, 19), "Skrzynki", 0.9f);
            CreateTownProp(grid, village, va.Cart, new Vector2Int(33, 18), "Wóz z sianem", 0.9f);
            CreateTownProp(grid, village, va.Firewood, new Vector2Int(36, 25), "Drewno na opał", 0.9f);
            CreateTownProp(grid, village, va.Firewood, new Vector2Int(30, 32), "Drewno na opał", 0.8f);
            CreateTownProp(grid, village, va.Signpost, new Vector2Int(35, 33), "Drogowskaz", 0.9f);
            CreateTownProp(grid, village, va.Shrine, new Vector2Int(39, 39), "Kapliczka", 0.9f);
            PointLight(lights, grid.GetCellCenterWorld(ToV3(new Vector2Int(39, 39))) + new Vector3(0.05f, 0.7f, 0f), LampLight, 0.8f, 1.6f, 0.2f, "Swieczka w kapliczce");

            // Pole z płotem i stogami na południowym zachodzie, ogródek za domem sołtysa
            FenceLine(grid, village, va, new Vector2Int(14, 18), new Vector2Int(22, 18));
            FenceLine(grid, village, va, new Vector2Int(14, 11), new Vector2Int(14, 17));
            FenceLine(grid, village, va, new Vector2Int(22, 11), new Vector2Int(22, 15));
            CreateTownProp(grid, village, va.Haystack, new Vector2Int(17, 15), "Stóg siana", 1f);
            CreateTownProp(grid, village, va.Haystack, new Vector2Int(19, 13), "Stóg siana", 0.9f);
            CreateTownProp(grid, village, va.Haystack, new Vector2Int(16, 12), "Stóg siana", 0.95f);
            FenceLine(grid, village, va, new Vector2Int(20, 32), new Vector2Int(27, 32));
            FenceLine(grid, village, va, new Vector2Int(19, 27), new Vector2Int(19, 31));
            for (int x = 13; x <= 23; x++)
            {
                for (int y = 10; y <= 19; y++) reserved.Add(new Vector2Int(x, y));
            }
            for (int x = 19; x <= 28; x++)
            {
                for (int y = 30; y <= 33; y++) reserved.Add(new Vector2Int(x, y));
            }

            foreach (Vector2Int c in SquareCells) reserved.Add(c);
            foreach (Vector2Int c in PathCells) reserved.Add(c);
            foreach (Vector2Int c in RiverCells) reserved.Add(c);
            foreach (Vector2Int c in ShoreCells) reserved.Add(c);
        }

        /// Budynek na kilka pól: sprite na środku podstawy, klocki blokujące każde pole (jak CreateBigProp).
        private static GameObject CreateLotProp(Grid grid, Transform parent, Sprite sprite, RectInt lot, string name, float scale)
        {
            CreateBigProp(grid, parent, sprite, lot.position, lot.size, name, scale);
            Transform created = parent.GetChild(parent.childCount - 1);
            for (int x = lot.xMin; x < lot.xMax; x++)
            {
                for (int y = lot.yMin; y < lot.yMax; y++) MapMarks[new Vector2Int(x, y)] = MapWall;
            }
            return created.gameObject;
        }

        private static Vector3 LotCenter(Grid grid, RectInt lot)
        {
            return (grid.GetCellCenterWorld(ToV3(lot.position)) + grid.GetCellCenterWorld(ToV3(lot.position + lot.size - Vector2Int.one))) * 0.5f;
        }

        /// Drzwi karczmy: obiekt w polu ściany z drzwiami, kolider na całą bryłę budynku (klik w karczmę = wejście).
        private static void CreateTavernEntrance(Grid grid, Transform parent, GameObject tavern, VillageArt va)
        {
            GameObject door = new GameObject("Wejscie do karczmy");
            door.transform.SetParent(parent, false);
            door.transform.position = grid.GetCellCenterWorld(ToV3(TavernDoorCell));

            var box = door.AddComponent<BoxCollider2D>();
            Vector3 center = tavern.transform.position - door.transform.position;
            box.offset = new Vector2(center.x, center.y + 1.7f);
            box.size = new Vector2(4.2f, 4.6f);

            SceneDoor sceneDoor = door.AddComponent<SceneDoor>();
            PrototypeUiBuilder.Str(sceneDoor, "title", "Karczma Pod Złamanym Kłem");
            PrototypeUiBuilder.Str(sceneDoor, "actionText", "Kliknij, aby wejść do środka");
            PrototypeUiBuilder.Str(sceneDoor, "targetScene", GameFlow.TavernScene);
            PrototypeUiBuilder.Str(sceneDoor, "spawnId", "z_wioski");
        }

        /// Pusta chałupa bartnika: klik pokazuje opis (bez wchodzenia do środka).
        private static void CreateDarkHouseInspect(Grid grid, Transform parent, GameObject house)
        {
            var front = new Vector2Int(DarkHouseLot.xMin, DarkHouseLot.yMin);
            GameObject go = new GameObject("Drzwi pustej chałupy");
            go.transform.SetParent(parent, false);
            go.transform.position = grid.GetCellCenterWorld(ToV3(front));
            var box = go.AddComponent<BoxCollider2D>();
            Vector3 center = house.transform.position - go.transform.position;
            box.offset = new Vector2(center.x, center.y + 0.9f);
            box.size = new Vector2(2.4f, 2.2f);

            Patron note = go.AddComponent<Patron>();
            PrototypeUiBuilder.Str(note, "displayName", "Pusta chałupa");
            PrototypeUiBuilder.Str(note, "actionText", "Kliknij, aby się rozejrzeć");
            PrototypeUiBuilder.StrArray(note, "lines", new[]
            {
                "Drzwi skrzypią na wietrze. W środku ciemno i zimno.",
                "Na progu leży przewrócona latarnia. Ktoś stąd wybiegł w pośpiechu.",
                "Przez szparę w okiennicy widać ule ustawione pod ścianą. Puste."
            });
            PrototypeUiBuilder.Flt(note, "minDelay", 100000f);
            PrototypeUiBuilder.Flt(note, "maxDelay", 100000f);
        }

        /// Miejsce ataku bestii: spalony dąb w poprzek drogi i ślady do zbadania
        /// (pazury na kłodzie, kępka sierści, łapy przechodzące w ludzkie stopy).
        private static void BuildAttackSite(Grid grid, Transform props, Transform lights, VillageArt va, HashSet<Vector2Int> reserved)
        {
            Transform site = new GameObject("Miejsce ataku").transform;
            site.SetParent(props, false);
            ClearCircle(reserved, new Vector2Int(87, 87), 3);

            // Spalony dąb: tli się, droga z powrotem zamknięta
            GameObject oak = CreateDecor(grid, site, va.BurnedOak, AttackCell, "Spalony dąb", 1f, true);
            if (oak != null)
            {
                var box = oak.AddComponent<BoxCollider2D>();
                box.size = new Vector2(2.6f, 1.2f);
                box.offset = new Vector2(0f, 0.5f);
                Patron note = oak.AddComponent<Patron>();
                PrototypeUiBuilder.Str(note, "displayName", "Spalony dąb");
                PrototypeUiBuilder.Str(note, "actionText", "Kliknij, aby się przyjrzeć");
                PrototypeUiBuilder.StrArray(note, "lines", new[]
                {
                    "Pień wciąż się tli. Drogi z powrotem, do karawany, nie ma.",
                    "Piorun rozłupał dąb na pół. Pachnie ozonem i spalenizną."
                });
                PrototypeUiBuilder.Flt(note, "minDelay", 100000f);
                PrototypeUiBuilder.Flt(note, "maxDelay", 100000f);
            }
            foreach (Vector2Int c in new[] { AttackCell + new Vector2Int(-1, 1), AttackCell + new Vector2Int(1, -1), AttackCell + new Vector2Int(-2, 2), AttackCell + new Vector2Int(2, -2) })
            {
                MapMarks[c] = MapWall;
                reserved.Add(c);
                CreateBlocker(site, grid, c);
            }
            PointLight(lights, grid.GetCellCenterWorld(ToV3(AttackCell)) + new Vector3(0.2f, 0.3f, 0f), FireLight, 1.2f, 3.2f, 0.35f, "Zar w pniu");

            // Kłoda z pazurami (blokuje pole)
            GameObject log = CreateDecor(grid, site, va.ClawLog, ClawLogCell, "Kłoda", 1f, false);
            ClearCircle(reserved, ClawLogCell, 1);
            AddClue(log, "Ślady pazurów",
                "Na korze kłody cztery głębokie, świeże bruzdy. Każda szeroka na palec. Żaden niedźwiedź nie ma takiej łapy.",
                "", 0, true, new Vector2(1.6f, 0.9f), null, "slady_pazurow");

            // Kępka sierści przy drodze (płasko na ziemi)
            GameObject fur = FlatDecal(site, grid, FurCell, va.Fur, "Sierść", Vector3.zero);
            AddClue(fur, "Kępka sierści",
                "Sztywna, nienaturalnie gruba czarna sierść. Pachnie mokrym psem i zepsutym mięsem.",
                "", 0, false, new Vector2(0.8f, 0.5f), null, "siersc_bestii");

            // Odciski: najpierw ogromne wilcze łapy, w połowie drogi bose ludzkie stopy, potem znikają
            var prints = new List<SpriteRenderer>();
            Vector3 from = grid.GetCellCenterWorld(ToV3(BeastTrailStart));
            Vector3 step = (grid.GetCellCenterWorld(ToV3(BeastTrailStart + new Vector2Int(-1, 1))) - from) * 0.5f;
            int count = BeastTrailCells * 2;
            for (int i = 0; i < count; i++)
            {
                bool paw = i < count / 2;
                bool left = i % 2 == 0;
                Sprite sprite = paw ? (left ? va.PawL : va.PawR) : (left ? va.FootL : va.FootR);
                Vector3 offset = step * i + new Vector3(0f, left ? 0.07f : -0.07f, 0f);
                GameObject print = FlatDecal(site, grid, BeastTrailStart, sprite, paw ? "Odcisk łapy" : "Odcisk stopy", offset);
                if (paw) print.transform.localScale = Vector3.one * 1.3f;
                SpriteRenderer sr = print.GetComponent<SpriteRenderer>();
                if (i >= count - 3) sr.color = new Color(1f, 1f, 1f, 0.6f - (i - (count - 3)) * 0.18f);
                else prints.Add(sr);
            }
            for (int i = 0; i <= BeastTrailCells; i++)
            {
                Vector2Int c = BeastTrailStart + new Vector2Int(-i, i);
                // Polana wokół śladów: korony sosen z pól niżej na ekranie nie mogą ich zasłaniać
                ClearCircle(reserved, c, 2);
                ClearCircle(reserved, c - Vector2Int.one * 2, 2);
                ClearCircle(reserved, c - Vector2Int.one * 4, 2);
                ClearCircle(reserved, c - Vector2Int.one * 6, 1);
            }

            GameObject trail = new GameObject("Slady w blocie");
            trail.transform.SetParent(site, false);
            trail.transform.position = from + step * (count / 2f);
            AddClue(trail, "Ślady w błocie",
                "Ogromne odciski wilczych łap... a kilkanaście kroków dalej płynnie zmieniają się w ślady bosych, ludzkich stóp. " +
                "Zwykłej, ludzkiej wielkości. Potem deszcz zmywa wszystko.",
                "Percepcja", 12, false, new Vector2(4f, 1.4f), prints.ToArray(), "slady_wilkolaka");
            Clue trailClue = trail.GetComponent<Clue>();
            PrototypeUiBuilder.Str(trailClue, "intro",
                "Od drogi w las prowadzi rząd odcisków w błocie. Deszcz już je rozmywa: jeszcze chwila i nic z nich nie zostanie.");
            PrototypeUiBuilder.Str(trailClue, "skillAction", "Pochyl się i przyjrzyj odciskom.");
            PrototypeUiBuilder.Str(trailClue, "failText",
                "Patrzysz za długo w złym miejscu. Woda zalewa odciski i zamienia je w bezkształtne kałuże. Wiesz tylko, że coś ciężkiego poszło w las.");
        }

        private static void CreateBlocker(Transform parent, Grid grid, Vector2Int cell)
        {
            GameObject block = new GameObject("Blokada");
            block.transform.SetParent(parent, false);
            block.transform.position = grid.GetCellCenterWorld(ToV3(cell));
            PrototypeUiBuilder.Bool(block.AddComponent<IsoProp>(), "blocksMovement", true);
        }

        private static void AddClue(GameObject go, string title, string discovery, string skill, int difficulty, bool blocks,
            Vector2 colliderSize, SpriteRenderer[] reveal, string flag)
        {
            if (go == null) return;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = colliderSize;
            box.offset = new Vector2(0f, blocks ? colliderSize.y * 0.4f : 0f);
            Clue clue = go.AddComponent<Clue>();
            PrototypeUiBuilder.Str(clue, "title", title);
            PrototypeUiBuilder.Str(clue, "discovery", discovery);
            PrototypeUiBuilder.Str(clue, "skill", skill);
            PrototypeUiBuilder.Int(clue, "difficulty", difficulty);
            PrototypeUiBuilder.Bool(clue, "blocks", blocks);
            PrototypeUiBuilder.Str(clue, "flag", flag);
            PrototypeUiBuilder.Flt(clue, "noticeRadius", string.IsNullOrEmpty(skill) ? 2.2f : 3f);
            if (reveal != null) PrototypeUiBuilder.RefArray(clue, "reveal", reveal.Cast<Object>().ToArray());
        }

        /// Płaski znak na ziemi (odcisk, sierść): pod postaciami, nad ścieżką i kałużami.
        private static GameObject FlatDecal(Transform parent, Grid grid, Vector2Int cell, Sprite sprite, string name, Vector3 offset)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = grid.GetCellCenterWorld(ToV3(cell)) + offset;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = -9930;
            return go;
        }

        private static void FenceLine(Grid grid, Transform parent, VillageArt va, Vector2Int from, Vector2Int to)
        {
            bool alongX = from.y == to.y;
            int steps = alongX ? Mathf.Abs(to.x - from.x) : Mathf.Abs(to.y - from.y);
            Vector2Int dir = alongX ? new Vector2Int(System.Math.Sign(to.x - from.x), 0) : new Vector2Int(0, System.Math.Sign(to.y - from.y));
            for (int i = 0; i <= steps; i++)
            {
                CreateTownProp(grid, parent, alongX ? va.FenceX : va.FenceY, from + dir * i, "Płot", 1f);
            }
        }

        /// Las na północy (gęsty, z wolnym pasem wzdłuż ścieżki), zagajniki przy brzegach mapy i krzaki we wsi.
        private static void BuildVillageNature(Grid grid, Transform props, Art art, HashSet<Vector2Int> reserved)
        {
            Transform nature = new GameObject("Przyroda").transform;
            nature.SetParent(props, false);
            var taken = new HashSet<Vector2Int>(reserved);

            for (int x = 0; x < VillageSize; x++)
            {
                for (int y = 0; y < VillageSize; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (taken.Contains(cell) || !InWorld(cell)) continue;

                    float toPath = DistanceToPolyline(cell, ForestPath);
                    float toRoad = DistanceToPolyline(cell, SouthRoad);
                    // Skraj świata: gęsta ściana drzew przed ciemnością
                    bool edge = x < 2 || y < 2 || !InWorld(cell + new Vector2Int(2, 0)) || !InWorld(cell + new Vector2Int(-2, 0))
                                || !InWorld(cell + new Vector2Int(0, 2)) || !InWorld(cell + new Vector2Int(0, -2));
                    int sum = x + y;

                    float treeChance;
                    if (edge) treeChance = 0.75f;
                    else if (sum >= 66) treeChance = toPath > 9f ? 0.58f : 0.45f;
                    else if (sum >= 58) treeChance = 0.28f;
                    else treeChance = 0.04f;

                    // Wolny pas przy ścieżce i drodze: korony nie zasłaniają drogi
                    // Korony drzew sięgają ok. 2 pola w górę ekranu: pola tuż poniżej drogi też muszą być wolne
                    float belowPath = Mathf.Min(DistanceToPolyline(cell + Vector2Int.one, ForestPath), DistanceToPolyline(cell + Vector2Int.one * 2, ForestPath));
                    bool sparse = toPath < 3.6f || belowPath < 2.2f || toRoad < 3f || (cell - Square).sqrMagnitude < 64;
                    float roll = Random.value;

                    if (sparse)
                    {
                        // Przy ścieżce tylko pojedyncze krzaki
                        if (roll < 0.05f && toPath > 1.6f && toRoad > 1.6f && art.Bush.Length > 0)
                        {
                            CreateSheetProp(grid, nature, art.Bush, art.BushShadow, cell, "Krzak", false, 1f);
                            taken.Add(cell);
                        }
                    }
                    else if (roll < treeChance)
                    {
                        PlaceTree(grid, nature, art, cell, sum >= 58 || edge);
                        taken.Add(cell);
                    }
                    else if (roll < treeChance + 0.05f)
                    {
                        if (art.Bush.Length > 0 && Random.value < 0.8f) CreateSheetProp(grid, nature, art.Bush, art.BushShadow, cell, "Krzak", false, 1f);
                        else if (art.Rock.Length > 0) CreateSheetProp(grid, nature, art.Rock, art.RockShadow, cell, "Kamień", true, 1f);
                        taken.Add(cell);
                    }
                }
            }
        }

        private static void PlaceTree(Grid grid, Transform parent, Art art, Vector2Int cell, bool forest)
        {
            // Tylko letnie drzewa z paczki Mythryl (bez kwitnących i jesiennych z drugiej paczki)
            if (forest && art.Pine.Length > 0 && Random.value < 0.6f) CreateSheetProp(grid, parent, art.Pine, art.PineShadow, cell, "Sosna", true, 1f);
            else if (art.CommonTree.Length > 0) CreateSheetProp(grid, parent, art.CommonTree, art.CommonTreeShadow, cell, "Drzewo", true, 1f);
        }

        /// Zielone błędne ognie w głębi lasu (te z komiksu).
        private static void BuildWisps(Grid grid, Transform props, Transform lights, VillageArt va)
        {
            foreach (Vector2Int cell in new[] { new Vector2Int(74, 70), new Vector2Int(91, 72), new Vector2Int(68, 52), new Vector2Int(53, 51), new Vector2Int(72, 82) })
            {
                Vector3 pos = grid.GetCellCenterWorld(ToV3(cell)) + new Vector3(0f, 0.5f, 0f);
                GameObject wisp = new GameObject("Bledny ognik");
                wisp.transform.SetParent(props, false);
                wisp.transform.position = pos;
                wisp.transform.localScale = Vector3.one * 0.6f;
                var sr = wisp.AddComponent<SpriteRenderer>();
                sr.sprite = va.Wisp;
                sr.sortingOrder = 20000;
                PointLight(lights, pos, WispLight, 1.1f, 1.7f, 0.35f, "Bledny ognik");
            }
        }

        private static Color[,] VillageMinimap()
        {
            var cells = new Color[VillageSize, VillageSize];
            for (int x = 0; x < VillageSize; x++)
            {
                for (int y = 0; y < VillageSize; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!InWorld(cell))
                    {
                        cells[x, y] = new Color(0.03f, 0.04f, 0.05f, 1f);
                        continue;
                    }
                    Color c = RiverCells.Contains(cell) ? MapWater : SquareCells.Contains(cell) ? MapCobble : PathCells.Contains(cell) ? MapRoad : MapGrass;
                    if (MapMarks.TryGetValue(cell, out Color mark)) c = mark;
                    float n = Mathf.PerlinNoise(x * 0.35f, y * 0.35f) * 0.08f - 0.04f;
                    // Noc: cała mapa przygaszona i chłodniejsza
                    cells[x, y] = new Color(Mathf.Clamp01((c.r + n) * 0.8f), Mathf.Clamp01((c.g + n) * 0.82f), Mathf.Clamp01((c.b + n) * 0.95f), 1f);
                }
            }
            return cells;
        }

        // =================================================================== karczma (wnętrze)

        private static readonly RectInt Hall = new RectInt(0, 0, 20, 16);
        private static readonly Vector2Int ExitDoor = new Vector2Int(9, 0);
        private static readonly Vector2Int[] FromVillageCells = { new Vector2Int(9, 1), new Vector2Int(8, 2), new Vector2Int(10, 2) };

        private static void BuildTavernContent()
        {
            Random.InitState(1234);
            MapMarks.Clear();
            _pointScale = 1f;
            Art art = LoadArt();
            VillageArt va = LoadVillageArt();
            TownArt town = art.Town;
            DialogueAsset innkeeper = EnsureDialogue("Karczmarka", SampleDialogues.CreateVillageInnkeeper);
            DialogueAsset wit = EnsureDialogue("StaryWit", SampleDialogues.CreateOldWit);

            GameObject root = new GameObject("IsoWorld");
            root.AddComponent<IsoWorld>();
            GameObject gridGo = new GameObject("IsoGrid");
            gridGo.transform.SetParent(root.transform, false);
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Isometric;
            grid.cellSize = new Vector3(1f, 0.5f, 1f);

            Tilemap ground = CreateTilemap("Ziemia", gridGo.transform, -10000);
            CreateTilemap("Podswietlenie", gridGo.transform, -9000);
            for (int x = Hall.xMin; x < Hall.xMax; x++)
            {
                for (int y = Hall.yMin; y < Hall.yMax; y++) ground.SetTile(new Vector3Int(x, y, 0), town.Floor[Random.Range(0, town.Floor.Length)]);
            }

            GameObject propsGo = new GameObject("Rekwizyty");
            propsGo.transform.SetParent(root.transform, false);
            Transform props = propsGo.transform;
            Transform lights = new GameObject("Swiatla").transform;

            BuildHallWalls(grid, props, town, va);

            // Bar: lada, za nią karczmarka między regałami i beczkami
            for (int x = 1; x <= 8; x++) CreateTownProp(grid, props, town.Counter, new Vector2Int(x, 12), "Lada", 1f);
            CreateTownProp(grid, props, town.Shelf, new Vector2Int(1, 14), "Regał", 1f);
            CreateTownProp(grid, props, town.Barrel, new Vector2Int(2, 14), "Beczka", 1f);
            CreateTownProp(grid, props, town.Shelf, new Vector2Int(4, 14), "Regał", 1f);
            CreateTownProp(grid, props, town.Barrel, new Vector2Int(6, 14), "Beczka", 1f);
            CreateTownProp(grid, props, town.Barrel, new Vector2Int(7, 14), "Beczka", 1f);
            CreateTownProp(grid, props, town.Shelf, new Vector2Int(8, 14), "Regał", 1f);
            PointLight(lights, grid.GetCellCenterWorld(new Vector3Int(3, 12, 0)) + new Vector3(0f, 0.9f, 0f), LampLight, 1f, 3.6f, 0.08f, "Lampa nad barem");
            PointLight(lights, grid.GetCellCenterWorld(new Vector3Int(7, 12, 0)) + new Vector3(0f, 0.9f, 0f), LampLight, 1f, 3.6f, 0.08f, "Lampa nad barem");

            // Kominek w tylnym rogu
            CreateBigProp(grid, props, town.Fireplace, new Vector2Int(15, 13), new Vector2Int(2, 2), "Kominek", 1f);
            PointLight(lights, LotCenter(grid, new RectInt(15, 13, 2, 2)) + new Vector3(0f, 0.4f, 0f), FireLight, 1.6f, 7f, 0.2f, "Ogien w kominku");
            CreateTownProp(grid, props, va.Bench, new Vector2Int(17, 11), "Ławka", 0.8f);

            // Stoły ze świecami
            Vector2Int[] tables =
            {
                new Vector2Int(4, 8), new Vector2Int(8, 8), new Vector2Int(12, 8), new Vector2Int(4, 4),
                new Vector2Int(8, 4), new Vector2Int(12, 4), new Vector2Int(16, 8), new Vector2Int(16, 4)
            };
            foreach (Vector2Int t in tables)
            {
                CreateTownProp(grid, props, town.Table, t, "Stół", 0.9f);
                PointLight(lights, grid.GetCellCenterWorld(ToV3(t)) + new Vector3(0f, 0.45f, 0f), LampLight, 0.85f, 2.6f, 0.12f, "Swieca");
            }

            // Zapasy pod ścianami
            CreateTownProp(grid, props, town.Barrel, new Vector2Int(18, 1), "Beczka", 1f);
            CreateTownProp(grid, props, town.Barrel, new Vector2Int(18, 2), "Beczka", 1f);
            CreateTownProp(grid, props, town.Crates, new Vector2Int(18, 14), "Skrzynki", 0.9f);
            CreateTownProp(grid, props, town.Crates, new Vector2Int(1, 2), "Skrzynki", 0.85f);
            CreateTownProp(grid, props, town.Barrel, new Vector2Int(1, 1), "Beczka", 1f);
            CreateTownProp(grid, props, va.Bench, new Vector2Int(13, 1), "Ławka", 0.8f);
            CreateTownProp(grid, props, va.Bench, new Vector2Int(5, 1), "Ławka", 0.8f);

            // Ludzie: karczmarka, stary Wit i tłum gości
            Transform people = new GameObject("Postacie").transform;
            GameObject barmaid = CreateNpc(people, grid, "Karczmarka", "npc_karczmarka", new Vector2Int(5, 13), false);
            Interactable talk = barmaid.AddComponent<Interactable>();
            PrototypeUiBuilder.Str(talk, "displayName", "Halina, karczmarka");
            PrototypeUiBuilder.Ref(talk, "dialogue", innkeeper);
            PrototypeUiBuilder.SetColor(talk, "portraitColor", new Color(0.75f, 0.4f, 0.3f, 1f));
            PrototypeUiBuilder.Int(talk, "interactRange", 2);
            DepthSort.ApplyNow(barmaid);

            GameObject old = CreateNpc(people, grid, "StaryWit", "npc_stary_wit", new Vector2Int(14, 11), true);
            Interactable witTalk = old.AddComponent<Interactable>();
            PrototypeUiBuilder.Str(witTalk, "displayName", "Stary Wit");
            PrototypeUiBuilder.Ref(witTalk, "dialogue", wit);
            PrototypeUiBuilder.SetColor(witTalk, "portraitColor", new Color(0.5f, 0.5f, 0.55f, 1f));
            DepthSort.ApplyNow(old);

            BuildPatrons(people, grid, art);

            BuildGameParty(grid, art, FromVillageCells, false);
            Spawn("z_wioski", FromVillageCells);

            GlobalLight(new Color(1f, 0.82f, 0.64f, 1f), 0.42f);
            Camera tavernCam = GameCamera(grid.GetCellCenterWorld(ToV3(FromVillageCells[0])), Color.black);
            Atmosphere(tavernCam, "Noc_karczma", false);
            GameManagers(0.18f, true);

            PrototypeUiBuilder.Build(TavernMinimap(), "minimapa_karczma",
                "Karczma Pod Złamanym Kłem: pełno ludzi, którzy przeczekują burzę. Halina za ladą sprzedaje grzane piwo, " +
                "stary Wit przy kominku opowiada o lesie. Kliknij gościa, aby zagadać. Drzwi w przedniej ścianie prowadzą z powrotem na wioskę.");
        }

        /// Ściany sali: tylne wysokie z oknami, przednie niskie (widać wnętrze), w przedniej drzwi na wioskę.
        private static void BuildHallWalls(Grid grid, Transform parent, TownArt town, VillageArt va)
        {
            Transform walls = new GameObject("Sciany").transform;
            walls.SetParent(parent, false);
            int index = 0;
            for (int x = Hall.xMin; x < Hall.xMax; x++)
            {
                for (int y = Hall.yMin; y < Hall.yMax; y++)
                {
                    bool edge = x == Hall.xMin || x == Hall.xMax - 1 || y == Hall.yMin || y == Hall.yMax - 1;
                    var cell = new Vector2Int(x, y);
                    if (!edge || cell == ExitDoor) continue;

                    bool back = y == Hall.yMax - 1 || x == Hall.xMax - 1;
                    Sprite sprite;
                    if (!back) sprite = town.LowWall;
                    else if (y == Hall.yMax - 1 && x % 5 == 2) sprite = town.WallWindowRight;
                    else if (x == Hall.xMax - 1 && y % 5 == 2) sprite = town.WallWindowLeft;
                    else sprite = index++ % 2 == 0 ? town.Wall : town.WallBrace;

                    CreateTownProp(grid, walls, sprite, cell, back ? "Ściana" : "Murek", 1f);
                    MapMarks[cell] = MapWall;
                }
            }

            // Drzwi na zewnątrz
            GameObject door = new GameObject("Wyjscie");
            door.transform.SetParent(parent, false);
            door.transform.position = grid.GetCellCenterWorld(ToV3(ExitDoor));
            door.AddComponent<SpriteRenderer>().sprite = va.DoorFrame;
            PrototypeUiBuilder.Bool(door.AddComponent<DepthSort>(), "isStatic", true);
            var box = door.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.9f, 1.2f);
            box.offset = new Vector2(0.2f, 0.55f);
            SceneDoor sceneDoor = door.AddComponent<SceneDoor>();
            PrototypeUiBuilder.Str(sceneDoor, "title", "Drzwi karczmy");
            PrototypeUiBuilder.Str(sceneDoor, "actionText", "Kliknij, aby wyjść na wioskę");
            PrototypeUiBuilder.Str(sceneDoor, "targetScene", GameFlow.VillageScene);
            PrototypeUiBuilder.Str(sceneDoor, "spawnId", "z_karczmy");
            DepthSort.ApplyNow(door);
            MapMarks[ExitDoor] = MapRoad;
        }

        private static void BuildPatrons(Transform people, Grid grid, Art art)
        {
            var patrons = new (string name, int x, int y, string[] lines)[]
            {
                ("Drwal Bolko", 3, 8, new[] { "Nie pójdę jutro do lasu. Za żadne pieniądze.", "Psy całą noc wyły na skraj boru.", "Halina, polej jeszcze!" }),
                ("Drwal Zbyszko", 5, 9, new[] { "Bolko się boi, a ja ci mówię: to tylko świetliki.", "Świetliki w listopadzie? Ha!" }),
                ("Woźnica z karawany", 8, 9, new[] { "Trzy dni deszczu. Koła zapadają się po osie.", "Jak tylko przestanie lać, ruszamy na południe." }),
                ("Kupcowa Jadwiga", 9, 8, new[] { "Sukno z Lisowa, najlepsze w okolicy! Tylko kto kupi w taką pogodę?", "Mój mąż został przy wozach. Uparciuch." }),
                ("Najemnik Ostoja", 12, 9, new[] { "Szukam roboty. Płacą tu za cokolwiek?", "Widziałem te zielone światła. Nie idźcie za nimi." }),
                ("Myśliwy Gniewko", 13, 8, new[] { "Ślady w błocie... nie wilcze i nie niedźwiedzie.", "Coś chodzi po lesie na dwóch nogach. I to nie człowiek." }),
                ("Bard Lucjan", 17, 9, new[] { "Pieśń o rycerzu i smoku? Za miedziaka zaśpiewam dwie!", "Hej, kto zna drugą zwrotkę?", "♪ Deszcz pada, piwo leje się... ♪" }),
                ("Pijany chłop", 3, 4, new[] { "Ja... ja się nie boję żadnego lasu! Hik!", "Gdzie moja czapka?", "Jeszcze jeden kufelek..." }),
                ("Młoda Wiesia", 5, 5, new[] { "Mama mówi, żeby nocą nie chodzić nad rzekę.", "Podobno bartnik Jaromir wciąż błąka się po lesie." }),
                ("Rybak Zenon", 8, 5, new[] { "Ryby od tygodnia nie biorą. Rzeka jakaś... cicha.", "Wczoraj woda w rzece była zielona. Przysięgam." }),
                ("Pielgrzym", 9, 3, new[] { "Niech światło prowadzi was przez ciemność.", "Idę do świątyni na południu. Jeśli las mnie przepuści." }),
                ("Hazardzista Kostek", 12, 5, new[] { "Zagramy w kości? Stawka mała, zabawa duża!", "Szóstka! Ha! Znowu szóstka!" }),
                ("Kowal Radomir", 13, 3, new[] { "Podkuję konia, naostrzę miecz. Rano, nie dziś.", "Ostatnio kuję głównie zamki do drzwi. Ludzie się boją." }),
                ("Służka Ola", 10, 11, new[] { "Uwaga, gorące! Przepraszam, przepraszam!", "Halina, trzy piwa do stołu przy kominku!" }),
                ("Stary żołnierz", 16, 6, new[] { "Za moich czasów las palono, jak coś w nim straszyło.", "Pod Grunwaldem było gorzej. Chyba." }),
                ("Woźnica Bartek", 15, 3, new[] { "Konie się płoszą od trzech nocy.", "Karawana nie ruszy, póki szef nie wytrzeźwieje." })
            };

            for (int i = 0; i < patrons.Length; i++)
            {
                var p = patrons[i];
                // Goście patrzą w stronę stołów: co drugi odwrócony
                GameObject go = CreateNpc(people, grid, "Gosc_" + i, "npc_gosc_" + i, new Vector2Int(p.x, p.y), i % 2 == 1);
                Patron patron = go.AddComponent<Patron>();
                PrototypeUiBuilder.Str(patron, "displayName", p.name);
                PrototypeUiBuilder.StrArray(patron, "lines", p.lines);
                PrototypeUiBuilder.Flt(patron, "minDelay", 16f);
                PrototypeUiBuilder.Flt(patron, "maxDelay", 45f);
                DepthSort.ApplyNow(go);
            }
        }

        private static Color[,] TavernMinimap()
        {
            int size = Mathf.Max(Hall.width, Hall.height);
            var cells = new Color[size, size];
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    var cell = new Vector2Int(x, y);
                    Color c = Hall.Contains(cell) ? MapFloor : new Color(0.05f, 0.05f, 0.05f, 1f);
                    if (MapMarks.TryGetValue(cell, out Color mark)) c = mark;
                    cells[x, y] = c;
                }
            }
            return cells;
        }

        // =================================================================== wspólne

        /// Drużyna gry: bohater i dwoje towarzyszy. Statystyki przychodzą z kreatora (PartyState),
        /// a przy uruchomieniu sceny wprost z edytora z Roster (po nazwach obiektów).
        private static void BuildGameParty(Grid grid, Art art, Vector2Int[] cells, bool lantern)
        {
            Transform root = new GameObject("Druzyna").transform;
            string[] names = { "Bohater", "Brenn", "Sylwa" };
            string[] files = { "bohater", "brenn", "sylwa" };
            float[] shadows = { 0.75f, 0.85f, 0.7f };
            Sprite shadow = GeneratedArt.Ensure("cien_postaci", ProceduralSprites.SoftShadow, new Vector2(0.5f, 0.5f));
            for (int i = 0; i < names.Length; i++)
            {
                // Malowane postacie w stylu komiksowej cutscenki (izometryczne, przód + tył + klatki chodu), pivot w stopach
                Sprite front = PaintedSprite($"{files[i]}_przod");
                Sprite back = PaintedSprite($"{files[i]}_tyl");
                Sprite[] walkFront = PaintedWalkSprites($"{files[i]}_chod_przod");
                Sprite[] walkBack = PaintedWalkSprites($"{files[i]}_chod_tyl");
                GameObject go = Unit.CreatePaintedBody(names[i], front, back, shadow, shadows[i], false, walkFront, walkBack);
                go.transform.SetParent(root, false);
                go.transform.position = grid.GetCellCenterWorld(ToV3(cells[Mathf.Min(i, cells.Length - 1)]));
                PrototypeUiBuilder.Int(go.AddComponent<PartyMember>(), "order", i);
                DepthSort.ApplyNow(go);
                if (lantern && i == 0)
                {
                    PointLight(go.transform, go.transform.position + new Vector3(0.22f, 0.55f, 0f), new Color(1f, 0.78f, 0.45f, 1f), 1.4f, 4.2f, 0.06f, "Latarnia bohatera");
                }
            }
        }

        /// Malowany mieszkaniec (widok z przodu), z miękkim cieniem i większym polem kliknięcia niż elf.
        private static GameObject CreateNpc(Transform parent, Grid grid, string name, string file, Vector2Int cell, bool flipped)
        {
            Sprite shadow = GeneratedArt.Ensure("cien_postaci", ProceduralSprites.SoftShadow, new Vector2(0.5f, 0.5f));
            Sprite front = PaintedSprite(file);
            float width = front != null ? Mathf.Clamp(front.rect.width / front.pixelsPerUnit * 0.95f, 0.6f, 0.95f) : 0.75f;
            GameObject go = Unit.CreatePaintedBody(name, front, null, shadow, width, flipped);
            go.transform.SetParent(parent, false);
            go.transform.position = grid.GetCellCenterWorld(ToV3(cell));
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.55f, 1.25f);
            box.offset = new Vector2(0f, 0.62f);
            return go;
        }

        /// Malowana postać: ok. 200 px wysokości przy 144 px na jednostkę (ok. 1,4 jednostki wzrostu), pivot w stopach.
        private static Sprite PaintedSprite(string file)
        {
            string path = $"Assets/Generated/Postacie/{file}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            float pivotY = tex != null ? 7f / tex.height : 0.03f;
            return GeneratedArt.ImportedCharacter(path, 144f, new Vector2(0.5f, pivotY));
        }

        /// Klatki animacji chodu (np. bohater_chod_przod_0..3) — ładuje tyle kolejnych klatek, ile istnieje.
        private static Sprite[] PaintedWalkSprites(string prefix)
        {
            var list = new List<Sprite>();
            for (int i = 0; i < 16; i++)
            {
                string file = $"{prefix}_{i}";
                string path = $"Assets/Generated/Postacie/{file}.png";
                if (!System.IO.File.Exists(path)) break;
                Sprite s = PaintedSprite(file);
                if (s != null) list.Add(s);
            }
            return list.Count > 0 ? list.ToArray() : null;
        }

        private static void Spawn(string id, Vector2Int[] cells)
        {
            Transform spawns = GameObject.Find("PunktyWejscia")?.transform ?? new GameObject("PunktyWejscia").transform;
            GameObject go = new GameObject("Wejscie_" + id);
            go.transform.SetParent(spawns, false);
            SpawnPoint spawn = go.AddComponent<SpawnPoint>();
            PrototypeUiBuilder.Str(spawn, "spawnId", id);
            PrototypeUiBuilder.IntArray(spawn, "cellsX", cells.Select(c => c.x).ToArray());
            PrototypeUiBuilder.IntArray(spawn, "cellsY", cells.Select(c => c.y).ToArray());
        }

        private static Camera GameCamera(Vector3 target, Color background)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            Camera cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.transform.position = new Vector3(target.x, target.y + 0.4f, -10f);
            go.AddComponent<AudioListener>();
            go.AddComponent<IsometricCamera>();
            return cam;
        }

        // =================================================================== nastrój (korekcja kolorów, mgła)

        /// Wygląd jak w komiksowej cutscence: zieleń przesunięta w morski błękit, mocniejszy kontrast, poświata
        /// świateł, ciemne brzegi kadru i delikatne ziarno. Na zewnątrz do tego dwie warstwy dryfującej mgły.
        private static void Atmosphere(Camera cam, string profileName, bool outdoor)
        {
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var go = new GameObject("Nastroj");
            UnityEngine.Rendering.Volume volume = go.AddComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = NightProfile(profileName, outdoor);

            if (!outdoor) return;
            Sprite fogA = GeneratedArt.Tiling("mgla_1", ProceduralSprites.FogNoise(256, 3, 3f), 32f);
            Sprite fogB = GeneratedArt.Tiling("mgla_2", ProceduralSprites.FogNoise(256, 7, 2f), 32f);
            FogSheet(go.transform, "Mgla_dolna", fogA, new Color(0.72f, 0.82f, 0.9f, 0.2f), new Vector2(0.22f, 0.05f), 32000);
            FogSheet(go.transform, "Mgla_gorna", fogB, new Color(0.62f, 0.72f, 0.85f, 0.14f), new Vector2(-0.12f, 0.09f), 32001);
        }

        private static void FogSheet(Transform parent, string name, Sprite sprite, Color color, Vector2 drift, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(64f, 48f);
            sr.color = color;
            sr.sortingOrder = order;
            go.AddComponent<NoDepthSort>();
            FogLayer fog = go.AddComponent<FogLayer>();
            PrototypeUiBuilder.Flt(fog, "tile", sprite.rect.width / sprite.pixelsPerUnit);
            SerializedObject so = new SerializedObject(fog);
            so.FindProperty("drift").vector2Value = drift;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static UnityEngine.Rendering.VolumeProfile NightProfile(string name, bool outdoor)
        {
            string path = $"Assets/Generated/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            var profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.72f);
            bloom.intensity.Override(outdoor ? 1.1f : 0.8f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1f, 0.82f, 0.62f, 1f));

            // Zieleń lasu w stronę morskiego błękitu (jak kadry komiksu), ciepłe światła zostają ciepłe
            ChannelMixer mixer = profile.Add<ChannelMixer>(true);
            mixer.greenOutGreenIn.Override(outdoor ? 88f : 95f);
            mixer.greenOutBlueIn.Override(outdoor ? 10f : 3f);
            mixer.blueOutGreenIn.Override(outdoor ? 14f : 4f);

            ColorAdjustments color = profile.Add<ColorAdjustments>(true);
            color.contrast.Override(outdoor ? 14f : 15f);
            color.saturation.Override(outdoor ? -6f : -5f);
            color.postExposure.Override(outdoor ? 0.6f : 0.05f);

            SplitToning split = profile.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.3f, 0.48f, 0.58f, 1f));
            split.highlights.Override(new Color(1f, 0.78f, 0.55f, 1f));
            split.balance.Override(-15f);

            Vignette vignette = profile.Add<Vignette>(true);
            vignette.color.Override(new Color(0.01f, 0.015f, 0.04f, 1f));
            vignette.intensity.Override(outdoor ? 0.3f : 0.32f);
            vignette.smoothness.Override(0.5f);

            FilmGrain grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Thin2);
            grain.intensity.Override(0.22f);
            grain.response.Override(0.7f);

            foreach (UnityEngine.Rendering.VolumeComponent component in profile.components)
            {
                component.name = component.GetType().Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static GameObject GameManagers(float rainVolume, bool muffled)
        {
            GameObject managers = new GameObject("GameManagers");
            PrototypeUiBuilder.Bool(managers.AddComponent<GameSession>(), "alwaysReset", false);
            managers.AddComponent<Sfx>();
            managers.AddComponent<CombatManager>();

            GameObject rain = new GameObject("DzwiekDeszczu");
            rain.transform.SetParent(managers.transform, false);
            AudioSource source = rain.AddComponent<AudioSource>();
            source.playOnAwake = false;
            RainAmbience ambience = rain.AddComponent<RainAmbience>();
            PrototypeUiBuilder.Flt(ambience, "volume", rainVolume);
            PrototypeUiBuilder.Bool(ambience, "muffled", muffled);
            return managers;
        }

        private static void GlobalLight(Color color, float intensity)
        {
            var go = new GameObject("Swiatlo globalne");
            Light2D light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = color;
            light.intensity = intensity;
            ApplyToAllLayers(light);
        }

        private static Light2D PointLight(Transform parent, Vector3 position, Color color, float intensity, float radius, float flicker, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            Light2D light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity * _pointScale;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * 0.12f;
            light.falloffIntensity = 0.65f;
            ApplyToAllLayers(light);
            if (flicker > 0f) PrototypeUiBuilder.Flt(go.AddComponent<LightFlicker>(), "amount", flicker);
            return light;
        }

        private static void ApplyToAllLayers(Light2D light)
        {
            var so = new SerializedObject(light);
            SerializedProperty layers = so.FindProperty("m_ApplyToSortingLayers");
            if (layers == null) return;
            SortingLayer[] all = SortingLayer.layers;
            layers.arraySize = all.Length;
            for (int i = 0; i < all.Length; i++) layers.GetArrayElementAtIndex(i).intValue = all[i].id;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// Deszcz: cząsteczki rozciągnięte w smugi, przyczepione do kamery (symulacja w świecie), plus pluski na ziemi.
        private static void BuildRain(Camera cam, VillageArt va)
        {
            GameObject rain = new GameObject("Deszcz");
            rain.transform.SetParent(cam.transform, false);
            rain.transform.localPosition = new Vector3(1.5f, 10f, 10f);
            ParticleSystem ps = rain.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.3f, 1.7f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.06f);
            main.startColor = new Color(0.72f, 0.8f, 0.95f, 0.5f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 6000;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 1700f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(46f, 0.5f, 0.5f);
            ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-2.8f, -2.2f);
            velocity.y = new ParticleSystem.MinMaxCurve(-15f, -13f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var renderer = rain.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.05f;
            renderer.lengthScale = 2f;
            renderer.sharedMaterial = va.Rain;
            renderer.sortingOrder = 30000;

            GameObject splashes = new GameObject("Pluski");
            splashes.transform.SetParent(cam.transform, false);
            splashes.transform.localPosition = new Vector3(0f, 0f, 10f);
            ParticleSystem sp = splashes.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule sm = sp.main;
            sm.loop = true;
            sm.prewarm = true;
            sm.startLifetime = 0.35f;
            sm.startSpeed = 0f;
            sm.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.3f);
            sm.startColor = new Color(0.75f, 0.82f, 0.95f, 0.45f);
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.maxParticles = 600;
            ParticleSystem.EmissionModule se = sp.emission;
            se.rateOverTime = 260f;
            ParticleSystem.ShapeModule ss = sp.shape;
            ss.shapeType = ParticleSystemShapeType.Box;
            ss.scale = new Vector3(34f, 20f, 0.5f);
            ParticleSystem.SizeOverLifetimeModule size = sp.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 1.3f));
            ParticleSystem.ColorOverLifetimeModule color = sp.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            var splashRenderer = splashes.GetComponent<ParticleSystemRenderer>();
            splashRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            Material splashMat = SplashMaterial(va);
            splashRenderer.sharedMaterial = splashMat;
            splashRenderer.sortingOrder = -8900;
        }

        // =================================================================== grafiki wioski

        private static VillageArt LoadVillageArt()
        {
            var va = new VillageArt
            {
                Tavern = VillageSprite("karczma", 0.22f),
                LitHouse = VillageSprite("dom_jasny", 0.3f),
                DarkHouse = VillageSprite("dom_ciemny", 0.27f),
                Lamp = VillageSprite("latarnia", 0.07f),
                Cart = VillageSprite("woz", 0.25f),
                Haystack = VillageSprite("stog", 0.24f),
                Signpost = VillageSprite("drogowskaz", 0.12f),
                Camp = VillageSprite("obozowisko", 0.4f),
                Firewood = VillageSprite("drewno", 0.3f),
                Bench = VillageSprite("lawka", 0.3f),
                Shrine = VillageSprite("kapliczka", 0.22f),
                FenceX = GeneratedArt.Ensure("plot_x", () => ProceduralSprites.Fence(true, 3), new Vector2(0.5f, 16f / 60f)),
                FenceY = GeneratedArt.Ensure("plot_y", () => ProceduralSprites.Fence(false, 4), new Vector2(0.5f, 16f / 60f)),
                DoorFrame = GeneratedArt.Ensure("karczma_drzwi", () => ProceduralSprites.DoorFrame(72), new Vector2(0.5f, 16f / 104f)),
                Wisp = GeneratedArt.Ensure("bledny_ognik", () => ProceduralSprites.Orb(new Color(0.55f, 1f, 0.6f, 1f)), new Vector2(0.5f, 0.5f)),
                Splash = GeneratedArt.Ensure("plusk", ProceduralSprites.RainSplash, new Vector2(0.5f, 0.5f)),
                BurnedOak = GeneratedArt.Imported("Assets/Generated/Las/dab_spalony.png", new Vector2(0.5f, 0.3f)),
                ClawLog = GeneratedArt.Imported("Assets/Generated/Las/kloda.png", new Vector2(0.5f, 0.3f)),
                Fur = GeneratedArt.Imported("Assets/Generated/Las/siersc.png", new Vector2(0.5f, 0.4f)),
                PawL = GeneratedArt.Ensure("slad_lapy_l", () => ProceduralSprites.Footprint(true, true, 180f), new Vector2(0.5f, 0.5f)),
                PawR = GeneratedArt.Ensure("slad_lapy_p", () => ProceduralSprites.Footprint(true, false, 180f), new Vector2(0.5f, 0.5f)),
                FootL = GeneratedArt.Ensure("slad_stopy_l", () => ProceduralSprites.Footprint(false, true, 180f), new Vector2(0.5f, 0.5f)),
                FootR = GeneratedArt.Ensure("slad_stopy_p", () => ProceduralSprites.Footprint(false, false, 180f), new Vector2(0.5f, 0.5f)),
                Cobble = new[]
                {
                    GeneratedArt.EnsureTile("bruk_1", () => ProceduralSprites.Cobble(21)),
                    GeneratedArt.EnsureTile("bruk_2", () => ProceduralSprites.Cobble(22)),
                    GeneratedArt.EnsureTile("bruk_3", () => ProceduralSprites.Cobble(23))
                },
                Puddles = new[]
                {
                    GeneratedArt.EnsureTile("kaluza_1", () => ProceduralSprites.Puddle(31)),
                    GeneratedArt.EnsureTile("kaluza_2", () => ProceduralSprites.Puddle(32)),
                    GeneratedArt.EnsureTile("kaluza_3", () => ProceduralSprites.Puddle(33))
                },
                Water = LoadTiles(Enumerable.Range(1, 4).Select(i => $"{M64}water/open/shallow/shallow_{i}.asset")),
                Shore = AssetDatabase.LoadAssetAtPath<TileBase>($"{M64}water/grass shore.asset"),
                DirtPath = AssetDatabase.LoadAssetAtPath<TileBase>($"{M64}ground/dirt on grass path.asset")
            };
            va.Rain = RainMaterial("deszcz", GeneratedArt.Ensure("kropla", ProceduralSprites.RainStreak, new Vector2(0.5f, 0.5f)));

            if (va.Water.Length == 0) Debug.LogError("Brak kafelków wody z paczki Mythryl.");
            if (va.Shore == null) Debug.LogWarning("Brak kafelka brzegu (grass shore).");
            if (va.DirtPath == null) Debug.LogWarning("Brak kafelka ścieżki (dirt on grass path).");
            return va;
        }

        private static Sprite VillageSprite(string name, float pivotY)
        {
            return GeneratedArt.Imported($"{VillageArtFolder}{name}.png", new Vector2(0.5f, pivotY));
        }

        private static Material SplashMaterial(VillageArt va) => RainMaterial("plusk", va.Splash);

        /// Materiał cząsteczek bez oświetlenia (deszcz widać także w ciemności).
        private static Material RainMaterial(string name, Sprite sprite)
        {
            string path = $"Assets/Generated/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.mainTexture = sprite != null ? sprite.texture : null;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
