using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

namespace ForjaDasMares.Networking.Editor
{
    // Builds the Mina de Cristal in its scene (Scenes/Areas/Area_Mina), from the plan in MinaDeCristal (06/12/2026,
    // Act 1 main mission 10): an open-pit crater cut in terraces, the spiral road down with mine-cart rails, sheds and
    // carts at the top, Kenney cave-kit mouths in the walls (CC0), iPoly3D crystals (CC0) everywhere, the purple
    // gallery (Breu in the crystals), the boarded well, the Colosso de Cristal at the bottom and the pure vein (the game
    // puts the vein). Can be run again.
    public static class MinaInstaller
    {
        const string ScenePath = "Assets/ForjaDasMares/Scenes/Areas/Area_Mina.unity";
        const string Data = "Assets/ForjaDasMares/Data/World/Areas/";
        const string Art = "Assets/ForjaDasMares/Art/";
        const float Outer = 200, Ground = 16, Height = 56;
        static Terrain terrain;

        [MenuItem("Forja/Mundo/Montar a Mina de Cristal")]
        public static void Montar()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene(ScenePath);
            // After opening the scene: opening it unloads assets loaded before, which would leave the list empty.
            var inimigos = Inimigos();
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "AreaEnvironment" || go.name == "AreaNavigation" || go.name == "MinaMontada") Object.DestroyImmediate(go);
            var root = new GameObject("MinaMontada").transform;
            var random = new System.Random(20261206);
            if (!KitDeNatureza.Garantir()) Debug.LogWarning("MINA: sem o kit de natureza; uso a vegetação antiga.");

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
            Debug.Log("MINA_MONTADA caminhos_ok=" + ok);
            EditorUtility.DisplayDialog("Forja · Mina de Cristal", ok ? "A Mina de Cristal está montada. Dê Play e vá pela saída noroeste da Estação."
                : "A Mina foi montada, mas algum caminho ficou bloqueado. Veja o aviso amarelo no Console e me mande.", "OK");
        }

        // ---------- Ground ----------
        static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        static float Ruido(Vector2 p, float scale, float seed) => Mathf.PerlinNoise((p.x + seed) * scale, (p.y + seed * 1.7f) * scale);

        static float Colinas(Vector2 p) => Ruido(p, .045f, 431) * 2.8f + Ruido(p, .12f, 77) * .6f;

        // The pit: deeper toward the bottom, cut in soft terraces (each step a short slope you can walk), the rim of rock.
        static float Fundo(Vector2 p)
        {
            float d = Vector2.Distance(p, MinaDeCristal.CentroDoPoco);
            float raw = -MinaDeCristal.Fundura * (1 - S(0, MinaDeCristal.RaioDoPoco, d));
            float q = raw / 3.2f, fl = Mathf.Floor(q);
            return (fl + S(.55f, 1f, q - fl)) * 3.2f;
        }
        static float Altura(Vector2 p)
        {
            float road = MinaDeCristal.AEstrada(p);
            float y = Fundo(p) + Ruido(p, .08f, 431) * .5f;
            // Corners flat at the height of their middle.
            foreach (var c in MinaDeCristal.Cantos)
                y = Mathf.Lerp(Fundo(c.centro), y, S(c.raio * .55f, c.raio * 1.6f, Vector2.Distance(p, c.centro)));
            // The road follows a smooth slope (no steps on it).
            float liso = -MinaDeCristal.Fundura * (1 - S(0, MinaDeCristal.RaioDoPoco, Vector2.Distance(p, MinaDeCristal.CentroDoPoco)));
            y = Mathf.Lerp(liso, y, S(3, 8, road));
            // The rim: rock walls all round, a low timbered entrance to the southeast.
            float dentro = MinaDeCristal.AoContorno(p, out int trecho); var borda = MinaDeCristal.BordaDe(trecho);
            float corredor = S(5f, 16f, road);
            float alto = borda == EstacaoAntiga.Borda.Serra ? 20 : 5, largura = borda == EstacaoAntiga.Borda.Serra ? 9 : 14;
            float subida = Mathf.Pow(1 - Mathf.Clamp(dentro, 0, largura) / largura, 2f);
            y += subida * alto * (1 + (Ruido(p, .08f, 57) - .5f) * .5f) * corredor;
            if (dentro < 0) y += (Mathf.Clamp01(-dentro / 20) * alto * .6f + Ruido(p, .07f, 91) * 5 * Mathf.Clamp01(-dentro / 8)) * corredor;
            return y;
        }

        static (float breu, float rock, float dirt) Pintura(Vector2 p)
        {
            float estrada = 1;
            foreach (var e in MinaDeCristal.Estradas) estrada = Mathf.Min(estrada, S(1.6f, 3.2f, NascenteDoRio.Distancia(p, e)));
            float road = 1 - estrada;
            float lastro = 1 - S(1.8f, 2.8f, MinaDeCristal.ALinha(p));
            float dentro = MinaDeCristal.AoContorno(p);
            // Mostly bare rock and earth: the terrace slopes are rock, the flats earth; a little grass up on the rim.
            float q = Fundo(p) / 3.2f; float rampa = Mathf.Clamp01(1 - Mathf.Abs(Mathf.Repeat(q, 1) - .78f) / .22f);
            float rock = Mathf.Clamp01(Mathf.Max(Mathf.Max(rampa * .9f, lastro), 1 - S(2, 10, dentro)));
            float grama = S(70, 95, Vector2.Distance(p, MinaDeCristal.CentroDoPoco)) * S(.5f, .7f, Ruido(p, .1f, 5));
            float dirt = Mathf.Max(road, .85f - grama);
            var galeria = MinaDeCristal.Cantos.First(c => c.nome == "Galeria Roxa");
            float breu = (1 - S(galeria.raio * .4f, galeria.raio * 1.1f, Vector2.Distance(p, galeria.centro))) * S(.45f, .6f, Ruido(p, .2f, 31)) * .9f;
            return (Mathf.Clamp01(breu * (1 - lastro)), rock, dirt);
        }

        static Texture2D Textura(string name, System.Func<float, float, Color> pixel)
        {
            string path = Data + "Mina_" + name + ".png";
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
            string path = Data + "Mina_" + name + ".terrainlayer";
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
            string path = Data + "mina_Terreno.asset";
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
            var c = MinaDeCristal.Contorno; int n = c.Length;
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
            string path = Data + "Mina_" + name + ".mat";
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
            string path = Data + "Mina_" + mesh.name + ".asset";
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
            for (int l = 0; l < MinaDeCristal.Trilhos.Length; l++)
            {
                var line = Suave(MinaDeCristal.Trilhos[l]);
                for (int i = 0; i < line.Count; i++)
                {
                    var p = line[i];
                    if (Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) > Outer - 2 || MinaDeCristal.AoContorno(p) < -60) continue;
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
            if (MinaDeCristal.AoContorno(p) < borda) return false;
            return MinaDeCristal.AEstrada(p) >= estrada;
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
            var secas = kit ? KitDeNatureza.Grupo(new[] { "DeadTree_1", "DeadTree_2", "DeadTree_3", "DeadTree_4", "DeadTree_5" }) : VegetacaoInstaller.Load("Arvores");
            var pinhos = kit ? KitDeNatureza.Grupo(new[] { "Pine_3", "Pine_4", "Pine_5" }) : secas;
            var miudas = kit ? KitDeNatureza.Grupo(KitDeNatureza.Miudas) : VegetacaoInstaller.Load("Gramas");
            var holder = new GameObject("Vegetacao").transform; holder.SetParent(parent, false);
            int trees = 0, plants = 0;
            // A mine has few trees: some dead ones on the upper terraces, pines outside the rim.
            for (int i = 0; i < 70 && secas.Length > 0; i++)
            {
                var p = new Vector2((float)(random.NextDouble() * 210 - 105), (float)(random.NextDouble() * 210 - 105));
                if (!Livre(p, 6f, 3) || Vector2.Distance(p, MinaDeCristal.CentroDoPoco) < 55) continue;
                if (MinaDeCristal.Cantos.Any(c => Vector2.Distance(p, c.centro) < c.raio + 3)) continue;
                if (Arvore(holder, Um(random, secas), p, 3.6f + (float)random.NextDouble() * 1.4f, random) != null) trees++;
            }
            if (pinhos.Length > 0)
                for (float x = -Outer + 4; x < Outer - 4; x += 9f)
                    for (float z = -Outer + 4; z < Outer - 4; z += 9f)
                    {
                        var p = new Vector2(x, z) + Rand(random, 2.4f);
                        float dentro = MinaDeCristal.AoContorno(p);
                        if (dentro > -6 || dentro < -34 || MinaDeCristal.AEstrada(p) < 7 || random.NextDouble() > .45f) continue;
                        if (Arvore(holder, Um(random, pinhos), p, 6 + (float)random.NextDouble() * 3, random) != null) trees++;
                    }
            var miudasHolder = new GameObject("Miudezas").transform; miudasHolder.SetParent(holder, false);
            for (int i = 0; i < 260 && miudas.Length > 0; i++)
            {
                var p = new Vector2((float)(random.NextDouble() * 210 - 105), (float)(random.NextDouble() * 210 - 105));
                if (!Livre(p, 2.6f, 1) || MinaDeCristal.ALinha(p) < 2.2f) continue;
                if (Por(miudasHolder, Um(random, miudas), p, .3f + (float)random.NextDouble() * .3f, (float)random.NextDouble() * 360, false) != null) plants++;
            }
            Debug.Log("MINA_VEGETACAO arvores=" + trees + " plantas=" + plants);
        }

        static void Pedras(Transform parent, System.Random random)
        {
            var holder = new GameObject("Pedras").transform; holder.SetParent(parent, false);
            var rock = Pedrinha;
            for (int i = 0; i < 140; i++)
            {
                var p = new Vector2((float)(random.NextDouble() * 210 - 105), (float)(random.NextDouble() * 210 - 105));
                if (!Livre(p, 5) || MinaDeCristal.Cantos.Any(c => Vector2.Distance(p, c.centro) < c.raio + 3)) continue;
                bool big = random.NextDouble() < .35f;
                Por(holder, rock, p, big ? 1f + (float)random.NextDouble() * .6f : .45f + (float)random.NextDouble() * .4f, (float)random.NextDouble() * 360, big, .2f);
            }
        }

        // ---------- What each corner holds ----------
        static Vector2 Centro(string nome) => MinaDeCristal.Cantos.First(c => c.nome == nome).centro;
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

        // iPoly3D crystals (CC0, Art/KitCristais): one material per colour, glowing a little.
        static Material CristalMat(bool roxo)
        {
            var m = Mat(roxo ? "CristalRoxo" : "CristalAzul", roxo ? new Color(.6f, .3f, .9f) : new Color(.45f, .8f, 1f), .9f);
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", (roxo ? new Color(.35f, .1f, .55f) : new Color(.12f, .4f, .7f)) * .8f);
            EditorUtility.SetDirty(m); return m;
        }
        static GameObject CristalKit(Transform parent, Vector2 at, float altura, System.Random random, bool roxo)
        {
            var go = Por(parent, Load("KitCristais/crystal_" + (1 + random.Next(28)) + ".fbx"), at, altura, (float)random.NextDouble() * 360, altura > 1.4f);
            var mat = CristalMat(roxo);
            if (go == null) return Peca(parent, PrimitiveType.Cube, new Vector3(at.x, Chao(at) + altura * .4f, at.y), new Vector3(.4f, altura, .4f), new Vector3(15, (float)random.NextDouble() * 90, 10), mat);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = mat; r.sharedMaterials = mats; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            return go;
        }
        // Kenney cave kit (CC0, Art/KitCaverna): tunnel mouths set into the pit walls.
        static Material CavernaMat
        {
            get
            {
                var m = Mat("CavernaPedra", new Color(.75f, .7f, .66f), .1f);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "KitCaverna/Textures/colormap.png");
                if (t != null && m.GetTexture("_BaseMap") != t) { m.SetTexture("_BaseMap", t); EditorUtility.SetDirty(m); }
                return m;
            }
        }
        static void Boca(Transform parent, string modelo, Vector2 at, float altura, float giro)
        {
            var go = Por(parent, Load("KitCaverna/" + modelo + ".fbx"), at, altura, giro, true);
            if (go == null) return;
            var mat = CavernaMat;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) { var mats = r.sharedMaterials; for (int i = 0; i < mats.Length; i++) mats[i] = mat; r.sharedMaterials = mats; }
        }

        static void Cantos(Transform parent, System.Random random)
        {
            var holder = new GameObject("Cantos").transform; holder.SetParent(parent, false);
            var barril = Load("ExpeditionSet/barrel.fbx"); var caixa = Load("ExpeditionSet/crate.fbx");

            // Entrada da Mina: a timber gate over the road and a sign.
            var entrada = Centro("Entrada da Mina");
            var portal = new GameObject("PortalDaMina"); portal.transform.SetParent(holder, false);
            portal.transform.position = new Vector3(70, Chao(new Vector2(70, -70)), -70); portal.transform.rotation = Quaternion.Euler(0, 45, 0);
            foreach (float x in new[] { -3.4f, 3.4f })
            {
                Peca(portal.transform, PrimitiveType.Cube, new Vector3(x, 2.2f, 0), new Vector3(.45f, 4.4f, .45f), Vector3.zero, Madeira);
                var c = portal.AddComponent<BoxCollider>(); c.center = new Vector3(x, 2.2f, 0); c.size = new Vector3(.5f, 4.4f, .5f);
            }
            Peca(portal.transform, PrimitiveType.Cube, new Vector3(0, 4.5f, 0), new Vector3(7.8f, .5f, .55f), Vector3.zero, Madeira);
            portal.layer = 9;
            Placa(holder, entrada + new Vector2(4, 3), 0, "MINA DE CRISTAL\nfechada pela Liga");

            // Galpão dos Mineiros: the little house, crates and barrels.
            var galpao = Centro("Galpão dos Mineiros");
            Casa(holder, galpao);
            for (int i = 0; i < 5; i++) { var p = galpao + Rand(random, 6); if (Livre(p, 2) && Vector2.Distance(p, galpao) > 4) Por(holder, random.NextDouble() < .5 ? caixa : barril, p, .85f, (float)random.NextDouble() * 360, true); }

            // Vagonetes: mine carts stopped on the rails (Kenney coal cars, small).
            var vag = Centro("Vagonetes");
            Trem(holder, "train-carriage-coal", new Vector2(78, -24), 1.6f, 20);
            Trem(holder, "train-carriage-coal", new Vector2(76, -32), 1.6f, 15);
            Trem(holder, "train-carriage-flatbed-wood", vag + new Vector2(-5, 6), 1.2f, 70);

            // Crystals: the walls of the Bancada, a few everywhere; purple in the Galeria Roxa.
            var crist = new GameObject("Cristais").transform; crist.SetParent(holder, false);
            var bancada = Centro("Bancada dos Cristais");
            for (int i = 0; i < 26; i++) { var p = bancada + Rand(random, 12); if (Livre(p, 2.5f)) CristalKit(crist, p, .8f + (float)random.NextDouble() * 1.8f, random, false); }
            var galeria = Centro("Galeria Roxa");
            for (int i = 0; i < 22; i++) { var p = galeria + Rand(random, 12); if (Livre(p, 2.5f)) CristalKit(crist, p, .8f + (float)random.NextDouble() * 2f, random, random.NextDouble() < .8f); }
            for (int i = 0; i < 60; i++)
            {
                var p = new Vector2((float)(random.NextDouble() * 200 - 100), (float)(random.NextDouble() * 200 - 100));
                if (!Livre(p, 4) || MinaDeCristal.Cantos.Any(c => Vector2.Distance(p, c.centro) < c.raio + 2)) continue;
                CristalKit(crist, p, .5f + (float)random.NextDouble() * 1.2f, random, false);
            }
            foreach (var (c, cor) in new[] { (bancada, new Color(.45f, .8f, 1f)), (galeria, new Color(.65f, .3f, 1f)) })
            {
                var l = new GameObject("BrilhoDosCristais").AddComponent<Light>(); l.transform.SetParent(holder, false);
                l.transform.position = new Vector3(c.x, Chao(c) + 3, c.y); l.type = LightType.Point; l.color = cor; l.range = 16; l.intensity = 1.8f; l.shadows = LightShadows.None;
            }

            // Tunnel mouths in the walls (closed further in).
            Boca(holder, "gate-rock", galeria + new Vector2(-10, 4), 4.5f, 90);
            Boca(holder, "gate-overhang", new Vector2(44, 46), 4.5f, 225);
            Boca(holder, "gate-metal-bars", new Vector2(-50, -76), 4f, 20);

            // Poço Velho: a dark hole covered with boards, a winch; you cannot step in.
            var poco = Centro("Poço Velho");
            var buraco = Peca(holder, PrimitiveType.Cylinder, new Vector3(poco.x, Chao(poco) + .02f, poco.y), new Vector3(5, .02f, 5), Vector3.zero, Mat("Escuro", new Color(.03f, .03f, .04f), 0));
            buraco.name = "Buraco";
            for (int i = -2; i <= 2; i++) Peca(holder, PrimitiveType.Cube, new Vector3(poco.x + i * .9f, Chao(poco) + .12f, poco.y + (i % 2) * .4f), new Vector3(.7f, .08f, 5.4f), new Vector3(0, i * 4, 0), Madeira);
            var guincho = new GameObject("Guincho"); guincho.transform.SetParent(holder, false); guincho.transform.position = new Vector3(poco.x + 3.6f, Chao(poco), poco.y);
            foreach (float z in new[] { -1f, 1f }) Peca(guincho.transform, PrimitiveType.Cube, new Vector3(0, 1.2f, z), new Vector3(.2f, 2.4f, .2f), Vector3.zero, Madeira);
            Peca(guincho.transform, PrimitiveType.Cylinder, new Vector3(0, 2.2f, 0), new Vector3(.4f, 1.1f, .4f), new Vector3(90, 0, 0), Madeira);
            var pb = new GameObject("BordaDoPoco"); pb.transform.SetParent(holder, false); pb.transform.position = new Vector3(poco.x, Chao(poco) + 1, poco.y); pb.layer = 9;
            pb.AddComponent<CapsuleCollider>().radius = 2.6f;

            // Fundo da Mina: broken crystal columns around the round bottom.
            var fundo = Centro("Fundo da Mina");
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45 + 10; var p = fundo + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * 13.5f;
                if (MinaDeCristal.AEstrada(p) < 3) continue;
                CristalKit(holder, p, 2.2f + (float)random.NextDouble() * 1.6f, random, i % 3 == 0);
            }

            // Mirante da Cratera: a wooden railing at the top.
            var mir = Centro("Mirante da Cratera");
            for (int i = -3; i <= 3; i++) Peca(holder, PrimitiveType.Cube, new Vector3(mir.x + i * 1.4f, Chao(mir + new Vector2(i * 1.4f, -4)) + .6f, mir.y - 4), new Vector3(.15f, 1.2f, .15f), Vector3.zero, Madeira);
            Peca(holder, PrimitiveType.Cube, new Vector3(mir.x, Chao(mir + new Vector2(0, -4)) + 1.15f, mir.y - 4), new Vector3(9, .12f, .12f), Vector3.zero, Madeira);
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
                    string path = Data + "Mina_NPC_" + nome + "_" + i + ".mat";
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
            public EnemyDefinition rato, raspador, fragmento, eco, vigia, servo, colosso;
            public IEnumerable<EnemyDefinition> Todos => new[] { rato, raspador, fragmento, eco, vigia, servo, colosso }.Where(e => e != null);
        }

        static Lista Inimigos()
        {
            var l = new Lista
            {
                rato = Variante("raspador", "rato-ferrugem", "Rato de Ferrugem", 30, 1.3f, new Color(.78f, .45f, .25f), false),
                raspador = Inimigo("Enemies/raspador"), fragmento = Inimigo("Enemies/fragmento"), eco = Inimigo("Enemies/eco-forja"), vigia = Inimigo("Enemies/vigia-sombrio"),
                // Crystal servants: walking shards of the mine (blue).
                servo = Variante("fragmento", "servo-cristal", "Servo de Cristal", 70, 1f, new Color(.5f, .85f, 1f), false, "Mina"),
                // The mini-boss of the bottom: a colossus of crystal (a copy of the Custódio, crystal blue).
                colosso = Variante("custodio", "colosso-cristal", "Colosso de Cristal", 560, .9f, new Color(.45f, .85f, 1f), false, "Mina"),
            };
            foreach (var d in new[] { l.rato, l.raspador, l.fragmento, l.eco, l.vigia, l.servo }) if (d != null && d.poolCapacity < 8) { d.poolCapacity = 8; EditorUtility.SetDirty(d); }
            if (l.colosso != null) { l.colosso.poolCapacity = 1; l.colosso.agentTypeId = 0; EditorUtility.SetDirty(l.colosso); }
            AssetDatabase.SaveAssets();
            return l;
        }

        static Vector3 P(float x, float z) => new Vector3(x, Chao(new Vector2(x, z)) + .05f, z);
        static Vector3 P(Vector2 c, float dx, float dz) => P(c.x + dx, c.y + dz);

        static void Regiao(RegionalWorld world, Lista e)
        {
            var region = AssetDatabase.LoadAssetAtPath<RegionDefinition>(Data + "mina.asset");
            if (world == null || region == null) { Debug.LogError("Mina: não achei o RegionalWorld ou a região (mina.asset)."); return; }
            region.displayName = "Mina de Cristal";
            region.refuge = MinaDeCristal.Chegada; region.route = new[] { region.refuge };
            RegionCampDefinition Bando(string label, Vector2 c, float respawn, params EnemyDefinition[] quem)
            {
                var spawns = new Vector3[quem.Length];
                for (int i = 0; i < quem.Length; i++) { float ang = i * Mathf.PI * 2 / quem.Length; spawns[i] = P(c, i == 0 ? 0 : Mathf.Cos(ang) * 3.5f, i == 0 ? 0 : Mathf.Sin(ang) * 3.5f); }
                return new RegionCampDefinition { label = label, center = P(c, 0, 0), respawnSeconds = respawn, spawns = spawns, enemies = quem };
            }
            var fundo = Centro("Fundo da Mina");
            region.activeEnemyLimit = 18;
            var camps = new List<RegionCampDefinition>
            {
                Bando("Vagonetes", Centro("Vagonetes"), 120, e.rato, e.rato, e.raspador),
                Bando("Bancada dos Cristais", Centro("Bancada dos Cristais"), 120, e.servo, e.servo, e.fragmento),
                Bando("Poço Velho", Centro("Poço Velho") + new Vector2(6, 4), 120, e.raspador, e.rato, e.eco),
                Bando("Galeria Roxa", Centro("Galeria Roxa"), 140, e.fragmento, e.fragmento, e.eco, e.vigia),
                Bando("Curva Leste", new Vector2(74, 8), 120, e.servo, e.rato, e.raspador),
                Bando("Curva Norte", new Vector2(4, 62), 120, e.servo, e.servo, e.vigia),
                Bando("Curva Oeste", new Vector2(-56, 30), 120, e.fragmento, e.servo, e.rato),
                Bando("Terraço Sul", new Vector2(0, -40), 120, e.raspador, e.raspador, e.servo),
                new RegionCampDefinition { label = "Fundo da Mina", center = P(MinaDeCristal.Chefe.x, MinaDeCristal.Chefe.z), respawnSeconds = 300,
                    spawns = new[] { P(MinaDeCristal.Chefe.x, MinaDeCristal.Chefe.z), P(fundo, -6, -5), P(fundo, 6, -5) }, enemies = new[] { e.colosso, e.servo, e.servo } },
            };
            foreach (var c in camps.Where(c => c.enemies.Any(x => x == null))) Debug.LogWarning("MINA: acampamento sem criatura: " + c.label);
            camps.RemoveAll(c => c.enemies.Any(x => x == null));
            region.camps = camps.ToArray();
            region.bounds = new Bounds(Vector3.zero, new Vector3(230, 60, 230));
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
            // Overcast and dusty; the crystals give the colour.
            var sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(x => x.type == LightType.Directional);
            if (sun != null) { sun.intensity = 1f; sun.color = new Color(.9f, .92f, 1f); sun.transform.rotation = Quaternion.Euler(52, 120, 0); }
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 50; RenderSettings.fogEndDistance = 160;
            RenderSettings.fogColor = new Color(.55f, .58f, .64f); RenderSettings.ambientLight = new Color(.42f, .45f, .52f);
        }

        static bool Navegacao()
        {
            var go = new GameObject("AreaNavigation");
            var nav = go.AddComponent<NavMeshSurface>();
            nav.layerMask = (1 << 4) | (1 << 8) | (1 << 9); nav.useGeometry = NavMeshCollectGeometry.PhysicsColliders; nav.collectObjects = CollectObjects.All;
            nav.BuildNavMesh();
            string navPath = Data + "mina_Navegacao.asset";
            var prior = AssetDatabase.LoadAssetAtPath<NavMeshData>(navPath);
            if (prior == null) AssetDatabase.CreateAsset(nav.navMeshData, navPath); else { EditorUtility.CopySerialized(nav.navMeshData, prior); nav.navMeshData = prior; }
            EditorUtility.SetDirty(nav);
            bool ok = true;
            if (!NavMesh.SamplePosition(MinaDeCristal.Chegada, out var start, 4, NavMesh.AllAreas)) { Debug.LogWarning("MINA: a chegada não tem chão andável."); return false; }
            var alvos = new List<(string, Vector3)>();
            foreach (var saida in AreasDoMundo.PorId("mina").saidas) if (saida.trava == null) alvos.Add(("saida " + saida.para, AreasDoMundo.Ponto(saida)));
            alvos.Add(("chefe", MinaDeCristal.Chefe)); alvos.Add(("veio", MinaDeCristal.Veio + new Vector3(0, 0, -2.5f)));
            foreach (var c in MinaDeCristal.Cantos) if (c.nome != "Veio Puro" && c.nome != "Poço Velho") alvos.Add((c.nome, new Vector3(c.centro.x, 0, c.centro.y)));
            foreach (var (nome, alvo) in alvos)
            {
                var a = new Vector3(alvo.x, Chao(new Vector2(alvo.x, alvo.z)), alvo.z);
                var path = new NavMeshPath();
                if (!NavMesh.SamplePosition(a, out var end, 5, NavMesh.AllAreas) || !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                { Debug.LogWarning("MINA: sem caminho até " + nome + " " + alvo); ok = false; }
            }
            return ok;
        }
    }
}
