using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Lunina.EditorTools
{
    public static class PracticeBuild
    {
        [MenuItem("Lunina/Build Windows x64")]
        public static void Build()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length != 6 || scenes[0] != "Assets/Scenes/MainMenu.unity" || scenes.Any(s => !File.Exists(s)))
                throw new BuildFailedException("Проверьте шесть сцен в Build Settings. Первой должна быть MainMenu.");

            const string path = "Builds/Windows/Lunina.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report = BuildPipeline.BuildPlayer(scenes, path, BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Сборка не завершена. Ошибок — {report.summary.totalErrors}");
            Debug.Log($"Lunina — {Path.GetFullPath(path)}");
        }
    }
}
