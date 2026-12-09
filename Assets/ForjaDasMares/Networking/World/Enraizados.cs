using System.Collections.Generic;
using UnityEngine;

namespace ForjaDasMares.Networking
{
    // 09/12/2026, the root theme: the Enraizados (people swallowed by the Breu's roots), the Capataz Enraizado and Bento
    // wear bark: dead branches growing out of their backs and shoulders, root tendrils at their feet, and Bento a crown of
    // roots. Added at run time to whichever enemy has one of these ids (pooled enemies are checked once a second).
    public sealed class Enraizados : MonoBehaviour
    {
        static readonly HashSet<string> Comuns = new HashSet<string> { "marujo-afogado" };
        static readonly HashSet<string> Chefes = new HashSet<string> { "capitao-da-mare", "capitao-afogado", "faroleiro" };
        static Material casca, breu;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            var go = new GameObject("Enraizados"); go.hideFlags = HideFlags.HideInHierarchy; DontDestroyOnLoad(go);
            go.AddComponent<Enraizados>();
        }

        float proxima;
        void Update()
        {
            if (Time.unscaledTime < proxima) return;
            proxima = Time.unscaledTime + 1f;
            foreach (var a in FindObjectsByType<EnemyActor>(FindObjectsSortMode.None))
            {
                if (a == null) continue;
                string id = a.Profile != null ? a.Profile.enemyId : null;
                bool chefe = id != null && Chefes.Contains(id), comum = id != null && Comuns.Contains(id);
                var ja = a.transform.Find("CascaDeEnraizado");
                if (ja != null) { if (ja.gameObject.activeSelf != (chefe || comum)) ja.gameObject.SetActive(chefe || comum); continue; }
                if (!(chefe || comum) || !a.IsAlive || a.SpawnRemaining > 0) continue;
                Vestir(a.transform, chefe, id == "faroleiro");
            }
        }

        static void Vestir(Transform ator, bool chefe, bool bento)
        {
            var rs = ator.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            Bounds b = default; bool tem = false;
            foreach (var r in rs) { if (r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer || !r.enabled) continue; if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds); }
            if (!tem || b.size.y < .3f) return;
            if (casca == null) casca = Raizes.Material(new Color(.3f, .21f, .13f), .1f);
            if (breu == null) breu = Raizes.Material(new Color(.12f, .05f, .18f), .6f, new Color(.25f, .05f, .4f));
            var raiz = new GameObject("CascaDeEnraizado").transform; raiz.SetParent(ator, false);
            // work in the actor's local space, from its world bounds
            var s = ator.lossyScale.y > .0001f ? 1f / ator.lossyScale.y : 1f;
            float h = b.size.y * s, w = Mathf.Max(b.extents.x, b.extents.z) * s;
            var baseLocal = ator.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z));
            Vector3 L(float x, float y, float z) => baseLocal + new Vector3(x * w, y * h, z * w);
            var rnd = new System.Random(ator.GetInstanceID());
            float J() => (float)(rnd.NextDouble() - .5);
            int galhos = chefe ? 6 : 3; float grosso = h * (chefe ? .05f : .04f);
            // dead branches out of the back and shoulders
            for (int i = 0; i < galhos; i++)
            {
                float lado = (i % 2 == 0 ? 1 : -1) * (.3f + .2f * (i / 2));
                var a = L(lado * .6f, .72f + J() * .1f, -.35f);
                var m = a + new Vector3(lado * w * .5f, h * .22f, -w * .25f) + new Vector3(J(), J(), J()) * w * .2f;
                var f = m + new Vector3(lado * w * .35f + J() * w * .2f, h * .2f, -w * .2f);
                Galho(raiz, new List<Vector3> { a, m, f }, grosso, grosso * .15f, casca, i);
                // a twig off each branch
                Galho(raiz, new List<Vector3> { m, m + new Vector3(J() * w * .4f, h * .12f, J() * w * .4f) }, grosso * .45f, grosso * .08f, casca, i + 20);
            }
            // bark plates on the chest and arms
            for (int i = 0; i < (chefe ? 5 : 3); i++)
            {
                float x = J() * 1.2f, y = .35f + (float)rnd.NextDouble() * .4f;
                var a = L(x, y, .45f); var c = a + new Vector3(J() * w * .3f, h * .14f, .02f);
                Galho(raiz, new List<Vector3> { a, (a + c) * .5f + new Vector3(0, 0, w * .08f), c }, grosso * .8f, grosso * .5f, casca, i + 40);
            }
            // root tendrils from the feet into the ground (Breu-dark)
            for (int i = 0; i < (chefe ? 6 : 4); i++)
            {
                float ang = i / (chefe ? 6f : 4f) * Mathf.PI * 2 + J();
                var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                var a = L(0, .18f, 0) + dir * w * .35f;
                var f = baseLocal + dir * w * (1.3f + (float)rnd.NextDouble() * .6f) + Vector3.down * .05f;
                Galho(raiz, new List<Vector3> { a, Vector3.Lerp(a, f, .5f) + Vector3.up * h * .05f, f }, grosso * .7f, grosso * .1f, breu, i + 60);
            }
            // Bento: a crown of roots around his head
            if (bento)
                for (int i = 0; i < 7; i++)
                {
                    float ang = i / 7f * Mathf.PI * 2; var dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
                    var a = L(0, .9f, 0) + dir * w * .3f;
                    Galho(raiz, new List<Vector3> { a, a + dir * w * .25f + Vector3.up * h * .12f, a + dir * w * .2f + Vector3.up * h * .25f }, grosso * .6f, grosso * .1f, casca, i + 80);
                }
        }

        static void Galho(Transform pai, List<Vector3> pts, float r0, float r1, Material mat, int semente)
        {
            var go = Raizes.Raiz(pai, "Galho", pts, Mathf.Max(.015f, r0), Mathf.Max(.006f, r1), mat, false, semente);
            var mr = go.GetComponent<MeshRenderer>(); mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
