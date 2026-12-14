using System.IO;
using Lunina.Dialogue;
using UnityEditor;
using UnityEngine;

namespace Lunina.EditorTools
{
    /// <summary>
    /// Compiles raw dialogue from the workspace's source/dialogue folder (outside the Unity project)
    /// into DialogueDatabase assets under Assets/Resources/Dialogue. Audio column values are resolved
    /// to clips in Assets/Audio/Dialogue by file name. Re-run after editing the CSV/JSON files.
    /// </summary>
    public static class DialogueImporter
    {
        public const string OutputFolder = "Assets/Resources/Dialogue";
        private const string AudioFolder = "Assets/Audio/Dialogue";

        /// <summary>Absolute path of &lt;workspace&gt;/source/dialogue (the project lives in &lt;workspace&gt;/Game).</summary>
        public static string SourceFolder =>
            Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "source", "dialogue"));

        [MenuItem("Lunina/Import Dialogue (source -> game)")]
        public static void ImportAll()
        {
            var source = SourceFolder;
            if (!Directory.Exists(source))
            {
                Debug.LogError($"[DialogueImporter] Source folder not found: {source}");
                return;
            }

            Directory.CreateDirectory(OutputFolder);
            var imported = 0;

            foreach (var file in Directory.GetFiles(source))
            {
                var ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext != ".csv" && ext != ".json") continue;

                var name = Path.GetFileNameWithoutExtension(file);
                var entries = DialogueParser.Parse(File.ReadAllText(file), name);
                foreach (var entry in entries) entry.Voice = FindClip(entry.AudioName);

                var assetPath = $"{OutputFolder}/{name}.asset";
                var db = AssetDatabase.LoadAssetAtPath<DialogueDatabase>(assetPath);
                if (db == null)
                {
                    db = ScriptableObject.CreateInstance<DialogueDatabase>();
                    AssetDatabase.CreateAsset(db, assetPath);
                }

                db.ReplaceEntries(entries);
                EditorUtility.SetDirty(db);
                imported++;
                Debug.Log($"[DialogueImporter] {name}: {entries.Count} lines -> {assetPath}");
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[DialogueImporter] Imported {imported} file(s) from {source}");
        }

        private static AudioClip FindClip(string clipName)
        {
            if (string.IsNullOrEmpty(clipName) || !AssetDatabase.IsValidFolder(AudioFolder)) return null;

            foreach (var guid in AssetDatabase.FindAssets($"{clipName} t:AudioClip", new[] { AudioFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == clipName)
                    return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }

            Debug.LogWarning($"[DialogueImporter] Audio clip '{clipName}' not found in {AudioFolder}");
            return null;
        }
    }
}
