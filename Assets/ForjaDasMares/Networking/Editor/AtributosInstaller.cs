using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ForjaDasMares.Networking.Editor
{
    // Data of the attribute system (30/11/2026, project doc "sistema-de-atributos"):
    //  - the unique weapons get their fixed attributes (same total, one weak point each);
    //  - the hero's maximum level becomes 30.
    // Runs by itself once (version below). Report: Logs/atributos.txt. By hand: Forja/Arsenal/Atributos (dados).
    [InitializeOnLoad]
    static class AtributosInstaller
    {
        const int Version = 4; // 2: the amulets are necklaces (Colar slot), not rings · 3: relics and the belt become runes, the earring a necklace, bag of 72 · 4: the belt is the collection rune
        const string Pref = "Forja.Atributos.Versao";
        const string CatalogPath = "Assets/ForjaDasMares/Data/Campaign/Forge/Catalog.asset";
        // Ataque, Defesa, Agilidade, Sorte at +12 (total 750; half of each at +0).
        static readonly (string prefixo, int[] atributos, string fraco)[] Unicas =
        {
            ("coracao", new[] { 200, 200, 200, 150 }, "Sorte"),
            ("netuno", new[] { 150, 200, 200, 200 }, "Ataque"),
        };

        public const string CintoTexto = "Runa de coleta: o ouro que cai perto de você (até 4,5 m) vem sozinho até você.";
        static AtributosInstaller() { EditorApplication.update += Tentar; }
        static void Tentar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= Tentar;
            if (EditorPrefs.GetInt(Pref, 0) >= Version) return;
            if (Instalar()) EditorPrefs.SetInt(Pref, Version);
        }

        [MenuItem("Forja/Arsenal/Atributos (dados)")]
        static bool Instalar()
        {
            var log = new StringBuilder("Atributos " + System.DateTime.Now + "\n");
            var catalog = AssetDatabase.LoadAssetAtPath<ProgressionCatalog>(CatalogPath);
            if (catalog == null) { log.AppendLine("ERRO: catálogo não encontrado"); File.WriteAllText("Logs/atributos.txt", log.ToString()); return false; }
            if (catalog.maximumLevel != 30) { log.AppendLine("nível máximo: " + catalog.maximumLevel + " -> 30"); catalog.maximumLevel = 30; EditorUtility.SetDirty(catalog); }
            foreach (var item in catalog.equipment)
            {
                if (item == null) continue;
                foreach (var (prefixo, atributos, fraco) in Unicas)
                {
                    if (!item.itemId.StartsWith(prefixo)) continue;
                    item.unique = true; item.uniqueAttributes = (int[])atributos.Clone();
                    EditorUtility.SetDirty(item);
                    log.AppendLine("única: " + item.displayName + " (" + item.itemId + ") · " + string.Join("/", atributos) + " · fraca em " + fraco);
                }
            }
            // The amulets were in the ring slot: they are necklaces.
            foreach (var item in catalog.equipment)
                if (item != null && item.itemId.StartsWith("item-amuleto") && item.slot != EquipmentSlot.Artifact)
                { log.AppendLine("colar: " + item.displayName + " (era " + item.slot + ")"); item.slot = EquipmentSlot.Artifact; EditorUtility.SetDirty(item); }
            // 3 (30/11): relics, charms and the belt will be runes (effects later): kept in the bag, not worn.
            string[] runas = { "item-ampulheta-da-mare-baixa", "item-bussola-das-mares", "item-coracao-do-colosso", "item-nucleo-elemental", "item-orbe-ancestral", "item-prisma-coroado", "item-reliquia-antiga-do-breu", "item-reliquia-das-tres-mares", "item-cinto-do-aventureiro" };
            foreach (var id in runas)
            {
                var item = catalog.Find(id);
                if (item != null && !item.rune) { item.rune = true; EditorUtility.SetDirty(item); log.AppendLine("runa: " + item.displayName); }
            }
            // 4 (30/11): the belt is the collection rune (ProfileService.CintoDeColeta).
            var cinto = catalog.Find(ProfileService.CintoDeColeta);
            if (cinto != null) { cinto.description = CintoTexto; EditorUtility.SetDirty(cinto); log.AppendLine("runa de coleta: " + cinto.displayName); }
            var brinco = catalog.Find("item-brinco-oceanico");
            if (brinco != null && brinco.slot != EquipmentSlot.Artifact) { brinco.slot = EquipmentSlot.Artifact; EditorUtility.SetDirty(brinco); log.AppendLine("colar: " + brinco.displayName); }
            if (catalog.inventoryCapacity < 72) { log.AppendLine("mochila: " + catalog.inventoryCapacity + " -> 72"); catalog.inventoryCapacity = 72; EditorUtility.SetDirty(catalog); }
            catalog.Validate();
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/atributos.txt", log.ToString());
            Debug.Log("ATRIBUTOS_OK");
            return true;
        }
    }
}
