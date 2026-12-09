using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // A Nascente do Rio (Chapter 1). The plan of the place lives here, shared by the menu that builds it
    // (Forja/Mundo/Montar a Nascente do Rio) and by the game: the named corners, the river, the roads,
    // the ambush on the reed path, the secret of the Bolha d'Água and the drowned captain at the spring.
    // Compass: north = +Z (towards the Refúgio), east = +X.
    // 04/12/2026 (approved with Fabricio): the shape of the world map instead of a 128 m square. A river valley about
    // 250 × 290 m shaped like a long drop: the river falls from the cliff under the Refúgio (north), winds south with a
    // ford island, and leaves by the great fall towards the Gruta (south). Cliffs north, a stone ridge east, closed forest
    // west, the fall south. The river is deep: it is crossed only at the fords (Vau do Norte, Ilha do Vau and, after the
    // side mission "Pedras do Vau", the Vau das Pedras). Plan: claude/nascente-proposta.md.
    public static class NascenteDoRio
    {
        public const string Cena = "Area_Nascente";
        public enum Tipo { Seguro, Calmo, Perigo, Chefe, Segredo, Breu }
        public sealed class Canto
        {
            public readonly string nome, aviso; public readonly Vector2 centro; public readonly float raio; public readonly Tipo tipo;
            public Canto(string n, float x, float z, float r, Tipo t, string a) { nome = n; centro = new Vector2(x, z); raio = r; tipo = t; aviso = a; }
        }
        // Safe corners have no creatures at all: time to look at the map or the backpack.
        public static readonly Canto[] Cantos =
        {
            new Canto("Vau do Norte", -6, 114, 16, Tipo.Seguro, "Lugar calmo · sem bichos por perto"),
            new Canto("Ninho do Javali-Rei", -74, 80, 14, Tipo.Perigo, "O rei dos javalis tomados"),
            new Canto("Bosque Sussurrante", -62, 40, 22, Tipo.Perigo, "Bichos tomados pelo Breu"),
            new Canto("Clareira Quieta", -48, 2, 11, Tipo.Seguro, "Lugar calmo · sem bichos por perto"),
            new Canto("Pedras Partidas", 76, 52, 16, Tipo.Perigo, "Cuidado"),
            new Canto("Vau das Pedras", 22, 6, 8, Tipo.Calmo, "As pedras da travessia caíram"),
            new Canto("Toca do Breu", -98, -18, 12, Tipo.Perigo, "Cuidado"),
            new Canto("Ilha do Vau", 8, -28, 10, Tipo.Calmo, "Água rasa"),
            new Canto("Trilha dos Juncos", -52, -68, 10, Tipo.Calmo, "Silêncio demais..."),
            new Canto("Charco Negro", -98, -62, 14, Tipo.Perigo, "Lama escura · bichos à espreita"),
            new Canto("Poço da Nascente", 52, -78, 17, Tipo.Chefe, "Onde o rio nasce"),
            new Canto("Recanto Escondido", 84, -38, 5, Tipo.Segredo, "Um lugar que ninguém mapeou"),
            new Canto("Acampamento da Liga", -30, -112, 14, Tipo.Perigo, "Barracas da Liga · tomadas pelo Breu"),
            new Canto("Mirante da Queda", 42, -118, 9, Tipo.Seguro, "Lugar calmo · a queda d'água lá embaixo"),
            // Sealed by a wall of Breu until the antidote of Nara is ready (near the end of the game). Inside: a secret.
            new Canto("Fenda do Breu", 94, 78, 12, Tipo.Breu, "Uma parede de Breu fecha a fenda"),
        };
        public const float QueimaDoBreu = .12f; // part of the maximum life lost per second inside (sealed zones only)

        // The outline of the place (from the world map), clockwise from the north cliff, and what each stretch is.
        public enum Borda { Penhasco, Serra, Queda, Mata }
        public static readonly Vector2[] Contorno =
        {
            new Vector2(-20, 150), new Vector2(25, 148), new Vector2(55, 128), new Vector2(80, 100), new Vector2(112, 92), new Vector2(128, 60),
            new Vector2(118, 20), new Vector2(126, -10), new Vector2(110, -45), new Vector2(95, -80), new Vector2(70, -110), new Vector2(40, -135),
            new Vector2(15, -150), new Vector2(-15, -140), new Vector2(-45, -120), new Vector2(-80, -112), new Vector2(-112, -95), new Vector2(-128, -60),
            new Vector2(-118, -25), new Vector2(-126, 10), new Vector2(-112, 45), new Vector2(-95, 75), new Vector2(-70, 100), new Vector2(-48, 128),
        };
        // Border of the stretch that starts at Contorno[i].
        public static Borda BordaDe(int i) => i < 2 ? Borda.Penhasco : i < 9 ? Borda.Serra : i < 13 ? Borda.Queda : i < 19 ? Borda.Mata : Borda.Penhasco;
        // Distance to the outline: positive inside the place, negative outside. 'trecho' = the closest stretch.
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

        // The river: from the fall under the Refúgio (north) to the great fall towards the Gruta (south). It goes on past
        // the outline on both ends, so the water never stops in the middle of the view.
        public static readonly Vector2[] Rio =
        {
            new Vector2(0, 182), new Vector2(0, 150), new Vector2(-5, 128), new Vector2(4, 105), new Vector2(-8, 80), new Vector2(-16, 55),
            new Vector2(-4, 30), new Vector2(14, 8), new Vector2(18, -12), new Vector2(10, -28), new Vector2(18, -50), new Vector2(26, -70),
            new Vector2(30, -88), new Vector2(25, -110), new Vector2(18, -146), new Vector2(16, -178),
        };
        public const float LarguraDoRio = 9;
        // The spring: a pool east of the river, fed by a small fall out of the rocks; a stream takes it to the river.
        public static readonly Vector2 Poco = new Vector2(54, -76);
        public const float RaioDoPoco = 10;
        public static readonly Vector2 Cachoeira = new Vector2(67.5f, -76);
        public static readonly Vector2[] Riacho = { new Vector2(46, -78), new Vector2(39, -80.5f), new Vector2(33.5f, -82) };
        public const float LarguraDoRiacho = 4;
        // The falls where the river enters (north) and leaves (south) the place.
        public static readonly Vector2 QuedaNorte = new Vector2(0, 151), QuedaSul = new Vector2(17, -149);
        // Fords: shallow water that can be walked. The rest of the river is deep and closed.
        public sealed class Vau { public readonly string nome; public readonly Vector2 centro; public readonly float raio; public Vau(string n, float x, float z, float r) { nome = n; centro = new Vector2(x, z); raio = r; } }
        public static readonly Vau[] Vaus =
        {
            new Vau("Vau do Norte", 1, 112, 6),
            new Vau("Ilha do Vau", 10, -28, 10),
            new Vau("Vau das Pedras", 15, 6, 5.5f), // closed until the side mission "Pedras do Vau"
        };
        public static readonly Vector2 Ilha = new Vector2(10, -28); public const float RaioDaIlha = 4.5f;
        public static bool VauDasPedrasConsertado => Historia.Feito("nas_vau_feito");
        public static Vau VauEm(Vector2 p) { foreach (var v in Vaus) if (Vector2.Distance(p, v.centro) < v.raio) return v; return null; }

        // Roads (north: Refúgio, east: Campos, south: Gruta, southwest: Trilhos). They go on past the outline.
        public static readonly Vector2[][] Estradas =
        {
            // Refúgio → down the west bank → the ford island.
            new[] { new Vector2(-14, 184), new Vector2(-14, 140), new Vector2(-16, 118), new Vector2(-24, 92), new Vector2(-32, 64), new Vector2(-36, 36), new Vector2(-32, 10), new Vector2(-20, -14), new Vector2(-2, -26), new Vector2(10, -28) },
            // The ford island → down the east bank → the fall (Gruta).
            new[] { new Vector2(10, -28), new Vector2(24, -34), new Vector2(32, -54), new Vector2(40, -96), new Vector2(42, -118), new Vector2(36, -140), new Vector2(36, -184) },
            // Vau do Norte → east → Pedras Partidas → Campos.
            new[] { new Vector2(-16, 118), new Vector2(1, 112), new Vector2(20, 104), new Vector2(50, 80), new Vector2(76, 56), new Vector2(100, 30), new Vector2(122, 12), new Vector2(172, 10) },
            // The shortcut over the Vau das Pedras (the crossing is broken at first).
            new[] { new Vector2(-32, 10), new Vector2(-4, 6), new Vector2(15, 6), new Vector2(40, 8), new Vector2(72, 18), new Vector2(100, 30) },
            // Southwest to the Trilhos Velhos, past the reed path.
            new[] { new Vector2(-20, -14), new Vector2(-40, -40), new Vector2(-56, -62), new Vector2(-88, -80), new Vector2(-118, -90), new Vector2(-170, -112) },
        };

        public static readonly Vector3 Chegada = new Vector3(-14, .1f, 126);
        // Side mission "Estandartes da Liga": a note at the abandoned camp and three banners on the way.
        public static readonly Vector3 Bilhete = new Vector3(-22, 0, 113);
        public static readonly Vector3[] Estandartes = { new Vector3(72, 0, 46), new Vector3(-94, 0, -12), new Vector3(-48, 0, -64) };
        public static readonly string[] Registros =
        {
            "\"Dia 3. Goblins nas pedras. Gente nossa ferida. Seguimos para oeste.\"",
            "\"Dia 4. Um selo preto no chão. O Breu sai dele. Não chegamos perto.\"",
            "\"Dia 5. O capataz saiu do poço. Recuamos pelos juncos. Quem achar isto: não vá sozinho.\"",
        };
        public static int EstandartesAchados { get { int n = 0; for (int i = 0; i < 3; i++) if (Historia.Feito("m5_e" + i)) n++; return n; } }
        public static readonly Vector3 Chefe = new Vector3(54, 0, -92);
        public static readonly Vector3 Segredo = new Vector3(84, 0, -38);
        public static readonly Vector3 Emboscada = new Vector3(-54, 0, -66);
        // Homes of the animals taken by the Breu (they wander around them): the Bosque Sussurrante and the boar nest.
        public static readonly Vector3[] Animais =
        {
            new Vector3(-56, 0, 34), new Vector3(-70, 0, 48), new Vector3(-52, 0, 52), new Vector3(-74, 0, 30), new Vector3(-62, 0, 58), new Vector3(-48, 0, 40),
            new Vector3(-70, 0, 74), new Vector3(-82, 0, 82), new Vector3(-72, 0, 90),
        };
        // The spots of the place for the side missions and the leader groups.
        public static readonly Vector3 NinhoDoJavali = new Vector3(-74, 0, 80), AcampamentoDaLiga = new Vector3(-30, 0, -112);

        // ---------- Side missions of the Nascente (approved 03–04/12/2026; claude/nascente-proposta.md) ----------
        // 1. Peixes de Luz (Iria): glowing fish at the fords; 4 scales.
        public static readonly Vector3[] Peixes = { new Vector3(-1, 0, 110), new Vector3(3, 0, 115), new Vector3(6, 0, -24), new Vector3(14, 0, -33), new Vector3(9, 0, -31), new Vector3(35, 0, -81) };
        public const int EscamasPedidas = 4;
        public static int EscamasAchadas { get { int n = 0; for (int i = 0; i < Peixes.Length; i++) if (Historia.Feito("n1_p" + i)) n++; return n; } }
        // 3. A Carroça Tombada (Téo): his cart fell by the Pedras Partidas; 3 tools among a band.
        public static readonly Vector3 Carroca = new Vector3(84, 0, 40);
        public static readonly Vector3[] Ferramentas = { new Vector3(80, 0, 30), new Vector3(93, 0, 27), new Vector3(91, 0, 43) };
        public static readonly string[] NomesDasFerramentas = { "o martelo de bigorna do Téo", "a tenaz do Téo", "a lima do Téo" };
        public static int FerramentasAchadas { get { int n = 0; for (int i = 0; i < Ferramentas.Length; i++) if (Historia.Feito("n3_f" + i)) n++; return n; } }
        // 4. Vozes nos Juncos (found): three notes of Dito, the ferryman who disappeared. The last one points to the Recanto.
        public static readonly Vector3[] BilhetesDoDito = { new Vector3(-50, 0, -63), new Vector3(-80, 0, -72), new Vector3(66, 0, -60) };
        public static readonly string[] Vozes =
        {
            "\"Tem vozes nos juncos de noite. Chamam meu nome com a voz da minha mulher. Ela se foi faz seis anos.\" — Dito",
            "\"Segui as vozes até a lama preta. Não era ela. Era o Breu imitando. Ele aprende o que a gente perde.\" — Dito",
            "\"O Breu sobe do poço. Mas a leste dele, entre as pedras, a água ainda borbulha limpa. Lá ele não chega. Vou pra lá.\" — Dito",
        };
        public static int BilhetesAchados { get { int n = 0; for (int i = 0; i < 3; i++) if (Historia.Feito("n4_b" + i)) n++; return n; } }
        // 6. Pedras do Vau (found): Dito's note at the broken crossing; 4 flat stones carried up the river.
        public static readonly Vector3 RecadoDoVau = new Vector3(4, 0, 10);
        public static readonly Vector3[] PedrasDoVau = { new Vector3(-12, 0, 30), new Vector3(-24, 0, 50), new Vector3(-6, 0, 16), new Vector3(-20, 0, 36) };
        public static int PedrasAchadas { get { int n = 0; for (int i = 0; i < PedrasDoVau.Length; i++) if (Historia.Feito("n6_p" + i)) n++; return n; } }
        public const string RecadoDoDito = "\"Tirei as pedras boas da travessia pra secar rio acima, e o rio subiu e levou o resto. Quem achar, põe de volta. — Dito, barqueiro\"";

        // People out in the Nascente (04/12/2026): Zeca, a hunter waiting for the Javali-Rei, and Olavo, a hermit who
        // thinks everything is a plot of the Liga. Light stories that send the player back and forth.
        public static readonly Vector3 Zeca = new Vector3(-34, 0, 78), Olavo = new Vector3(102, 0, 2);
        // Thoughts of the hero in the Nascente (Pensamentos): where, how near, what he thinks. Rare on purpose.
        // "nas_sino" is the first clue of the Clareira dos Cinco Sinos (enigma of the Eco): a bell carved in a stone at
        // the Mirante, with a fish beside it (the item of the Nascente for the enigma will be a scale of light).
        public static readonly Vector3 PedraDoSino = new Vector3(48, 0, -114);
        public static readonly (string id, Vector3 onde, float raio, string texto)[] Pensamentos =
        {
            ("nas_sino", PedraDoSino, 5, "Esse desenho... parece um sino. Alguém gravou isso com cuidado. E essa semente do lado... por quê uma semente?"),
            ("nas_fenda", new Vector3(86, 0, 70), 16, "Isso não é pedra. Está... respirando?"),
            ("nas_queda", new Vector3(40, 0, -128), 9, "Lá embaixo a água some na névoa. Será que dá pra descer?"),
            ("nas_poco", new Vector3(54, 0, -64), 14, "A água aqui é escura como tinta. Fria, mesmo de longe."),
            ("nas_ilha", new Vector3(10, 0, -28), 6, "Uma ilha no meio do rio. Meu avô dizia que ilha de rio sempre guarda alguma coisa."),
            ("nas_charco", new Vector3(-98, 0, -62), 12, "Esse cheiro... lama e ferro. Igual ao rio quando escureceu."),
        };
        public const int ChifresDoZeca = 2;

        public static float Distancia(Vector2 p, Vector2[] linha)
        {
            float best = float.MaxValue;
            for (int i = 1; i < linha.Length; i++)
            {
                Vector2 a = linha[i - 1], b = linha[i], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(.0001f, ab.sqrMagnitude));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }
        // Distance to the water's middle line (river and the stream of the spring), minus half of its width:
        // below 0 = in the water.
        public static float NaAgua(Vector2 p) => Mathf.Min(Distancia(p, Rio) - LarguraDoRio * .5f, Distancia(p, Riacho) - LarguraDoRiacho * .5f);
        public static float AoRio(Vector2 p) => Distancia(p, Rio);
        public static float AEstrada(Vector2 p) { float best = float.MaxValue; foreach (var e in Estradas) best = Mathf.Min(best, Distancia(p, e)); return best; }
        public static Canto CantoEm(Vector2 p, Canto atual)
        {
            // Stays in the current corner a little past its edge, so walking on the border does not flash names.
            if (atual != null && Vector2.Distance(p, atual.centro) < atual.raio + 3) return atual;
            Canto best = null;
            foreach (var c in Cantos) if (Vector2.Distance(p, c.centro) < c.raio && (best == null || c.raio < best.raio)) best = c;
            return best;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single); }
        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == Cena && Object.FindFirstObjectByType<LugarDaNascente>() == null) new GameObject("LugarDaNascente").AddComponent<LugarDaNascente>();
        }
    }

    public sealed class LugarDaNascente : MonoBehaviour
    {
        static readonly Color Verde = new Color(.62f, 1f, .74f), Perigo = new Color(1f, .58f, .46f), Vermelho = new Color(1f, .36f, .3f), Agua = new Color(.55f, .88f, 1f), Breu = new Color(.62f, .3f, 1f);
        RegionalWorld world; NascenteDoRio.Canto atual;
        Text titulo, subtitulo; CanvasGroup faixa; float faixaTempo;
        readonly List<EnemyActor> emboscada = new List<EnemyActor>(); bool armada = true; float rearmar; bool chefeVisto;
        WorldClickTarget segredo;
        // Breu zones: burning, a purple veil on the screen, the mist and the dark crystal in the middle.
        Image veu; float queima; readonly List<WorldClickTarget> cristais = new List<WorldClickTarget>();

        IEnumerator Start()
        {
            for (int i = 0; i < 300 && (world = FindFirstObjectByType<RegionalWorld>()) == null; i++) yield return null;
            while (world != null && world.Hero == null) yield return null;
            if (world == null) yield break;
            yield return null;
            Faixa();
            world.Enemies.Died += Morreu;
            CriarSegredo();
            CriarMissaoDaLiga();
            // The river is deep (closed by the walls the builder put along it); only the fords can be walked, 30% slower.
            PassoNaAgua.Criar(p => NascenteDoRio.NaAgua(p) < .2f && NascenteDoRio.VauEm(p) != null).transform.SetParent(transform, false);
            foreach (var c in NascenteDoRio.Cantos) if (c.tipo == NascenteDoRio.Tipo.Breu) CriarZonaDoBreu(c);
            CriarVauQuebrado();
            CriarMissoes();
        }

        void OnDestroy()
        {
            if (world != null && world.Enemies != null) { world.Enemies.Died -= Morreu; }
            if (segredo != null) WorldClickTarget.Extras.Remove(segredo);
            foreach (var c in cristais) WorldClickTarget.Extras.Remove(c);
            foreach (var c in liga) if (c != null) WorldClickTarget.Extras.Remove(c);
        }

        void Update()
        {
            if (world == null || world.Hero == null || faixa == null) return;
            var hero = world.Hero.transform.position; var p = new Vector2(hero.x, hero.z);
            // Name of the corner when you walk into it.
            var canto = NascenteDoRio.CantoEm(p, atual);
            if (canto != atual) { atual = canto; if (canto != null) Mostrar(canto.nome, canto.aviso, Cor(canto.tipo)); }
            // The drowned captain: his name the first time you get close.
            if (!chefeVisto && (hero - NascenteDoRio.Chefe).sqrMagnitude < 20 * 20) { chefeVisto = true; Mostrar("Capataz Enraizado", "Tomado pelo Breu · o rio escurece por causa dele", Vermelho, 3.2f); }
            // Ambush on the reed path: once, then again a while after all of them fell.
            if (armada && world.Hero.Health.IsAlive && (hero - NascenteDoRio.Emboscada).sqrMagnitude < 6 * 6) StartCoroutine(Emboscar());
            if (!armada)
            {
                emboscada.RemoveAll(a => a == null || !a.IsAlive);
                if (emboscada.Count == 0) { rearmar -= Time.deltaTime; if (rearmar <= 0 && (hero - NascenteDoRio.Emboscada).sqrMagnitude > 20 * 20) armada = true; }
            }
            Queimar(p);
            Pensar(p);
            // Banner: fade in, hold, fade out.
            if (faixaTempo > 0)
            {
                faixaTempo -= Time.unscaledDeltaTime;
                faixa.alpha = Mathf.Clamp01(Mathf.Min((3.6f - faixaTempo) / .35f, faixaTempo / .7f));
            }
            else if (faixa.alpha > 0) faixa.alpha = 0;
        }

        static Color Cor(NascenteDoRio.Tipo t) =>
            t == NascenteDoRio.Tipo.Seguro ? Verde : t == NascenteDoRio.Tipo.Perigo ? Perigo : t == NascenteDoRio.Tipo.Chefe ? Vermelho : t == NascenteDoRio.Tipo.Segredo ? Agua : t == NascenteDoRio.Tipo.Breu ? Breu : RusticHudTheme.Gold;

        // ---------- Name banner (top of the screen) ----------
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
            // Purple veil over the whole screen while the Breu burns you (below the banner).
            var veil = new GameObject("VeuDoBreu", typeof(RectTransform)).GetComponent<RectTransform>();
            veil.SetParent(transform, false);
            var vc = veil.gameObject.AddComponent<Canvas>(); vc.renderMode = RenderMode.ScreenSpaceOverlay; vc.sortingOrder = 440;
            var full = new GameObject("Cor", typeof(RectTransform)).GetComponent<RectTransform>(); full.SetParent(veil, false);
            full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one; full.offsetMin = full.offsetMax = Vector2.zero;
            veu = full.gameObject.AddComponent<Image>(); veu.color = new Color(.25f, .05f, .35f, 0); veu.raycastTarget = false;
        }

        // ---------- Breu zones ----------
        void Queimar(Vector2 p)
        {
            NascenteDoRio.Canto dentro = null;
            foreach (var c in NascenteDoRio.Cantos) if (c.tipo == NascenteDoRio.Tipo.Breu && Vector2.Distance(p, c.centro) < c.raio) dentro = c;
            var health = world.Hero.Health;
            bool burning = dentro != null && health.IsAlive;
            if (veu != null)
            {
                float target = burning ? .32f + Mathf.Sin(Time.time * 5) * .06f : 0;
                var col = veu.color; col.a = Mathf.MoveTowards(col.a, target, Time.deltaTime * (burning ? 1.2f : 2f)); veu.color = col;
            }
            if (!burning) { queima = 0; return; }
            queima -= Time.deltaTime;
            if (queima > 0) return;
            queima = .5f;
            // A part of the maximum life, never a fixed number: more life does not let you stay longer.
            int damage = Mathf.Max(1, Mathf.CeilToInt(health.Maximum * NascenteDoRio.QueimaDoBreu * .5f));
            health.ApplyPeriodicDamage(damage, "BREU");
            EfeitosDeHabilidade.Explosao(world.Hero.transform.position + Vector3.up * .4f, .5f, Breu, 6);
        }

        void CriarZonaDoBreu(NascenteDoRio.Canto zona)
        {
            var center = Chao(new Vector3(zona.centro.x, 0, zona.centro.y));
            var root = new GameObject("ZonaDoBreu_" + zona.nome).transform; root.position = center;
            // Dark mist rising from the ground all over the zone.
            var ps = root.gameObject.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 4f; main.startSpeed = .35f; main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            main.startColor = new Color(.22f, .06f, .32f, .55f); main.maxParticles = 160; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission; emission.rateOverTime = 30;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = zona.raio; shape.rotation = new Vector3(-90, 0, 0);
            var colorOver = ps.colorOverLifetime; colorOver.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .3f), new GradientAlphaKey(0, 1) });
            colorOver.color = g;
            root.GetComponent<ParticleSystemRenderer>().sharedMaterial = EfeitosDeHabilidade.Brilho;
            var light = new GameObject("Luz").AddComponent<Light>(); light.transform.SetParent(root, false); light.transform.localPosition = Vector3.up * 2;
            light.type = LightType.Point; light.color = Breu; light.range = zona.raio * 1.4f; light.intensity = 2.2f; light.shadows = LightShadows.None;
            root.gameObject.AddComponent<Respirar>().luz = light;
            // 04/12/2026: the zone is sealed by a wall of Breu (a ring that nothing crosses) until the antidote of Nara.
            // The wall itself answers when touched.
            Selar(root, zona);
            // The dark crystal in the middle: for later. Today it only tells you it is too strong.
            var cristal = new GameObject("CristalDoBreu"); cristal.transform.SetParent(root, false);
            var col = cristal.AddComponent<SphereCollider>(); col.radius = 1f; col.center = Vector3.up; WorldClickTarget.Atravessavel(col);
            var target = cristal.AddComponent<WorldClickTarget>(); target.Configure("Cristal do Breu", 2.6f);
            target.Interacting += actor => { if (world != null && actor == world.Hero.transform) Mostrar("Cristal do Breu", "Forte demais. Ainda não dá para tocar nisto.", Breu, 2.6f); };
            WorldClickTarget.Extras.Add(target); cristais.Add(target);
        }

        // A ring of invisible blocks around the zone (layer 9, like walls) and dark shards standing on it.
        void Selar(Transform root, NascenteDoRio.Canto zona)
        {
            var parede = new GameObject("ParedeDeBreu").transform; parede.SetParent(root, false);
            int n = Mathf.CeilToInt(zona.raio * 2 * Mathf.PI / 2.2f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.SetColor("_BaseColor", new Color(.13f, .03f, .2f));
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n;
                var at = Chao(new Vector3(zona.centro.x + Mathf.Cos(a) * zona.raio, 0, zona.centro.y + Mathf.Sin(a) * zona.raio));
                var bloco = new GameObject("Bloco"); bloco.transform.SetParent(parede, false); bloco.layer = 9;
                bloco.transform.SetPositionAndRotation(at + Vector3.up * 2, Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0));
                var box = bloco.AddComponent<BoxCollider>(); box.size = new Vector3(1.2f, 5, 2.6f);
                if (i % 2 == 0)
                {
                    var spike = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(spike.GetComponent<Collider>());
                    spike.transform.SetParent(bloco.transform, false); spike.transform.localPosition = new Vector3(0, -1 + (i % 3) * .3f, 0);
                    spike.transform.localRotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 360f), 45);
                    spike.transform.localScale = new Vector3(.6f, 2.6f + (i % 3) * .7f, .6f);
                    spike.GetComponent<Renderer>().sharedMaterial = mat;
                }
            }
            // Touching the wall (from outside) says what it is.
            var frente = Chao(new Vector3(zona.centro.x, 0, zona.centro.y) + (new Vector3(-zona.centro.x, 0, -zona.centro.y).normalized * (zona.raio + 1.5f)));
            var go = new GameObject("ParedeDeBreu_Tocar"); go.transform.position = frente;
            var col = go.AddComponent<SphereCollider>(); col.radius = 1.4f; col.center = Vector3.up; WorldClickTarget.Atravessavel(col);
            var t = go.AddComponent<WorldClickTarget>(); t.Configure("Parede de Breu", 3f);
            t.Interacting += actor =>
            {
                if (world == null || actor != world.Hero.transform) return;
                // Side mission "Amostra do Breu" (Nara): scrape a little from the edge, without going in.
                if (Historia.Feito("n5_aceita") && !Historia.Feito("n5_amostra"))
                {
                    Historia.Marcar("n5_amostra");
                    Recursos.Ganhar(Recursos.AmostraDoBreu, 1, go.transform.position);
                    EfeitosDeHabilidade.Explosao(go.transform.position + Vector3.up, 1.2f, Breu, 30);
                    Mostrar("Amostra do Breu", "Volte ao Refúgio e leve à Nara", Breu, 4f);
                    AvisoNaTela.Mostrar("Frio. E se mexe dentro do vidro, como se quisesse voltar.", 5);
                    return;
                }
                Mostrar("Parede de Breu", "Viva e fria. Nada atravessa isto... ainda.", Breu, 3f);
            };
            WorldClickTarget.Extras.Add(t); cristais.Add(t);
        }

        // ---------- The broken crossing of the Vau das Pedras ----------
        // The stones fell: until the side mission "Pedras do Vau" is done, an invisible block closes the ford.
        GameObject vauQuebrado;
        void CriarVauQuebrado()
        {
            if (NascenteDoRio.VauDasPedrasConsertado) return;
            NascenteDoRio.Vau vau = null; foreach (var v in NascenteDoRio.Vaus) if (v.nome == "Vau das Pedras") vau = v;
            if (vau == null) return;
            vauQuebrado = new GameObject("VauQuebrado"); vauQuebrado.layer = 4; // deep water: a jump can still cross it
            vauQuebrado.transform.position = Chao(new Vector3(vau.centro.x, 0, vau.centro.y)) + Vector3.up * 2;
            var box = vauQuebrado.AddComponent<BoxCollider>(); box.size = new Vector3(vau.raio * 2.2f, 6, vau.raio * 2.2f);
        }
        public void ConsertarVau() { Historia.Marcar("nas_vau_feito"); if (vauQuebrado != null) Destroy(vauQuebrado); }

        void Mostrar(string nome, string aviso, Color cor, float segundos = 3.6f)
        {
            if (titulo == null) return;
            titulo.text = nome.ToUpperInvariant(); titulo.color = cor;
            subtitulo.text = aviso ?? ""; subtitulo.color = Color.Lerp(cor, Color.white, .55f);
            faixaTempo = Mathf.Max(segundos, 1.2f);
        }

        // ---------- Ambush ----------
        IEnumerator Emboscar()
        {
            armada = false; rearmar = 120;
            Mostrar("Emboscada!", "O Breu sobe da lama", Vermelho, 2.4f);
            EfeitosDeHabilidade.Tremer(.35f);
            var pool = world.Enemies;
            var tipos = new List<EnemyDefinition>();
            foreach (var id in new[] { "raspador", "raspador", "fagulha", "guarda-mare" })
                for (int i = 0; i < pool.Capacity; i++) if (pool.DefinitionAt(i) != null && pool.DefinitionAt(i).enemyId == id) { tipos.Add(pool.DefinitionAt(i)); break; }
            var hero = world.Hero.transform;
            var frente = hero.forward; frente.y = 0; if (frente.sqrMagnitude < .01f) frente = Vector3.forward; frente.Normalize();
            for (int i = 0; i < tipos.Count; i++)
            {
                // Around the hero, mostly in front and on the sides: there is always a way out behind.
                float angle = -110 + 220f * i / Mathf.Max(1, tipos.Count - 1);
                var point = hero.position + Quaternion.Euler(0, angle, 0) * frente * 5.5f;
                EfeitosDeHabilidade.Explosao(point + Vector3.up * .3f, 1.1f, Breu, 26);
                yield return new WaitForSeconds(.18f);
                var actor = pool.TrySpawn(tipos[i], point);
                if (actor != null) emboscada.Add(actor);
            }
        }

        // ---------- The drowned captain ----------
        void Morreu(EnemyActor actor)
        {
            if (actor == null) return;
            if (emboscada.Remove(actor)) world.GetComponent<RegionalInventory>()?.Service?.GrantRegionalEnemyExperience(actor.Health != null ? actor.Health.Nivel : 1);
            if (actor.Profile != null && actor.Profile.kind == EnemyKind.Boss) StartCoroutine(ChefeCaiu(actor.transform.position));
            // Side mission "O Javali-Rei" (Brás): the leader of the nest fell.
            if (actor.Profile != null && actor.Profile.enemyId == "javali-rei" && !Historia.Feito("n2_rei"))
            {
                Historia.Marcar("n2_rei");
                Mostrar("O Javali-Rei caiu", Historia.Feito("n2_aceita") ? "Volte ao Brás, no Refúgio" : "O ninho está quieto", Saque.Secundaria, 4f);
            }
        }

        IEnumerator ChefeCaiu(Vector3 where)
        {
            EfeitosDeHabilidade.Tremer(.6f);
            EfeitosDeHabilidade.Explosao(where + Vector3.up, 2.2f, Breu, 60);
            yield return new WaitForSeconds(.6f);
            bool primeira = !Historia.Feito("m4_fonte");
            if (primeira) { Historia.Marcar("m4_fonte"); Mostrar("O rio clareia", "Volte ao Refúgio e conte à Nara", Agua, 4.5f); }
            // 04/12/2026: the Marca do Raio left the Nascente (one ability of each style at the start); it is now the
            // Custódio's, in the Trilhos Velhos.
        }

        // ---------- Side mission: Estandartes da Liga ----------
        readonly List<WorldClickTarget> liga = new List<WorldClickTarget>();
        WorldClickTarget Alvo(string nome, Vector3 at, string texto, Color cor, out Light luz)
        {
            var go = new GameObject(nome); go.transform.position = Chao(at);
            var col = go.AddComponent<SphereCollider>(); col.radius = .9f; col.center = Vector3.up * .8f; WorldClickTarget.Atravessavel(col);
            luz = new GameObject("Luz").AddComponent<Light>(); luz.transform.SetParent(go.transform, false); luz.transform.localPosition = Vector3.up * 1.6f;
            luz.type = LightType.Point; luz.color = cor; luz.range = 4; luz.intensity = 1.6f; luz.shadows = LightShadows.None;
            go.AddComponent<Respirar>().luz = luz;
            var t = go.AddComponent<WorldClickTarget>(); t.Configure(texto, 2.6f);
            WorldClickTarget.Extras.Add(t); liga.Add(t);
            return t;
        }

        static void Pedaco(Transform pai, PrimitiveType tipo, Vector3 pos, Vector3 rot, Vector3 escala, Color cor)
        {
            var g = GameObject.CreatePrimitive(tipo); Destroy(g.GetComponent<Collider>()); g.transform.SetParent(pai, false);
            g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(rot); g.transform.localScale = escala;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", cor); m.SetFloat("_Smoothness", .1f);
            g.GetComponent<Renderer>().sharedMaterial = m;
        }

        void CriarMissaoDaLiga()
        {
            if (Historia.Feito("m5_feita")) return;
            var cobre = Saque.Secundaria;
            if (!Historia.Feito("m5_aceita"))
            {
                var bilhete = Alvo("BilheteDaLiga", NascenteDoRio.Bilhete, "Ler o bilhete da Liga", cobre, out _);
                // 08/12/2026: a real note nailed to a stake (it was only a loose point of light).
                Pedaco(bilhete.transform, PrimitiveType.Cylinder, new Vector3(0, .7f, 0), Vector3.zero, new Vector3(.12f, .7f, .12f), new Color(.38f, .26f, .15f));
                Pedaco(bilhete.transform, PrimitiveType.Cube, new Vector3(0, 1.15f, .08f), new Vector3(0, 0, 4), new Vector3(.42f, .52f, .02f), new Color(.93f, .88f, .74f));
                Pedaco(bilhete.transform, PrimitiveType.Cube, new Vector3(0, 1.3f, .1f), Vector3.zero, new Vector3(.36f, .06f, .01f), cobre);
                bilhete.Interacting += actor =>
                {
                    if (world == null || actor != world.Hero.transform || Historia.Feito("m5_aceita")) return;
                    Historia.Marcar("m5_aceita");
                    Mostrar("Estandartes da Liga", "Nova missão · ache os 3 estandartes da patrulha", cobre, 3.6f);
                    AvisoNaTela.Mostrar("\"Patrulha da Liga. Marcamos o caminho com três estandartes. Se não voltarmos, sigam as marcas.\"", 6);
                    WorldClickTarget.Extras.Remove(bilhete); Destroy(bilhete.gameObject);
                    CriarEstandartes();
                };
            }
            else CriarEstandartes();
        }

        void CriarEstandartes()
        {
            for (int i = 0; i < NascenteDoRio.Estandartes.Length; i++)
            {
                if (Historia.Feito("m5_e" + i)) continue;
                int index = i;
                var alvo = Alvo("Estandarte" + i, NascenteDoRio.Estandartes[i], "Examinar o estandarte", Saque.Secundaria, out _);
                alvo.Interacting += actor =>
                {
                    if (world == null || actor != world.Hero.transform || Historia.Feito("m5_e" + index)) return;
                    Historia.Marcar("m5_e" + index);
                    int n = NascenteDoRio.EstandartesAchados;
                    EfeitosDeHabilidade.Explosao(alvo.transform.position + Vector3.up, 1f, Saque.Secundaria, 24);
                    Mostrar("Estandarte " + n + "/3", NascenteDoRio.Registros[index], Saque.Secundaria, 5f);
                    WorldClickTarget.Extras.Remove(alvo); liga.Remove(alvo); Destroy(alvo.gameObject);
                    if (n >= 3 && !Historia.Feito("m5_feita"))
                    {
                        Historia.Marcar("m5_feita");
                        world.GetComponent<RegionalInventory>()?.Service?.CollectRegionalGold(60);
                        Saque.SoltarRecurso(Recursos.Couro, 1, world.Hero.transform.position + Vector3.up);
                        AvisoNaTela.Mostrar("Missão concluída: Estandartes da Liga · +60 de ouro", 4);
                    }
                };
            }
        }

        // ---------- Side missions of the Nascente ----------
        void Ouro(int n) => world.GetComponent<RegionalInventory>()?.Service?.CollectRegionalGold(n);
        void Sumir(WorldClickTarget alvo) { if (alvo == null) return; WorldClickTarget.Extras.Remove(alvo); liga.Remove(alvo); Destroy(alvo.gameObject); }
        bool Heroi(Transform actor) => world != null && actor == world.Hero.transform;

        void CriarMissoes()
        {
            var cobre = Saque.Secundaria;
            // 1. Peixes de Luz: only after Iria asked (she is the one who wants the scales).
            if (Historia.Feito("n1_aceita") && !Historia.Feito("n1_feita"))
                for (int i = 0; i < NascenteDoRio.Peixes.Length; i++)
                {
                    if (Historia.Feito("n1_p" + i)) continue;
                    int k = i;
                    var peixe = Alvo("PeixeDeLuz" + i, NascenteDoRio.Peixes[i], "Colher a semente de luz", new Color(.6f, 1f, .95f), out _);
                    peixe.Interacting += actor =>
                    {
                        if (!Heroi(actor) || Historia.Feito("n1_p" + k)) return;
                        Historia.Marcar("n1_p" + k);
                        int n = NascenteDoRio.EscamasAchadas;
                        EfeitosDeHabilidade.Explosao(peixe.transform.position + Vector3.up * .3f, .9f, new Color(.6f, 1f, .95f), 20);
                        Recursos.Ganhar(Recursos.EscamaDeLuz, 1, peixe.transform.position);
                        if (n >= NascenteDoRio.EscamasPedidas) Mostrar("Sementes de luz " + n + "/" + NascenteDoRio.EscamasPedidas, "Volte à Iria, no Refúgio", cobre, 3.5f);
                        Sumir(peixe);
                    };
                }
            // 3. A Carroça Tombada: the cart is always there (the builder puts the town cart on its side); the tools only after Téo asked.
            if (GameObject.Find("CarrocaTombada") == null) Carroca();
            if (Historia.Feito("n3_aceita") && !Historia.Feito("n3_feita"))
                for (int i = 0; i < NascenteDoRio.Ferramentas.Length; i++)
                {
                    if (Historia.Feito("n3_f" + i)) continue;
                    int k = i;
                    var f = Alvo("Ferramenta" + i, NascenteDoRio.Ferramentas[i], "Pegar " + NascenteDoRio.NomesDasFerramentas[i], cobre, out _);
                    f.Interacting += actor =>
                    {
                        if (!Heroi(actor) || Historia.Feito("n3_f" + k)) return;
                        Historia.Marcar("n3_f" + k);
                        Recursos.Ganhar(Recursos.FerramentaDoTeo, 1, f.transform.position);
                        int n = NascenteDoRio.FerramentasAchadas;
                        Mostrar("Ferramentas do Téo " + n + "/3", n >= 3 ? "Volte ao Téo, na forja" : NascenteDoRio.NomesDasFerramentas[k], cobre, 3.5f);
                        Sumir(f);
                    };
                }
            // 4. Vozes nos Juncos: three notes of Dito, found in the world.
            if (!Historia.Feito("n4_feita"))
                for (int i = 0; i < NascenteDoRio.BilhetesDoDito.Length; i++)
                {
                    if (Historia.Feito("n4_b" + i)) continue;
                    int k = i;
                    var b = Alvo("BilheteDoDito" + i, NascenteDoRio.BilhetesDoDito[i], "Ler o bilhete molhado", cobre, out _);
                    b.Interacting += actor =>
                    {
                        if (!Heroi(actor) || Historia.Feito("n4_b" + k)) return;
                        if (!Historia.Feito("n4_aceita")) { Historia.Marcar("n4_aceita"); Mostrar("Vozes nos Juncos", "Nova missão · os bilhetes do barqueiro", cobre, 3.6f); }
                        Historia.Marcar("n4_b" + k);
                        AvisoNaTela.Mostrar(NascenteDoRio.Vozes[k], 7);
                        Sumir(b);
                        if (NascenteDoRio.BilhetesAchados >= 3 && !Historia.Feito("n4_feita"))
                        {
                            Historia.Marcar("n4_feita"); Ouro(50);
                            AvisoNaTela.Mostrar("Missão concluída: Vozes nos Juncos · +50 de ouro", 4);
                        }
                    };
                }
            // 6. Pedras do Vau: Dito's note at the broken crossing, then the four stones, then put them back.
            if (!Historia.Feito("n6_feita")) CriarPedrasDoVau();
            // People of the Nascente.
            Pessoa("Zeca", NascenteDoRio.Zeca, FalarComZeca);
            Pessoa("Olavo", NascenteDoRio.Olavo, FalarComOlavo);
            PedraDoSino();
        }

        // ---------- Thoughts and the carved bell ----------
        float pensarAte;
        void Pensar(Vector2 p)
        {
            if (Time.time < pensarAte) return;
            pensarAte = Time.time + .5f;
            foreach (var t in NascenteDoRio.Pensamentos)
                if (!Pensamentos.Teve(t.id) && (p - new Vector2(t.onde.x, t.onde.z)).sqrMagnitude < t.raio * t.raio) { Pensamentos.Pensar(t.id, t.texto); break; }
        }
        // A stone with a bell and a fish carved on its face (a picture drawn here, on a small plate on the stone).
        void PedraDoSino()
        {
            var at = Chao(NascenteDoRio.PedraDoSino);
            var pedra = GameObject.CreatePrimitive(PrimitiveType.Cube); pedra.name = "PedraDoSino"; pedra.layer = 9;
            pedra.transform.position = at + Vector3.up * .7f; pedra.transform.rotation = Quaternion.Euler(0, 15, 4); pedra.transform.localScale = new Vector3(1.6f, 1.4f, .9f);
            var cinza = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")); cinza.SetColor("_BaseColor", new Color(.5f, .5f, .48f));
            pedra.GetComponent<Renderer>().sharedMaterial = cinza;
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[64 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float u = (x - 24) / 14f, v = (y - 34) / 20f; // the bell on the left
                    bool sino = v > -1 && v < 1 && Mathf.Abs(u) < .45f + .55f * (1 - (v + 1) / 2) * (1 - (v + 1) / 2) + (v < -.75f ? .35f : 0);
                    bool riscos = y > 6 && y < 12 && (x - 14) % 7 < 3 && x > 13 && x < 35;
                    float fu = (x - 50) / 9f, fv = (y - 34) / 5f; // the fish on the right
                    bool peixe = fu * fu + fv * fv < 1 || (x > 57 && x < 62 && Mathf.Abs(y - 34) < (x - 56) * 1.2f);
                    px[y * 64 + x] = sino || riscos || peixe ? new Color32(40, 34, 30, 255) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px); tex.Apply();
            var placa = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(placa.GetComponent<Collider>()); placa.name = "Desenho";
            placa.transform.SetParent(pedra.transform, false); placa.transform.localPosition = new Vector3(0, .05f, -.51f); placa.transform.localScale = new Vector3(.8f, .8f, 1);
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); m.SetTexture("_BaseMap", tex);
            m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", .5f); m.EnableKeyword("_ALPHATEST_ON");
            placa.GetComponent<Renderer>().sharedMaterial = m;
        }

        // ---------- People of the Nascente ----------
        readonly Dictionary<string, TextMesh> sinais = new Dictionary<string, TextMesh>();
        void Pessoa(string nome, Vector3 onde, System.Action falar)
        {
            // The builder puts their model (NPC_<name>); without it (old build of the scene) a simple figure stands there.
            var corpo = GameObject.Find("NPC_" + nome);
            if (corpo == null)
            {
                corpo = GameObject.CreatePrimitive(PrimitiveType.Capsule); corpo.name = "NPC_" + nome;
                corpo.transform.position = Chao(onde) + Vector3.up; Destroy(corpo.GetComponent<Collider>());
            }
            var alvo = new GameObject("Falar_" + nome); alvo.transform.position = Chao(onde);
            var col = alvo.AddComponent<CapsuleCollider>(); col.radius = .6f; col.height = 2; col.center = Vector3.up; WorldClickTarget.Atravessavel(col);
            var t = alvo.AddComponent<WorldClickTarget>(); t.Configure("Falar com " + nome, 3f);
            t.Interacting += actor => { if (Heroi(actor) && !ConversaDeCampo.Aberta) falar(); };
            WorldClickTarget.Extras.Add(t); liga.Add(t);
            var sinal = new GameObject("Sinal").AddComponent<TextMesh>(); sinal.transform.position = Chao(onde) + Vector3.up * 2.6f;
            sinal.fontSize = 80; sinal.characterSize = .06f; sinal.anchor = TextAnchor.MiddleCenter; sinal.fontStyle = FontStyle.Bold;
            sinais[nome] = sinal; AtualizarSinais();
        }
        // "!" = has something for you, "?" = waiting for what he asked (bright when you have it).
        void AtualizarSinais()
        {
            if (sinais.TryGetValue("Zeca", out var z))
            {
                bool tem = Recursos.Quantos(Recursos.Chifre) >= NascenteDoRio.ChifresDoZeca;
                z.text = !Historia.Feito("n7_aceita") ? "!" : !Historia.Feito("n7_feita") ? "?" : "";
                z.color = Historia.Feito("n7_aceita") && !tem ? Missoes.Cinza : Saque.Secundaria;
            }
            if (sinais.TryGetValue("Olavo", out var o))
            {
                o.text = !Historia.Feito("n8_aceita") ? "!" : !Historia.Feito("n8_feita") ? "?" : "";
                o.color = Historia.Feito("n8_aceita") && !Historia.Feito("m5_feita") ? Missoes.Cinza : Saque.Secundaria;
            }
        }
        float sinaisAte;
        void LateUpdate()
        {
            if (Time.unscaledTime > sinaisAte) { sinaisAte = Time.unscaledTime + 2; AtualizarSinais(); }
            var cam = Camera.main;
            foreach (var s in sinais.Values) if (s != null && cam != null) s.transform.rotation = cam.transform.rotation;
        }

        // Zeca: a hunter hiding near the boar nest. He wants deer antlers to make a horn call that pulls the king out.
        // The antlers come from the deer around the Refúgio: the player goes back and forth.
        void FalarComZeca()
        {
            string eu = ConversaDeCampo.Eu;
            if (!Historia.Feito("n7_aceita"))
            {
                bool bras = Historia.Feito("n2_aceita");
                ConversaDeCampo.Abrir(() => { Historia.Marcar("n7_aceita"); AtualizarSinais(); Mostrar("Chifres para o Zeca", "Nova missão · " + NascenteDoRio.ChifresDoZeca + " chifres de cervo", Saque.Secundaria, 3.6f); },
                    ("Zeca", "Psiu! Abaixa. Abaixa! ...Ah, é gente. Achei que era o rei."),
                    ("Zeca", bras ? "O Brás te mandou atrás do Javali-Rei? Aquele lá vende até a própria sombra. Mas paga." : "Tô aqui faz três dias esperando o Javali-Rei sair do ninho. Ele não sai."),
                    ("Zeca", "Ele só sai quando ouve um berrante. E berrante bom se faz com chifre de cervo. Dos mansos, lá perto do Refúgio."),
                    ("Zeca", "Me traz " + NascenteDoRio.ChifresDoZeca + " chifres? Eu faço o berrante e te ensino o truque dele. Daqui eu não saio, que alguém tem que vigiar."));
                return;
            }
            if (!Historia.Feito("n7_feita"))
            {
                if (Recursos.Quantos(Recursos.Chifre) < NascenteDoRio.ChifresDoZeca)
                { ConversaDeCampo.Abrir(null, ("Zeca", "Chifre de cervo. " + NascenteDoRio.ChifresDoZeca + ". Os cervos mansos ficam nos campos em volta do Refúgio. Vai lá que eu seguro as pontas aqui.")); return; }
                ConversaDeCampo.Abrir(() =>
                {
                    Recursos.Servico?.GastarRecurso(Recursos.Chifre, NascenteDoRio.ChifresDoZeca, "Chifres entregues ao Zeca.");
                    Ouro(50); Historia.Marcar("n7_feita"); AtualizarSinais();
                    AvisoNaTela.Mostrar("Missão concluída: Chifres para o Zeca · +50 de ouro", 4);
                },
                    ("Zeca", "Chifre bom! Olha a curva disso. Dá um berrante que acorda até defunto."),
                    ("Zeca", "Agora o truque: o rei avisa antes de correr. Ele raspa a pata e abaixa a cabeça. Nessa hora você sai pro lado. Pro LADO. Nunca pra trás."),
                    (eu, "E se eu não sair a tempo?"),
                    ("Zeca", "Aí eu conto pro Brás que você foi valente. Toma, pela viagem. Cinquenta. É o que eu tenho."));
                return;
            }
            ConversaDeCampo.Abrir(null, ("Zeca", Historia.Feito("n2_rei") ? "Você derrubou o rei! Eu vi tudo daqui. Bom, vi metade. Fechei o olho na hora do tranco." : "O berrante tá pronto. Quando for no ninho, lembra: pro lado, nunca pra trás."));
        }

        // Olavo: a hermit who thinks the Liga is stealing the land. He wants to know what the "spy flags" say
        // (the banners of the lost patrol: the secret mission "Estandartes da Liga").
        void FalarComOlavo()
        {
            string eu = ConversaDeCampo.Eu;
            if (!Historia.Feito("n8_aceita"))
            {
                ConversaDeCampo.Abrir(() => { Historia.Marcar("n8_aceita"); AtualizarSinais(); Mostrar("Os Espiões da Liga", "Nova missão · leia as bandeiras da Liga", Saque.Secundaria, 3.6f); },
                    ("Olavo", "Para aí. Quem te mandou? A Liga? Fala a verdade, eu sei ler mentira em cara."),
                    (eu, "Ninguém me mandou. Eu só estou passando."),
                    ("Olavo", "Todo mundo só está passando. Até a Liga. Passando e fincando bandeira. Você viu as bandeiras?"),
                    ("Olavo", "Três! Espalhadas pela Nascente. Marcam o terreno pra tomar depois. E as sementes que brilham nos vaus? Tinta. Deles."),
                    ("Olavo", "Começa pelo acampamento abandonado lá no norte, perto do vau. Eles esqueceram um bilhete. Espião é desleixado."),
                    ("Olavo", "Lê o que está escrito nas três e volta aqui. Baixinho. As árvores escutam."));
                return;
            }
            if (!Historia.Feito("n8_feita"))
            {
                if (!Historia.Feito("m5_feita"))
                { ConversaDeCampo.Abrir(null, ("Olavo", "Já leu as três bandeiras? Não? Então não volta aqui sem ler. E não vem pelo caminho de sempre. Eles anotam.")); return; }
                ConversaDeCampo.Abrir(() =>
                {
                    Ouro(30); Recursos.Servico?.GrantTestEquipment("item-amuleto", ItemRarity.Common);
                    Historia.Marcar("n8_feita"); AtualizarSinais();
                    AvisoNaTela.Mostrar("Missão concluída: Os Espiões da Liga · um amuleto torto · +30 de ouro", 4);
                },
                    (eu, "Eram de uma patrulha da Liga. Feridos. Um capataz saiu do poço e eles fugiram pelos juncos."),
                    ("Olavo", "...Um capataz. Do poço. E você acreditou."),
                    ("Olavo", "(pensa muito) Tá. Tá bom. Faz sentido. Eles mesmos puseram o capataz lá. Pra ninguém chegar perto da nascente."),
                    (eu, "Acho que não foi bem isso."),
                    ("Olavo", "É o que eles querem que você ache. Toma: um amuleto. Eu mesmo fiz. Protege de olho grande. E de espião. Às vezes."));
                return;
            }
            ConversaDeCampo.Abrir(null, ("Olavo", "Ainda usando o amuleto? Bom. Bebe água do rio só depois de ferver. Duas vezes. A Liga não gosta de água fervida."));
        }

        WorldClickTarget recado;
        void CriarPedrasDoVau()
        {
            var cobre = Saque.Secundaria;
            recado = Alvo("RecadoDoDito", NascenteDoRio.RecadoDoVau, Historia.Feito("n6_aceita") ? "Recolocar as pedras da travessia" : "Ler o recado na estaca", cobre, out _);
            recado.Interacting += actor =>
            {
                if (!Heroi(actor) || Historia.Feito("n6_feita")) return;
                if (!Historia.Feito("n6_aceita"))
                {
                    Historia.Marcar("n6_aceita");
                    AvisoNaTela.Mostrar(NascenteDoRio.RecadoDoDito, 7);
                    Mostrar("Pedras do Vau", "Nova missão · ache as 4 pedras lisas rio acima", cobre, 3.6f);
                    PedrasDoVau();
                    return;
                }
                if (NascenteDoRio.PedrasAchadas < NascenteDoRio.PedrasDoVau.Length) { Mostrar("Pedras do Vau " + NascenteDoRio.PedrasAchadas + "/" + NascenteDoRio.PedrasDoVau.Length, "Faltam pedras lisas, rio acima", cobre, 3f); return; }
                Recursos.Servico?.GastarRecurso(Recursos.PedraLisa, Mathf.Min(Recursos.Quantos(Recursos.PedraLisa), NascenteDoRio.PedrasDoVau.Length), "Pedras recolocadas.");
                Historia.Marcar("n6_feita"); ConsertarVau(); Ouro(40);
                EfeitosDeHabilidade.Explosao(recado.transform.position + Vector3.up, 1.4f, Agua, 30);
                Mostrar("A travessia voltou", "Vau das Pedras · um atalho para o leste", Agua, 4.5f);
                AvisoNaTela.Mostrar("Missão concluída: Pedras do Vau · +40 de ouro", 4);
                Sumir(recado);
            };
            if (Historia.Feito("n6_aceita")) PedrasDoVau();
        }
        void PedrasDoVau()
        {
            for (int i = 0; i < NascenteDoRio.PedrasDoVau.Length; i++)
            {
                if (Historia.Feito("n6_p" + i)) continue;
                int k = i;
                var pedra = Alvo("PedraLisa" + i, NascenteDoRio.PedrasDoVau[i], "Pegar a pedra lisa", Agua, out _);
                pedra.Interacting += actor =>
                {
                    if (!Heroi(actor) || Historia.Feito("n6_p" + k)) return;
                    Historia.Marcar("n6_p" + k);
                    Recursos.Ganhar(Recursos.PedraLisa, 1, pedra.transform.position);
                    int n = NascenteDoRio.PedrasAchadas, total = NascenteDoRio.PedrasDoVau.Length;
                    Mostrar("Pedras lisas " + n + "/" + total, n >= total ? "Leve à travessia caída" : "Rio acima, nas margens", Saque.Secundaria, 3f);
                    if (n >= total && recado != null) recado.Configure("Recolocar as pedras da travessia", 2.6f);
                    Sumir(pedra);
                };
            }
        }

        // The tipped cart of Téo (simple shapes: a box on its side and two wheels).
        void Carroca()
        {
            var at = Chao(NascenteDoRio.Carroca);
            var root = new GameObject("CarrocaTombada").transform; root.position = at; root.rotation = Quaternion.Euler(0, 35, 0);
            var madeira = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")); madeira.SetColor("_BaseColor", new Color(.42f, .28f, .17f));
            var caixa = GameObject.CreatePrimitive(PrimitiveType.Cube); caixa.transform.SetParent(root, false);
            caixa.transform.localPosition = new Vector3(0, .7f, 0); caixa.transform.localRotation = Quaternion.Euler(0, 0, 70); caixa.transform.localScale = new Vector3(1.2f, 2.6f, 1.4f);
            caixa.GetComponent<Renderer>().sharedMaterial = madeira; caixa.layer = 9;
            for (int i = 0; i < 2; i++)
            {
                var roda = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(roda.GetComponent<Collider>()); roda.transform.SetParent(root, false);
                roda.transform.localPosition = new Vector3(1.1f + i * .3f, .1f + i * .9f, i == 0 ? .9f : -.9f); roda.transform.localRotation = Quaternion.Euler(90, 0, i * 25);
                roda.transform.localScale = new Vector3(1.1f, .08f, 1.1f); roda.GetComponent<Renderer>().sharedMaterial = madeira;
            }
        }

        // ---------- Secret: the Bolha d'Água ----------
        void CriarSegredo()
        {
            if (Habilidades.Aprendeu("bolha")) return;
            var p = Chao(NascenteDoRio.Segredo);
            var go = new GameObject("SegredoDaBolha");
            go.transform.position = p;
            // Bubbles rising from a small spring among the rocks, and a soft blue light that breathes.
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 2.4f; main.startSpeed = .45f; main.startSize = new ParticleSystem.MinMaxCurve(.08f, .22f);
            main.startColor = new Color(.7f, .95f, 1f, .85f); main.maxParticles = 60; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission; emission.rateOverTime = 14;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = .55f; shape.rotation = new Vector3(-90, 0, 0);
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .6f, 1, 1.3f));
            var renderer = go.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = EfeitosDeHabilidade.Brilho;
            var light = new GameObject("Luz").AddComponent<Light>(); light.transform.SetParent(go.transform, false); light.transform.localPosition = Vector3.up * .8f;
            light.type = LightType.Point; light.color = Agua; light.range = 5; light.intensity = 1.6f; light.shadows = LightShadows.None;
            go.AddComponent<Respirar>().luz = light;
            segredo = go.AddComponent<WorldClickTarget>();
            segredo.Configure("Tocar as bolhas", 2.6f);
            var col = go.AddComponent<SphereCollider>(); col.radius = .9f; col.center = Vector3.up * .5f; col.isTrigger = false; go.layer = 0; WorldClickTarget.Atravessavel(col);
            segredo.Interacting += actor =>
            {
                if (world == null || actor != world.Hero.transform || Habilidades.Aprendeu("bolha")) return;
                EfeitosDeHabilidade.Explosao(go.transform.position + Vector3.up, 1.6f, Agua, 50);
                Habilidades.Aprender("bolha");
                WorldClickTarget.Extras.Remove(segredo);
                Destroy(go, .3f);
            };
            WorldClickTarget.Extras.Add(segredo);
        }

        static Vector3 Chao(Vector3 p)
        {
            if (Physics.Raycast(new Vector3(p.x, 40, p.z), Vector3.down, out var hit, 80, 1 << 8, QueryTriggerInteraction.Ignore)) return hit.point;
            return p;
        }

        sealed class Respirar : MonoBehaviour
        {
            public Light luz;
            void Update() { if (luz != null) luz.intensity = 1.2f + Mathf.Sin(Time.time * 2.2f) * .6f; }
        }
    }
}
