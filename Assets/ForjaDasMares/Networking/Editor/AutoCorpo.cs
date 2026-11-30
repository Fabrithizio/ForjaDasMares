using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ForjaDasMares.Networking.Editor
{
    // Runs once by itself when the new hero bodies (Corpo.fbx, re-rigged in Mixamo in T-pose) are in the project:
    // rebuilds both heroes on the new bodies and takes the front/side photos (Logs/RevisaoDoCorpo/).
    // Writes Logs/corpo.txt. The same can be done by hand in Forja/Personagem.
    [InitializeOnLoad]
    static class AutoCorpo
    {
        const int Version = 11; // 1: Mixamo T-pose bodies · 2: unarmed set per body (SemArma) · 3: walk/run with root motion + one body per hero (CorpoUnico) · 4: hero run speed 4.5 · 5: female run = "Run Forward" · 6: male run = "Run Forward" · 7: both run with the same "Run Forward" (made for 4.3 m/s), rerun after Play interrupted v6 · 8: hero speed 6 (4.5 felt slow), weapon shapes measured, old grips cleared · 9: bow moves (Pro Longbow), second cleanup · 10: bow Super = jump · 11: bow Super = Arco_Cambalhota (flip) when present
        const string Root = "Assets/ForjaDasMares/Art/Personagens/";
        static AutoCorpo() { EditorApplication.update += Tentar; }
        static double proximaOlhada; static bool avisou;
        static void Tentar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (EditorApplication.timeSinceStartup < proximaOlhada) return;
            bool corpos = true;
            foreach (var g in ExpedicionarioInstaller.Genders) corpos &= File.Exists(Root + g + "/" + ExpedicionarioInstaller.Corpo);
            if (!corpos || EditorPrefs.GetInt("Forja.Corpo.Versao", 0) >= Version) { EditorApplication.update -= Tentar; return; }
            // The cleanup opens and saves the game scenes: never over unsaved work (looks again every 3 seconds).
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                {
                    proximaOlhada = EditorApplication.timeSinceStartup + 3;
                    if (!avisou) { avisou = true; File.WriteAllText("Logs/corpo.txt", DateTime.Now + "\nESPERANDO: salve a cena aberta (Ctrl+S).\n"); Debug.LogWarning("Forja: salve a cena aberta (Ctrl+S) para a limpeza dos heróis rodar."); }
                    return;
                }
            EditorApplication.update -= Tentar;
            var log = new System.Text.StringBuilder(DateTime.Now + "\n");
            Application.LogCallback grab = (text, trace, type) =>
            {
                if (text.StartsWith("PERSONAGENS_PRONTOS") || text.StartsWith("ANIMACOES_POR_ARMA") || text.StartsWith("REVISAO_CORPO") || type == LogType.Error || type == LogType.Exception)
                    log.AppendLine(text);
            };
            Application.logMessageReceived += grab;
            try
            {
                AssetDatabase.Refresh();
                Velocidade(log);
                FormaDasArmas.Medir(log);
                ExpedicionarioInstaller.Install();
                RevisaoDoCorpo.Revisar();
                if (EditorPrefs.GetInt("Forja.Corpo.Limpo", 0) < 2) { CorpoUnico.Limpar(); EditorPrefs.SetInt("Forja.Corpo.Limpo", 2); }
                log.AppendLine("CORPO_PRONTO (limpeza: Logs/limpeza-dos-herois.txt)");
                EditorPrefs.SetInt("Forja.Corpo.Versao", Version); // only when everything went through
            }
            catch (Exception e) { log.AppendLine("ERRO " + e); Debug.LogException(e); }
            finally { Application.logMessageReceived -= grab; File.WriteAllText("Logs/corpo.txt", log.ToString()); }
        }

        // The hero's run speed (Fabricio, 28/11: 4.5 felt slow; the hero spends a lot of the game without the mount).
        // Items can still add up to +25%; the wolf keeps its own speed (MontariaLobo.Velocidade).
        public const float CorridaDoHeroi = 6f;
        static void Velocidade(System.Text.StringBuilder log)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:HeroDefinition"))
            {
                var hero = AssetDatabase.LoadAssetAtPath<HeroDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (hero == null || Mathf.Approximately(hero.speed, CorridaDoHeroi)) continue;
                log.AppendLine("velocidade " + hero.name + ": " + hero.speed + " -> " + CorridaDoHeroi);
                hero.speed = CorridaDoHeroi;
                EditorUtility.SetDirty(hero);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
