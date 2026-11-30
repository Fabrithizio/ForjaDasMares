using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ForjaDasMares.Networking.Editor
{
    // The item pictures made in Gemini come with a frame painted around them. In the bag that made two frames (the
    // picture's and the slot's) and a small item (Fabricio, 29/11). This finds, in each picture, where its painted
    // frame ends and keeps it in the item (EquipmentDefinition.iconCrop): the bag then shows only what is inside,
    // filling the slot. The picture files are not changed. Runs from LimpezaDosItens and ItensDaLista.
    public static class RecorteDosIcones
    {
        const string Icons = "Assets/ForjaDasMares/Art/Itens/Icones/";
        const string CatalogPath = "Assets/ForjaDasMares/Data/Campaign/Forge/Catalog.asset";

        [MenuItem("Forja/Arsenal/Recortar moldura dos ícones")]
        static void Menu() { var log = new StringBuilder(); Medir(log); File.WriteAllText("Logs/recorte-dos-icones.txt", log.ToString()); Debug.Log(log.ToString()); }

        public static void Medir(StringBuilder log)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ProgressionCatalog>(CatalogPath);
            if (catalog == null || catalog.equipment == null) return;
            foreach (var item in catalog.equipment)
            {
                if (item == null || item.icon == null) continue;
                string path = AssetDatabase.GetAssetPath(item.icon);
                if (!path.StartsWith(Icons) || !File.Exists(path)) continue;
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(File.ReadAllBytes(path));
                float inset = Moldura(tex);
                Object.DestroyImmediate(tex);
                var crop = inset > 0 ? new Rect(inset, inset, 1 - 2 * inset, 1 - 2 * inset) : new Rect(0, 0, 0, 0);
                if (item.iconCrop != crop) { item.iconCrop = crop; EditorUtility.SetDirty(item); }
                log.AppendLine("ícone " + item.itemId + ": " + (inset > 0 ? "moldura até " + Mathf.RoundToInt(inset * 100) + "% da borda" : "sem moldura"));
            }
            AssetDatabase.SaveAssets();
        }

        // How far (0..1 of the side) the painted frame goes in from the edge; 0 = no frame found.
        // Along lines across the picture, from each side inwards: the dark background, then a bright rim (the frame),
        // then darker again (the inside). The end of the rim is where the inside starts.
        static float Moldura(Texture2D tex)
        {
            int w = tex.width, h = tex.height;
            if (w < 32 || h < 32) return 0;
            var px = tex.GetPixels();
            float Lum(int x, int y) { var c = px[Mathf.Clamp(y, 0, h - 1) * w + Mathf.Clamp(x, 0, w - 1)]; return c.r * .3f + c.g * .59f + c.b * .11f; }
            var found = new List<float>();
            foreach (float at in new[] { .35f, .5f, .65f })
                for (int side = 0; side < 4; side++)
                {
                    int limit = Mathf.RoundToInt((side < 2 ? w : h) * .32f);
                    float L(int i)
                    {
                        int line = Mathf.RoundToInt((side < 2 ? h : w) * at);
                        switch (side)
                        {
                            case 0: return Lum(i, line);           // from the left
                            case 1: return Lum(w - 1 - i, line);   // from the right
                            case 2: return Lum(line, i);           // from the bottom
                            default: return Lum(line, h - 1 - i);  // from the top
                        }
                    }
                    float background = (L(0) + L(1) + L(2)) / 3f;
                    int start = -1;
                    for (int i = 3; i < limit; i++) if (L(i) > background + .18f) { start = i; break; }
                    if (start < 0) continue;
                    int peak = start; float top = L(start);
                    for (int i = start; i < Mathf.Min(limit, start + w / 12); i++) if (L(i) > top) { top = L(i); peak = i; }
                    int inner = -1;
                    for (int i = peak; i < limit; i++) if (L(i) < background + (top - background) * .45f) { inner = i; break; }
                    if (inner < 0) continue;
                    found.Add((inner + 2f) / (side < 2 ? w : h));
                }
            if (found.Count < 6) return 0; // most lines must agree there is a frame
            found.Sort();
            float inset = found[found.Count / 2];
            // A little more than the rim, so its rounded corners are left out too.
            return inset < .03f ? 0 : Mathf.Min(inset + .04f, .34f);
        }
    }
}
