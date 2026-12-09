using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

namespace ForjaDasMares.Networking.Editor
{
    // Builds the Cemitério de Navios in its scene (Scenes/Areas/Area_Cemiterio), from the plan in CemiterioDeNavios
    // (06/12/2026, Act 1 main mission 13, the end of the act): a beach of wrecks and broken masts, the stone path out
    // over the sea (flooded until the tide goes down: "MareAlta"), and the lighthouse islet, arena of the Faroleiro:
    // the tower, overturned hulls (cover from the beam and the tolls), big rocks, the chain anchors (the game puts the
    // chains, the beam and the salt circles). Can be run again.
    public static class CemiterioInstaller
    {
        const string ScenePath = "Assets/ForjaDasMares/Scenes/Areas/Area_Cemiterio.unity";
        const string Data = "Assets/ForjaDasMares/Data/World/Areas/";
        const string Art = "Assets/ForjaDasMares/Art/";
        const float Outer = 200, Ground = 16, Height = 56;
        static Terrain terrain; static Transform raizes;
        static float ChaoXZ(float x, float z) => Chao(new Vector2(x, z));
        static Material Casca => RaizesNaCena.Casca("Cemiterio");
        static Material Morta => RaizesNaCena.Morta("Cemiterio");

        [MenuItem("Forja/Mundo/Montar o Cemitério de Navios")]
        public static void Montar()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            // After opening the scene: opening it unloads assets loaded before, which would leave the list empty.
            var inimigos = Inimigos();
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "AreaEnvironment" || go.name == "AreaNavigation" || go.name == "CemiterioMontado") Object.DestroyImmediate(go);
            var root = new GameObject("CemiterioMontado").transform;
            var random = new System.Random(20261209);
            if (!KitDeNatureza.Garantir()) Debug.LogWarning("CEMITERIO: sem o kit de natureza; uso a vegetação antiga.");

