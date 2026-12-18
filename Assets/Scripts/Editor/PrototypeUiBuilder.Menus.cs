using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using RPG.Gameplay;
using RPG.Rules;
using RPG.UI;

namespace RPG.EditorTools
{
    /// Ekrany poza mapą: kreator postaci i scenka komiksowa (zaślepka).
    public static partial class PrototypeUiBuilder
    {
        private const string ScreensFolder = "Assets/Generated/Ekrany/";

        // =================================================================== kreator

        public static void BuildCreator()
        {
            _s = CreateSprites(null);
            Transform ui = new GameObject("UI").transform;
            AddEventSystem(ui);

            GameObject canvas = MakeCanvas("KreatorCanvas", ui, 0);
            FitWhole(canvas);
            Transform root = canvas.transform;
            Backdrop(root, GeneratedArt.ImportedUi(ScreensFolder + "kreator.png"), 0.55f);

            Text title = Txt("Tytul", root, "Nowa postać", 50, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(900f, 70f), new Vector2(0f, -40f));
            Shadow(title);
            Text subtitle = Txt("Podtytul", root, "Wybierz klasę, nadaj imię, rozdaj cechy i umiejętności", 22, TextAnchor.MiddleCenter, UiColors.Text, false);
            Place(subtitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(900f, 34f), new Vector2(0f, -108f));
            Shadow(subtitle);

            const float panelY = -25f, panelH = 770f;

            // Kolumna 1: klasy
            RectTransform left = Panel("Klasy", root, new Vector2(-735f, panelY), new Vector2(390f, panelH));
            Header(left, "Klasa", -24f);
            var classButtons = new Button[HeroClasses.All.Length];
            for (int i = 0; i < classButtons.Length; i++)
            {
                classButtons[i] = Btn("Klasa_" + HeroClasses.All[i].Id, left, HeroClasses.All[i].Name, new Vector2(0.5f, 1f),
                    new Vector2(330f, 40f), new Vector2(0f, -76f - i * 45f), 21);
            }
            Text classTitle = Txt("NazwaKlasy", left, "", 28, TextAnchor.MiddleLeft, UiColors.Gold, true);
            Place(classTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(330f, 36f), new Vector2(0f, -400f));
            Shadow(classTitle);
            Text classDescription = Txt("OpisKlasy", left, "", 16, TextAnchor.UpperLeft, UiColors.Text, false);
            Place(classDescription.rectTransform, new Vector2(0.5f, 1f), new Vector2(340f, 320f), new Vector2(0f, -440f));

            // Kolumna 2: imię i cechy
            RectTransform center = Panel("Cechy", root, new Vector2(-280f, panelY), new Vector2(500f, panelH));
            Header(center, "Imię", -24f);
            InputField nameField = MakeInputField("Imie", center, "Wpisz imię bohatera...", new Vector2(0.5f, 1f), new Vector2(440f, 50f), new Vector2(0f, -76f));
            nameField.textComponent.fontSize = 22;
            ((Text)nameField.placeholder).fontSize = 22;
            nameField.characterLimit = 20;

            Header(center, "Cechy", -156f);
            Text points = Txt("Punkty", center, "", 22, TextAnchor.MiddleCenter, UiColors.Text, false);
            Place(points.rectTransform, new Vector2(0.5f, 1f), new Vector2(440f, 32f), new Vector2(0f, -204f));

            var values = new Text[Traits.Count];
            var minus = new Button[Traits.Count];
            var plus = new Button[Traits.Count];
            for (int i = 0; i < Traits.Count; i++)
            {
                float y = -246f - i * 82f;
                Image row = Img("Cecha_" + i, center, new Color(0f, 0f, 0f, 0.28f), new Vector2(460f, 72f), new Vector2(0f, y), new Vector2(0.5f, 1f));
                Text name = Txt("Nazwa", row.transform, Traits.Names[i], 25, TextAnchor.MiddleLeft, UiColors.Gold, true);
                Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(280f, 34f), new Vector2(14f, -4f));
                Shadow(name);
                Text about = Txt("Opis", row.transform, Traits.Descriptions[i], 15, TextAnchor.UpperLeft, UiColors.TextDim, false);
                Place(about.rectTransform, new Vector2(0f, 1f), new Vector2(290f, 34f), new Vector2(14f, -38f));

                minus[i] = Btn("Minus", row.transform, "-", new Vector2(1f, 0.5f), new Vector2(44f, 44f), new Vector2(-116f, 0f), 30);
                values[i] = Txt("Wartosc", row.transform, "0", 32, TextAnchor.MiddleCenter, UiColors.Text, true);
                Place(values[i].rectTransform, new Vector2(1f, 0.5f), new Vector2(48f, 44f), new Vector2(-66f, 0f));
                Shadow(values[i]);
                plus[i] = Btn("Plus", row.transform, "+", new Vector2(1f, 0.5f), new Vector2(44f, 44f), new Vector2(-14f, 0f), 30);
            }

