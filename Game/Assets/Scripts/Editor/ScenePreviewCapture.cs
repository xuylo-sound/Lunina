using System.IO;
using Lunina.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lunina.EditorTools
{
    /// <summary>
    /// Renders each prototype scene's main camera (in edit mode, as authored) to
    /// &lt;workspace&gt;/source/docs/previews/&lt;Scene&gt;.png. Quick visual check of layouts and art placement.
    /// Batch (needs a GPU, so no -nographics): -executeMethod Lunina.EditorTools.ScenePreviewCapture.CaptureAll
    /// </summary>
    public static class ScenePreviewCapture
    {
        [MenuItem("Lunina/Capture Scene Previews")]
        public static void CaptureAll()
        {
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "source", "docs", "previews"));
            Directory.CreateDirectory(output);

            foreach (var scene in new[] { SceneNames.MainMenu, SceneNames.BankHeist, SceneNames.Alleys, SceneNames.Dungeon, SceneNames.Stairs, SceneNames.MountOlympus })
            {
                EditorSceneManager.OpenScene($"Assets/Scenes/{scene}.unity");
                var cam = Camera.main;
                if (cam == null) continue;

                // Top-down cameras follow the player at runtime; frame the player for the preview.
                var player = GameObject.FindWithTag("Player");
                var original = cam.transform.position;
                if (player != null && scene != SceneNames.MountOlympus && scene != SceneNames.MainMenu)
                    cam.transform.position = scene == SceneNames.Stairs
                        ? new Vector3(12f, player.transform.position.y + 5f, original.z)
                        : new Vector3(player.transform.position.x + 4f, player.transform.position.y - 1f, original.z);

                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(output, $"{scene}.png"), tex.EncodeToPNG());

                cam.targetTexture = null;
                RenderTexture.active = null;
                cam.transform.position = original;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
                Debug.Log($"[ScenePreviewCapture] {scene} -> {output}");
            }
        }
    }
}
