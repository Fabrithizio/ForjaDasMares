using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

namespace ForjaDasMares.Networking.Editor
{
    // Builds the whole Nascente do Rio in its scene (Scenes/Areas/Area_Nascente), from the plan in NascenteDoRio:
    // ground in the shape of the world map (a river valley about 250 × 290 m), the deep river with its fords, the
    // spring pool, the falls, trees and plants of the Quaternius nature kit, rocks, the props of each corner, the
    // creature bands and leader groups (and the drowned captain at the spring) and the navigation.
    // Can be run again: everything it made is replaced.
    // 04/12/2026: rebuilt for the new shape (was a 128 m square). Light for the phone: the ground becomes the light
    // twin in the build (ChaoLeveNaConstrucao), small plants hide far away in the weak modes (LevezaDoCenario),
    // pictures of the kit at 512 px.
    public static class NascenteInstaller
    {
        const string ScenePath = "Assets/ForjaDasMares/Scenes/Areas/Area_Nascente.unity";
        const string Data = "Assets/ForjaDasMares/Data/World/Areas/";
        const string Art = "Assets/ForjaDasMares/Art/";
        // The ground goes from -Outer to +Outer on both axes; heights from -Ground to Height-Ground.
        const float Outer = 192, Ground = 16, Height = 52;
        const float NivelNorte = 14, NivelSul = -12; // water above the north cliff and below the south fall
        static Terrain terrain;

