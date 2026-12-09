using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // A Vila da Foz (the second city of Chapter 1; main mission 11 "Quem Levou o Sino", approved 05/12/2026).
    // A fishing village where the river meets the sea: the square with the Raiz-Mãe and the protecting crystal, the
    // tavern, the little market, fishermen's houses, the docks going out into the sea, and far to the southeast, on an
    // islet among wrecks, the lighthouse whose warm light lies. A city: no fighting here.
    // Exits: northwest (Trilhos, where the railway ends), northeast (Gruta), southwest along the beach (Costa) and east
    // along the coastal rocks (Cemitério de Navios). Compass: north = +Z, east = +X.
    public static class VilaDaFoz
    {
        public const string Cena = "Area_Foz";
        public static readonly EstacaoAntiga.Canto[] Cantos =
        {
            new EstacaoAntiga.Canto("Praça da Raiz", 0, -6, 14, NascenteDoRio.Tipo.Seguro, "O cristal guarda a vila"),
            new EstacaoAntiga.Canto("Pontes de Raiz", 24, -40, 10, NascenteDoRio.Tipo.Seguro, "Pontes de raiz vazias demais para um dia de sol"),
            new EstacaoAntiga.Canto("Taverna da Seiva", -30, 0, 8, NascenteDoRio.Tipo.Seguro, "Cheiro de pão de raiz"),
            new EstacaoAntiga.Canto("Feira", 18, 12, 9, NascenteDoRio.Tipo.Seguro, "Pouca seiva à venda"),
            new EstacaoAntiga.Canto("Mirante da Raiz Oca", 70, -22, 8, NascenteDoRio.Tipo.Calmo, "Lá longe, a luz da Raiz Oca"),
            new EstacaoAntiga.Canto("Fim da Linha", -72, 48, 9, NascenteDoRio.Tipo.Calmo, "Onde os trilhos acabam"),
        };

        public enum Borda { Mata, Rochas, Mar }
        public static readonly Vector2[] Contorno =
        {
            new Vector2(-100, 70), new Vector2(-50, 86), new Vector2(0, 84), new Vector2(50, 82), new Vector2(92, 60), new Vector2(104, 20), new Vector2(100, -8),
            new Vector2(76, -34), new Vector2(40, -50), new Vector2(0, -56), new Vector2(-40, -52), new Vector2(-80, -60), new Vector2(-104, -30), new Vector2(-108, 20),
        };
        public static Borda BordaDe(int i) => i < 5 ? Borda.Mata : i < 7 ? Borda.Rochas : i < 12 ? Borda.Mar : Borda.Mata;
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

        // Streets: from each exit to the square, and down to the docks.
        public static readonly Vector2[][] Estradas =
        {
            new[] { new Vector2(-120, 80), new Vector2(-88, 64), new Vector2(-60, 40), new Vector2(-30, 16), new Vector2(-6, 2) },
            new[] { new Vector2(90, 90), new Vector2(68, 68), new Vector2(40, 40), new Vector2(14, 12), new Vector2(4, 0) },
            new[] { new Vector2(-110, -60), new Vector2(-82, -50), new Vector2(-50, -36), new Vector2(-20, -20), new Vector2(-6, -12) },
            new[] { new Vector2(120, 6), new Vector2(96, 6), new Vector2(70, -6), new Vector2(40, -16), new Vector2(10, -14) },
            new[] { new Vector2(6, -16), new Vector2(18, -30), new Vector2(24, -42) },
        };
        // The railway from the Trilhos ends here, at a buffer stop.
        public static readonly Vector2[][] Trilhos = { new[] { new Vector2(-130, 96), new Vector2(-100, 74), new Vector2(-76, 52) } };

        public static readonly Vector3 Chegada = new Vector3(-6, .1f, 4);
        public static readonly Vector2 Farol = new Vector2(150, -140);
        public static readonly Vector3 Ivo = new Vector3(20, 0, -36);
        public static readonly Vector3 Marta = new Vector3(-26, 0, -5);
        public static readonly Vector3 Tito = new Vector3(68, 0, -18);

        public static readonly (string id, Vector3 onde, float raio, string texto)[] Pensamentos =
        {
            ("foz_chegada", new Vector3(-60, 0, 40), 12, "Cheiro de seiva e de terra molhada. Casas inteiras em cima de raízes. Do lado de lá, a minha vila também tinha uma árvore velha. Bem menor que estas."),
            ("foz_cais", new Vector3(24, 0, -40), 9, "Os baldes de seiva estão todos pendurados, vazios. Num dia bonito assim, ninguém saiu pra colher."),
            ("foz_farol", new Vector3(70, 0, -22), 9, "Aquela luz lá longe, no alto da raiz morta, é bonita. Quente. Dá vontade de ir na direção dela. ...Estranho pensar isso."),
            ("foz_linha", new Vector3(-72, 0, 48), 8, "As marcas de arrasto terminam aqui, no fim da linha. Depois, só pegadas enormes indo pro charco."),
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
            if (scene.name == Cena && Object.FindFirstObjectByType<LugarDaFoz>() == null) new GameObject("LugarDaFoz").AddComponent<LugarDaFoz>();
        }
    }

    public sealed class LugarDaFoz : MonoBehaviour
    {
        static readonly Color Verde = new Color(.62f, 1f, .74f), Cobre = new Color(.85f, .62f, .4f);
        RegionalWorld world; EstacaoAntiga.Canto atual;
        Text titulo, subtitulo; CanvasGroup faixa; float faixaTempo;
        readonly List<WorldClickTarget> alvos = new List<WorldClickTarget>();
        readonly Dictionary<string, TextMesh> sinais = new Dictionary<string, TextMesh>();
        readonly Dictionary<string, GameObject> corpos = new Dictionary<string, GameObject>();
        Light luzDoFarol;

        IEnumerator Start()
        {
            for (int i = 0; i < 300 && (world = FindFirstObjectByType<RegionalWorld>()) == null; i++) yield return null;
            while (world != null && world.Hero == null) yield return null;
            if (world == null) yield break;
            yield return null;
            Faixa();
            if (Historia.Feito("m11_aceita") && !Historia.Feito("m11_chegou")) Historia.Marcar("m11_chegou");
            Pessoa("Ivo", VilaDaFoz.Ivo, FalarComIvo);
            Pessoa("Marta", VilaDaFoz.Marta, FalarComMarta);
            Pessoa("Tito", VilaDaFoz.Tito, FalarComTito);
            var farol = GameObject.Find("FarolDistante");
            if (farol != null)
            {
                luzDoFarol = new GameObject("LuzDoFarol").AddComponent<Light>(); luzDoFarol.transform.SetParent(farol.transform, false);
                luzDoFarol.transform.position = farol.transform.position + Vector3.up * 13; luzDoFarol.type = LightType.Point;
                luzDoFarol.color = new Color(1f, .7f, .35f); luzDoFarol.range = 40; luzDoFarol.shadows = LightShadows.None;
            }
        }

        void OnDestroy() { foreach (var a in alvos) if (a != null) WorldClickTarget.Extras.Remove(a); }

        void Update()
        {
            if (luzDoFarol != null) luzDoFarol.intensity = 3 + Mathf.Sin(Time.time * .9f) * 1.5f;
            if (world == null || world.Hero == null || faixa == null) return;
            var hero = world.Hero.transform.position; var p = new Vector2(hero.x, hero.z);
            var canto = VilaDaFoz.CantoEm(p, atual);
            if (canto != atual) { atual = canto; if (canto != null) Mostrar(canto.nome, canto.aviso, canto.tipo == NascenteDoRio.Tipo.Seguro ? Verde : RusticHudTheme.Gold); }
            Pensar(p);
            if (faixaTempo > 0)
            {
                faixaTempo -= Time.unscaledDeltaTime;
                faixa.alpha = Mathf.Clamp01(Mathf.Min((3.6f - faixaTempo) / .35f, faixaTempo / .7f));
            }
            else if (faixa.alpha > 0) faixa.alpha = 0;
        }

        float sinaisAte;
        void LateUpdate()
        {
            if (Time.unscaledTime > sinaisAte) { sinaisAte = Time.unscaledTime + 2; AtualizarSinais(); }
            var cam = Camera.main;
            foreach (var s in sinais.Values) if (s != null && cam != null) s.transform.rotation = cam.transform.rotation;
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
        bool Heroi(Transform actor) => world != null && actor == world.Hero.transform;

        void Pessoa(string nome, Vector3 onde, System.Action falar)
        {
            if (!corpos.TryGetValue(nome, out var corpo) || corpo == null) corpos[nome] = corpo = GameObject.Find("NPC_" + nome);
            if (corpo == null)
            {
                corpos[nome] = corpo = GameObject.CreatePrimitive(PrimitiveType.Capsule); corpo.name = "NPC_" + nome;
                corpo.transform.position = Chao(onde) + Vector3.up; Destroy(corpo.GetComponent<Collider>());
            }
            var alvo = new GameObject("Falar_" + nome); alvo.transform.position = Chao(onde);
            var col = alvo.AddComponent<CapsuleCollider>(); col.radius = .6f; col.height = 2; col.center = Vector3.up; WorldClickTarget.Atravessavel(col);
            var t = alvo.AddComponent<WorldClickTarget>(); t.Configure("Falar com " + nome, 3f);
            t.Interacting += actor => { if (Heroi(actor) && !ConversaDeCampo.Aberta) falar(); };
            WorldClickTarget.Extras.Add(t); alvos.Add(t);
            var sinal = new GameObject("Sinal").AddComponent<TextMesh>(); sinal.transform.position = Chao(onde) + Vector3.up * 2.6f;
            sinal.fontSize = 80; sinal.characterSize = .06f; sinal.anchor = TextAnchor.MiddleCenter; sinal.fontStyle = FontStyle.Bold;
            sinais[nome] = sinal; AtualizarSinais();
        }
        void AtualizarSinais()
        {
            if (sinais.TryGetValue("Ivo", out var i) && i != null) { i.text = Historia.Feito("m11_aceita") && !Historia.Feito("m11_feita") ? "!" : ""; i.color = Saque.Principal; }
        }

        // Ivo: old fisherman, grumpy, honest, superstitious about the lighthouse.
        void FalarComIvo()
        {
            string eu = ConversaDeCampo.Eu;
            if (Historia.Feito("m11_aceita") && !Historia.Feito("m11_feita"))
            {
                ConversaDeCampo.Abrir(() =>
                {
                    Ouro(80); Historia.Marcar("m11_feita"); Historia.Marcar("m12_aceita"); AtualizarSinais();
                    AvisoNaTela.Mostrar("Missão concluída: Quem Levou o Sino · +80 de ouro", 4);
                    Mostrar("Os Enraizados do Charco", "Nova missão · o Capataz Enraizado, no Charco (sudoeste)", Saque.Principal, 3.8f);
                },
                    ("Ivo", "Sino? (cospe no chão) Não fala essa palavra alto aqui, não."),
                    (eu, "Alguém arrastou um sino pela linha até o Mangue. Você viu?"),
                    ("Ivo", "Vi. Eu e mais ninguém, porque só eu estava acordado. Faz umas semanas."),
                    ("Ivo", "Um homem do tamanho de uma porta de igreja. Pele que nem casca, rachada, com galho saindo dos ombros. O sino nas costas, preso com raiz."),
                    ("Ivo", "Desceu pelo charco, andando no meio do Breu como se fosse água rasa. Foi pra Raiz Oca, lá longe, no meio do Emaranhado."),
                    ("Ivo", "Desde então, toda noite, o sino toca lá. Três vezes. E aquela luz chama quem olha... direto pro Emaranhado. Quem vai, não volta."),
                    (eu, "Como eu chego na Raiz Oca?"),
                    ("Ivo", "Tem um caminho de raízes pelo Emaranhado, a leste. Só se abre quando o Breu recua."),
                    ("Ivo", "Só que o Breu não recua mais. Os Enraizados seguram ele. O capataz deles fica no tronco caído do Charco, a sudoeste."),
                    ("Ivo", "Derruba o capataz e o Breu recua. Aí você vai até a Raiz Oca. E se voltar de lá, eu te pago uma sopa."));
                return;
            }
            if (Historia.Feito("m12_feita")) { ConversaDeCampo.Abrir(null, ("Ivo", "O Breu recuou! O caminho de raízes se abriu, a leste. ...Vai lá, então. Eu fico aqui torcendo. De longe.")); return; }
            if (Historia.Feito("m11_feita")) { ConversaDeCampo.Abrir(null, ("Ivo", "O capataz dos Enraizados fica no tronco caído do Charco. Saída sudoeste.")); return; }
            ConversaDeCampo.Abrir(null, ("Ivo", "Hoje não tem seiva. Volta amanhã. Ou depois. Ou quando aquela luz lá longe apagar."));
        }

        // Marta: runs the tavern; hears everything, tells it with gusto.
        void FalarComMarta()
        {
            if (Historia.Feito("m12_aceita") && !Historia.Feito("m12_feita"))
            { ConversaDeCampo.Abrir(null, ("Marta", "O Ivo te mandou atrás do capataz do Charco? Aquele velho... Leva uma poção a mais. Eu cobro depois.")); return; }
            ConversaDeCampo.Abrir(null,
                ("Marta", "Bem-vindo à Taverna da Seiva! Pão de raiz tem. Seiva fresca... faz tempo que não."),
                ("Marta", "Desde que aquele sino começou a tocar na Raiz Oca, ninguém sai pra colher. Quem saiu, não voltou."),
                ("Marta", "A Raiz-Mãe da praça ainda funciona, graças à teia. Toca nela que ela guarda você."));
        }

        // Tito: a boy who watches the lighthouse every night from the lookout.
        void FalarComTito()
        {
            ConversaDeCampo.Abrir(null,
                ("Tito", "Você também veio ver a luz? Eu venho todo dia. Ela é bonita, né?"),
                ("Tito", "Minha mãe diz pra eu não olhar muito. Que quem olha demais vai andando pra ela e não volta."),
                ("Tito", "(baixinho) Às vezes eu conto as badaladas. Sempre três. Nunca quatro."));
        }

        float pensarAte;
        void Pensar(Vector2 p)
        {
            if (Time.time < pensarAte) return;
            pensarAte = Time.time + .5f;
            foreach (var t in VilaDaFoz.Pensamentos)
                if (!Pensamentos.Teve(t.id) && (p - new Vector2(t.onde.x, t.onde.z)).sqrMagnitude < t.raio * t.raio) { Pensamentos.Pensar(t.id, t.texto); break; }
        }
        static Vector3 Chao(Vector3 p)
        {
            if (Physics.Raycast(new Vector3(p.x, 60, p.z), Vector3.down, out var hit, 120, 1 << 8, QueryTriggerInteraction.Ignore)) return hit.point;
            return p;
        }
    }
}
