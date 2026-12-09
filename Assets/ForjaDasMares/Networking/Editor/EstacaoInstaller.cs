using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

namespace ForjaDasMares.Networking.Editor
{
    // Builds the whole Estação Antiga in its scene (Scenes/Areas/Area_EstacaoAntiga), from the plan in EstacaoAntiga
    // (05/12/2026, Act 1 main mission 9): the ground in the shape of the world map (rocky hills north, forest east,
    // red canyon west and south), the railway from the Trilhos to the Mina with the branch to the locomotive graveyard,
    // the Liga platform, the yard of the dead Raiz-Mãe with the station building behind and the wall with the mural,
    // the bell tower without a bell, the ticket office, the collapsed warehouse, the quarry, Kenney steam trains (CC0),
    // the Quaternius nature kit, the creatures (the Vigia da Estação as boss, the Foguista Tomado leading a band), people
    // (Duarte and his patrol; Nara, shown later by the game) and the navigation. Can be run again.
    public static class EstacaoInstaller
    {
        const string ScenePath = "Assets/ForjaDasMares/Scenes/Areas/Area_EstacaoAntiga.unity";
        const string Data = "Assets/ForjaDasMares/Data/World/Areas/";
        const string Art = "Assets/ForjaDasMares/Art/";
        const float Outer = 200, Ground = 16, Height = 56;
        static Terrain terrain;

        [MenuItem("Forja/Mundo/Montar a Estação Antiga")]
        public static void Montar()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            // After opening the scene: opening it unloads assets loaded before, which would leave the list empty.
            var inimigos = Inimigos();
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "AreaEnvironment" || go.name == "AreaNavigation" || go.name == "EstacaoMontada") Object.DestroyImmediate(go);
            var root = new GameObject("EstacaoMontada").transform;
            var random = new System.Random(20261205);
            if (!KitDeNatureza.Garantir()) Debug.LogWarning("ESTACAO: sem o kit de natureza; uso a vegetação antiga.");

