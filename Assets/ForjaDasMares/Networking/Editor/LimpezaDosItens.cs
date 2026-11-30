using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ForjaDasMares.Networking.Editor
{
    // The old placeholder items leave the game (decided with Fabricio, 29/11/2026): the grey weapons made in code,
    // the old shield/armour/charm/seal, the first boomerang (Asa do Rosal) and the 11 items of the list that never
    // got a picture. What stays: the new weapons (starter sword, staff and bow; Bumerangue do Coração; Perdição de
    // Netuno) and the 24 items of the list that have their picture.
    //  1. They are taken out of the catalog (and out of the miniboss reward tables).
    //  2. Their files go to the Windows Recycle Bin, only those nothing else in the project still uses.
    //  3. The Bumerangue do Coração is ONE weapon with three levels: its names say the level.
    // Old saves still load: ProfileStore.RemoveRetired takes the removed items out of the bag.
    // Runs by itself once. Report: Logs/limpeza-dos-itens.txt. By hand: Forja/Arsenal/Limpar itens antigos.
    [InitializeOnLoad]
    static class LimpezaDosItens
    {
        const int Version = 2; // 2: also the 4 old class armours (the grey shirt) and the second starting sword; icon frames
        const string Pref = "Forja.LimpezaItens.Versao";
        const string R = "Assets/ForjaDasMares/";
        const string CatalogPath = R + "Data/Campaign/Forge/Catalog.asset";
        public static readonly string[] Removidos =
        {
            // grey weapons and old pieces made in code
            "cais-blade", "wavecleaver", "sal-staff", "cinderfocus", "vento-bow", "reedvolley", "fenda-axe", "basalto-hammer",
            "vidro-daggers", "mare-orb", "centelha-book", "laje-shield", "brasa-armor", "estrada-charm", "retorno-seal",
            // the first boomerang
            "asa-rosal",
            // items of the list without a picture
            "item-ampulheta-da-mare-baixa", "item-anel-da-cadencia", "item-bracelete-de-forca", "item-escudo-das-mares",
            "item-escudo-de-tabuas", "item-grimorio-basico", "item-grimorio-esquecido", "item-mascara-tribal-das-mares",
            "item-traje-do-arcanista", "item-trevo-de-iria", "item-veste-da-raiz-mae",
            // 29/11 (2nd pass): the four old class armours (all with the grey shirt picture) and the second starting
            // sword (Lâmina de Vigília = the same model as the Espada do Aprendiz; one starting sword only).
            "class-armor-0", "class-armor-1", "class-armor-2", "class-armor-3", "initiation-rune-knight",
        };
        // A removed item that becomes another one (old saves keep the weapon): see ProfileStore.Substitutos.
        static readonly (string hero, string item)[] Iniciais = { ("rune-knight", "initiation-warrior") };
        // Whole folders of the removed items (each file still goes only if nothing uses it).
        // 2nd pass: the two catalogs of before (Data/Progression, Data/Campaign/Catalog) that no scene uses any more,
        // with their copies of the old items.
        static readonly string[] Pastas = { R + "Art/Arsenal/RoseBoomerang", R + "Data/Progression" };
        static readonly string[] Arquivos =
        {
            R + "Data/Campaign/Catalog.asset", R + "Data/Campaign/cinderfocus.asset", R + "Data/Campaign/cinderfocusAttack0.asset",
            R + "Data/Campaign/reedvolley.asset", R + "Data/Campaign/reedvolleyAttack0.asset",
            R + "Data/Campaign/wavecleaver.asset", R + "Data/Campaign/wavecleaverAttack0.asset", R + "Data/Campaign/wavecleaverAttack1.asset",
        };
        // Code that only made the removed items.
        static readonly string[] Codigo = { R + "Networking/Editor/RoseBoomerangInstaller.cs" };

        static LimpezaDosItens() { EditorApplication.update += Tentar; }
        static void Tentar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= Tentar;
            if (EditorPrefs.GetInt(Pref, 0) >= Version) return;
            try { if (Limpar()) EditorPrefs.SetInt(Pref, Version); }
            catch (System.Exception e) { File.WriteAllText("Logs/limpeza-dos-itens.txt", System.DateTime.Now + "\nERRO " + e); Debug.LogException(e); }
        }

        [MenuItem("Forja/Arsenal/Limpar itens antigos")]
        static void Menu() { if (Limpar()) EditorPrefs.SetInt(Pref, Version); }

        static bool Limpar()
        {
            var log = new StringBuilder("Limpeza dos itens " + System.DateTime.Now + "\n");
            var catalog = AssetDatabase.LoadAssetAtPath<ProgressionCatalog>(CatalogPath);
            if (catalog == null) { log.AppendLine("ERRO: catálogo não encontrado"); File.WriteAllText("Logs/limpeza-dos-itens.txt", log.ToString()); return false; }
            var sair = new HashSet<string>(Removidos);

            // 1. Out of the catalog.
            var candidatos = new HashSet<string>();
            var ficam = new List<EquipmentDefinition>();
            foreach (var item in catalog.equipment)
            {
                if (item != null && sair.Contains(item.itemId))
                {
                    string path = AssetDatabase.GetAssetPath(item);
                    log.AppendLine("saiu do catálogo: " + item.itemId + " (" + item.displayName + ")");
                    foreach (var dep in AssetDatabase.GetDependencies(path, true))
                        if (dep.StartsWith(R) && !dep.EndsWith(".cs") && !dep.EndsWith(".shader")) candidatos.Add(dep);
                }
                else ficam.Add(item);
            }
            catalog.equipment = ficam.ToArray();
            foreach (var (hero, item) in Iniciais)
                foreach (var rule in catalog.classStarters ?? new ClassStarterRule[0])
                    if (rule != null && rule.heroId == hero && rule.itemId != item) { log.AppendLine("arma inicial de " + hero + ": " + rule.itemId + " -> " + item); rule.itemId = item; }
            foreach (var table in catalog.minibossThemes ?? new RewardRule[0])
                if (table != null && sair.Contains(table.preferredItem)) { log.AppendLine("prêmio do mini-chefe " + table.rewardId + ": " + table.preferredItem + " -> sorteio normal"); table.preferredItem = ""; }
            catalog.Validate();
            EditorUtility.SetDirty(catalog);

            // 3. The heart boomerang: one weapon, three levels.
            foreach (var v in CoracaoInstaller.Niveis)
            {
                var item = catalog.Find(v.id);
                if (item == null || item.displayName == v.nome) continue;
                item.displayName = v.nome; EditorUtility.SetDirty(item);
                log.AppendLine("nome: " + v.id + " -> " + v.nome);
            }
            AssetDatabase.SaveAssets();
            RecorteDosIcones.Medir(log);

            // 2. Files nothing uses any more go to the Recycle Bin.
            foreach (var folder in Pastas.Where(AssetDatabase.IsValidFolder))
                foreach (var guid in AssetDatabase.FindAssets("", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!AssetDatabase.IsValidFolder(path)) candidatos.Add(path);
                }
            foreach (var path in Arquivos) if (File.Exists(path)) candidatos.Add(path);
            candidatos.Remove(CatalogPath);
            var raizes = AssetDatabase.GetAllAssetPaths()
                .Where(p => p.StartsWith("Assets/") && !candidatos.Contains(p) && !AssetDatabase.IsValidFolder(p) && !p.EndsWith(".cs"))
                .ToArray();
            var usados = new HashSet<string>(AssetDatabase.GetDependencies(raizes, true));
            var lixo = candidatos.Where(p => !usados.Contains(p)).OrderBy(p => p).ToList();
            var mantidos = candidatos.Where(usados.Contains).OrderBy(p => p).ToList();
            var quem = new Dictionary<string, List<string>>();
            if (mantidos.Count > 0)
                foreach (var raiz in raizes.Where(p => p.EndsWith(".unity") || p.EndsWith(".prefab") || p.EndsWith(".asset") || p.EndsWith(".mat") || p.EndsWith(".controller")))
                    foreach (var dep in AssetDatabase.GetDependencies(raiz, true))
                        if (dep != raiz && mantidos.Contains(dep)) { if (!quem.TryGetValue(dep, out var lista)) quem[dep] = lista = new List<string>(); if (lista.Count < 4) lista.Add(raiz); }
            foreach (var path in mantidos) log.AppendLine("mantido (ainda usado): " + path + (quem.TryGetValue(path, out var por) ? "  <- " + string.Join(", ", por) : ""));
            lixo.AddRange(Codigo.Where(File.Exists));
            var falhas = new List<string>();
            if (lixo.Count > 0) AssetDatabase.MoveAssetsToTrash(lixo.ToArray(), falhas);
            foreach (var path in lixo) log.AppendLine((falhas.Contains(path) ? "FALHOU lixeira: " : "lixeira: ") + path);
            foreach (var folder in Pastas.Where(AssetDatabase.IsValidFolder))
                if (AssetDatabase.FindAssets("", new[] { folder }).All(g => AssetDatabase.IsValidFolder(AssetDatabase.GUIDToAssetPath(g))))
                { AssetDatabase.MoveAssetToTrash(folder); log.AppendLine("lixeira: " + folder + " (pasta vazia)"); }
            AssetDatabase.Refresh();

            string done = "ITENS_LIMPOS · catálogo com " + catalog.equipment.Length + " itens · " + (lixo.Count - falhas.Count) + " arquivos na lixeira · " + mantidos.Count + " mantidos";
            log.AppendLine(done); Debug.Log(done);
            File.WriteAllText("Logs/limpeza-dos-itens.txt", log.ToString());
            return true;
        }
    }
}
