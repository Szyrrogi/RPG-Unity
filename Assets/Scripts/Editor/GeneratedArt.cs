using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using RPG.Prototype;

namespace RPG.EditorTools
{
    /// Zapisuje sprite'y generowane w kodzie (skrzynie, wilki, grafiki interfejsu) jako pliki PNG w Assets/Generated,
    /// żeby obiekty w scenie miały trwałe grafiki.
    public static class GeneratedArt
    {
        private const string Folder = "Assets/Generated";
        private const string UiFolder = "Assets/Generated/UI";

        /// Sprite świata (piksel-art, PPU 64). Plik tworzony jest tylko raz.
        public static Sprite Ensure(string name, Func<Sprite> generator, Vector2 pivot)
        {
            string path = $"{Folder}/{name}.png";
            if (!File.Exists(path))
            {
                EnsureFolder(Folder);
                Sprite sprite = generator();
                Write(path, sprite.texture, pivot, Vector4.zero, 64f, FilterMode.Point);
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// Grafika interfejsu z płótna UiArt. Zapisywana przy każdej przebudowie (zmiany w kodzie od razu trafiają do sceny).
        /// `border` = ramka 9-slice w pikselach (lewo, dół, prawo, góra).
        public static Sprite Ui(string name, UiArt.Canvas canvas, Vector4 border, FilterMode filter = FilterMode.Bilinear)
        {
            EnsureFolder(Folder);
            EnsureFolder(UiFolder);
            string path = $"{UiFolder}/{name}.png";
            Texture2D texture = canvas.ToTexture();
            Write(path, texture, new Vector2(0.5f, 0.5f), border, 100f, filter);
            UnityEngine.Object.DestroyImmediate(texture);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// Kafel podłogi (Tile) z sprite'a generowanego w kodzie (64x32, pivot w środku).
        public static TileBase EnsureTile(string name, Func<Sprite> generator)
        {
            Sprite sprite = Ensure(name, generator, new Vector2(0.5f, 0.5f));
            string path = $"{Folder}/{name}_kafel.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = sprite;
                AssetDatabase.CreateAsset(tile, path);
            }
            else if (tile.sprite != sprite)
            {
                tile.sprite = sprite;
                EditorUtility.SetDirty(tile);
            }
            return tile;
        }

        /// Gotowy obraz w projekcie (np. wygenerowany przez AI w Assets/Generated/Karczma) jako sprite świata:
        /// PPU 64, filtr punktowy, podany pivot. Ustawienia importu poprawiane tylko, gdy się różnią.
        public static Sprite Imported(string path, Vector2 pivot)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"Brak grafiki: {path}");
                return null;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool ok = importer.textureType == TextureImporterType.Sprite
                      && importer.spriteImportMode == SpriteImportMode.Single
                      && Mathf.Approximately(importer.spritePixelsPerUnit, 64f)
                      && importer.filterMode == FilterMode.Point
                      && importer.textureCompression == TextureImporterCompression.Uncompressed
                      && settings.spriteAlignment == (int)SpriteAlignment.Custom
                      && (settings.spritePivot - pivot).sqrMagnitude < 1e-6f;
            if (!ok) Configure(importer, pivot, Vector4.zero, 64f, FilterMode.Point);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// Malowana postać (bohaterowie w stylu komiksu): większa rozdzielczość, wygładzanie, pivot w stopach.
        public static Sprite ImportedCharacter(string path, float ppu, Vector2 pivot)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"Brak grafiki: {path}");
                return null;
            }
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool ok = importer.textureType == TextureImporterType.Sprite
                      && Mathf.Approximately(importer.spritePixelsPerUnit, ppu)
                      && importer.filterMode == FilterMode.Bilinear
                      && (settings.spritePivot - pivot).sqrMagnitude < 1e-6f;
            if (!ok) Configure(importer, pivot, Vector4.zero, ppu, FilterMode.Bilinear);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// Tekstura powtarzalna (mgła): zapisywana przy każdej przebudowie, zawijanie Repeat, wygładzanie.
        public static Sprite Tiling(string name, Texture2D texture, float ppu)
        {
            EnsureFolder(Folder);
            string path = $"{Folder}/{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Configure(importer, new Vector2(0.5f, 0.5f), Vector4.zero, ppu, FilterMode.Bilinear);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// Obraz interfejsu w projekcie (tło kreatora, kadr komiksu): sprite z wygładzaniem, PPU 100.
        public static Sprite ImportedUi(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"Brak obrazu: {path}");
                return null;
            }

            bool ok = importer.textureType == TextureImporterType.Sprite
                      && importer.spriteImportMode == SpriteImportMode.Single
                      && importer.filterMode == FilterMode.Bilinear
                      && importer.textureCompression == TextureImporterCompression.Uncompressed;
            if (!ok) Configure(importer, new Vector2(0.5f, 0.5f), Vector4.zero, 100f, FilterMode.Bilinear);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void Write(string path, Texture2D texture, Vector2 pivot, Vector4 border, float ppu, FilterMode filter)
        {
            File.WriteAllBytes(path, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            Configure((TextureImporter)AssetImporter.GetAtPath(path), pivot, border, ppu, filter);
        }

        private static void Configure(TextureImporter importer, Vector2 pivot, Vector4 border, float ppu, FilterMode filter)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = filter;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteBorder = border;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            int slash = folder.LastIndexOf('/');
            AssetDatabase.CreateFolder(folder.Substring(0, slash), folder.Substring(slash + 1));
        }
    }
}
