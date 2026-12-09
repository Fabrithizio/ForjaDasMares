using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace ForjaDasMares.Networking.Editor
{
    // The light ground (02/12/2026). The phone test showed that the Unity Terrain alone costs ~20 ms per frame on
    // Fabricio's phone (7 draws and 4k triangles, but its shader mixes grass, soil and rock for every pixel): without it
    // the Nascente runs at 30 FPS, with it at 18. Making the Terrain draw its pre-mixed picture did not help.
    // So, while the game is being BUILT, every scene that has a Terrain gets a twin of each one: "ChaoLeve", a plain mesh
    // with the same shape and one picture already painted with the mix (grass, soil, rock, with their tiling and tint),
    // drawn with the cheap Simple Lit shader. It starts off. In MÍNIMO and ECONÔMICO the game shows it and stops drawing
    // the Terrain (whose collider still holds the hero up) — see LevezaDoCenario.
    // It runs by itself for every scene in every build, so a new map with a Terrain is covered without anyone
    // remembering. Nothing is saved in the scene files: the twin exists only inside the built game.
    sealed class ChaoLeveNaConstrucao : IProcessSceneWithReport
    {
        public const string Nome = "ChaoLeve";
        // 128 m of ground → 1024 (8 pixels per metre); bigger grounds get up to 2048 (04/12/2026: the new Nascente is 384 m).
        static int Pixels = 1024;
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null) return; // entering Play in the Editor: the PC keeps the normal ground
            int feitos = 0;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var terrain in root.GetComponentsInChildren<Terrain>(true))
                    if (terrain.terrainData != null && terrain.transform.Find(Nome) == null) { Criar(terrain, report.summary.platform); feitos++; }
            if (feitos > 0) Debug.Log("CHAO LEVE: " + feitos + " chão(s) leve(s) em " + scene.name);
        }

        static void Criar(Terrain terrain, BuildTarget plataforma)
        {
            var data = terrain.terrainData;
            Pixels = data.size.x > 200 ? 2048 : 1024;
            var go = new GameObject(Nome);
            go.transform.SetParent(terrain.transform, false);
            go.layer = terrain.gameObject.layer;
            go.AddComponent<MeshFilter>().sharedMesh = Malha(data);
            var renderer = go.AddComponent<MeshRenderer>();
            var material = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")) { name = "ChaoLeve" };
            var pintura = Pintura(data, plataforma);
            material.SetTexture("_BaseMap", pintura); material.mainTexture = pintura;
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0); material.SetFloat("_SpecularHighlights", 0); material.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            renderer.enabled = false; // the game turns it on in the weak modes
        }

        // The same shape as the Terrain, one vertex per height sample.
        static Mesh Malha(TerrainData data)
        {
            int res = data.heightmapResolution; var size = data.size;
            var heights = data.GetHeights(0, 0, res, res);
            var v = new Vector3[res * res]; var uv = new Vector2[res * res]; var t = new int[(res - 1) * (res - 1) * 6];
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                {
                    float u = x / (float)(res - 1), w = z / (float)(res - 1);
                    v[z * res + x] = new Vector3(u * size.x, heights[z, x] * size.y, w * size.z);
                    uv[z * res + x] = new Vector2(u, w);
                }
            int k = 0;
            for (int z = 0; z < res - 1; z++)
                for (int x = 0; x < res - 1; x++)
                {
                    int a = z * res + x, b = a + 1, c = a + res, d = c + 1;
                    t[k++] = a; t[k++] = c; t[k++] = b; t[k++] = b; t[k++] = c; t[k++] = d;
                }
            var mesh = new Mesh { name = "ChaoLeve", indexFormat = v.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = v; mesh.uv = uv; mesh.triangles = t;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        // One picture of the whole ground: for every pixel, the layers' own pictures (with their tiling and tint) mixed by
        // the Terrain's paint.
        static Texture2D Pintura(TerrainData data, BuildTarget plataforma)
        {
            var layers = data.terrainLayers; var size = data.size;
            int aw = data.alphamapWidth, ah = data.alphamapHeight, n = data.alphamapLayers;
            var alpha = data.GetAlphamaps(0, 0, aw, ah);
            var fotos = new Texture2D[layers.Length];
            for (int i = 0; i < layers.Length; i++) fotos[i] = layers[i] != null ? Legivel(layers[i].diffuseTexture) : null;
            var cores = new Color[Pixels * Pixels];
            for (int py = 0; py < Pixels; py++)
                for (int px = 0; px < Pixels; px++)
                {
                    float u = (px + .5f) / Pixels, w = (py + .5f) / Pixels;
                    float ax = u * (aw - 1), ay = w * (ah - 1);
                    int x0 = Mathf.Min((int)ax, aw - 2), y0 = Mathf.Min((int)ay, ah - 2); float fx = ax - x0, fy = ay - y0;
                    Color c = Color.black; float soma = 0;
                    for (int l = 0; l < n && l < layers.Length; l++)
                    {
                        float peso = Mathf.Lerp(Mathf.Lerp(alpha[y0, x0, l], alpha[y0, x0 + 1, l], fx), Mathf.Lerp(alpha[y0 + 1, x0, l], alpha[y0 + 1, x0 + 1, l], fx), fy);
                        if (peso <= 0) continue;
                        var layer = layers[l]; if (layer == null) continue;
                        Color cor = Color.gray;
                        if (fotos[l] != null)
                        {
                            var tile = layer.tileSize; var off = layer.tileOffset;
                            cor = fotos[l].GetPixelBilinear((u * size.x + off.x) / Mathf.Max(.01f, tile.x), (w * size.z + off.y) / Mathf.Max(.01f, tile.y));
                        }
                        var tinta = layer.diffuseRemapMax; cor.r *= tinta.x; cor.g *= tinta.y; cor.b *= tinta.z;
                        c += cor * peso; soma += peso;
                    }
                    if (soma > 0) c /= soma;
                    c.a = 1; cores[py * Pixels + px] = c;
                }
            foreach (var f in fotos) if (f != null) Object.DestroyImmediate(f);
            var tex = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, true, false) { name = "ChaoLeve", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 2 };
            tex.SetPixels(cores); tex.Apply(true);
            if (plataforma == BuildTarget.Android) EditorUtility.CompressTexture(tex, TextureFormat.ETC2_RGB, TextureCompressionQuality.Normal);
            tex.ignoreMipmapLimit = true; // the weak modes make textures smaller; this one is already the whole ground
            return tex;
        }

        // A readable copy of a texture (imported textures usually are not), through the graphics card.
        static Texture2D Legivel(Texture2D original)
        {
            if (original == null) return null;
            var rt = RenderTexture.GetTemporary(original.width, original.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var antes = RenderTexture.active;
            Graphics.Blit(original, rt);
            RenderTexture.active = rt;
            var copia = new Texture2D(original.width, original.height, TextureFormat.RGBA32, false, false) { wrapMode = TextureWrapMode.Repeat };
            copia.ReadPixels(new Rect(0, 0, original.width, original.height), 0, 0); copia.Apply();
            RenderTexture.active = antes; RenderTexture.ReleaseTemporary(rt);
            return copia;
        }
    }
}
