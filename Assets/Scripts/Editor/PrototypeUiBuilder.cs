using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using RPG.Combat;
using RPG.Dialogue;
using RPG.Gameplay;
using RPG.Prototype;
using RPG.Rules;
using RPG.UI;

namespace RPG.EditorTools
{
    /// Buduje w scenie cały interfejs w stylu BG3 (zapisany w pliku sceny, grafiki jako PNG w Assets/Generated/UI):
    /// HUD (portrety drużyny, hotbar, przyciski, minimapa, dziennik), walka (kolejka tur, rzut k20, wynik),
    /// dialog, okno rzutu, ekwipunek, łup, dziennik zadań, pauza, efekty i podpowiedzi.
    public static partial class PrototypeUiBuilder
    {
        private static readonly Color PanelTint = Color.white;
        private static readonly Color ButtonColor = new Color(0.36f, 0.29f, 0.2f, 1f);
        private static readonly Color RoundColor = new Color(0.1f, 0.09f, 0.075f, 1f);
        private static readonly Color DarkFill = new Color(0.05f, 0.045f, 0.04f, 1f);
        private static readonly Color BarBack = new Color(0f, 0f, 0f, 0.9f);

        private static Font UiFont => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        /// Grafiki interfejsu zapisane jako PNG.
        private class Sprites
        {
            public Sprite Panel;
            public Sprite Slot;
            public Sprite Frame;
            public Sprite Circle;
            public Sprite RingGold;
            public Sprite RingTeal;
            public Sprite Gradient;
            public Sprite Ornament;
            public Sprite Shield;
            public Sprite Triangle;
            public Sprite Minimap;
            public readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();

            public Sprite Icon(string key)
            {
                if (!Icons.TryGetValue(key, out Sprite sprite) || sprite == null)
                {
                    sprite = GeneratedArt.Ui("ikona_" + key, UiArt.PaintIcon(key), Vector4.zero);
                    Icons[key] = sprite;
                }
                return sprite;
            }
        }

        private static Sprites _s;

        // =================================================================== wejście

        public const string PrototypeHint =
            "Drużyna zaczyna w karczmie Pod Złotym Kuflem. Karczmarz Bartosz (za ladą) sprzedaje piwo i daje zlecenie na niedźwiedzia. " +
            "Na targu przed karczmą handlują kowal Bogumił, alchemiczka Wiesława i kupiec Tobiasz: rozmowa, potem [HANDEL]. Ceny zależą od Handlu postaci. " +
            "Ścieżka od targu na północ prowadzi przez las do legowiska niedźwiedzia.";

        private static string _minimapName = "minimapa";
        private static string _sceneHint = PrototypeHint;

        /// Cały interfejs gry. Każda scena ma własną minimapę (osobny PNG) i własną podpowiedź w oknie pomocy.
        public static void Build(Color[,] mapColors, string minimapName = "minimapa", string sceneHint = PrototypeHint)
        {
            _minimapName = minimapName;
            _sceneHint = sceneHint;
            _s = CreateSprites(mapColors);
            Transform ui = new GameObject("UI").transform;

            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.transform.SetParent(ui, false);
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();

            BuildHud(ui, mapColors.GetLength(0), out Button bag, out Button journal, out Button menu);
            BuildCombat(ui);
            BuildOrbPanel(ui);
            BuildDialogue(ui);
            BuildInventory(ui, bag);
            BuildLoot(ui);
            BuildShop(ui);
            BuildJournal(ui, journal);
            BuildDice(ui);
            BuildPause(ui, menu);
            BuildFx(ui);
        }

        private static Sprites CreateSprites(Color[,] mapColors)
        {
            var triangle = new UiArt.Canvas(32, 20);
            triangle.Poly(new[] { new Vector2(16f, 19f), new Vector2(31f, 1f), new Vector2(1f, 1f) }, Color.white);

            return new Sprites
            {
                Panel = GeneratedArt.Ui("panel", UiArt.Panel(), new Vector4(14, 14, 14, 14)),
                Slot = GeneratedArt.Ui("slot", UiArt.Slot(), new Vector4(6, 6, 6, 6)),
                Frame = GeneratedArt.Ui("ramka", UiArt.CardFrame(), new Vector4(6, 6, 6, 6)),
                Circle = GeneratedArt.Ui("kolo", UiArt.Circle(128), Vector4.zero),
                RingGold = GeneratedArt.Ui("pierscien_zloty", UiArt.Ring(256, 10f, false), Vector4.zero),
                RingTeal = GeneratedArt.Ui("pierscien_turkus", UiArt.Ring(256, 10f, true), Vector4.zero),
                Gradient = GeneratedArt.Ui("gradient", UiArt.Gradient(), Vector4.zero),
                Ornament = GeneratedArt.Ui("ozdobnik", UiArt.Ornament(), Vector4.zero),
                Shield = GeneratedArt.Ui("tarcza_kp", UiArt.ShieldBadge(), Vector4.zero),
                Triangle = GeneratedArt.Ui("trojkat", triangle, Vector4.zero),
                Minimap = mapColors == null ? null : GeneratedArt.Ui(_minimapName, UiArt.Minimap(mapColors, 4), Vector4.zero, FilterMode.Point)
            };
        }

        // =================================================================== HUD

        private static void BuildHud(Transform ui, int mapCells, out Button bag, out Button journal, out Button menu)
        {
            GameObject canvas = MakeCanvas("HudCanvas", ui, 3);
            canvas.AddComponent<CanvasGroup>();
            canvas.AddComponent<HudFader>();

            BuildPartyPanel(canvas.transform);
            BuildHotbar(canvas.transform);
            BuildCorner(canvas.transform, out bag, out journal, out Button map, out menu);
            BuildGameLog(canvas.transform);
            BuildMinimap(canvas.transform, mapCells, map);
        }

        private static void BuildPartyPanel(Transform parent)
        {
            RectTransform column = Rect("PortretyDruzyny", parent);
            Place(column, new Vector2(0f, 1f), new Vector2(124f, 640f), new Vector2(18f, -18f));
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            PortraitCard card = MakePortraitCard(column);
            PartyPanel panel = column.gameObject.AddComponent<PartyPanel>();
            Ref(panel, "column", column);
            Ref(panel, "cardTemplate", card);
        }

