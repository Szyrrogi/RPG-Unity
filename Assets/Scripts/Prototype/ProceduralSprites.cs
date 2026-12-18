using UnityEngine;

namespace RPG.Prototype
{
    /// Proste sprite'y zastępcze generowane z kodu. Gdy pojawi się malowana grafika,
    /// wystarczy zamienić wywołania tych metod na referencje do assetów.
    public static class ProceduralSprites
    {
        public const float PixelsPerUnit = 64f;

        private static readonly Color Shadow = new Color(0f, 0f, 0f, 0.35f);

        /// Romb izometrycznej płytki: 64x32 px = 1 x 0.5 jednostki (pasuje do komórki Grid w układzie Isometric).
        public static Sprite GroundTile(Color baseColor, int seed)
        {
            const int w = 64;
            const int h = 32;
            var rng = new System.Random(seed);
            var px = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - w * 0.5f) / (w * 0.5f);
                    float dy = Mathf.Abs(y + 0.5f - h * 0.5f) / (h * 0.5f);
                    float d = dx + dy;
                    if (d > 1f) continue; // poza rombem zostaje przezroczyste

                    float noise = (float)rng.NextDouble() * 0.10f - 0.05f;
                    Color c = new Color(baseColor.r + noise, baseColor.g + noise, baseColor.b + noise, 1f);
                    if (d > 0.88f) c = Color.Lerp(c, Color.black, 0.3f);
                    px[y * w + x] = c;
                }
            }
            return MakeSprite(px, w, h, new Vector2(0.5f, 0.5f));
        }

        /// Ludzik zastępczy: tułów w kolorze ubrania, głowa i cień. Pivot na stopach.
        public static Sprite Character(Color clothing)
        {
            const int w = 32;
            const int h = 48;
            var px = new Color[w * h];

            Ellipse(px, w, h, 16f, 4f, 12f, 4f, Shadow);
            Ellipse(px, w, h, 16f, 20f, 9f, 16f, clothing);
            Ellipse(px, w, h, 16f, 40f, 6.5f, 6.5f, new Color(0.9f, 0.75f, 0.6f, 1f));
            return MakeSprite(px, w, h, new Vector2(0.5f, 0f));
        }

        public static Sprite Tree(Color canopy)
        {
            const int w = 96;
            const int h = 128;
            var px = new Color[w * h];

            Ellipse(px, w, h, 48f, 6f, 30f, 7f, Shadow);
            FillBox(px, w, h, 43, 0, 53, 44, new Color(0.42f, 0.27f, 0.14f, 1f));
            Ellipse(px, w, h, 48f, 66f, 40f, 34f, Darker(canopy));
            Ellipse(px, w, h, 48f, 84f, 36f, 30f, canopy);
            return MakeSprite(px, w, h, new Vector2(0.5f, 0f));
        }

        public static Sprite Rock()
        {
            const int w = 48;
            const int h = 32;
            var px = new Color[w * h];

            Ellipse(px, w, h, 24f, 8f, 22f, 9f, Shadow);
            Ellipse(px, w, h, 24f, 14f, 21f, 13f, new Color(0.5f, 0.5f, 0.53f, 1f));
            Ellipse(px, w, h, 18f, 19f, 8f, 5f, new Color(0.68f, 0.68f, 0.7f, 1f));
            return MakeSprite(px, w, h, new Vector2(0.5f, 0f));
        }

        public static Sprite Bush(Color color)
        {
            const int w = 40;
            const int h = 32;
            var px = new Color[w * h];

            Ellipse(px, w, h, 20f, 4f, 16f, 4f, Shadow);
            Ellipse(px, w, h, 20f, 14f, 16f, 13f, color);
            Ellipse(px, w, h, 14f, 19f, 6f, 5f, Lighter(color));
            return MakeSprite(px, w, h, new Vector2(0.5f, 0f));
        }

        /// Wilk z profilu (pyskiem w lewo). 64x48 px, pivot na łapach.
        public static Sprite Wolf(Color fur, Color dark)
        {
            const int w = 64;
            const int h = 48;
            var px = new Color[w * h];
            Color belly = Color.Lerp(fur, Color.white, 0.25f);

            Ellipse(px, w, h, 33f, 4f, 24f, 4f, Shadow);
            // Ogon i łapy
            Ellipse(px, w, h, 55f, 24f, 9f, 4f, dark);
            FillBox(px, w, h, 18, 3, 22, 16, dark);
            FillBox(px, w, h, 25, 3, 29, 14, dark);
            FillBox(px, w, h, 38, 3, 42, 14, dark);
            FillBox(px, w, h, 45, 3, 49, 16, dark);
            // Tułów i brzuch
            Ellipse(px, w, h, 34f, 20f, 18f, 9f, fur);
            Ellipse(px, w, h, 33f, 15f, 13f, 4f, belly);
            // Szyja, głowa, pysk, uszy
            Ellipse(px, w, h, 19f, 25f, 7f, 8f, fur);
            Ellipse(px, w, h, 13f, 30f, 8f, 7f, fur);
            Ellipse(px, w, h, 5f, 27f, 6f, 3.5f, fur);
            Ellipse(px, w, h, 2f, 27.5f, 2f, 1.6f, new Color(0.1f, 0.1f, 0.1f, 1f));
            Ellipse(px, w, h, 16f, 38f, 2.6f, 4f, dark);
            Ellipse(px, w, h, 11f, 38f, 2.6f, 4f, dark);
            FillBox(px, w, h, 10, 30, 12, 32, new Color(1f, 0.85f, 0.2f, 1f));
            return MakeSprite(px, w, h, new Vector2(0.5f, 0f));
        }

        /// Drewniana skrzynia okuta metalem (zamknięta lub otwarta). 48x40 px, pivot u podstawy.
        public static Sprite Chest(bool open)
        {
            const int w = 48;
            const int h = 40;
            var px = new Color[w * h];
            Color wood = new Color(0.55f, 0.34f, 0.16f, 1f);
            Color woodDark = new Color(0.38f, 0.22f, 0.1f, 1f);
            Color metal = new Color(0.85f, 0.7f, 0.3f, 1f);

            Ellipse(px, w, h, 24f, 3f, 22f, 4f, Shadow);
            FillBox(px, w, h, 5, 2, 43, 22, wood);
            FillBox(px, w, h, 5, 2, 43, 4, woodDark);

            if (open)
            {
                FillBox(px, w, h, 7, 16, 41, 22, new Color(0.15f, 0.1f, 0.06f, 1f));
                Ellipse(px, w, h, 18f, 19f, 3f, 2f, metal);
                Ellipse(px, w, h, 27f, 20f, 3f, 2f, metal);
                Ellipse(px, w, h, 33f, 18f, 2.5f, 1.8f, new Color(0.9f, 0.2f, 0.25f, 1f));
                FillBox(px, w, h, 5, 26, 43, 38, woodDark);
                FillBox(px, w, h, 5, 34, 43, 36, metal);
            }
            else
            {
                FillBox(px, w, h, 5, 22, 43, 31, woodDark);
                Ellipse(px, w, h, 24f, 31f, 19f, 4f, woodDark);
                FillBox(px, w, h, 21, 17, 27, 25, metal);
                FillBox(px, w, h, 23, 18, 25, 21, new Color(0.15f, 0.1f, 0.05f, 1f));
            }

            FillBox(px, w, h, 10, 2, 12, open ? 22 : 33, metal);
            FillBox(px, w, h, 36, 2, 38, open ? 22 : 33, metal);
            return MakeSprite(px, w, h, new Vector2(0.5f, 0f));
        }

        /// Świecąca kula (pociski, iskry). 24x24 px, pivot w środku.
        public static Sprite Orb(Color color)
        {
            const int w = 24;
            const int h = 24;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w * 0.5f) / (w * 0.5f);
                    float dy = (y + 0.5f - h * 0.5f) / (h * 0.5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 1f) continue;
                    float a = Mathf.Pow(1f - d, 1.5f);
                    Color c = Color.Lerp(color, Color.white, Mathf.Clamp01(1f - d * 2f));
                    c.a = a;
                    px[y * w + x] = c;
                }
            }
            return MakeSprite(px, w, h, new Vector2(0.5f, 0.5f));
        }

        /// Romb do podświetleń pól (półprzezroczysty wypełniony środek, mocniejsza obwódka).
        public static Sprite Diamond(Color fill, Color line)
        {
            const int w = 64;
            const int h = 32;
            var px = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - w * 0.5f) / (w * 0.5f);
                    float dy = Mathf.Abs(y + 0.5f - h * 0.5f) / (h * 0.5f);
                    float d = dx + dy;
                    if (d > 1f) continue;
                    px[y * w + x] = d > 0.88f ? line : fill;
                }
            }
            return MakeSprite(px, w, h, new Vector2(0.5f, 0.5f));
        }

        /// Rodzaj bloku ściany: szachulec (tynk w drewnianej ramie), kamień albo drewniana lada.
        public enum WallStyle { Timber, Stone, Counter }

        /// Ściana z okna na lewej (od strony -x) albo prawej (od strony -y) ścianie bloku.
        public enum WallWindow { None, Left, Right }

        /// Blok ściany na jedno pole: romb 64x32 u góry i dwie widoczne ściany boczne wysokości `height` px.
        /// Sąsiednie bloki łączą się w ciągłą ścianę. Pivot w środku podstawy (środek pola).
        public static Sprite WallBlock(int height, WallStyle style, WallWindow window, int seed)
        {
            const int w = 64;
            int h = 32 + height;
            var px = new Color[w * h];
            var rng = new System.Random(seed);
            bool brace = (seed & 1) == 0; // kierunek zastrzału: parzyste "/", nieparzyste "\"

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float fx = x + 0.5f;
                    float fy = y + 0.5f;
                    float noise = (float)rng.NextDouble() * 0.05f - 0.025f;

                    float tdx = Mathf.Abs(fx - 32f) / 32f;
                    float tdy = Mathf.Abs(fy - (height + 16f)) / 16f;
                    if (tdx + tdy <= 1.02f)
                    {
                        Color top = WallTop(style);
                        if (tdx + tdy > 0.86f) top = Color.Lerp(top, Color.black, 0.25f);
                        px[y * w + x] = Tint(top, noise);
                        continue;
                    }

                    bool left = fx < 32f;
                    float bottom = left ? 16f - fx * 0.5f : (fx - 32f) * 0.5f;
                    if (fy < bottom - 0.5f || fy >= bottom + height + 0.5f) continue;

                    float u = left ? fx / 32f : (fx - 32f) / 32f;
                    float v = Mathf.Clamp01((fy - bottom) / height);
                    bool hasWindow = (window == WallWindow.Left && left) || (window == WallWindow.Right && !left);
                    Color c = WallFace(style, u, v, height, hasWindow, brace, seed);
                    if (!left) c = new Color(c.r * 0.78f, c.g * 0.78f, c.b * 0.8f, 1f);
                    px[y * w + x] = Tint(c, noise);
                }
            }
            return MakeSprite(px, w, h, new Vector2(0.5f, 16f / h));
        }

        private static Color WallTop(WallStyle style)
        {
            switch (style)
            {
                case WallStyle.Stone: return new Color(0.6f, 0.58f, 0.54f, 1f);
                case WallStyle.Counter: return new Color(0.6f, 0.38f, 0.19f, 1f);
                default: return new Color(0.36f, 0.23f, 0.13f, 1f);
            }
        }

        private static Color WallFace(WallStyle style, float u, float v, int height, bool window, bool brace, int seed)
        {
            Color beam = new Color(0.33f, 0.21f, 0.12f, 1f);
            switch (style)
            {
                case WallStyle.Stone:
                {
                    float rowF = v * height / 6f;
                    int row = Mathf.FloorToInt(rowF);
                    float colF = u * 3f + (row % 2) * 0.5f;
                    int col = Mathf.FloorToInt(colF);
                    if (rowF - row < 0.17f || colF - col < 0.06f) return new Color(0.32f, 0.31f, 0.3f, 1f);
                    float tint = Hash(row, col, seed) * 0.12f - 0.06f;
                    return new Color(0.52f + tint, 0.5f + tint, 0.47f + tint, 1f);
                }
                case WallStyle.Counter:
                {
                    if (v > 0.82f) return new Color(0.42f, 0.26f, 0.12f, 1f);
                    float plank = u * 5f;
                    if (plank - Mathf.Floor(plank) < 0.12f) return new Color(0.3f, 0.18f, 0.08f, 1f);
                    float tint = Hash(Mathf.FloorToInt(plank), 7, seed) * 0.08f - 0.04f;
                    return new Color(0.52f + tint, 0.32f + tint, 0.16f + tint, 1f);
                }
                default:
                {
                    float band = 4f / height;
                    if (v < band || v > 1f - band || u < 0.07f || u > 0.93f) return beam;

                    if (window)
                    {
                        bool inFrame = u > 0.26f && u < 0.74f && v > 0.36f && v < 0.76f;
                        if (inFrame)
                        {
                            bool frame = u < 0.31f || u > 0.69f || v < 0.41f || v > 0.71f || Mathf.Abs(u - 0.5f) < 0.03f || Mathf.Abs(v - 0.56f) < 0.025f;
                            if (frame) return beam;
                            return Color.Lerp(new Color(0.95f, 0.78f, 0.38f, 1f), new Color(0.6f, 0.4f, 0.2f, 1f), v);
                        }
                    }
                    else if (Mathf.Abs((brace ? u : 1f - u) - v) < 0.07f)
                    {
                        return beam;
                    }

                    // Tynk z delikatnymi plamami
                    float stain = Hash(Mathf.FloorToInt(u * 9f), Mathf.FloorToInt(v * 7f), seed) * 0.06f;
                    return new Color(0.84f - stain, 0.78f - stain, 0.64f - stain, 1f);
                }
            }
        }

        /// Romb deskowej podłogi 64x32 (deski wzdłuż osi x siatki). Kafle łączą się bez szwów.
        public static Sprite FloorPlanks(int seed)
        {
            const int w = 64;
            const int h = 32;
            var px = new Color[w * h];
            var rng = new System.Random(seed);
            const int planks = 4;
            var joints = new float[planks];
            for (int i = 0; i < planks; i++) joints[i] = rng.Next(3) == 0 ? -1f : 0.15f + (float)rng.NextDouble() * 0.7f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - 32f) / 32f;
                    float dy = (y + 0.5f - 16f) / 16f;
                    if (Mathf.Abs(dx) + Mathf.Abs(dy) > 1.05f) continue;

                    float s = Mathf.Clamp01((dx + dy) * 0.5f + 0.5f);
                    float t = Mathf.Clamp01((dy - dx) * 0.5f + 0.5f);
                    float pf = t * planks;
                    int plank = Mathf.Min(planks - 1, Mathf.FloorToInt(pf));

                    Color c;
                    if (pf - plank < 0.12f) c = new Color(0.22f, 0.13f, 0.07f, 1f);
                    else if (joints[plank] >= 0f && Mathf.Abs(s - joints[plank]) < 0.025f) c = new Color(0.25f, 0.15f, 0.08f, 1f);
                    else
                    {
                        float tint = Hash(plank, seed, 3) * 0.08f - 0.04f;
                        float grain = Mathf.Sin(s * 40f + plank * 1.7f) * 0.015f;
                        c = new Color(0.46f + tint + grain, 0.3f + tint + grain, 0.16f + tint * 0.5f, 1f);
                    }
                    px[y * w + x] = Tint(c, (float)rng.NextDouble() * 0.03f - 0.015f);
                }
            }
            return MakeSprite(px, w, h, new Vector2(0.5f, 0.5f));
        }

        /// Odcinek płotu z żerdzi na jedno pole: biegnie wzdłuż osi x siatki (w prawo w górę) albo y (w lewo w górę).
        /// Pivot w środku pola, więc odcinki w sąsiednich polach łączą się w ciągły płot.
        public static Sprite Fence(bool alongX, int seed)
        {
            const int w = 64;
            const int h = 60;
            const float baseY = 16f;
            var px = new Color[w * h];
            var rng = new System.Random(seed);
            var dark = new Color(0.16f, 0.1f, 0.06f, 1f);
            var wood = new Color(0.45f, 0.31f, 0.18f, 1f);
            var light = new Color(0.56f, 0.41f, 0.25f, 1f);

            // Końce odcinka: pół pola w każdą stronę wzdłuż osi
            Vector2 a = alongX ? new Vector2(16f, baseY - 8f) : new Vector2(48f, baseY - 8f);
            Vector2 b = alongX ? new Vector2(48f, baseY + 8f) : new Vector2(16f, baseY + 8f);

            // Dwie żerdzie (obrys, potem drewno)
            foreach (float lift in new[] { 10f, 21f })
            {
                Vector2 o = new Vector2(0f, lift + (float)rng.NextDouble());
                Line(px, w, h, a + o, b + o, 4.2f, dark);
                Line(px, w, h, a + o, b + o, 2.4f, lift < 15f ? wood : light);
            }

            // Słupki na końcach i w środku
            foreach (float t in new[] { 0.04f, 0.5f, 0.96f })
            {
                Vector2 p = Vector2.Lerp(a, b, t);
                int x0 = Mathf.RoundToInt(p.x) - 2;
                int top = Mathf.RoundToInt(p.y) + 27 + rng.Next(3);
                FillBox(px, w, h, x0 - 1, Mathf.RoundToInt(p.y) - 1, x0 + 5, top + 1, dark);
                FillBox(px, w, h, x0, Mathf.RoundToInt(p.y), x0 + 4, top, wood);
                FillBox(px, w, h, x0, Mathf.RoundToInt(p.y), x0 + 1, top, light);
            }
            return MakeSprite(px, w, h, new Vector2(0.5f, baseY / h));
        }

        /// Romb mokrego bruku 64x32 (kamienie w rzędach, spoiny na brzegach kafla, więc kafle łączą się bez szwów).
        public static Sprite Cobble(int seed)
        {
            const int w = 64;
            const int h = 32;
            const int rows = 4;
            var px = new Color[w * h];
            var rng = new System.Random(seed);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - 32f) / 32f;
                    float dy = (y + 0.5f - 16f) / 16f;
                    if (Mathf.Abs(dx) + Mathf.Abs(dy) > 1.05f) continue;

                    float s = Mathf.Clamp01((dx + dy) * 0.5f + 0.5f);
                    float t = Mathf.Clamp01((dy - dx) * 0.5f + 0.5f);
                    float rf = t * rows;
                    int row = Mathf.Min(rows - 1, Mathf.FloorToInt(rf));
                    float sf = s * 3f + (row % 2 == 1 ? 0.5f : 0f);
                    int stone = Mathf.FloorToInt(sf);

                    float edgeT = Mathf.Min(rf - row, row + 1 - rf);
                    float edgeS = Mathf.Min(sf - stone, stone + 1 - sf) / 3f * rows;
                    float edge = Mathf.Min(edgeT, edgeS);

                    Color c;
                    if (edge < 0.1f) c = new Color(0.13f, 0.12f, 0.12f, 1f);
                    else
                    {
                        float shade = Hash(row, stone, seed) * 0.12f - 0.06f;
                        float round = Mathf.Clamp01((edge - 0.1f) * 4f) * 0.08f;
                        c = new Color(0.36f + shade + round, 0.36f + shade + round, 0.38f + shade + round, 1f);
                        // Mokry połysk na środku kamienia
                        if (edge > 0.32f && Hash(x, y, seed) > 0.93f) c = Tint(c, 0.12f);
                    }
                    px[y * w + x] = Tint(c, (float)rng.NextDouble() * 0.03f - 0.015f);
                }
            }
            return MakeSprite(px, w, h, new Vector2(0.5f, 0.5f));
        }

        /// Kałuża na kafel 64x32 (przezroczysta poza wodą): kładzie się na warstwę nad ziemią.
        public static Sprite Puddle(int seed)
        {
            const int w = 64;
            const int h = 32;
            var px = new Color[w * h];
            var rng = new System.Random(seed);
            float rx = 15f + rng.Next(8);
            float ry = rx * 0.45f;
            float cx = 32f + rng.Next(-4, 5);
            float cy = 16f + rng.Next(-2, 3);
            float phase = (float)rng.NextDouble() * 6f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f - cx) / rx;
                    float ny = (y + 0.5f - cy) / ry;
                    float angle = Mathf.Atan2(ny, nx);
                    float wobble = 1f + 0.16f * Mathf.Sin(angle * 3f + phase) + 0.08f * Mathf.Sin(angle * 5f + phase * 2f);
                    float d = Mathf.Sqrt(nx * nx + ny * ny) / wobble;
                    if (d > 1f) continue;

                    Color c = d > 0.85f ? new Color(0.12f, 0.13f, 0.16f, 0.75f) : new Color(0.2f, 0.25f, 0.34f, 0.8f);
                    // Odbicie nieba i świateł: jaśniejszy pas u góry kałuży
                    if (ny > 0.15f && ny < 0.45f && d < 0.8f) c = new Color(0.34f, 0.4f, 0.52f, 0.85f);
                    px[y * w + x] = c;
                }
            }
            return MakeSprite(px, w, h, new Vector2(0.5f, 0.5f));
        }

        /// Odcisk w błocie widziany z góry w rzucie izometrycznym: wilcza łapa albo bosa ludzka stopa.
        /// angle: kierunek marszu na ekranie (stopnie, 0 = w prawo), left: lewa noga (lustrzane odbicie).
        public static Sprite Footprint(bool paw, bool left, float angle)
        {
            const int w = 40;
            const int h = 28;
            var px = new Color[w * h];
            float a = angle * Mathf.Deg2Rad;
            float cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            float side = left ? -1f : 1f;
            // Odcisk wypełniony deszczówką (odbija światło jak kałuża), z ciemnym błotnistym brzegiem
            var water = new Color(0.42f, 0.48f, 0.58f, 0.95f);
            var mud = new Color(0.07f, 0.05f, 0.04f, 0.95f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Piksel ekranu -> układ odcisku (u wzdłuż marszu, v w bok), spłaszczenie izometryczne 0.55
                    float sx = x + 0.5f - w * 0.5f;
                    float sy = (y + 0.5f - h * 0.5f) / 0.55f;
                    float u = sx * cos + sy * sin;
                    float v = (-sx * sin + sy * cos) * side;
                    float d = paw ? PawShape(u, v) : FootShape(u, v);
                    if (d <= 0.78f) px[y * w + x] = water;
                    else if (d <= 1.3f) px[y * w + x] = mud;
                }
            }
            return MakeSprite(px, w, h, new Vector2(0.5f, 0.5f));
        }

        private static float Blob(float u, float v, float cu, float cv, float ru, float rv)
        {
            float du = (u - cu) / ru, dv = (v - cv) / rv;
            return Mathf.Sqrt(du * du + dv * dv);
        }

        /// Ogromna wilcza łapa: poduszka, cztery palce i pazury.
        private static float PawShape(float u, float v)
        {
            float d = Blob(u, v, -3f, 0f, 5.5f, 6.2f);
            d = Mathf.Min(d, Blob(u, v, 5f, 2.4f, 2.6f, 2.1f));
            d = Mathf.Min(d, Blob(u, v, 5f, -2.4f, 2.6f, 2.1f));
            d = Mathf.Min(d, Blob(u, v, 3.2f, 6.4f, 2.3f, 2f));
            d = Mathf.Min(d, Blob(u, v, 3.2f, -6.4f, 2.3f, 2f));
            d = Mathf.Min(d, Blob(u, v, 9f, 2.8f, 1.6f, 0.8f));
            d = Mathf.Min(d, Blob(u, v, 9f, -2.8f, 1.6f, 0.8f));
            d = Mathf.Min(d, Blob(u, v, 6.8f, 7.6f, 1.4f, 0.8f));
            d = Mathf.Min(d, Blob(u, v, 6.8f, -7.6f, 1.4f, 0.8f));
            return d;
        }

        /// Bosa ludzka stopa: pięta, śródstopie i pięć palców (duży palec po wewnętrznej stronie).
        private static float FootShape(float u, float v)
        {
            float d = Blob(u, v, -6f, 0.4f, 3.4f, 3f);
            d = Mathf.Min(d, Blob(u, v, -1f, 1.2f, 4.5f, 2.2f));
            d = Mathf.Min(d, Blob(u, v, 4f, 0f, 3.6f, 3.6f));
            d = Mathf.Min(d, Blob(u, v, 9.2f, -2.6f, 1.9f, 1.6f));
            d = Mathf.Min(d, Blob(u, v, 9f, -0.2f, 1.3f, 1.1f));
            d = Mathf.Min(d, Blob(u, v, 8.5f, 1.7f, 1.2f, 1f));
            d = Mathf.Min(d, Blob(u, v, 7.8f, 3.3f, 1.1f, 0.9f));
            d = Mathf.Min(d, Blob(u, v, 6.9f, 4.6f, 1f, 0.9f));
            return d;
        }

        /// Miękka kropla 16x16 (tekstura cząsteczek deszczu). Cząsteczki rozciąga się wzdłuż prędkości w smugi.
        public static Sprite RainStreak()
        {
            const int s = 16;
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f - s * 0.5f) / (s * 0.5f);
                    float dy = (y + 0.5f - s * 0.5f) / (s * 0.5f);
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * s + x] = new Color(1f, 1f, 1f, a * a);
                }
            }
            return MakeSprite(px, s, s, new Vector2(0.5f, 0.5f));
        }

        /// Plusk kropli na ziemi: płaski pierścień 32x16.
        public static Sprite RainSplash()
        {
            const int w = 32;
            const int h = 16;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - 16f) / 15f;
                    float dy = (y + 0.5f - 8f) / 7f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.8f) * 6f);
                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }
            return MakeSprite(px, w, h, new Vector2(0.5f, 0.5f));
        }

        /// Drzwi w przedniej ścianie (ściana -y pola, jak prawa ściana WallBlock): dwa słupy, nadproże
        /// i ciemny otwór z deszczem za progiem. Ta sama geometria i pivot co WallBlock o wysokości `height`.
        public static Sprite DoorFrame(int height)
        {
            const int w = 64;
            int h = 32 + height;
            var px = new Color[w * h];
            var dark = new Color(0.14f, 0.09f, 0.05f, 1f);
            var wood = new Color(0.42f, 0.28f, 0.15f, 1f);
            var night = new Color(0.05f, 0.07f, 0.12f, 1f);
            var rain = new Color(0.32f, 0.38f, 0.5f, 1f);

            // Ściana -y biegnie od dolnego wierzchołka (32,0) do prawego (64,16)
            Vector2 a = new Vector2(32f, 0f);
            Vector2 b = new Vector2(63f, 15.5f);
            float t0 = 0.12f;
            float t1 = 0.88f;
            int top = height - 6;

            // Otwór: między słupami, od ziemi do nadproża
            for (int i = 0; i <= 60; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, Mathf.Lerp(t0, t1, i / 60f));
                int x = Mathf.RoundToInt(p.x);
                for (int y = Mathf.RoundToInt(p.y); y < Mathf.RoundToInt(p.y) + top && y < h; y++)
                {
                    if (x < 0 || x >= w) continue;
                    bool streak = (x * 7 + y * 3) % 23 == 0 || (x * 5 + y * 3) % 29 == 0;
                    px[y * w + x] = streak ? rain : night;
                }
            }

            // Słupy
            foreach (float t in new[] { t0, t1 })
            {
                Vector2 p = Vector2.Lerp(a, b, t);
                int x0 = Mathf.RoundToInt(p.x) - 3;
                int y0 = Mathf.RoundToInt(p.y);
                FillBox(px, w, h, x0 - 1, y0 - 1, x0 + 6, y0 + height, dark);
                FillBox(px, w, h, x0, y0, x0 + 5, y0 + height - 1, wood);
            }

            // Nadproże i próg
            Vector2 l0 = Vector2.Lerp(a, b, t0) + new Vector2(-3f, top + 2f);
            Vector2 l1 = Vector2.Lerp(a, b, t1) + new Vector2(3f, top + 2f);
            Line(px, w, h, l0, l1, 7f, dark);
            Line(px, w, h, l0, l1, 4.5f, wood);
            Line(px, w, h, Vector2.Lerp(a, b, t0), Vector2.Lerp(a, b, t1), 3f, dark);

            return MakeSprite(px, w, h, new Vector2(0.5f, 16f / h));
        }

        private static void Line(Color[] px, int w, int h, Vector2 a, Vector2 b, float thickness, Color c)
        {
            int steps = Mathf.CeilToInt(Vector2.Distance(a, b) * 2f);
            float r = thickness * 0.5f;
            for (int i = 0; i <= steps; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)steps);
                FillBox(px, w, h, Mathf.RoundToInt(p.x - r), Mathf.RoundToInt(p.y - r), Mathf.RoundToInt(p.x + r), Mathf.RoundToInt(p.y + r), c);
            }
        }

        private static Color Tint(Color c, float n) => new Color(Mathf.Clamp01(c.r + n), Mathf.Clamp01(c.g + n), Mathf.Clamp01(c.b + n), c.a);

        /// Powtarzalna liczba 0..1 z trzech liczb całkowitych.
        private static float Hash(int a, int b, int c)
        {
            unchecked
            {
                int hsh = a * 73856093 ^ b * 19349663 ^ c * 83492791;
                hsh = (hsh ^ (hsh >> 13)) * 1274126177;
                return ((hsh ^ (hsh >> 16)) & 0xffff) / 65535f;
            }
        }

        /// Miękki cień pod stopami postaci (elipsa z rozmytym brzegiem).
        public static Sprite SoftShadow()
        {
            const int w = 64;
            const int h = 32;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w * 0.5f) / (w * 0.5f);
                    float dy = (y + 0.5f - h * 0.5f) / (h * 0.5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    px[y * w + x] = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, a) * 0.9f);
                }
            }
            return MakeSprite(px, w, h, new Vector2(0.5f, 0.5f));
        }

        /// Powtarzalny szum do mgły (kilka oktaw szumu Perlina zawiniętego na brzegach). Biały, przezroczystość = gęstość.
        public static Texture2D FogNoise(int size, int seed, float scale)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var px = new Color[size * size];
            float ox = seed * 17.3f;
            float oy = seed * 9.1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float v = (float)y / size;
                    float n = 0f;
                    float amp = 1f;
                    float total = 0f;
                    float freq = scale;
                    for (int o = 0; o < 4; o++)
                    {
                        // Zawijanie: mieszanie 4 próbek przesuniętych o okres
                        float a = Mathf.PerlinNoise(ox + u * freq, oy + v * freq);
                        float b = Mathf.PerlinNoise(ox + (u - 1f) * freq, oy + v * freq);
                        float c = Mathf.PerlinNoise(ox + u * freq, oy + (v - 1f) * freq);
                        float d = Mathf.PerlinNoise(ox + (u - 1f) * freq, oy + (v - 1f) * freq);
                        float s = Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
                        n += s * amp;
                        total += amp;
                        amp *= 0.5f;
                        freq *= 2f;
                    }
                    n /= total;
                    float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((n - 0.38f) / 0.4f));
                    px[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        private static Sprite MakeSprite(Color[] px, int w, int h, Vector2 pivot)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), pivot, PixelsPerUnit);
        }

        private static void Ellipse(Color[] px, int w, int h, float cx, float cy, float rx, float ry, Color c)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f - cx) / rx;
                    float ny = (y + 0.5f - cy) / ry;
                    if (nx * nx + ny * ny <= 1f) px[y * w + x] = c;
                }
            }
        }

        private static void FillBox(Color[] px, int w, int h, int x0, int y0, int x1, int y1, Color c)
        {
            for (int y = Mathf.Max(0, y0); y < Mathf.Min(h, y1); y++)
            {
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(w, x1); x++)
                {
                    px[y * w + x] = c;
                }
            }
        }

        private static Color Darker(Color c) => new Color(c.r * 0.7f, c.g * 0.7f, c.b * 0.7f, 1f);

        private static Color Lighter(Color c) => new Color(Mathf.Min(1f, c.r * 1.25f), Mathf.Min(1f, c.g * 1.25f), Mathf.Min(1f, c.b * 1.25f), 1f);
    }
}