        [MenuItem("Forja/Mundo/Montar a Nascente do Rio")]
        public static void Montar()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!KitDeNatureza.Garantir()) Debug.LogWarning("NASCENTE: sem o kit de natureza; uso a vegetação antiga.");
            var scene = EditorSceneManager.OpenScene(ScenePath);
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "AreaEnvironment" || go.name == "AreaNavigation" || go.name == "NascenteMontada") Object.DestroyImmediate(go);
            var root = new GameObject("NascenteMontada").transform;
            var random = new System.Random(20261204);

            Terreno(root);
            Limites(root);
            Agua(root);
            Vegetacao(root, random);
            Pedras(root, random);
            Cantos(root, random);
            var world = Object.FindFirstObjectByType<RegionalWorld>();
            Regiao(world);
            Luz();
            bool ok = Navegacao();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("NASCENTE_MONTADA caminhos_ok=" + ok);
            EditorUtility.DisplayDialog("Forja · Nascente do Rio", ok ? "A Nascente do Rio está montada. Dê Play e vá pela saída sul do Refúgio."
                : "A Nascente foi montada, mas algum caminho ficou bloqueado. Veja o aviso amarelo no Console e me mande.", "OK");
        }

        // ---------- Ground ----------
        static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        static float Ruido(Vector2 p, float scale, float seed) => Mathf.PerlinNoise((p.x + seed) * scale, (p.y + seed * 1.7f) * scale);
        // Water level at a point: above the north cliff, in the valley, below the south fall.
        static float Nivel(Vector2 p) => p.y > NascenteDoRio.QuedaNorte.y + .5f ? NivelNorte : p.y < NascenteDoRio.QuedaSul.y - .5f ? NivelSul : 0;

        static float Altura(Vector2 p)
        {
            float road = NascenteDoRio.AEstrada(p), agua = NascenteDoRio.NaAgua(p), poco = Vector2.Distance(p, NascenteDoRio.Poco);
            float open = S(4, 12, road) * S(2, 9, agua) * S(NascenteDoRio.RaioDoPoco + 2, NascenteDoRio.RaioDoPoco + 10, poco);
            // Corners stay mostly flat (room to fight or to rest).
            foreach (var c in NascenteDoRio.Cantos) open *= S(c.raio * .55f, c.raio * 1.15f, Vector2.Distance(p, c.centro));
            float y = (Ruido(p, .05f, 311) * 2.4f + Ruido(p, .014f, 77) * 3.5f) * open;
            // The rocks the spring comes out of.
            float m = Vector2.Distance(p, NascenteDoRio.Cachoeira);
            y += Mathf.Pow(Mathf.Clamp01(1 - m / 8f), 1.4f) * 5.5f;
            // The edge of the place, by the kind of border: cliffs (north), stone ridge (east), the fall (south), forest (west).
            // Near the exits the slopes hug the road: only the road goes on, with the arrow in the gap.
            float dentro = NascenteDoRio.AoContorno(p, out int trecho);
            var borda = NascenteDoRio.BordaDe(trecho);
            float corredor = S(5f, 16f, road);
            if (borda == NascenteDoRio.Borda.Queda)
            {
                // The ground falls away outside: the lower valley of the Gruta is 12 m down.
                if (dentro < 0) y = Mathf.Lerp(y, NivelSul - 1 + Ruido(p, .06f, 9) * 2, S(0, 7, -dentro) * corredor + S(0, 7, -dentro) * (1 - corredor) * .25f);
                else if (dentro < 6) y -= (1 - dentro / 6) * 1.2f; // the edge leans to the fall
            }
            else
            {
                float alto = borda == NascenteDoRio.Borda.Penhasco ? 18 : borda == NascenteDoRio.Borda.Serra ? 15 : 6;
                float largura = borda == NascenteDoRio.Borda.Penhasco ? 7 : borda == NascenteDoRio.Borda.Serra ? 12 : 16;
                float subida = Mathf.Pow(1 - Mathf.Clamp(dentro, 0, largura) / largura, borda == NascenteDoRio.Borda.Penhasco ? 2.2f : 1.4f);
                y += subida * alto * (1 + (Ruido(p, .08f, 57) - .5f) * .5f) * corredor;
                if (dentro < 0) y += (Mathf.Clamp01(-dentro / 20) * alto * .5f + Ruido(p, .07f, 31) * 5 * Mathf.Clamp01(-dentro / 8)) * corredor;
            }
            // River bed, the stream and the pool of the spring (deep; the fords are shallow and can be walked).
            float bank = Mathf.Min(agua, poco - NascenteDoRio.RaioDoPoco);
            if (bank < 2.2f)
            {
                var vau = NascenteDoRio.VauEm(p);
                float nivel = Nivel(p);
                float fundo = poco < NascenteDoRio.RaioDoPoco + 1 ? -2.2f : vau != null ? -.42f : -1.6f;
                y = Mathf.Lerp(nivel + fundo, y, S(-1.2f, 2.2f, bank));
            }
            // The ford island pokes out of the water.
            float ilha = Vector2.Distance(p, NascenteDoRio.Ilha);
            if (ilha < NascenteDoRio.RaioDaIlha + 2) y = Mathf.Max(y, Mathf.Lerp(.55f, -.42f, S(NascenteDoRio.RaioDaIlha - 1.5f, NascenteDoRio.RaioDaIlha + 2, ilha)));
            return y;
        }

        // How much of each ground goes at a point: Breu, rock, earth (grass is the rest).
        static (float breu, float rock, float dirt) Pintura(Vector2 p)
        {
            float road = 1 - S(1.8f, 3.4f, NascenteDoRio.AEstrada(p));
            float bank = Mathf.Min(NascenteDoRio.NaAgua(p), Vector2.Distance(p, NascenteDoRio.Poco) - NascenteDoRio.RaioDoPoco);
            float mud = 1 - S(0, 2.6f, bank);
            float dentro = NascenteDoRio.AoContorno(p, out int trecho); var borda = NascenteDoRio.BordaDe(trecho);
            float rockEdge = borda == NascenteDoRio.Borda.Mata ? 0 : Mathf.Clamp01(1 - dentro / (borda == NascenteDoRio.Borda.Serra ? 11 : 7));
            float rock = Mathf.Max(rockEdge, 1 - S(2, 7, Vector2.Distance(p, NascenteDoRio.Cachoeira))) * (1 - road);
            // Patches of soft earth across the grass (it should not look like one flat carpet).
            float patches = S(.62f, .74f, Ruido(p, .09f, 913)) * .7f;
            float dirt = Mathf.Max(road, Mathf.Max(mud * .85f, patches));
            if (borda == NascenteDoRio.Borda.Queda && dentro < 3) dirt = Mathf.Max(dirt, .6f);
            float breu = 0;
            foreach (var c in NascenteDoRio.Cantos)
            {
                float d = Vector2.Distance(p, c.centro);
                if (c.tipo == NascenteDoRio.Tipo.Breu) breu = Mathf.Max(breu, 1 - S(c.raio * .9f, c.raio * 1.3f, d));
                else if (c.nome == "Charco Negro") { breu = Mathf.Max(breu, (1 - S(c.raio * .5f, c.raio * 1.1f, d)) * .75f); dirt = Mathf.Max(dirt, 1 - S(c.raio * .7f, c.raio * 1.2f, d)); }
                else if (c.tipo == NascenteDoRio.Tipo.Perigo || c.tipo == NascenteDoRio.Tipo.Chefe)
                {
                    // Stains of Breu where the creatures gather; trampled earth around them.
                    float near = 1 - S(c.raio * .3f, c.raio * .95f, d);
                    breu = Mathf.Max(breu, near * S(.6f, .7f, Ruido(p, .2f, 71)) * .9f);
                    dirt = Mathf.Max(dirt, near * .5f);
                }
            }
            // The Breu at the spring stains its shore.
            breu = Mathf.Max(breu, (1 - S(0, 3.5f, Vector2.Distance(p, NascenteDoRio.Poco) - NascenteDoRio.RaioDoPoco)) * S(.45f, .6f, Ruido(p, .25f, 5)) * .8f);
            return (Mathf.Clamp01(breu * (1 - road)), rock, dirt);
        }

        // Tileable textures made here: earth, rock and Breu (the grass is the city's own).
        static Texture2D Textura(string name, System.Func<float, float, Color> pixel)
        {
            string path = Data + "Nascente_" + name + ".png";
            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) tex.SetPixel(x, y, pixel(x / (float)size, y / (float)size));
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat; importer.mipmapEnabled = true; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        // Value noise that repeats at the borders of the texture (u, v from 0 to 1).
        static float Rep(float u, float v, int cells, int seed)
        {
            float x = u * cells, y = v * cells; int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float H(int i, int j) { i = ((i % cells) + cells) % cells; j = ((j % cells) + cells) % cells; uint h = (uint)(i * 374761393 + j * 668265263 + seed * 982451653); h = (h ^ (h >> 13)) * 1274126177u; return (h & 0xffff) / 65535f; }
            return Mathf.Lerp(Mathf.Lerp(H(x0, y0), H(x0 + 1, y0), fx), Mathf.Lerp(H(x0, y0 + 1), H(x0 + 1, y0 + 1), fx), fy);
        }
        static float Fbm(float u, float v, int seed) => Rep(u, v, 4, seed) * .5f + Rep(u, v, 8, seed + 1) * .3f + Rep(u, v, 24, seed + 2) * .2f;

        static TerrainLayer Camada(string name, Texture2D tex, float tile, float smooth)
        {
            string path = Data + "Nascente_" + name + ".terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null) { layer = new TerrainLayer(); AssetDatabase.CreateAsset(layer, path); }
            layer.diffuseTexture = tex; layer.tileSize = new Vector2(tile, tile); layer.smoothness = smooth; layer.metallic = 0;
            EditorUtility.SetDirty(layer); return layer;
        }

        static TerrainLayer[] Camadas()
        {
            var grama = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Cidade/_Chao/GramaTextura.png");
            if (grama == null) grama = Textura("Grama", (u, v) => Color.Lerp(new Color(.24f, .42f, .16f), new Color(.38f, .58f, .22f), Fbm(u, v, 7)));
            var terra = Textura("Terra", (u, v) =>
            {
                float n = Fbm(u, v, 3), fine = Rep(u, v, 64, 9);
                var c = Color.Lerp(new Color(.36f, .27f, .17f), new Color(.52f, .40f, .26f), n);
                if (fine > .86f) c = Color.Lerp(c, new Color(.66f, .58f, .46f), .6f); // little pebbles
                return c;
            });
            var pedra = Textura("Pedra", (u, v) =>
            {
                float n = Fbm(u, v, 17), crack = Mathf.Abs(Rep(u, v, 6, 23) - .5f);
                var c = Color.Lerp(new Color(.40f, .40f, .39f), new Color(.60f, .59f, .55f), n);
                if (crack < .025f) c *= .62f;
                return c;
            });
            var breu = Textura("Breu", (u, v) =>
            {
                float n = Fbm(u, v, 41), vein = Mathf.Abs(Rep(u, v, 5, 47) - .5f);
                var c = Color.Lerp(new Color(.07f, .03f, .1f), new Color(.16f, .07f, .21f), n);
                if (vein < .03f) c = Color.Lerp(c, new Color(.55f, .2f, .75f), 1 - vein / .03f); // glowing veins
                return c;
            });
            return new[] { Camada("Grama", grama, 7, 0), Camada("Terra", terra, 5, .05f), Camada("Pedra", pedra, 6, .15f), Camada("Breu", breu, 4, .6f) };
        }

        static void Terreno(Transform parent)
        {
            string path = Data + "nascente_Terreno.asset";
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            if (data == null) { data = new TerrainData(); AssetDatabase.CreateAsset(data, path); }
            const int res = 257; // must be 2^n + 1 (1,5 m a sample: the light twin of the phone stays at 66 thousand points)
            data.heightmapResolution = res; data.alphamapResolution = 512; data.size = new Vector3(Outer * 2, Height, Outer * 2);
            data.terrainLayers = Camadas();
            var heights = new float[res, res];
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                {
                    var p = new Vector2(-Outer + x * Outer * 2 / (res - 1), -Outer + z * Outer * 2 / (res - 1));
                    heights[z, x] = Mathf.Clamp01((Ground + Altura(p)) / Height);
                }
            data.SetHeights(0, 0, heights);
            const int a = 512;
            var alpha = new float[a, a, 4];
            for (int z = 0; z < a; z++)
                for (int x = 0; x < a; x++)
                {
                    var p = new Vector2(-Outer + x * Outer * 2 / (a - 1f), -Outer + z * Outer * 2 / (a - 1f));
                    var (breu, rock, dirt) = Pintura(p);
                    rock *= 1 - breu; dirt = Mathf.Min(dirt, 1 - breu - rock);
                    alpha[z, x, 3] = breu; alpha[z, x, 2] = rock; alpha[z, x, 1] = Mathf.Max(0, dirt);
                    alpha[z, x, 0] = Mathf.Max(0, 1 - breu - rock - Mathf.Max(0, dirt));
                }
            data.SetAlphamaps(0, 0, alpha);
            EditorUtility.SetDirty(data);
            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terreno"; go.transform.SetParent(parent); go.transform.position = new Vector3(-Outer, -Ground, -Outer); go.layer = 8;
            terrain = go.GetComponent<Terrain>(); terrain.heightmapPixelError = 6; terrain.drawInstanced = true;
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ForjaDasMares/Data/World/Terrain.mat");
            if (mat != null) terrain.materialTemplate = mat;
        }

        static float Chao(Vector2 p) => terrain.SampleHeight(new Vector3(p.x, 0, p.y)) + terrain.transform.position.y;

        // Invisible walls a few steps outside the outline (the exit arrows sit inside it), and the deep river:
        // blocks over the water everywhere except at the fords and beyond the falls.
        static void Limites(Transform parent)
        {
            var holder = new GameObject("Limites").transform; holder.SetParent(parent, false);
            var c = NascenteDoRio.Contorno; int n = c.Length;
            // The outline pushed 3 m outwards (the centre of the shape is near the origin).
            Vector2 Fora(Vector2 v) => v + v.normalized * 3;
            for (int i = 0; i < n; i++) Parede(holder, "Limite", Fora(c[i]), Fora(c[(i + 1) % n]), 30, 1.2f);
            var rio = RioSuave();
            for (int i = 0; i + 2 < rio.Count; i += 2)
            {
                Vector2 a = rio[i], b = rio[i + 2], meio = (a + b) * .5f;
                if (NascenteDoRio.AoContorno(meio) < -2 || meio.y > NascenteDoRio.QuedaNorte.y || meio.y < NascenteDoRio.QuedaSul.y) continue;
                bool vau = false; foreach (var v in NascenteDoRio.Vaus) if (Vector2.Distance(meio, v.centro) < v.raio + .5f) vau = true;
                if (vau) continue;
                Parede(holder, "RioFundo", a, b, 6, NascenteDoRio.LarguraDoRio - 1.4f).layer = Agua4;
            }
            // The pool of the spring is deep too.
            for (int i = 0; i < 3; i++)
            {
                float ang = i * 60;
                var go = new GameObject("PocoFundo"); go.transform.SetParent(holder, false); go.layer = Agua4;
                go.transform.SetPositionAndRotation(new Vector3(NascenteDoRio.Poco.x, 1, NascenteDoRio.Poco.y), Quaternion.Euler(0, ang, 0));
                go.AddComponent<BoxCollider>().size = new Vector3(NascenteDoRio.RaioDoPoco * 1.5f, 6, NascenteDoRio.RaioDoPoco * .9f);
            }
        }
        // The deep water is on the "Water" layer: it stops walking (the hero, the creatures' navigation), but the jumps and
        // teleports of the abilities pass over it (Fabricio, 04/12: a Salto or Impulso can cut across the river).
        // The outline walls stay on the wall layer: nothing leaves the place.
        const int Agua4 = 4;
        static GameObject Parede(Transform parent, string name, Vector2 a, Vector2 b, float altura, float espessura)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.layer = 9;
            var mid = (a + b) * .5f; var d = b - a;
            float baixo = Mathf.Min(Chao(a), Mathf.Min(Chao(b), Chao(mid))) - 2, alto = Mathf.Max(Chao(a), Mathf.Max(Chao(b), Chao(mid))) + altura;
            go.transform.SetPositionAndRotation(new Vector3(mid.x, (baixo + alto) * .5f, mid.y), Quaternion.LookRotation(new Vector3(d.x, 0, d.y)));
            go.AddComponent<BoxCollider>().size = new Vector3(espessura, alto - baixo, d.magnitude + .6f);
            // The auto-walk (minimap click) keeps a step away from walls and deep water, so it never rubs on them.
            var vol = go.AddComponent<NavMeshModifierVolume>(); vol.size = new Vector3(espessura + 1.6f, alto - baixo, d.magnitude + .6f); vol.center = Vector3.zero; vol.area = 1;
            return go;
        }

        // ---------- Water ----------
        static List<Vector2> Suave(Vector2[] pts, float passo = 1)
        {
            var list = new List<Vector2>();
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector2 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(pts.Length - 1, i + 2)];
                int steps = Mathf.CeilToInt(Vector2.Distance(p1, p2) / passo);
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps, t2 = t * t, t3 = t2 * t;
                    list.Add(.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3));
                }
            }
            list.Add(pts[pts.Length - 1]);
            return list;
        }
        static List<Vector2> RioSuave() => Suave(NascenteDoRio.Rio);

        static Material Mat(string name, Color color, float smooth, Texture texture)
        {
            string path = Data + "Nascente_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.color = color; m.SetFloat("_Smoothness", smooth);
            if (texture != null) m.SetTexture("_BaseMap", texture);
            EditorUtility.SetDirty(m); return m;
        }

        static Mesh Salvar(Mesh mesh)
        {
            string path = Data + "Nascente_" + mesh.name + ".asset";
            var prior = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (prior == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, prior); return prior;
        }

        static GameObject Malha(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = Salvar(mesh);
            var r = go.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // The water flows by itself when the game runs (RioAnimado finds it by its name).
            return go;
        }

        // A strip of water along a line. The height follows the level of each point, so where the level jumps (the
        // falls of the north cliff and of the south) the strip becomes a steep sheet: the waterfall.
        static Mesh Faixa(string name, List<Vector2> line, float largura)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            float along = 0, half = largura * .5f + .5f;
            for (int i = 0; i < line.Count; i++)
            {
                var dir = (line[Mathf.Min(line.Count - 1, i + 1)] - line[Mathf.Max(0, i - 1)]).normalized;
                var side = new Vector2(-dir.y, dir.x);
                if (i > 0) along += Vector2.Distance(line[i], line[i - 1]);
                float y = Nivel(line[i]) - .32f;
                var a = line[i] - side * half; var b = line[i] + side * half;
                v.Add(new Vector3(a.x, y, a.y)); v.Add(new Vector3(b.x, y, b.y));
                uv.Add(new Vector2(along / 6f, 0)); uv.Add(new Vector2(along / 6f, 1));
                if (i > 0) { int k = i * 2; tri.AddRange(new[] { k - 2, k - 1, k, k - 1, k + 1, k }); } // facing up
            }
            var mesh = new Mesh { name = name, indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        static void Agua(Transform parent)
        {
            var holder = new GameObject("Agua").transform; holder.SetParent(parent, false);
            var ripples = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ForjaDasMares/Data/World/Town/AguaRio.png");
            // The river gets darker at the spring: the Breu is in the water.
            var rio = Mat("Rio", new Color(.36f, .6f, .74f), .9f, ripples);
            var escura = Mat("AguaDoBreu", new Color(.34f, .22f, .5f), .93f, ripples);
            var queda = Mat("Cachoeira", new Color(.62f, .78f, .9f), .85f, ripples);
            const float y = -.32f;

            Malha(holder, "Rio", Faixa("Rio", RioSuave(), NascenteDoRio.LarguraDoRio), rio);
            var riacho = Malha(holder, "Riacho", Faixa("Riacho", Suave(new[] { NascenteDoRio.Poco }.Concat(NascenteDoRio.Riacho).ToArray()), NascenteDoRio.LarguraDoRiacho), Mat("Riacho", new Color(.33f, .42f, .62f), .9f, ripples));
            riacho.transform.position = Vector3.up * .015f;

            // Pool of the spring (dark, the Breu is here).
            var disc = new Mesh { name = "Poco" }; var dv = new List<Vector3> { new Vector3(NascenteDoRio.Poco.x, y + .01f, NascenteDoRio.Poco.y) }; var duv = new List<Vector2> { NascenteDoRio.Poco / 6f }; var dt = new List<int>();
            const int n = 40; float r = NascenteDoRio.RaioDoPoco + .9f;
            for (int i = 0; i <= n; i++)
            {
                float ang = i * Mathf.PI * 2 / n; var p = NascenteDoRio.Poco + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                dv.Add(new Vector3(p.x, y + .01f, p.y)); duv.Add(p / 6f);
                if (i > 0) dt.AddRange(new[] { 0, i + 1, i });
            }
            disc.SetVertices(dv); disc.SetUVs(0, duv); disc.SetTriangles(dt, 0); disc.RecalculateNormals(); disc.RecalculateBounds();
            Malha(holder, "PocoDaNascente", disc, escura);

            // The small waterfall that comes out of the rocks, east of the pool.
            float top = Chao(NascenteDoRio.Cachoeira) - .3f;
            var fx = NascenteDoRio.Cachoeira.x - 3.2f; var fz = NascenteDoRio.Cachoeira.y;
            var fall = new Mesh { name = "Cachoeira" };
            fall.SetVertices(new List<Vector3> { new Vector3(fx, y, fz - 1.4f), new Vector3(fx, y, fz + 1.4f), new Vector3(fx + .8f, top, fz - 1.1f), new Vector3(fx + .8f, top, fz + 1.1f) });
            fall.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 2), new Vector2(1, 2) });
            fall.SetTriangles(new[] { 0, 2, 1, 1, 2, 3, 0, 1, 2, 1, 3, 2 }, 0); fall.RecalculateNormals(); fall.RecalculateBounds();
            Malha(holder, "Cachoeira", fall, queda);
            // The navigation also avoids the deep pool (the walls of Limites already close the river).
            var bloqueio = new GameObject("AguaBloqueio").transform; bloqueio.SetParent(holder, false);
            foreach (float ang in new[] { 0f, 45f })
            {
                var go = new GameObject("PocoBloqueio"); go.transform.SetParent(bloqueio, false);
                go.transform.position = new Vector3(NascenteDoRio.Poco.x, 0, NascenteDoRio.Poco.y); go.transform.rotation = Quaternion.Euler(0, ang, 0);
                float side = NascenteDoRio.RaioDoPoco * 2 * .84f;
                var vol = go.AddComponent<NavMeshModifierVolume>(); vol.size = new Vector3(side, 5, side); vol.center = Vector3.zero; vol.area = 1;
            }
        }

        // ---------- Things on the ground ----------
        static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(Art + path);

        static Bounds Caixa(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.one);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // Puts a model on the ground at (x, z), turned and scaled to a height. Blocking ones get a box on layer 9.
        static GameObject Por(Transform parent, GameObject prefab, Vector2 at, float altura, float giro, bool bloqueia, float afundar = 0)
        {
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, giro, 0)); go.transform.localScale = Vector3.one;
            var b = Caixa(go);
            if (altura > 0 && b.size.y > .001f) { go.transform.localScale = Vector3.one * (altura / b.size.y); b = Caixa(go); }
            go.transform.position += new Vector3(at.x - b.center.x, Chao(at) - b.min.y - afundar, at.y - b.center.z);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) if (altura > 0 && altura < 1.6f) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (bloqueia)
            {
                b = Caixa(go);
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                var box = go.AddComponent<BoxCollider>();
                var s = go.transform.lossyScale;
                box.center = go.transform.InverseTransformPoint(b.center);
                // Slightly smaller than the drawing (round rocks), so the way around them stays open.
                box.size = new Vector3(b.size.x * .8f / s.x, b.size.y / s.y, b.size.z * .8f / s.z);
                go.layer = 9;
            }
            return go;
        }
        // A tree: blocks with a thin trunk (a capsule), not with its whole crown.
        static GameObject Arvore(Transform parent, GameObject prefab, Vector2 at, float altura, System.Random random)
        {
            var t = Por(parent, prefab, at, altura, (float)random.NextDouble() * 360, false);
            if (t == null) return null;
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            var cap = t.AddComponent<CapsuleCollider>(); var s = t.transform.lossyScale.y;
            cap.radius = .45f / s; cap.height = altura * .6f / s; cap.center = new Vector3(0, cap.height * .5f, 0);
            cap.center = t.transform.InverseTransformPoint(new Vector3(at.x, Chao(at) + altura * .3f, at.y));
            t.layer = 9;
            // The crown: a trigger on the TransparentFX layer, only for the camera (the tree fades when it hides the hero).
            var copa = new GameObject("Copa"); copa.layer = 1; copa.transform.SetParent(t.transform, false);
            copa.transform.position = new Vector3(at.x, Chao(at) + altura * .68f, at.y);
            var esfera = copa.AddComponent<SphereCollider>(); esfera.isTrigger = true; esfera.radius = altura * .36f / Mathf.Max(.001f, t.transform.lossyScale.y);
            return t;
        }

        static Vector2 Rand(System.Random r, float range) => new Vector2((float)(r.NextDouble() * 2 - 1) * range, (float)(r.NextDouble() * 2 - 1) * range);
        static T Um<T>(System.Random r, T[] lista) => lista[r.Next(lista.Length)];

        static bool Livre(Vector2 p, float estrada, float agua, float borda = 1.5f)
        {
            if (NascenteDoRio.AoContorno(p) < borda) return false;
            if (NascenteDoRio.AEstrada(p) < estrada) return false;
            if (NascenteDoRio.NaAgua(p) < agua) return false;
            if (Vector2.Distance(p, NascenteDoRio.Poco) < NascenteDoRio.RaioDoPoco + agua) return false;
            return true;
        }
        static bool PertoDoBreu(Vector2 p) =>
            NascenteDoRio.Cantos.Any(c => (c.tipo == NascenteDoRio.Tipo.Breu || c.nome == "Charco Negro" || c.nome == "Toca do Breu") && Vector2.Distance(p, c.centro) < c.raio + 10)
            || Vector2.Distance(p, NascenteDoRio.Poco) < NascenteDoRio.RaioDoPoco + 8;

        static void Vegetacao(Transform parent, System.Random random)
        {
            bool kit = KitDeNatureza.Pronto;
            // 04/12/2026 (FPS in the forest): the lighter models of the kit inside; the heaviest (CommonTree_1, Pine_1/2) only far.
            var arvores = kit ? KitDeNatureza.Grupo(new[] { "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5", "Pine_3", "Pine_4", "Pine_5" }) : VegetacaoInstaller.Load("Arvores");
            var leves = kit ? KitDeNatureza.Grupo(new[] { "CommonTree_4", "CommonTree_5", "Pine_4", "Pine_5" }) : arvores;
            var pinheiros = kit ? KitDeNatureza.Grupo(new[] { "Pine_3", "Pine_4", "Pine_5" }) : arvores;
            var secas = kit ? KitDeNatureza.Grupo(new[] { "DeadTree_1", "DeadTree_2", "DeadTree_3", "DeadTree_4", "DeadTree_5" }) : arvores;
            var miudas = kit ? KitDeNatureza.Grupo(KitDeNatureza.Miudas) : VegetacaoInstaller.Load("Gramas");
            var flores = kit ? KitDeNatureza.Grupo(KitDeNatureza.Flores) : VegetacaoInstaller.Load("Flores");
            var arbustos = kit ? KitDeNatureza.Grupo(KitDeNatureza.Arbustos) : VegetacaoInstaller.Load("Gramas");
            var juncos = kit ? KitDeNatureza.Grupo(new[] { "Grass_Common_Tall", "Grass_Wispy_Tall" }) : VegetacaoInstaller.Load("Gramas");
            var holder = new GameObject("Vegetacao").transform; holder.SetParent(parent, false);
            var miudasHolder = new GameObject("Miudezas").transform; miudasHolder.SetParent(holder, false);
            int trees = 0, plants = 0;
            // Trees inside the place: scattered, thick near the borders and in the Bosque Sussurrante, dead near the Breu.
            if (arvores.Length > 0)
                for (float x = -130; x < 130; x += 5.2f)
                    for (float z = -152; z < 152; z += 5.2f)
                    {
                        var p = new Vector2(x, z) + Rand(random, 2f);
                        if (!Livre(p, 7f, 3.2f, 2.5f)) continue;
                        float dentro = NascenteDoRio.AoContorno(p, out int trecho); var borda = NascenteDoRio.BordaDe(trecho);
                        float chance = .1f;
                        if (dentro < 18) chance = borda == NascenteDoRio.Borda.Mata ? .45f : borda == NascenteDoRio.Borda.Queda ? .1f : .3f;
                        bool skip = false;
                        foreach (var c in NascenteDoRio.Cantos)
                        {
                            float d = Vector2.Distance(p, c.centro);
                            if (c.nome == "Bosque Sussurrante") { if (d < c.raio) chance = d < 6 ? .1f : .45f; continue; }
                            if (c.tipo == NascenteDoRio.Tipo.Segredo) { if (d < 3.2f) skip = true; else if (d < 9 && p.y < c.centro.y + 2) chance = .95f; continue; }
                            if (d < c.raio * .8f) skip = true;
                        }
                        foreach (var v in NascenteDoRio.Vaus) if (Vector2.Distance(p, v.centro) < v.raio + 4) skip = true;
                        if (Vector2.Distance(p, NascenteDoRio.Cachoeira) < 7) skip = true;
                        if (Vector3.Distance(new Vector3(p.x, 0, p.y), NascenteDoRio.Chegada) < 10) skip = true;
                        if (skip || random.NextDouble() > chance) continue;
                        var lista = PertoDoBreu(p) ? secas : borda == NascenteDoRio.Borda.Serra || borda == NascenteDoRio.Borda.Penhasco ? (random.NextDouble() < .6 ? pinheiros : arvores) : arvores;
                        bool seca = lista == secas;
                        if (Arvore(holder, Um(random, lista), p, (seca ? 4.2f : 4.6f) + (float)random.NextDouble() * 1.6f, random) != null) trees++;
                    }
            // Small plants: grass everywhere, flowers in the calm corners, bushes and ferns by the forest. They hide
            // far away in the weak modes (LevezaDoCenario: under 1,6 m).
            for (float x = -128; x < 128; x += 3.6f)
                for (float z = -150; z < 150; z += 3.6f)
                {
                    var p = new Vector2(x, z) + Rand(random, 1.4f);
                    if (!Livre(p, 2.6f, .8f, 1)) continue;
                    if (NascenteDoRio.Cantos.Any(c => c.tipo == NascenteDoRio.Tipo.Breu && Vector2.Distance(p, c.centro) < c.raio + 1)) continue;
                    bool calmo = NascenteDoRio.Cantos.Any(c => c.tipo == NascenteDoRio.Tipo.Seguro && Vector2.Distance(p, c.centro) < c.raio);
                    bool mato = NascenteDoRio.AoContorno(p) < 20;
                    double roll = random.NextDouble();
                    GameObject g = null;
                    if (flores.Length > 0 && roll < (calmo ? .3f : .05f)) g = Por(miudasHolder, Um(random, flores), p, .5f + (float)random.NextDouble() * .4f, (float)random.NextDouble() * 360, false);
                    else if (arbustos.Length > 0 && mato && roll < .2f) g = Por(miudasHolder, Um(random, arbustos), p, .8f + (float)random.NextDouble() * .6f, (float)random.NextDouble() * 360, false);
                    else if (miudas.Length > 0 && roll < .45f) g = Por(miudasHolder, Um(random, miudas), p, .35f + (float)random.NextDouble() * .35f, (float)random.NextDouble() * 360, false);
                    if (g != null) plants++;
                }
            // Reeds along the river banks.
            if (juncos.Length > 0)
                foreach (var p in RioSuave().Where((_, i) => i % 3 == 0))
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var q = p + Rand(random, 1.2f) + new Vector2(s * (NascenteDoRio.LarguraDoRio * .5f + 1.4f), 0);
                        if (Livre(q, 2.4f, .5f)) { if (Por(miudasHolder, Um(random, juncos), q, .9f + (float)random.NextDouble() * .5f, (float)random.NextDouble() * 360, false) != null) plants++; }
                    }
            // Forest beyond the outline (on the cliffs, the ridge and the closed forest), so the view never ends in a gap.
            // Lighter trees here; nothing below the south fall near the river.
            if (leves.Length > 0)
                for (float x = -Outer + 4; x < Outer - 4; x += 8.5f)
                    for (float z = -Outer + 4; z < Outer - 4; z += 8.5f)
                    {
                        var p = new Vector2(x, z) + Rand(random, 2.4f);
                        float dentro = NascenteDoRio.AoContorno(p, out int trecho);
                        if (dentro > -4 || dentro < -36 || NascenteDoRio.AEstrada(p) < 7 || NascenteDoRio.AoRio(p) < 9) continue;
                        var borda = NascenteDoRio.BordaDe(trecho);
                        float chance = borda == NascenteDoRio.Borda.Mata ? .6f : borda == NascenteDoRio.Borda.Queda ? .2f : .4f;
                        if (random.NextDouble() > chance) continue;
                        if (Arvore(holder, Um(random, borda == NascenteDoRio.Borda.Mata ? leves : pinheiros.Length > 0 ? pinheiros : leves), p, 6 + (float)random.NextDouble() * 3, random) != null) trees++;
                    }
            Debug.Log("NASCENTE_VEGETACAO arvores=" + trees + " plantas=" + plants);
        }

        static void Pedras(Transform parent, System.Random random)
        {
            var holder = new GameObject("Pedras").transform; holder.SetParent(parent, false);
            bool kit = KitDeNatureza.Pronto;
            var rochas = kit ? KitDeNatureza.Grupo(KitDeNatureza.Rochas) : new GameObject[0];
            var grande = rochas.Length > 0 ? null : (Load("Cidade/Rochas/Rochas.prefab") ?? Load("ExpeditionSet/rock.fbx"));
            GameObject Rocha() => rochas.Length > 0 ? Um(random, rochas) : grande;
            var seixos = kit ? KitDeNatureza.Grupo(KitDeNatureza.Seixos) : new[] { Load("ExpeditionSet/rock.fbx") };
            var passagem = kit ? KitDeNatureza.Grupo(KitDeNatureza.Passagem) : seixos;
            // The rocks the spring comes out of, around the waterfall.
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36 * Mathf.Deg2Rad; float d = 2.8f + (float)random.NextDouble() * 2.6f;
                var p = NascenteDoRio.Cachoeira + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (p.x < NascenteDoRio.Cachoeira.x - 2.2f && Mathf.Abs(p.y - NascenteDoRio.Cachoeira.y) < 1.8f) continue; // the waterfall itself
                Por(holder, Rocha(), p, 2.4f + (float)random.NextDouble() * 2.6f, (float)random.NextDouble() * 360, true, .5f);
            }
            // Pedras Partidas: big broken rocks with room to fight between them.
            var pedras = NascenteDoRio.Cantos.First(c => c.nome == "Pedras Partidas").centro;
            for (int i = 0; i < 14; i++)
            {
                float a = (i * 26 + (float)random.NextDouble() * 15) * Mathf.Deg2Rad; float d = 8 + (float)random.NextDouble() * 7;
                var p = pedras + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (!Livre(p, 4.5f, 2)) continue;
                Por(holder, Rocha(), p, 1.8f + (float)random.NextDouble() * 2.8f, (float)random.NextDouble() * 360, true, .3f);
            }
            // The stone ridge (east) and the cliffs (north): big rocks along the inner foot of the slope.
            for (int i = 0; i < NascenteDoRio.Contorno.Length; i++)
            {
                var borda = NascenteDoRio.BordaDe(i);
                if (borda == NascenteDoRio.Borda.Mata || borda == NascenteDoRio.Borda.Queda) continue;
                Vector2 a = NascenteDoRio.Contorno[i], b = NascenteDoRio.Contorno[(i + 1) % NascenteDoRio.Contorno.Length];
                for (float t = 0; t < 1; t += 9f / Vector2.Distance(a, b))
                {
                    var p = Vector2.Lerp(a, b, t); p -= p.normalized * (6 + (float)random.NextDouble() * 4);
                    if (random.NextDouble() > .55f || !Livre(p, 6, 3, 2)) continue;
                    Por(holder, Rocha(), p, 2.2f + (float)random.NextDouble() * 3, (float)random.NextDouble() * 360, true, .6f);
                }
            }
            // Small stones on the river banks.
            var line = RioSuave();
            for (int i = 4; i < line.Count; i += 6)
            {
                var dir = (line[Mathf.Min(line.Count - 1, i + 1)] - line[i - 1]).normalized; var side = new Vector2(-dir.y, dir.x) * (i % 12 == 4 ? 1 : -1);
                var p = line[i] + side * (NascenteDoRio.LarguraDoRio * .5f + .8f);
                if (NascenteDoRio.VauEm(p) != null || !Livre(p, 3, -.2f)) continue;
                Por(holder, Um(random, seixos), p, .4f + (float)random.NextDouble() * .5f, (float)random.NextDouble() * 360, false, .1f);
            }
            // Stepping stones across the working fords; the Vau das Pedras has its stones fallen in the water.
            foreach (var vau in NascenteDoRio.Vaus)
            {
                if (vau.nome == "Ilha do Vau") continue; // the island is the crossing
                var perto = line.OrderBy(q => Vector2.Distance(q, vau.centro)).First(); int k = line.IndexOf(perto);
                var vdir = (line[Mathf.Min(line.Count - 1, k + 2)] - line[Mathf.Max(0, k - 2)]).normalized; var across = new Vector2(-vdir.y, vdir.x);
                bool quebrado = vau.nome == "Vau das Pedras";
                for (int i = -2; i <= 2; i++)
                {
                    var p = vau.centro + across * (i * 1.6f) + vdir * ((i % 2) * .7f);
                    if (quebrado) p += vdir * (2.5f + (float)random.NextDouble() * 2.5f) * (i % 2 == 0 ? 1 : -1); // carried away by the water
                    var s = Por(holder, Um(random, passagem), p, quebrado ? .3f : .4f, (float)random.NextDouble() * 360, false, quebrado ? .25f : .05f);
                    if (s != null) s.transform.localScale = Vector3.Scale(s.transform.localScale, new Vector3(1.5f, 1, 1.5f));
                }
            }
        }

        static void Placa(Transform parent, Vector2 at, float giro, string texto)
        {
            var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/ForjaDasMares/Data/World/Wood.mat");
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube); post.name = "Placa"; post.transform.SetParent(parent, false);
            post.transform.position = new Vector3(at.x, Chao(at) + .9f, at.y); post.transform.localScale = new Vector3(.18f, 1.8f, .18f); post.layer = 9;
            if (wood != null) post.GetComponent<Renderer>().sharedMaterial = wood;
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube); board.name = "Tabua"; board.transform.SetParent(parent, false);
            board.transform.position = post.transform.position + Vector3.up * .65f; board.transform.rotation = Quaternion.Euler(0, giro, 0);
            board.transform.localScale = new Vector3(1.7f, .55f, .08f); Object.DestroyImmediate(board.GetComponent<Collider>());
            if (wood != null) board.GetComponent<Renderer>().sharedMaterial = wood;
            var label = new GameObject("Texto").AddComponent<TextMesh>(); label.transform.SetParent(parent, false);
            label.transform.position = board.transform.position + Quaternion.Euler(0, giro, 0) * new Vector3(0, 0, -.06f);
            label.transform.rotation = Quaternion.Euler(0, giro, 0);
            label.text = texto; label.fontSize = 40; label.characterSize = .045f; label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center;
            label.color = new Color(1f, .93f, .76f);
        }

        static void Fogueira(Transform parent, Vector2 at, bool acesa = true)
        {
            var wood = AssetDatabase.LoadAssetAtPath<Material>("Assets/ForjaDasMares/Data/World/Wood.mat");
            var holder = new GameObject("Fogueira").transform; holder.SetParent(parent, false);
            holder.position = new Vector3(at.x, Chao(at), at.y);
            for (int i = 0; i < 4; i++)
            {
                var log = GameObject.CreatePrimitive(PrimitiveType.Cylinder); log.name = "Lenha"; log.transform.SetParent(holder, false);
                Object.DestroyImmediate(log.GetComponent<Collider>());
                log.transform.localPosition = new Vector3(0, .12f, 0); log.transform.localRotation = Quaternion.Euler(80, i * 45, 0); log.transform.localScale = new Vector3(.13f, .45f, .13f);
                if (wood != null) log.GetComponent<Renderer>().sharedMaterial = wood;
            }
            if (!acesa) return;
            var light = new GameObject("Brasa").AddComponent<Light>(); light.transform.SetParent(holder, false); light.transform.localPosition = Vector3.up * .5f;
            light.type = LightType.Point; light.color = new Color(1f, .62f, .3f); light.range = 7; light.intensity = 2.4f; light.shadows = LightShadows.None;
        }

        // ---------- What each corner holds ----------
        static Vector2 Centro(string nome) => NascenteDoRio.Cantos.First(c => c.nome == nome).centro;
        static void Cantos(Transform parent, System.Random random)
        {
            var holder = new GameObject("Cantos").transform; holder.SetParent(parent, false);
            var breu = Mat("Breu", new Color(.16f, .05f, .26f), .95f, null);
            bool kit = KitDeNatureza.Pronto;
            var cogumelos = kit ? KitDeNatureza.Grupo(KitDeNatureza.Cogumelos) : new[] { Load("ExpeditionSet/mushrooms.fbx") };
            var arbusto = kit ? KitDeNatureza.Modelo("Bush_Common") : Load("ExpeditionSet/bush.fbx");
            var secas = kit ? KitDeNatureza.Grupo(KitDeNatureza.Secas) : new GameObject[0];
            var barril = Load("ExpeditionSet/barrel.fbx"); var caixa = Load("ExpeditionSet/crate.fbx"); var selo = Load("ExpeditionSet/seal.fbx");
            var bandeira = Load("ExpeditionSet/banner.fbx"); var suprimento = Load("ExpeditionSet/supply.fbx");
            var tenda = Load("Cidade/Tenda/Tenda.prefab"); var caixotes = Load("Cidade/Caixotes/Caixotes.prefab"); var banco = Load("Cidade/Banco/Banco.prefab");
            void Cogumelos(Vector2 centro, int n, float raio) { for (int i = 0; i < n; i++) { var p = centro + Rand(random, raio); if (Livre(p, 3, 2)) Por(holder, Um(random, cogumelos), p, .5f + (float)random.NextDouble() * .5f, (float)random.NextDouble() * 360, false); } }
            void Secas(Vector2 centro, int n, float raio) { if (secas.Length == 0) return; for (int i = 0; i < n; i++) { var p = centro + Rand(random, raio); if (Livre(p, 4, 3)) Arvore(holder, Um(random, secas), p, 4 + (float)random.NextDouble() * 1.5f, random); } }

            // Vau do Norte: where you arrive. A Liga camp left behind (Nara's map is old): tent, crates, a fire. Safe.
            var vau = new GameObject("VauDoNorte").transform; vau.SetParent(holder, false);
            var acamp = new Vector2(-28, 118);
            Por(vau, tenda, acamp + new Vector2(-2, 5), 3.2f, 120, true);
            Por(vau, caixotes, acamp + new Vector2(2.5f, -2.5f), 1.3f, 30, true);
            Por(vau, suprimento, acamp + new Vector2(-4.5f, -1), 1, 200, true);
            Por(vau, banco, acamp + new Vector2(4, 2), .9f, 75, true);
            Fogueira(vau, acamp + new Vector2(1, 1.5f));
            Placa(vau, new Vector2(-9, 128), 0, "NASCENTE DO RIO\nPoço da Nascente ao sul");

            // Ninho do Javali-Rei: a ring of fallen dead trees and trampled earth; the boars live around it.
            var ninho = Centro("Ninho do Javali-Rei");
            Secas(ninho, 6, 12);
            for (int i = 0; i < 8; i++) { float a = i * 45 * Mathf.Deg2Rad; var p = ninho + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 9; if (Livre(p, 3, 2)) Por(holder, arbusto, p, 1.3f, (float)random.NextDouble() * 360, true); }

            // Bosque Sussurrante: the forest (trees from the vegetation pass) with mushrooms; the taken animals live here.
            Cogumelos(Centro("Bosque Sussurrante"), 18, 20);

            // Clareira Quieta: an old well and benches. Safe.
            var clareira = Centro("Clareira Quieta");
            Por(holder, Load("Cidade/Poco/Poco.prefab"), clareira, 2.2f, 20, true);
            Por(holder, banco, clareira + new Vector2(3.6f, 2.8f), .9f, 230, true);
            Por(holder, banco, clareira + new Vector2(-3.4f, -3), .9f, 50, true);

            // The three banners of the lost Liga patrol (side mission) and the note at the camp.
            foreach (var e in NascenteDoRio.Estandartes) Por(holder, bandeira, new Vector2(e.x, e.z), 2.2f, (e.x * 13) % 360, true);

            // Toca do Breu: a dark seal in the ground, mushrooms and dead trees.
            var toca = Centro("Toca do Breu");
            Por(holder, selo, toca, 1.3f, 0, true);
            Cogumelos(toca, 8, 9); Secas(toca, 3, 10);

            // Charco Negro: dark mud with puddles, dead trees and mushrooms (no longer burns: a swamp with creatures).
            var charco = Centro("Charco Negro");
            Secas(charco, 6, 13); Cogumelos(charco, 10, 12);
            var lama = Mat("LamaDoCharco", new Color(.12f, .08f, .14f), .85f, null);
            for (int i = 0; i < 6; i++)
            {
                var p = charco + Rand(random, 9);
                var poca = GameObject.CreatePrimitive(PrimitiveType.Cylinder); poca.name = "Poca"; poca.transform.SetParent(holder, false);
                Object.DestroyImmediate(poca.GetComponent<Collider>());
                float r = 1.5f + (float)random.NextDouble() * 2.5f;
                poca.transform.position = new Vector3(p.x, Chao(p) + .03f, p.y); poca.transform.localScale = new Vector3(r * 2, .02f, r * 1.6f);
                poca.transform.rotation = Quaternion.Euler(0, (float)random.NextDouble() * 180, 0);
                poca.GetComponent<Renderer>().sharedMaterial = lama; poca.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Trilha dos Juncos: tall reeds on both sides of the path (the ambush).
            var juncosCentro = Centro("Trilha dos Juncos");
            var juncos = kit ? KitDeNatureza.Grupo(new[] { "Grass_Common_Tall", "Grass_Wispy_Tall" }) : VegetacaoInstaller.Load("Gramas");
            if (juncos.Length > 0)
                for (int i = 0; i < 50; i++)
                {
                    var p = juncosCentro + Rand(random, 9);
                    if (NascenteDoRio.AEstrada(p) < 2.4f || !Livre(p, 2.4f, 1)) continue;
                    Por(holder, Um(random, juncos), p, 1.6f + (float)random.NextDouble() * .6f, (float)random.NextDouble() * 360, false);
                }

            // Poço da Nascente: cargo of a drowned ship scattered around, an old ruin behind, Breu on the shore.
            Por(holder, Load("Cidade/RuinaGigante/RuinaGigante.prefab"), new Vector2(NascenteDoRio.Chefe.x, NascenteDoRio.Chefe.z - 11), 6.5f, 180, true);
            foreach (var (o, model, h) in new[] { (new Vector2(-8, -4), barril, .9f), (new Vector2(9, -6), caixa, .8f), (new Vector2(-10, -9), caixa, .8f), (new Vector2(7, -10), barril, .9f), (new Vector2(-4, -10), barril, .9f) })
                Por(holder, model, new Vector2(NascenteDoRio.Chefe.x, NascenteDoRio.Chefe.z) + o + Rand(random, .6f), h, (float)random.NextDouble() * 360, true);

            // Acampamento da Liga: the Liga's tents, taken by the Breu (a leader group lives here). The fire is out.
            var liga = Centro("Acampamento da Liga");
            Por(holder, tenda, liga + new Vector2(-5, 4), 3.2f, 160, true);
            Por(holder, tenda, liga + new Vector2(5, 5), 3, 210, true);
            Por(holder, caixotes, liga + new Vector2(6, -4), 1.3f, 70, true);
            Por(holder, barril, liga + new Vector2(-6, -3), .9f, 10, true);
            Por(holder, bandeira, liga + new Vector2(0, 8), 2.2f, 190, true);
            Fogueira(holder, liga, false);
            Secas(liga, 3, 14);

            // Mirante da Queda: a bench looking at the fall, and a sign. Safe.
            var mirante = Centro("Mirante da Queda");
            Por(holder, banco, mirante + new Vector2(-2, -1), .9f, 200, true);
            Placa(holder, mirante + new Vector2(2, 2), 0, "MIRANTE DA QUEDA\nGruta da Cachoeira lá embaixo");

            // Ilha do Vau: a small tree and some stones on the island.
            if (kit) Arvore(holder, KitDeNatureza.Modelo("Pine_5"), NascenteDoRio.Ilha + new Vector2(1.5f, 1), 4.5f, random);

            // Vau das Pedras: a sign by the broken crossing.
            Placa(holder, Centro("Vau das Pedras") + new Vector2(4, 3), 0, "TRAVESSIA CAÍDA\nPedras levadas pela água");

            // A Carroça Tombada (Téo's side mission): his cart on its side by the Pedras Partidas.
            var carroca = Por(holder, Load("Cidade/Carroca/Carroca.prefab"), new Vector2(NascenteDoRio.Carroca.x, NascenteDoRio.Carroca.z), 2.2f, 35, true);
            if (carroca != null) { carroca.name = "CarrocaTombada"; carroca.transform.RotateAround(carroca.transform.position, carroca.transform.forward, 72); carroca.transform.position += Vector3.up * .6f; }

            // People of the Nascente: Zeca (hunter, a hide of crates and bushes near the nest) and Olavo (hermit, a tent
            // with a sign that keeps spies away). Their talks are in LugarDaNascente.
            Pessoa(holder, "Zeca", "Cidade/NPCMercador/NPCMercador.prefab", NascenteDoRio.Zeca, new Color(.72f, .86f, .58f), 160);
            var zeca = new Vector2(NascenteDoRio.Zeca.x, NascenteDoRio.Zeca.z);
            Por(holder, caixotes, zeca + new Vector2(-2.2f, 1.5f), 1.1f, 20, true);
            for (int i = 0; i < 4; i++) { float a = (60 + i * 40) * Mathf.Deg2Rad; Por(holder, arbusto, zeca + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 3.2f, 1.2f, i * 70, true); }
            Pessoa(holder, "Olavo", "Cidade/NPCTeo/NPCTeo.prefab", NascenteDoRio.Olavo, new Color(.72f, .7f, .78f), 250);
            var olavo = new Vector2(NascenteDoRio.Olavo.x, NascenteDoRio.Olavo.z);
            Por(holder, tenda, olavo + new Vector2(4, 1), 3, 250, true);
            Por(holder, barril, olavo + new Vector2(2.5f, -2.5f), .9f, 0, true);
            Placa(holder, olavo + new Vector2(-3.5f, -2), 0, "NÃO ENTRE\nESPIÕES DA LIGA");

            // Recanto Escondido: bushes close it on three sides; the way in is from the north.
            var recanto = new Vector2(NascenteDoRio.Segredo.x, NascenteDoRio.Segredo.z);
            for (int i = 0; i < 11; i++)
            {
                float a = (200 + i * 15) * Mathf.Deg2Rad; // from west-southwest round to east: open to the north
                var p = recanto + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (3.6f + (float)random.NextDouble() * .8f);
                Por(holder, arbusto, p, 1.4f + (float)random.NextDouble() * .5f, (float)random.NextDouble() * 360, true);
            }

            // Breu zones (sealed): a cluster of dark crystals in the middle and dead trees around.
            foreach (var zona in NascenteDoRio.Cantos.Where(c => c.tipo == NascenteDoRio.Tipo.Breu))
            {
                var z = new GameObject("ZonaDoBreu_" + zona.nome).transform; z.SetParent(holder, false);
                for (int i = 0; i < 7; i++)
                {
                    var shard = GameObject.CreatePrimitive(PrimitiveType.Cube); shard.name = "Cristal"; shard.transform.SetParent(z, false);
                    Object.DestroyImmediate(shard.GetComponent<Collider>());
                    float h = i == 0 ? 4f : 1.4f + (float)random.NextDouble() * 1.6f;
                    var at = zona.centro + (i == 0 ? Vector2.zero : Rand(random, 4));
                    shard.transform.position = new Vector3(at.x, Chao(at) + h * .4f, at.y);
                    shard.transform.rotation = Quaternion.Euler((float)random.NextDouble() * 24 - 12, (float)random.NextDouble() * 360, 45 + (float)random.NextDouble() * 20 - 10);
                    shard.transform.localScale = new Vector3(.6f, h, .6f) * (i == 0 ? 1.3f : 1);
                    shard.GetComponent<Renderer>().sharedMaterial = breu;
                }
                Secas(zona.centro, 5, zona.raio + 6);
            }
        }

        // A person out in the world: a town model with its own tint (a copy of its material), standing and breathing.
        static void Pessoa(Transform parent, string nome, string modelo, Vector3 onde, Color tinta, float giro)
        {
            var go = Por(parent, Load(modelo), new Vector2(onde.x, onde.z), 1.75f, giro, false);
            if (go == null) return;
            go.name = "NPC_" + nome;
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string path = Data + "Nascente_NPC_" + nome + "_" + i + ".mat";
                    var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (m == null) { m = new Material(mats[i]); AssetDatabase.CreateAsset(m, path); } else m.CopyPropertiesFromMaterial(mats[i]);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tinta); else m.color = tinta;
                    EditorUtility.SetDirty(m); mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
            go.AddComponent<NpcIdle>().Configure(NpcIdle.Style.Calmo);
        }

        // ---------- Creatures (bands, leader groups and the boss) ----------
        static EnemyDefinition Inimigo(string path) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/ForjaDasMares/Data/" + path + ".asset");
        // A leader: a copy of a common creature, much tougher (a mini-boss), saved once in Data/Inimigos.
        static EnemyDefinition Lider(EnemyDefinition baseDef, string id, string nome, int vezes, Color cor)
        {
            if (baseDef == null) return null;
            string path = "Assets/ForjaDasMares/Data/Inimigos/" + id + ".asset";
            var def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (def == null) { def = Object.Instantiate(baseDef); AssetDatabase.CreateAsset(def, path); }
            else EditorUtility.CopySerialized(baseDef, def);
            def.name = id; def.enemyId = id; def.displayName = nome; def.maximumHealth = baseDef.maximumHealth * vezes;
            def.miniboss = true; def.poolCapacity = 1; def.color = cor; def.knockbackResistance = Mathf.Max(def.knockbackResistance, .7f);
            def.armor = Mathf.Max(def.armor, .2f);
            EditorUtility.SetDirty(def);
            return def;
        }
        static Vector3 P(float x, float z) => new Vector3(x, Chao(new Vector2(x, z)) + .05f, z);
        static Vector3 P(Vector2 v) => P(v.x, v.y);
        static RegionCampDefinition Bando(string label, Vector2 c, float respawn, params EnemyDefinition[] quem)
        {
            var spawns = new Vector3[quem.Length];
            for (int i = 0; i < quem.Length; i++) { float a = i * Mathf.PI * 2 / quem.Length; spawns[i] = P(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i == 0 ? 0 : 3.5f)); }
            return new RegionCampDefinition { label = label, center = P(c), respawnSeconds = respawn, spawns = spawns, enemies = quem };
        }

        static void Regiao(RegionalWorld world)
        {
            var region = AssetDatabase.LoadAssetAtPath<RegionDefinition>(Data + "nascente.asset");
            if (world == null || region == null) { Debug.LogError("Nascente: não achei o RegionalWorld ou a região (nascente.asset)."); return; }
            var raspador = Inimigo("Enemies/raspador"); var fagulha = Inimigo("Enemies/fagulha"); var guarda = Inimigo("Enemies/guarda-mare");
            var vigia = Inimigo("Enemies/vigia-sombrio"); var capitao = Inimigo("Inimigos/CapitaoAfogado");
            // More of each kind in the pool: the place is twice as big (creatures far away go back to the pool, RegionalWorld).
            foreach (var d in new[] { raspador, fagulha, guarda, vigia }) if (d != null && d.poolCapacity < 8) { d.poolCapacity = 8; EditorUtility.SetDirty(d); }
            var javaliRei = Lider(guarda, "javali-rei", "Javali-Rei", 5, new Color(.55f, .32f, .2f));
            var sargento = Lider(vigia, "sargento-tomado", "Sargento Tomado", 5, new Color(.42f, .25f, .55f));
            region.displayName = "Nascente do Rio";
            region.refuge = NascenteDoRio.Chegada; region.route = new[] { region.refuge };
            region.activeEnemyLimit = 20;
            var camps = new List<RegionCampDefinition>
            {
                // 9 bands of 3 to 5, spread over the place.
                Bando("Bando do Bosque", new Vector2(-62, 28), 120, raspador, raspador, fagulha),
                Bando("Bando do Norte", new Vector2(-48, 96), 120, raspador, guarda, raspador, fagulha),
                Bando("Bando da Serra", new Vector2(60, 72), 120, vigia, raspador, raspador),
                Bando("Pedras Partidas", new Vector2(88, 34), 120, raspador, raspador, raspador, vigia),
                Bando("Bando do Oeste", new Vector2(-108, 2), 120, fagulha, fagulha, guarda),
                Bando("Bando dos Juncos", new Vector2(-64, -92), 120, raspador, fagulha, raspador, vigia),
                Bando("Bando do Leste", new Vector2(72, -18), 120, guarda, raspador, raspador, fagulha, vigia),
                Bando("Bando da Margem", new Vector2(-24, 62), 120, raspador, fagulha, raspador),
                Bando("Bando da Toca", new Vector2(-96, -26), 120, fagulha, guarda, raspador, raspador),
                Bando("Bando do Charco", new Vector2(-96, -58), 150, guarda, fagulha, fagulha, raspador),
                Bando("Bando do Riacho", new Vector2(38, -54), 120, raspador, vigia, raspador),
                // The two fixed groups with a leader.
                Bando("Ninho do Javali-Rei", new Vector2(-74, 80), 240, javaliRei, guarda, raspador, raspador),
                Bando("Acampamento da Liga", new Vector2(-30, -112), 240, sargento, guarda, guarda, vigia, fagulha),
                // The boss of the spring and his guards.
                new RegionCampDefinition { label = "Poço da Nascente", center = NascenteDoRio.Chefe, respawnSeconds = 300,
                    spawns = new[] { P(NascenteDoRio.Chefe.x, NascenteDoRio.Chefe.z), P(NascenteDoRio.Chefe.x - 6, NascenteDoRio.Chefe.z + 2), P(NascenteDoRio.Chefe.x + 6, NascenteDoRio.Chefe.z + 2) },
                    enemies = new[] { capitao, vigia, vigia } },
            };
            camps.RemoveAll(c => c.enemies.Any(e => e == null));
            region.camps = camps.ToArray();
            region.bounds = new Bounds(new Vector3(0, 0, 0), new Vector3(270, 60, 310));
            EditorUtility.SetDirty(region);
            // The creatures the place can show at once (the pool makes them when the scene opens).
            var pool = world.Enemies;
            if (pool != null)
            {
                var so = new SerializedObject(pool); var list = so.FindProperty("definitions");
                var all = new[] { raspador, fagulha, guarda, vigia, capitao, javaliRei, sargento }.Where(e => e != null).ToArray();
                list.arraySize = all.Length;
                for (int i = 0; i < all.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var hero = world.Hero; if (hero != null) hero.transform.position = region.refuge;
            EditorUtility.SetDirty(world);
        }

        static void Luz()
        {
            var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(x => x.type == LightType.Directional);
            if (sun != null) { sun.intensity = 1.2f; sun.color = new Color(1f, .91f, .78f); sun.transform.rotation = Quaternion.Euler(48, -35, 0); }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 55; RenderSettings.fogEndDistance = 165;
            RenderSettings.fogColor = new Color(.42f, .55f, .56f); RenderSettings.ambientLight = new Color(.42f, .47f, .48f);
        }

        static bool Navegacao()
        {
            var go = new GameObject("AreaNavigation");
            var nav = go.AddComponent<NavMeshSurface>();
            nav.layerMask = (1 << 4) | (1 << 8) | (1 << 9); nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders; nav.collectObjects = CollectObjects.All;
            nav.BuildNavMesh();
            string navPath = Data + "nascente_Navegacao.asset";
            var prior = AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath);
            if (prior == null) AssetDatabase.CreateAsset(nav.navMeshData, navPath); else { EditorUtility.CopySerialized(nav.navMeshData, prior); nav.navMeshData = prior; }
            EditorUtility.SetDirty(nav);
            // Every exit, corner and camp can be reached from the arrival.
            bool ok = true;
            if (!NavMesh.SamplePosition(NascenteDoRio.Chegada, out var start, 4, NavMesh.AllAreas)) { Debug.LogWarning("NASCENTE: a chegada não tem chão andável."); return false; }
            var alvos = new List<(string, Vector3)>();
            foreach (var saida in AreasDoMundo.PorId("nascente").saidas) alvos.Add(("saida " + saida.para, AreasDoMundo.Ponto(saida)));
            alvos.AddRange(new List<(string, Vector3)> {
                ("chefe", NascenteDoRio.Chefe), ("segredo", NascenteDoRio.Segredo + new Vector3(0, 0, 1.5f)), ("emboscada", NascenteDoRio.Emboscada) });
            foreach (var c in NascenteDoRio.Cantos) if (c.tipo != NascenteDoRio.Tipo.Breu && c.tipo != NascenteDoRio.Tipo.Chefe) alvos.Add((c.nome, new Vector3(c.centro.x, 0, c.centro.y)));
            foreach (var (nome, alvo) in alvos)
            {
                var a = new Vector3(alvo.x, Chao(new Vector2(alvo.x, alvo.z)), alvo.z);
                var path = new NavMeshPath();
                if (!NavMesh.SamplePosition(a, out var end, 5, NavMesh.AllAreas) || !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                { Debug.LogWarning("NASCENTE: sem caminho até " + nome + " " + alvo); ok = false; }
            }
            return ok;
        }
    }
}
