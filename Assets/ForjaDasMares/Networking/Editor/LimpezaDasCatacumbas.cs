using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ForjaDasMares.Networking.Editor
{
    // One time (approved by Fabricio on 02/12/2026): the old Catacumbas (Wi-Fi multiplayer test) left the game; their
    // scene was already gone. Their leftover files go to the trash through the AssetDatabase. A file still used by any
    // scene, prefab or asset outside this list is kept and named in the Console instead. The card screen code stays: the
    // instances of the purple hall use the same cards.
    [InitializeOnLoad]
    static class LimpezaDasCatacumbas
    {
        const string Marca = "Forja.LimpezaDasCatacumbas.v1";
        static readonly string[] Alvos =
        {
            "Assets/ForjaDasMares/Data/World/Catacombs",
            "Assets/ForjaDasMares/Art/World/Catacombs",
            "Assets/ForjaDasMares/Audio/Soundscapes/Amb_Catacumbas.wav",
            "Assets/ForjaDasMares/Audio/Soundscapes/Catacumbas_Ecos.wav",
        };
        static LimpezaDasCatacumbas() { if (!EditorPrefs.GetBool(Marca, false)) EditorApplication.delayCall += Limpar; }

        static void Limpar()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += Limpar; return; }
            EditorPrefs.SetBool(Marca, true);
            var arquivos = new List<string>();
            foreach (var alvo in Alvos)
            {
                if (AssetDatabase.IsValidFolder(alvo)) arquivos.AddRange(AssetDatabase.FindAssets("", new[] { alvo }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !AssetDatabase.IsValidFolder(p)));
                else if (File.Exists(alvo)) arquivos.Add(alvo);
            }
            if (arquivos.Count == 0) { Debug.Log("LIMPEZA CATACUMBAS: nada para apagar."); return; }
            var guids = arquivos.ToDictionary(AssetDatabase.AssetPathToGUID, p => p);
            var dentro = new HashSet<string>(arquivos);
            var usados = new HashSet<string>();
            foreach (var caminho in AssetDatabase.GetAllAssetPaths())
            {
                if (!caminho.StartsWith("Assets/") || dentro.Contains(caminho)) continue;
                string ext = Path.GetExtension(caminho).ToLowerInvariant();
                if (ext != ".unity" && ext != ".prefab" && ext != ".asset" && ext != ".mat" && ext != ".controller") continue;
                string texto; try { texto = File.ReadAllText(caminho); } catch { continue; }
                foreach (var g in guids.Keys) if (!usados.Contains(g) && texto.Contains(g)) { usados.Add(g); Debug.LogWarning("LIMPEZA CATACUMBAS: mantido " + guids[g] + " (usado por " + caminho + ")"); }
            }
            var lixo = guids.Where(kv => !usados.Contains(kv.Key)).Select(kv => kv.Value).ToList();
            var falhas = new List<string>();
            AssetDatabase.MoveAssetsToTrash(lixo.ToArray(), falhas);
            foreach (var alvo in Alvos) if (AssetDatabase.IsValidFolder(alvo) && AssetDatabase.FindAssets("", new[] { alvo }).Length == 0) AssetDatabase.MoveAssetToTrash(alvo);
            Debug.Log("LIMPEZA CATACUMBAS: " + (lixo.Count - falhas.Count) + " arquivos para a lixeira; mantidos " + usados.Count + "; falhas " + falhas.Count);
        }
    }
}