            Terreno(root);
            raizes = new GameObject("Raizes").transform; raizes.SetParent(root, false);
            Limites(root);
            Ferrovia(root);
            Vegetacao(root, random);
            Pedras(root, random);
            Cantos(root, random);
            RaizesNaCena.Juntar(raizes, "Cemiterio");
            var world = Object.FindFirstObjectByType<RegionalWorld>();
            Regiao(world, inimigos);
            Luz();
            bool ok = Navegacao();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("CEMITERIO_MONTADA caminhos_ok=" + ok);
            EditorUtility.DisplayDialog("Forja · Cemitério de Navios", ok ? "O Cemitério de Navios está montado. Dê Play e vá pela saída leste da Vila da Foz."
                : "O Cemitério foi montado, mas algum caminho ficou bloqueado. Veja o aviso amarelo no Console e me mande.", "OK");
        }

        // ---------- Ground ----------
        static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        static float Ruido(Vector2 p, float scale, float seed) => Mathf.PerlinNoise((p.x + seed) * scale, (p.y + seed * 1.7f) * scale);

        static float Colinas(Vector2 p) => Ruido(p, .045f, 431) * 2.8f + Ruido(p, .12f, 77) * .6f;

        static float Altura(Vector2 p)
        {
            float dentro = CemiterioDeNavios.AoContorno(p, out int trecho); var borda = CemiterioDeNavios.BordaDe(trecho);
            float ilha = Vector2.Distance(p, CemiterioDeNavios.Ilha);
            // Beach (west), sloping to the sea; the islet a rocky mound; the stone path just above the water.
            float y = Mathf.Lerp(.2f, 1.6f, S(-20, -110, p.x)) + Ruido(p, .07f, 431) * .6f;
            if (p.x > -12) y = .25f + Ruido(p, .3f, 9) * .1f;
            if (ilha < CemiterioDeNavios.RaioDaIlha + 4) y = Mathf.Max(y, Mathf.Lerp(2.2f, .3f, S(CemiterioDeNavios.RaioDaIlha - 8, CemiterioDeNavios.RaioDaIlha + 2, ilha)) + Ruido(p, .15f, 7) * .5f);
            if (borda == VilaDaFoz.Borda.Mar)
            {
                y = Mathf.Lerp(y, Mathf.Min(y, .1f), 1 - S(0, 6, dentro));
                if (dentro < 0) y = Mathf.Lerp(.1f, -4.5f, S(0, 10, -dentro));
            }
            else
            {
                float subida = Mathf.Pow(1 - Mathf.Clamp(dentro, 0, 10) / 10, 1.8f);
                y += subida * 10 * S(5, 16, CemiterioDeNavios.AEstrada(p));
                if (dentro < 0) y += Mathf.Clamp01(-dentro / 20) * 6;
            }
            // The lighthouse rock rises behind the arena.
            float farol = Vector2.Distance(p, CemiterioDeNavios.Farol);
            if (farol < 7) y = Mathf.Max(y, Mathf.Lerp(3.5f, 2f, farol / 7));
            return y;
        }

        static (float breu, float rock, float dirt) Pintura(Vector2 p)
        {
            float dentro = CemiterioDeNavios.AoContorno(p);
            float ilha = 1 - S(CemiterioDeNavios.RaioDaIlha - 4, CemiterioDeNavios.RaioDaIlha + 2, Vector2.Distance(p, CemiterioDeNavios.Ilha));
            float caminho = p.x > -12 && p.x < 46 ? 1 : 0;
            float rock = Mathf.Max(ilha, caminho);
            float breu = ilha * S(.5f, .62f, Ruido(p, .25f, 31)) * .7f + (1 - S(0, 30, dentro)) * S(.55f, .7f, Ruido(p, .15f, 3)) * .5f;
            return (Mathf.Clamp01(breu), rock, 1 - rock);
        }

        static Texture2D Textura(string name, System.Func<float, float, Color> pixel)
        {
            string path = Data + "Cemiterio_" + name + ".png";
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
            string path = Data + "Cemiterio_" + name + ".terrainlayer";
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
            string path = Data + "cemiterio_Terreno.asset";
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
            Mar(holder);
            var c = CemiterioDeNavios.Contorno; int n = c.Length;
            Vector2 Fora(Vector2 v) => v + v.normalized * 3;
            for (int i = 0; i < n; i++) Parede(holder, "Limite", Fora(c[i]), Fora(c[(i + 1) % n]), 30, 1.2f);
        }
        // The sea: one big plane under the village level (the ground hides it inland). Named "Rio": RioAnimado moves it.
        static void Mar(Transform holder)
        {
            var mesh = new Mesh { name = "Mar" };
            float o = Outer;
            mesh.SetVertices(new List<Vector3> { new Vector3(-o, -.55f, -o), new Vector3(-o, -.55f, o), new Vector3(o, -.55f, o), new Vector3(o, -.55f, -o) });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 40), new Vector2(40, 40), new Vector2(40, 0) });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var agua = new GameObject("Rio", typeof(MeshFilter), typeof(MeshRenderer)); agua.transform.SetParent(holder, false);
            agua.GetComponent<MeshFilter>().sharedMesh = Salvar(mesh);
            var mat = Mat("Mar", new Color(.14f, .06f, .2f), .95f); var ripples = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ForjaDasMares/Data/World/Town/AguaRio.png");  // 09/12: the Breu (it rises during the fight)
            if (ripples != null) { mat.SetTexture("_BaseMap", ripples); EditorUtility.SetDirty(mat); }
            agua.GetComponent<MeshRenderer>().sharedMaterial = mat; agua.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
            string path = Data + "Cemiterio_" + name + ".mat";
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
            string path = Data + "Cemiterio_" + mesh.name + ".asset";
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
            for (int l = 0; l < CemiterioDeNavios.Trilhos.Length; l++)
            {
                var line = Suave(CemiterioDeNavios.Trilhos[l]);
                for (int i = 0; i < line.Count; i++)
                {
                    var p = line[i];
                    if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) > Outer - 2 || CemiterioDeNavios.AoContorno(p) < -60) continue;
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
            if (CemiterioDeNavios.AoContorno(p) < borda) return false;
            return CemiterioDeNavios.AEstrada(p) >= estrada;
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
            // Almost nothing grows here: a few dead trees at the back of the beach.
            bool kit = KitDeNatureza.Pronto;
            var secas = kit ? KitDeNatureza.Grupo(new[] { "DeadTree_1", "DeadTree_2", "DeadTree_3", "DeadTree_4", "TwistedTree_1" }) : VegetacaoInstaller.Load("Arvores");
            var holder = new GameObject("Vegetacao").transform; holder.SetParent(parent, false);
            int trees = 0;
            for (int i = 0; i < 30 && secas.Length > 0; i++)
            {
                var p = new Vector2((float)(random.NextDouble() * 40 - 125), (float)(random.NextDouble() * 120 - 60));
                if (!Livre(p, 6, 3)) continue;
                if (Arvore(holder, Um(random, secas), p, 4f + (float)random.NextDouble() * 2, random) != null) trees++;
            }
            Debug.Log("CEMITERIO_VEGETACAO arvores=" + trees);
        }

        static void Pedras(Transform parent, System.Random random)
        {
            var holder = new GameObject("Pedras").transform; holder.SetParent(parent, false);
            var rochas = new[] { "rocks-a", "rocks-b", "rocks-c", "rocks-sand-a", "rocks-sand-b", "rocks-sand-c" };
            for (int i = 0; i < 90; i++)
            {
                var p = new Vector2((float)(random.NextDouble() * 300 - 150), (float)(random.NextDouble() * 200 - 100));
                float dentro = CemiterioDeNavios.AoContorno(p);
                if (dentro > -2 || Vector2.Distance(p, CemiterioDeNavios.Ilha) < CemiterioDeNavios.RaioDaIlha + 3 || Mathf.Abs(p.y) < 14 && p.x > -14 && p.x < 46) continue;
                Pirata(holder, rochas[random.Next(rochas.Length)], p, 1.2f + (float)random.NextDouble() * 2.5f, (float)random.NextDouble() * 360, false, .3f);
            }
        }

        // ---------- What each corner holds ----------
        static Vector2 Centro(string nome) => CemiterioDeNavios.Cantos.First(c => c.nome == nome).centro;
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

        // Kenney pirate kit (CC0, Art/KitPirata): one shared atlas.
        static Material PirataMat
        {
            get
            {
                var m = Mat("Pirata", Color.white, .15f);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "KitPirata/Textures/colormap.png");
                if (t != null && m.GetTexture("_BaseMap") != t) { m.SetTexture("_BaseMap", t); EditorUtility.SetDirty(m); }
                return m;
            }
        }
        static GameObject Pirata(Transform parent, string modelo, Vector2 at, float altura, float giro, bool bloqueia, float afundar = 0)
        {
            var go = Por(parent, Load("KitPirata/" + modelo + ".fbx"), at, altura, giro, bloqueia, afundar);
            if (go == null) return null;
            var mat = PirataMat;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = mat; r.sharedMaterials = mats; }
            return go;
        }
        // Put something on the water (boats): at sea level, not on the sea floor.
        static void NaAgua(GameObject go, float nivel = -.55f)
        {
            if (go == null) return;
            var b = Caixa(go); go.transform.position += Vector3.up * (nivel - b.min.y - .35f * b.size.y);
        }

        // The Raiz Oca: seven dead roots twisting up into a hollow cage, closing at the top around the lantern fruit.
        public static GameObject RaizOca(Transform holder, Vector2 at, float altura, float raio, Material mat)
        {
            var go = new GameObject("RaizOca"); go.transform.SetParent(holder, false);
            float y0 = Chao(at);
            go.transform.position = new Vector3(at.x, y0, at.y);
            for (int i = 0; i < 7; i++)
            {
                float a0 = i / 7f * Mathf.PI * 2; var pts = new List<Vector3>();
                for (int k = 0; k <= 6; k++)
                {
                    float t = k / 6f, a = a0 + t * 1.6f, r = raio * (1.5f - t * .9f + Mathf.Sin(t * Mathf.PI) * .3f);
                    if (k == 0) r = raio * 2.4f;
                    pts.Add(new Vector3(at.x + Mathf.Cos(a) * r, y0 + (k == 0 ? -.8f : t * altura), at.y + Mathf.Sin(a) * r));
                }
                pts.Add(new Vector3(at.x, y0 + altura + 1.5f, at.y));
                Raizes.Raiz(holder, "Oca", pts, .75f, .25f, mat, false, 300 + i);
            }
            // solid core (it blocks walking and the beam)
            var col = new GameObject("CorpoDaOca"); col.layer = 9; col.transform.SetParent(go.transform, false);
            var cap = col.AddComponent<CapsuleCollider>(); cap.radius = raio * 1.2f; cap.height = altura; cap.center = Vector3.up * altura * .5f;
            // the lantern fruit up in the cage
            var fruto = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(fruto.GetComponent<Collider>()); fruto.name = "FrutoLanterna";
            fruto.transform.SetParent(go.transform, false); fruto.transform.localPosition = Vector3.up * (altura - 1.2f); fruto.transform.localScale = new Vector3(1.6f, 2f, 1.6f);
            fruto.GetComponent<Renderer>().sharedMaterial = RaizesNaCena.Mat("Raiz", "FrutoLanterna", new Color(1f, .78f, .4f), .6f, new Color(2.4f, 1.6f, .6f), false);
            return go;
        }

        static void Cantos(Transform parent, System.Random random)
        {
            var holder = new GameObject("Cantos").transform; holder.SetParent(parent, false);
            var barril = Load("KitPirata/barrel.fbx"); var caixa = Load("KitPirata/crate.fbx");
            // Wrecks on the beach and in the water, broken masts.
            var cascos = Centro("Raízes Retorcidas");
            // 09/12: Raízes Retorcidas — big dead roots twisting out of the ground and back in.
            for (int i = 0; i < 7; i++)
            {
                var a = cascos + Rand(random, 12); var d = Quaternion.Euler(0, (float)random.NextDouble() * 360, 0) * Vector3.forward * (4 + (float)random.NextDouble() * 4);
                var c = new Vector3(a.x, Chao(a), a.y);
                Raizes.Raiz(raizes, "RaizRetorcida", Raizes.PontosDoArco(c - d, c + d, 3 + (float)random.NextDouble() * 4, (float)random.NextDouble() * 3 - 1.5f, i), 1.1f + (float)random.NextDouble() * .5f, .45f, Morta, true, 100 + i);
            }
            var mastros = Centro("Troncos Partidos");
            for (int i = 0; i < 7; i++)
            {
                var p = mastros + Rand(random, 11); if (!Livre(p, 3)) continue;
                // Troncos Partidos: dead trunks snapped off, leaning
                float alt = 5 + (float)random.NextDouble() * 5; var lean = new Vector3((float)random.NextDouble() - .5f, 0, (float)random.NextDouble() - .5f) * alt * .5f;
                var b0 = new Vector3(p.x, Chao(p) - .6f, p.y);
                Raizes.Raiz(raizes, "TroncoPartido", new List<Vector3> { b0, b0 + Vector3.up * alt * .5f + lean * .4f, b0 + Vector3.up * alt + lean }, .9f + (float)random.NextDouble() * .4f, .55f, Morta, true, 120 + i);
                foreach (var pr in Raizes.Escoras(b0 + Vector3.up * .9f, 2.2f, 4, ChaoXZ, 130 + i)) Raizes.Raiz(raizes, "PeDoTronco", pr, .45f, .2f, Morta, false, 140 + i);
            }
            for (int i = 0; i < 8; i++) { var p = new Vector2(-80, 0) + Rand(random, 30); if (Livre(p, 3) && Mathf.Abs(p.y) > 4) Por(holder, random.NextDouble() < .5 ? caixa : barril, p, .8f, (float)random.NextDouble() * 360, true); }
            // dead roots arching out of the Breu around the islet
            int k = 0;
            foreach (var at in new[] { new Vector2(-30, 34), new Vector2(-20, -44), new Vector2(110, 40), new Vector2(120, -30), new Vector2(30, -40), new Vector2(40, 46) })
            {
                var d = Quaternion.Euler(0, k * 67, 0) * Vector3.forward * 7;
                Raizes.Raiz(raizes, "RaizNoBreu", Raizes.PontosDoArco(new Vector3(at.x, -1.2f, at.y) - d, new Vector3(at.x, -1.2f, at.y) + d, 6 + k % 3 * 2, 2, k), 1.3f, .6f, Morta, false, 160 + k); k++;
            }
            // The stone path: flat stones along it.
            for (float x = -10; x < 46; x += 2.6f) Pirata(holder, "rocks-sand-a", new Vector2(x, (float)(random.NextDouble() - .5) * 3.5f), .4f, (float)random.NextDouble() * 360, false, .3f);
            // High tide: water over the path and a wall the hero cannot cross (the game removes it when the tide is down).
            var mare = new GameObject("MareAlta"); mare.transform.SetParent(holder, false);
            // Layer 2 (not in the navigation bake): it blocks the body, but the path stays in the navmesh for when it opens.
            var parede = mare.AddComponent<BoxCollider>(); mare.transform.position = new Vector3(-6, 1, 0); parede.size = new Vector3(2, 6, 20); mare.layer = 2;
            var agua = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(agua.GetComponent<Collider>()); agua.name = "AguaDaMare"; agua.transform.SetParent(mare.transform, false);
            agua.transform.position = new Vector3(18, .5f, 0); agua.transform.localScale = new Vector3(60, .1f, 16);
            agua.GetComponent<Renderer>().sharedMaterial = Mat("MareAlta", new Color(.14f, .06f, .2f), .95f);
            // 09/12 "Raízes fechadas": a wall of Breu roots across the path (goes away with the rest of MareAlta).
            // dense: two rows of thick roots crossing each other, so it reads as a wall (09/12, second pass)
            for (int i = 0; i < 14; i++)
            {
                float z0 = -10 + (i % 7) * 3f, x0 = i < 7 ? -6.5f : -4.5f; var a = new Vector3(x0, Chao(new Vector2(x0, z0)) - .5f, z0); var b = new Vector3(x0 + (i % 2 == 0 ? 1.5f : -1.5f), Chao(new Vector2(x0, z0 + 4.5f)) - .5f, z0 + 4.5f);
                Raizes.Raiz(mare.transform, "RaizFechada", Raizes.PontosDoArco(a, b, 2.5f + i % 4 * .8f, i % 2 == 0 ? 1.2f : -1.2f, i), .85f, .35f, RaizesNaCena.Mat("Cemiterio", "RaizDoBreu", Raizes.Breu, .7f, new Color(.25f, .05f, .4f)), false, 180 + i);
            }
            // The islet: the lighthouse (solid), overturned hulls (cover), big rocks (cover), chain anchors (stones).
            // 09/12: the Raiz Oca in the middle of the islet (the game lights the fruit at the top and turns its beam)
            var torre = RaizOca(raizes, CemiterioDeNavios.Farol, 15f, 2.4f, Morta);
            torre.name = "Farol";
            foreach (var c in CemiterioDeNavios.Cascos)
            {
                // 09/12: two roots crossing over the spot make a low root dome (you hide under it)
                var cc = new Vector3(c.x, Chao(c), c.y); float g = (float)random.NextDouble() * 90;
                for (int j = 0; j < 2; j++)
                {
                    var d = Quaternion.Euler(0, g + j * 90, 0) * Vector3.forward * 2.4f;
                    Raizes.Raiz(raizes, "ArcoDeAbrigo", Raizes.PontosDoArco(cc - d, cc + d, 2.9f, 0, j), .55f, .4f, Casca, false, 200 + j);
                }
                // Cover: a low solid roof the beam cannot pass (you stand under it; its edges block from the lamp).
                var teto = new GameObject("CascoCobertura"); teto.transform.SetParent(holder, false); teto.layer = 9;
                teto.transform.position = new Vector3(c.x, Chao(c) + 2.3f, c.y); var tc = teto.AddComponent<BoxCollider>(); tc.size = new Vector3(3.6f, .3f, 3.6f);
            }
            foreach (var at in new[] { new Vector2(62, 4), new Vector2(76, -2), new Vector2(70, 14), new Vector2(68, -12) })
                Pirata(holder, "rocks-c", at, 3f, (float)random.NextDouble() * 360, true);
            foreach (var c in CemiterioDeNavios.Correntes)
                Peca(holder, PrimitiveType.Cylinder, new Vector3(c.x, Chao(c) + .2f, c.y), new Vector3(1.4f, .2f, 1.4f), Vector3.zero, Mat("PedraDaCorrente", new Color(.35f, .33f, .32f), .1f));
            Placa(holder, new Vector2(-100, 8), 270, "O EMARANHADO\nRaiz Oca · leste");
        }

        sealed class Lista
        {
            public EnemyDefinition marujo, raspador, vigia, guarda, faroleiro;
            public IEnumerable<EnemyDefinition> Todos => new[] { marujo, raspador, vigia, guarda, faroleiro }.Where(e => e != null);
        }
        static EnemyDefinition VarianteDe(string from, string id, string nome, int vida, float velocidade, Color cor, string pasta = "Costa")
        {
            string folder = "Assets/ForjaDasMares/Data/Enemies/" + pasta;
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/ForjaDasMares/Data/Enemies", pasta);
            string path = folder + "/" + id + ".asset";
            var def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (def == null)
            {
                if (!AssetDatabase.CopyAsset("Assets/ForjaDasMares/Data/" + from + ".asset", path)) return null;
                def = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
                if (def == null) return null;
            }
            def.enemyId = id; def.displayName = nome; def.maximumHealth = vida; def.color = cor;
            var source = Inimigo(from);
            if (source != null) def.speed = source.speed * velocidade;
            EditorUtility.SetDirty(def);
            return def;
        }
        static Lista Inimigos()
        {
            var l = new Lista
            {
                marujo = VarianteDe("Enemies/guarda-mare", "marujo-afogado", "Enraizado", 90, .9f, new Color(.45f, .34f, .22f)),
                raspador = Inimigo("Enemies/raspador"), vigia = Inimigo("Enemies/vigia-sombrio"), guarda = Inimigo("Enemies/guarda-mare"),
                // The Faroleiro: a grey giant (a copy of the Custódio, the boss pattern), the end of Act 1.
                faroleiro = VarianteDe("Enemies/custodio", "faroleiro", "Bento, o Enraizado", 1500, .8f, new Color(.5f, .44f, .36f), "Cemiterio"),
            };
            foreach (var d in new[] { l.marujo, l.raspador, l.vigia, l.guarda }) if (d != null && d.poolCapacity < 10) { d.poolCapacity = 10; EditorUtility.SetDirty(d); }
            if (l.faroleiro != null) { l.faroleiro.poolCapacity = 1; l.faroleiro.agentTypeId = 0; EditorUtility.SetDirty(l.faroleiro); }
            AssetDatabase.SaveAssets();
            return l;
        }

        static EnemyDefinition Inimigo(string path) => AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/ForjaDasMares/Data/" + path + ".asset");
        static Vector3 P(float x, float z) => new Vector3(x, Chao(new Vector2(x, z)) + .05f, z);
        static Vector3 P(Vector2 c, float dx, float dz) => P(c.x + dx, c.y + dz);

        static void Regiao(RegionalWorld world, Lista e)
        {
            var region = AssetDatabase.LoadAssetAtPath<RegionDefinition>(Data + "cemiterio.asset");
            if (world == null || region == null) { Debug.LogError("Cemitério: não achei o RegionalWorld ou a região (cemiterio.asset)."); return; }
            region.displayName = "O Emaranhado";
            region.refuge = CemiterioDeNavios.Chegada; region.route = new[] { region.refuge };
            RegionCampDefinition Bando(string label, Vector2 c, float respawn, params EnemyDefinition[] quem)
            {
                var spawns = new Vector3[quem.Length];
                for (int i = 0; i < quem.Length; i++) { float ang = i * Mathf.PI * 2 / quem.Length; spawns[i] = P(c, i == 0 ? 0 : Mathf.Cos(ang) * 3.5f, i == 0 ? 0 : Mathf.Sin(ang) * 3.5f); }
                return new RegionCampDefinition { label = label, center = P(c, 0, 0), respawnSeconds = respawn, spawns = spawns, enemies = quem };
            }
            region.activeEnemyLimit = 20;
            var camps = new List<RegionCampDefinition>
            {
                Bando("Raízes Retorcidas", Centro("Raízes Retorcidas"), 120, e.marujo, e.marujo, e.raspador),
                Bando("Troncos Partidos", Centro("Troncos Partidos"), 120, e.marujo, e.vigia, e.guarda),
                Bando("Emaranhado Norte", new Vector2(-40, 24), 120, e.raspador, e.marujo),
                Bando("Emaranhado Sul", new Vector2(-40, -24), 120, e.marujo, e.marujo, e.raspador),
                new RegionCampDefinition { label = "Raiz Oca", center = P(CemiterioDeNavios.Chefe.x, CemiterioDeNavios.Chefe.z), respawnSeconds = 240,
                    spawns = new[] { P(CemiterioDeNavios.Chefe.x, CemiterioDeNavios.Chefe.z) }, enemies = new[] { e.faroleiro } },
            };
            foreach (var c in camps.Where(c => c.enemies.Any(x => x == null))) Debug.LogWarning("CEMITERIO: acampamento sem criatura: " + c.label);
            camps.RemoveAll(c => c.enemies.Any(x => x == null));
            region.camps = camps.ToArray();
            region.bounds = new Bounds(Vector3.zero, new Vector3(260, 60, 160));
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
            // Dusk over the sea: purple and orange; the lighthouse gives the warm light.
            var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(x => x.type == LightType.Directional);
            if (sun != null) { sun.intensity = .7f; sun.color = new Color(.95f, .65f, .55f); sun.transform.rotation = Quaternion.Euler(18, 250, 0); }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 50; RenderSettings.fogEndDistance = 170;
            RenderSettings.fogColor = new Color(.42f, .36f, .5f); RenderSettings.ambientLight = new Color(.36f, .33f, .45f);
        }

        static bool Navegacao()
        {
            var go = new GameObject("AreaNavigation");
            var nav = go.AddComponent<NavMeshSurface>();
            nav.layerMask = (1 << 4) | (1 << 8) | (1 << 9); nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders; nav.collectObjects = CollectObjects.All;
            nav.BuildNavMesh();
            string navPath = Data + "cemiterio_Navegacao.asset";
            var prior = AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath);
            if (prior == null) AssetDatabase.CreateAsset(nav.navMeshData, navPath); else { EditorUtility.CopySerialized(nav.navMeshData, prior); nav.navMeshData = prior; }
            EditorUtility.SetDirty(nav);
            bool ok = true;
            if (!NavMesh.SamplePosition(CemiterioDeNavios.Chegada, out var start, 4, NavMesh.AllAreas)) { Debug.LogWarning("CEMITERIO: a chegada não tem chão andável."); return false; }
            var alvos = new List<(string, Vector3)>();
            foreach (var saida in AreasDoMundo.PorId("cemiterio").saidas) if (saida.trava == null) alvos.Add(("saida " + saida.para, AreasDoMundo.Ponto(saida)));
            // The islet is behind the high-tide wall while building: check the beach only (the path opens in play).
            foreach (var c in CemiterioDeNavios.Cantos) if (c.centro.x < -20) alvos.Add((c.nome, new Vector3(c.centro.x, 0, c.centro.y)));
            foreach (var (nome, alvo) in alvos)
            {
                var a = new Vector3(alvo.x, Chao(new Vector2(alvo.x, alvo.z)), alvo.z);
                var path = new NavMeshPath();
                if (!NavMesh.SamplePosition(a, out var end, 5, NavMesh.AllAreas) || !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                { Debug.LogWarning("CEMITERIO: sem caminho até " + nome + " " + alvo); ok = false; }
            }
            return ok;
        }
    }
}
