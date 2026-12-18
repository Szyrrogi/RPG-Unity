using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPG.Prototype
{
    /// Grafiki interfejsu malowane w kodzie: ikony (broń, mikstury, zdolności), ramki 9-slice, koła, pierścienie,
    /// ozdobniki w stylu BG3. Budowniczy sceny zapisuje potrzebne z nich jako PNG; w grze ikony są brane z pamięci.
    public static class UiArt
    {
        private static readonly Dictionary<string, Sprite> IconCache = new Dictionary<string, Sprite>();

        // Paleta
        private static readonly Color Steel = new Color(0.78f, 0.8f, 0.84f, 1f);
        private static readonly Color SteelDark = new Color(0.45f, 0.47f, 0.52f, 1f);
        private static readonly Color Wood = new Color(0.52f, 0.33f, 0.17f, 1f);
        private static readonly Color WoodDark = new Color(0.33f, 0.2f, 0.1f, 1f);
        private static readonly Color GoldC = new Color(0.93f, 0.75f, 0.35f, 1f);
        private static readonly Color GoldDark = new Color(0.62f, 0.45f, 0.18f, 1f);
        private static readonly Color Leather = new Color(0.55f, 0.38f, 0.22f, 1f);
        private static readonly Color Cloth = new Color(0.25f, 0.45f, 0.3f, 1f);

        /// Ikona po kluczu (zapamiętywana).
        public static Sprite Icon(string key)
        {
            if (string.IsNullOrEmpty(key)) key = "passive";
            if (!IconCache.TryGetValue(key, out Sprite sprite) || sprite == null)
            {
                sprite = PaintIcon(key).ToSprite(new Vector2(0.5f, 0.5f), Vector4.zero);
                IconCache[key] = sprite;
            }
            return sprite;
        }

        public static Canvas PaintIcon(string key)
        {
            var c = new Canvas(64, 64);
            switch (key)
            {
                case "sword":
                    c.Line(22, 22, 52, 52, 5f, Steel);
                    c.Line(24, 24, 50, 50, 1.5f, Color.white);
                    c.Line(13, 31, 31, 13, 4f, GoldC);
                    c.Line(11, 11, 20, 20, 4f, WoodDark);
                    c.Circle(9, 9, 3.5f, GoldC);
                    break;
                case "rapier":
                    c.Line(22, 22, 55, 55, 2.8f, Steel);
                    c.Ring(19, 19, 7f, 2f, GoldC);
                    c.Line(10, 10, 19, 19, 3.5f, WoodDark);
                    c.Circle(8, 8, 3f, GoldC);
                    break;
                case "hammer":
                    c.Line(12, 12, 40, 40, 4f, Wood);
                    c.Line(30, 50, 50, 30, 11f, SteelDark);
                    c.Line(32, 50, 50, 32, 4f, Steel);
                    break;
                case "axe":
                    c.Line(16, 10, 38, 54, 4f, Wood);
                    c.Circle(42, 44, 13f, Steel);
                    c.Circle(30, 50, 9f, new Color(0, 0, 0, 0), true);
                    c.Line(36, 40, 46, 50, 2f, Color.white);
                    break;
                case "dagger":
                    c.Line(26, 26, 46, 46, 4f, Steel);
                    c.Line(18, 32, 32, 18, 3.5f, GoldC);
                    c.Line(16, 16, 24, 24, 4f, WoodDark);
                    break;
                case "staff":
                    c.Line(14, 8, 44, 50, 4f, Wood);
                    c.Circle(47, 54, 7f, new Color(0.45f, 0.7f, 1f, 1f));
                    c.Circle(45, 56, 2.5f, Color.white);
                    break;
                case "crossbow":
                    c.Line(10, 30, 52, 30, 5f, Wood);
                    c.Line(40, 12, 40, 48, 3.5f, SteelDark);
                    c.Line(40, 12, 28, 30, 1.2f, Color.white);
                    c.Line(40, 48, 28, 30, 1.2f, Color.white);
                    c.Line(30, 30, 56, 30, 1.5f, Steel);
                    break;
                case "fists":
                    c.Circle(32, 30, 13f, new Color(0.9f, 0.72f, 0.56f, 1f));
                    c.Line(22, 36, 42, 36, 1.5f, new Color(0.6f, 0.42f, 0.3f, 1f));
                    break;
                case "armor":
                    c.Box(20, 12, 44, 44, SteelDark);
                    c.Circle(19, 42, 7f, Steel);
                    c.Circle(45, 42, 7f, Steel);
                    c.Box(22, 14, 42, 42, Steel);
                    c.Circle(32, 46, 5f, new Color(0.15f, 0.15f, 0.18f, 1f));
                    c.Line(32, 16, 32, 40, 1.5f, SteelDark);
                    break;
                case "shield":
                    c.Poly(new[] { new Vector2(14, 50), new Vector2(50, 50), new Vector2(50, 30), new Vector2(32, 10), new Vector2(14, 30) }, Wood);
                    c.Poly(new[] { new Vector2(18, 46), new Vector2(46, 46), new Vector2(46, 31), new Vector2(32, 15), new Vector2(18, 31) }, new Color(0.62f, 0.4f, 0.2f, 1f));
                    c.Line(32, 15, 32, 46, 2.5f, GoldC);
                    c.Line(18, 38, 46, 38, 2.5f, GoldC);
                    break;
                case "helmet":
                    c.Circle(32, 32, 17f, SteelDark);
                    c.Box(13, 14, 51, 32, new Color(0, 0, 0, 0), true);
                    c.Box(14, 26, 50, 31, Steel);
                    c.Box(29, 14, 35, 31, Steel);
                    break;
                case "cloak":
                    c.Poly(new[] { new Vector2(24, 50), new Vector2(40, 50), new Vector2(52, 10), new Vector2(12, 10) }, Cloth);
                    c.Poly(new[] { new Vector2(28, 50), new Vector2(36, 50), new Vector2(34, 12), new Vector2(30, 12) }, new Color(0.18f, 0.35f, 0.22f, 1f));
                    c.Circle(32, 48, 4f, GoldC);
                    break;
                case "gloves":
                    c.Box(22, 12, 42, 34, Leather);
                    for (int i = 0; i < 4; i++) c.Line(24 + i * 5, 32, 24 + i * 5, 48 - Mathf.Abs(i - 1.5f) * 2f, 3.5f, Leather);
                    c.Line(42, 26, 50, 36, 3.5f, Leather);
                    c.Box(21, 10, 43, 15, WoodDark);
                    break;
                case "boots":
                    c.Poly(new[] { new Vector2(22, 52), new Vector2(36, 52), new Vector2(36, 22), new Vector2(50, 18), new Vector2(50, 10), new Vector2(22, 10) }, Leather);
                    c.Box(21, 8, 51, 12, WoodDark);
                    c.Box(21, 46, 37, 52, WoodDark);
                    break;
                case "amulet":
                    c.Ring(32, 40, 15f, 1.6f, GoldC);
                    c.Box(14, 18, 50, 40, new Color(0, 0, 0, 0), true);
                    c.Circle(32, 22, 9f, GoldC);
                    c.Circle(32, 22, 6f, new Color(0.65f, 0.8f, 1f, 1f));
                    break;
                case "ring":
                    c.Ring(32, 28, 13f, 4f, GoldC);
                    c.Circle(32, 43, 6f, new Color(0.85f, 0.2f, 0.25f, 1f));
                    c.Circle(30, 45, 2f, Color.white);
                    break;
                case "potion_red":
                case "potion_blue":
                {
                    Color liquid = key == "potion_red" ? new Color(0.85f, 0.15f, 0.18f, 1f) : new Color(0.25f, 0.45f, 0.95f, 1f);
                    c.Circle(32, 24, 15f, new Color(0.85f, 0.9f, 0.95f, 0.7f));
                    c.Circle(32, 23, 13f, liquid);
                    c.Box(27, 36, 37, 50, new Color(0.8f, 0.88f, 0.92f, 0.8f));
                    c.Box(26, 48, 38, 54, Wood);
                    c.Circle(26, 28, 3f, new Color(1f, 1f, 1f, 0.7f));
                    break;
                }
                case "flower":
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f;
                        c.Circle(32 + Mathf.Cos(a) * 11f, 34 + Mathf.Sin(a) * 11f, 7f, new Color(0.8f, 0.88f, 1f, 1f));
                    }
                    c.Circle(32, 34, 6f, new Color(1f, 0.92f, 0.5f, 1f));
                    c.Line(32, 8, 32, 26, 2.5f, new Color(0.3f, 0.6f, 0.3f, 1f));
                    break;
                case "pelt":
                    c.Poly(new[] { new Vector2(14, 20), new Vector2(22, 48), new Vector2(42, 52), new Vector2(52, 30), new Vector2(44, 12), new Vector2(24, 10) }, new Color(0.5f, 0.48f, 0.47f, 1f));
                    c.Poly(new[] { new Vector2(22, 22), new Vector2(26, 42), new Vector2(40, 44), new Vector2(45, 28), new Vector2(38, 17), new Vector2(28, 16) }, new Color(0.64f, 0.61f, 0.6f, 1f));
                    break;
                case "gem":
                    c.Poly(new[] { new Vector2(32, 54), new Vector2(50, 36), new Vector2(32, 10), new Vector2(14, 36) }, new Color(0.8f, 0.1f, 0.2f, 1f));
                    c.Poly(new[] { new Vector2(32, 50), new Vector2(42, 38), new Vector2(32, 26), new Vector2(22, 38) }, new Color(1f, 0.4f, 0.45f, 1f));
                    break;
                case "key":
                    c.Ring(20, 42, 9f, 3f, GoldDark);
                    c.Line(27, 35, 50, 12, 3.5f, GoldDark);
                    c.Line(44, 18, 50, 24, 3f, GoldDark);
                    c.Line(38, 24, 43, 29, 3f, GoldDark);
                    break;
                case "coin":
                    c.Circle(32, 32, 16f, GoldDark);
                    c.Circle(32, 32, 13f, GoldC);
                    c.Line(28, 24, 28, 40, 2f, GoldDark);
                    break;
                case "move":
                    c.Poly(new[] { new Vector2(14, 22), new Vector2(26, 22), new Vector2(26, 34), new Vector2(14, 34) }, Leather);
                    c.Circle(20, 14, 6f, Leather);
                    c.Poly(new[] { new Vector2(38, 36), new Vector2(50, 36), new Vector2(50, 48), new Vector2(38, 48) }, Leather);
                    c.Circle(44, 28, 6f, Leather);
                    break;
                case "attack":
                    c.Line(14, 14, 50, 50, 4f, Steel);
                    c.Line(50, 14, 14, 50, 4f, Steel);
                    c.Line(10, 20, 20, 10, 3f, GoldC);
                    c.Line(44, 10, 54, 20, 3f, GoldC);
                    break;
                case "end":
                case "hourglass":
                    c.Poly(new[] { new Vector2(18, 52), new Vector2(46, 52), new Vector2(34, 32), new Vector2(46, 12), new Vector2(18, 12), new Vector2(30, 32) }, new Color(0.85f, 0.8f, 0.6f, 1f));
                    c.Poly(new[] { new Vector2(24, 16), new Vector2(40, 16), new Vector2(32, 27) }, GoldC);
                    c.Box(15, 50, 49, 55, Wood);
                    c.Box(15, 9, 49, 14, Wood);
                    break;
                case "bow":
                    for (int i = 0; i < 12; i++)
                    {
                        float t0 = -1.1f + i * 0.2f, t1 = t0 + 0.2f;
                        c.Line(20 + Mathf.Cos(t0) * 26f, 32 + Mathf.Sin(t0) * 26f, 20 + Mathf.Cos(t1) * 26f, 32 + Mathf.Sin(t1) * 26f, 4f, Wood);
                    }
                    c.Line(30, 9, 30, 55, 1.2f, Color.white);
                    c.Line(12, 32, 54, 32, 2f, Steel);
                    c.Poly(new[] { new Vector2(54, 32), new Vector2(46, 37), new Vector2(46, 27) }, Steel);
                    break;
                case "rage":
                    c.Circle(32, 32, 22f, new Color(0.6f, 0.08f, 0.05f, 1f));
                    c.Poly(new[] { new Vector2(14, 44), new Vector2(28, 36), new Vector2(18, 34) }, new Color(1f, 0.85f, 0.3f, 1f));
                    c.Poly(new[] { new Vector2(50, 44), new Vector2(36, 36), new Vector2(46, 34) }, new Color(1f, 0.85f, 0.3f, 1f));
                    c.Box(20, 18, 44, 24, new Color(1f, 0.9f, 0.8f, 1f));
                    for (int i = 0; i < 5; i++) c.Line(22 + i * 5, 18, 22 + i * 5, 24, 1f, new Color(0.3f, 0.05f, 0.05f, 1f));
                    break;
                case "mark":
                    c.Ring(32, 32, 20f, 3f, new Color(1f, 0.3f, 0.25f, 1f));
                    c.Ring(32, 32, 11f, 3f, new Color(1f, 0.3f, 0.25f, 1f));
                    c.Circle(32, 32, 4f, new Color(1f, 0.85f, 0.3f, 1f));
                    c.Line(32, 4, 32, 18, 2f, Color.white);
                    c.Line(32, 46, 32, 60, 2f, Color.white);
                    c.Line(4, 32, 18, 32, 2f, Color.white);
                    c.Line(46, 32, 60, 32, 2f, Color.white);
                    break;
                case "focus":
                    c.Poly(new[] { new Vector2(6, 32), new Vector2(32, 48), new Vector2(58, 32), new Vector2(32, 16) }, new Color(0.85f, 0.8f, 1f, 1f));
                    c.Circle(32, 32, 10f, new Color(0.45f, 0.3f, 0.85f, 1f));
                    c.Circle(32, 32, 4.5f, new Color(0.08f, 0.05f, 0.15f, 1f));
                    break;
                case "reshuffle":
                    c.Circle(18, 40, 9f, new Color(0.95f, 0.3f, 0.2f, 1f));
                    c.Circle(18, 22, 9f, new Color(0.95f, 0.3f, 0.2f, 1f));
                    c.Line(29, 31, 37, 31, 3f, Color.white);
                    c.Poly(new[] { new Vector2(37, 36), new Vector2(43, 31), new Vector2(37, 26) }, Color.white);
                    c.Circle(53, 31, 9f, new Color(0.35f, 0.55f, 1f, 1f));
                    break;
                case "orbs":
                    c.Circle(20, 22, 10f, new Color(0.95f, 0.3f, 0.2f, 1f));
                    c.Circle(44, 22, 10f, new Color(0.3f, 0.85f, 0.35f, 1f));
                    c.Circle(32, 44, 10f, new Color(0.3f, 0.5f, 1f, 1f));
                    break;
                case "aura":
                    c.Ring(32, 32, 24f, 2.5f, new Color(1f, 0.92f, 0.55f, 0.8f));
                    c.Ring(32, 32, 16f, 2.5f, new Color(1f, 0.92f, 0.55f, 1f));
                    c.Box(29, 18, 35, 46, Color.white);
                    c.Box(22, 34, 42, 40, Color.white);
                    break;
                case "riposte":
                    c.Line(10, 14, 54, 50, 3f, Steel);
                    c.Line(10, 50, 54, 14, 3f, Steel);
                    c.Line(8, 22, 20, 10, 3f, GoldC);
                    c.Line(8, 42, 20, 54, 3f, GoldC);
                    break;
                case "backstab":
                    c.Circle(26, 34, 18f, new Color(0.12f, 0.1f, 0.14f, 1f));
                    c.Line(30, 30, 54, 54, 4f, Steel);
                    c.Line(24, 36, 36, 24, 3f, GoldC);
                    c.Circle(42, 18, 3f, new Color(0.85f, 0.15f, 0.12f, 1f));
                    break;
                case "ice":
                    c.Poly(new[] { new Vector2(10, 10), new Vector2(56, 50), new Vector2(46, 56), new Vector2(18, 10) }, new Color(0.6f, 0.85f, 1f, 1f));
                    c.Line(14, 12, 50, 52, 1.5f, Color.white);
                    break;
                case "arcane_shield":
                    c.Poly(new[] { new Vector2(32, 6), new Vector2(54, 18), new Vector2(50, 44), new Vector2(32, 58), new Vector2(14, 44), new Vector2(10, 18) }, new Color(0.35f, 0.45f, 0.95f, 0.9f));
                    c.Ring(32, 32, 12f, 2.5f, new Color(0.85f, 0.9f, 1f, 1f));
                    break;
                case "holy":
                case "fire":
                {
                    Color outer = key == "holy" ? new Color(1f, 0.85f, 0.4f, 1f) : new Color(1f, 0.4f, 0.1f, 1f);
                    Color inner = key == "holy" ? Color.white : new Color(1f, 0.85f, 0.3f, 1f);
                    c.Poly(new[] { new Vector2(16, 10), new Vector2(48, 10), new Vector2(52, 28), new Vector2(40, 40), new Vector2(34, 58), new Vector2(28, 42), new Vector2(14, 30) }, outer);
                    c.Poly(new[] { new Vector2(24, 12), new Vector2(40, 12), new Vector2(42, 26), new Vector2(33, 40), new Vector2(24, 26) }, inner);
                    break;
                }
                case "bless":
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * Mathf.PI / 6f;
                        c.Line(32, 32, 32 + Mathf.Cos(a) * 26f, 32 + Mathf.Sin(a) * 26f, 2f, new Color(1f, 0.9f, 0.5f, 1f));
                    }
                    c.Circle(32, 32, 12f, new Color(1f, 0.95f, 0.75f, 1f));
                    break;
                case "thorns":
                    c.Line(8, 32, 56, 32, 4f, new Color(0.3f, 0.55f, 0.2f, 1f));
                    for (int i = 0; i < 5; i++)
                    {
                        float x = 12 + i * 10;
                        c.Poly(new[] { new Vector2(x - 3, 32), new Vector2(x + 3, 32), new Vector2(x, i % 2 == 0 ? 48 : 16) }, new Color(0.55f, 0.8f, 0.35f, 1f));
                    }
                    break;
                case "regen":
                    c.Circle(32, 32, 20f, new Color(0.2f, 0.5f, 0.25f, 0.6f));
                    c.Poly(new[] { new Vector2(32, 54), new Vector2(48, 30), new Vector2(32, 12), new Vector2(16, 30) }, new Color(0.45f, 0.95f, 0.5f, 1f));
                    c.Line(32, 14, 32, 50, 1.5f, new Color(0.2f, 0.5f, 0.25f, 1f));
                    break;
                case "bolt":
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI / 4f;
                        c.Line(32, 32, 32 + Mathf.Cos(a) * 24f, 32 + Mathf.Sin(a) * 24f, 2f, new Color(0.75f, 0.5f, 1f, 1f));
                    }
                    c.Circle(32, 32, 11f, new Color(0.7f, 0.45f, 1f, 1f));
                    c.Circle(32, 32, 6f, Color.white);
                    break;
                case "heal":
                    c.Circle(32, 32, 20f, new Color(0.2f, 0.55f, 0.3f, 0.5f));
                    c.Box(27, 14, 37, 50, new Color(0.45f, 1f, 0.5f, 1f));
                    c.Box(14, 27, 50, 37, new Color(0.45f, 1f, 0.5f, 1f));
                    break;
                case "strike":
                    c.Line(16, 16, 46, 46, 5f, Steel);
                    c.Line(12, 26, 26, 12, 3.5f, GoldC);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f + 0.3f;
                        c.Line(48, 48, 48 + Mathf.Cos(a) * 12f, 48 + Mathf.Sin(a) * 12f, 2.5f, new Color(1f, 0.85f, 0.3f, 1f));
                    }
                    break;
                case "bag":
                    c.Circle(32, 26, 17f, Leather);
                    c.Poly(new[] { new Vector2(24, 40), new Vector2(40, 40), new Vector2(36, 50), new Vector2(28, 50) }, Leather);
                    c.Box(25, 39, 39, 43, WoodDark);
                    break;
                case "book":
                    c.Box(16, 10, 48, 52, new Color(0.5f, 0.15f, 0.12f, 1f));
                    c.Box(20, 13, 46, 49, new Color(0.92f, 0.86f, 0.72f, 1f));
                    c.Box(16, 10, 21, 52, new Color(0.4f, 0.1f, 0.08f, 1f));
                    for (int i = 0; i < 4; i++) c.Box(24, 20 + i * 7, 42, 21 + i * 7, new Color(0.5f, 0.45f, 0.35f, 1f));
                    break;
                case "campfire":
                    c.Line(14, 12, 50, 22, 5f, WoodDark);
                    c.Line(14, 22, 50, 12, 5f, Wood);
                    c.Poly(new[] { new Vector2(20, 20), new Vector2(44, 20), new Vector2(38, 40), new Vector2(32, 56), new Vector2(26, 40) }, new Color(1f, 0.5f, 0.1f, 1f));
                    c.Poly(new[] { new Vector2(26, 20), new Vector2(38, 20), new Vector2(35, 32), new Vector2(32, 42), new Vector2(29, 32) }, new Color(1f, 0.9f, 0.4f, 1f));
                    break;
                case "menu":
                    for (int i = 0; i < 3; i++) c.Box(14, 18 + i * 11, 50, 24 + i * 11, new Color(0.9f, 0.85f, 0.7f, 1f));
                    break;
                case "map":
                    c.Poly(new[] { new Vector2(10, 14), new Vector2(24, 18), new Vector2(40, 12), new Vector2(54, 16), new Vector2(54, 50), new Vector2(40, 46), new Vector2(24, 52), new Vector2(10, 48) }, new Color(0.85f, 0.78f, 0.6f, 1f));
                    c.Line(24, 18, 24, 52, 1.5f, new Color(0.55f, 0.48f, 0.35f, 1f));
                    c.Line(40, 12, 40, 46, 1.5f, new Color(0.55f, 0.48f, 0.35f, 1f));
                    c.Circle(33, 32, 3.5f, new Color(0.8f, 0.2f, 0.2f, 1f));
                    break;
                case "character":
                    c.Circle(32, 44, 9f, new Color(0.9f, 0.8f, 0.65f, 1f));
                    c.Poly(new[] { new Vector2(16, 10), new Vector2(48, 10), new Vector2(44, 32), new Vector2(20, 32) }, new Color(0.35f, 0.5f, 0.75f, 1f));
                    break;
                case "d20":
                {
                    var hex = new Vector2[6];
                    for (int i = 0; i < 6; i++) hex[i] = new Vector2(32 + Mathf.Cos(Mathf.PI / 6f + i * Mathf.PI / 3f) * 28f, 32 + Mathf.Sin(Mathf.PI / 6f + i * Mathf.PI / 3f) * 28f);
                    c.Poly(hex, new Color(0.18f, 0.14f, 0.24f, 1f));
                    c.Poly(new[] { new Vector2(32, 52), new Vector2(50, 22), new Vector2(14, 22) }, new Color(0.3f, 0.24f, 0.4f, 1f));
                    for (int i = 0; i < 6; i++) c.Line(hex[i].x, hex[i].y, hex[(i + 1) % 6].x, hex[(i + 1) % 6].y, 1.6f, GoldC);
                    c.Line(32, 52, 50, 22, 1.4f, GoldC);
                    c.Line(50, 22, 14, 22, 1.4f, GoldC);
                    c.Line(14, 22, 32, 52, 1.4f, GoldC);
                    break;
                }
                default: // passive / gwiazdka
                {
                    var star = new Vector2[10];
                    for (int i = 0; i < 10; i++)
                    {
                        float r = i % 2 == 0 ? 22f : 9f;
                        float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                        star[i] = new Vector2(32 + Mathf.Cos(a) * r, 32 + Mathf.Sin(a) * r);
                    }
                    c.Poly(star, GoldC);
                    break;
                }
            }

            c.Outline(new Color(0f, 0f, 0f, 0.75f));
            return c;
        }

        // ------------------------------------------------------------------ elementy interfejsu

        /// Panel z ciemnym wypełnieniem i złotą ramką (9-slice, ramka 14 px).
        public static Canvas Panel()
        {
            var c = new Canvas(64, 64);
            for (int y = 0; y < 64; y++)
            {
                float t = y / 63f;
                Color fill = Color.Lerp(new Color(0.045f, 0.038f, 0.032f, 1f), new Color(0.095f, 0.08f, 0.065f, 1f), t);
                for (int x = 0; x < 64; x++) c.Set(x, y, fill);
            }
            c.Frame(0, 1f, new Color(0f, 0f, 0f, 0.9f));
            c.Frame(2, 2f, GoldDark);
            c.Frame(3, 1f, GoldC);
            c.Frame(6, 1f, new Color(0.35f, 0.27f, 0.14f, 0.8f));
            foreach (Vector2 corner in new[] { new Vector2(6, 6), new Vector2(57, 6), new Vector2(6, 57), new Vector2(57, 57) })
            {
                c.Poly(new[] { corner + new Vector2(0, 4), corner + new Vector2(4, 0), corner + new Vector2(0, -4), corner + new Vector2(-4, 0) }, GoldC);
            }
            return c;
        }

        /// Slot (hotbar, plecak): ciemne pole z cienką ramką (9-slice, ramka 6 px).
        public static Canvas Slot()
        {
            var c = new Canvas(64, 64);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float d = Mathf.Max(Mathf.Abs(x - 31.5f), Mathf.Abs(y - 31.5f)) / 32f;
                    c.Set(x, y, Color.Lerp(new Color(0.11f, 0.1f, 0.09f, 1f), new Color(0.05f, 0.045f, 0.04f, 1f), d));
                }
            }
            c.Frame(0, 1f, new Color(0f, 0f, 0f, 1f));
            c.Frame(1, 1f, new Color(0.38f, 0.31f, 0.2f, 1f));
            return c;
        }

        /// Biała ramka karty (zabarwiana kolorem drużyny), środek przezroczysty (9-slice, ramka 6 px).
        public static Canvas CardFrame()
        {
            var c = new Canvas(64, 64);
            c.Frame(0, 1f, new Color(0f, 0f, 0f, 1f));
            c.Frame(1, 3f, Color.white);
            return c;
        }

        /// Wypełnione koło (maski, okrągłe przyciski).
        public static Canvas Circle(int size)
        {
            var c = new Canvas(size, size);
            c.Circle(size / 2f, size / 2f, size / 2f - 1f, Color.white);
            return c;
        }

        /// Złoty pierścień (obwódka portretu, przycisków, minimapy).
        public static Canvas Ring(int size, float thickness, bool teal)
        {
            var c = new Canvas(size, size);
            float r = size / 2f - thickness / 2f - 2f;
            Color main = teal ? new Color(0.3f, 0.85f, 0.85f, 1f) : GoldC;
            Color dark = teal ? new Color(0.1f, 0.4f, 0.45f, 1f) : GoldDark;
            if (teal)
            {
                for (int i = 0; i < 6; i++) c.Ring(size / 2f, size / 2f, r + i * 1.2f, 2f, new Color(0.3f, 0.9f, 0.9f, 0.12f - i * 0.018f));
            }
            c.Ring(size / 2f, size / 2f, r, thickness, dark);
            c.Ring(size / 2f, size / 2f, r, thickness * 0.55f, main);
            c.Ring(size / 2f, size / 2f, r - thickness / 2f, 1f, new Color(0f, 0f, 0f, 0.8f));
            return c;
        }

        /// Pionowy gradient (od przezroczystego u góry do ciemnego u dołu) pod tekst dialogu.
        public static Canvas Gradient()
        {
            var c = new Canvas(8, 128);
            for (int y = 0; y < 128; y++)
            {
                // Projekt jest w przestrzeni liniowej: czerń o alfie a ściemnia obraz do (1-a)^(1/2.2),
                // więc alfa jest przeliczona tak, żeby widoczne przyciemnienie szło płynnie od ~97% na dole do 0 u góry.
                float darkness = Mathf.SmoothStep(0.97f, 0f, Mathf.InverseLerp(0.45f, 1f, y / 127f));
                float a = 1f - Mathf.Pow(1f - darkness, 2.2f);
                for (int x = 0; x < 8; x++) c.Set(x, y, new Color(0.03f, 0.025f, 0.02f, a));
            }
            return c;
        }

        /// Ozdobnik (końce paska tur, linie nagłówków): romb z liniami.
        public static Canvas Ornament()
        {
            var c = new Canvas(96, 32);
            c.Line(4, 16, 92, 16, 1.5f, GoldDark);
            c.Poly(new[] { new Vector2(48, 28), new Vector2(60, 16), new Vector2(48, 4), new Vector2(36, 16) }, GoldDark);
            c.Poly(new[] { new Vector2(48, 24), new Vector2(56, 16), new Vector2(48, 8), new Vector2(40, 16) }, GoldC);
            c.Circle(20, 16, 3f, GoldC);
            c.Circle(76, 16, 3f, GoldC);
            return c;
        }

        /// Tarcza z KP (odznaka pod lalką postaci).
        public static Canvas ShieldBadge()
        {
            var c = new Canvas(96, 112);
            var outer = new[] { new Vector2(8, 104), new Vector2(88, 104), new Vector2(88, 54), new Vector2(48, 6), new Vector2(8, 54) };
            var inner = new[] { new Vector2(14, 98), new Vector2(82, 98), new Vector2(82, 56), new Vector2(48, 14), new Vector2(14, 56) };
            c.Poly(outer, GoldDark);
            c.Poly(inner, new Color(0.1f, 0.09f, 0.08f, 0.97f));
            return c;
        }

        /// Elipsa pod postacią w świecie (pierścień zaznaczenia, kolor nadawany w grze).
        public static Sprite WorldRing()
        {
            const int w = 64;
            const int h = 32;
            var c = new Canvas(w, h);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f - w / 2f) / (w / 2f - 1f);
                    float ny = (y + 0.5f - h / 2f) / (h / 2f - 1f);
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.85f) / 0.12f);
                    float fill = d < 0.85f ? 0.15f : 0f;
                    float a = Mathf.Max(ring, fill);
                    if (a > 0f) c.Set(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            return c.ToSprite(new Vector2(0.5f, 0.5f), Vector4.zero, 64f);
        }

        /// Minimapa: jeden piksel-blok na komórkę.
        public static Canvas Minimap(Color[,] cells, int pixelsPerCell)
        {
            int cw = cells.GetLength(0);
            int ch = cells.GetLength(1);
            var c = new Canvas(cw * pixelsPerCell, ch * pixelsPerCell);
            for (int x = 0; x < cw; x++)
            {
                for (int y = 0; y < ch; y++)
                {
                    c.Box(x * pixelsPerCell, y * pixelsPerCell, (x + 1) * pixelsPerCell, (y + 1) * pixelsPerCell, cells[x, y]);
                }
            }
            return c;
        }

        // ------------------------------------------------------------------ płótno

        /// Proste płótno RGBA z wygładzonymi kształtami i mieszaniem alfa.
        public class Canvas
        {
            public readonly int Width;
            public readonly int Height;
            private readonly Color[] _px;

            public Canvas(int width, int height)
            {
                Width = width;
                Height = height;
                _px = new Color[width * height];
            }

            public void Set(int x, int y, Color c)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height) return;
                _px[y * Width + x] = c;
            }

            /// Mieszanie alfa (`erase` = wycinanie do przezroczystości).
            private void Blend(int x, int y, Color c, float coverage, bool erase)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height || coverage <= 0f) return;
                int i = y * Width + x;
                if (erase)
                {
                    Color e = _px[i];
                    e.a *= 1f - Mathf.Clamp01(coverage);
                    _px[i] = e;
                    return;
                }

                float a = c.a * Mathf.Clamp01(coverage);
                Color dst = _px[i];
                float outA = a + dst.a * (1f - a);
                if (outA <= 0f)
                {
                    _px[i] = new Color(0, 0, 0, 0);
                    return;
                }
                _px[i] = new Color(
                    (c.r * a + dst.r * dst.a * (1f - a)) / outA,
                    (c.g * a + dst.g * dst.a * (1f - a)) / outA,
                    (c.b * a + dst.b * dst.a * (1f - a)) / outA,
                    outA);
            }

            public void Circle(float cx, float cy, float r, Color c, bool erase = false)
            {
                int x0 = Mathf.FloorToInt(cx - r - 1), x1 = Mathf.CeilToInt(cx + r + 1);
                int y0 = Mathf.FloorToInt(cy - r - 1), y1 = Mathf.CeilToInt(cy + r + 1);
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                        Blend(x, y, c, r - d + 0.5f, erase);
                    }
                }
            }

            public void Ring(float cx, float cy, float r, float thickness, Color c)
            {
                float half = thickness / 2f;
                int x0 = Mathf.FloorToInt(cx - r - half - 1), x1 = Mathf.CeilToInt(cx + r + half + 1);
                int y0 = Mathf.FloorToInt(cy - r - half - 1), y1 = Mathf.CeilToInt(cy + r + half + 1);
                for (int y = y0; y <= y1; y++)
                {
                    for (int x = x0; x <= x1; x++)
                    {
                        float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                        Blend(x, y, c, half - Mathf.Abs(d - r) + 0.5f, false);
                    }
                }
            }

            public void Line(float x0, float y0, float x1, float y1, float thickness, Color c)
            {
                float half = thickness / 2f;
                int minX = Mathf.FloorToInt(Mathf.Min(x0, x1) - half - 1), maxX = Mathf.CeilToInt(Mathf.Max(x0, x1) + half + 1);
                int minY = Mathf.FloorToInt(Mathf.Min(y0, y1) - half - 1), maxY = Mathf.CeilToInt(Mathf.Max(y0, y1) + half + 1);
                Vector2 a = new Vector2(x0, y0);
                Vector2 b = new Vector2(x1, y1);
                Vector2 ab = b - a;
                float len2 = Mathf.Max(0.0001f, ab.sqrMagnitude);

                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                        float d = Vector2.Distance(p, a + ab * t);
                        Blend(x, y, c, half - d + 0.5f, false);
                    }
                }
            }

            public void Box(float x0, float y0, float x1, float y1, Color c, bool erase = false)
            {
                for (int y = Mathf.FloorToInt(y0); y < Mathf.CeilToInt(y1); y++)
                {
                    for (int x = Mathf.FloorToInt(x0); x < Mathf.CeilToInt(x1); x++)
                    {
                        Blend(x, y, c, 1f, erase);
                    }
                }
            }

            /// Wypełniony wielokąt (test parzystości przecięć, z wygładzonym brzegiem).
            public void Poly(Vector2[] pts, Color c)
            {
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                foreach (Vector2 p in pts)
                {
                    minX = Mathf.Min(minX, p.x);
                    maxX = Mathf.Max(maxX, p.x);
                    minY = Mathf.Min(minY, p.y);
                    maxY = Mathf.Max(maxY, p.y);
                }

                for (int y = Mathf.FloorToInt(minY) - 1; y <= Mathf.CeilToInt(maxY) + 1; y++)
                {
                    for (int x = Mathf.FloorToInt(minX) - 1; x <= Mathf.CeilToInt(maxX) + 1; x++)
                    {
                        // 4 próbki na piksel = gładki brzeg
                        float coverage = 0f;
                        for (int s = 0; s < 4; s++)
                        {
                            float sx = x + 0.25f + (s % 2) * 0.5f;
                            float sy = y + 0.25f + (s / 2) * 0.5f;
                            if (Inside(pts, sx, sy)) coverage += 0.25f;
                        }
                        Blend(x, y, c, coverage, false);
                    }
                }
            }

            private static bool Inside(Vector2[] pts, float x, float y)
            {
                bool inside = false;
                for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                {
                    if ((pts[i].y > y) != (pts[j].y > y) &&
                        x < (pts[j].x - pts[i].x) * (y - pts[i].y) / (pts[j].y - pts[i].y) + pts[i].x)
                    {
                        inside = !inside;
                    }
                }
                return inside;
            }

            /// Prostokątna ramka o grubości `thickness`, odsunięta o `inset` od krawędzi.
            public void Frame(int inset, float thickness, Color c)
            {
                int t = Mathf.Max(1, Mathf.RoundToInt(thickness));
                Box(inset, inset, Width - inset, inset + t, c);
                Box(inset, Height - inset - t, Width - inset, Height - inset, c);
                Box(inset, inset + t, inset + t, Height - inset - t, c);
                Box(Width - inset - t, inset + t, Width - inset, Height - inset - t, c);
            }

            /// Ciemny kontur wokół nieprzezroczystych pikseli (czytelność ikon).
            public void Outline(Color c)
            {
                var copy = (Color[])_px.Clone();
                for (int y = 0; y < Height; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        if (copy[y * Width + x].a > 0.3f) continue;
                        float best = 0f;
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            for (int dx = -1; dx <= 1; dx++)
                            {
                                int nx = x + dx, ny = y + dy;
                                if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                                best = Mathf.Max(best, copy[ny * Width + nx].a);
                            }
                        }
                        if (best > 0.3f) Blend(x, y, c, best, false);
                    }
                }
            }

            public Texture2D ToTexture()
            {
                var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.SetPixels(_px);
                tex.Apply();
                return tex;
            }

            public Sprite ToSprite(Vector2 pivot, Vector4 border, float pixelsPerUnit = 100f)
            {
                Texture2D tex = ToTexture();
                return Sprite.Create(tex, new Rect(0, 0, Width, Height), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
            }
        }
    }
}
