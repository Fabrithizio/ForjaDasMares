using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // A Mina de Cristal (Chapter 1, main mission 10 "Coração de Cristal", approved 05/12/2026).
    // An open-pit mine in the rocky hills northwest of the Estação: a crater cut in terraces, a spiral road down with
    // mine-cart rails, sheds and carts at the top, blue crystals in the walls, a gallery where the crystals went purple
    // (the Breu leaking in), and at the bottom the Colosso de Cristal guarding the last pure vein.
    // Only exit: southeast, back to the Estação. Compass: north = +Z, east = +X.
    public static class MinaDeCristal
    {
        public const string Cena = "Area_Mina";
        public static readonly EstacaoAntiga.Canto[] Cantos =
        {
            new EstacaoAntiga.Canto("Entrada da Mina", 64, -62, 10, NascenteDoRio.Tipo.Seguro, "Madeira velha e silêncio"),
            new EstacaoAntiga.Canto("Galpão dos Mineiros", 40, -74, 9, NascenteDoRio.Tipo.Calmo, "Ferramentas largadas na pressa"),
            new EstacaoAntiga.Canto("Vagonetes", 62, -22, 12, NascenteDoRio.Tipo.Perigo, "Carrinhos parados no meio do caminho"),
            new EstacaoAntiga.Canto("Bancada dos Cristais", 30, 30, 13, NascenteDoRio.Tipo.Perigo, "A parede inteira brilha"),
            new EstacaoAntiga.Canto("Poço Velho", -30, -62, 10, NascenteDoRio.Tipo.Perigo, "Um buraco sem fundo, tapado com tábuas"),
            new EstacaoAntiga.Canto("Galeria Roxa", -72, -12, 13, NascenteDoRio.Tipo.Perigo, "Aqui os cristais são roxos por dentro"),
            new EstacaoAntiga.Canto("Fundo da Mina", -20, 22, 15, NascenteDoRio.Tipo.Chefe, "Algo enorme brilha lá embaixo"),
            new EstacaoAntiga.Canto("Veio Puro", -40, 50, 6, NascenteDoRio.Tipo.Segredo, "Azul limpo. Nenhum roxo."),
            new EstacaoAntiga.Canto("Mirante da Cratera", 8, 90, 9, NascenteDoRio.Tipo.Calmo, "A mina inteira lá embaixo"),
        };

        // A crater ringed by rock; only the southeast stretch (the way in from the Estação) is low, with timber.
        public static readonly Vector2[] Contorno =
        {
            new Vector2(0, 108), new Vector2(48, 98), new Vector2(86, 72), new Vector2(106, 30), new Vector2(108, -20), new Vector2(98, -62), new Vector2(70, -92),
            new Vector2(28, -106), new Vector2(-20, -104), new Vector2(-62, -90), new Vector2(-94, -58), new Vector2(-108, -14), new Vector2(-104, 34), new Vector2(-84, 72), new Vector2(-46, 100),
        };
        public static EstacaoAntiga.Borda BordaDe(int i) => i == 5 ? EstacaoAntiga.Borda.Ruinas : EstacaoAntiga.Borda.Serra;
        public static float AoContorno(Vector2 p, out int trecho)
        {
            float best = float.MaxValue; trecho = 0; bool dentro = false; int n = Contorno.Length;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = Contorno[j], b = Contorno[i];
                if ((b.y > p.y) != (a.y > p.y) && p.x < (a.x - b.x) * (p.y - b.y) / (a.y - b.y) + b.x) dentro = !dentro;
                Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(.0001f, ab.sqrMagnitude));
                float d = Vector2.Distance(p, a + ab * t);
                if (d < best) { best = d; trecho = j; }
            }
            return dentro ? best : -best;
        }
        public static float AoContorno(Vector2 p) => AoContorno(p, out _);

        // The spiral road down (from the entrance to the bottom), and two side paths.
        public static readonly Vector2[][] Estradas =
        {
            new[] { new Vector2(110, -110), new Vector2(72, -72), new Vector2(56, -54), new Vector2(76, -16), new Vector2(62, 30), new Vector2(26, 62), new Vector2(-20, 64),
                    new Vector2(-56, 36), new Vector2(-52, 0), new Vector2(-28, 8), new Vector2(-20, 20) },
            new[] { new Vector2(26, 62), new Vector2(12, 86) },
            new[] { new Vector2(56, -54), new Vector2(20, -64), new Vector2(-28, -58) },
            new[] { new Vector2(-52, 0), new Vector2(-70, -10) },
            new[] { new Vector2(-20, 64), new Vector2(-38, 50) },
        };
        // Mine-cart rails along the upper part of the road.
        public static readonly Vector2[][] Trilhos =
        {
            new[] { new Vector2(44, -76), new Vector2(60, -60), new Vector2(80, -18), new Vector2(66, 28), new Vector2(34, 52) },
        };
        public static readonly Vector2 CentroDoPoco = new Vector2(-22, 16);
        public const float RaioDoPoco = 92, Fundura = 13;

        public static readonly Vector3 Chegada = new Vector3(66, .1f, -64);
        public static readonly Vector3 Chefe = new Vector3(-20, 0, 22);
        public static readonly Vector3 Veio = new Vector3(-40, 0, 50);

        public static readonly (string id, Vector3 onde, float raio, string texto)[] Pensamentos =
        {
            ("min_chegada", new Vector3(60, 0, -58), 10, "Cavaram a montanha inteira em degraus. E foram embora com tudo aberto."),
            ("min_galpao", new Vector3(40, 0, -74), 8, "Marmitas ainda em cima da mesa. Ninguém saiu daqui com calma."),
            ("min_galeria", new Vector3(-72, 0, -12), 12, "Esses cristais são roxos por dentro. Igual à parede da Fenda."),
            ("min_fundo", new Vector3(-20, 0, 22), 20, "Tem alguma coisa feita de cristal lá embaixo. E ela está acordada."),
            ("min_veio", new Vector3(-40, 0, 50), 7, "Esse é diferente. Azul limpo, sem nada roxo. Parece que está... respirando."),
            ("min_mirante", new Vector3(8, 0, 90), 9, "Daqui dá pra ver a Estação. E, mais longe, o mar."),
        };

        public static float ALinha(Vector2 p) { float best = float.MaxValue; foreach (var t in Trilhos) best = Mathf.Min(best, NascenteDoRio.Distancia(p, t)); return best; }
        public static float AEstrada(Vector2 p) { float best = ALinha(p); foreach (var e in Estradas) best = Mathf.Min(best, NascenteDoRio.Distancia(p, e)); return best; }
        public static EstacaoAntiga.Canto CantoEm(Vector2 p, EstacaoAntiga.Canto atual)
        {
            if (atual != null && Vector2.Distance(p, atual.centro) < atual.raio + 3) return atual;
            EstacaoAntiga.Canto best = null;
            foreach (var c in Cantos) if (Vector2.Distance(p, c.centro) < c.raio && (best == null || c.raio < best.raio)) best = c;
            return best;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single); }
        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == Cena && Object.FindFirstObjectByType<LugarDaMina>() == null) new GameObject("LugarDaMina").AddComponent<LugarDaMina>();
        }
    }

    public sealed class LugarDaMina : MonoBehaviour
    {
        static readonly Color Verde = new Color(.62f, 1f, .74f), Perigo = new Color(1f, .58f, .46f), Vermelho = new Color(1f, .36f, .3f),
            Antigo = new Color(.72f, .9f, 1f), Azul = new Color(.45f, .85f, 1f);
        RegionalWorld world; EstacaoAntiga.Canto atual;
        Text titulo, subtitulo; CanvasGroup faixa; float faixaTempo; bool chefeVisto;
        readonly List<WorldClickTarget> alvos = new List<WorldClickTarget>();
        GameObject veio;

        IEnumerator Start()
        {
            for (int i = 0; i < 300 && (world = FindFirstObjectByType<RegionalWorld>()) == null; i++) yield return null;
            while (world != null && world.Hero == null) yield return null;
            if (world == null) yield break;
            yield return null;
            Faixa();
            world.Enemies.Died += Morreu;
            if (Historia.Feito("m10_aceita") && !Historia.Feito("m10_chegou")) Historia.Marcar("m10_chegou");
            VeioPuro();
        }

        void OnDestroy()
        {
            if (world != null && world.Enemies != null) world.Enemies.Died -= Morreu;
            foreach (var a in alvos) if (a != null) WorldClickTarget.Extras.Remove(a);
        }

        void Update()
        {
            if (world == null || world.Hero == null || faixa == null) return;
            var hero = world.Hero.transform.position; var p = new Vector2(hero.x, hero.z);
            var canto = MinaDeCristal.CantoEm(p, atual);
            if (canto != atual) { atual = canto; if (canto != null) Mostrar(canto.nome, canto.aviso, Cor(canto.tipo)); }
            if (!chefeVisto && !Historia.Feito("m10_colosso") && (hero - MinaDeCristal.Chefe).sqrMagnitude < 24 * 24) { chefeVisto = true; Mostrar("Colosso de Cristal", "A mina cresceu um guarda", Vermelho, 3.2f); }
            Pensar(p);
            if (veio != null) { float s = 1 + Mathf.Sin(Time.time * 2.2f) * .06f; veio.transform.localScale = Vector3.one * s; }
            if (faixaTempo > 0)
            {
                faixaTempo -= Time.unscaledDeltaTime;
                faixa.alpha = Mathf.Clamp01(Mathf.Min((3.6f - faixaTempo) / .35f, faixaTempo / .7f));
            }
            else if (faixa.alpha > 0) faixa.alpha = 0;
        }

        static Color Cor(NascenteDoRio.Tipo t) =>
            t == NascenteDoRio.Tipo.Seguro ? Verde : t == NascenteDoRio.Tipo.Perigo ? Perigo : t == NascenteDoRio.Tipo.Chefe ? Vermelho : t == NascenteDoRio.Tipo.Segredo ? Antigo : RusticHudTheme.Gold;

        void Faixa()
        {
            var go = new GameObject("NomeDoCanto", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 450;
            var scaler = go.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            faixa = go.AddComponent<CanvasGroup>(); faixa.alpha = 0; faixa.interactable = false; faixa.blocksRaycasts = false;
            var root = (RectTransform)go.transform;
            titulo = RusticHudTheme.Label(root, "Titulo", new Vector2(.5f, 1), new Vector2(0, -150), new Vector2(1200, 70), "", 50, TextAnchor.MiddleCenter);
            titulo.fontStyle = FontStyle.Bold; titulo.raycastTarget = false;
            var o = titulo.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, .9f); o.effectDistance = new Vector2(2, -2);
            subtitulo = RusticHudTheme.Label(root, "Aviso", new Vector2(.5f, 1), new Vector2(0, -208), new Vector2(1200, 34), "", 22, TextAnchor.MiddleCenter);
            subtitulo.raycastTarget = false;
            var o2 = subtitulo.gameObject.AddComponent<Outline>(); o2.effectColor = new Color(0, 0, 0, .9f); o2.effectDistance = new Vector2(1, -1);
        }

        void Mostrar(string nome, string aviso, Color cor, float segundos = 3.6f)
        {
            if (titulo == null) return;
            titulo.text = nome.ToUpperInvariant(); titulo.color = cor;
            subtitulo.text = aviso ?? ""; subtitulo.color = Color.Lerp(cor, Color.white, .55f);
            faixaTempo = Mathf.Max(segundos, 1.2f);
        }

        void Ouro(int n) => world.GetComponent<RegionalInventory>()?.Service?.CollectRegionalGold(n);
        bool Heroi(Transform actor) => world != null && actor == world.Hero.transform;

        // ---------- The Colosso de Cristal (mini-boss of the bottom) ----------
        void Morreu(EnemyActor actor)
        {
            if (actor == null || actor.Profile == null || actor.Profile.kind != EnemyKind.Boss) return;
            StartCoroutine(ColossoCaiu(actor.transform.position));
        }
        IEnumerator ColossoCaiu(Vector3 where)
        {
            EfeitosDeHabilidade.Tremer(.6f);
            EfeitosDeHabilidade.Explosao(where + Vector3.up, 2.6f, Azul, 70);
            yield return new WaitForSeconds(.6f);
            if (Historia.Feito("m10_colosso")) yield break;
            Historia.Marcar("m10_colosso");
            Ouro(90);
            if (veio != null) veio.SetActive(!Historia.Feito("m10_cristal"));
            Mostrar("O fundo está livre", Historia.Feito("m10_aceita") ? "Ache o veio puro" : "", RusticHudTheme.Gold, 4f);
        }

        // ---------- The pure vein: a big clean crystal that pulses; you break off a piece ----------
        void VeioPuro()
        {
            var at = Chao(MinaDeCristal.Veio);
            var root = new GameObject("VeioPuro"); root.transform.position = at;
            veio = new GameObject("Cristal"); veio.transform.SetParent(root.transform, false);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(.55f, .9f, 1f)); mat.SetFloat("_Smoothness", .95f);
            mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor", new Color(.2f, .6f, 1f) * 1.6f);
            for (int i = 0; i < 5; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(veio.transform, false);
                float a = i * 72; var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                c.transform.localPosition = dir * (i == 0 ? 0 : .5f) + Vector3.up * (i == 0 ? 1.2f : .6f);
                c.transform.localRotation = Quaternion.Euler(i == 0 ? 0 : 25, a, i == 0 ? 45 : 0);
                c.transform.localScale = i == 0 ? new Vector3(.7f, 2.4f, .7f) : new Vector3(.4f, 1.3f, .4f);
                c.GetComponent<Renderer>().sharedMaterial = mat;
            }
            var luz = new GameObject("Luz").AddComponent<Light>(); luz.transform.SetParent(root.transform, false); luz.transform.localPosition = Vector3.up * 2;
            luz.type = LightType.Point; luz.color = Azul; luz.range = 10; luz.intensity = 2.2f; luz.shadows = LightShadows.None;
            var col = root.AddComponent<CapsuleCollider>(); col.radius = .9f; col.height = 2.6f; col.center = Vector3.up * 1.3f; root.layer = 9;
            var t = root.AddComponent<WorldClickTarget>(); t.Configure("Tirar um pedaço do cristal", 3f);
            WorldClickTarget.Extras.Add(t); alvos.Add(t);
            t.Interacting += actor => { if (Heroi(actor)) PegarCristal(); };
            veio.SetActive(!Historia.Feito("m10_cristal"));
        }

        void PegarCristal()
        {
            if (Historia.Feito("m10_cristal")) { AvisoNaTela.Mostrar("Já tirei o que precisava. O resto fica com a mina.", 3); return; }
            if (!Historia.Feito("m10_colosso")) { Mostrar("Veio Puro", "O Colosso não deixa ninguém chegar perto.", Vermelho, 3f); return; }
            if (!Historia.Feito("m10_aceita")) { AvisoNaTela.Mostrar("Bonito. Mas não sei o que faria com isso. Ainda.", 3); return; }
            if (!Recursos.Ganhar(Recursos.CristalPuro, 1, Chao(MinaDeCristal.Veio))) return;
            Historia.Marcar("m10_cristal");
            EfeitosDeHabilidade.Explosao(Chao(MinaDeCristal.Veio) + Vector3.up * 1.4f, 1.2f, Azul, 30);
            AvisoNaTela.Mostrar("Quente. Um cristal não devia ser quente. Ele pulsa na mão, devagar, como coração.", 5);
            Mostrar("Coração de Cristal", "Leve o cristal à Raiz-Mãe da Estação", Saque.Principal, 4f);
        }

        float pensarAte;
        void Pensar(Vector2 p)
        {
            if (Time.time < pensarAte) return;
            pensarAte = Time.time + .5f;
            foreach (var t in MinaDeCristal.Pensamentos)
                if (!Pensamentos.Teve(t.id) && (p - new Vector2(t.onde.x, t.onde.z)).sqrMagnitude < t.raio * t.raio) { Pensamentos.Pensar(t.id, t.texto); break; }
        }

        static Vector3 Chao(Vector3 p)
        {
            if (Physics.Raycast(new Vector3(p.x, 60, p.z), Vector3.down, out var hit, 120, 1 << 8, QueryTriggerInteraction.Ignore)) return hit.point;
            return p;
        }
    }
}