        private static PortraitCard MakePortraitCard(Transform parent)
        {
            Image root = Img("SzablonPortretu", parent, DarkFill, new Vector2(112f, 138f), Vector2.zero, new Vector2(0.5f, 0.5f));
            root.raycastTarget = true;
            Le(root.gameObject, 112f, 138f);

            RectTransform mask = Rect("Maska", root.transform);
            Stretch(mask, 4f, 24f, 4f, 4f);
            mask.gameObject.AddComponent<RectMask2D>();
            Image bg = Img("Tlo", mask, new Color(0.13f, 0.16f, 0.24f, 1f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(bg.rectTransform, 0f, 0f, 0f, 0f);
            Image picture = Img("Portret", mask, Color.white, new Vector2(100f, 100f), Vector2.zero, new Vector2(0.5f, 0.5f));
            LivePortrait live = picture.gameObject.AddComponent<LivePortrait>();

            Image frame = Img("Ramka", root.transform, UiColors.GoldDim, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(frame, _s.Frame);
            Stretch(frame.rectTransform, 0f, 0f, 0f, 0f);

            Image barBack = Img("PasekHP", root.transform, BarBack, new Vector2(104f, 16f), new Vector2(0f, 5f), new Vector2(0.5f, 0f));
            Image fill = Img("Wypelnienie", barBack.transform, UiColors.HpParty, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(fill.rectTransform, 1f, 1f, 1f, 1f);
            Text hp = Txt("HP", barBack.transform, "0/0", 13, TextAnchor.MiddleCenter, UiColors.Text, true);
            Stretch(hp.rectTransform, 0f, 0f, 0f, 0f);
            Shadow(hp);

            Image levelBack = Img("Poziom", root.transform, new Color(0.08f, 0.07f, 0.06f, 1f), new Vector2(26f, 26f), new Vector2(5f, -5f), new Vector2(0f, 1f));
            levelBack.sprite = _s.Circle;
            Text level = Txt("Liczba", levelBack.transform, "1", 14, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Stretch(level.rectTransform, 0f, 0f, 0f, 0f);

            Text conditions = Txt("Stany", root.transform, "", 12, TextAnchor.UpperRight, new Color(1f, 0.62f, 0.4f, 1f), true);
            Place(conditions.rectTransform, new Vector2(1f, 1f), new Vector2(90f, 40f), new Vector2(-6f, -28f));
            Shadow(conditions);

            Image marker = Img("ZnacznikTury", root.transform, Color.white, new Vector2(22f, 14f), Vector2.zero, new Vector2(1f, 0.5f));
            marker.sprite = _s.Triangle;
            marker.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            marker.rectTransform.anchoredPosition = new Vector2(14f, 0f);
            marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Wykrzyknik awansu (prawy górny róg portretu, wystaje poza kartę)
            Image badge = Img("Awans", root.transform, UiColors.Gold, new Vector2(30f, 30f), Vector2.zero, new Vector2(1f, 1f));
            badge.sprite = _s.Circle;
            badge.raycastTarget = true;
            CenterAt(badge.rectTransform, new Vector2(1f, 1f), new Vector2(4f, -4f));
            AddOutline(badge, new Color(0f, 0f, 0f, 0.9f), 1.5f);
            Text mark = Txt("Znak", badge.transform, "!", 22, TextAnchor.MiddleCenter, new Color(0.15f, 0.08f, 0.02f, 1f), true);
            Stretch(mark.rectTransform, 0f, 0f, 0f, 1f);
            Button levelUp = badge.gameObject.AddComponent<Button>();
            levelUp.targetGraphic = badge;
            Tint(levelUp);
            HoverTooltip badgeTip = badge.gameObject.AddComponent<HoverTooltip>();
            Str(badgeTip, "title", "Awans!");
            Str(badgeTip, "body", "Są punkty do rozdania. Kliknij, aby otworzyć kartę postaci i dodać cechę, a potem umiejętności.");

            PortraitCard card = root.gameObject.AddComponent<PortraitCard>();
            Ref(card, "levelUpButton", levelUp);
            Ref(card, "portrait", live);
            Ref(card, "frame", frame);
            Ref(card, "hpFill", fill);
            Ref(card, "hpText", hp);
            Ref(card, "levelText", level);
            Ref(card, "conditionText", conditions);
            Ref(card, "turnMarker", marker.gameObject);
            return card;
        }

        private static void BuildHotbar(Transform parent)
        {
            RectTransform root = Rect("Hotbar", parent);
            Place(root, new Vector2(0.5f, 0f), new Vector2(1200f, 210f), new Vector2(0f, 6f));

            // Płyta z sekcjami i zakładkami
            Image plate = Img("Plyta", root, PanelTint, new Vector2(720f, 158f), new Vector2(80f, 0f), new Vector2(0.5f, 0f));
            Sliced(plate, _s.Panel);
            plate.raycastTarget = true;

            RectTransform sections = Rect("Sekcje", plate.transform);
            Stretch(sections, 14f, 34f, 14f, 10f);
            var row = sections.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 8f;
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            RectTransform sectionTemplate = Rect("SzablonSekcji", sections);
            var grid = sectionTemplate.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(54f, 54f);
            grid.spacing = new Vector2(4f, 4f);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Vertical;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            grid.constraintCount = 2;
            LayoutElement sectionLayout = Le(sectionTemplate.gameObject, 54f, 112f);
            sectionLayout.minWidth = 54f;
            sectionLayout.minHeight = 112f;

            Image divider = Img("SzablonKreski", sections, new Color(0.72f, 0.16f, 0.12f, 0.9f), new Vector2(2f, 104f), Vector2.zero, new Vector2(0.5f, 0.5f));
            LayoutElement dividerLayout = Le(divider.gameObject, 2f, 104f);
            dividerLayout.minWidth = 2f;
            dividerLayout.minHeight = 104f;

            HotbarSlot slot = MakeHotbarSlot(sections);

            // Zakładki pod hotbarem
            RectTransform tabs = Rect("Zakladki", plate.transform);
            tabs.anchorMin = new Vector2(0f, 0f);
            tabs.anchorMax = new Vector2(1f, 0f);
            tabs.pivot = new Vector2(0.5f, 0f);
            tabs.sizeDelta = new Vector2(-40f, 26f);
            tabs.anchoredPosition = new Vector2(0f, 6f);
            var tabRow = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabRow.childControlWidth = true;
            tabRow.childControlHeight = true;
            tabRow.childForceExpandWidth = true;
            tabRow.childForceExpandHeight = true;

            string[] tabNames = { "Wspólne", "Klasa", "Przedmioty", "Pasywne", "Własne" };
            var tabButtons = new Button[tabNames.Length];
            var tabLabels = new Text[tabNames.Length];
            for (int i = 0; i < tabNames.Length; i++)
            {
                Image back = Img("Zakladka" + i, tabs, new Color(1f, 1f, 1f, 0f), new Vector2(100f, 26f), Vector2.zero, new Vector2(0.5f, 0.5f));
                back.raycastTarget = true;
                tabButtons[i] = back.gameObject.AddComponent<Button>();
                tabButtons[i].targetGraphic = back;
                tabLabels[i] = Txt("Etykieta", back.transform, tabNames[i], 15, TextAnchor.MiddleCenter, UiColors.TextDim, true);
                Stretch(tabLabels[i].rectTransform, 0f, 0f, 0f, 0f);
            }

            // Zasoby nad płytą: 3 akcje i mana
            var pips = new Image[CombatManager.ActionsPerTurn];
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i] = Img("Akcja" + (i + 1), root, UiColors.Action, new Vector2(20f, 20f), new Vector2(-250f + i * 28f, 166f), new Vector2(0.5f, 0f));
                pips[i].sprite = _s.Circle;
                AddOutline(pips[i], new Color(0f, 0f, 0f, 0.8f), 1.5f);
            }
            Text mana = Txt("Mana", root, "", 16, TextAnchor.MiddleLeft, UiColors.Mana, true);
            Place(mana.rectTransform, new Vector2(0.5f, 0f), new Vector2(200f, 22f), new Vector2(-110f, 165f));
            Shadow(mana);

            // Okrągły portret z HP
            Image circle = Img("PortretKolo", root, new Color(0.1f, 0.12f, 0.18f, 1f), new Vector2(136f, 136f), new Vector2(-505f, 34f), new Vector2(0.5f, 0f));
            circle.sprite = _s.Circle;
            circle.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Image picture = Img("Portret", circle.transform, Color.white, new Vector2(100f, 100f), Vector2.zero, new Vector2(0.5f, 0.5f));
            LivePortrait live = picture.gameObject.AddComponent<LivePortrait>();
            Image ring = Img("Obwodka", root, Color.white, new Vector2(154f, 154f), new Vector2(-505f, 25f), new Vector2(0.5f, 0f));
            ring.sprite = _s.RingGold;

            Text name = Txt("Imie", root, "", 18, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(220f, 24f), new Vector2(-505f, 180f));
            Shadow(name);

            Image hpBack = Img("PasekHP", root, BarBack, new Vector2(124f, 18f), new Vector2(-505f, 6f), new Vector2(0.5f, 0f));
            Image hpFill = Img("Wypelnienie", hpBack.transform, UiColors.HpParty, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(hpFill.rectTransform, 1f, 1f, 1f, 1f);
            Text hp = Txt("HP", hpBack.transform, "", 14, TextAnchor.MiddleCenter, UiColors.Text, true);
            Stretch(hp.rectTransform, 0f, 0f, 0f, 0f);
            Shadow(hp);

            // Broń wręcz i dystansowa
            ItemSlotView melee = MakeItemSlot("BronWrecz", root, 56f);
            Place((RectTransform)melee.transform, new Vector2(0.5f, 0f), new Vector2(56f, 56f), new Vector2(-388f, 100f));
            ItemSlotView ranged = MakeItemSlot("BronDystansowa", root, 56f);
            Place((RectTransform)ranged.transform, new Vector2(0.5f, 0f), new Vector2(56f, 56f), new Vector2(-388f, 30f));
            Text meleeText = Txt("BronWreczOpis", root, "", 14, TextAnchor.MiddleLeft, UiColors.Text, true);
            Place(meleeText.rectTransform, new Vector2(0.5f, 0f), new Vector2(72f, 30f), new Vector2(-316f, 113f));
            Shadow(meleeText);
            Text rangedText = Txt("BronDystansowaOpis", root, "", 14, TextAnchor.MiddleLeft, UiColors.Text, true);
            Place(rangedText.rectTransform, new Vector2(0.5f, 0f), new Vector2(72f, 30f), new Vector2(-316f, 43f));
            Shadow(rangedText);

            Hotbar hotbar = root.gameObject.AddComponent<Hotbar>();
            Ref(hotbar, "portrait", live);
            Ref(hotbar, "nameText", name);
            Ref(hotbar, "hpText", hp);
            Ref(hotbar, "hpFill", hpFill);
            Ref(hotbar, "meleeSlot", melee);
            Ref(hotbar, "rangedSlot", ranged);
            Ref(hotbar, "meleeText", meleeText);
            Ref(hotbar, "rangedText", rangedText);
            RefArray(hotbar, "actionPips", pips.Cast<Object>().ToArray());
            Ref(hotbar, "manaText", mana);
            Ref(hotbar, "sectionsRoot", sections);
            Ref(hotbar, "sectionTemplate", sectionTemplate);
            Ref(hotbar, "dividerTemplate", divider);
            Ref(hotbar, "slotTemplate", slot);
            RefArray(hotbar, "tabButtons", tabButtons.Cast<Object>().ToArray());
            RefArray(hotbar, "tabLabels", tabLabels.Cast<Object>().ToArray());
            Flt(hotbar, "slotSize", 54f);
            Flt(hotbar, "slotSpacing", 4f);
        }

        private static HotbarSlot MakeHotbarSlot(Transform parent)
        {
            Image root = Img("SzablonSlotu", parent, Color.white, new Vector2(54f, 54f), Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(root, _s.Slot);
            root.raycastTarget = true;

            Image icon = Img("Ikona", root.transform, Color.white, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(icon.rectTransform, 5f, 5f, 5f, 5f);
            icon.preserveAspect = true;
            Image disabled = Img("Niedostepny", root.transform, new Color(0f, 0f, 0f, 0.82f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(disabled.rectTransform, 1f, 1f, 1f, 1f);
            Image selected = Img("Wybrany", root.transform, UiColors.Gold, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(selected, _s.Frame);
            Stretch(selected.rectTransform, 0f, 0f, 0f, 0f);
            Image hover = Img("Najechany", root.transform, new Color(1f, 1f, 1f, 0.55f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(hover, _s.Frame);
            Stretch(hover.rectTransform, 0f, 0f, 0f, 0f);

            Text key = Txt("Klawisz", root.transform, "", 11, TextAnchor.UpperLeft, UiColors.TextDim, false);
            Stretch(key.rectTransform, 4f, 2f, 2f, 2f);
            Shadow(key);
            Text count = Txt("Liczba", root.transform, "", 13, TextAnchor.LowerRight, UiColors.Text, true);
            Stretch(count.rectTransform, 2f, 1f, 4f, 1f);
            Shadow(count);

            HotbarSlot slot = root.gameObject.AddComponent<HotbarSlot>();
            Ref(slot, "icon", icon);
            Ref(slot, "keyText", key);
            Ref(slot, "countText", count);
            Ref(slot, "disabledOverlay", disabled);
            Ref(slot, "selectedFrame", selected);
            Ref(slot, "hoverFrame", hover);
            return slot;
        }

        private static ItemSlotView MakeItemSlot(string name, Transform parent, float size)
        {
            Image root = Img(name, parent, Color.white, new Vector2(size, size), Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(root, _s.Slot);
            root.raycastTarget = true;

            float inset = Mathf.Round(size * 0.1f);
            Image icon = Img("Ikona", root.transform, Color.white, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(icon.rectTransform, inset, inset, inset, inset);
            icon.preserveAspect = true;
            Image rarity = Img("Rzadkosc", root.transform, UiColors.Rarity(0), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(rarity, _s.Frame);
            Stretch(rarity.rectTransform, 0f, 0f, 0f, 0f);
            Image hover = Img("Najechany", root.transform, new Color(1f, 1f, 1f, 0.5f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(hover, _s.Frame);
            Stretch(hover.rectTransform, 0f, 0f, 0f, 0f);
            Text count = Txt("Liczba", root.transform, "", 13, TextAnchor.LowerRight, UiColors.Text, true);
            Stretch(count.rectTransform, 2f, 1f, 4f, 1f);
            Shadow(count);

            ItemSlotView view = root.gameObject.AddComponent<ItemSlotView>();
            Ref(view, "background", root);
            Ref(view, "icon", icon);
            Ref(view, "rarityFrame", rarity);
            Ref(view, "hoverFrame", hover);
            Ref(view, "countText", count);
            return view;
        }

        /// Prawy dolny róg: okrągły przycisk (odpoczynek / koniec tury), złoto, kolumna okrągłych przycisków okien.
        private static void BuildCorner(Transform parent, out Button bag, out Button journal, out Button map, out Button menu)
        {
            RectTransform root = Rect("PrawyDol", parent);
            Stretch(root, 0f, 0f, 0f, 0f);

            Image corner = Img("PrzyciskNaroznik", root, RoundColor, new Vector2(112f, 112f), new Vector2(-34f, 40f), new Vector2(1f, 0f));
            corner.sprite = _s.Circle;
            Image icon = Img("Ikona", corner.transform, Color.white, new Vector2(64f, 64f), Vector2.zero, new Vector2(0.5f, 0.5f));
            icon.sprite = _s.Icon("campfire");
            icon.preserveAspect = true;
            Image ring = Img("Obwodka", corner.transform, Color.white, new Vector2(132f, 132f), Vector2.zero, new Vector2(0.5f, 0.5f));
            ring.sprite = _s.RingGold;
            ring.raycastTarget = true;
            Button cornerButton = corner.gameObject.AddComponent<Button>();
            cornerButton.targetGraphic = ring;
            Tint(cornerButton);
            Text label = Txt("Etykieta", corner.transform, "Odpoczynek", 16, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(180f, 22f), new Vector2(0f, -30f));
            Shadow(label);

            Image coin = Img("Moneta", root, Color.white, new Vector2(24f, 24f), new Vector2(-262f, 16f), new Vector2(1f, 0f));
            coin.sprite = _s.Icon("coin");
            Text gold = Txt("Zloto", root, "0", 20, TextAnchor.MiddleLeft, UiColors.Gold, true);
            Place(gold.rectTransform, new Vector2(1f, 0f), new Vector2(76f, 26f), new Vector2(-184f, 15f));
            Shadow(gold);

            bag = RoundButton("PrzyciskEkwipunek", root, "bag", new Vector2(1f, 0f), 56f, new Vector2(-62f, 186f), "Ekwipunek (I)", "Postać, sprzęt i plecak.");
            journal = RoundButton("PrzyciskDziennik", root, "book", new Vector2(1f, 0f), 56f, new Vector2(-62f, 252f), "Dziennik (J)", "Zadania drużyny.");
            map = RoundButton("PrzyciskMapa", root, "map", new Vector2(1f, 0f), 56f, new Vector2(-62f, 318f), "Mapa", "Powiększa minimapę.");
            menu = RoundButton("PrzyciskMenu", root, "menu", new Vector2(1f, 0f), 56f, new Vector2(-62f, 384f), "Menu (Esc)", "Pauza, sterowanie, restart.");

            HudBar hud = root.gameObject.AddComponent<HudBar>();
            Ref(hud, "cornerButton", cornerButton);
            Ref(hud, "cornerIcon", icon);
            Ref(hud, "cornerRing", ring);
            Ref(hud, "cornerLabel", label);
            Ref(hud, "restIcon", _s.Icon("campfire"));
            Ref(hud, "endTurnIcon", _s.Icon("hourglass"));
            Ref(hud, "goldRing", _s.RingGold);
            Ref(hud, "tealRing", _s.RingTeal);
            Ref(hud, "goldText", gold);
        }

        private static void BuildGameLog(Transform parent)
        {
            Image back = Img("Dziennik", parent, new Color(1f, 1f, 1f, 0.8f), new Vector2(430f, 230f), new Vector2(-132f, 196f), new Vector2(1f, 0f));
            back.sprite = _s.Gradient;
            var group = back.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            Text text = Txt("Tekst", back.transform, "", 15, TextAnchor.LowerLeft, UiColors.Text, false);
            Stretch(text.rectTransform, 12f, 8f, 12f, 8f);
            text.verticalOverflow = VerticalWrapMode.Truncate;
            Shadow(text);

            GameLog log = back.gameObject.AddComponent<GameLog>();
            Ref(log, "logText", text);
            Ref(log, "group", group);
            Int(log, "maxLines", 9);
        }

        private static void BuildMinimap(Transform parent, int mapCells, Button mapButton)
        {
            RectTransform frame = Rect("Minimapa", parent);
            Place(frame, new Vector2(1f, 1f), new Vector2(276f, 330f), new Vector2(-22f, -18f));

            Image circle = Img("Kolo", frame, new Color(0.08f, 0.1f, 0.07f, 1f), new Vector2(250f, 250f), new Vector2(0f, -12f), new Vector2(0.5f, 1f));
            circle.sprite = _s.Circle;
            circle.raycastTarget = true;
            circle.gameObject.AddComponent<Mask>().showMaskGraphic = true;

            RectTransform squash = Rect("Splaszczenie", circle.transform);
            squash.anchorMin = squash.anchorMax = squash.pivot = new Vector2(0.5f, 0.5f);
            squash.sizeDelta = Vector2.zero;
            squash.anchoredPosition = Vector2.zero;

            float mapSide = mapCells * 10f;
            Image map = Img("Mapa", squash, Color.white, new Vector2(mapSide, mapSide), Vector2.zero, new Vector2(0.5f, 0.5f));
            map.sprite = _s.Minimap;
            map.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            RectTransform dots = Rect("Kropki", circle.transform);
            Stretch(dots, 0f, 0f, 0f, 0f);
            Image dot = Img("SzablonKropki", dots, Color.white, new Vector2(10f, 10f), Vector2.zero, new Vector2(0.5f, 0.5f));
            dot.sprite = _s.Circle;
            AddOutline(dot, new Color(0f, 0f, 0f, 0.8f), 1f);

            Image tint = Img("Walka", circle.transform, new Color(0.75f, 0.08f, 0.06f, 0f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(tint.rectTransform, 0f, 0f, 0f, 0f);

            Image ring = Img("Obwodka", frame, Color.white, new Vector2(272f, 272f), new Vector2(0f, -1f), new Vector2(0.5f, 1f));
            ring.sprite = _s.RingGold;

            Text location = Txt("Miejsce", frame, "", 18, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Place(location.rectTransform, new Vector2(0.5f, 1f), new Vector2(270f, 24f), new Vector2(0f, -276f));
            Shadow(location);
            Text coords = Txt("Wspolrzedne", frame, "", 14, TextAnchor.MiddleCenter, UiColors.TextDim, false);
            Place(coords.rectTransform, new Vector2(0.5f, 1f), new Vector2(270f, 20f), new Vector2(0f, -300f));
            Shadow(coords);

            // Przyciski na obwódce: zoom +/- (lewy dół) i menu mapy (prawy dół). Środek koła: (0, -137).
            Button zoomIn = SmallRound("Przybliz", frame, "+", new Vector2(-112f, -210f));
            Button zoomOut = SmallRound("Oddal", frame, "-", new Vector2(-86f, -240f));
            Button expand = RoundButton("MenuMapy", frame, "menu", new Vector2(0.5f, 1f), 34f, Vector2.zero, "Mapa", "Powiększa minimapę.");
            CenterAt((RectTransform)expand.transform, new Vector2(0.5f, 1f), new Vector2(112f, -210f));

            Minimap minimap = frame.gameObject.AddComponent<Minimap>();
            Ref(minimap, "frameRoot", frame);
            Ref(minimap, "squash", squash);
            Ref(minimap, "mapImage", map.rectTransform);
            Ref(minimap, "dotLayer", dots);
            Ref(minimap, "dotTemplate", dot);
            Ref(minimap, "combatTint", tint);
            Ref(minimap, "locationText", location);
            Ref(minimap, "coordsText", coords);
            Ref(minimap, "zoomInButton", zoomIn);
            Ref(minimap, "zoomOutButton", zoomOut);
            RefArray(minimap, "expandButtons", new Object[] { expand, mapButton });
            Int(minimap, "mapCells", mapCells);
            Flt(minimap, "cellSize", 10f);
        }

        // =================================================================== walka

        private static void BuildCombat(Transform ui)
        {
            GameObject canvas = MakeCanvas("CombatCanvas", ui, 5);
            CombatUi combat = canvas.AddComponent<CombatUi>();

            // Kolejka tur u góry, z ozdobnymi końcówkami
            RectTransform bar = Rect("PasekTur", canvas.transform);
            Place(bar, new Vector2(0.5f, 1f), new Vector2(1300f, 140f), new Vector2(0f, -10f));
            var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            Image capLeft = Img("KoncowkaLewa", bar, Color.white, new Vector2(96f, 32f), Vector2.zero, new Vector2(0.5f, 0.5f));
            capLeft.sprite = _s.Ornament;
            Le(capLeft.gameObject, 96f, 32f);
            TurnCard card = MakeTurnCard(bar);
            Image capRight = Img("KoncowkaPrawa", bar, Color.white, new Vector2(96f, 32f), Vector2.zero, new Vector2(0.5f, 0.5f));
            capRight.sprite = _s.Ornament;
            capRight.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            Le(capRight.gameObject, 96f, 32f);

            // Tryb (nad hotbarem)
            Text mode = Txt("Tryb", canvas.transform, "", 22, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Place(mode.rectTransform, new Vector2(0.5f, 0f), new Vector2(1000f, 34f), new Vector2(0f, 226f));
            Shadow(mode);

            // Rzut ataku: pionowy pasek 1-20 broni, ładowany do wyniku (obok atakującego, który jest w środku ekranu)
            Image roll = Img("RzutAtaku", canvas.transform, PanelTint, new Vector2(300f, 640f), Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(roll, _s.Panel);
            CenterAt(roll.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(340f, 20f));
            Text rollTitle = Txt("Tytul", roll.transform, "", 17, TextAnchor.UpperCenter, UiColors.Text, true);
            Place(rollTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(276f, 26f), new Vector2(0f, -14f));
            Shadow(rollTitle);
            WeaponScale rollScale = MakeWeaponScale("Skala", roll.transform, new Vector2(30f, -44f), 240f, 20f, 2f);
            Text rollDetail = Txt("Szczegoly", roll.transform, "", 15, TextAnchor.UpperCenter, UiColors.Text, false);
            Place(rollDetail.rectTransform, new Vector2(0.5f, 0f), new Vector2(276f, 84f), new Vector2(0f, 12f));
            rollDetail.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow(rollDetail);

            // Wynik walki
            Image result = Img("Wynik", canvas.transform, PanelTint, new Vector2(640f, 300f), Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(result, _s.Panel);
            result.raycastTarget = true;
            Text resultText = Txt("Tekst", result.transform, "", 34, TextAnchor.MiddleCenter, UiColors.Text, false);
            Stretch(resultText.rectTransform, 24f, 96f, 24f, 20f);
            Button finish = Btn("PrzyciskZakoncz", result.transform, "Zbierz łup", new Vector2(0.5f, 0f), new Vector2(280f, 54f), new Vector2(0f, 28f), 22);

            Ref(combat, "turnBar", bar);
            Ref(combat, "cardTemplate", card);
            Ref(combat, "modeText", mode);
            Ref(combat, "resultPanel", result.gameObject);
            Ref(combat, "resultText", resultText);
            Ref(combat, "finishButton", finish);
            Ref(combat, "rollPanel", roll.gameObject);
            Ref(combat, "rollTitle", rollTitle);
            Ref(combat, "rollScale", rollScale);
            Ref(combat, "rollDetail", rollDetail);
        }

        /// Pionowa skala broni: tytuł, premia, 20 wierszy (liczba + komórka, 1 na dole), 6 ramek przedziałów i opisów.
        /// `topLeft` = lewy górny róg względem lewego górnego rogu rodzica.
        private static WeaponScale MakeWeaponScale(string name, Transform parent, Vector2 topLeft, float width, float cellHeight, float gap)
        {
            const float numberWidth = 22f;
            const float cellWidth = 16f;
            const float headerHeight = 44f;
            const int brackets = 6;
            float frameWidth = numberWidth + 4f + cellWidth;
            float labelLeft = frameWidth + 8f;
            float bodyHeight = WeaponScale.Values * (cellHeight + gap);

            RectTransform root = Rect(name, parent);
            Place(root, new Vector2(0f, 1f), new Vector2(width, headerHeight + bodyHeight), topLeft);

            Text title = Txt("Bron", root, "", 16, TextAnchor.UpperLeft, UiColors.Gold, true);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(width, 22f), Vector2.zero);
            title.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow(title);
            Text bonus = Txt("Premia", root, "", 14, TextAnchor.UpperLeft, UiColors.TextDim, false);
            Place(bonus.rectTransform, new Vector2(0f, 1f), new Vector2(width, 20f), new Vector2(0f, -22f));

            RectTransform body = Rect("Skala", root);
            Place(body, new Vector2(0f, 0f), new Vector2(width, bodyHeight), Vector2.zero);

            var cells = new Image[WeaponScale.Values];
            var numbers = new Text[WeaponScale.Values];
            for (int v = 1; v <= WeaponScale.Values; v++)
            {
                float y = (v - 1) * (cellHeight + gap);
                Text number = Txt("Liczba" + v, body, v.ToString(), 12, TextAnchor.MiddleRight, UiColors.Text, false);
                Place(number.rectTransform, Vector2.zero, new Vector2(numberWidth, cellHeight), new Vector2(0f, y));
                numbers[v - 1] = number;
                Image cell = Img("Pole" + v, body, UiColors.GoldDim, new Vector2(cellWidth, cellHeight), new Vector2(numberWidth + 4f, y), Vector2.zero);
                cells[v - 1] = cell;
            }

            var frames = new Image[brackets];
            var labels = new Text[brackets];
            for (int i = 0; i < brackets; i++)
            {
                Image frame = Img("Przedzial" + i, body, UiColors.GoldDim, new Vector2(frameWidth + 4f, 20f), Vector2.zero, Vector2.zero);
                Sliced(frame, _s.Frame);
                frame.fillCenter = false;
                frames[i] = frame;

                Text label = Txt("Obrazenia" + i, body, "", 12, TextAnchor.MiddleLeft, UiColors.Text, false);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = Vector2.zero;
                label.rectTransform.pivot = new Vector2(0f, 0.5f);
                label.rectTransform.sizeDelta = new Vector2(width - labelLeft, 34f);
                label.rectTransform.anchoredPosition = new Vector2(labelLeft, 0f);
                label.verticalOverflow = VerticalWrapMode.Overflow;
                labels[i] = label;
            }

            WeaponScale scale = root.gameObject.AddComponent<WeaponScale>();
            Ref(scale, "titleText", title);
            Ref(scale, "bonusText", bonus);
            Ref(scale, "body", body);
            RefArray(scale, "cells", cells.Cast<Object>().ToArray());
            RefArray(scale, "numbers", numbers.Cast<Object>().ToArray());
            RefArray(scale, "bracketFrames", frames.Cast<Object>().ToArray());
            RefArray(scale, "bracketLabels", labels.Cast<Object>().ToArray());
            Flt(scale, "cellHeight", cellHeight);
            Flt(scale, "cellGap", gap);
            Flt(scale, "frameWidth", frameWidth);
            Flt(scale, "labelLeft", labelLeft);
            return scale;
        }

        private static TurnCard MakeTurnCard(Transform parent)
        {
            Image root = Img("SzablonKarty", parent, new Color(1f, 1f, 1f, 0f), TurnCard.NormalSize, Vector2.zero, new Vector2(0.5f, 0.5f));
            root.raycastTarget = true;
            LayoutElement layout = Le(root.gameObject, TurnCard.NormalSize.x, TurnCard.NormalSize.y);

            RectTransform mask = Rect("Maska", root.transform);
            Stretch(mask, 3f, 13f, 3f, 3f);
            mask.gameObject.AddComponent<RectMask2D>();
            Image bg = Img("Tlo", mask, new Color(0.1f, 0.1f, 0.13f, 1f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(bg.rectTransform, 0f, 0f, 0f, 0f);
            Image picture = Img("Portret", mask, Color.white, new Vector2(60f, 60f), Vector2.zero, new Vector2(0.5f, 0.5f));
            LivePortrait live = picture.gameObject.AddComponent<LivePortrait>();

            Image frame = Img("Ramka", root.transform, UiColors.Party, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(frame, _s.Frame);
            Stretch(frame.rectTransform, 0f, 10f, 0f, 0f);

            Image hpBack = Img("PasekHP", root.transform, BarBack, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f));
            hpBack.rectTransform.anchorMin = new Vector2(0f, 0f);
            hpBack.rectTransform.anchorMax = new Vector2(1f, 0f);
            hpBack.rectTransform.pivot = new Vector2(0.5f, 0f);
            hpBack.rectTransform.sizeDelta = new Vector2(-6f, 8f);
            hpBack.rectTransform.anchoredPosition = new Vector2(0f, 1f);
            Image hpFill = Img("Wypelnienie", hpBack.transform, UiColors.Hp, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(hpFill.rectTransform, 1f, 1f, 1f, 1f);

            Image marker = Img("Znacznik", root.transform, Color.white, new Vector2(20f, 12f), new Vector2(0f, -16f), new Vector2(0.5f, 0f));
            marker.sprite = _s.Triangle;

            TurnCard card = root.gameObject.AddComponent<TurnCard>();
            Ref(card, "portrait", live);
            Ref(card, "frame", frame);
            Ref(card, "hpFill", hpFill);
            Ref(card, "activeMarker", marker.gameObject);
            Ref(card, "layout", layout);
            return card;
        }

        // =================================================================== dialog i rzut

        private static void BuildDialogue(Transform ui)
        {
            GameObject canvas = MakeCanvas("DialogueCanvas", ui, 10);
            DialogueManager manager = canvas.AddComponent<DialogueManager>();

            // Pełna szerokość dołu ekranu: gradient od przezroczystego do czerni (jak w BG3)
            Image panel = Img("Panel", canvas.transform, Color.white, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f));
            panel.sprite = _s.Gradient;
            panel.raycastTarget = true;
            panel.rectTransform.anchorMin = new Vector2(0f, 0f);
            panel.rectTransform.anchorMax = new Vector2(1f, 0f);
            panel.rectTransform.pivot = new Vector2(0.5f, 0f);
            panel.rectTransform.sizeDelta = new Vector2(0f, 520f);
            panel.rectTransform.anchoredPosition = Vector2.zero;

            Image ornLeft = Img("OzdobnikLewy", panel.transform, Color.white, new Vector2(120f, 32f), new Vector2(-330f, 390f), new Vector2(0.5f, 0f));
            ornLeft.sprite = _s.Ornament;
            Image ornRight = Img("OzdobnikPrawy", panel.transform, Color.white, new Vector2(120f, 32f), new Vector2(330f, 390f), new Vector2(0.5f, 0f));
            ornRight.sprite = _s.Ornament;
            ornRight.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            Text speaker = Txt("Mowca", panel.transform, "", 30, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Place(speaker.rectTransform, new Vector2(0.5f, 0f), new Vector2(520f, 40f), new Vector2(0f, 386f));
            Shadow(speaker);

            Text body = Txt("Tekst", panel.transform, "", 22, TextAnchor.UpperCenter, UiColors.Text, false);
            Place(body.rectTransform, new Vector2(0.5f, 0f), new Vector2(1100f, 110f), new Vector2(0f, 268f));
            body.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow(body);

            RectTransform choices = Rect("Wybory", panel.transform);
            Place(choices, new Vector2(0.5f, 0f), new Vector2(1000f, 240f), new Vector2(0f, 20f));
            var layout = choices.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 2f;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            // Wybór = sam tekst, który podświetla się na złoto po najechaniu
            Text choiceText = Txt("SzablonWyboru", choices, "Wybór", 20, TextAnchor.MiddleLeft, UiColors.Text, false);
            choiceText.raycastTarget = true;
            Le(choiceText.gameObject, 1000f, 30f);
            Shadow(choiceText);
            Button choice = choiceText.gameObject.AddComponent<Button>();
            choice.targetGraphic = choiceText;
            ColorBlock colors = choice.colors;
            colors.normalColor = new Color(0.86f, 0.84f, 0.8f, 1f);
            colors.highlightedColor = new Color(1f, 0.82f, 0.46f, 1f);
            colors.selectedColor = colors.normalColor;
            colors.pressedColor = new Color(0.8f, 0.64f, 0.34f, 1f);
            colors.disabledColor = new Color(0.62f, 0.62f, 0.62f, 1f);
            colors.colorMultiplier = 1f;
            choice.colors = colors;

            Ref(manager, "panel", panel.gameObject);
            Ref(manager, "speakerText", speaker);
            Ref(manager, "bodyText", body);
            Ref(manager, "choicesRoot", choices);
            Ref(manager, "choiceTemplate", choice);
        }

        // =================================================================== kule zaklinacza

        private static Button OrbButton(string name, Transform parent, Color color, float size, Vector2 pos)
        {
            Image image = Img(name, parent, color, new Vector2(size, size), pos, new Vector2(0.5f, 1f));
            image.sprite = _s.Circle;
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Tint(button);
            Image shine = Img("Blask", image.transform, new Color(1f, 1f, 1f, 0.35f), new Vector2(size * 0.3f, size * 0.3f), new Vector2(-size * 0.15f, size * 0.15f), new Vector2(0.5f, 0.5f));
            shine.sprite = _s.Circle;
            return button;
        }

        private static void BuildOrbPanel(Transform ui)
        {
            GameObject canvas = MakeCanvas("KuleCanvas", ui, 6);
            OrbPanel orbPanel = canvas.AddComponent<OrbPanel>();

            Image window = Img("Okno", canvas.transform, PanelTint, new Vector2(880f, 660f), new Vector2(0f, 40f), new Vector2(0.5f, 0.5f));
            Sliced(window, _s.Panel);
            window.raycastTarget = true;
            Transform w = window.transform;

            Text title = Txt("Tytul", w, "Kule", 26, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(700f, 36f), new Vector2(0f, -24f));
            Shadow(title);
            Image ornament = Img("Ozdobnik", w, Color.white, new Vector2(200f, 24f), new Vector2(0f, -56f), new Vector2(0.5f, 1f));
            ornament.sprite = _s.Ornament;
            Button close = Btn("Zamknij", w, "X", new Vector2(1f, 1f), new Vector2(44f, 44f), new Vector2(-34f, -30f), 22);

            // Lewa kolumna: kule, kolejność, rzut, przetasowanie
            const float lx = -215f;
            Text have = Txt("NaglowekKule", w, "Twoje kule (kliknij, aby dołożyć)", 18, TextAnchor.MiddleCenter, UiColors.Gold, false);
            Place(have.rectTransform, new Vector2(0.5f, 1f), new Vector2(400f, 26f), new Vector2(lx, -82f));
            var orbButtons = new Button[Orbs.Count];
            var orbCounts = new Text[Orbs.Count];
            for (int i = 0; i < Orbs.Count; i++)
            {
                float x = lx + (i - 1) * 110f;
                orbButtons[i] = OrbButton("Kula_" + Orbs.Names[i], w, OrbPanel.OrbColors[i], 76f, new Vector2(x, -110f));
                orbCounts[i] = Txt("Liczba_" + i, w, "5/5", 19, TextAnchor.MiddleCenter, UiColors.Text, true);
                Place(orbCounts[i].rectTransform, new Vector2(0.5f, 1f), new Vector2(100f, 24f), new Vector2(x, -190f));
                Shadow(orbCounts[i]);
            }

            Text order = Txt("NaglowekKolejnosc", w, "Kolejność (kliknij, aby zdjąć)", 18, TextAnchor.MiddleCenter, UiColors.Gold, false);
            Place(order.rectTransform, new Vector2(0.5f, 1f), new Vector2(400f, 26f), new Vector2(lx, -226f));
            var slotButtons = new Button[Orbs.SequenceLength];
            var slotOrbs = new Image[Orbs.SequenceLength];
            for (int i = 0; i < Orbs.SequenceLength; i++)
            {
                float x = lx + (i - 1) * 110f;
                slotButtons[i] = Btn("Miejsce_" + (i + 1), w, "", new Vector2(0.5f, 1f), new Vector2(86f, 86f), new Vector2(x, -256f), 14);
                slotOrbs[i] = Img("Kula", slotButtons[i].transform, new Color(1f, 1f, 1f, 0.12f), new Vector2(62f, 62f), Vector2.zero, new Vector2(0.5f, 0.5f));
                slotOrbs[i].sprite = _s.Circle;
                Text number = Txt("Numer", slotButtons[i].transform, (i + 1).ToString(), 15, TextAnchor.UpperLeft, UiColors.TextDim, true);
                Stretch(number.rectTransform, 6f, 2f, 2f, 3f);
            }

            Text match = Txt("Dopasowanie", w, "", 18, TextAnchor.MiddleCenter, UiColors.Text, false);
            Place(match.rectTransform, new Vector2(0.5f, 1f), new Vector2(400f, 54f), new Vector2(lx, -352f));
            Button cast = Btn("Rzuc", w, $"Rzuć ({Orbs.CastActions} akcje)", new Vector2(0.5f, 1f), new Vector2(220f, 48f), new Vector2(lx - 70f, -412f), 20);
            Button clear = Btn("Wyczysc", w, "Wyczyść", new Vector2(0.5f, 1f), new Vector2(150f, 48f), new Vector2(lx + 125f, -412f), 18);

            Text shuffle = Txt("NaglowekPrzetasowanie", w, "Przetasowanie: oddaj 2 → weź 1", 18, TextAnchor.MiddleCenter, UiColors.Gold, false);
            Place(shuffle.rectTransform, new Vector2(0.5f, 1f), new Vector2(400f, 26f), new Vector2(lx, -474f));
            var fromButtons = new Button[Orbs.Count];
            var toButtons = new Button[Orbs.Count];
            for (int i = 0; i < Orbs.Count; i++)
            {
                fromButtons[i] = OrbButton("Oddaj_" + Orbs.Names[i], w, OrbPanel.OrbColors[i], 34f, new Vector2(lx - 150f + i * 42f, -504f));
                toButtons[i] = OrbButton("Wez_" + Orbs.Names[i], w, OrbPanel.OrbColors[i], 34f, new Vector2(lx + 66f + i * 42f, -504f));
            }
            Text arrow = Txt("Strzalka", w, "→", 26, TextAnchor.MiddleCenter, UiColors.Text, true);
            Place(arrow.rectTransform, new Vector2(0.5f, 1f), new Vector2(40f, 34f), new Vector2(lx + 3f, -504f));
            Button reshuffle = Btn("Przetasuj", w, "Przetasuj", new Vector2(0.5f, 1f), new Vector2(140f, 38f), new Vector2(lx + 0f, -550f), 18);
            Text reshuffleText = Txt("OpisPrzetasowania", w, "", 16, TextAnchor.MiddleCenter, UiColors.Text, false);
            Place(reshuffleText.rectTransform, new Vector2(0.5f, 1f), new Vector2(420f, 24f), new Vector2(lx, -598f));

            // Prawa kolumna: znane zaklęcia i ich wymogi
            Image spellsBox = Img("Zaklecia", w, new Color(0f, 0f, 0f, 0.3f), new Vector2(390f, 540f), new Vector2(210f, -82f), new Vector2(0.5f, 1f));
            Text spellsHeader = Txt("Naglowek", spellsBox.transform, "Znane zaklęcia", 19, TextAnchor.UpperCenter, UiColors.Gold, true);
            Place(spellsHeader.rectTransform, new Vector2(0.5f, 1f), new Vector2(360f, 26f), new Vector2(0f, -8f));
            Text spells = Txt("Lista", spellsBox.transform, "", 17, TextAnchor.UpperLeft, UiColors.Text, false);
            Stretch(spells.rectTransform, 14f, 10f, 14f, 42f);

            foreach (Text t in canvas.GetComponentsInChildren<Text>(true)) t.verticalOverflow = VerticalWrapMode.Overflow;

            Ref(orbPanel, "panel", window.gameObject);
            Ref(orbPanel, "titleText", title);
            RefArray(orbPanel, "orbButtons", orbButtons);
            RefArray(orbPanel, "orbCounts", orbCounts);
            RefArray(orbPanel, "slotButtons", slotButtons);
            RefArray(orbPanel, "slotOrbs", slotOrbs);
            Ref(orbPanel, "matchText", match);
            Ref(orbPanel, "spellsText", spells);
            Ref(orbPanel, "castButton", cast);
            Ref(orbPanel, "clearButton", clear);
            RefArray(orbPanel, "fromButtons", fromButtons);
            RefArray(orbPanel, "toButtons", toButtons);
            Ref(orbPanel, "reshuffleText", reshuffleText);
            Ref(orbPanel, "reshuffleButton", reshuffle);
            Ref(orbPanel, "closeButton", close);
        }

        private static void BuildDice(Transform ui)
        {
            GameObject canvas = MakeCanvas("RzutCanvas", ui, 35);
            DiceRollOverlay overlay = canvas.AddComponent<DiceRollOverlay>();

            Image dim = Img("Panel", canvas.transform, new Color(0f, 0f, 0f, 0.82f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(dim.rectTransform, 0f, 0f, 0f, 0f);
            dim.raycastTarget = true;

            Image window = Img("Okno", dim.transform, PanelTint, new Vector2(520f, 560f), Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(window, _s.Panel);

            Text title = Txt("Tytul", window.transform, "", 26, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(480f, 36f), new Vector2(0f, -22f));
            Shadow(title);
            Image ornament = Img("Ozdobnik", window.transform, Color.white, new Vector2(200f, 24f), new Vector2(0f, -60f), new Vector2(0.5f, 1f));
            ornament.sprite = _s.Ornament;

            Text dc = Txt("Trudnosc", window.transform, "", 18, TextAnchor.UpperCenter, UiColors.TextDim, false);
            Place(dc.rectTransform, new Vector2(0.5f, 1f), new Vector2(300f, 100f), new Vector2(0f, -84f));

            Image die = Img("Kosc", window.transform, Color.white, new Vector2(170f, 170f), Vector2.zero, new Vector2(0.5f, 0.5f));
            die.sprite = _s.Icon("d20");
            CenterAt(die.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -10f));
            Text number = Txt("Liczba", die.transform, "20", 54, TextAnchor.MiddleCenter, UiColors.Text, true);
            Stretch(number.rectTransform, 0f, 0f, 0f, 0f);
            Shadow(number);

            Text bonus = Txt("Premia", window.transform, "", 20, TextAnchor.MiddleCenter, UiColors.Text, false);
            Place(bonus.rectTransform, new Vector2(0.5f, 0f), new Vector2(460f, 28f), new Vector2(0f, 150f));
            Text result = Txt("Wynik", window.transform, "", 20, TextAnchor.MiddleCenter, UiColors.Text, false);
            Place(result.rectTransform, new Vector2(0.5f, 0f), new Vector2(460f, 66f), new Vector2(0f, 78f));
            Shadow(result);

            Button rollButton = Btn("Rzuc", window.transform, "Rzuć", new Vector2(0.5f, 0f), new Vector2(220f, 52f), new Vector2(0f, 20f), 22);

            Ref(overlay, "panel", dim.gameObject);
            Ref(overlay, "titleText", title);
            Ref(overlay, "dcText", dc);
            Ref(overlay, "bonusText", bonus);
            Ref(overlay, "die", die.rectTransform);
            Ref(overlay, "dieNumber", number);
            Ref(overlay, "resultText", result);
            Ref(overlay, "rollButton", rollButton);
            Ref(overlay, "rollLabel", rollButton.GetComponentInChildren<Text>(true));
        }

        // =================================================================== ekwipunek

        private const float InventoryWidth = 1800f;
        private const float InventoryHeight = 880f;

        private static void BuildInventory(Transform ui, Button openButton)
        {
            GameObject canvas = MakeCanvas("EkwipunekCanvas", ui, 12);
            InventoryWindow window = canvas.AddComponent<InventoryWindow>();

            Image panel = Img("Panel", canvas.transform, PanelTint, new Vector2(InventoryWidth, InventoryHeight), Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(panel, _s.Panel);
            panel.raycastTarget = true;
            Transform p = panel.transform;
            var topLeft = new Vector2(0f, 1f);

            // ---- nagłówek
            Button prev = Btn("Poprzedni", p, "<", topLeft, new Vector2(44f, 40f), new Vector2(24f, -22f), 22);
            Text name = Txt("Imie", p, "", 32, TextAnchor.MiddleLeft, UiColors.Gold, true);
            Place(name.rectTransform, topLeft, new Vector2(340f, 44f), new Vector2(80f, -18f));
            Shadow(name);
            Button next = Btn("Nastepny", p, ">", topLeft, new Vector2(44f, 40f), new Vector2(430f, -22f), 22);
            Text subtitle = Txt("Podtytul", p, "", 18, TextAnchor.MiddleLeft, UiColors.TextDim, false);
            Place(subtitle.rectTransform, topLeft, new Vector2(500f, 26f), new Vector2(80f, -60f));

            Image xpBack = Img("PdTlo", p, BarBack, new Vector2(400f, 10f), new Vector2(80f, -92f), topLeft);
            Image xpFill = Img("PdPasek", xpBack.transform, new Color(0.45f, 0.65f, 1f, 1f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(xpFill.rectTransform, 0f, 0f, 0f, 0f);
            Text xp = Txt("Pd", p, "", 14, TextAnchor.MiddleLeft, new Color(0.7f, 0.8f, 1f, 1f), false);
            Place(xp.rectTransform, topLeft, new Vector2(200f, 20f), new Vector2(490f, -87f));

            Image coin = Img("Moneta", p, Color.white, new Vector2(26f, 26f), new Vector2(-210f, -30f), new Vector2(1f, 1f));
            coin.sprite = _s.Icon("coin");
            Text gold = Txt("Zloto", p, "", 22, TextAnchor.MiddleLeft, UiColors.Gold, true);
            Place(gold.rectTransform, new Vector2(1f, 1f), new Vector2(110f, 30f), new Vector2(-90f, -28f));
            Button close = Btn("Zamknij", p, "X", new Vector2(1f, 1f), new Vector2(44f, 44f), new Vector2(-22f, -22f), 22);

            Image line = Img("Linia", p, UiColors.GoldDim, Vector2.zero, Vector2.zero, new Vector2(0.5f, 1f));
            line.rectTransform.anchorMin = new Vector2(0f, 1f);
            line.rectTransform.anchorMax = new Vector2(1f, 1f);
            line.rectTransform.pivot = new Vector2(0.5f, 1f);
            line.rectTransform.sizeDelta = new Vector2(-48f, 2f);
            line.rectTransform.anchoredPosition = new Vector2(0f, -114f);

            // ---- lewa kolumna: rasa i klasa, cechy w rzędach z umiejętnościami pod spodem
            Text raceClass = Txt("RasaKlasa", p, "", 18, TextAnchor.MiddleLeft, UiColors.Text, false);
            Place(raceClass.rectTransform, topLeft, new Vector2(440f, 26f), new Vector2(28f, -124f));
            TraitPanel traits = BuildTraitPanel(p, new Vector2(28f, -154f));

            // ---- środek: sloty stroju wokół postaci, broń i KP pod spodem
            Image doll = Img("Lalka", p, new Color(0.09f, 0.08f, 0.07f, 1f), new Vector2(280f, 400f), Vector2.zero, topLeft);
            CenterAt(doll.rectTransform, topLeft, new Vector2(728f, -358f));
            RectTransform dollMask = Rect("Maska", doll.transform);
            Stretch(dollMask, 4f, 4f, 4f, 4f);
            dollMask.gameObject.AddComponent<RectMask2D>();
            Image figure = Img("Postac", dollMask, Color.white, new Vector2(270f, 270f), Vector2.zero, new Vector2(0.5f, 0.5f));
            LivePortrait paperdoll = figure.gameObject.AddComponent<LivePortrait>();
            Bool(paperdoll, "bust", false);
            Image dollFrame = Img("Ramka", doll.transform, UiColors.GoldDim, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(dollFrame, _s.Frame);
            Stretch(dollFrame.rectTransform, 0f, 0f, 0f, 0f);

            // Kolejność jak EquipSlot: MainHand, OffHand, Ranged, Helmet, Cloak, Armor, Gloves, Boots, Amulet, Ring1, Ring2
            Vector2[] slotCenters =
            {
                new Vector2(620f, -612f), new Vector2(700f, -612f), new Vector2(880f, -612f),
                new Vector2(536f, -190f), new Vector2(536f, -274f), new Vector2(536f, -358f), new Vector2(536f, -442f), new Vector2(536f, -526f),
                new Vector2(920f, -190f), new Vector2(920f, -274f), new Vector2(920f, -358f)
            };
            var equipSlots = new ItemSlotView[slotCenters.Length];
            for (int i = 0; i < slotCenters.Length; i++)
            {
                equipSlots[i] = MakeItemSlot("SlotPostaci" + i, p, 72f);
                CenterAt((RectTransform)equipSlots[i].transform, topLeft, slotCenters[i]);
            }

            Image badge = Img("TarczaKP", p, Color.white, new Vector2(90f, 104f), Vector2.zero, topLeft);
            badge.sprite = _s.Shield;
            badge.raycastTarget = true;
            CenterAt(badge.rectTransform, topLeft, new Vector2(790f, -612f));
            HoverTooltip badgeTip = badge.gameObject.AddComponent<HoverTooltip>();
            Str(badgeTip, "title", "Klasa pancerza (KP)");
            Str(badgeTip, "body", "Odejmowana od wyniku ataku wroga. Suma pancerza, tarczy, hełmu i pierścieni.");
            Text kpLabel = Txt("Etykieta", badge.transform, "KP", 13, TextAnchor.UpperCenter, UiColors.TextDim, true);
            Stretch(kpLabel.rectTransform, 0f, 0f, 0f, 12f);
            Text armorClass = Txt("Wartosc", badge.transform, "0", 34, TextAnchor.MiddleCenter, UiColors.Text, true);
            Stretch(armorClass.rectTransform, 0f, 8f, 0f, 14f);
            Shadow(armorClass);

            // Pionowe skale broni 1-20 z przedziałami obrażeń
            WeaponScale meleeScale = MakeWeaponScale("SkalaWrecz", p, new Vector2(972f, -150f), 138f, 17f, 2f);
            WeaponScale rangedScale = MakeWeaponScale("SkalaDystans", p, new Vector2(1114f, -150f), 138f, 17f, 2f);

            // Statystyki i zakładki (stany / zdolności) pod postacią
            Text stats = Txt("Statystyki", p, "", 16, TextAnchor.UpperLeft, UiColors.Text, false);
            stats.lineSpacing = 1.1f;
            Place(stats.rectTransform, topLeft, new Vector2(330f, 196f), new Vector2(504f, -668f));

            string[] tabNames = { "Stany", "Zdolności" };
            var tabs = new Button[tabNames.Length];
            var tabLabels = new Text[tabNames.Length];
            for (int i = 0; i < tabNames.Length; i++)
            {
                tabs[i] = Btn("Zakladka" + i, p, tabNames[i], topLeft, new Vector2(140f, 32f), new Vector2(860f + i * 148f, -664f), 16);
                tabLabels[i] = tabs[i].GetComponentInChildren<Text>(true);
            }
            Text details = Txt("Szczegoly", p, "", 16, TextAnchor.UpperLeft, UiColors.Text, false);
            details.lineSpacing = 1.1f;
            Place(details.rectTransform, topLeft, new Vector2(390f, 150f), new Vector2(862f, -706f));

            // ---- prawa strona: plecak
            Text bagTitle = Txt("PlecakTytul", p, "Plecak", 22, TextAnchor.MiddleLeft, UiColors.Gold, true);
            Place(bagTitle.rectTransform, new Vector2(1f, 1f), new Vector2(120f, 34f), new Vector2(-412f, -126f));
            Button sort = Btn("Sortuj", p, "Sortuj", new Vector2(1f, 1f), new Vector2(150f, 34f), new Vector2(-252f, -126f), 15);
            InputField search = MakeInputField("Szukaj", p, "Szukaj...", new Vector2(1f, 1f), new Vector2(220f, 34f), new Vector2(-24f, -126f));

            RectTransform grid = Rect("Siatka", p);
            Place(grid, new Vector2(1f, 1f), new Vector2(508f, 380f), new Vector2(-24f, -172f));
            var gridLayout = grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = new Vector2(60f, 60f);
            gridLayout.spacing = new Vector2(4f, 4f);
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 8;
            ItemSlotView slotTemplate = MakeItemSlot("SzablonSlotu", grid, 60f);

            Image weightBack = Img("WagaTlo", p, BarBack, new Vector2(508f, 12f), new Vector2(-24f, -572f), new Vector2(1f, 1f));
            Image weightFill = Img("WagaPasek", weightBack.transform, UiColors.GoldDim, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(weightFill.rectTransform, 0f, 0f, 0f, 0f);
            Text weight = Txt("Waga", p, "", 15, TextAnchor.MiddleRight, UiColors.TextDim, false);
            Place(weight.rectTransform, new Vector2(1f, 1f), new Vector2(508f, 22f), new Vector2(-24f, -590f));

            Text hint = Txt("Podpowiedz", p, "", 15, TextAnchor.MiddleCenter, UiColors.TextDim, false);
            Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(1700f, 24f), new Vector2(0f, 14f));

            Ref(window, "panel", panel.gameObject);
            Ref(window, "openButton", openButton);
            Ref(window, "closeButton", close);
            Ref(window, "prevButton", prev);
            Ref(window, "nextButton", next);
            Ref(window, "nameText", name);
            Ref(window, "subtitleText", subtitle);
            Ref(window, "xpFill", xpFill);
            Ref(window, "xpText", xp);
            Ref(window, "goldText", gold);
            RefArray(window, "tabButtons", tabs.Cast<Object>().ToArray());
            RefArray(window, "tabLabels", tabLabels.Cast<Object>().ToArray());
            Ref(window, "raceClassText", raceClass);
            Ref(window, "traitPanel", traits);
            Ref(window, "statsText", stats);
            Ref(window, "detailsText", details);
            Ref(window, "paperdoll", paperdoll);
            RefArray(window, "equipSlots", equipSlots.Cast<Object>().ToArray());
            Ref(window, "meleeScale", meleeScale);
            Ref(window, "rangedScale", rangedScale);
            Ref(window, "armorClassText", armorClass);
            Ref(window, "grid", grid);
            Ref(window, "slotTemplate", slotTemplate);
            Ref(window, "searchField", search);
            Ref(window, "sortButton", sort);
            Ref(window, "sortLabel", sort.GetComponentInChildren<Text>(true));
            Ref(window, "weightFill", weightFill);
            Ref(window, "weightText", weight);
            Ref(window, "hintText", hint);
        }

        /// Cechy w rzędach: pasek cechy (nazwa, wartość, plus, punkty do rozdania), pod nim jej umiejętności w dwóch kolumnach
        /// (nazwa, wartość, plus). Kolejność umiejętności jak w Traits.Skills.
        private static TraitPanel BuildTraitPanel(Transform parent, Vector2 topLeft)
        {
            const float width = 440f;
            const float headerHeight = 28f;
            const float rowHeight = 21f;
            const float columnWidth = 222f;

            RectTransform root = Rect("Cechy", parent);
            Place(root, new Vector2(0f, 1f), new Vector2(width, 560f), topLeft);
            var topLeftAnchor = new Vector2(0f, 1f);

            Text points = Txt("Punkty", root, "", 14, TextAnchor.UpperLeft, UiColors.Text, false);
            Place(points.rectTransform, topLeftAnchor, new Vector2(width, 34f), Vector2.zero);

            var traitValues = new Text[Traits.Count];
            var traitPlus = new Button[Traits.Count];
            var traitSkillPoints = new Text[Traits.Count];
            var skillNames = new List<Text>();
            var skillValues = new List<Text>();
            var skillPlus = new List<Button>();

            float y = -38f;
            for (int t = 0; t < Traits.Count; t++)
            {
                Image bar = Img("Cecha" + t, root, Color.white, new Vector2(width, headerHeight), new Vector2(0f, y), topLeftAnchor);
                Sliced(bar, _s.Slot);
                bar.raycastTarget = true;
                HoverTooltip tip = bar.gameObject.AddComponent<HoverTooltip>();
                Str(tip, "title", Traits.Names[t]);
                Str(tip, "body", Traits.Descriptions[t] + "\n\n<color=#a09a8c>Wartość cechy dodaje się do wyniku ataku. Każdy punkt cechy daje 3 punkty do rozdania między jej umiejętności. Cecha nie może przekroczyć 1/3 puli.</color>");

                Text traitName = Txt("Nazwa", bar.transform, Traits.Names[t].ToUpperInvariant(), 16, TextAnchor.MiddleLeft, UiColors.Gold, true);
                Place(traitName.rectTransform, new Vector2(0f, 0.5f), new Vector2(150f, headerHeight), new Vector2(10f, 0f));
                Shadow(traitName);
                Text value = Txt("Wartosc", bar.transform, "0", 20, TextAnchor.MiddleRight, UiColors.Text, true);
                Place(value.rectTransform, new Vector2(0f, 0.5f), new Vector2(40f, headerHeight), new Vector2(150f, 0f));
                Shadow(value);
                traitValues[t] = value;
                traitPlus[t] = PlusButton("Plus", bar.transform, 22f, new Vector2(206f, 0f));
                Text skillPoints = Txt("PunktyUmiejetnosci", bar.transform, "", 14, TextAnchor.MiddleLeft, UiColors.Gold, true);
                Place(skillPoints.rectTransform, new Vector2(0f, 0.5f), new Vector2(180f, headerHeight), new Vector2(226f, 0f));
                traitSkillPoints[t] = skillPoints;

                string[] skills = Traits.Skills[t];
                float rowsTop = y - headerHeight - 4f;
                for (int j = 0; j < skills.Length; j++)
                {
                    float x = (j % 2) * columnWidth;
                    float rowY = rowsTop - (j / 2) * rowHeight;
                    Image row = Img("Umiejetnosc_" + skills[j], root, new Color(1f, 1f, 1f, 0f), new Vector2(columnWidth - 6f, rowHeight - 1f), new Vector2(x, rowY), topLeftAnchor);
                    row.raycastTarget = true;
                    HoverTooltip rowTip = row.gameObject.AddComponent<HoverTooltip>();
                    Str(rowTip, "title", skills[j]);
                    Str(rowTip, "body", Traits.SkillDescriptions[t][j] + $"\n\n<color=#a09a8c>Umiejętność cechy: {Traits.Names[t]}. Maksymalnie 1/3 punktów włożonych w tę cechę (tyle, ile wynosi {Traits.Names[t]}).</color>");

                    Text skillName = Txt("Nazwa", row.transform, skills[j], 14, TextAnchor.MiddleLeft, UiColors.Text, false);
                    Place(skillName.rectTransform, new Vector2(0f, 0.5f), new Vector2(150f, rowHeight), new Vector2(10f, 0f));
                    Text skillValue = Txt("Wartosc", row.transform, "0", 15, TextAnchor.MiddleRight, UiColors.Text, true);
                    Place(skillValue.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, rowHeight), new Vector2(160f, 0f));
                    skillNames.Add(skillName);
                    skillValues.Add(skillValue);
                    skillPlus.Add(PlusButton("Plus", row.transform, 18f, new Vector2(204f, 0f)));
                }

                int rows = (skills.Length + 1) / 2;
                y = rowsTop - rows * rowHeight - 8f;
            }

            TraitPanel panel = root.gameObject.AddComponent<TraitPanel>();
            Ref(panel, "pointsText", points);
            RefArray(panel, "traitValues", traitValues.Cast<Object>().ToArray());
            RefArray(panel, "traitPlus", traitPlus.Cast<Object>().ToArray());
            RefArray(panel, "traitSkillPoints", traitSkillPoints.Cast<Object>().ToArray());
            RefArray(panel, "skillNames", skillNames.Cast<Object>().ToArray());
            RefArray(panel, "skillValues", skillValues.Cast<Object>().ToArray());
            RefArray(panel, "skillPlus", skillPlus.Cast<Object>().ToArray());
            return panel;
        }

        /// Złoty okrągły przycisk "+" (rozdawanie punktów), środek w `center` względem lewej krawędzi rodzica.
        private static Button PlusButton(string name, Transform parent, float size, Vector2 center)
        {
            Image back = Img(name, parent, UiColors.Gold, new Vector2(size, size), Vector2.zero, new Vector2(0f, 0.5f));
            back.sprite = _s.Circle;
            back.raycastTarget = true;
            CenterAt(back.rectTransform, new Vector2(0f, 0.5f), center);
            AddOutline(back, new Color(0f, 0f, 0f, 0.85f), 1f);
            Text plus = Txt("Znak", back.transform, "+", Mathf.RoundToInt(size * 0.85f), TextAnchor.MiddleCenter, new Color(0.15f, 0.08f, 0.02f, 1f), true);
            Stretch(plus.rectTransform, 0f, 0f, 0f, 1f);
            Button button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = back;
            Tint(button);
            HoverTooltip tip = back.gameObject.AddComponent<HoverTooltip>();
            Str(tip, "title", "Dodaj punkt");
            Str(tip, "body", "");
            return button;
        }
        // =================================================================== łup, dziennik, pauza

        private static void BuildLoot(Transform ui)
        {
            GameObject canvas = MakeCanvas("LupCanvas", ui, 12);
            LootWindow window = canvas.AddComponent<LootWindow>();

            Image panel = Img("Panel", canvas.transform, PanelTint, new Vector2(520f, 470f), new Vector2(300f, 40f), new Vector2(0.5f, 0.5f));
            Sliced(panel, _s.Panel);
            panel.raycastTarget = true;
            Transform p = panel.transform;

            Text title = Txt("Tytul", p, "Skrzynia", 26, TextAnchor.MiddleLeft, UiColors.Gold, true);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(472f, 36f), new Vector2(24f, -18f));
            Shadow(title);
            Text status = Txt("Stan", p, "", 16, TextAnchor.UpperLeft, UiColors.Text, false);
            Place(status.rectTransform, new Vector2(0f, 1f), new Vector2(472f, 56f), new Vector2(24f, -60f));

            RectTransform grid = Rect("Siatka", p);
            Place(grid, new Vector2(0.5f, 1f), new Vector2(414f, 134f), new Vector2(0f, -124f));
            var gridLayout = grid.gameObject.AddComponent<GridLayoutGroup>();
            gridLayout.cellSize = new Vector2(64f, 64f);
            gridLayout.spacing = new Vector2(6f, 6f);
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 6;
            ItemSlotView slotTemplate = MakeItemSlot("SzablonSlotu", grid, 64f);

            Button lockButton = Btn("Zamek", p, "Otwórz wytrychem", new Vector2(0.5f, 0f), new Vector2(380f, 48f), new Vector2(0f, 84f), 18);
            Button takeAll = Btn("WezWszystko", p, "Weź wszystko", new Vector2(0f, 0f), new Vector2(220f, 46f), new Vector2(24f, 20f), 18);
            Button close = Btn("Zamknij", p, "Zamknij (Esc)", new Vector2(1f, 0f), new Vector2(220f, 46f), new Vector2(-24f, 20f), 18);

            Ref(window, "panel", panel.gameObject);
            Ref(window, "titleText", title);
            Ref(window, "statusText", status);
            Ref(window, "grid", grid);
            Ref(window, "slotTemplate", slotTemplate);
            Ref(window, "lockButton", lockButton);
            Ref(window, "lockLabel", lockButton.GetComponentInChildren<Text>(true));
            Ref(window, "takeAllButton", takeAll);
            Ref(window, "closeButton", close);
        }

        /// Okno handlu: towar kupca po lewej, plecak postaci po prawej, cena pod każdym slotem.
        private static void BuildShop(Transform ui)
        {
            GameObject canvas = MakeCanvas("HandelCanvas", ui, 13);
            ShopWindow window = canvas.AddComponent<ShopWindow>();
            var topLeft = new Vector2(0f, 1f);
            const float gridWidth = 6 * 64f + 5 * 8f;

            Image panel = Img("Panel", canvas.transform, PanelTint, new Vector2(1000f, 700f), new Vector2(0f, 20f), new Vector2(0.5f, 0.5f));
            Sliced(panel, _s.Panel);
            panel.raycastTarget = true;
            Transform p = panel.transform;

            Text title = Txt("Tytul", p, "Kupiec", 28, TextAnchor.MiddleLeft, UiColors.Gold, true);
            Place(title.rectTransform, topLeft, new Vector2(560f, 38f), new Vector2(28f, -16f));
            Shadow(title);
            Image coin = Img("Moneta", p, Color.white, new Vector2(24f, 24f), new Vector2(-300f, -24f), new Vector2(1f, 1f));
            coin.sprite = _s.Icon("coin");
            Text partyGold = Txt("ZlotoDruzyny", p, "", 18, TextAnchor.MiddleRight, UiColors.Text, true);
            Place(partyGold.rectTransform, new Vector2(1f, 1f), new Vector2(260f, 30f), new Vector2(-28f, -22f));

            Image line = Img("Linia", p, UiColors.GoldDim, new Vector2(944f, 2f), new Vector2(28f, -60f), topLeft);
            line.raycastTarget = false;

            // Lewa strona: towar kupca
            Text stockLabel = Txt("TowarTytul", p, "Towar kupca", 20, TextAnchor.MiddleLeft, UiColors.Gold, true);
            Place(stockLabel.rectTransform, topLeft, new Vector2(200f, 30f), new Vector2(28f, -68f));
            Text merchantGold = Txt("ZlotoKupca", p, "", 15, TextAnchor.MiddleRight, UiColors.TextDim, false);
            Place(merchantGold.rectTransform, topLeft, new Vector2(224f, 30f), new Vector2(28f + gridWidth - 224f, -68f));
            RectTransform stockGrid = ShopGrid("SiatkaKupca", p, new Vector2(28f, -108f), gridWidth);
            ItemSlotView stockTemplate = ShopSlot(stockGrid);

            // Prawa strona: plecak wybranej postaci
            float right = 1000f - 28f - gridWidth;
            Button prev = Btn("Poprzedni", p, "<", topLeft, new Vector2(38f, 32f), new Vector2(right, -67f), 20);
            Text trader = Txt("Postac", p, "", 20, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Place(trader.rectTransform, topLeft, new Vector2(gridWidth - 92f, 30f), new Vector2(right + 46f, -68f));
            Shadow(trader);
            Button next = Btn("Nastepny", p, ">", topLeft, new Vector2(38f, 32f), new Vector2(right + gridWidth - 38f, -67f), 20);
            RectTransform bagGrid = ShopGrid("SiatkaPlecaka", p, new Vector2(right, -108f), gridWidth);
            ItemSlotView bagTemplate = ShopSlot(bagGrid);

            // Dół: zniżka z Handlu, komunikat, podpowiedź, zamknięcie
            Text priceInfo = Txt("Ceny", p, "", 15, TextAnchor.MiddleLeft, UiColors.Text, false);
            Place(priceInfo.rectTransform, topLeft, new Vector2(944f, 24f), new Vector2(28f, -566f));
            Text status = Txt("Komunikat", p, "", 17, TextAnchor.MiddleLeft, UiColors.Text, true);
            Place(status.rectTransform, topLeft, new Vector2(944f, 26f), new Vector2(28f, -594f));
            Text hint = Txt("Podpowiedz", p, "LPM albo przeciągnięcie na drugą stronę: kup / sprzedaj jedną sztukę   •   < >: inna postać", 14, TextAnchor.MiddleLeft, UiColors.TextDim, false);
            Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(700f, 24f), new Vector2(28f, 32f));
            Button close = Btn("Zamknij", p, "Zamknij (Esc)", new Vector2(1f, 0f), new Vector2(220f, 46f), new Vector2(-24f, 20f), 18);

            Ref(window, "panel", panel.gameObject);
            Ref(window, "titleText", title);
            Ref(window, "merchantGoldText", merchantGold);
            Ref(window, "partyGoldText", partyGold);
            Ref(window, "traderText", trader);
            Ref(window, "priceInfoText", priceInfo);
            Ref(window, "statusText", status);
            Ref(window, "prevButton", prev);
            Ref(window, "nextButton", next);
            Ref(window, "closeButton", close);
            Ref(window, "stockGrid", stockGrid);
            Ref(window, "stockTemplate", stockTemplate);
            Ref(window, "bagGrid", bagGrid);
            Ref(window, "bagTemplate", bagTemplate);
        }

        /// Siatka 6 kolumn z miejscem na cenę pod każdym slotem.
        private static RectTransform ShopGrid(string name, Transform parent, Vector2 topLeft, float width)
        {
            RectTransform grid = Rect(name, parent);
            Place(grid, new Vector2(0f, 1f), new Vector2(width, 440f), topLeft);
            var layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(64f, 64f);
            layout.spacing = new Vector2(8f, 24f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 6;
            return grid;
        }

        private static ItemSlotView ShopSlot(RectTransform grid)
        {
            ItemSlotView slot = MakeItemSlot("SzablonSlotu", grid, 64f);
            Text price = Txt("Cena", slot.transform, "", 14, TextAnchor.UpperCenter, UiColors.Gold, true);
            RectTransform rt = price.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(76f, 20f);
            rt.anchoredPosition = new Vector2(0f, -1f);
            price.horizontalOverflow = HorizontalWrapMode.Overflow;
            Shadow(price);
            Ref(slot, "priceText", price);
            return slot;
        }

        private static void BuildJournal(Transform ui, Button openButton)
        {
            GameObject canvas = MakeCanvas("DziennikCanvas", ui, 12);
            QuestLogUi journal = canvas.AddComponent<QuestLogUi>();

            Image panel = Img("Panel", canvas.transform, PanelTint, new Vector2(820f, 640f), Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(panel, _s.Panel);
            panel.raycastTarget = true;
            Text title = Txt("Tytul", panel.transform, "Dziennik zadań", 28, TextAnchor.MiddleLeft, UiColors.Gold, true);
            Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(500f, 40f), new Vector2(28f, -20f));
            Shadow(title);
            Button close = Btn("Zamknij", panel.transform, "X", new Vector2(1f, 1f), new Vector2(44f, 44f), new Vector2(-22f, -22f), 22);
            Text body = Txt("Tresc", panel.transform, "", 18, TextAnchor.UpperLeft, UiColors.Text, false);
            Stretch(body.rectTransform, 28f, 28f, 28f, 80f);

            Ref(journal, "panel", panel.gameObject);
            Ref(journal, "bodyText", body);
            Ref(journal, "openButton", openButton);
            Ref(journal, "closeButton", close);
        }

        private static void BuildPause(Transform ui, Button openButton)
        {
            GameObject canvas = MakeCanvas("PauzaCanvas", ui, 40);
            PauseMenu pause = canvas.AddComponent<PauseMenu>();

            Image dim = Img("Panel", canvas.transform, new Color(0f, 0f, 0f, 0.88f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(dim.rectTransform, 0f, 0f, 0f, 0f);
            dim.raycastTarget = true;

            Image box = Img("Okno", dim.transform, PanelTint, new Vector2(440f, 420f), Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(box, _s.Panel);
            Text title = Txt("Tytul", box.transform, "Pauza", 34, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(400f, 50f), new Vector2(0f, -24f));
            Shadow(title);

            Button resume = Btn("Wznow", box.transform, "Wznów (Esc)", new Vector2(0.5f, 1f), new Vector2(320f, 50f), new Vector2(0f, -100f), 20);
            Button help = Btn("Sterowanie", box.transform, "Sterowanie", new Vector2(0.5f, 1f), new Vector2(320f, 50f), new Vector2(0f, -164f), 20);
            Button restart = Btn("Restart", box.transform, "Zacznij od nowa", new Vector2(0.5f, 1f), new Vector2(320f, 50f), new Vector2(0f, -228f), 20);
            Button quit = Btn("Wyjdz", box.transform, "Wyjdź z gry", new Vector2(0.5f, 1f), new Vector2(320f, 50f), new Vector2(0f, -292f), 20);

            Image helpPanel = Img("Pomoc", dim.transform, PanelTint, new Vector2(900f, 660f), Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(helpPanel, _s.Panel);
            Text helpTitle = Txt("Tytul", helpPanel.transform, "Sterowanie", 30, TextAnchor.MiddleLeft, UiColors.Gold, true);
            Place(helpTitle.rectTransform, new Vector2(0f, 1f), new Vector2(500f, 44f), new Vector2(30f, -20f));
            Text helpText = Txt("Tresc", helpPanel.transform, string.Format(HelpTemplate, _sceneHint), 18, TextAnchor.UpperLeft, UiColors.Text, false);
            Stretch(helpText.rectTransform, 30f, 84f, 30f, 76f);
            Button back = Btn("Wroc", helpPanel.transform, "Wróć", new Vector2(0.5f, 0f), new Vector2(240f, 48f), new Vector2(0f, 22f), 20);

            Ref(pause, "panel", dim.gameObject);
            Ref(pause, "helpPanel", helpPanel.gameObject);
            Ref(pause, "resumeButton", resume);
            Ref(pause, "helpButton", help);
            Ref(pause, "helpBackButton", back);
            Ref(pause, "restartButton", restart);
            Ref(pause, "quitButton", quit);
            Ref(pause, "openButton", openButton);
        }

        private const string HelpTemplate =
            "<b><color=#f2cc73>Eksploracja</color></b>\n" +
            "LPM: ruch, rozmowa, skrzynie, przedmioty. Klik na wroga: walka.\n" +
            "Klik na innego bohatera (w świecie albo na portrecie): sterujesz nim, kamera przechodzi do niego.\n" +
            "Podwójny klik na portret: ekwipunek. Strzałki / środkowy przycisk: kamera, F: powrót, kółko: zoom.\n" +
            "I: ekwipunek,  J: dziennik,  R: odpoczynek,  1-9: hotbar,  Esc: menu\n\n" +
            "<b><color=#f2cc73>Ekwipunek i awans</color></b>\n" +
            "Przeciągnij przedmiot (przytrzymaj LPM): między slotami plecaka, na slot postaci albo na portret innego bohatera.\n" +
            "Złoty wykrzyknik przy portrecie = awans. Klik: karta postaci, plusy przy cechach, potem przy umiejętnościach.\n" +
            "{0}\n\n" +
            "<b><color=#f2cc73>Walka</color></b>\n" +
            "3 akcje na turę. Klik na pole: ruch.  Klik na wroga: atak.  PPM / Esc: anuluj.  Spacja: koniec tury.\n" +
            "Najedź na wroga: premia (zielona) albo kara (czerwona) do trafienia.\n\n" +
            "<b><color=#f2cc73>Zasady</color></b>\n" +
            "Atak: k20 + opanowanie + cecha - KP celu - zmęczenie (każdy kolejny atak w turze: -5).\n" +
            "Pasek ładuje się do wyniku (20 = ok. 1,6 s, 1 = od razu)\n" +
            "i wskazuje przedział obrażeń na skali broni 1-20. Kryt podwaja kości obrażeń.";
        // =================================================================== efekty, podpowiedzi, baner

        private static void BuildFx(Transform ui)
        {
            GameObject canvas = MakeCanvas("FxCanvas", ui, 30);
            Object.DestroyImmediate(canvas.GetComponent<GraphicRaycaster>());

            RectTransform layer = Rect("Napisy", canvas.transform);
            Stretch(layer, 0f, 0f, 0f, 0f);

            Text banner = Txt("Baner", canvas.transform, "", 44, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Place(banner.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1500f, 80f), new Vector2(0f, 210f));
            AddOutline(banner, new Color(0f, 0f, 0f, 0.9f), 3f);

            Fx fx = canvas.AddComponent<Fx>();
            Ref(fx, "popupLayer", layer);
            Ref(fx, "bannerText", banner);

            // Baner nazwy pod kursorem (góra ekranu)
            RectTransform hover = Rect("BanerNazwy", canvas.transform);
            Place(hover, new Vector2(0.5f, 1f), new Vector2(640f, 92f), new Vector2(0f, -26f));
            Image ornLeft = Img("OzdobnikLewy", hover, Color.white, new Vector2(96f, 32f), new Vector2(-250f, -6f), new Vector2(0.5f, 1f));
            ornLeft.sprite = _s.Ornament;
            Image ornRight = Img("OzdobnikPrawy", hover, Color.white, new Vector2(96f, 32f), new Vector2(250f, -6f), new Vector2(0.5f, 1f));
            ornRight.sprite = _s.Ornament;
            ornRight.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            Text hoverTitle = Txt("Nazwa", hover, "", 26, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Place(hoverTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(400f, 36f), new Vector2(0f, 0f));
            Shadow(hoverTitle);
            Text hoverSub = Txt("Opis", hover, "", 16, TextAnchor.MiddleCenter, UiColors.TextDim, false);
            Place(hoverSub.rectTransform, new Vector2(0.5f, 1f), new Vector2(600f, 22f), new Vector2(0f, -36f));
            Shadow(hoverSub);
            Image hpBack = Img("PasekHP", hover, BarBack, new Vector2(300f, 14f), new Vector2(0f, -64f), new Vector2(0.5f, 1f));
            Image hpFill = Img("Wypelnienie", hpBack.transform, UiColors.Hp, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(hpFill.rectTransform, 1f, 1f, 1f, 1f);
            Text hpText = Txt("HP", hpBack.transform, "", 12, TextAnchor.MiddleCenter, UiColors.Text, true);
            Stretch(hpText.rectTransform, 0f, 0f, 0f, 0f);
            Shadow(hpText);

            HoverBanner hoverBanner = canvas.AddComponent<HoverBanner>();
            Ref(hoverBanner, "root", hover);
            Ref(hoverBanner, "titleText", hoverTitle);
            Ref(hoverBanner, "subtitleText", hoverSub);
            Ref(hoverBanner, "hpBar", hpBack.gameObject);
            Ref(hoverBanner, "hpFill", hpFill);
            Ref(hoverBanner, "hpText", hpText);

            // Podpowiedź przy kursorze (rozmiar dopasowuje się do tekstu)
            Image tip = Img("Podpowiedz", canvas.transform, PanelTint, new Vector2(380f, 100f), Vector2.zero, new Vector2(0.5f, 0.5f));
            Sliced(tip, _s.Panel);
            tip.rectTransform.pivot = new Vector2(0f, 0f);
            var tipLayout = tip.gameObject.AddComponent<VerticalLayoutGroup>();
            tipLayout.padding = new RectOffset(16, 16, 12, 14);
            tipLayout.spacing = 6f;
            tipLayout.childControlWidth = true;
            tipLayout.childControlHeight = true;
            tipLayout.childForceExpandWidth = true;
            tipLayout.childForceExpandHeight = false;
            var fitter = tip.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            Image accent = Img("Belka", tip.transform, UiColors.Gold, new Vector2(340f, 3f), Vector2.zero, new Vector2(0.5f, 0.5f));
            Le(accent.gameObject, 340f, 3f);
            Text tipTitle = Txt("Tytul", tip.transform, "", 20, TextAnchor.UpperLeft, UiColors.Text, true);
            tipTitle.verticalOverflow = VerticalWrapMode.Overflow;
            Text tipBody = Txt("Tresc", tip.transform, "", 16, TextAnchor.UpperLeft, UiColors.Text, false);
            tipBody.verticalOverflow = VerticalWrapMode.Overflow;

            TooltipPanel tooltip = canvas.AddComponent<TooltipPanel>();
            Ref(tooltip, "panel", tip.rectTransform);
            Ref(tooltip, "titleText", tipTitle);
            Ref(tooltip, "bodyText", tipBody);
            Ref(tooltip, "accent", accent);

            // Ikona przeciąganego przedmiotu (aktywna w scenie, sama się chowa w Awake)
            Image ghost = Img("PrzeciaganyPrzedmiot", canvas.transform, Color.white, new Vector2(56f, 56f), Vector2.zero, new Vector2(0.5f, 0.5f));
            ghost.raycastTarget = false;
            ghost.preserveAspect = true;
            ghost.gameObject.AddComponent<DragGhost>();

            canvas.AddComponent<CursorController>();
        }

        // =================================================================== pomocnicze UI

        private static GameObject MakeCanvas(string name, Transform parent, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return go;
        }

        private static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static Image Img(string name, Transform parent, Color color, Vector2 size, Vector2 pos, Vector2 anchor)
        {
            RectTransform rt = Rect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            Place(rt, anchor, size, pos);
            return image;
        }

        private static void Sliced(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
        }

        private static Text Txt(string name, Transform parent, string value, int size, TextAnchor alignment, Color color, bool bold)
        {
            RectTransform rt = Rect(name, parent);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = UiFont;
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (bold) text.fontStyle = FontStyle.Bold;
            Place(rt, new Vector2(0.5f, 0.5f), new Vector2(240f, 40f), Vector2.zero);
            return text;
        }

        private static void Shadow(Graphic graphic)
        {
            AddOutline(graphic, new Color(0f, 0f, 0f, 0.85f), 1.5f);
        }

        private static void AddOutline(Graphic graphic, Color color, float distance)
        {
            var outline = graphic.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(distance, -distance);
        }

        /// Kolory przycisku: przygaszony w spoczynku, pełny po najechaniu (mnożnik nie może przekroczyć 1).
        private static void Tint(Button button)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            colors.pressedColor = new Color(0.6f, 0.6f, 0.6f, 1f);
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
        }

        private static Button Btn(string name, Transform parent, string label, Vector2 anchor, Vector2 size, Vector2 pos, int fontSize)
        {
            Image image = Img(name, parent, ButtonColor, size, pos, anchor);
            Sliced(image, _s.Slot);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Tint(button);

            Text text = Txt("Etykieta", image.transform, label, fontSize, TextAnchor.MiddleCenter, UiColors.Text, false);
            Stretch(text.rectTransform, 8f, 2f, 8f, 2f);
            Shadow(text);
            return button;
        }

        /// Okrągły przycisk z ikoną i złotą obwódką (obwódka rozjaśnia się po najechaniu).
        private static Button RoundButton(string name, Transform parent, string iconKey, Vector2 anchor, float size, Vector2 pos, string title, string body)
        {
            Image back = Img(name, parent, RoundColor, new Vector2(size, size), pos, anchor);
            back.sprite = _s.Circle;
            back.raycastTarget = true;
            Image icon = Img("Ikona", back.transform, Color.white, new Vector2(size * 0.62f, size * 0.62f), Vector2.zero, new Vector2(0.5f, 0.5f));
            icon.sprite = _s.Icon(iconKey);
            icon.preserveAspect = true;
            Image ring = Img("Obwodka", back.transform, Color.white, new Vector2(size + 10f, size + 10f), Vector2.zero, new Vector2(0.5f, 0.5f));
            ring.sprite = _s.RingGold;
            ring.raycastTarget = true;

            Button button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = ring;
            Tint(button);

            if (!string.IsNullOrEmpty(title))
            {
                HoverTooltip tip = back.gameObject.AddComponent<HoverTooltip>();
                Str(tip, "title", title);
                Str(tip, "body", body ?? "");
            }
            return button;
        }

        /// Mały okrągły przycisk z napisem (zoom minimapy), ustawiony środkiem w punkcie.
        private static Button SmallRound(string name, Transform parent, string label, Vector2 center)
        {
            Image back = Img(name, parent, RoundColor, new Vector2(30f, 30f), Vector2.zero, new Vector2(0.5f, 1f));
            back.sprite = _s.Circle;
            back.raycastTarget = true;
            CenterAt(back.rectTransform, new Vector2(0.5f, 1f), center);
            Image ring = Img("Obwodka", back.transform, Color.white, new Vector2(38f, 38f), Vector2.zero, new Vector2(0.5f, 0.5f));
            ring.sprite = _s.RingGold;
            ring.raycastTarget = true;
            Text text = Txt("Etykieta", back.transform, label, 20, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Stretch(text.rectTransform, 0f, 0f, 0f, 2f);

            Button button = back.gameObject.AddComponent<Button>();
            button.targetGraphic = ring;
            Tint(button);
            return button;
        }

        private static InputField MakeInputField(string name, Transform parent, string placeholder, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            Image back = Img(name, parent, new Color(0.2f, 0.17f, 0.13f, 1f), size, pos, anchor);
            Sliced(back, _s.Slot);
            back.raycastTarget = true;

            Text text = Txt("Tekst", back.transform, "", 16, TextAnchor.MiddleLeft, UiColors.Text, false);
            text.supportRichText = false;
            Stretch(text.rectTransform, 10f, 2f, 10f, 2f);
            Text hint = Txt("Podpowiedz", back.transform, placeholder, 16, TextAnchor.MiddleLeft, UiColors.TextDim, false);
            hint.fontStyle = FontStyle.Italic;
            Stretch(hint.rectTransform, 10f, 2f, 10f, 2f);

            InputField field = back.gameObject.AddComponent<InputField>();
            field.targetGraphic = back;
            field.textComponent = text;
            field.placeholder = hint;
            field.lineType = InputField.LineType.SingleLine;
            return field;
        }

        private static LayoutElement Le(GameObject go, float width, float height)
        {
            var element = go.GetComponent<LayoutElement>();
            if (element == null) element = go.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = height;
            return element;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 size, Vector2 pos)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
        }

        /// Kotwica w `anchor`, środek elementu w punkcie `center` (względem kotwicy).
        private static void CenterAt(RectTransform rt, Vector2 anchor, Vector2 center)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = center;
        }

        /// Rozciąga element na cały rodzic z odstępami od lewej, dołu, prawej i góry.
        private static void Stretch(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        // =================================================================== serializacja pól

        private static SerializedProperty Prop(SerializedObject so, Object target, string property)
        {
            SerializedProperty p = so.FindProperty(property);
            if (p == null) Debug.LogError($"Brak pola '{property}' w {target.GetType().Name}");
            return p;
        }

        public static void Ref(Object target, string property, Object value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = Prop(so, target, property);
            if (p == null) return;
            if (value == null) Debug.LogError($"Puste odwołanie '{property}' w {target.GetType().Name}");
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void RefArray(Object target, string property, Object[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = Prop(so, target, property);
            if (p == null) return;
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] == null) Debug.LogError($"Puste odwołanie '{property}[{i}]' w {target.GetType().Name}");
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Int(Object target, string property, int value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = Prop(so, target, property);
            if (p == null) return;
            p.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Flt(Object target, string property, float value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = Prop(so, target, property);
            if (p == null) return;
            p.floatValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Bool(Object target, string property, bool value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = Prop(so, target, property);
            if (p == null) return;
            p.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Str(Object target, string property, string value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = Prop(so, target, property);
            if (p == null) return;
            p.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void StrArray(Object target, string property, string[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = Prop(so, target, property);
            if (p == null) return;
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void IntArray(Object target, string property, int[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = Prop(so, target, property);
            if (p == null) return;
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).intValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void FltArray(Object target, string property, float[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = Prop(so, target, property);
            if (p == null) return;
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).floatValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void BoolArray(Object target, string property, bool[] values)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = Prop(so, target, property);
            if (p == null) return;
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).boolValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetColor(Object target, string property, Color value)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = Prop(so, target, property);
            if (p == null) return;
            p.colorValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
