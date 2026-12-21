using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Blue.EditorTools
{
    /// <summary>
    /// GitHub Actions (GameCI) ve yerel menü tarafından çağrılan derleme
    /// giriş noktası. Sahneyi kodla oluşturur (repoda .unity dosyası yok),
    /// WebGL hedefine derler ve sonucu net bir çıkış koduyla bildirir.
    /// </summary>
    public static class BuildScript
    {
        const string ScenePath = "Assets/Main.unity";
        const string OutputPath = "build/WebGL";

        [MenuItem("Blue/Build WebGL")]
        public static void PerformBuild()
        {
            // 1) Boş sahne üret: oyun zaten RuntimeInitializeOnLoadMethod ile
            //    kod kuruyor, sahnenin tek görevi build'e girmek.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Fail("Sahne kaydedilemedi: " + ScenePath);
                return;
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            // 2) Çıktı klasörü (GameCI varsayılanı: build/<platform>).
            Directory.CreateDirectory(OutputPath);

            // 3) Derle.
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Fail($"WebGL derlemesi başarısız: {summary.result} " +
                     $"(hata: {summary.totalErrors}, uyarı: {summary.totalWarnings})");
                return;
            }

            Debug.Log($"[Blue] WebGL derlemesi tamam: {OutputPath} " +
                      $"({summary.totalSize} bayt, {summary.totalTime})");

            // Batch modda (CI) süreci net kapat; editör menüsünden
            // çağrıldığında editör açık kalsın.
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }

        static void Fail(string message)
        {
            Debug.LogError("[Blue] " + message);
            // CI'da derleme hatasının kırmızı yanması için çıkışı zorla.
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
