using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ForjaDasMares.Networking.Editor
{
    // One body per hero (decided with Fabricio, 28/11/2026).
    // Before: every hero carried the old test bodies (Brasa/EmberHero, SapphireMage, grey placeholders, helmet, visor...)
    // hidden inside it, and the Expedicionário was placed on top of them. Now:
    //  1. In every scene of the game (and any prefab) each hero slot (HeroVisual_*) keeps only one empty "Corpo"
    //     (HeroModelView); the chosen body goes inside it while playing. The old pieces are deleted.
    //     A piece that something still points to is NOT deleted (it is written in the log instead).
    //  2. The files of the old bodies (Art/Characters) and the replaced hero files go to the Windows Recycle Bin,
    //     only if nothing in the project uses them any more.
    // Report: Logs/limpeza-dos-herois.txt. Runs from AutoCorpo; by hand: Forja/Personagem/Limpar bonecos antigos.
    public static class CorpoUnico
    {
        const string R = "Assets/ForjaDasMares/";
        // Old pieces hanging directly under the hero (the grey test body).
        static readonly string[] PecasVelhas = { "Body_Geometric", "AttackIndicator_Geometric", "WeaponPivot_Geometric", "Facing_Visor", "Helmet_Geometric" };
        // Files that may go once nothing uses them.
        // 29/11: also the crash-recovery scenes Unity left (they were what still held the old bodies) and the
        // Unity template's tutorial folder.
        static readonly string[] PastasVelhas = { R + "Art/Characters", "Assets/_Recovery", "Assets/TutorialInfo" };
        static readonly string[] ArquivosVelhos =
        {
            R + "Art/Personagens/Masculino/Modelo.fbx", R + "Art/Personagens/Feminino/Modelo.fbx",       // bodies before Mixamo
            R + "Art/Personagens/Animacoes/Parado.fbx", R + "Art/Personagens/Animacoes/Parado_Olhando.fbx",  // replaced by SemArma
            R + "Art/Personagens/Animacoes/Andar.fbx", R + "Art/Personagens/Animacoes/Correr.fbx",
            R + "Art/Personagens/Animacoes/Correr_Rapido.fbx",
            R + "Scripts/Presentation/PrismaCastingView.cs",                                              // marker of the old mage body
            // Demo scenes and spare install packages of the store packs (the game uses only some of their models/effects).
            "Assets/Nicrom/Shaders/Wind/Demo/LPW_Prefabs.unity", "Assets/Nicrom/Shaders/Wind/Demo/LPW_Demo.unity",
            "Assets/Patchmesh/Free Sample Stylized Hand-Painted Plant & Flower Pack/Demo Scene.unity",
            "Assets/JMO Assets/Cartoon FX Remaster/CFXRF Demo.unity",
            "Assets/Stylized Plants in Pots/Scenes/SPP_1_Prefab_Scene.unity",
            "Assets/Ornamental Flower Set/Resources/Furniture01/Scenes/SampleScene.unity",
            "Assets/Stylized Plants in Pots/Render Pipeline/Stylized Plants in Pots (HDRP).unitypackage",
            "Assets/Stylized Plants in Pots/Render Pipeline/Stylized Plants in Pots (URP).unitypackage",
            "Assets/JMO Assets/Cartoon FX FREE (old legacy effects).unitypackage",
        };
        // Old installer of the test bodies: nothing calls it any more and it points at the old Brasa files.
        static readonly string[] CodigoMorto = { R + "Networking/Editor/ArsenalInstaller.cs" };

        [MenuItem("Forja/Personagem/Limpar bonecos antigos")]
        static void Menu() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Limpar(); }

        public static void Limpar()
        {
            var log = new StringBuilder("Limpeza dos heróis " + System.DateTime.Now + "\n");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                int cenas = 0;
                foreach (var entry in EditorBuildSettings.scenes)
                {
                    if (!File.Exists(entry.path)) continue;
                    var scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                    bool mudou = false;
                    foreach (var root in scene.GetRootGameObjects())
                        foreach (var hero in root.GetComponentsInChildren<HeroPresentation>(true))
                            mudou |= LimparHeroi(hero, scene.GetRootGameObjects(), log, entry.path);
                    if (mudou) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); cenas++; }
                }
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { R.TrimEnd('/') }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (asset == null || asset.GetComponentInChildren<HeroPresentation>(true) == null) continue;
                    var contents = PrefabUtility.LoadPrefabContents(path);
                    try
                    {
                        bool mudou = false;
                        foreach (var hero in contents.GetComponentsInChildren<HeroPresentation>(true)) mudou |= LimparHeroi(hero, new[] { contents }, log, path);
                        if (mudou) PrefabUtility.SaveAsPrefabAsset(contents, path);
                    }
                    finally { PrefabUtility.UnloadPrefabContents(contents); }
                }
                log.AppendLine("cenas alteradas: " + cenas);
                AssetDatabase.SaveAssets();
                ArquivosSemUso(log);
                ForaDeResources(log);
            }
            catch (System.Exception e) { log.AppendLine("ERRO " + e); Debug.LogException(e); }
            finally
            {
                if (setup != null && setup.Length > 0 && setup.All(s => File.Exists(s.path))) EditorSceneManager.RestoreSceneManagerSetup(setup);
                Directory.CreateDirectory("Logs");
                File.WriteAllText("Logs/limpeza-dos-herois.txt", log.ToString());
            }
        }

        static bool LimparHeroi(HeroPresentation hero, GameObject[] roots, StringBuilder log, string where)
        {
            bool mudou = false;
            var slots = new List<Transform>();
            var models = new SerializedObject(hero).FindProperty("models");
            for (int i = 0; models != null && i < models.arraySize; i++)
                if (models.GetArrayElementAtIndex(i).objectReferenceValue is Transform slot && slot != null) slots.Add(slot);

            foreach (var slot in slots)
            {
                foreach (var child in slot.Cast<Transform>().ToArray())
                {
                    if (CorpoVazio(child)) continue;
                    mudou |= Apagar(child.gameObject, roots, log, where);
                }
                if (slot.GetComponentInChildren<HeroModelView>(true) == null)
                {
                    var corpo = new GameObject("Corpo");
                    corpo.layer = slot.gameObject.layer;
                    corpo.transform.SetParent(slot, false);
                    corpo.AddComponent<HeroModelView>().ConfigureEquipmentFit(true);
                    log.AppendLine(where + ": " + slot.name + " ganhou o Corpo");
                    mudou = true;
                }
            }
            foreach (var child in hero.transform.Cast<Transform>().ToArray())
                if (PecasVelhas.Contains(child.name) && !slots.Contains(child)) mudou |= Apagar(child.gameObject, roots, log, where);
            return mudou;
        }

        // The slot's own empty body: a "Corpo" with only a HeroModelView and nothing inside.
        static bool CorpoVazio(Transform t) =>
            t.name == "Corpo" && t.childCount == 0 && t.GetComponent<HeroModelView>() != null && t.GetComponents<Component>().Length == 2;

        static bool Apagar(GameObject go, GameObject[] roots, StringBuilder log, string where)
        {
            // Never delete something another part of the scene still points to.
            var inside = new HashSet<Object>();
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) { inside.Add(t.gameObject); foreach (var c in t.GetComponents<Component>()) if (c != null) inside.Add(c); }
            foreach (var root in roots)
                foreach (var component in root.GetComponentsInChildren<Component>(true))
                {
                    if (component == null || component is Transform || inside.Contains(component)) continue;
                    var so = new SerializedObject(component);
                    var p = so.GetIterator();
                    while (p.Next(true))
                        if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue != null && inside.Contains(p.objectReferenceValue))
                        {
                            log.AppendLine(where + ": NÃO apagado " + Caminho(go.transform) + " (usado por " + component.GetType().Name + " em " + component.name + "." + p.propertyPath + ")");
                            return false;
                        }
                }
            var outer = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
            if (outer != null && outer != go) PrefabUtility.UnpackPrefabInstance(outer, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            log.AppendLine(where + ": apagado " + Caminho(go.transform));
            Object.DestroyImmediate(go);
            return true;
        }

        // A "Resources" folder goes whole into the phone build even if nothing uses it. A store pack's own Resources
        // folder is renamed (the links to its models keep working: Unity follows them by id, not by folder name).
        static void ForaDeResources(StringBuilder log)
        {
            foreach (var folder in new[] { "Assets/Ornamental Flower Set/Resources" })
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                string erro = AssetDatabase.MoveAsset(folder, Path.GetDirectoryName(folder).Replace('\\', '/') + "/Modelos");
                log.AppendLine(string.IsNullOrEmpty(erro) ? "fora do Resources (não vai mais inteiro no jogo): " + folder + " -> Modelos" : "FALHOU mover " + folder + ": " + erro);
            }
        }

        static string Caminho(Transform t) => t.parent == null ? t.name : Caminho(t.parent) + "/" + t.name;

        // Old files go to the Recycle Bin only when no other file of the project depends on them.
        static void ArquivosSemUso(StringBuilder log)
        {
            var candidatos = new HashSet<string>(ArquivosVelhos.Where(File.Exists));
            foreach (var folder in PastasVelhas.Where(AssetDatabase.IsValidFolder))
                foreach (var guid in AssetDatabase.FindAssets("", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!AssetDatabase.IsValidFolder(path)) candidatos.Add(path);
                }
            var raizes = AssetDatabase.GetAllAssetPaths()
                .Where(p => p.StartsWith("Assets/") && !candidatos.Contains(p) && !AssetDatabase.IsValidFolder(p) && !p.EndsWith(".cs"))
                .ToArray();
            var usados = new HashSet<string>(AssetDatabase.GetDependencies(raizes, true));
            var lixo = candidatos.Where(p => !usados.Contains(p)).OrderBy(p => p).ToList();
            var mantidos = candidatos.Where(usados.Contains).OrderBy(p => p).ToList();
            // Who still uses each kept file (only the files that point at it directly or through others).
            var quem = new Dictionary<string, List<string>>();
            if (mantidos.Count > 0)
                foreach (var raiz in raizes.Where(p => p.EndsWith(".unity") || p.EndsWith(".prefab") || p.EndsWith(".asset") || p.EndsWith(".controller") || p.EndsWith(".overrideController")))
                    foreach (var dep in AssetDatabase.GetDependencies(raiz, true))
                        if (dep != raiz && mantidos.Contains(dep)) { if (!quem.TryGetValue(dep, out var lista)) quem[dep] = lista = new List<string>(); if (lista.Count < 4) lista.Add(raiz); }
            foreach (var path in mantidos) log.AppendLine("mantido (ainda usado): " + path + (quem.TryGetValue(path, out var por) ? "  <- " + string.Join(", ", por) : ""));
            lixo.AddRange(CodigoMorto.Where(File.Exists));
            var falhas = new List<string>();
            if (lixo.Count > 0) AssetDatabase.MoveAssetsToTrash(lixo.ToArray(), falhas);
            foreach (var path in lixo) log.AppendLine((falhas.Contains(path) ? "FALHOU lixeira: " : "lixeira: ") + path);
            foreach (var folder in PastasVelhas.Where(AssetDatabase.IsValidFolder))
                if (AssetDatabase.FindAssets("", new[] { folder }).All(g => AssetDatabase.IsValidFolder(AssetDatabase.GUIDToAssetPath(g))))
                {
                    AssetDatabase.MoveAssetToTrash(folder);
                    log.AppendLine("lixeira: " + folder + " (pasta vazia)");
                }
            AssetDatabase.Refresh();
        }
    }
}
