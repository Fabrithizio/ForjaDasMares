using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // A Costa dos Naufrágios (Chapter 1, main mission 12 "A Maré dos Afogados", approved 05/12/2026).
    // A long beach southwest of the Foz under grey cliffs: overturned boats, bones in the sand, wreckage, a sea cave,
    // and at the west end a great ship thrown on the beach where the Capitão Afogado commands the drowned and holds the
    // tide high. Beating him lowers the tide (the stone path to the lighthouse appears in the Cemitério de Navios).
    // The fifth bell of the Cinco Sinos (with a shell) is carved on a rock here. Only exit: northeast, to the Foz.
    public static class CostaDosNaufragios
    {
        public const string Cena = "Area_Costa";
        public static readonly EstacaoAntiga.Canto[] Cantos =
        {
            new EstacaoAntiga.Canto("Beira do Charco", 96, 52, 10, NascenteDoRio.Tipo.Seguro, "Lama fria, céu baixo"),
            new EstacaoAntiga.Canto("Arcos de Raiz", 50, 34, 11, NascenteDoRio.Tipo.Calmo, "Raízes curvadas como portas"),
            new EstacaoAntiga.Canto("Ossos na Lama", 0, 24, 12, NascenteDoRio.Tipo.Perigo, "O Breu devolveu o que não quis"),
            new EstacaoAntiga.Canto("Toca do Breu", -40, 46, 10, NascenteDoRio.Tipo.Perigo, "O escuro entra e sai, respirando"),
            new EstacaoAntiga.Canto("Raízes Afogadas", -20, 0, 13, NascenteDoRio.Tipo.Perigo, "Cem raízes podres no Breu"),
            new EstacaoAntiga.Canto("Tronco Caído", -92, 10, 16, NascenteDoRio.Tipo.Chefe, "O capataz não larga o tronco"),
            new EstacaoAntiga.Canto("Pedra da Casca", 30, 52, 6, NascenteDoRio.Tipo.Segredo, "Uma pedra lisa, gravada"),
        };

        public static readonly Vector2[] Contorno =
        {
            new Vector2(-130, 40), new Vector2(-80, 70), new Vector2(-20, 66), new Vector2(40, 74), new Vector2(96, 84), new Vector2(124, 60), new Vector2(120, 20),
            new Vector2(80, -6), new Vector2(30, -20), new Vector2(-20, -30), new Vector2(-70, -40), new Vector2(-120, -30), new Vector2(-140, 0),
        };
        public static VilaDaFoz.Borda BordaDe(int i) => i < 4 ? VilaDaFoz.Borda.Rochas : i < 6 ? VilaDaFoz.Borda.Mata : i < 11 ? VilaDaFoz.Borda.Mar : VilaDaFoz.Borda.Rochas;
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

        // A path along the beach, from the Foz to the great ship.
        public static readonly Vector2[][] Estradas =
        {
            new[] { new Vector2(140, 80), new Vector2(110, 64), new Vector2(84, 46), new Vector2(50, 40), new Vector2(10, 34), new Vector2(-30, 30), new Vector2(-66, 22), new Vector2(-80, 14) },
        };
        public static readonly Vector2[][] Trilhos = new Vector2[0][];

        public static readonly Vector3 Chegada = new Vector3(98, .1f, 54);
        public static readonly Vector3 Chefe = new Vector3(-78, 0, 14);
        public static readonly Vector3 SinoDaConcha = new Vector3(30, 0, 52);

        public static readonly (string id, Vector3 onde, float raio, string texto)[] Pensamentos =
        {
            ("cos_chegada", new Vector3(92, 0, 50), 10, "A água do charco é de outra cor. Roxa por baixo, como se o Breu estivesse no fundo."),
            ("cos_barcos", new Vector3(50, 0, 34), 10, "Raízes curvadas feito portas. Dá pra se esconder debaixo de uma dessas, se precisar."),
            ("cos_ossos", new Vector3(0, 0, 24), 11, "Ossos. Muitos. Ninguém enterrou essa gente. O Breu engoliu e depois cuspiu."),
            ("cos_sino", SinoDaConcha + new Vector3(0, 0, -3), 5, "O sino de novo. Agora com um pedaço de casca do lado. Semente, engrenagem, cristal, casca... Falta um."),
            ("cos_navio", new Vector3(-70, 0, 16), 14, "Um tronco enorme caído no charco. E alguém em cima dele, olhando pro Breu. Esperando."),
        };

        public static float ALinha(Vector2 p) => float.MaxValue;
        public static float AEstrada(Vector2 p) { float best = float.MaxValue; foreach (var e in Estradas) best = Mathf.Min(best, NascenteDoRio.Distancia(p, e)); return best; }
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
            if (scene.name == Cena && Object.FindFirstObjectByType<LugarDaCosta>() == null) new GameObject("LugarDaCosta").AddComponent<LugarDaCosta>();
        }
    }

    public sealed class LugarDaCosta : MonoBehaviour
    {
        static readonly Color Verde = new Color(.62f, 1f, .74f), Perigo = new Color(1f, .58f, .46f), Vermelho = new Color(1f, .36f, .3f), Antigo = new Color(.72f, .9f, 1f);
        RegionalWorld world; EstacaoAntiga.Canto atual;
        Text titulo, subtitulo; CanvasGroup faixa; float faixaTempo; bool chefeVisto;
        Transform mar; float marAlvo, marY;

        IEnumerator Start()
        {
            for (int i = 0; i < 300 && (world = FindFirstObjectByType<RegionalWorld>()) == null; i++) yield return null;
            while (world != null && world.Hero == null) yield return null;
            if (world == null) yield break;
            yield return null;
            Faixa();
            world.Enemies.Died += Morreu;
            if (Historia.Feito("m12_aceita") && !Historia.Feito("m12_chegou")) Historia.Marcar("m12_chegou");
            var agua = GameObject.Find("Rio");
            if (agua != null) { mar = agua.transform; marY = mar.position.y; marAlvo = Historia.Feito("m12_feita") ? marY - .6f : marY; mar.position = new Vector3(mar.position.x, marAlvo, mar.position.z); }
            SinoNaPedra();
        }
        void OnDestroy() { if (world != null && world.Enemies != null) world.Enemies.Died -= Morreu; }

        void Update()
        {
            if (mar != null && Mathf.Abs(mar.position.y - marAlvo) > .001f) mar.position = Vector3.MoveTowards(mar.position, new Vector3(mar.position.x, marAlvo, mar.position.z), Time.deltaTime * .15f);
            if (world == null || world.Hero == null || faixa == null) return;
            var hero = world.Hero.transform.position; var p = new Vector2(hero.x, hero.z);
            var canto = CostaDosNaufragios.CantoEm(p, atual);
            if (canto != atual) { atual = canto; if (canto != null) Mostrar(canto.nome, canto.aviso, canto.tipo == NascenteDoRio.Tipo.Seguro ? Verde : canto.tipo == NascenteDoRio.Tipo.Perigo ? Perigo : canto.tipo == NascenteDoRio.Tipo.Chefe ? Vermelho : canto.tipo == NascenteDoRio.Tipo.Segredo ? Antigo : RusticHudTheme.Gold); }
            if (!chefeVisto && !Historia.Feito("m12_capitao") && (hero - CostaDosNaufragios.Chefe).sqrMagnitude < 24 * 24) { chefeVisto = true; Mostrar("Capataz Enraizado", "Voltou do Poço · agora ele segura o Breu", Vermelho, 3.4f); }
            Pensar(p);
            if (faixaTempo > 0)
            {
                faixaTempo -= Time.unscaledDeltaTime;
                faixa.alpha = Mathf.Clamp01(Mathf.Min((3.6f - faixaTempo) / .35f, faixaTempo / .7f));
            }
            else if (faixa.alpha > 0) faixa.alpha = 0;
        }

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

        // The Capitão Afogado falls: the tide goes down (the path to the lighthouse opens in the Cemitério).
        void Morreu(EnemyActor actor)
        {
            if (actor == null || actor.Profile == null || actor.Profile.kind != EnemyKind.Boss) return;
            StartCoroutine(CapitaoCaiu(actor.transform.position));
        }
        IEnumerator CapitaoCaiu(Vector3 where)
        {
            EfeitosDeHabilidade.Tremer(.7f);
            EfeitosDeHabilidade.Explosao(where + Vector3.up, 2.6f, new Color(.4f, .25f, .6f), 70);
            yield return new WaitForSeconds(.8f);
            if (Historia.Feito("m12_capitao")) yield break;
            Historia.Marcar("m12_capitao");
            if (!Historia.Feito("m12_aceita")) { Mostrar("O capataz caiu", "O Breu continua alto... por enquanto", RusticHudTheme.Gold, 3.5f); yield break; }
            Historia.Marcar("m12_feita"); Historia.Marcar("m13_aceita");
            Ouro(100);
            if (mar != null) marAlvo = marY - .6f;
            AvisoNaTela.Mostrar("O Breu começa a recuar. Devagar, como quem solta a respiração depois de muito tempo.", 5);
            yield return new WaitForSeconds(5.2f);
            Mostrar("O Breu recuou", "Missão concluída · +100 de ouro", Saque.Principal, 3.6f);
            yield return new WaitForSeconds(3.8f);
            Mostrar("A Raiz Oca", "Nova missão · o caminho de raízes até a Raiz Oca (Emaranhado)", Saque.Principal, 4f);
        }

        // The fifth bell of the Cinco Sinos: a bell with a shell, carved on a flat rock (the builder puts the rock).
        void SinoNaPedra()
        {
            var at = Chao(CostaDosNaufragios.SinoDaConcha);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = "SinoDaConcha";
            q.transform.SetPositionAndRotation(at + new Vector3(0, 1.3f, -.62f), Quaternion.identity); q.transform.localScale = new Vector3(1.1f, 1.1f, 1);
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false); var px = new Color32[64 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float u = (x - 24) / 14f, v = (y - 34) / 20f;
                    bool sino = v > -1 && v < 1 && Mathf.Abs(u) < .45f + .55f * (1 - (v + 1) / 2) * (1 - (v + 1) / 2) + (v < -.75f ? .35f : 0);
                    float sx = x - 50, sy = y - 28, r = Mathf.Sqrt(sx * sx + sy * sy), ang = Mathf.Atan2(sy, sx);
                    bool concha = sy >= 0 && r < 9 && (r > 7 || Mathf.Abs(Mathf.Repeat(ang, .55f) - .27f) < .07f);
                    px[y * 64 + x] = sino || concha ? new Color32(40, 36, 34, 255) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px); tex.Apply();
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.SetTexture("_BaseMap", tex);
            mat.SetFloat("_AlphaClip", 1); mat.SetFloat("_Cutoff", .5f); mat.EnableKeyword("_ALPHATEST_ON");
            q.GetComponent<Renderer>().sharedMaterial = mat;
        }

        float pensarAte;
        void Pensar(Vector2 p)
        {
            if (Time.time < pensarAte) return;
            pensarAte = Time.time + .5f;
            foreach (var t in CostaDosNaufragios.Pensamentos)
                if (!Pensamentos.Teve(t.id) && (p - new Vector2(t.onde.x, t.onde.z)).sqrMagnitude < t.raio * t.raio) { Pensamentos.Pensar(t.id, t.texto); break; }
        }
        static Vector3 Chao(Vector3 p)
        {
            if (Physics.Raycast(new Vector3(p.x, 60, p.z), Vector3.down, out var hit, 120, 1 << 8, QueryTriggerInteraction.Ignore)) return hit.point;
            return p;
        }
    }
}
