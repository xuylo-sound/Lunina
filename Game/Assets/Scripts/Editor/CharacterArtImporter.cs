using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Lunina.EditorTools
{
    /// <summary>
    /// Brings character drawings from the workspace's perosnalsource folder (outside the Unity project)
    /// into Assets/Art/Characters as pixel-art sprites: trims the transparent margin, then imports with
    /// point filtering and PPU = height, so every character sprite is exactly 1 world unit tall
    /// (the scene builder scales it to the character's height).
    ///
    /// Files are matched by name prefix (case-insensitive), e.g. HEROperson.png -> Hero.png.
    /// Characters without a file keep their placeholder shapes.
    /// </summary>
    public static class CharacterArtImporter
    {
        public const string OutputFolder = "Assets/Art/Characters";

        /// <summary>Source file prefix -> sprite name used by the scene builder, and whether it is pixel art.</summary>
        private static readonly (string Prefix, string Sprite, bool PixelArt)[] Map =
        {
            ("HERO", "Hero", true),          // player
            ("FSB", "Guard", true),          // bank guard (ГБР)
            ("CHIKATILO", "Keeper", true),   // dungeon antagonist
            ("BOSS", "Boss", false),         // Mount Olympus boss body (photo, smooth filtering)
            ("hit", "Hit", false),           // punch visual in the boss arena
        };

        private static readonly string[] SourceFolderNames = { "perosnalsource", "personalsource" };

        public static string SourceFolder
        {
            get
            {
                var workspace = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
                foreach (var name in SourceFolderNames)
                {
                    var path = Path.Combine(workspace, name);
                    if (Directory.Exists(path)) return path;
                }
                return Path.Combine(workspace, SourceFolderNames[0]);
            }
        }

        [MenuItem("Lunina/Import Final Art")]
        public static void ImportFinalArt()
        {
            const string folder="Assets/Resources/FinalArt";
            Directory.CreateDirectory(folder);
            foreach(string key in new[]{"HEROperson","CHIKATILOperson","MAGNAT","GUN","OT_BEDRA","END","TELEPHONE"})
            {
                string path=folder+"/"+key+".png";
                File.Copy(Path.Combine(SourceFolder,key+".png"),path,true);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=TextureImporterType.Sprite;
                importer.spriteImportMode=SpriteImportMode.Single;
                importer.spritePixelsPerUnit=key=="GUN" ? 887 : 100;
                importer.alphaIsTransparency=true;
                importer.mipmapEnabled=true;
                importer.filterMode=FilterMode.Trilinear;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
        }

        public static void BuildFinalArt()
        {
            ImportFinalArt();
            PracticeBuild.Build();
        }

        [MenuItem("Lunina/Import Character Art")]
        public static void ImportAll()
        {
            var source = SourceFolder;
            if (!Directory.Exists(source))
            {
                Debug.LogWarning($"[CharacterArtImporter] No character folder at {source}; placeholders will be used.");
                return;
            }

            Directory.CreateDirectory(OutputFolder);
            foreach (var file in Directory.GetFiles(source, "*.png"))
            {
                var fileName = Path.GetFileName(file);
                foreach (var (prefix, sprite, pixelArt) in Map)
                {
                    if (!fileName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                    Import(file, sprite, pixelArt);
                    break;
                }
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Imported sprite for a character, or null if the drawing doesn't exist (use a placeholder).</summary>
        public static Sprite Load(string spriteName) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{OutputFolder}/{spriteName}.png");

        private static void Import(string sourceFile, string spriteName, bool pixelArt)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(File.ReadAllBytes(sourceFile)))
            {
                Debug.LogError($"[CharacterArtImporter] Could not read {sourceFile}");
                return;
            }

            var cropped = CropToContent(tex, padding: 2);
            var path = $"{OutputFolder}/{spriteName}.png";
            File.WriteAllBytes(path, cropped.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = cropped.height; // 1 unit tall
            importer.filterMode = pixelArt ? FilterMode.Point : FilterMode.Bilinear; // crisp pixels vs smooth art
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            Debug.Log($"[CharacterArtImporter] {Path.GetFileName(sourceFile)} -> {path} ({cropped.width}x{cropped.height})");
            UnityEngine.Object.DestroyImmediate(cropped);
        }

        private static Texture2D CropToContent(Texture2D tex, int padding)
        {
            var pixels = tex.GetPixels32();
            int minX = tex.width, minY = tex.height, maxX = -1, maxY = -1;
            for (var y = 0; y < tex.height; y++)
            for (var x = 0; x < tex.width; x++)
            {
                if (pixels[y * tex.width + x].a <= 10) continue;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }

            if (maxX < 0) return UnityEngine.Object.Instantiate(tex); // fully transparent: keep as is

            minX = Mathf.Max(0, minX - padding);
            minY = Mathf.Max(0, minY - padding);
            maxX = Mathf.Min(tex.width - 1, maxX + padding);
            maxY = Mathf.Min(tex.height - 1, maxY + padding);

            var w = maxX - minX + 1;
            var h = maxY - minY + 1;
            var result = new Texture2D(w, h, TextureFormat.RGBA32, false);
            result.SetPixels(tex.GetPixels(minX, minY, w, h));
            result.Apply();
            return result;
        }
    }
}