            Text rule = Txt("Zasada", center, $"Każda cecha od {HeroClasses.MinTrait} do {HeroClasses.MaxTrait}. Na każdym poziomie dostaniesz 2 nowe punkty.",
                15, TextAnchor.MiddleCenter, UiColors.TextDim, false);
            Place(rule.rectTransform, new Vector2(0.5f, 0f), new Vector2(460f, 26f), new Vector2(0f, 82f));
            Button suggest = Btn("Sugerowane", center, "Rozkład sugerowany", new Vector2(0.5f, 0f), new Vector2(250f, 48f), new Vector2(-100f, 24f), 19);
            Button reset = Btn("Wyzeruj", center, "Wyzeruj", new Vector2(0.5f, 0f), new Vector2(170f, 48f), new Vector2(130f, 24f), 19);

            // Kolumna 3: umiejętności (wszystkie, pogrupowane według cech)
            RectTransform skillsPanel = Panel("Umiejetnosci", root, new Vector2(245f, panelY), new Vector2(530f, panelH));
            Header(skillsPanel, "Umiejętności", -24f);
            int skillCount = Traits.SkillCount;
            var groupHeaders = new Text[Traits.Count];
            var rows = new Graphic[skillCount];
            var skillNames = new Text[skillCount];
            var skillValues = new Text[skillCount];
            var skillMinus = new Button[skillCount];
            var skillPlus = new Button[skillCount];
            float sy = -84f;
            int k = 0;
            for (int t = 0; t < Traits.Count; t++)
            {
                groupHeaders[t] = Txt("Grupa_" + t, skillsPanel, Traits.Names[t], 18, TextAnchor.MiddleLeft, UiColors.Gold, false);
                Place(groupHeaders[t].rectTransform, new Vector2(0.5f, 1f), new Vector2(470f, 24f), new Vector2(0f, sy));
                Shadow(groupHeaders[t]);
                sy -= 25f;
                foreach (string skill in Traits.Skills[t])
                {
                    Image row = Img("Umiejetnosc_" + k, skillsPanel, new Color(0f, 0f, 0f, 0.22f), new Vector2(470f, 19f), new Vector2(0f, sy), new Vector2(0.5f, 1f));
                    row.raycastTarget = true;
                    rows[k] = row;
                    skillNames[k] = Txt("Nazwa", row.transform, skill, 17, TextAnchor.MiddleLeft, UiColors.Text, false);
                    Place(skillNames[k].rectTransform, new Vector2(0f, 0.5f), new Vector2(300f, 22f), new Vector2(24f, 0f));
                    skillNames[k].raycastTarget = false;
                    skillMinus[k] = Btn("Minus", row.transform, "-", new Vector2(1f, 0.5f), new Vector2(28f, 18f), new Vector2(-86f, 0f), 18);
                    skillValues[k] = Txt("Wartosc", row.transform, "0", 18, TextAnchor.MiddleCenter, UiColors.Text, true);
                    Place(skillValues[k].rectTransform, new Vector2(1f, 0.5f), new Vector2(34f, 22f), new Vector2(-50f, 0f));
                    skillValues[k].raycastTarget = false;
                    skillPlus[k] = Btn("Plus", row.transform, "+", new Vector2(1f, 0.5f), new Vector2(28f, 18f), new Vector2(-14f, 0f), 18);
                    TinyLabel(skillMinus[k]);
                    TinyLabel(skillPlus[k]);
                    sy -= 20f;
                    k++;
                }
                sy -= 4f;
            }

