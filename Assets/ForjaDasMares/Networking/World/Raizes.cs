using System.Collections.Generic;
using UnityEngine;

namespace ForjaDasMares.Networking
{
    // Giant roots made in code (09/12/2026, the root theme): a bent, tapering tube along a few points. Used by the area
    // builders (Mangue, Charco, Emaranhado) for root bridges, arches, mangrove stilts, fallen trunks and the Raiz Oca,
    // and by the game itself (the roots that hold the bell, the circles of living root).
    // The builders save the meshes and materials as assets; at run time they live in memory.
    public static class Raizes
    {
        // Catmull-Rom through the points, about one ring every "passo" metres.
        static List<Vector3> Curva(IList<Vector3> pts, float passo)
        {
            var list = new List<Vector3>();
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 p0 = pts[Mathf.Max(0, i - 1)], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min(pts.Count - 1, i + 2)];
                int steps = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(p1, p2) / passo));
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps, t2 = t * t, t3 = t2 * t;
                    list.Add(.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3));
                }
            }
            list.Add(pts[pts.Count - 1]);
            return list;
        }

        // The tube: r0 at the first point, r1 at the last; bark knots from a little noise; the far end closed.
        public static Mesh Tubo(IList<Vector3> pontos, float r0, float r1, int lados = 8, int semente = 1, float nos = .14f, float passo = .7f)
        {
            var c = Curva(pontos, passo);
            int n = c.Count;
            var verts = new List<Vector3>(n * (lados + 1) + 1); var uvs = new List<Vector2>(); var tris = new List<int>();
            float comprimento = 0; var acum = new float[n];
            for (int i = 1; i < n; i++) { comprimento += Vector3.Distance(c[i - 1], c[i]); acum[i] = comprimento; }
            Vector3 normalAnterior = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var frente = (i < n - 1 ? c[i + 1] - c[i] : c[i] - c[i - 1]).normalized;
                if (frente == Vector3.zero) frente = Vector3.up;
                // parallel transport so the tube does not twist
                var normal = i == 0 ? Vector3.Cross(frente, Mathf.Abs(frente.y) > .9f ? Vector3.right : Vector3.up).normalized
                    : Vector3.ProjectOnPlane(normalAnterior, frente).normalized;
                if (normal == Vector3.zero) normal = Vector3.Cross(frente, Vector3.right).normalized;
                normalAnterior = normal;
                var lado = Vector3.Cross(frente, normal);
                float t = n > 1 ? i / (float)(n - 1) : 0;
                float r = Mathf.Lerp(r0, r1, Mathf.Pow(t, .8f));
                for (int k = 0; k <= lados; k++)
                {
                    float a = k / (float)lados * Mathf.PI * 2;
                    float knot = 1 + (Mathf.PerlinNoise(semente * 3.1f + k * .9f, acum[i] * .35f) - .5f) * 2 * nos;
                    verts.Add(c[i] + (normal * Mathf.Cos(a) + lado * Mathf.Sin(a)) * r * knot);
                    uvs.Add(new Vector2(k / (float)lados * 2, acum[i] / Mathf.Max(.5f, r0 * 3)));
                }
            }
            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k < lados; k++)
                {
                    int a = i * (lados + 1) + k, b = a + lados + 1;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            // tip cap
            int tip = verts.Count; verts.Add(c[n - 1] + (c[n - 1] - c[Mathf.Max(0, n - 2)]).normalized * r1 * .6f); uvs.Add(Vector2.zero);
            int last = (n - 1) * (lados + 1);
            for (int k = 0; k < lados; k++) { tris.Add(last + k); tris.Add(tip); tris.Add(last + k + 1); }
            var mesh = new Mesh { name = "Raiz", indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        // A root object: the tube, and (if solid) a chain of capsules on layer 9 so it blocks walking and the beam.
        public static GameObject Raiz(Transform parent, string nome, IList<Vector3> pontos, float r0, float r1, Material mat, bool solida, int semente = 1)
        {
            var go = new GameObject(nome, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = Tubo(pontos, r0, r1, r0 > 1.2f ? 12 : 8, semente);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            if (solida) Colisores(go.transform, pontos, r0, r1);
            return go;
        }
        public static void Colisores(Transform go, IList<Vector3> pontos, float r0, float r1)
        {
            var c = Curva(pontos, 1.5f);
            for (int i = 0; i < c.Count - 1; i++)
            {
                float t = i / (float)Mathf.Max(1, c.Count - 1), r = Mathf.Lerp(r0, r1, t);
                if (r < .25f) continue;
                var a = c[i]; var b = c[i + 1];
                var col = new GameObject("Corpo"); col.layer = 9; col.transform.SetParent(go, false);
                col.transform.position = (a + b) * .5f; col.transform.rotation = Quaternion.FromToRotation(Vector3.up, (b - a).normalized);
                var cap = col.AddComponent<CapsuleCollider>(); cap.radius = r * .9f; cap.height = Vector3.Distance(a, b) + r * 1.8f; cap.direction = 1;
            }
        }

        // A root that rises from the ground at a, arches up "altura" metres and goes back into the ground at b.
        public static List<Vector3> PontosDoArco(Vector3 a, Vector3 b, float altura, float curva = 0, int semente = 0)
        {
            var meio = (a + b) * .5f; var lado = Vector3.Cross((b - a).normalized, Vector3.up) * curva;
            var r = new System.Random(semente);
            float J() => (float)(r.NextDouble() - .5) * .6f;
            return new List<Vector3>
            {
                a + Vector3.down * .8f,
                Vector3.Lerp(a, meio, .25f) + Vector3.up * altura * .7f + lado * .5f + new Vector3(J(), 0, J()),
                meio + Vector3.up * altura + lado,
                Vector3.Lerp(b, meio, .25f) + Vector3.up * altura * .7f + lado * .5f + new Vector3(J(), 0, J()),
                b + Vector3.down * .8f,
            };
        }

        // Mangrove stilts: "quantas" roots from a point on a trunk (or under a house) out and down to the ground around it.
        // chao(x, z) gives the ground height.
        public static List<List<Vector3>> Escoras(Vector3 topo, float raio, int quantas, System.Func<float, float, float> chao, int semente)
        {
            var r = new System.Random(semente); var lista = new List<List<Vector3>>();
            for (int i = 0; i < quantas; i++)
            {
                float ang = (i + (float)r.NextDouble() * .5f) / quantas * Mathf.PI * 2;
                var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                float dist = raio * (.8f + (float)r.NextDouble() * .5f);
                var pe = topo + dir * dist; pe.y = chao(pe.x, pe.z) - .6f;
                var meio = topo + dir * dist * .55f; meio.y = Mathf.Lerp(topo.y, pe.y, .25f) + .6f;
                lista.Add(new List<Vector3> { topo + Vector3.down * .3f, meio, pe });
            }
            return lista;
        }

        // A ring of living root on the ground (the circles that save you from the toll).
        public static List<Vector3> Anel(Vector3 centro, float raio, int partes = 18)
        {
            var l = new List<Vector3>();
            for (int i = 0; i <= partes; i++) { float a = i / (float)partes * Mathf.PI * 2; l.Add(centro + new Vector3(Mathf.Cos(a) * raio, .12f + Mathf.Sin(a * 3) * .05f, Mathf.Sin(a) * raio)); }
            return l;
        }

        // Materials made at run time (the builders use their own saved ones).
        public static Material Material(Color cor, float liso = .15f, Color? brilho = null)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", cor); m.SetFloat("_Smoothness", liso);
            if (brilho.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", brilho.Value); }
            return m;
        }
        public static readonly Color Casca = new Color(.36f, .25f, .16f), Morta = new Color(.42f, .39f, .36f), Viva = new Color(.36f, .62f, .26f), Breu = new Color(.16f, .06f, .24f);
    }
}
