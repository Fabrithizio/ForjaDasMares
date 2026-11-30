using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ForjaDasMares.Networking.Editor
{
    // Measures, on every weapon model, which end is the handle (and where a sword's guard is) and stores it in the item
    // (EquipmentDefinition.gripHandleEnd / gripGuard). In the game the models are not readable (it saves memory), so the
    // hand could not tell the head of a staff from its foot and held it upside down. Runs from AutoCorpo.
    public static class FormaDasArmas
    {
        [MenuItem("Forja/Personagem/Medir formas das armas")]
        public static void Medir() => Medir(new StringBuilder());

        public static void Medir(StringBuilder log)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:EquipmentDefinition"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var item = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(path);
                if (item == null || item.visualMesh == null) continue;
                item.name = System.IO.Path.GetFileNameWithoutExtension(path); // the asset's name must match its file (Unity warns otherwise)
                bool guard = item.category == WeaponCategory.Sword || item.category == WeaponCategory.Daggers;
                var forma = MedirMalha(item.visualMesh, guard, out bool ok);
                if (!ok) { log.AppendLine("forma: não deu para ler " + item.name); continue; }
                item.gripHandleEnd = forma.handleAtMin ? 1 : 2;
                item.gripGuard = forma.guard;
                EditorUtility.SetDirty(item);
                log.AppendLine("forma " + item.name + ": cabo na ponta " + (forma.handleAtMin ? "de baixo" : "de cima") + (guard ? ", guarda " + forma.guard.ToString("0.00") : ""));
            }
            AssetDatabase.SaveAssets();
        }

        static ExpedicionarioCorpo.Forma MedirMalha(Mesh mesh, bool guard, out bool ok)
        {
            Vector3 extent = mesh.bounds.size;
            int along = extent.x >= extent.y && extent.x >= extent.z ? 0 : extent.y >= extent.z ? 1 : 2;
            ok = true;
            if (mesh.isReadable) return ExpedicionarioCorpo.Medir(mesh, along, guard);
            // A model file: switch Read/Write on just to measure, then back off.
            string path = AssetDatabase.GetAssetPath(mesh);
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer)) { ok = false; return default; }
            string name = mesh.name;
            importer.isReadable = true; importer.SaveAndReimport();
            try
            {
                var readable = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().FirstOrDefault(m => m.name == name);
                if (readable == null || !readable.isReadable) { ok = false; return default; }
                return ExpedicionarioCorpo.Medir(readable, along, guard);
            }
            finally { importer.isReadable = false; importer.SaveAndReimport(); }
        }
    }
}