            // Kolumna 4: podsumowanie i drużyna
            RectTransform right = Panel("Podsumowanie", root, new Vector2(735f, panelY), new Vector2(410f, panelH));
            Header(right, "Twój bohater", -24f);
            Text summary = Txt("Opis", right, "", 18, TextAnchor.UpperLeft, UiColors.Text, false);
            Place(summary.rectTransform, new Vector2(0.5f, 1f), new Vector2(350f, 330f), new Vector2(0f, -70f));
            // Opis umiejętności pod kursorem (w kolumnie bohatera, bo umiejętności zajmują całą wysokość)
            Image descBox = Img("OpisUmiejetnosci", right, new Color(0f, 0f, 0f, 0.35f), new Vector2(360f, 135f), new Vector2(0f, -412f), new Vector2(0.5f, 1f));
            Text skillDescription = Txt("Tekst", descBox.transform, "", 16, TextAnchor.UpperLeft, UiColors.Text, false);
            Stretch(skillDescription.rectTransform, 10f, 6f, 10f, 6f);
            Header(right, "Drużyna", -560f);
            Text companions = Txt("Towarzysze", right,
                "Od początku idą z tobą:\n<b>Brenn</b>, wojownik z mieczem i hełmem,\n<b>Sylwa</b>, magini z Magicznym pociskiem.",
                18, TextAnchor.UpperLeft, UiColors.Text, false);
            Place(companions.rectTransform, new Vector2(0.5f, 1f), new Vector2(350f, 120f), new Vector2(0f, -606f));

            // Dół: start
            Button start = Btn("Start", root, "Rozpocznij przygodę", new Vector2(0.5f, 0f), new Vector2(440f, 72f), new Vector2(0f, 30f), 30);
            ((Image)start.targetGraphic).color = new Color(0.55f, 0.4f, 0.18f, 1f);
            Text warning = Txt("Ostrzezenie", root, "", 22, TextAnchor.MiddleCenter, UiColors.Failure, true);
            Place(warning.rectTransform, new Vector2(0.5f, 0f), new Vector2(900f, 32f), new Vector2(0f, 106f));
            Shadow(warning);

            // Stary komponent Text nie rysuje NIC, gdy wiersz nie mieści się w wysokości pola (np. przy małym oknie gry)
            foreach (Text t in canvas.GetComponentsInChildren<Text>(true)) t.verticalOverflow = VerticalWrapMode.Overflow;

            CharacterCreator creator = canvas.AddComponent<CharacterCreator>();
            Ref(creator, "nameField", nameField);
            RefArray(creator, "classButtons", classButtons.Cast<Object>().ToArray());
            Ref(creator, "classTitle", classTitle);
            Ref(creator, "classDescription", classDescription);
            RefArray(creator, "traitValues", values.Cast<Object>().ToArray());
            RefArray(creator, "traitMinus", minus.Cast<Object>().ToArray());
            RefArray(creator, "traitPlus", plus.Cast<Object>().ToArray());
            Ref(creator, "pointsText", points);
            RefArray(creator, "skillGroupHeaders", groupHeaders.Cast<Object>().ToArray());
            RefArray(creator, "skillRows", rows.Cast<Object>().ToArray());
            RefArray(creator, "skillNames", skillNames.Cast<Object>().ToArray());
            RefArray(creator, "skillValues", skillValues.Cast<Object>().ToArray());
            RefArray(creator, "skillMinus", skillMinus.Cast<Object>().ToArray());
            RefArray(creator, "skillPlus", skillPlus.Cast<Object>().ToArray());
            Ref(creator, "skillDescription", skillDescription);
            Ref(creator, "summaryText", summary);
            Ref(creator, "suggestButton", suggest);
            Ref(creator, "resetButton", reset);
            Ref(creator, "startButton", start);
            Ref(creator, "warningText", warning);
        }

        // =================================================================== komiks

        /// Jeden krok scenki wstępu.
        private struct IntroStep
        {
            public CanvasGroup Group;
            public int Page;
            public float Duration;
            public bool Flash;
            public ComicScreen.StepSound Sound;
        }

