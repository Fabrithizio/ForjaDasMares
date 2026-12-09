using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ForjaDasMares.Networking.Editor
{
    // The Quaternius "Stylized Nature MegaKit" (CC0, free, no royalties) inside the project, light for the phone
    // (04/12/2026). The kit stays where Fabricio downloaded it (Jogos/Modelos 3D/Mapa); this copies into
    // Art/Natureza only the models the areas use and the colour pictures (no normal maps), and prepares them:
    //  - pictures at most 512 px (the bark comes in 4K; from the game camera 512 looks the same);
    //  - its own materials with the light "Simple Lit" shader; leaves and flowers cut by transparency, both faces;
    //  - the models use those materials (no animation, camera or light imported).
    // Runs by itself the first time an area builder needs it, or from the menu.
    public static class KitDeNatureza
    {
        public const string Pasta = "Assets/ForjaDasMares/Art/Natureza/";
        const string Modelos = Pasta + "Modelos/", Texturas = Pasta + "Texturas/", Materiais = Pasta + "Materiais/";
        static string Origem => Path.GetFullPath(Path.Combine(Application.dataPath, "../../Modelos 3D/Mapa/Stylized Nature MegaKit[Standard]"));

        public static readonly string[] Arvores = { "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5", "Pine_1", "Pine_2", "Pine_3", "Pine_4", "Pine_5" };
        public static readonly string[] Secas = { "DeadTree_1", "DeadTree_2", "DeadTree_3", "DeadTree_4", "DeadTree_5", "TwistedTree_1", "TwistedTree_2" };
        public static readonly string[] Miudas = { "Grass_Common_Short", "Grass_Common_Tall", "Grass_Wispy_Short", "Grass_Wispy_Tall", "Clover_1", "Clover_2", "Fern_1", "Plant_1_Big", "Plant_7_Big" };
        public static readonly string[] Flores = { "Flower_3_Group", "Flower_4_Group", "Bush_Common_Flowers" };
        public static readonly string[] Arbustos = { "Bush_Common", "Bush_Common_Flowers", "Fern_1" };
        public static readonly string[] Cogumelos = { "Mushroom_Common", "Mushroom_Laetiporus" };
        public static readonly string[] Rochas = { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3" };
        public static readonly string[] Seixos = { "Pebble_Round_1", "Pebble_Round_2", "Pebble_Round_3", "Pebble_Round_4", "Pebble_Round_5" };
        public static readonly string[] Passagem = { "RockPath_Round_Small_1", "RockPath_Round_Small_2", "RockPath_Round_Small_3", "RockPath_Round_Wide" };
        static readonly string[] Imagens = { "Bark_NormalTree", "Bark_DeadTree", "Bark_TwistedTree", "Leaves_NormalTree_C", "Leaf_Pine_C", "Leaves_TwistedTree_C", "Leaves", "Flowers", "Grass", "Mushrooms", "PathRocks_Diffuse", "Rocks_Diffuse" };

        static IEnumerable<string> TodosOsModelos => Arvores.Concat(Secas).Concat(Miudas).Concat(Flores).Concat(Arbustos).Concat(Cogumelos).Concat(Rochas).Concat(Seixos).Concat(Passagem).Distinct();

        public static bool Pronto => AssetDatabase.LoadAssetAtPath<GameObject>(Modelos + "CommonTree_1.fbx") != null;
        public static GameObject Modelo(string nome) => AssetDatabase.LoadAssetAtPath<GameObject>(Modelos + nome + ".fbx");
        public static GameObject[] Grupo(string[] nomes) => nomes.Select(Modelo).Where(m => m != null).ToArray();

        // True when the kit is ready (imported now or before).
        public static bool Garantir() => Pronto || Importar(false);

        [MenuItem("Forja/Mundo/Importar kit de natureza (Quaternius)")]
        static void Menu() { if (Importar(true)) EditorUtility.DisplayDialog("Forja · Kit de natureza", "Kit de natureza pronto em Art/Natureza.", "OK"); }

        static bool Importar(bool avisar)
        {
            string fbx = Path.Combine(Origem, "FBX (Unity)"), tex = Path.Combine(Origem, "Textures");
            if (!Directory.Exists(fbx) || !Directory.Exists(tex))
            {
                Debug.LogWarning("KIT_NATUREZA: não achei o kit em " + Origem);
                if (avisar) EditorUtility.DisplayDialog("Forja · Kit de natureza", "Não achei o kit em:\n" + Origem + "\n\nDeixe a pasta \"Stylized Nature MegaKit[Standard]\" (já extraída) em Jogos/Modelos 3D/Mapa.", "OK");
                return false;
            }
            foreach (var f in new[] { Modelos, Texturas, Materiais }) Directory.CreateDirectory(Path.GetFullPath(f));
            int copiados = 0;
            foreach (var nome in Imagens)
            {
                var de = Path.Combine(tex, nome + ".png"); var para = Path.GetFullPath(Texturas + nome + ".png");
                if (File.Exists(de) && !File.Exists(para)) { File.Copy(de, para); copiados++; }
            }
            foreach (var nome in TodosOsModelos)
            {
                var de = Path.Combine(fbx, nome + ".fbx"); var para = Path.GetFullPath(Modelos + nome + ".fbx");
                if (File.Exists(de) && !File.Exists(para)) { File.Copy(de, para); copiados++; }
            }
            AssetDatabase.Refresh();

            // Pictures: small, with mipmaps; the ones with holes keep their transparency.
            foreach (var nome in Imagens)
            {
                var imp = AssetImporter.GetAtPath(Texturas + nome + ".png") as TextureImporter;
                if (imp == null) continue;
                imp.maxTextureSize = 512; imp.mipmapEnabled = true; imp.alphaIsTransparency = Recorte(nome);
                imp.textureCompression = TextureImporterCompression.Compressed; imp.SaveAndReimport();
            }
            // Materials (Simple Lit: the light lit shader of URP, no normal map).
            var shader = Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Universal Render Pipeline/Lit");
            var mats = new Dictionary<string, Material>();
            foreach (var nome in Imagens)
            {
                string path = Materiais + nome + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                m.shader = shader;
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Texturas + nome + ".png"));
                m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", .05f);
                bool corte = Recorte(nome);
                m.SetFloat("_AlphaClip", corte ? 1 : 0); m.SetFloat("_Cutoff", .5f);
                if (corte) m.EnableKeyword("_ALPHATEST_ON"); else m.DisableKeyword("_ALPHATEST_ON");
                m.SetFloat("_Cull", corte ? 0 : 2); // leaves: both faces
                m.renderQueue = corte ? 2450 : -1;
                m.enableInstancing = true;
                EditorUtility.SetDirty(m); mats[nome] = m;
            }
            // Models: no extras, and each of their materials points to ours (by the name the kit gave it).
            foreach (var nome in TodosOsModelos)
            {
                string path = Modelos + nome + ".fbx";
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;
                imp.importAnimation = false; imp.importCameras = false; imp.importLights = false; imp.animationType = ModelImporterAnimationType.None;
                imp.isReadable = false; imp.meshCompression = ModelImporterMeshCompression.Medium; imp.addCollider = false;
                foreach (var original in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
                {
                    var alvo = Imagem(original.name);
                    if (alvo != null && mats.TryGetValue(alvo, out var m)) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), original.name), m);
                }
                imp.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("KIT_NATUREZA pronto · copiados=" + copiados);
            return Pronto;
        }

        static bool Recorte(string imagem) => imagem.StartsWith("Leaves") || imagem.StartsWith("Leaf") || imagem == "Flowers";
        // Which picture goes with a material of the kit, by its name.
        static string Imagem(string material)
        {
            string n = material;
            if (n.Contains("Bark_Dead")) return "Bark_DeadTree";
            if (n.Contains("Bark_Twisted")) return "Bark_TwistedTree";
            if (n.Contains("Bark")) return "Bark_NormalTree";
            if (n.Contains("Pine")) return "Leaf_Pine_C";
            if (n.Contains("Leaves_Twisted")) return "Leaves_TwistedTree_C";
            if (n.Contains("Leaves_Normal") || n.Contains("Leaves_GiantPine")) return "Leaves_NormalTree_C";
            if (n.Contains("Leaves")) return "Leaves";
            if (n.Contains("Flower")) return "Flowers";
            if (n.Contains("Grass")) return "Grass";
            if (n.Contains("Mushroom")) return "Mushrooms";
            if (n.Contains("PathRock")) return "PathRocks_Diffuse";
            if (n.Contains("Rock")) return "Rocks_Diffuse";
            return null;
        }
    }
}
