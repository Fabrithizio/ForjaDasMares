using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ForjaDasMares.Networking.Editor
{
    // The area builders' side of the giant roots (09/12/2026): build roots under one holder, then glue them into one mesh
    // per material (saved as an asset, so the scene keeps it), keeping their colliders.
    public static class RaizesNaCena
    {
        public static Material Mat(string prefixo, string nome, Color cor, float liso, Color? brilho = null, bool textura = true)
        {
            string path = "Assets/ForjaDasMares/Data/World/Areas/" + prefixo + "_" + nome + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.color = cor; m.SetColor("_BaseColor", cor); m.SetFloat("_Smoothness", liso); m.SetFloat("_Metallic", 0);
            var casca = textura ? (AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/ForjaDasMares/Data/World/Areas/Raiz_Casca.png") ?? Casca()) : null;
            m.SetTexture("_BaseMap", textura ? casca : null);
            if (brilho.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", brilho.Value); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            EditorUtility.SetDirty(m); return m;
        }
        public static Material Casca(string prefixo) => Mat(prefixo, "RaizCasca", Raizes.Casca, .12f);
        public static Material Morta(string prefixo) => Mat(prefixo, "RaizMorta", Raizes.Morta, .08f);

        // A light bark texture (vertical grooves, grey-white so the material colour shows through), made once.
        static Texture2D Casca()
        {
            const string path = "Assets/ForjaDasMares/Data/World/Areas/Raiz_Casca.png";
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float u = x / (float)s, v = y / (float)s;
                    float sulco = Mathf.Abs(Mathf.Sin((u * 6 + Mathf.PerlinNoise(u * 3, v * 2) * 1.4f) * Mathf.PI));
                    float g = .62f + .38f * Mathf.Pow(sulco, .6f) - Mathf.PerlinNoise(u * 14, v * 5) * .18f;
                    tex.SetPixel(x, y, new Color(g, g, g, 1));
                }
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path); imp.wrapMode = TextureWrapMode.Repeat; imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // Glue every root under "holder" into one mesh per material; colliders stay as children of the holder.
        public static void Juntar(Transform holder, string prefixo)
        {
            var filtros = holder.GetComponentsInChildren<MeshFilter>(true).Where(f => f.GetComponent<MeshRenderer>() != null && f.sharedMesh != null && f.sharedMesh.name == "Raiz").ToList();
            if (filtros.Count == 0) return;
            foreach (var grupo in filtros.GroupBy(f => f.GetComponent<MeshRenderer>().sharedMaterial))
            {
                var lista = grupo.ToList();
                for (int parte = 0; parte * 400 < lista.Count; parte++)
                {
                    var pedaco = lista.Skip(parte * 400).Take(400).ToList();
                    var combine = pedaco.Select(f => new CombineInstance { mesh = f.sharedMesh, transform = holder.worldToLocalMatrix * f.transform.localToWorldMatrix }).ToArray();
                    string nome = prefixo + "_Raizes_" + (grupo.Key != null ? grupo.Key.name : "x") + "_" + parte;
                    var mesh = new Mesh { name = nome, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    mesh.CombineMeshes(combine, true, true); mesh.RecalculateBounds();
                    string path = "Assets/ForjaDasMares/Data/World/Areas/" + nome + ".asset";
                    var prior = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    if (prior == null) AssetDatabase.CreateAsset(mesh, path); else { EditorUtility.CopySerialized(mesh, prior); mesh = prior; }
                    var go = new GameObject(nome, typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(holder, false); go.isStatic = true;
                    go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = grupo.Key;
                }
                foreach (var f in lista)
                {
                    // keep the collider children (and anything else that is not this tube)
                    foreach (Transform c in f.transform.Cast<Transform>().ToList()) { c.SetParent(holder, true); c.gameObject.isStatic = true; }
                    if (f.gameObject.name.StartsWith("Arte_")) { Object.DestroyImmediate(f.GetComponent<MeshRenderer>()); Object.DestroyImmediate(f); }
                    else Object.DestroyImmediate(f.gameObject);
                }
            }
        }

        // A mangrove-ish tree: a model of the nature kit lifted on stilt roots.
        public static void NasEscoras(GameObject arvore, float subir, System.Func<float, float, float> chao, Material casca, Transform holder, int semente)
        {
            if (arvore == null) return;
            arvore.transform.position += Vector3.up * subir;
            var b = arvore.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
            var topo = new Vector3(b.center.x, b.min.y + .4f, b.center.z);
            foreach (var p in Raizes.Escoras(topo, 1.6f + subir * .7f, 6, chao, semente))
                Raizes.Raiz(holder, "Escora", p, .22f, .12f, casca, false, semente++);
        }

        // A house on giant roots: lifted, with thick roots under its corners and sides.
        public static void CasaNasRaizes(GameObject casa, float subir, System.Func<float, float, float> chao, Material casca, Transform holder, int semente)
        {
            if (casa == null) return;
            casa.transform.position += Vector3.up * subir;
            var b = casa.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
            var r = new System.Random(semente);
            float hx = b.extents.x * .8f, hz = b.extents.z * .8f, y = b.min.y + .3f;
            var cantos = new[] { new Vector3(-hx, 0, -hz), new Vector3(hx, 0, -hz), new Vector3(hx, 0, hz), new Vector3(-hx, 0, hz), new Vector3(0, 0, -hz), new Vector3(0, 0, hz), new Vector3(-hx, 0, 0), new Vector3(hx, 0, 0) };
            foreach (var c in cantos)
            {
                var topo = new Vector3(b.center.x, y, b.center.z) + c;
                var fora = new Vector3(c.x, 0, c.z).normalized;
                var pe = topo + fora * (1.2f + (float)r.NextDouble() * 1.4f); pe.y = chao(pe.x, pe.z) - .7f;
                var meio = Vector3.Lerp(topo, pe, .45f) + fora * .5f + Vector3.up * .3f;
                Raizes.Raiz(holder, "Estaca", new List<Vector3> { topo + Vector3.up * .2f, meio, pe }, .42f, .28f, casca, false, semente++);
            }
            // a thick root platform under the floor
            for (int i = 0; i < 3; i++)
            {
                float dz = (i - 1) * hz * .7f;
                var a = new Vector3(b.min.x - .4f, y - .2f, b.center.z + dz); var c2 = new Vector3(b.max.x + .4f, y - .2f, b.center.z + dz);
                Raizes.Raiz(holder, "Viga", new List<Vector3> { a, Vector3.Lerp(a, c2, .5f) + Vector3.down * .15f, c2 }, .38f, .3f, casca, false, semente++);
            }
        }
    }
}