        public static void BuildComic()
        {
            _s = CreateSprites(null);
            Transform ui = new GameObject("UI").transform;
            AddEventSystem(ui);

            GameObject canvas = MakeCanvas("KomiksCanvas", ui, 0);
            FitWhole(canvas);
            Transform root = canvas.transform;
            Image back = Img("Tlo", root, new Color(0.02f, 0.02f, 0.025f, 1f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(back.rectTransform, 0f, 0f, 0f, 0f);
            back.rectTransform.sizeDelta = new Vector2(400f, 400f); // poza krawędzie przy innych proporcjach
            var steps = new System.Collections.Generic.List<IntroStep>();

            // Strona 0: cytat
            CanvasGroup quote = TextCard(root, "Cytat",
                "„Trzy małe świnki wybudowały domy w obawie przed wilkiem. Jeden ze słomy, drugi z drewna, a trzeci z kamienia. " +
                "Gdy nadszedł wilk, skryły się w murowanym domku i czuły się tam bezpiecznie...\n\nale nie wiedziały, że wilk...”",
                36, new Color(0.86f, 0.8f, 0.68f, 1f), "stara bajka");
            steps.Add(new IntroStep { Group = quote, Page = 0, Duration = 12f });

            // Strona 1: trzy kadry
            Vector2[] positions = { new Vector2(-462f, 6f), new Vector2(462f, 220f), new Vector2(462f, -208f) };
            Vector2[] sizes = { new Vector2(880f, 846f), new Vector2(880f, 418f), new Vector2(880f, 418f) };
            string[] arts = { "komiks_1", "komiks_burza", "komiks_bestia" };
            string[] captions =
            {
                "Krukawy Las. Szlak kupiecki wiódł przez knieje, o których w każdej karczmie szeptano złe rzeczy. Tej nocy niebo nagle poczerniało.",
                "Piorun trafił w stary dąb. Płonący pień runął na drogę i odciął nas od reszty karawany.",
                "Z mroku wyszło COŚ. Ogromny, czarny kształt, szybszy niż cokolwiek żywego. Widzieliśmy tylko żółte oczy."
            };
            ComicScreen.StepSound[] sounds = { ComicScreen.StepSound.None, ComicScreen.StepSound.Thunder, ComicScreen.StepSound.Roar };
            for (int i = 0; i < arts.Length; i++)
            {
                CanvasGroup panel = ComicPanel(root, "Kadr_" + (i + 1), arts[i], captions[i], sizes[i], positions[i]);
                steps.Add(new IntroStep { Group = panel, Page = 1, Duration = 8f, Flash = i == 1, Sound = sounds[i] });
            }

            // Strona 2: atak
            CanvasGroup blackout = TextCard(root, "Atak", "Błysk bólu.\nSmak krwi.\nCiemność.", 46, new Color(0.85f, 0.25f, 0.2f, 1f), null);
            steps.Add(new IntroStep { Group = blackout, Page = 2, Duration = 5f, Flash = true, Sound = ComicScreen.StepSound.Hit });

            // Strona 3: przebudzenie
            CanvasGroup awake = ComicPanel(root, "Przebudzenie", "komiks_przebudzenie",
                "Budzicie się w błocie, obolali i poranieni. Burza wciąż trwa. Bestii nie ma... W oddali, między drzewami, migoczą światła wioski.",
                new Vector2(1500f, 800f), new Vector2(0f, 20f));
            steps.Add(new IntroStep { Group = awake, Page = 3, Duration = 12f });

            Image flash = Img("Blysk", root, new Color(1f, 1f, 1f, 0f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(flash.rectTransform, -400f, -400f, -400f, -400f);
            flash.raycastTarget = false;

            Button next = Btn("Dalej", root, "Dalej", new Vector2(1f, 0f), new Vector2(320f, 64f), new Vector2(-40f, 24f), 26);
            ((Image)next.targetGraphic).color = new Color(0.55f, 0.4f, 0.18f, 1f);
            Button skip = Btn("Pomin", root, "Pomiń (Esc)", new Vector2(0f, 0f), new Vector2(220f, 50f), new Vector2(40f, 30f), 20);
            Text hint = Txt("Podpowiedz", root, "Klik albo spacja: dalej", 16, TextAnchor.MiddleCenter, UiColors.TextDim, false);
            Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(600f, 26f), new Vector2(0f, 40f));

            ComicScreen comic = canvas.AddComponent<ComicScreen>();
            RefArray(comic, "panels", steps.Select(st => (Object)st.Group).ToArray());
            IntArray(comic, "pages", steps.Select(st => st.Page).ToArray());
            FltArray(comic, "durations", steps.Select(st => st.Duration).ToArray());
            BoolArray(comic, "flashes", steps.Select(st => st.Flash).ToArray());
            IntArray(comic, "sounds", steps.Select(st => (int)st.Sound).ToArray());
            Ref(comic, "flash", flash);
            Ref(comic, "nextButton", next);
            Ref(comic, "nextLabel", next.GetComponentInChildren<Text>());
            Ref(comic, "skipButton", skip);
        }

        /// Plansza z samym tekstem na czarnym tle (cytat, zaciemnienie).
        private static CanvasGroup TextCard(Transform root, string name, string body, int size, Color color, string signature)
        {
            RectTransform card = Rect(name, root);
            Stretch(card, 0f, 0f, 0f, 0f);
            CanvasGroup group = card.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Text text = Txt("Tekst", card, body, size, TextAnchor.MiddleCenter, color, false);
            text.fontStyle = FontStyle.Italic;
            text.lineSpacing = 1.15f;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1300f, 600f), new Vector2(0f, 30f));
            Shadow(text);
            if (!string.IsNullOrEmpty(signature))
            {
                Text sign = Txt("Podpis", card, "— " + signature, 24, TextAnchor.MiddleRight, UiColors.TextDim, false);
                sign.fontStyle = FontStyle.Italic;
                Place(sign.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1300f, 40f), new Vector2(0f, -300f));
            }
            return group;
        }

