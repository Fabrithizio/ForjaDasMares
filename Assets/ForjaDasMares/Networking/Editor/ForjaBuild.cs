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

        // (06/12/2026) The APK to play: no debugger, no developer panel, no error console on the screen.
        [MenuItem("Forja/Gerar jogo/APK para jogar (sem depurador)")]
        public static void AndroidParaJogar() { paraJogar = true; GerarAndroid(false); }
        // (09/12/2026) The real game (no TESTE, no debugger) straight onto the phone on the cable.
        [MenuItem("Forja/Gerar jogo/APK para jogar direto no celular (cabo)")]
        public static void AndroidParaJogarNoCabo() { paraJogar = true; GerarAndroid(true); }
        [MenuItem("Forja/Gerar jogo/APK de teste (com depurador)")]
        public static void Android() => GerarAndroid(false);
        static bool paraJogar, comTeste;
        // (06/12/2026) Like the APK to play (no debugger, no error console), but with the TESTE tab and its cheats.
        [MenuItem("Forja/Gerar jogo/APK para jogar com TESTE (sem depurador)")]
        public static void AndroidComTeste() { comTeste = true; GerarAndroid(false); }
        [MenuItem("Forja/Gerar jogo/APK com TESTE direto no celular (cabo)")]
        public static void AndroidComTesteNoCabo() { comTeste = true; GerarAndroid(true); }

        // (11/12/2026, Fabricio: "tenho que ter uma forma de atualizar o jogo via cabo mais rápido") For testing on the
        // cable while working: IL2CPP in its fast-to-build form (smaller generated C++, compiled without optimising,
        // only what changed is compiled again), a development build, and "patch": after the first time only what
        // changed goes to the phone. With TESTE. (Mono would be faster still, but on Android it only makes 32-bit
        // ARMv7 and many new phones are 64-bit only — the first try failed with "Target architecture not specified".)
        // Not for measuring FPS or for giving to players: use the normal APKs for that.
        [MenuItem("Forja/Gerar jogo/RÁPIDO: atualizar o celular pelo cabo (teste)")]
        public static void AndroidRapido() { rapido = true; comTeste = true; GerarAndroid(true); }
        static bool rapido;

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
            bool eraRapido = rapido;
            bool ok = Build(BuildTarget.Android);
            if (eraRapido)
            {
                if (ok) Debug.Log("APK_RAPIDO pronto e enviado ao celular");
                else EditorUtility.DisplayDialog("Forja", "A atualização rápida falhou. Veja o erro vermelho no Console. Se for a primeira vez ou o celular trocou, use \"APK com TESTE direto no celular (cabo)\" uma vez.", "OK");
                return;
            }
            string apk = Path.GetFullPath("Builds/Atual/Android/Raizheim.apk");
            if (ok && File.Exists(apk)) EditorUtility.DisplayDialog("Forja", "APK pronto:\n" + apk + "\n\nCopie para o celular e instale (é o mesmo nome do anterior: ele atualiza).", "OK");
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

        // 12/12/2026: the game's icon (Fabricio's tree with the bell, made in Gemini). Android: the adaptive icon (the
        // phone cuts it as a circle, drop or rounded square; the tree sits inside the safe middle), round and legacy;
        // PC: the same square picture. Files in Art/Icone.
        const string PastaDoIcone = "Assets/ForjaDasMares/Art/Icone/";
        static void AplicarIcone()
        {
            var quadrado = AssetDatabase.LoadAssetAtPath<Texture2D>(PastaDoIcone + "Icone_Raizheim.png");
            var frente = AssetDatabase.LoadAssetAtPath<Texture2D>(PastaDoIcone + "Icone_Adaptavel_Frente.png");
            var fundo = AssetDatabase.LoadAssetAtPath<Texture2D>(PastaDoIcone + "Icone_Adaptavel_Fundo.png");
            if (quadrado == null) { Debug.LogWarning("ICONE: Art/Icone/Icone_Raizheim.png não encontrado; fica o ícone que já estava."); return; }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { quadrado }, IconKind.Any);
            foreach (var tipo in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                var icones = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, tipo);
                bool adaptavel = tipo.ToString().IndexOf("Adaptive", StringComparison.OrdinalIgnoreCase) >= 0;
                foreach (var icone in icones)
                {
                    if (adaptavel && frente != null && fundo != null) icone.SetTextures(fundo, frente);   // layer 0 = background, 1 = foreground
                    else icone.SetTexture(quadrado);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, tipo, icones);
            }
            Debug.Log("ICONE: ícone do Raizheim aplicado (PC e Android).");
        }

        [MenuItem("Forja/Gerar jogo/Aplicar o ícone do jogo agora")]
        static void AplicarIconeAgora() { AplicarIcone(); AssetDatabase.SaveAssets(); }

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
                PlayerSettings.productName = "Raizheim"; PlayerSettings.companyName = "Raizheim"; PlayerSettings.runInBackground = true; // 08/12/2026: the game is called Raizheim
                AplicarIcone();
                PlayerSettings.enableFrameTimingStats = true; // CPU and GPU time per frame for the performance probe
                if (target == BuildTarget.Android)
                {
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.raizheim.jogo"); // new name = new app on the phone (uninstall the old Forja das Mares)
                    PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                    PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android, rapido ? Il2CppCompilerConfiguration.Debug : Il2CppCompilerConfiguration.Release);
                    PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, rapido ? Il2CppCodeGeneration.OptimizeSize : Il2CppCodeGeneration.OptimizeSpeed);
                    PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                    if (!rapido) PlayerSettings.Android.bundleVersionCode = Math.Max(55, PlayerSettings.Android.bundleVersionCode + 1);
                    PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;
                    EditorUserBuildSettings.buildAppBundle = false;
                }
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = Cenas(), target = target,
                    options = rapido ? BuildOptions.Development | BuildOptions.PatchPackage | BuildOptions.AutoRunPlayer :
                        (paraJogar || comTeste ? BuildOptions.None : BuildOptions.Development)
                        | (target == BuildTarget.Android && noCabo ? BuildOptions.AutoRunPlayer | (paraJogar || comTeste ? BuildOptions.None : BuildOptions.ConnectWithProfiler) : BuildOptions.None),
                    extraScriptingDefines = comTeste ? new[] { "FORJA_TESTE" } : null,
                    locationPathName = folder + (target == BuildTarget.Android ? "/Raizheim.apk" : "/Raizheim.exe")
                });
                Debug.Log("JOGO_GERADO " + target + " " + report.summary.result + " erros=" + report.summary.totalErrors);
                return report.summary.result == BuildResult.Succeeded;
            }
            finally { noCabo = false; paraJogar = false; comTeste = false; rapido = false; RestaurarPipeline(); AssetDatabase.SaveAssets(); }
        }
    }
}
