using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForjaDasMares.Networking.Editor
{
    // Builds the game (Windows and the phone APK) with only the scenes the game uses today:
    // start menu, home village (prologue), the Refúgio and the places of the world map.
    public static class ForjaBuild
    {
        public const string Inicio = "Assets/ForjaDasMares/Scenes/Inicio.unity";
        public const string Vila = "Assets/ForjaDasMares/Scenes/RefugioAntigo.unity";
        public const string Cidade = "Assets/ForjaDasMares/Scenes/RefugioUltimoSino.unity";

        static string[] Cenas() =>
            new[] { Inicio, Vila, Cidade }.Concat(AreasInstaller.ScenePaths).Where(File.Exists).Distinct().ToArray();

        [MenuItem("Forja/Gerar jogo/Windows (Builds/Atual)")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64);

        [MenuItem("Forja/Gerar jogo/APK do celular (Builds/Atual/Android)")]
        public static void Android() => GerarAndroid(false);

        // With the phone on the cable (USB debugging on): builds, installs, opens the game and connects it to this Editor,
        // so the performance probe writes to Logs/desempenho.txt (02/12/2026).
        [MenuItem("Forja/Gerar jogo/APK e abrir no celular (cabo)")]
        public static void AndroidNoCabo() => GerarAndroid(true);

        static bool noCabo;
        const string PipelineDoPc = "Assets/Settings/PC_RPAsset.asset", PipelineDoCelular = "Assets/Settings/Mobile_RPAsset.asset";
        // The project always keeps the PC pipeline (the Editor and the Windows game); only the APK is built with the
        // Mobile one. Also repairs the project when the pipeline was left empty (everything pink), as on 02/12/2026.
        static void RestaurarPipeline()
        {
            var pc = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelineDoPc);
            if (pc != null && GraphicsSettings.defaultRenderPipeline != pc) { GraphicsSettings.defaultRenderPipeline = pc; Debug.Log("PIPELINE: o projeto voltou para " + PipelineDoPc); }
        }
        [InitializeOnLoadMethod]
        static void ConferirPipeline() => EditorApplication.delayCall += () => { if (!BuildPipeline.isBuildingPlayer) RestaurarPipeline(); };
        static void GerarAndroid(bool cabo)
        {
            noCabo = cabo;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android && !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            { EditorUtility.DisplayDialog("Forja", "Não consegui trocar a plataforma para Android.", "OK"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            bool ok = Build(BuildTarget.Android);
            string apk = Path.GetFullPath("Builds/Atual/Android/ForjaDasMares.apk");
            if (ok && File.Exists(apk)) { Debug.Log("APK_PRONTO " + apk); EditorUtility.RevealInFinder(apk); }
            else EditorUtility.DisplayDialog("Forja", "O APK NÃO foi gerado. Veja o erro vermelho no Console.", "OK");
        }

        // The game makes some materials while it runs (gate arrows, water, effects) by shader name. A shader only goes
        // into the phone build if some asset uses it, so one small material per shader lives in Resources.
        static void GarantirShaders()
        {
            const string folder = "Assets/ForjaDasMares/Resources/ShadersDoJogo";
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/ForjaDasMares/Resources", "ShadersDoJogo");
            foreach (var name in new[] { "Universal Render Pipeline/Lit", "Universal Render Pipeline/Unlit", "Universal Render Pipeline/Particles/Unlit", "Universal Render Pipeline/Simple Lit" })
            {
                var shader = Shader.Find(name); if (shader == null) continue;
                string path = folder + "/" + name.Replace("Universal Render Pipeline/", "").Replace("/", "_") + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path) == null) AssetDatabase.CreateAsset(new Material(shader), path);
            }
            AssetDatabase.SaveAssets();
        }

        static bool Build(BuildTarget target)
        {
            if (EditorUserBuildSettings.activeBuildTarget != target)
            { EditorUtility.DisplayDialog("Forja", "Troque a plataforma para " + target + " em File → Build Profiles antes de gerar.", "OK"); return false; }
            GarantirShaders();
            // The phone draws with the light Mobile pipeline (forward, no SSAO, no depth/opaque copies, 1 shadow cascade).
            // Before 02/12/2026 the APK used the PC one (SSAO, Forward+, 4 cascades, soft shadows): 5 FPS on the phone.
            var pipelineDoCelular = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelineDoCelular);
            if (target == BuildTarget.Android && pipelineDoCelular != null) GraphicsSettings.defaultRenderPipeline = pipelineDoCelular;
            string folder = target == BuildTarget.Android ? "Builds/Atual/Android" : "Builds/Atual/Windows";
            Directory.CreateDirectory(folder);
            try
            {
                // Windows packaged launchers can redirect the default Temp path; Gradle needs a stable one.
                if (target == BuildTarget.Android && Application.platform == RuntimePlatform.WindowsEditor)
                {
                    string javaTemp = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/JavaTmp"));
                    Directory.CreateDirectory(javaTemp);
                    Environment.SetEnvironmentVariable("TEMP", javaTemp); Environment.SetEnvironmentVariable("TMP", javaTemp);
                }
                PlayerSettings.productName = "Forja das Mares"; PlayerSettings.runInBackground = true;
                PlayerSettings.enableFrameTimingStats = true; // CPU and GPU time per frame for the performance probe
                if (target == BuildTarget.Android)
                {
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.forjadasmares.campaign");
                    PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                    PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                    PlayerSettings.Android.bundleVersionCode = Math.Max(55, PlayerSettings.Android.bundleVersionCode + 1);
                    PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;
                    EditorUserBuildSettings.buildAppBundle = false;
                }
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = Cenas(), target = target,
                    options = BuildOptions.Development | (target == BuildTarget.Android && noCabo ? BuildOptions.AutoRunPlayer | BuildOptions.ConnectWithProfiler : BuildOptions.None),
                    locationPathName = folder + (target == BuildTarget.Android ? "/ForjaDasMares.apk" : "/ForjaDasMares.exe")
                });
                Debug.Log("JOGO_GERADO " + target + " " + report.summary.result + " erros=" + report.summary.totalErrors);
                return report.summary.result == BuildResult.Succeeded;
            }
            finally { noCabo = false; RestaurarPipeline(); AssetDatabase.SaveAssets(); }
        }
    }
}