        /// Kadr komiksu: rama, obraz przycięty do okna i podpis w ramce.
        private static CanvasGroup ComicPanel(Transform root, string name, string art, string caption, Vector2 size, Vector2 position)
        {
            Image frame = Img(name, root, new Color(0.92f, 0.88f, 0.8f, 1f), size, position, new Vector2(0.5f, 0.5f));
            CanvasGroup group = frame.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            RectTransform window = Rect("Okno", frame.transform);
            Stretch(window, 8f, 8f, 8f, 8f);
            window.gameObject.AddComponent<RectMask2D>();
            Image fill = Img("Wypelnienie", window, new Color(0.1f, 0.1f, 0.12f, 1f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(fill.rectTransform, 0f, 0f, 0f, 0f);

            Sprite sprite = GeneratedArt.ImportedUi($"{ScreensFolder}{art}.png");
            if (sprite != null)
            {
                // Obraz wypełnia kadr (nadmiar przycina maska)
                float side = Mathf.Max(size.x, size.y) - 16f;
                float aspect = sprite.rect.width / sprite.rect.height;
                Image picture = Img("Obraz", window, Color.white, new Vector2(side, side / aspect), Vector2.zero, new Vector2(0.5f, 0.5f));
                picture.sprite = sprite;
            }

            Image captionBox = Img("Podpis", frame.transform, new Color(0.95f, 0.9f, 0.72f, 0.96f), new Vector2(Mathf.Min(size.x * 0.62f, 760f), 96f),
                new Vector2(18f, 18f), new Vector2(0f, 0f));
            AddOutline(captionBox, new Color(0.1f, 0.08f, 0.05f, 1f), 3f);
            Text text = Txt("Tekst", captionBox.transform, caption, 20, TextAnchor.MiddleLeft, new Color(0.12f, 0.1f, 0.08f, 1f), false);
            text.fontStyle = FontStyle.BoldAndItalic;
            Stretch(text.rectTransform, 14f, 6f, 14f, 6f);
            return group;
        }

        // =================================================================== pomocnicze

        /// Cały układ 1920x1080 zawsze mieści się na ekranie (przy innych proporcjach zostają tylko marginesy).
        private static void FitWhole(GameObject canvas)
        {
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        /// Etykieta małego przycisku: bez marginesów i bez przycinania w pionie.
        private static void TinyLabel(Button button)
        {
            Text label = button.GetComponentInChildren<Text>();
            Stretch(label.rectTransform, 0f, 0f, 0f, 0f);
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.fontStyle = FontStyle.Bold;
        }

        private static void AddEventSystem(Transform ui)
        {
            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.transform.SetParent(ui, false);
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>();
        }

        /// Tło na cały ekran (obraz przyciemniony) albo ciemny kolor, gdy obrazu nie ma.
        private static void Backdrop(Transform root, Sprite sprite, float brightness)
        {
            Image back = Img("Tlo", root, new Color(0.06f, 0.06f, 0.07f, 1f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            Stretch(back.rectTransform, 0f, 0f, 0f, 0f);
            if (sprite == null) return;

            back.color = new Color(brightness, brightness, brightness, 1f);
            back.sprite = sprite;
            AspectRatioFitter fitter = back.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
        }

        private static RectTransform Panel(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            Image panel = Img(name, parent, new Color(1f, 1f, 1f, 0.94f), size, pos, new Vector2(0.5f, 0.5f));
            Sliced(panel, _s.Panel);
            return panel.rectTransform;
        }

        private static void Header(Transform parent, string label, float y)
        {
            Text text = Txt("Naglowek_" + label, parent, label, 26, TextAnchor.MiddleCenter, UiColors.Gold, true);
            Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(400f, 36f), new Vector2(0f, y));
            Shadow(text);
            Image ornament = Img("Ozdobnik", parent, UiColors.GoldDim, new Vector2(260f, 12f), new Vector2(0f, y - 36f), new Vector2(0.5f, 1f));
            ornament.sprite = _s.Ornament;
        }
    }
}