            Terreno(root);
            Limites(root);
            Ferrovia(root);
            Vegetacao(root, random);
            Pedras(root, random);
            Cantos(root, random);
            var world = Object.FindFirstObjectByType<RegionalWorld>();
            Regiao(world, inimigos);
            Luz();
            bool ok = Navegacao();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("ESTACAO_MONTADA caminhos_ok=" + ok);
            EditorUtility.DisplayDialog("Forja · Estação Antiga", ok ? "A Estação Antiga está montada. Dê Play e vá pela saída noroeste dos Trilhos."
                : "A Estação foi montada, mas algum caminho ficou bloqueado. Veja o aviso amarelo no Console e me mande.", "OK");
        }

        // ---------- Ground ----------
        static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        static float Ruido(Vector2 p, float scale, float seed) => Mathf.PerlinNoise((p.x + seed) * scale, (p.y + seed * 1.7f) * scale);

        static float Colinas(Vector2 p) => Ruido(p, .045f, 431) * 2.8f + Ruido(p, .12f, 77) * .6f;

        static float Altura(Vector2 p)
        {
            float road = EstacaoAntiga.AEstrada(p), linha = EstacaoAntiga.ALinha(p);
            // Gentle hills; each corner flat at the height of its own middle.
            float y = Colinas(p);
            foreach (var c in EstacaoAntiga.Cantos)
                y = Mathf.Lerp(Colinas(c.centro), y, S(c.raio * .55f, c.raio * 1.8f, Vector2.Distance(p, c.centro)));
            y *= S(4, 13, road);
            y += (1 - S(1.6f, 3.4f, linha)) * .25f;
            // The edge, by its kind: rocky hills (north), forest (east), low ruined walls (southeast, where the line goes
            // out), the red canyon (south and west). Near the exits the slopes keep away from the roads and the line.
            float dentro = EstacaoAntiga.AoContorno(p, out int trecho); var borda = EstacaoAntiga.BordaDe(trecho);
            float corredor = S(5f, 16f, road);
            float alto = borda == EstacaoAntiga.Borda.Penhasco ? 22 : borda == EstacaoAntiga.Borda.Serra ? 14 : borda == EstacaoAntiga.Borda.Mata ? 6 : 4;
            float largura = borda == EstacaoAntiga.Borda.Penhasco ? 8 : borda == EstacaoAntiga.Borda.Serra ? 12 : 16;
            float subida = Mathf.Pow(1 - Mathf.Clamp(dentro, 0, largura) / largura, borda == EstacaoAntiga.Borda.Penhasco ? 2.4f : 1.4f);
            y += subida * alto * (1 + (Ruido(p, .08f, 57) - .5f) * .5f) * corredor;
            if (dentro < 0) y += (Mathf.Clamp01(-dentro / 20) * alto * .5f + Ruido(p, .07f, 91) * 5 * Mathf.Clamp01(-dentro / 8)) * corredor;
            // The yard of the Raiz and the platform: flat.
            float patio = Vector2.Distance(p, new Vector2(-10, 32));
            y = Mathf.Lerp(Colinas(new Vector2(-10, 32)) * S(4, 13, 0), y, S(14, 22, patio));
            return y;
        }

        static (float breu, float rock, float dirt) Pintura(Vector2 p)
        {
            float linha = EstacaoAntiga.ALinha(p);
            float estrada = 1;
            foreach (var e in EstacaoAntiga.Estradas) estrada = Mathf.Min(estrada, S(1.6f, 3.2f, NascenteDoRio.Distancia(p, e)));
            float road = 1 - estrada;
            float lastro = 1 - S(1.8f, 2.8f, linha);
            float dentro = EstacaoAntiga.AoContorno(p, out int trecho); var borda = EstacaoAntiga.BordaDe(trecho);
            float beira = borda == EstacaoAntiga.Borda.Mata ? 0 : Mathf.Clamp01(1 - dentro / (borda == EstacaoAntiga.Borda.Penhasco ? 9 : 8));
            // Paving: the yard of the Raiz (worn stone with grass in the cracks) and the platform side.
            float patio = 1 - S(12, 16, Vector2.Distance(p, new Vector2(-10, 32)));
            patio *= S(.3f, .45f, Ruido(p, .5f, 3));
            float rock = Mathf.Max(Mathf.Max(beira, lastro), patio);
            float patches = S(.6f, .72f, Ruido(p, .1f, 613)) * .7f;
            float dirt = Mathf.Max(road, patches);
            float breu = 0;
            foreach (var c in EstacaoAntiga.Cantos)
            {
                if (c.tipo != NascenteDoRio.Tipo.Perigo && c.tipo != NascenteDoRio.Tipo.Chefe) continue;
                float d = Vector2.Distance(p, c.centro), near = 1 - S(c.raio * .3f, c.raio * .95f, d);
                breu = Mathf.Max(breu, near * S(.62f, .72f, Ruido(p, .2f, 31)) * .8f);
                dirt = Mathf.Max(dirt, near * .6f);
            }
            // The canyon side is red earth.
            if (borda == EstacaoAntiga.Borda.Penhasco) dirt = Mathf.Max(dirt, 1 - S(10, 30, dentro));
            return (Mathf.Clamp01(breu * (1 - lastro)), Mathf.Clamp01(rock), dirt);
        }

        static Texture2D Textura(string name, System.Func<float, float, Color> pixel)
        {
            string path = Data + "Estacao_" + name + ".png";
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
            string path = Data + "Estacao_" + name + ".terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null) { layer = new TerrainLayer(); AssetDatabase.CreateAsset(layer, path); }
            layer.diffuseTexture = tex; layer.tileSize = new Vector2(tile, tile); layer.smoothness = smooth; layer.metallic = 0;
            EditorUtility.SetDirty(layer); return layer;
        }

        static TerrainLayer[] Camadas()
        {
            // Dry grass, reddish earth, grey gravel (the line) and Breu.
            var grama = Textura("Grama", (u, v) =>
            {
                float n = Fbm(u, v, 5), fine = Rep(u, v, 48, 13);
                var c = Color.Lerp(new Color(.36f, .42f, .18f), new Color(.55f, .56f, .27f), n);
                if (fine > .8f) c = Color.Lerp(c, new Color(.66f, .62f, .34f), .5f);
                return c;
            });
            var terra = Textura("Terra", (u, v) =>
            {
                float n = Fbm(u, v, 3), fine = Rep(u, v, 64, 9);
                var c = Color.Lerp(new Color(.42f, .27f, .17f), new Color(.6f, .42f, .27f), n);
                if (fine > .86f) c = Color.Lerp(c, new Color(.7f, .6f, .48f), .6f);
                return c;
            });
            var cascalho = Textura("Cascalho", (u, v) =>
            {
                float n = Fbm(u, v, 19), stones = Rep(u, v, 40, 29);
                var c = Color.Lerp(new Color(.36f, .35f, .34f), new Color(.55f, .53f, .5f), n);
                if (stones > .7f) c = Color.Lerp(c, new Color(.68f, .66f, .62f), (stones - .7f) * 2.5f);
                if (stones < .18f) c *= .7f;
                return c;
            });
            var breu = Textura("Breu", (u, v) =>
            {
                float n = Fbm(u, v, 41), vein = Mathf.Abs(Rep(u, v, 5, 47) - .5f);
                var c = Color.Lerp(new Color(.07f, .03f, .1f), new Color(.16f, .07f, .21f), n);
                if (vein < .03f) c = Color.Lerp(c, new Color(.55f, .2f, .75f), 1 - vein / .03f);
                return c;
            });
            return new[] { Camada("Grama", grama, 7, 0), Camada("Terra", terra, 5, .05f), Camada("Cascalho", cascalho, 3, .1f), Camada("Breu", breu, 4, .6f) };
        }

        static void Terreno(Transform parent)
        {
            string path = Data + "estacao1_Terreno.asset";
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(path);
            if (data == null) { data = new TerrainData(); AssetDatabase.CreateAsset(data, path); }
            const int res = 257; // must be 2^n + 1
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
            // The old sketch ground (if any) is removed with AreaEnvironment above; this one replaces it.
            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Terreno"; go.transform.SetParent(parent); go.transform.position = new Vector3(-Outer, -Ground, -Outer); go.layer = 8;
            terrain = go.GetComponent<Terrain>(); terrain.heightmapPixelError = 6; terrain.drawInstanced = true;
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/ForjaDasMares/Data/World/Terrain.mat");
            if (mat != null) terrain.materialTemplate = mat;
        }

        static float Chao(Vector2 p) => terrain.SampleHeight(new Vector3(p.x, 0, p.y)) + terrain.transform.position.y;

        // Invisible walls 3 m outside the outline (the exit arrows sit inside). They go from below the ground to well above
        // it, and the auto-walk keeps a step away.
        const int Agua4 = 4;
        static void Limites(Transform parent)
        {
            var holder = new GameObject("Limites").transform; holder.SetParent(parent, false);
            var c = EstacaoAntiga.Contorno; int n = c.Length;
            Vector2 Fora(Vector2 v) => v + v.normalized * 3;
            for (int i = 0; i < n; i++) Parede(holder, "Limite", Fora(c[i]), Fora(c[(i + 1) % n]), 30, 1.2f);
        }
        static GameObject Parede(Transform parent, string name, Vector2 a, Vector2 b, float altura, float espessura)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.layer = 9;
            var mid = (a + b) * .5f; var d = b - a;
            float baixo = Mathf.Min(Chao(a), Mathf.Min(Chao(b), Chao(mid))) - 2, alto = Mathf.Max(Chao(a), Mathf.Max(Chao(b), Chao(mid))) + altura;
            go.transform.SetPositionAndRotation(new Vector3(mid.x, (baixo + alto) * .5f, mid.y), Quaternion.LookRotation(new Vector3(d.x, 0, d.y)));
            go.AddComponent<BoxCollider>().size = new Vector3(espessura, alto - baixo, d.magnitude + .6f);
            var vol = go.AddComponent<NavMeshModifierVolume>(); vol.size = new Vector3(espessura + 1.6f, alto - baixo, d.magnitude + .6f); vol.center = Vector3.zero; vol.area = 1;
            return go;
        }

        // ---------- Materials and meshes ----------
        static Material Mat(string name, Color color, float smooth)
        {
            string path = Data + "Estacao_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.color = color; m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m); return m;
        }
        static Material Madeira => AssetDatabase.LoadAssetAtPath<Material>("Assets/ForjaDasMares/Data/World/Wood.mat") ?? Mat("Madeira", new Color(.42f, .3f, .2f), .1f);
        static Material Ferrugem => Mat("Ferrugem", new Color(.45f, .27f, .17f), .3f);
        static Material Ferro => Mat("Ferro", new Color(.25f, .24f, .24f), .45f);
        static Material Vagao => Mat("Vagao", new Color(.38f, .2f, .14f), .2f);
        static Material Breu => Mat("Breu", new Color(.16f, .05f, .26f), .95f);

        static Mesh Salvar(Mesh mesh)
        {
            string path = Data + "Estacao_" + mesh.name + ".asset";
            var prior = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (prior == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, prior); return prior;
        }

        static List<Vector2> Suave(Vector2[] pts)
        {
            var list = new List<Vector2>();
            for (int i = 0; i < pts.Length - 1; i++)
            {
                Vector2 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(pts.Length - 1, i + 2)];
                int steps = Mathf.CeilToInt(Vector2.Distance(p1, p2) / .9f);
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps, t2 = t * t, t3 = t2 * t;
                    list.Add(.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3));
                }
            }
            list.Add(pts[pts.Length - 1]);
            return list;
        }

        // One mesh made of many boxes (sleepers or rails), so the whole line is a handful of objects.
        static GameObject Caixas(Transform parent, string name, List<Matrix4x4> boxes, Material mat)
        {
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var combine = boxes.Select(m => new CombineInstance { mesh = cube, transform = m }).ToArray();
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(combine, true, true);
            mesh.RecalculateBounds();
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = Salvar(mesh);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        // ---------- The railway ----------
        static void Ferrovia(Transform parent)
        {
            var holder = new GameObject("Ferrovia").transform; holder.SetParent(parent, false);
            var dormentes = new List<Matrix4x4>(); var trilhos = new List<Matrix4x4>();
            var random = new System.Random(7);
            for (int l = 0; l < EstacaoAntiga.Trilhos.Length; l++)
            {
                var line = Suave(EstacaoAntiga.Trilhos[l]);
                for (int i = 0; i < line.Count; i++)
                {
                    var p = line[i];
                    if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) > Outer - 2 || EstacaoAntiga.AoContorno(p) < -60) continue;
                    var dir = (line[Mathf.Min(line.Count - 1, i + 1)] - line[Mathf.Max(0, i - 1)]).normalized;
                    var rot = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y));
                    float y = Chao(p);
                    // Some sleepers are missing or crooked: the line is old.
                    if (random.NextDouble() > .08f)
                    {
                        var twist = Quaternion.Euler(0, (float)(random.NextDouble() * 10 - 5), 0);
                        dormentes.Add(Matrix4x4.TRS(new Vector3(p.x, y + .06f, p.y), rot * twist, new Vector3(2.3f, .12f, .32f)));
                    }
                    if (i == 0) continue;
                    var prev = line[i - 1]; float py = Chao(prev);
                    // A few rails are broken in the shunting yard branch.
                    if (l == 1 && random.NextDouble() < .12f) continue;
                    foreach (float side in new[] { -.72f, .72f })
                    {
                        var right = new Vector3(dir.y, 0, -dir.x) * side;
                        var a = new Vector3(prev.x, py + .19f, prev.y) + right; var b = new Vector3(p.x, y + .19f, p.y) + right;
                        var mid = (a + b) * .5f; var along = b - a;
                        if (along.sqrMagnitude < .0001f) continue;
                        trilhos.Add(Matrix4x4.TRS(mid, Quaternion.LookRotation(along), new Vector3(.09f, .12f, along.magnitude + .04f)));
                    }
                }
            }
            Caixas(holder, "Dormentes", dormentes, Madeira);
            Caixas(holder, "Trilhos", trilhos, Ferrugem);
        }

        // ---------- Things on the ground ----------
        static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(Art + path);
        static GameObject Pedrinha => Load("ExpeditionSet/rock.fbx");

        static Bounds Caixa(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.one);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static GameObject Por(Transform parent, GameObject prefab, Vector2 at, float altura, float giro, bool bloqueia, float afundar = 0)
        {
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0, giro, 0)); go.transform.localScale = Vector3.one;
            var b = Caixa(go);
            if (altura > 0 && b.size.y > .001f) { go.transform.localScale = Vector3.one * (altura / b.size.y); b = Caixa(go); }
            go.transform.position += new Vector3(at.x - b.center.x, Chao(at) - b.min.y - afundar, at.y - b.center.z);
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
            if (bloqueia) Bloquear(go);
            return go;
        }

        static void Bloquear(GameObject go)
        {
            var b = Caixa(go);
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            var box = go.AddComponent<BoxCollider>();
            var s = go.transform.lossyScale;
            box.center = go.transform.InverseTransformPoint(b.center);
            box.size = new Vector3(b.size.x * .8f / s.x, b.size.y / s.y, b.size.z * .8f / s.z);
            go.layer = 9;
        }

        // A box made of a primitive, placed relative to a parent (local), with a material. No collider.
        static GameObject Peca(Transform parent, PrimitiveType type, Vector3 local, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type); go.name = type.ToString(); go.transform.SetParent(parent, false);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.localPosition = local; go.transform.localRotation = Quaternion.Euler(euler); go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat; go.isStatic = true;
            return go;
        }

        // An old wagon: body, roof planks and four wheels. Tilted = lying on its side.
        static GameObject VagaoVelho(Transform parent, Vector2 at, float giro, float tombo)
        {
            var go = new GameObject("Vagao"); go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(at.x, Chao(at) - (tombo > 45 ? .2f : 0), at.y);
            go.transform.rotation = Quaternion.Euler(0, giro, tombo);
            Peca(go.transform, PrimitiveType.Cube, new Vector3(0, 1.25f, 0), new Vector3(2.2f, 1.7f, 5.2f), Vector3.zero, Vagao);
            Peca(go.transform, PrimitiveType.Cube, new Vector3(0, 2.15f, 0), new Vector3(2.4f, .12f, 5.4f), Vector3.zero, Madeira);
            foreach (var z in new[] { -1.7f, 1.7f }) foreach (var x in new[] { -.95f, .95f })
                Peca(go.transform, PrimitiveType.Cylinder, new Vector3(x, .42f, z), new Vector3(.8f, .06f, .8f), new Vector3(0, 0, 90), Ferro);
            Bloquear(go);
            return go;
        }

        // The dead locomotive in the shunting yard.
        static void Locomotiva(Transform parent, Vector2 at, float giro)
        {
            var go = new GameObject("Locomotiva"); go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(at.x, Chao(at), at.y); go.transform.rotation = Quaternion.Euler(0, giro, 0);
            Peca(go.transform, PrimitiveType.Cylinder, new Vector3(0, 1.7f, .6f), new Vector3(1.8f, 2.6f, 1.8f), new Vector3(90, 0, 0), Ferro);
            Peca(go.transform, PrimitiveType.Cube, new Vector3(0, 1.9f, -2.6f), new Vector3(2.3f, 2.6f, 2.2f), Vector3.zero, Ferrugem);
            Peca(go.transform, PrimitiveType.Cube, new Vector3(0, 3.3f, -2.6f), new Vector3(2.6f, .15f, 2.6f), Vector3.zero, Ferro);
            Peca(go.transform, PrimitiveType.Cylinder, new Vector3(0, 3.4f, 2.4f), new Vector3(.55f, .8f, .55f), Vector3.zero, Ferro);
            Peca(go.transform, PrimitiveType.Cube, new Vector3(0, .5f, 0), new Vector3(2f, .5f, 7.2f), Vector3.zero, Ferro);
            foreach (var z in new[] { -2.4f, -.6f, 1.2f, 2.8f }) foreach (var x in new[] { -1.05f, 1.05f })
                Peca(go.transform, PrimitiveType.Cylinder, new Vector3(x, .65f, z), new Vector3(1.2f, .07f, 1.2f), new Vector3(0, 0, 90), Ferrugem);
            Bloquear(go);
        }

        // The water tower beside the keeper's house.
        static void CaixaDagua(Transform parent, Vector2 at)
        {
            var go = new GameObject("CaixaDagua"); go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(at.x, Chao(at), at.y);
            foreach (var x in new[] { -1.1f, 1.1f }) foreach (var z in new[] { -1.1f, 1.1f })
                Peca(go.transform, PrimitiveType.Cube, new Vector3(x, 2, z), new Vector3(.22f, 4, .22f), Vector3.zero, Madeira);
            Peca(go.transform, PrimitiveType.Cylinder, new Vector3(0, 5, 0), new Vector3(3, 1.1f, 3), Vector3.zero, Madeira);
            Peca(go.transform, PrimitiveType.Cylinder, new Vector3(0, 6.2f, 0), new Vector3(3.2f, .1f, 3.2f), Vector3.zero, Ferrugem);
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 2, 0); box.size = new Vector3(2.6f, 4, 2.6f); go.layer = 9;
        }

        // The keeper's house: low walls, an open door to the south, a fallen roof.
        static void Casa(Transform parent, Vector2 at)
        {
            var go = new GameObject("CasaDoGuardaLinha"); go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(at.x, Chao(at), at.y);
            var pedra = Mat("PedraDaCasa", new Color(.55f, .5f, .45f), .1f);
            foreach (var (pos, size) in new[] {
                (new Vector3(0, 1.2f, 2.6f), new Vector3(6, 2.4f, .4f)), (new Vector3(-2.8f, 1.2f, 0), new Vector3(.4f, 2.4f, 5.6f)), (new Vector3(2.8f, .9f, 0), new Vector3(.4f, 1.8f, 5.6f)),
                (new Vector3(-1.9f, 1.2f, -2.6f), new Vector3(2.2f, 2.4f, .4f)), (new Vector3(1.9f, .7f, -2.6f), new Vector3(2.2f, 1.4f, .4f)) })
            {
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Parede"; wall.transform.SetParent(go.transform, false);
                wall.transform.localPosition = pos; wall.transform.localScale = size; wall.layer = 9; wall.isStatic = true;
                wall.GetComponent<Renderer>().sharedMaterial = pedra;
            }
            Peca(go.transform, PrimitiveType.Cube, new Vector3(-.6f, 1.4f, .4f), new Vector3(4.4f, .15f, 4f), new Vector3(0, 0, 24), Madeira);
        }

        static void Placa(Transform parent, Vector2 at, float giro, string texto)
        {
            var post = GameObject.CreatePrimitive(PrimitiveType.Cube); post.name = "Placa"; post.transform.SetParent(parent, false);
            post.transform.position = new Vector3(at.x, Chao(at) + .9f, at.y); post.transform.localScale = new Vector3(.18f, 1.8f, .18f); post.layer = 9;
            post.GetComponent<Renderer>().sharedMaterial = Madeira;
            var board = GameObject.CreatePrimitive(PrimitiveType.Cube); board.name = "Tabua"; board.transform.SetParent(parent, false);
            board.transform.position = post.transform.position + Vector3.up * .65f; board.transform.rotation = Quaternion.Euler(0, giro, 0);
            board.transform.localScale = new Vector3(1.9f, .55f, .08f); Object.DestroyImmediate(board.GetComponent<Collider>());
            board.GetComponent<Renderer>().sharedMaterial = Madeira;
            var label = new GameObject("Texto").AddComponent<TextMesh>(); label.transform.SetParent(parent, false);
            label.transform.position = board.transform.position + Quaternion.Euler(0, giro, 0) * new Vector3(0, 0, -.06f);
            label.transform.rotation = Quaternion.Euler(0, giro, 0);
            label.text = texto; label.fontSize = 40; label.characterSize = .042f; label.anchor = TextAnchor.MiddleCenter; label.alignment = TextAlignment.Center;
            label.color = new Color(1f, .93f, .76f);
        }

        static void Fogueira(Transform parent, Vector2 at)
        {
            var holder = new GameObject("Fogueira").transform; holder.SetParent(parent, false);
            holder.position = new Vector3(at.x, Chao(at), at.y);
            for (int i = 0; i < 4; i++)
                Peca(holder, PrimitiveType.Cylinder, new Vector3(0, .12f, 0), new Vector3(.13f, .45f, .13f), new Vector3(80, i * 45, 0), Madeira);
            var light = new GameObject("Brasa").AddComponent<Light>(); light.transform.SetParent(holder, false); light.transform.localPosition = Vector3.up * .5f;
            light.type = LightType.Point; light.color = new Color(1f, .62f, .3f); light.range = 7; light.intensity = 2.4f; light.shadows = LightShadows.None;
        }

        static Vector2 Rand(System.Random r, float range) => new Vector2((float)(r.NextDouble() * 2 - 1) * range, (float)(r.NextDouble() * 2 - 1) * range);

        static bool Livre(Vector2 p, float estrada, float borda = 1.5f)
        {
            if (EstacaoAntiga.AoContorno(p) < borda) return false;
            return EstacaoAntiga.AEstrada(p) >= estrada;
        }
        static T Um<T>(System.Random r, T[] lista) => lista[r.Next(lista.Length)];
        // A tree: a thin trunk blocks; the crown is a trigger only the camera sees (the tree hides when in front of the hero).
        static GameObject Arvore(Transform parent, GameObject prefab, Vector2 at, float altura, System.Random random)
        {
            var t = Por(parent, prefab, at, altura, (float)random.NextDouble() * 360, false);
            if (t == null) return null;
            foreach (var c in t.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            var cap = t.AddComponent<CapsuleCollider>(); var s = t.transform.lossyScale.y;
            cap.radius = .45f / s; cap.height = altura * .6f / s;
            cap.center = t.transform.InverseTransformPoint(new Vector3(at.x, Chao(at) + altura * .3f, at.y));
            t.layer = 9;
            var copa = new GameObject("Copa"); copa.layer = 1; copa.transform.SetParent(t.transform, false);
            copa.transform.position = new Vector3(at.x, Chao(at) + altura * .68f, at.y);
            var esfera = copa.AddComponent<SphereCollider>(); esfera.isTrigger = true; esfera.radius = altura * .36f / Mathf.Max(.001f, s);
            return t;
        }

        static void Vegetacao(Transform parent, System.Random random)
        {
            bool kit = KitDeNatureza.Pronto;
            var arvores = kit ? KitDeNatureza.Grupo(new[] { "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5", "Pine_3", "Pine_4", "Pine_5" }) : VegetacaoInstaller.Load("Arvores");
            var leves = kit ? KitDeNatureza.Grupo(new[] { "CommonTree_4", "CommonTree_5", "Pine_4", "Pine_5" }) : arvores;
            var secas = kit ? KitDeNatureza.Grupo(new[] { "DeadTree_1", "DeadTree_2", "DeadTree_3", "DeadTree_4", "DeadTree_5" }) : arvores;
            var miudas = kit ? KitDeNatureza.Grupo(KitDeNatureza.Miudas) : VegetacaoInstaller.Load("Gramas");
            var flores = kit ? KitDeNatureza.Grupo(KitDeNatureza.Flores) : VegetacaoInstaller.Load("Flores");
            var arbustos = kit ? KitDeNatureza.Grupo(KitDeNatureza.Arbustos) : VegetacaoInstaller.Load("Gramas");
            var holder = new GameObject("Vegetacao").transform; holder.SetParent(parent, false);
            var miudasHolder = new GameObject("Miudezas").transform; miudasHolder.SetParent(holder, false);
            int trees = 0, plants = 0;
            // Trees: thick on the forest side (east, toward the Bosque), dead ones on the canyon side, few near the line.
            if (arvores.Length > 0)
                for (float x = -140; x < 140; x += 5.4f)
                    for (float z = -125; z < 135; z += 5.4f)
                    {
                        var p = new Vector2(x, z) + Rand(random, 2f);
                        if (!Livre(p, 7f, 2.5f) || EstacaoAntiga.ALinha(p) < 6) continue;
                        float dentro = EstacaoAntiga.AoContorno(p, out int trecho); var borda = EstacaoAntiga.BordaDe(trecho);
                        float chance = .09f;
                        if (dentro < 18) chance = borda == EstacaoAntiga.Borda.Mata ? .45f : borda == EstacaoAntiga.Borda.Penhasco ? .12f : .25f;
                        bool skip = false;
                        foreach (var c in EstacaoAntiga.Cantos)
                        {
                            float d = Vector2.Distance(p, c.centro);
                            if (c.nome == "Borda da Mata") { if (d < c.raio) chance = d < 5 ? .1f : .5f; continue; }
                            if (c.tipo == NascenteDoRio.Tipo.Segredo) { if (d < c.raio + 4) skip = true; continue; }
                            if (d < c.raio * .8f) skip = true;
                        }
                        if (Vector3.Distance(new Vector3(p.x, 0, p.y), EstacaoAntiga.Chegada) < 10) skip = true;
                        if (Mathf.Abs(p.x + 8) < 17 && Mathf.Abs(p.y - 55) < 12) skip = true; // the station building
                        if (skip || random.NextDouble() > chance) continue;
                        bool seco = borda == EstacaoAntiga.Borda.Penhasco && dentro < 40 || Vector2.Distance(p, new Vector2(-20, -64)) < 24;
                        if (Arvore(holder, Um(random, seco ? secas : arvores), p, (seco ? 4.2f : 4.6f) + (float)random.NextDouble() * 1.6f, random) != null) trees++;
                    }
            // Small plants (they hide far away in the weak modes).
            for (float x = -138; x < 138; x += 3.8f)
                for (float z = -124; z < 132; z += 3.8f)
                {
                    var p = new Vector2(x, z) + Rand(random, 1.4f);
                    if (!Livre(p, 2.6f, 1) || EstacaoAntiga.ALinha(p) < 2.2f) continue;
                    bool calmo = EstacaoAntiga.Cantos.Any(c => c.tipo == NascenteDoRio.Tipo.Seguro && Vector2.Distance(p, c.centro) < c.raio);
                    bool mato = EstacaoAntiga.AoContorno(p, out int tr) < 20 && EstacaoAntiga.BordaDe(tr) == EstacaoAntiga.Borda.Mata;
                    double roll = random.NextDouble();
                    GameObject g = null;
                    if (flores.Length > 0 && roll < (calmo ? .28f : .04f)) g = Por(miudasHolder, Um(random, flores), p, .5f + (float)random.NextDouble() * .4f, (float)random.NextDouble() * 360, false);
                    else if (arbustos.Length > 0 && mato && roll < .2f) g = Por(miudasHolder, Um(random, arbustos), p, .8f + (float)random.NextDouble() * .6f, (float)random.NextDouble() * 360, false);
                    else if (miudas.Length > 0 && roll < .42f) g = Por(miudasHolder, Um(random, miudas), p, .35f + (float)random.NextDouble() * .35f, (float)random.NextDouble() * 360, false);
                    if (g != null) plants++;
                }
            // Weeds between the sleepers.
            if (miudas.Length > 0)
                foreach (var line in EstacaoAntiga.Trilhos)
                    foreach (var p in Suave(line).Where((_, i) => i % 9 == 0))
                    {
                        if (EstacaoAntiga.AoContorno(p) < 2 || random.NextDouble() > .5f) continue;
                        if (Por(miudasHolder, Um(random, miudas), p + Rand(random, .5f), .3f, (float)random.NextDouble() * 360, false) != null) plants++;
                    }
            // Forest beyond the outline (lighter trees); none on the red cliffs.
            if (leves.Length > 0)
                for (float x = -Outer + 4; x < Outer - 4; x += 8.5f)
                    for (float z = -Outer + 4; z < Outer - 4; z += 8.5f)
                    {
                        var p = new Vector2(x, z) + Rand(random, 2.4f);
                        float dentro = EstacaoAntiga.AoContorno(p, out int trecho);
                        if (dentro > -4 || dentro < -36 || EstacaoAntiga.AEstrada(p) < 7) continue;
                        var borda = EstacaoAntiga.BordaDe(trecho);
                        float chance = borda == EstacaoAntiga.Borda.Mata ? .6f : borda == EstacaoAntiga.Borda.Penhasco ? .06f : .35f;
                        if (random.NextDouble() > chance) continue;
                        if (Arvore(holder, Um(random, borda == EstacaoAntiga.Borda.Penhasco ? secas : leves), p, 6 + (float)random.NextDouble() * 3, random) != null) trees++;
                    }
            Debug.Log("ESTACAO_VEGETACAO arvores=" + trees + " plantas=" + plants);
        }

        static void Pedras(Transform parent, System.Random random)
        {
            var holder = new GameObject("Pedras").transform; holder.SetParent(parent, false);
            var rochas = Load("Cidade/Rochas/Rochas.prefab"); var rock = Pedrinha;
            var grande = rochas != null ? rochas : rock;
            // Fallen rocks closing the canyon (the Desfiladeiro, west): a pile right behind the closed exit.
            var desfiladeiro = new Vector2(-128, 10);
            for (int i = 0; i < 14; i++)
            {
                var p = desfiladeiro + new Vector2((float)random.NextDouble() * -10, (float)(random.NextDouble() * 2 - 1) * 11);
                Por(holder, grande, p, 2.4f + (float)random.NextDouble() * 2.6f, (float)random.NextDouble() * 360, true, .4f);
            }
            // Scattered boulders (small ones only: big clusters close whole paths).
            for (int i = 0; i < 120; i++)
            {
                var p = new Vector2((float)(random.NextDouble() * 260 - 132), (float)(random.NextDouble() * 250 - 122));
                if (!Livre(p, 5) || EstacaoAntiga.Cantos.Any(c => Vector2.Distance(p, c.centro) < c.raio + 4)) continue;
                if (Mathf.Abs(p.x + 8) < 17 && Mathf.Abs(p.y - 55) < 12) continue;
                bool big = random.NextDouble() < .3f;
                Por(holder, rock, p, big ? 1f + (float)random.NextDouble() * .5f : .45f + (float)random.NextDouble() * .4f, (float)random.NextDouble() * 360, big, .2f);
            }
        }

        // ---------- What each corner holds ----------
        static Vector2 Centro(string nome) => EstacaoAntiga.Cantos.First(c => c.nome == nome).centro;
        static Material PedraVelha => Mat("PedraVelha", new Color(.58f, .56f, .52f), .1f);
        static Material Cristal => Mat("Cristal", new Color(.45f, .8f, 1f), .9f);

        // Kenney train kit (CC0, Art/KitTrem): one shared atlas texture, tinted old and rusty.
        static Material TremMat
        {
            get
            {
                var m = Mat("TremVelho", new Color(.8f, .66f, .56f), .15f);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "KitTrem/Textures/colormap.png");
                if (t != null && m.GetTexture("_BaseMap") != t) { m.SetTexture("_BaseMap", t); EditorUtility.SetDirty(m); }
                return m;
            }
        }
        static GameObject Trem(Transform parent, string modelo, Vector2 at, float altura, float giro)
        {
            var go = Por(parent, Load("KitTrem/" + modelo + ".fbx"), at, altura, giro, false);
            if (go == null) { var v = VagaoVelho(parent, at, giro, 0); return v; }
            var mat = TremMat;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = mat; r.sharedMaterials = mats; }
            Bloquear(go);
            return go;
        }

        // A stretch of stone wall (solid), between two points.
        static void Muro(Transform parent, Vector2 a, Vector2 b, float altura, float espessura = .6f)
        {
            var mid = (a + b) * .5f; var d = b - a;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube); go.name = "Muro"; go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(new Vector3(mid.x, Chao(mid) + altura * .5f - .3f, mid.y), Quaternion.LookRotation(new Vector3(d.x, 0, d.y)));
            go.transform.localScale = new Vector3(espessura, altura + .6f, d.magnitude);
            go.layer = 9; go.isStatic = true; go.GetComponent<Renderer>().sharedMaterial = PedraVelha;
        }

        static void Cantos(Transform parent, System.Random random)
        {
            var holder = new GameObject("Cantos").transform; holder.SetParent(parent, false);
            var barril = Load("ExpeditionSet/barrel.fbx"); var caixa = Load("ExpeditionSet/crate.fbx");
            var bandeira = Load("ExpeditionSet/banner.fbx"); var suprimento = Load("ExpeditionSet/supply.fbx");

            // Plataforma da Liga: the old stone platform beside the line, a few posts with lamps; the patrol's camp.
            var plataforma = GameObject.CreatePrimitive(PrimitiveType.Cube); plataforma.name = "Plataforma"; plataforma.transform.SetParent(holder, false);
            plataforma.transform.position = new Vector3(32.5f, Chao(new Vector2(32.5f, -4)) + .05f, -4); plataforma.transform.localScale = new Vector3(4.6f, .5f, 32);
            plataforma.layer = 8; plataforma.isStatic = true; plataforma.GetComponent<Renderer>().sharedMaterial = PedraVelha;
            for (int i = 0; i < 5; i++)
            {
                var at = new Vector2(30.6f, -18 + i * 7);
                var poste = new GameObject("PosteDaPlataforma"); poste.transform.SetParent(holder, false); poste.transform.position = new Vector3(at.x, Chao(at) + .3f, at.y);
                Peca(poste.transform, PrimitiveType.Cylinder, new Vector3(0, 1.6f, 0), new Vector3(.18f, 1.6f, .18f), Vector3.zero, Ferro);
                Peca(poste.transform, PrimitiveType.Cube, new Vector3(0, 3.3f, 0), new Vector3(.35f, .45f, .35f), Vector3.zero, Ferrugem);
                if (i % 2 == 0)
                {
                    var luz = new GameObject("Lampiao").AddComponent<Light>(); luz.transform.SetParent(poste.transform, false); luz.transform.localPosition = new Vector3(0, 3.2f, 0);
                    luz.type = LightType.Point; luz.color = new Color(1f, .78f, .5f); luz.range = 8; luz.intensity = 1.6f; luz.shadows = LightShadows.None;
                }
                var col = poste.AddComponent<CapsuleCollider>(); col.center = new Vector3(0, 1.6f, 0); col.radius = .2f; col.height = 3.4f; poste.layer = 9;
            }
            var camp = new Vector2(23, -6);
            Por(holder, Load("Cidade/Tenda/Tenda.prefab"), camp + new Vector2(-2, -6), 3f, 90, true);
            Por(holder, bandeira, camp + new Vector2(1, 9), 2.4f, 180, true);
            Por(holder, suprimento, camp + new Vector2(-3, 4), 1, 30, true);
            Por(holder, caixa, camp + new Vector2(-4, 6), .9f, 10, true);
            Por(holder, Load("Cidade/Banco/Banco.prefab"), camp + new Vector2(2, 2), .9f, 90, true);
            Fogueira(holder, camp + new Vector2(0, 4));
            Placa(holder, new Vector2(94, -76), 0, "ESTAÇÃO ANTIGA\nplataforma · norte");
            Placa(holder, new Vector2(-92, 96), 0, "MINA DE CRISTAL\nnoroeste");

            // Pátio da Raiz: the station building behind (north), low broken walls around, the wall with the mural (west).
            Por(holder, Load("Cidade/EstacaoAntiga/EstacaoAntiga.prefab"), new Vector2(-8, 56), 12f, 180, true);
            Muro(holder, new Vector2(-26, 29), new Vector2(-26, 35), 3.2f, .7f); // the mural wall (the game paints its east face)
            Muro(holder, new Vector2(-24, 16), new Vector2(-26, 24), 1.2f);
            Muro(holder, new Vector2(4, 44), new Vector2(10, 40), 1.4f);
            Muro(holder, new Vector2(8, 22), new Vector2(12, 30), 1f);
            for (int i = 0; i < 6; i++)
            {
                var p = new Vector2(-10, 32) + Rand(random, 13);
                if (Vector2.Distance(p, new Vector2(-10, 30)) < 7 || !Livre(p, 2)) continue;
                Peca(holder, PrimitiveType.Cube, new Vector3(p.x, Chao(p) + .2f, p.y), new Vector3(.9f, .4f, .6f), new Vector3(0, (float)random.NextDouble() * 90, (float)random.NextDouble() * 12), PedraVelha);
            }

            // Torre do Sino: a square stone tower, the bell frame at the top empty.
            var torre = Centro("Torre do Sino");
            var t = new GameObject("TorreDoSino"); t.transform.SetParent(holder, false); t.transform.position = new Vector3(torre.x, Chao(torre), torre.y);
            Peca(t.transform, PrimitiveType.Cube, new Vector3(0, 3.5f, 0), new Vector3(3.4f, 7, 3.4f), Vector3.zero, PedraVelha);
            foreach (var x in new[] { -1.5f, 1.5f }) foreach (var z in new[] { -1.5f, 1.5f })
                Peca(t.transform, PrimitiveType.Cube, new Vector3(x, 8.4f, z), new Vector3(.45f, 2.8f, .45f), Vector3.zero, PedraVelha);
            Peca(t.transform, PrimitiveType.Cube, new Vector3(0, 10, 0), new Vector3(3.8f, .4f, 3.8f), Vector3.zero, PedraVelha);
            Peca(t.transform, PrimitiveType.Cube, new Vector3(0, 9.5f, 0), new Vector3(2.8f, .18f, .18f), Vector3.zero, Ferro);
            for (int k = 0; k < 2; k++) Peca(t.transform, PrimitiveType.Capsule, new Vector3(.3f, 9.15f - k * .3f, 0), new Vector3(.07f, .14f, .07f), new Vector3(0, 0, k == 0 ? 20 : -20), Ferro);
            var tb = t.AddComponent<BoxCollider>(); tb.center = new Vector3(0, 3.5f, 0); tb.size = new Vector3(3.4f, 7, 3.4f); t.layer = 9;

            // Bilheteria: the little ticket office south of the platform (the game paints a bell on its south wall).
            Casa(holder, Centro("Bilheteria"));

            // Drag marks on the sleepers, going southeast (the bell was dragged toward the Foz).
            var arrasto = new Vector2(EstacaoAntiga.Arrasto.x, EstacaoAntiga.Arrasto.z);
            var sulco = Mat("Arrasto", new Color(.14f, .11f, .1f), .05f);
            var dirLinha = (new Vector2(58, -46) - new Vector2(38, -20)).normalized; float giroLinha = Mathf.Atan2(dirLinha.x, dirLinha.y) * Mathf.Rad2Deg;
            for (int i = -2; i <= 2; i++)
            {
                var p = arrasto + dirLinha * i * 4;
                Peca(holder, PrimitiveType.Cube, new Vector3(p.x, Chao(p) + .2f, p.y), new Vector3(.35f, .05f, 3.6f), new Vector3(0, giroLinha + (i % 2) * 3, 0), sulco);
            }

            // Cemitério de Locomotivas: three dead steam engines and their cars, some off the rails.
            var cem = Centro("Cemitério de Locomotivas");
            Trem(holder, "train-locomotive-a", cem + new Vector2(2, 8), 3.6f, 160);
            Trem(holder, "train-locomotive-b", cem + new Vector2(-7, -2), 3.6f, 70);
            Trem(holder, "train-locomotive-c", cem + new Vector2(8, -8), 3.6f, 200);
            Trem(holder, "train-carriage-coal", cem + new Vector2(4, -2), 2.4f, 165);
            Trem(holder, "train-carriage-box", cem + new Vector2(-9, 8), 3f, 20);
            Trem(holder, "train-carriage-wood", cem + new Vector2(-3, -11), 3f, 110);
            for (int i = 0; i < 6; i++)
            {
                var p = cem + Rand(random, 12);
                if (!Livre(p, 3)) continue;
                Por(holder, random.NextDouble() < .5f ? caixa : barril, p, .8f + (float)random.NextDouble() * .3f, (float)random.NextDouble() * 360, true);
            }
            // Cars left on the line near the platform and on the way to the Mina.
            Trem(holder, "train-carriage-flatbed-wood", new Vector2(37.6f, 22), 1.8f, 0);
            Trem(holder, "train-carriage-lumber", new Vector2(-50, 87), 2.4f, 290);

            // Armazém Desabado: broken walls, crates and barrels spilled, a fallen beam.
            var arm = Centro("Armazém Desabado");
            Muro(holder, arm + new Vector2(-7, 6), arm + new Vector2(5, 7), 3f);
            Muro(holder, arm + new Vector2(-7, 6), arm + new Vector2(-8, -4), 2.2f);
            Muro(holder, arm + new Vector2(6, -5), arm + new Vector2(8, 2), 1.4f);
            Peca(holder, PrimitiveType.Cube, new Vector3(arm.x - 1, Chao(arm) + 1.2f, arm.y + 2), new Vector3(.4f, .4f, 9), new Vector3(14, 30, 8), Madeira);
            for (int i = 0; i < 9; i++)
            {
                var p = arm + Rand(random, 8);
                if (!Livre(p, 2)) continue;
                Por(holder, random.NextDouble() < .6f ? caixa : barril, p, .8f + (float)random.NextDouble() * .4f, (float)random.NextDouble() * 360, true);
            }

            // Pedreira: blocks of cut stone left behind.
            var ped = Centro("Pedreira");
            for (int i = 0; i < 10; i++)
            {
                var p = ped + Rand(random, 9);
                if (!Livre(p, 3)) continue;
                var bloco = GameObject.CreatePrimitive(PrimitiveType.Cube); bloco.name = "BlocoCortado"; bloco.transform.SetParent(holder, false);
                float a = .9f + (float)random.NextDouble() * .9f;
                bloco.transform.SetPositionAndRotation(new Vector3(p.x, Chao(p) + a * .4f, p.y), Quaternion.Euler(0, (float)random.NextDouble() * 90, 0));
                bloco.transform.localScale = new Vector3(a * 1.6f, a, a); bloco.layer = 9; bloco.isStatic = true; bloco.GetComponent<Renderer>().sharedMaterial = PedraVelha;
            }

            // Trilha da Mina: crystal shards sticking out of the bank, glowing faintly.
            var trilha = Centro("Trilha da Mina");
            for (int i = 0; i < 9; i++)
            {
                var p = trilha + Rand(random, 10);
                if (!Livre(p, 3)) continue;
                var c = Peca(holder, PrimitiveType.Cube, new Vector3(p.x, Chao(p) + .5f, p.y), new Vector3(.4f, 1.2f + (float)random.NextDouble(), .4f), new Vector3((float)random.NextDouble() * 30 - 15, (float)random.NextDouble() * 90, (float)random.NextDouble() * 30 - 15), Cristal);
                c.name = "CristalDoBarranco";
            }
            var brilho = new GameObject("BrilhoDosCristais").AddComponent<Light>(); brilho.transform.SetParent(holder, false);
            brilho.transform.position = new Vector3(trilha.x, Chao(trilha) + 2, trilha.y); brilho.type = LightType.Point; brilho.color = new Color(.5f, .8f, 1f); brilho.range = 12; brilho.intensity = 1.4f; brilho.shadows = LightShadows.None;

            // Fonte Seca: a dry well and a bench.
            var fonte = Centro("Fonte Seca");
            Por(holder, Load("Cidade/Poco/Poco.prefab"), fonte, 2f, 30, true);
            Por(holder, Load("Cidade/Banco/Banco.prefab"), fonte + new Vector2(3.5f, -2), .9f, 300, true);

            // People: Duarte and two of his patrol on the platform; Nara (hidden by the game until she arrives).
            Pessoa(holder, "Duarte", "Cidade/NPCTeo/NPCTeo.prefab", EstacaoAntiga.Duarte, new Color(.62f, .68f, .8f), 270);
            Pessoa(holder, "Soldado1", "Cidade/NPCMercador/NPCMercador.prefab", EstacaoAntiga.Soldados[0], new Color(.55f, .62f, .78f), 250);
            Pessoa(holder, "Soldado2", "Cidade/NPCMercador/NPCMercador.prefab", EstacaoAntiga.Soldados[1], new Color(.6f, .66f, .8f), 300);
            Pessoa(holder, "Nara", "Cidade/NPCOficial/NPCOficial.prefab", EstacaoAntiga.Nara, Color.white, 250);
            // Dona Cida, at the dry fountain (side mission "A Música do Sino").
            Pessoa(holder, "Cida", "Cidade/NPCIria/NPCIria.prefab", EstacaoAntiga.Cida, new Color(.78f, .74f, .7f), 40);
        }

        // A person out in the world: a town model with its own tint (a copy of its material), standing and breathing.
        static void Pessoa(Transform parent, string nome, string modelo, Vector3 onde, Color tinta, float giro)
        {
            var go = Por(parent, Load(modelo), new Vector2(onde.x, onde.z), 1.75f, giro, false);
            if (go == null) return;
            go.name = "NPC_" + nome;
            foreach (var tr in go.GetComponentsInChildren<Transform>(true)) tr.gameObject.isStatic = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string path = Data + "Estacao_NPC_" + nome + "_" + i + ".mat";
                    var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (m == null) { m = new Material(mats[i]); AssetDatabase.CreateAsset(m, path); } else m.CopyPropertiesFromMaterial(mats[i]);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tinta); else m.color = tinta;
                    EditorUtility.SetDirty(m); mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
            go.AddComponent<NpcIdle>().Configure(NpcIdle.Style.Calmo);
        }

        // ---------- Creatures of the line: variants of the known ones ----------
        static EnemyDefinition Inimigo(string path) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/ForjaDasMares/Data/" + path + ".asset");

        // The same variants as the Trilhos (same ids, same folder: made here too if the Trilhos were never built),
        // and the new ones of the station in Enemies/Estacao.
        static EnemyDefinition Variante(string from, string id, string nome, int vida, float velocidade, Color cor, bool miniboss, string pasta = "Trilhos")
        {
            string folder = "Assets/ForjaDasMares/Data/Enemies/" + pasta;
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/ForjaDasMares/Data/Enemies", pasta);
            string path = folder + "/" + id + ".asset";
            var def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (def == null)
            {
                if (!AssetDatabase.CopyAsset("Assets/ForjaDasMares/Data/Enemies/" + from + ".asset", path)) return null;
                def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
                if (def == null) return null;
            }
            def.enemyId = id; def.displayName = nome; def.maximumHealth = vida; def.color = cor; def.miniboss = miniboss;
            var source = Inimigo("Enemies/" + from);
            if (source != null) def.speed = source.speed * velocidade;
            EditorUtility.SetDirty(def);
            return def;
        }

        sealed class Lista
        {
            public EnemyDefinition rato, sentinela, raspador, fagulha, guarda, vigia, eco, fragmento, fornalha, vigiaEstacao;
            public IEnumerable<EnemyDefinition> Todos => new[] { rato, sentinela, raspador, fagulha, guarda, vigia, eco, fragmento, fornalha, vigiaEstacao }.Where(e => e != null);
        }

        static Lista Inimigos()
        {
            var l = new Lista
            {
                rato = Variante("raspador", "rato-ferrugem", "Rato de Ferrugem", 30, 1.3f, new Color(.78f, .45f, .25f), false),
                sentinela = Variante("vigia-sombrio", "sentinela-trilhos", "Sentinela dos Trilhos", 55, 1f, new Color(.85f, .62f, .3f), false),
                raspador = Inimigo("Enemies/raspador"), fagulha = Inimigo("Enemies/fagulha"), guarda = Inimigo("Enemies/guarda-mare"),
                vigia = Inimigo("Enemies/vigia-sombrio"), eco = Inimigo("Enemies/eco-forja"), fragmento = Inimigo("Enemies/fragmento"),
                // The leader of the locomotive graveyard: the old stoker of the station, dead a century ago, raised by the
                // Breu out of coal and embers (Consumido). He guards the coal tenders.
                fornalha = Variante("guarda-mare", "foguista-tomado", "Foguista Tomado", 300, .85f, new Color(1f, .45f, .18f), true, "Estacao"),
                // The boss: the station's guardian machine, taken by the Breu (a copy of the Custódio, stone blue).
                vigiaEstacao = Variante("custodio", "vigia-estacao", "Vigia da Estação", 640, .95f, new Color(.55f, .66f, .85f), false, "Estacao"),
            };
            foreach (var d in new[] { l.rato, l.sentinela, l.raspador, l.fagulha, l.guarda, l.vigia, l.eco, l.fragmento }) if (d != null && d.poolCapacity < 8) { d.poolCapacity = 8; EditorUtility.SetDirty(d); }
            foreach (var d in new[] { l.fornalha, l.vigiaEstacao }) if (d != null) { d.poolCapacity = 1; d.agentTypeId = 0; EditorUtility.SetDirty(d); }
            AssetDatabase.SaveAssets();
            return l;
        }

        static Vector3 P(float x, float z) => new Vector3(x, Chao(new Vector2(x, z)) + .05f, z);
        static Vector3 P(Vector2 c, float dx, float dz) => P(c.x + dx, c.y + dz);

        static void Regiao(RegionalWorld world, Lista e)
        {
            var region = AssetDatabase.LoadAssetAtPath<RegionDefinition>(Data + "estacao1.asset");
            if (world == null || region == null) { Debug.LogError("Estação: não achei o RegionalWorld ou a região (estacao1.asset)."); return; }
            region.displayName = "Estação Antiga";
            region.refuge = EstacaoAntiga.Chegada; region.route = new[] { region.refuge };

            RegionCampDefinition Bando(string label, Vector2 c, float respawn, params EnemyDefinition[] quem)
            {
                var spawns = new Vector3[quem.Length];
                for (int i = 0; i < quem.Length; i++) { float ang = i * Mathf.PI * 2 / quem.Length; spawns[i] = P(c, i == 0 ? 0 : Mathf.Cos(ang) * 3.5f, i == 0 ? 0 : Mathf.Sin(ang) * 3.5f); }
                return new RegionCampDefinition { label = label, center = P(c, 0, 0), respawnSeconds = respawn, spawns = spawns, enemies = quem };
            }
            var patio = Centro("Pátio da Raiz");
            region.activeEnemyLimit = 20;
            var camps = new List<RegionCampDefinition>
            {
                // 10 bands of 2 to 4, away from the platform (safe).
                Bando("Armazém Desabado", Centro("Armazém Desabado"), 120, e.rato, e.rato, e.raspador, e.fagulha),
                Bando("Pedreira", Centro("Pedreira"), 120, e.guarda, e.raspador, e.raspador),
                Bando("Trilha da Mina", Centro("Trilha da Mina"), 120, e.fragmento, e.fagulha, e.vigia),
                Bando("Borda da Mata", Centro("Borda da Mata"), 120, e.sentinela, e.raspador, e.rato),
                Bando("Bando do Norte", new Vector2(20, 100), 120, e.raspador, e.fagulha, e.rato),
                Bando("Bando do Oeste", new Vector2(-104, -30), 120, e.guarda, e.rato, e.rato),
                Bando("Bando da Serra", new Vector2(-60, 104), 120, e.sentinela, e.vigia, e.rato),
                Bando("Bando do Sul", new Vector2(20, -80), 140, e.eco, e.fagulha),
                Bando("Bando da Fonte", new Vector2(-84, 32), 120, e.raspador, e.raspador, e.fagulha),
                Bando("Bando do Leste", new Vector2(108, -26), 120, e.rato, e.rato, e.sentinela),
                // The leader of the locomotive graveyard.
                Bando("Cemitério de Locomotivas", Centro("Cemitério de Locomotivas"), 240, e.fornalha, e.guarda, e.sentinela, e.rato),
                // The boss of the yard, in front of the dead Raiz-Mãe.
                new RegionCampDefinition { label = "Pátio da Raiz", center = P(EstacaoAntiga.Chefe.x, EstacaoAntiga.Chefe.z), respawnSeconds = 300,
                    spawns = new[] { P(EstacaoAntiga.Chefe.x, EstacaoAntiga.Chefe.z), P(patio, -6, -4), P(patio, 6, -4) }, enemies = new[] { e.vigiaEstacao, e.sentinela, e.sentinela } },
            };
            foreach (var c in camps.Where(c => c.enemies.Any(x => x == null))) Debug.LogWarning("ESTACAO: acampamento sem criatura: " + c.label);
            camps.RemoveAll(c => c.enemies.Any(x => x == null));
            region.camps = camps.ToArray();
            region.bounds = new Bounds(Vector3.zero, new Vector3(280, 60, 270));
            EditorUtility.SetDirty(region);
            var pool = world.Enemies;
            if (pool != null)
            {
                var so = new SerializedObject(pool); var list = so.FindProperty("definitions");
                var all = e.Todos.ToArray();
                list.arraySize = all.Length;
                for (int i = 0; i < all.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            var hero = world.Hero; if (hero != null) hero.transform.position = region.refuge;
            EditorUtility.SetDirty(world);
        }

        static void Luz()
        {
            // Late morning, clear and a little cold: the stone looks grey-blue.
            var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(x => x.type == LightType.Directional);
            if (sun != null) { sun.intensity = 1.2f; sun.color = new Color(1f, .93f, .82f); sun.transform.rotation = Quaternion.Euler(46, 140, 0); }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 60; RenderSettings.fogEndDistance = 175;
            RenderSettings.fogColor = new Color(.6f, .64f, .66f); RenderSettings.ambientLight = new Color(.46f, .47f, .48f);
        }

        static bool Navegacao()
        {
            var go = new GameObject("AreaNavigation");
            var nav = go.AddComponent<NavMeshSurface>();
            nav.layerMask = (1 << 4) | (1 << 8) | (1 << 9); nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders; nav.collectObjects = CollectObjects.All;
            nav.BuildNavMesh();
            string navPath = Data + "estacao1_Navegacao.asset";
            var prior = AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath);
            if (prior == null) AssetDatabase.CreateAsset(nav.navMeshData, navPath); else { EditorUtility.CopySerialized(nav.navMeshData, prior); nav.navMeshData = prior; }
            EditorUtility.SetDirty(nav);
            bool ok = true;
            if (!NavMesh.SamplePosition(EstacaoAntiga.Chegada, out var start, 4, NavMesh.AllAreas)) { Debug.LogWarning("ESTACAO: a chegada não tem chão andável."); return false; }
            var alvos = new List<(string, Vector3)>();
            foreach (var saida in AreasDoMundo.PorId("estacao1").saidas) if (saida.trava == null) alvos.Add(("saida " + saida.para, AreasDoMundo.Ponto(saida)));
            alvos.Add(("chefe", EstacaoAntiga.Chefe)); alvos.Add(("frente da raiz", EstacaoAntiga.Raiz + new Vector3(0, 0, -4.4f)));
            alvos.Add(("duarte", EstacaoAntiga.Duarte + new Vector3(-1.5f, 0, 0))); alvos.Add(("nara", EstacaoAntiga.Nara + new Vector3(-1.5f, 0, 0)));
            alvos.Add(("mural", EstacaoAntiga.Mural + new Vector3(3, 0, 0))); alvos.Add(("sino da bilheteria", EstacaoAntiga.SinoDaBilheteria + new Vector3(0, 0, -2.5f)));
            foreach (var c in EstacaoAntiga.Cantos) if (c.nome != "Torre do Sino") alvos.Add((c.nome, new Vector3(c.centro.x, 0, c.centro.y)));
            alvos.Add(("torre do sino", new Vector3(-34, 0, 39)));
            alvos.Add(("carvao", EstacaoAntiga.Carvao)); alvos.Add(("livro", EstacaoAntiga.Livro)); alvos.Add(("caixinha", EstacaoAntiga.Caixinha)); alvos.Add(("cida", EstacaoAntiga.Cida + new Vector3(2, 0, -1)));
            for (int i = 0; i < EstacaoAntiga.Bilhetes.Length; i++) alvos.Add(("bilhete " + i, EstacaoAntiga.Bilhetes[i]));
            foreach (var (nome, alvo) in alvos)
            {
                var a = new Vector3(alvo.x, Chao(new Vector2(alvo.x, alvo.z)), alvo.z);
                var path = new NavMeshPath();
                if (!NavMesh.SamplePosition(a, out var end, 5, NavMesh.AllAreas) || !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                { Debug.LogWarning("ESTACAO: sem caminho até " + nome + " " + alvo); ok = false; }
            }
            return ok;
        }
    }
}
