using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ForjaDasMares.Networking.Editor
{
    // The new models of the starting weapons (Meshy, reduced in Blender to a few thousand faces, 29/11/2026).
    // Each folder Art/Itens/Armas/<Nome>/ holds Modelo.fbx + Textura.png (1024). This turns them into the game's
    // weapon: a clean mesh, the painted material, the inventory icon, and puts them on the starting items
    // (their damage, blows and abilities stay the same). Runs by itself when a version is new; Logs/armas-iniciais.txt.
    [InitializeOnLoad]
    public static class ArmasIniciais
    {
        const int Version = 3; // 1: Espada Inicial (Nv1) · 2: Galho do Aprendiz (cajado) and Arco do Explorador · 3: icons from corner to corner (bigger in the bag), one starting sword only
        const string Root = "Assets/ForjaDasMares/Art/Itens/Armas/";
        const string CatalogPath = "Assets/ForjaDasMares/Data/Campaign/Forge/Catalog.asset";

        // Folder, items that use it, longest size of the model (m), name of the mesh, new name shown in the game
        // (null = keep the item's name).
        static readonly (string pasta, string[] itens, float tamanho, string nome, string exibido)[] Armas =
        {
            ("EspadaInicial", new[] { "initiation-warrior" }, 1f, "EspadaInicial", "Espada do Aprendiz"), // the only starting sword (29/11)
            ("CajadoInicial", new[] { "initiation-arcanist" }, 1.3f, "CajadoInicial", "Galho do Aprendiz"),
            ("ArcoInicial", new[] { "initiation-ranger" }, 1.2f, "ArcoInicial", "Arco do Explorador"),
        };

        static ArmasIniciais() { EditorApplication.update += Tentar; }
        static void Tentar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= Tentar;
            if (EditorPrefs.GetInt("Forja.ArmasIniciais.Versao", 0) >= Version) return;
            if (Instalar()) EditorPrefs.SetInt("Forja.ArmasIniciais.Versao", Version);
        }

        [MenuItem("Forja/Arsenal/Armas iniciais (modelos novos)")]
        public static bool Instalar()
        {
            var log = new StringBuilder("Armas iniciais " + System.DateTime.Now + "\n");
            bool ok = true;
            try
            {
                var catalog = AssetDatabase.LoadAssetAtPath<ProgressionCatalog>(CatalogPath);
                if (catalog == null) { log.AppendLine("ERRO: catálogo não encontrado"); return false; }
                foreach (var (pasta, itens, tamanho, nome, exibido) in Armas)
                {
                    string folder = Root + pasta + "/", fbx = folder + "Modelo.fbx", png = folder + "Textura.png";
                    if (!File.Exists(fbx) || !File.Exists(png)) { log.AppendLine("faltando " + fbx + " ou " + png); continue; }
                    if (AssetImporter.GetAtPath(png) is TextureImporter texture)
                    { texture.maxTextureSize = 1024; texture.textureCompression = TextureImporterCompression.Compressed; texture.sRGBTexture = true; texture.mipmapEnabled = true; texture.isReadable = false; texture.SaveAndReimport(); }
                    if (!(AssetImporter.GetAtPath(fbx) is ModelImporter model)) { log.AppendLine("ERRO: " + fbx + " não é um modelo"); ok = false; continue; }
                    model.materialImportMode = ModelImporterMaterialImportMode.None; model.animationType = ModelImporterAnimationType.None;
                    model.importAnimation = false; model.importCameras = false; model.importLights = false; model.isReadable = true;
                    model.SaveAndReimport();
                    var mesh = NetunoInstaller.Save(NetunoInstaller.BakeMesh(fbx, tamanho, nome), folder + "Malha.asset");
                    model.isReadable = false; model.SaveAndReimport(); // only needed while baking
                    // Textures Blender packed inside the file are extracted by Unity next to it: not used (Textura.png is).
                    string packed = folder + "Modelo.fbm";
                    if (AssetDatabase.IsValidFolder(packed)) { AssetDatabase.MoveAssetToTrash(packed); log.AppendLine("lixeira: " + packed + " (texturas embutidas repetidas)"); }

                    var map = AssetDatabase.LoadAssetAtPath<Texture2D>(NetunoInstaller.Vivid(png, folder + "TexturaViva.png"));
                    var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    material.SetTexture("_BaseMap", map); material.SetColor("_BaseColor", Color.white);
                    material.SetFloat("_Smoothness", .25f); material.SetFloat("_Metallic", 0);
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; material.enableInstancing = true;
                    material = NetunoInstaller.Save(material, folder + "Material.mat");
                    // A plain icon (no sea glow): dark round backdrop and a soft warm light behind the weapon.
                    var icon = NetunoInstaller.WriteIcon(mesh, png, folder + "Icone.png", new Color(.08f, .07f, .06f, .5f), new Color(1f, .9f, .7f, .45f), true);

                    foreach (var id in itens)
                    {
                        var item = catalog.Find(id);
                        if (item == null) { log.AppendLine("item não encontrado: " + id); continue; }
                        item.visualMesh = mesh; item.visualMaterials = new[] { material }; item.authoredScale = Vector3.one;
                        item.icon = icon;
                        if (!string.IsNullOrEmpty(exibido)) item.displayName = exibido;
                        EditorUtility.SetDirty(item);
                        log.AppendLine(item.displayName + " (" + id + ") agora usa " + pasta + ": " + mesh.vertexCount + " pontos, " + mesh.triangles.Length / 3 + " triângulos");
                    }
                }
                AssetDatabase.SaveAssets();
                FormaDasArmas.Medir(log); // which end is the handle, on the new models
            }
            catch (System.Exception e) { log.AppendLine("ERRO " + e); Debug.LogException(e); ok = false; }
            finally { Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/armas-iniciais.txt", log.ToString()); }
            return ok;
        }
    }
}
