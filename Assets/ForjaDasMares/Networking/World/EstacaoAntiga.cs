using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // A Estação Antiga (Chapter 1, main mission 9 "A Estação Muda", approved 05/12/2026 in claude/ato1-roteiro-proposta.md).
    // The plan of the place, shared by the menu that builds it (Forja/Mundo/Montar a Estação Antiga) and by the game.
    // From the world map: the stone station sits where the railway coming up from the Trilhos (southeast) bends north
    // toward the Mina (northwest). Forest to the east (Bosque Luzente), rocky hills to the north, the red canyon of the
    // Planalto to the west and south (the Desfiladeiro, closed by fallen rocks). The Liga patrol holds the platform;
    // the Vigia da Estação, taken by the Breu, guards the yard of the dead Raiz-Mãe. Its bell is gone.
    // Compass: north = +Z, east = +X.
    public static class EstacaoAntiga
    {
        public const string Cena = "Area_EstacaoAntiga";
        public sealed class Canto
        {
            public readonly string nome, aviso; public readonly Vector2 centro; public readonly float raio; public readonly NascenteDoRio.Tipo tipo;
            public Canto(string n, float x, float z, float r, NascenteDoRio.Tipo t, string a) { nome = n; centro = new Vector2(x, z); raio = r; tipo = t; aviso = a; }
        }
        public static readonly Canto[] Cantos =
        {
            new Canto("Plataforma da Liga", 29, -4, 12, NascenteDoRio.Tipo.Seguro, "Lugar calmo · a patrulha está aqui"),
            new Canto("Pátio da Raiz", -10, 30, 16, NascenteDoRio.Tipo.Chefe, "Uma Raiz-Mãe apagada"),
            new Canto("Torre do Sino", -34, 44, 6, NascenteDoRio.Tipo.Calmo, "Uma torre sem sino"),
            new Canto("Cemitério de Locomotivas", 66, -72, 15, NascenteDoRio.Tipo.Perigo, "Ferro frio e fornalhas acesas"),
            new Canto("Armazém Desabado", -56, -30, 13, NascenteDoRio.Tipo.Perigo, "Caixas, ratos e coisa pior"),
            new Canto("Bilheteria", 8, -30, 7, NascenteDoRio.Tipo.Segredo, "Ninguém compra passagem há cem anos"),
            new Canto("Mirante do Desfiladeiro", -108, 8, 9, NascenteDoRio.Tipo.Calmo, "Pedras caídas fecham o caminho"),
            new Canto("Trilha da Mina", -76, 70, 12, NascenteDoRio.Tipo.Perigo, "Brilho de cristal no barranco"),
            new Canto("Borda da Mata", 90, 30, 15, NascenteDoRio.Tipo.Perigo, "O Bosque começa aqui"),
            new Canto("Pedreira", -20, -64, 12, NascenteDoRio.Tipo.Perigo, "Pedra cortada e largada"),
            new Canto("Fonte Seca", -60, 30, 8, NascenteDoRio.Tipo.Calmo, "Água nenhuma há muito tempo"),
        };

        // The outline (from the world map), clockwise from the northwest, and what each stretch is.
        public enum Borda { Serra, Mata, Ruinas, Penhasco }
        public static readonly Vector2[] Contorno =
        {
            new Vector2(-118, 112), new Vector2(-80, 128), new Vector2(-36, 122), new Vector2(10, 128), new Vector2(58, 120), new Vector2(100, 102), new Vector2(124, 62),
            new Vector2(132, 10), new Vector2(128, -40), new Vector2(122, -92), new Vector2(100, -120), new Vector2(60, -112), new Vector2(20, -96), new Vector2(-24, -92),
            new Vector2(-64, -80), new Vector2(-104, -56), new Vector2(-130, -14), new Vector2(-134, 34), new Vector2(-128, 80),
        };
        public static Borda BordaDe(int i) => i < 2 ? Borda.Serra : i < 8 ? Borda.Mata : i < 11 ? Borda.Ruinas : i < 18 ? Borda.Penhasco : Borda.Serra;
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

        // The railway: up from the Trilhos (southeast), past the platform, bending northwest to the Mina; and the branch
        // to the locomotive graveyard. Both go on past the edge.
        public static readonly Vector2[][] Trilhos =
        {
            new[] { new Vector2(150, -130), new Vector2(118, -100), new Vector2(88, -74), new Vector2(58, -46), new Vector2(38, -20), new Vector2(37, 10),
                    new Vector2(30, 40), new Vector2(8, 66), new Vector2(-30, 80), new Vector2(-70, 92), new Vector2(-104, 106), new Vector2(-150, 136) },
            new[] { new Vector2(58, -46), new Vector2(66, -60), new Vector2(70, -80) },
        };
        // Paths: platform → yard of the Raiz, the road to the Bosque (northeast) and the old road west to the canyon.
        public static readonly Vector2[][] Estradas =
        {
            new[] { new Vector2(30, -4), new Vector2(12, 14), new Vector2(-8, 22) },
            new[] { new Vector2(34, 6), new Vector2(56, 34), new Vector2(84, 68), new Vector2(104, 92), new Vector2(124, 118) },
            new[] { new Vector2(-10, 14), new Vector2(-40, 8), new Vector2(-70, 6), new Vector2(-104, 8), new Vector2(-150, 12) },
            new[] { new Vector2(30, -14), new Vector2(14, -26) },
        };

        public static readonly Vector3 Chegada = new Vector3(98, .1f, -82);
        public static readonly Vector3 Chefe = new Vector3(-10, 0, 24);
        public static readonly Vector3 Raiz = new Vector3(-10, 0, 36);
        public static readonly Vector3 Duarte = new Vector3(31, 0, -8);
        public static readonly Vector3 Nara = new Vector3(27, 0, 6);
        public static readonly Vector3[] Soldados = { new Vector3(26, 0, -14), new Vector3(33, 0, 2) };
        // The wall of the yard with the old mural (the bells ringing, smallest to biggest: the order of the Cinco Sinos).
        public static readonly Vector3 Mural = new Vector3(-26, 0, 32);
        // Third bell of the Cinco Sinos: painted on the ticket office, with a crystal beside it.
        public static readonly Vector3 SinoDaBilheteria = new Vector3(6.1f, 0, -32.85f);
        // The drag marks of something heavy going down the line, southeast (the bell: toward the Foz, mission 11).
        public static readonly Vector3 Arrasto = new Vector3(48, 0, -34);

        // ---- Side missions (approved 06/12/2026) ----
        // "Fogo para a Patrulha" (Duarte): the coal tender in the locomotive graveyard, guarded by the Foguista Tomado.
        public static readonly Vector3 Carvao = new Vector3(74, 0, -69);
        // "Os Passageiros do Último Trem" (found): the ticket book in the ticket office and three tickets around the station.
        public static readonly Vector3 Livro = new Vector3(8, 0, -29);
        public static readonly Vector3[] Bilhetes = { new Vector3(30, 0, -21.5f), new Vector3(-50, 0, -26), new Vector3(-31.5f, 0, 40.5f) };
        public const string TextoDoLivro = "Livro de passagens · última página.\n\n\"Trem 7, noite da última viagem. Doze passageiros. Nenhum bilhete pago.\"\n\nAo lado, com outra letra, apertada:\n\"Guardiões não pagam. Guardiões não voltam.\"";
        public static readonly string[] TextosDosBilhetes =
        {
            "Bilhete · Estação Antiga → Sino Primeiro.\nPassageiro: Amaro, guardião do sino do Mangue.\n\nNo verso, a lápis:\n\"Se eu não voltar, a luz fica com você, Bento. Não deixa ela apagar.\"",
            "Bilhete · Estação Antiga → Sino Primeiro.\nPassageira: Irene, guardiã do sino do Vale.\n\nNo verso, uma lista: \"pão, corda, vela, coragem\". A última palavra está riscada.",
            "Bilhete rasgado. Só sobrou o destino: Sino Primeiro.\n\nE uma frase escrita com pressa:\n\"Ele chamou todos nós. Disse que era para salvar a teia. Eu acreditei.\"",
        };
        // "A Música do Sino" (Dona Cida, at the dry fountain): her music box is in the collapsed warehouse.
        public static readonly Vector3 Cida = new Vector3(-57, 0, 27);
        public static readonly Vector3 Caixinha = new Vector3(-58, 0, -33);
        public const string Cancao = "A música do sino (Dona Cida cantou assim):\n\n\"O menor canta o mar,\no seguinte canta o rio,\no do meio canta a pedra,\no quarto canta o frio,\no maior canta o ferro\ne a teia acorda no fio.\"";

        public static readonly (string id, Vector3 onde, float raio, string texto)[] Pensamentos =
        {
            ("est_chegada", new Vector3(92, 0, -78), 10, "Uma estação inteira no meio do nada. E nenhum trem esperando."),
            ("est_torre", new Vector3(-34, 0, 44), 9, "Uma torre de sino... sem sino. Arrancaram. Dá pra ver onde as correntes rasgaram a pedra."),
            ("est_mural", Mural + new Vector3(4, 0, 0), 6, "Cinco sinos pintados na parede, do menor pro maior. Cada um com um desenho embaixo. Um deles é a semente da pedra."),
            ("est_sino", SinoDaBilheteria + new Vector3(0, 0, -3), 5, "De novo o sino. Agora com um cristal do lado. Alguém deixou esses desenhos pra quem soubesse procurar."),
            ("est_arrasto", Arrasto, 6, "Marcas fundas nos dormentes, indo pra sudeste. Arrastaram alguma coisa pesada por aqui. Muito pesada."),
            ("est_canion", new Vector3(-108, 0, 8), 10, "Pedra caída até o alto. Do outro lado, terra vermelha. Ainda não é hora de ir por ali."),
            ("est_locomotivas", new Vector3(66, 0, -72), 14, "As fornalhas ainda estão quentes. Ninguém pôs carvão nelas faz um século."),
        };

        public static float ALinha(Vector2 p) { float best = float.MaxValue; foreach (var t in Trilhos) best = Mathf.Min(best, NascenteDoRio.Distancia(p, t)); return best; }
        public static float AEstrada(Vector2 p) { float best = ALinha(p); foreach (var e in Estradas) best = Mathf.Min(best, NascenteDoRio.Distancia(p, e)); return best; }
        public static Canto CantoEm(Vector2 p, Canto atual)
        {
            if (atual != null && Vector2.Distance(p, atual.centro) < atual.raio + 3) return atual;
            Canto best = null;
            foreach (var c in Cantos) if (Vector2.Distance(p, c.centro) < c.raio && (best == null || c.raio < best.raio)) best = c;
            return best;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single); }
        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == Cena && Object.FindFirstObjectByType<LugarDaEstacao>() == null) new GameObject("LugarDaEstacao").AddComponent<LugarDaEstacao>();
        }
    }

    public sealed class LugarDaEstacao : MonoBehaviour
    {
        static readonly Color Verde = new Color(.62f, 1f, .74f), Perigo = new Color(1f, .58f, .46f), Vermelho = new Color(1f, .36f, .3f),
            Antigo = new Color(.72f, .9f, 1f), Pedra = new Color(.7f, .82f, 1f);
        RegionalWorld world; EstacaoAntiga.Canto atual;
        Text titulo, subtitulo; CanvasGroup faixa; float faixaTempo; bool chefeVisto;
        readonly List<WorldClickTarget> alvos = new List<WorldClickTarget>();
        readonly Dictionary<string, TextMesh> sinais = new Dictionary<string, TextMesh>();

        IEnumerator Start()
        {
            for (int i = 0; i < 300 && (world = FindFirstObjectByType<RegionalWorld>()) == null; i++) yield return null;
            while (world != null && world.Hero == null) yield return null;
            if (world == null) yield break;
            yield return null;
            Faixa();
            world.Enemies.Died += Morreu;
            RaizApagada();
            Desenhos();
            Pessoa("Duarte", EstacaoAntiga.Duarte, FalarComDuarte, () => true);
            Pessoa("Nara", EstacaoAntiga.Nara, FalarComNara, NaraAqui);
            Pessoa("Cida", EstacaoAntiga.Cida, FalarComCida, () => true);
            Secundarias();
            if (Historia.Feito("m9_aceita") && !Historia.Feito("m9_patrulha")) Mostrar("Estação Antiga", "A patrulha deve estar na plataforma.", RusticHudTheme.Gold, 4f);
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
            var canto = EstacaoAntiga.CantoEm(p, atual);
            if (canto != atual) { atual = canto; if (canto != null) Mostrar(canto.nome, canto.aviso, Cor(canto.tipo)); }
            if (!chefeVisto && !Historia.Feito("m9_vigia") && (hero - EstacaoAntiga.Chefe).sqrMagnitude < 22 * 22) { chefeVisto = true; Mostrar("Vigia da Estação", "Guardava a Raiz-Mãe · agora é do Breu", Vermelho, 3.2f); }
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

        static Color Cor(NascenteDoRio.Tipo t) =>
            t == NascenteDoRio.Tipo.Seguro ? Verde : t == NascenteDoRio.Tipo.Perigo ? Perigo : t == NascenteDoRio.Tipo.Chefe ? Vermelho : t == NascenteDoRio.Tipo.Segredo ? Antigo : RusticHudTheme.Gold;

        // ---------- Name banner ----------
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

        // ---------- The Vigia da Estação (boss of the yard) ----------
        void Morreu(EnemyActor actor)
        {
            if (actor != null && actor.Profile != null && actor.Profile.enemyId == "foguista-tomado" && Historia.Feito("e1_aceita") && !Historia.Feito("e1_foguista"))
            {
                Historia.Marcar("e1_foguista");
                Mostrar("O Foguista caiu", "O vagão de carvão está livre", RusticHudTheme.Gold, 3.6f);
                AtualizarPontos();
            }
            if (actor == null || actor.Profile == null || actor.Profile.kind != EnemyKind.Boss) return;
            StartCoroutine(VigiaCaiu(actor.transform.position));
        }

        IEnumerator VigiaCaiu(Vector3 where)
        {
            EfeitosDeHabilidade.Tremer(.6f);
            EfeitosDeHabilidade.Explosao(where + Vector3.up, 2.4f, Pedra, 60);
            yield return new WaitForSeconds(.6f);
            if (Historia.Feito("m9_vigia")) yield break;
            Historia.Marcar("m9_vigia");
            Ouro(80);
            Mostrar("O pátio está livre", "Toque a Raiz-Mãe da Estação", RusticHudTheme.Gold, 4.5f);
        }

        // ---------- The dead Raiz-Mãe: grey stone core, dark crystal, bare trunk, an empty bell frame on top ----------
        Transform raiz;
        void RaizApagada()
        {
            raiz = new GameObject("RaizMaeApagada").transform;
            raiz.position = Chao(EstacaoAntiga.Raiz); raiz.rotation = Quaternion.Euler(0, 180, 0);
            var casca = Mat(new Color(.3f, .26f, .22f), .1f);
            var pedra = Mat(new Color(.42f, .42f, .42f), .15f);
            var cristal = Mat(new Color(.16f, .18f, .22f), .7f);
            var ferro = Mat(new Color(.24f, .22f, .2f), .4f);
            Peca(PrimitiveType.Cube, new Vector3(0, 1.6f, 0), new Vector3(3.2f, 3.2f, 3.2f), Vector3.zero, pedra);
            Peca(PrimitiveType.Cylinder, new Vector3(0, 2.1f, 1.62f), new Vector3(1.7f, .05f, 1.7f), new Vector3(90, 0, 0), Mat(new Color(.3f, .3f, .3f), .3f));
            // The crystal is dark and cracked: two halves, a little apart.
            Peca(PrimitiveType.Cube, new Vector3(-.12f, 2.1f, 1.75f), new Vector3(.3f, .55f, .5f), new Vector3(45, 0, 40), cristal);
            Peca(PrimitiveType.Cube, new Vector3(.16f, 2.05f, 1.75f), new Vector3(.28f, .5f, .48f), new Vector3(45, 0, 52), cristal);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120; var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                Peca(PrimitiveType.Cylinder, dir * 1.3f + Vector3.up * 3.2f, new Vector3(1.1f, 3.4f, 1.1f), new Vector3(-12, a + 25, 10), casca);
                Peca(PrimitiveType.Cylinder, dir * .6f + Vector3.up * 7.2f, new Vector3(.8f, 1.8f, .8f), new Vector3(14, a - 30, -12), casca);
                // Bare branches instead of leaves.
                Peca(PrimitiveType.Cylinder, dir * 1.8f + Vector3.up * 9.2f, new Vector3(.25f, 1.6f, .25f), new Vector3(40, a, 0), casca);
            }
            for (int i = 0; i < 9; i++)
            {
                float a = i * 40 + 10; var dir = Quaternion.Euler(0, a, 0) * Vector3.forward;
                if (Vector3.Angle(dir, Vector3.forward) < 30) continue;
                Peca(PrimitiveType.Capsule, dir * 2.8f + Vector3.up * .55f, new Vector3(.6f, 2.1f, .6f), Quaternion.LookRotation(dir).eulerAngles + new Vector3(70, 0, 0), casca);
            }
            // The bell frame over the core, empty: two posts, a beam, and a broken chain hanging.
            foreach (float x in new[] { -1.3f, 1.3f }) Peca(PrimitiveType.Cube, new Vector3(x, 4.4f, 1.3f), new Vector3(.2f, 2.4f, .2f), Vector3.zero, ferro);
            Peca(PrimitiveType.Cube, new Vector3(0, 5.6f, 1.3f), new Vector3(2.9f, .22f, .22f), Vector3.zero, ferro);
            for (int k = 0; k < 3; k++) Peca(PrimitiveType.Capsule, new Vector3(.25f, 5.25f - k * .32f, 1.3f), new Vector3(.08f, .16f, .08f), new Vector3(0, 0, k % 2 == 0 ? 15 : -15), ferro);
            // Solid body.
            raiz.gameObject.layer = 9;
            if (Historia.Feito("m10_acesa")) Acesa();
            if (Historia.Feito("m13_feita")) SinoPendurado();
            var corpo = raiz.gameObject.AddComponent<CapsuleCollider>(); corpo.center = new Vector3(0, 4.5f, 0); corpo.radius = 2.1f; corpo.height = 9;
            var frente = Chao(raiz.position + raiz.forward * 4.2f);
            var uso = new GameObject("Uso"); uso.transform.position = frente; uso.transform.SetParent(raiz, true);
            var t = uso.AddComponent<WorldClickTarget>(); t.Configure("Tocar a Raiz-Mãe", 4.5f);
            WorldClickTarget.Alias[corpo] = t; WorldClickTarget.Extras.Add(t); alvos.Add(t);
            t.Interacting += actor => { if (Heroi(actor) && world.Hero.Health.IsAlive) StartCoroutine(TocarRaiz()); };
        }

        IEnumerator TocarRaiz()
        {
            if (!Historia.Feito("m9_vigia")) { Mostrar("Raiz-Mãe da Estação", "O Vigia não deixa ninguém chegar perto.", Vermelho, 3f); yield break; }
            if (Historia.Feito("m13_feita")) { AvisoNaTela.Mostrar("Ela zumbe baixinho, como quem cantarola. O sino espera o próximo chamado.", 4); yield break; }
            if (Historia.Feito("m10_acesa") && Recursos.Quantos(Recursos.SinoDaEstacao) > 0) { yield return FimDoAto(); yield break; }
            if (Historia.Feito("m10_acesa")) { AvisoNaTela.Mostrar("Morna agora. Viva. Mas muda: sem o sino, ela não chama ninguém.", 4); yield break; }
            if (Historia.Feito("m9_feita") && Recursos.Quantos(Recursos.CristalPuro) > 0) { yield return AcenderRaiz(); yield break; }
            if (Historia.Feito("m9_nucleo"))
            {
                AvisoNaTela.Mostrar(Historia.Feito("m9_feita") ? "Fria. Ela espera o cristal e o sino." : "Fria. A Nara está na plataforma.", 3.5f);
                yield break;
            }
            Historia.Marcar("m9_nucleo");
            EfeitosDeHabilidade.Explosao(raiz.position + Vector3.up * 2.1f + raiz.forward * 1.8f, .8f, new Color(.35f, .4f, .5f), 14);
            AvisoNaTela.Mostrar("Fria. Como pedra de rio no inverno. Nada responde.", 4);
            yield return new WaitForSeconds(4.2f);
            AvisoNaTela.Mostrar("O cristal está rachado. E lá em cima... um suporte vazio. Do tamanho de um sino.", 5);
            yield return new WaitForSeconds(5.2f);
            Mostrar("Alguém chegou pela linha", "A Nara está na plataforma", RusticHudTheme.Gold, 4f);
            Pessoa("Nara", EstacaoAntiga.Nara, FalarComNara, () => true);
        }

        // Mission 10: the pure crystal from the Mina goes into the cracked core. The Raiz-Mãe wakes, but stays silent.
        GameObject brilhoDaRaiz;
        IEnumerator AcenderRaiz()
        {
            Recursos.Servico?.GastarRecurso(Recursos.CristalPuro, 1, "Cristal puro posto no núcleo.");
            Historia.Marcar("m10_acesa");
            Acesa();
            EfeitosDeHabilidade.Tremer(.4f);
            EfeitosDeHabilidade.Explosao(raiz.position + Vector3.up * 2.1f + raiz.forward * 1.8f, 2.2f, new Color(.45f, .85f, 1f), 50);
            AvisoNaTela.Mostrar("O cristal encaixa sozinho, como se a rachadura estivesse esperando por ele.", 4.5f);
            yield return new WaitForSeconds(4.7f);
            AvisoNaTela.Mostrar("A raiz esquenta. Acorda. ...E fica em silêncio. Nenhum sino toca.", 4.5f);
            yield return new WaitForSeconds(4.7f);
            Mostrar("A Raiz-Mãe acordou", "A Nara está na plataforma", RusticHudTheme.Gold, 4f);
            Pessoa("Nara", EstacaoAntiga.Nara, FalarComNara, () => true);
            AtualizarSinais();
        }
        void Acesa()
        {
            if (raiz == null || brilhoDaRaiz != null) return;
            brilhoDaRaiz = new GameObject("BrilhoDaRaiz"); brilhoDaRaiz.transform.SetParent(raiz, false); brilhoDaRaiz.transform.localPosition = new Vector3(0, 2.1f, 1.8f);
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", new Color(.55f, .9f, 1f)); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(.2f, .6f, 1f) * 2f);
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(c.GetComponent<Collider>()); c.transform.SetParent(brilhoDaRaiz.transform, false);
            c.transform.localScale = new Vector3(.45f, .7f, .45f); c.transform.localRotation = Quaternion.Euler(45, 0, 45); c.GetComponent<Renderer>().sharedMaterial = m;
            var luz = brilhoDaRaiz.AddComponent<Light>(); luz.type = LightType.Point; luz.color = new Color(.45f, .85f, 1f); luz.range = 9; luz.intensity = 2; luz.shadows = LightShadows.None;
        }

        // ---------- End of Act 1: the bell goes back; the Raiz-Mãe of the Estação calls again ----------
        void SinoPendurado()
        {
            if (raiz == null || raiz.Find("Sino") != null) return;
            var sino = new GameObject("Sino").transform; sino.SetParent(raiz, false); sino.localPosition = new Vector3(0, 4.7f, 1.3f);
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", new Color(.72f, .55f, .3f)); m.SetFloat("_Metallic", .8f); m.SetFloat("_Smoothness", .6f);
            var corpo = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(corpo.GetComponent<Collider>()); corpo.transform.SetParent(sino, false);
            corpo.transform.localScale = new Vector3(1.1f, .5f, 1.1f); corpo.GetComponent<Renderer>().sharedMaterial = m;
            var boca = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(boca.GetComponent<Collider>()); boca.transform.SetParent(sino, false);
            boca.transform.localPosition = new Vector3(0, -.45f, 0); boca.transform.localScale = new Vector3(1.5f, .08f, 1.5f); boca.GetComponent<Renderer>().sharedMaterial = m;
        }
        IEnumerator FimDoAto()
        {
            Recursos.Servico?.GastarRecurso(Recursos.SinoDaEstacao, 1, "Sino devolvido à Estação.");
            SinoPendurado();
            AvisoNaTela.Mostrar("O sino volta pro lugar dele. Encaixa como se nunca tivesse saído.", 4);
            yield return new WaitForSeconds(4.2f);
            for (int i = 0; i < 3; i++)
            {
                EfeitosDeHabilidade.Tremer(.5f);
                EfeitosDeHabilidade.Explosao(raiz.position + Vector3.up * 4.7f + raiz.forward * 1.3f, 3f + i, new Color(.45f, .85f, 1f), 60);
                yield return new WaitForSeconds(1.4f);
            }
            AvisoNaTela.Mostrar("Três badaladas. Iguais às daquela noite. Mas agora... é ela que chama. E dá pra sentir pra onde: para o oeste, depois do cânion.", 6);
            yield return new WaitForSeconds(6.2f);
            Historia.Marcar("m13_feita");
            string eu = ConversaDeCampo.Eu;
            ConversaDeCampo.Abrir(() =>
            {
                Historia.Marcar("ato1_fim"); Ouro(200);
                Mostrar("FIM DO ATO 1", "Coração Verde · o Planalto Partido espera depois do Desfiladeiro", RusticHudTheme.Gold, 8f);
            },
                ("Nara", "(chega correndo pela plataforma, com o Duarte atrás) Você ouviu isso? A Estação inteira ouviu!"),
                ("Duarte", "Cem anos. Cem anos calado e agora toca como se fosse domingo."),
                (eu, "O Enraizado... o Bento... disse que não foi ele quem me chamou. Que só fazia eco. Que quem chama mora no Sino Primeiro, nos picos."),
                ("Nara", "(fica muito quieta) O Sino Primeiro é lenda. A primeira estação de todas. Ninguém que subiu pra lá voltou pra contar."),
                ("Nara", "Mas se a sua resposta está lá em cima, o caminho começa aqui. A raiz acordou e aponta pro oeste. Pro Planalto Partido."),
                ("Duarte", "O Desfiladeiro está fechado com pedra caída. A Liga vai abrir. Leva tempo, mas abre."),
                ("Nara", "Até lá, descansa. Você trouxe um sino de volta do fundo do mar. Isso é mais do que a Liga fez em vinte anos."),
                ("Nara", "(sorri, cansada) E traz o resto do cristal. Tenho um antídoto pra terminar."));
        }

        // Nara after the Raiz-Mãe woke: the crystal and the antidote (step 2), then the Foz (mission 11).
        void NaraCristal()
        {
            string eu = ConversaDeCampo.Eu;
            ConversaDeCampo.Abrir(() =>
            {
                Ouro(150); Historia.Marcar("m10_feita"); Historia.Marcar("m11_aceita"); AtualizarSinais();
                AvisoNaTela.Mostrar("Missão concluída: Coração de Cristal · +150 de ouro", 4);
                Mostrar("Quem Levou o Sino", "Nova missão · siga as marcas até a Vila do Mangue", Saque.Principal, 3.8f);
            },
                ("Nara", "Eu vi daqui. A raiz inteira acendeu. Cem anos apagada e acendeu."),
                (eu, "Mas não chamou ninguém."),
                ("Nara", "Não. Sem sino, ela acorda e fica olhando pro céu. Como um poço sem balde."),
                ("Nara", "Sobrou uma lasca do cristal na sua mão? ...Me dá. É pra outra coisa."),
                ("Nara", "(encosta a lasca no vidrinho com a amostra da Fenda. O escuro lá dentro se encolhe para o canto.)"),
                ("Nara", "Viu isso? Ele não queima o Breu... mas o Breu recua. Recua!"),
                ("Nara", "É o primeiro passo de verdade em meses. Não conta pra ninguém ainda. Nem pro Duarte."),
                ("Nara", "Agora o sino. As marcas de arrasto vão pra sudeste, pela linha. Sudeste é a Vila do Mangue."),
                ("Nara", "Vai pelo Mangue. Fala com os coletores de seiva. Coletor vê tudo e conta metade. A metade certa, se você pagar a cerveja."));
        }

        // ---------- People ----------
        // The bodies are found once while active (GameObject.Find does not see hidden ones), then shown or hidden.
        readonly Dictionary<string, GameObject> corpos = new Dictionary<string, GameObject>();
        void Pessoa(string nome, Vector3 onde, System.Action falar, System.Func<bool> aqui)
        {
            if (!corpos.TryGetValue(nome, out var corpo) || corpo == null) corpos[nome] = corpo = GameObject.Find("NPC_" + nome);
            if (!aqui()) { if (corpo != null) corpo.SetActive(false); return; }
            if (corpo != null) corpo.SetActive(true);
            else
            {
                corpos[nome] = corpo = GameObject.CreatePrimitive(PrimitiveType.Capsule); corpo.name = "NPC_" + nome;
                corpo.transform.position = Chao(onde) + Vector3.up; Destroy(corpo.GetComponent<Collider>());
            }
            if (sinais.ContainsKey(nome)) return;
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
            if (sinais.TryGetValue("Duarte", out var d) && d != null)
            {
                bool principal = Historia.Feito("m9_aceita") && !Historia.Feito("m9_patrulha");
                bool fogo = Historia.Feito("m9_patrulha") && !Historia.Feito("e1_aceita");
                bool entregar = Historia.Feito("e1_aceita") && !Historia.Feito("e1_feita") && Recursos.Quantos(Recursos.Carvao) >= 3;
                d.text = principal || fogo ? "!" : entregar ? "?" : "";
                d.color = principal ? Saque.Principal : new Color(.85f, .62f, .4f);
            }
            if (sinais.TryGetValue("Cida", out var c) && c != null)
            {
                c.text = !Historia.Feito("e3_aceita") ? "!" : !Historia.Feito("e3_feita") && Recursos.Quantos(Recursos.Caixinha) > 0 ? "?" : "";
                c.color = new Color(.85f, .62f, .4f);
            }
            if (sinais.TryGetValue("Nara", out var n) && n != null)
            {
                n.text = NaraAqui() ? "?" : "";
                n.color = Saque.Principal;
            }
        }

        // Duarte: leader of the Liga patrol that was lost (Lia's patrol). Dry, tired, honest.
        void FalarComDuarte()
        {
            string eu = ConversaDeCampo.Eu;
            if (!Historia.Feito("m9_patrulha"))
            {
                ConversaDeCampo.Abrir(() => { Historia.Marcar("m9_patrulha"); AtualizarSinais(); Mostrar("A Estação Muda", "Derrote o Vigia no Pátio da Raiz", Saque.Principal, 3.6f); },
                    ("Duarte", "Alto. ...Você não é da Liga. E não tem olho roxo. Já é alguma coisa."),
                    ("Duarte", "Duarte. Chefe dessa patrulha, ou do que sobrou dela. Dois feridos, comida pra três dias."),
                    (eu, Historia.Feito("n9_feita") ? "A Lia chegou no Refúgio. Mancando, mas inteira." : "A Nara mandou eu procurar vocês."),
                    ("Duarte", Historia.Feito("n9_feita") ? "(fecha os olhos um instante) Chegou. Bom. Eu devia a ela uma volta pra casa." : "A Nara. Claro que mandou. Ela não larga ninguém pra trás."),
                    ("Duarte", "A gente veio religar a Raiz-Mãe da Estação. Quando pisamos no pátio, o Vigia acordou. Errado. Roxo por dentro."),
                    ("Duarte", "Ele não sai do pátio, mas também não deixa ninguém entrar. Perdi um homem tentando."),
                    ("Duarte", "Tem mais. O sino da Estação sumiu antes da gente chegar. Tem marca de arrasto nos dormentes, indo pra sudeste."),
                    (eu, "Eu cuido do Vigia."),
                    ("Duarte", "Fala como quem nunca viu um. ...Vai. A gente segura a plataforma."));
                return;
            }
            if (!Historia.Feito("e1_aceita"))
            {
                ConversaDeCampo.Abrir(() => { Historia.Marcar("e1_aceita"); AtualizarSinais(); AtualizarPontos(); Mostrar("Fogo para a Patrulha", "Nova missão · carvão do Cemitério de Locomotivas", new Color(.85f, .62f, .4f), 3.6f); },
                    ("Duarte", "Uma coisa mais. Pequena, mas não é."),
                    ("Duarte", "Faz três dias que a gente come frio e dorme tremendo. Lenha aqui é tudo verde ou podre."),
                    ("Duarte", "Tem carvão de sobra no Cemitério de Locomotivas, ao sul. Nos vagões das máquinas velhas."),
                    ("Duarte", "Só que tem um... sujeito lá. O foguista da estação. O homem que alimentava as fornalhas."),
                    (eu, "Ainda vivo?"),
                    ("Duarte", "Não. Faz cem anos que não. O Breu levantou ele do carvão. A pele é carvão, por dentro é brasa. Ainda carrega a pá."),
                    ("Duarte", "Ele não deixa ninguém chegar perto dos vagões. Como se ainda estivesse no turno dele."),
                    ("Duarte", "Traz três sacos de carvão. Eu pago. E tenho um elmo sobrando que não serve mais em ninguém daqui."));
                return;
            }
            if (!Historia.Feito("e1_feita") && Recursos.Quantos(Recursos.Carvao) >= 3)
            {
                ConversaDeCampo.Abrir(() =>
                {
                    Recursos.Servico?.GastarRecurso(Recursos.Carvao, 3, "Carvão entregue ao Duarte.");
                    Ouro(70); Recursos.Servico?.GrantTestEquipment("item-elmo-do-templo", ItemRarity.Uncommon);
                    Historia.Marcar("e1_feita"); AtualizarSinais();
                    AvisoNaTela.Mostrar("Missão concluída: Fogo para a Patrulha · +70 de ouro e um elmo", 4);
                },
                    ("Duarte", "(abre um saco e cheira) Carvão de verdade. Seco."),
                    ("Duarte", "Hoje a gente come quente. Toma. O elmo era do Paulo. Ele ia querer que alguém usasse."),
                    ("Duarte", "E o foguista... ele falou alguma coisa? ...Não? Melhor assim."));
                return;
            }
            if (!Historia.Feito("m9_vigia")) { ConversaDeCampo.Abrir(null, ("Duarte", "O Vigia bate forte e devagar. Não fica na frente dele quando ele levanta o braço.")); return; }
            if (!Historia.Feito("m9_nucleo")) { ConversaDeCampo.Abrir(null, ("Duarte", "Você derrubou o Vigia. (olha pro pátio, depois pra você) ...Vai lá, toca a Raiz. Vê se ela responde.")); return; }
            ConversaDeCampo.Abrir(null, ("Duarte", Historia.Feito("m9_feita") ? "A gente fica. Alguém tem que cuidar da Estação até ela acordar." : "A Nara chegou. Fala com ela. Eu só obedeço quando ela grita."));
        }

        // Nara arrives at the platform after the hero touched the dead Raiz-Mãe.
        static bool NaraAqui() => Historia.Feito("m9_nucleo") && !Historia.Feito("m9_feita") || Historia.Feito("m10_acesa") && !Historia.Feito("m10_feita");

        void FalarComNara()
        {
            if (Historia.Feito("m10_acesa") && !Historia.Feito("m10_feita")) { NaraCristal(); return; }
            if (Historia.Feito("m9_feita")) { ConversaDeCampo.Abrir(null, ("Nara", "Cristal puro, do fundo da Mina. A trilha sai a noroeste, pela linha.")); return; }
            string eu = ConversaDeCampo.Eu;
            ConversaDeCampo.Abrir(() =>
            {
                Ouro(120); Historia.Marcar("m9_feita"); Historia.Marcar("m10_aceita"); AtualizarSinais();
                AvisoNaTela.Mostrar("Missão concluída: A Estação Muda · +120 de ouro", 4);
                Mostrar("Coração de Cristal", "Nova missão · um cristal puro do fundo da Mina", Saque.Principal, 3.8f);
            },
                ("Nara", "Não ia ficar no Refúgio esperando notícia. Vim pela linha. ...O Vigia era bonito, sabia? Antes."),
                (eu, "A Raiz-Mãe não responde. O cristal está rachado. E o sino sumiu."),
                ("Nara", "Rachado de fome. Uma Raiz-Mãe sem seiva come o próprio cristal até não sobrar nada."),
                ("Nara", "Um cristal puro segura ela viva. Tem na Mina, a noroeste. No fundo, onde o Breu ainda não chegou. Espero."),
                ("Nara", "E o sino... Sem sino, a Raiz-Mãe acorda mas não chama ninguém. A raiz leva, o sino chama. Lembra?"),
                (eu, "O Duarte viu marcas de arrasto indo pra sudeste."),
                ("Nara", "Sudeste é o Mangue. (aperta o mapa) Uma coisa de cada vez. Primeiro o cristal. Depois a gente caça o ladrão de sino."),
                ("Nara", "Pela Estação. A Liga paga, e paga bem quando a notícia é boa."));
        }

        // ---------- Side missions: coal, the last train's tickets, the music box ----------
        readonly Dictionary<string, GameObject> pontos = new Dictionary<string, GameObject>();
        void Secundarias()
        {
            Ponto("carvao", EstacaoAntiga.Carvao, "Pegar carvão", new Color(1f, .5f, .2f), () => Historia.Feito("e1_foguista") && !Historia.Feito("e1_carvao"), () =>
            {
                if (Recursos.Ganhar(Recursos.Carvao, 3, Chao(EstacaoAntiga.Carvao))) { Historia.Marcar("e1_carvao"); AvisoNaTela.Mostrar("Três sacos de carvão seco. Pesados. O Duarte vai gostar.", 3.5f); }
            });
            Ponto("livro", EstacaoAntiga.Livro, "Ler o livro de passagens", Antigo, () => !Historia.Feito("e2_aceita"), () =>
            {
                Historia.Marcar("e2_aceita");
                Mostrar("Os Passageiros do Último Trem", "Missão achada · bilhetes pela estação", Antigo, 3.6f);
                AvisoNaTela.Mostrar("Doze passageiros e nenhum bilhete pago. Os bilhetes devem estar por aí.", 4);
            });
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                Ponto("bilhete" + k, EstacaoAntiga.Bilhetes[k], "Pegar o bilhete", Antigo, () => Historia.Feito("e2_aceita") && !Historia.Feito("e2_b" + k), () =>
                {
                    Historia.Marcar("e2_b" + k);
                    int n = 0; for (int j = 0; j < 3; j++) if (Historia.Feito("e2_b" + j)) n++;
                    AvisoNaTela.Mostrar("Bilhete " + n + "/3 · guardado nos Achados", 3);
                    if (n == 3 && !Historia.Feito("e2_feita"))
                    {
                        Historia.Marcar("e2_feita"); Ouro(60);
                        Mostrar("Os Passageiros do Último Trem", "Missão concluída · +60 de ouro", Antigo, 4f);
                    }
                });
            }
            Ponto("caixinha", EstacaoAntiga.Caixinha, "Pegar a caixinha de música", new Color(.95f, .8f, .5f), () => Historia.Feito("e3_aceita") && !Historia.Feito("e3_caixa"), () =>
            {
                if (Recursos.Ganhar(Recursos.Caixinha, 1, Chao(EstacaoAntiga.Caixinha))) { Historia.Marcar("e3_caixa"); AtualizarSinais(); AvisoNaTela.Mostrar("Uma caixinha de madeira com um sino pintado na tampa. Ainda tem corda.", 4); }
            });
        }

        // A small glowing spot you can click (shown only while it matters).
        readonly Dictionary<string, System.Func<bool>> pontoAtivo = new Dictionary<string, System.Func<bool>>();
        void Ponto(string id, Vector3 onde, string acao, Color cor, System.Func<bool> ativo, System.Action pegar)
        {
            var at = Chao(onde);
            var go = new GameObject("Ponto_" + id); go.transform.position = at;
            var brilho = GameObject.CreatePrimitive(PrimitiveType.Sphere); Destroy(brilho.GetComponent<Collider>());
            brilho.transform.SetParent(go.transform, false); brilho.transform.localPosition = Vector3.up * .45f; brilho.transform.localScale = Vector3.one * .35f;
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetColor("_BaseColor", cor); brilho.GetComponent<Renderer>().sharedMaterial = m;
            var luz = new GameObject("Luz").AddComponent<Light>(); luz.transform.SetParent(go.transform, false); luz.transform.localPosition = Vector3.up;
            luz.type = LightType.Point; luz.color = cor; luz.range = 4; luz.intensity = 1.5f; luz.shadows = LightShadows.None;
            var col = go.AddComponent<SphereCollider>(); col.radius = .8f; col.center = Vector3.up * .5f; WorldClickTarget.Atravessavel(col);
            var t = go.AddComponent<WorldClickTarget>(); t.Configure(acao, 2.6f);
            t.Interacting += actor => { if (Heroi(actor) && ativo()) { pegar(); AtualizarPontos(); } };
            WorldClickTarget.Extras.Add(t); alvos.Add(t);
            pontos[id] = go; pontoAtivo[id] = ativo;
            go.SetActive(ativo());
        }
        void AtualizarPontos() { foreach (var kv in pontos) if (kv.Value != null) kv.Value.SetActive(pontoAtivo[kv.Key]()); }

        // Dona Cida: great-granddaughter of the station's last bell-ringer. Sweet, sharp, a little deaf on purpose.
        void FalarComCida()
        {
            string eu = ConversaDeCampo.Eu;
            if (!Historia.Feito("e3_aceita"))
            {
                ConversaDeCampo.Abrir(() => { Historia.Marcar("e3_aceita"); AtualizarSinais(); AtualizarPontos(); Mostrar("A Música do Sino", "Nova missão · a caixinha no Armazém Desabado", new Color(.85f, .62f, .4f), 3.6f); },
                    ("Dona Cida", "Hm? Ah, gente. Gente viva, ainda por cima. Senta, senta. A fonte não tem água, mas tem sombra."),
                    ("Dona Cida", "Cida. Meu bisavô tocava o sino desta estação. O último que tocou, dizem. Depois o sino calou."),
                    (eu, "A senhora mora aqui? Sozinha?"),
                    ("Dona Cida", "Moro onde ele morou. Os bichos roxos não gostam de mim. Eu também não gosto deles. Estamos quites."),
                    ("Dona Cida", "Tinha uma caixinha de música dele. Toca a música do sino. Guardei no armazém, antes do teto cair."),
                    ("Dona Cida", "Agora o armazém é dos ratos de ferro. Você me traz? Eu canto a música pra você. Ninguém mais sabe."));
                return;
            }
            if (!Historia.Feito("e3_feita") && Recursos.Quantos(Recursos.Caixinha) > 0)
            {
                ConversaDeCampo.Abrir(() =>
                {
                    Recursos.Servico?.GastarRecurso(Recursos.Caixinha, 1, "Caixinha entregue à Dona Cida.");
                    Ouro(50); Historia.Marcar("e3_feita"); AtualizarSinais();
                    AvisoNaTela.Mostrar("Missão concluída: A Música do Sino · +50 de ouro · a canção ficou nos Achados", 4.5f);
                },
                    ("Dona Cida", "(segura a caixinha com as duas mãos) ...Ainda tem corda. Ele dava corda nela toda noite."),
                    ("Dona Cida", "(gira a chave; uma melodia de cinco notas, devagar)"),
                    ("Dona Cida", "O menor canta o mar, o seguinte canta o rio..."),
                    ("Dona Cida", "...o do meio canta a pedra, o quarto canta o frio, o maior canta o ferro... e a teia acorda no fio."),
                    (eu, "O que quer dizer?"),
                    ("Dona Cida", "Sei lá, menino. É música. Música não precisa querer dizer. (sorri) Mas meu bisavô dizia que quem entendesse acordava a teia."),
                    ("Dona Cida", "Toma uns trocados. E volta pra me visitar. Velha sozinha conversa com fonte seca."));
                return;
            }
            if (Historia.Feito("e3_feita")) { ConversaDeCampo.Abrir(null, ("Dona Cida", "O menor canta o mar... (cantarola baixinho e sorri pra você)")); return; }
            ConversaDeCampo.Abrir(null, ("Dona Cida", "A caixinha está no armazém desabado, a sudoeste. Cuidado com os ratos. Eles mordem a canela."));
        }

        // ---------- Drawings: the mural of the five bells and the third bell (with a crystal) on the ticket office ----------
        void Desenhos()
        {
            // Mural on the east face of the yard wall (the builder puts the wall).
            Quadro("MuralDosSinos", Chao(EstacaoAntiga.Mural) + new Vector3(.4f, 1.7f, 0), Quaternion.Euler(0, -90, 0), new Vector3(4.4f, 1.1f, 1), MuralDosSinos());
            Quadro("SinoDaBilheteria", Chao(EstacaoAntiga.SinoDaBilheteria) + Vector3.up * 1.4f, Quaternion.identity, new Vector3(1.1f, 1.1f, 1), SinoComCristal());
        }

        static void Quadro(string nome, Vector3 at, Quaternion rot, Vector3 escala, Texture2D tex)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = nome;
            q.transform.SetPositionAndRotation(at, rot); q.transform.localScale = escala;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.SetTexture("_BaseMap", tex);
            mat.SetFloat("_AlphaClip", 1); mat.SetFloat("_Cutoff", .5f); mat.EnableKeyword("_ALPHATEST_ON");
            q.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static bool Sino(float u, float v) => v > -1 && v < 1 && Mathf.Abs(u) < .45f + .55f * (1 - (v + 1) / 2) * (1 - (v + 1) / 2) + (v < -.75f ? .35f : 0);

        static Texture2D SinoComCristal()
        {
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false); var px = new Color32[64 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    bool sino = Sino((x - 24) / 14f, (y - 34) / 20f);
                    bool cristal = Mathf.Abs(x - 50) / 6f + Mathf.Abs(y - 34) / 11f < 1 && !(Mathf.Abs(x - 50) / 6f + Mathf.Abs(y - 34) / 11f < .55f);
                    px[y * 64 + x] = sino || cristal ? new Color32(235, 220, 190, 255) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px); tex.Apply(); return tex;
        }

        // Five bells from the smallest to the biggest, each with its sign below: shell, fish, crystal, snowflake, gear
        // (Costa, Nascente, Estação, Gruta, Trilhos). Worn paint: some pixels missing.
        static Texture2D MuralDosSinos()
        {
            const int W = 320, H = 80; var tex = new Texture2D(W, H, TextureFormat.RGBA32, false); var px = new Color32[W * H];
            var random = new System.Random(5);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = x / 64; float cx = i * 64 + 32, s = .5f + i * .13f;
                    bool on = Sino((x - cx) / (13f * s), (y - 50) / (18f * s) + .0f);
                    float sx = x - cx, sy = y - 12, r = Mathf.Sqrt(sx * sx + sy * sy), ang = Mathf.Atan2(sy, sx);
                    switch (i)
                    {
                        case 0: on |= sy >= 0 && r < 7 && r > 5 || (sy >= 0 && sy < 7 && Mathf.Abs(Mathf.Repeat(ang, .6f) - .3f) < .08f && r < 7); break; // shell
                        case 1: on |= (sx * sx / 36f + sy * sy / 9f < 1) || (sx > 5 && sx < 10 && Mathf.Abs(sy) < (sx - 5) * .9f); break; // fish
                        case 2: on |= Mathf.Abs(sx) / 5f + Mathf.Abs(sy) / 9f < 1 && Mathf.Abs(sx) / 5f + Mathf.Abs(sy) / 9f > .5f; break; // crystal
                        case 3: on |= r < 8 && (Mathf.Abs(sx) < 1 || Mathf.Abs(sy) < 1 || Mathf.Abs(Mathf.Abs(sx) - Mathf.Abs(sy)) < 1.1f); break; // snowflake
                        case 4: on |= (r < 5 && r > 2.5f) || (r >= 5 && r < 7.5f && Mathf.Repeat(ang * 8 / (2 * Mathf.PI), 1) < .5f); break; // gear
                    }
                    if (on && random.NextDouble() < .12) on = false;
                    px[y * W + x] = on ? new Color32(214, 196, 160, 255) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px); tex.Apply(); return tex;
        }

        float pensarAte;
        void Pensar(Vector2 p)
        {
            if (Time.time < pensarAte) return;
            pensarAte = Time.time + .5f;
            foreach (var t in EstacaoAntiga.Pensamentos)
                if (!Pensamentos.Teve(t.id) && (p - new Vector2(t.onde.x, t.onde.z)).sqrMagnitude < t.raio * t.raio) { Pensamentos.Pensar(t.id, t.texto); break; }
        }

        // ---------- Small helpers ----------
        static Material Mat(Color c, float smooth)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth);
            return m;
        }
        GameObject Peca(PrimitiveType type, Vector3 local, Vector3 scale, Vector3 euler, Material mat)
        {
            var go = GameObject.CreatePrimitive(type); go.transform.SetParent(raiz, false);
            Destroy(go.GetComponent<Collider>());
            go.transform.localPosition = local; go.transform.localRotation = Quaternion.Euler(euler); go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }
        static Vector3 Chao(Vector3 p)
        {
            if (Physics.Raycast(new Vector3(p.x, 60, p.z), Vector3.down, out var hit, 120, 1 << 8, QueryTriggerInteraction.Ignore)) return hit.point;
            return p;
        }
    }
}
