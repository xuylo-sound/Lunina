using System.Collections.Generic;
using Lunina.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace Lunina.Vfx
{
    // Hand-drawn masks, shared by every instance. One unit per tile, point sampling at any zoom.
    internal static class PixelArt
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        private static Tile _wall;

        private static Sprite Make(string id, int width, int height, float units, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = id
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f,
                units, 0, SpriteMeshType.FullRect);
            sprite.name = id;
            Cache[id] = sprite;
            return sprite;
        }

        public static void DressItem(SpriteRenderer renderer)
        {
            if (renderer == null) return;
            string id = renderer.gameObject.name;
            if (!Cache.TryGetValue(id, out var sprite) || sprite == null)
            {
                string[] rows;
                Color ink = new Color(.09f, .06f, .14f);
                Color tint = renderer.color;
                switch (id)
                {
                    case "key":
                        rows = new[] {
                            "..####......", ".#++oo#.....", "#+o..oo#....", "#oo..oo#....",
                            ".#oooo#.....", "..###oo#....", ".....#oo#...", "......#oo#..",
                            ".......#oo#.", "......#oo#o#", ".......##oo#", ".........##." };
                        break;
                    case "coin":
                        rows = new[] {
                            "....####....", "..##++++##..", ".#+oooooos#.", ".#ooossooos#",
                            "#+oos++soos#", "#+oos++soos#", "#ooos++soos#", "#ooos++soos#",
                            ".#ooossoos#.", ".#soooooss#.", "..##ssss##..", "....####...." };
                        break;
                    case "bag":
                        rows = new[] {
                            "...##..##...", "...#o##o#...", "....#oo#....", "...#++++#...",
                            "..#oooooo#..", ".#+oo+ooos#.", ".#oo+++oos#.", "#+oo++oooss#",
                            "#oooo++ooss#", "#soo+++ooss#", ".#sssoosss#.", "..########.." };
                        break;
                    case "gold":
                        rows = new[] {
                            "...#######..", "..#+++++++#.", ".#ooooooos#.", "#+++++++oss#",
                            "#ooooooo#ss#", "#ooooooo#s#.", "##########.." };
                        break;
                    case "cash":
                        tint = new Color(.36f, .9f, .65f);
                        rows = new[] {
                            "############", "#+ooo++ooo+#", "#o##o++o##o#", "#oooo++oooo#",
                            "#+ooo++ooo+#", "#ssss++ssss#", "############" };
                        break;
                    default: return;
                }
                int w = rows[0].Length;
                var pixels = new Color32[w * rows.Length];
                for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < w; x++)
                {
                    char c = rows[y][x];
                    pixels[(rows.Length - y - 1) * w + x] = c == '.' ? Color.clear :
                        c == '#' ? ink : c == '+' ? Color.Lerp(tint, Color.white, .74f) :
                        c == 's' ? Color.Lerp(tint, ink, .43f) : tint;
                }
                sprite = Make(id, w, rows.Length, 7f, pixels);
            }
            renderer.sprite = sprite;
            renderer.color = Color.white;
            renderer.transform.localRotation = Quaternion.identity;
        }

        private static Sprite Surface(string id)
        {
            if (Cache.TryGetValue(id, out var sprite) && sprite != null) return sprite;
            const int n = 32;
            var pixels = new Color32[n * n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int grain = (x * 719 + y * 351 + x * y * 13) % 29;
                float shade = .91f + grain * .003f;
                if (id == "Masonry")
                {
                    int u = (x + (y < 16 ? 16 : 0)) % 32, v = y % 16;
                    if (u == 0 || v < 2) shade = .54f;
                    else if (v == 15 || u == 1) shade = 1f;
                    else if (v < 5 || u > 29) shade *= .8f;
                    else if (grain < 2) shade *= .82f;
                }
                else if (id == SceneNames.BankHeist)
                {
                    if (x == 0 || y == 0) shade = .68f;
                    if (Mathf.Min(x, n - x) + Mathf.Min(y, n - y) < 4) shade = .59f;
                    if (x == 2 || y == 2) shade = 1f;
                }
                else if (id == SceneNames.Alleys)
                {
                    if (grain < 3) shade = .7f;
                    if ((x + 3 * y) % 17 < 6 && y % 9 == 0) shade = 1f;
                }
                else if (x == 0 || y == 0 || (grain == 3 && x % 4 < 2)) shade = .65f;
                pixels[y * n + x] = new Color(shade, shade, shade);
            }
            return Make(id, n, n, n, pixels);
        }

        public static void DressScene(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == SceneNames.MainMenu || scene.name == SceneNames.MountOlympus) return;
            var map = Object.FindObjectOfType<Tilemap>();
            if (map == null) return;
            var tiles = new TileBase[map.GetUsedTilesCount()];
            map.GetUsedTilesNonAlloc(tiles);
            if (tiles.Length == 1 && tiles[0] is Tile original)
            {
                if (_wall == null)
                {
                    _wall = Object.Instantiate(original);
                    _wall.sprite = Surface("Masonry");
                }
                map.SwapTile(original, _wall);
            }
            var floor = GameObject.Find("Floor")?.GetComponent<SpriteRenderer>();
            if (floor == null) return;
            var size = floor.bounds.size;
            floor.sprite = Surface(scene.name);
            floor.transform.localScale = Vector3.one;
            floor.drawMode = SpriteDrawMode.Tiled;
            floor.size = size;
        }
    }
}
