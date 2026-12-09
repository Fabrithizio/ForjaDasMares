using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // Os Trilhos Velhos (Chapter 1, after the Nascente). The plan of the place, shared by the menu that builds it
    // (Forja/Mundo/Montar os Trilhos Velhos) and by the game: the old railway that crosses it from the Estação Antiga
    // (northwest) to the Vila da Foz (southeast), the branch line to the shunting yard where the guardian of the line
    // (the Custódio, taken by the Breu) stopped the Liga patrol, the named corners, the ambush in the narrow cut,
    // the stone map (Téo's side mission) and the pages of the line keeper's diary (side mission found in the world).
    // Compass: north = +Z (Bosque Luzente), east = +X.
    // 04/12/2026 (approved, claude/trilhos-proposta.md): the shape of the world map instead of a 128 m square. A band of
    // ~320 × 170 m along the railway, which cuts the place diagonally from the ruins of the Estação (northwest) to the
    // little lake by the Vila da Foz (southeast). Forest to the north and northeast (Bosque, Nascente), the red cliffs of
    // the canyon to the southwest (the Planalto above), ruins at the northwest end, the lake and the river at the southeast.
    public static class TrilhosVelhos
    {
        public const string Cena = "Area_Trilhos";
        public sealed class Canto
        {
            public readonly string nome, aviso; public readonly Vector2 centro; public readonly float raio; public readonly NascenteDoRio.Tipo tipo;
            public Canto(string n, float x, float z, float r, NascenteDoRio.Tipo t, string a) { nome = n; centro = new Vector2(x, z); raio = r; tipo = t; aviso = a; }
        }
        // Vala de Piche and Fosso Negro no longer burn (one sealed place per chapter: the Fenda of the Nascente).
        public static readonly Canto[] Cantos =
        {
            new Canto("Mirante do Desvio", 70, 60, 12, NascenteDoRio.Tipo.Seguro, "Lugar calmo · sem bichos por perto"),
            new Canto("Casa do Guarda-Linha", -30, 70, 11, NascenteDoRio.Tipo.Seguro, "Lugar calmo · sem bichos por perto"),
            new Canto("Vagões Tombados", -70, 40, 15, NascenteDoRio.Tipo.Perigo, "Ferrugem e dentes"),
            new Canto("Bosque de Ferro", 40, 30, 15, NascenteDoRio.Tipo.Perigo, "Sentinelas da linha"),
            new Canto("Corte Estreito", 60, -40, 9, NascenteDoRio.Tipo.Calmo, "Silêncio demais..."),
            new Canto("Trincheira dos Ecos", 20, -80, 12, NascenteDoRio.Tipo.Perigo, "O eco responde antes de você"),
            new Canto("Pátio de Manobras", -42, -40, 16, NascenteDoRio.Tipo.Chefe, "Onde a patrulha parou"),
            new Canto("Recanto da Pedra Antiga", -112, -5, 6, NascenteDoRio.Tipo.Segredo, "Uma pedra mais velha que os trilhos"),
            new Canto("Vala de Piche", 104, -10, 11, NascenteDoRio.Tipo.Perigo, "Piche e bichos grudados nele"),
            new Canto("Fosso Negro", -80, -30, 10, NascenteDoRio.Tipo.Perigo, "Escuro demais lá embaixo"),
            new Canto("Vagão do Tobias", -8, -12, 9, NascenteDoRio.Tipo.Seguro, "Lugar calmo · um vagão com fumaça na chaminé"),
            new Canto("Ponte de Ferro", 86, -70, 9, NascenteDoRio.Tipo.Calmo, "Ferro velho rangendo"),
            new Canto("Torre de Sinal", 100, 30, 13, NascenteDoRio.Tipo.Perigo, "A luz da torre ainda pisca"),
            new Canto("Lago do Mangue", 100, -130, 12, NascenteDoRio.Tipo.Calmo, "Água parada · o cheiro de seiva já chega"),
        };

        // The outline (from the world map), clockwise from the northwest ruins, and what each stretch is.
        public enum Borda { Ruinas, Mata, Lago, Penhasco }
        public static readonly Vector2[] Contorno =
        {
            new Vector2(-150, 130), new Vector2(-110, 150), new Vector2(-60, 140), new Vector2(-20, 122), new Vector2(20, 106), new Vector2(70, 96), new Vector2(100, 62),
            new Vector2(122, 22), new Vector2(140, -30), new Vector2(156, -80), new Vector2(150, -122), new Vector2(120, -150), new Vector2(80, -150), new Vector2(40, -130),
            new Vector2(0, -102), new Vector2(-40, -82), new Vector2(-80, -62), new Vector2(-120, -32), new Vector2(-150, 8), new Vector2(-166, 60), new Vector2(-162, 102),
        };
        public static Borda BordaDe(int i) => i < 2 ? Borda.Ruinas : i < 7 ? Borda.Mata : i < 11 ? Borda.Lago : i < 18 ? Borda.Penhasco : Borda.Ruinas;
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

        // The railway: the main line (northwest → southeast) and the branch to the shunting yard.
        // Both go on past the edge of the place, so the line looks like it continues.
        public static readonly Vector2[][] Trilhos =
        {
            new[] { new Vector2(-190, 138), new Vector2(-140, 110), new Vector2(-100, 85), new Vector2(-60, 55), new Vector2(-20, 30), new Vector2(10, 5),
                    new Vector2(40, -25), new Vector2(70, -55), new Vector2(100, -85), new Vector2(125, -115), new Vector2(165, -155) },
            new[] { new Vector2(10, 5), new Vector2(-12, -14), new Vector2(-30, -30), new Vector2(-42, -40) },
        };
        // Dirt roads to the north exit (Bosque) and the northeast exit (Nascente).
        public static readonly Vector2[][] Estradas =
        {
            new[] { new Vector2(-30, 175), new Vector2(-30, 125), new Vector2(-28, 90), new Vector2(-24, 60), new Vector2(-20, 30) },
            new[] { new Vector2(120, 112), new Vector2(84, 72), new Vector2(70, 60), new Vector2(40, 30), new Vector2(10, 5) },
        };
        // The little lake by the Foz (deep: closed by the builder's water blocks).
        public static readonly Vector2 Lago = new Vector2(100, -130); public const float RaioDoLago = 11;

        public static readonly Vector3 Chegada = new Vector3(76, .1f, 64);
        public static readonly Vector3 Chefe = new Vector3(-42, 0, -40);
        public static readonly Vector3 Emboscada = new Vector3(60, 0, -40);
        public static readonly Vector3 Pedra = new Vector3(-112, 0, -5);
        // Side mission "A Última Viagem": the note in the keeper's house and three pages of his diary.
        public static readonly Vector3 Bilhete = new Vector3(-26, 0, 66);
        public static readonly Vector3[] Paginas = { new Vector3(-82, 0, 20), new Vector3(82, 0, -46), new Vector3(0, 0, -88) };
        public static readonly string[] Diario =
        {
            "\"O último trem passou cantando. Depois dele, o sino da Estação ficou mudo. Ninguém sabe por quê.\"",
            "\"O Custódio não deixa mais ninguém passar. Ele, que cuidava da linha. Os olhos dele ficaram roxos.\"",
            "\"Vou para a Estação. Se a Raiz-Mãe de lá ainda vive, alguém precisa contar a ela que o sino se calou.\"",
        };
        // Where the wind took the pages (a hint in the journal, so nobody gets stuck looking for the last one).
        static readonly string[] OndeFoi = { "a oeste, perto dos vagões tombados", "a leste, perto dos trilhos", "ao sul, junto do penhasco vermelho" };
        public static string Pista()
        {
            for (int i = 0; i < Paginas.Length; i++) if (!Historia.Feito("m8_p" + i)) return "uma folha voou " + OndeFoi[i];
            return null;
        }
        public static int PaginasAchadas { get { int n = 0; for (int i = 0; i < 3; i++) if (Historia.Feito("m8_p" + i)) n++; return n; } }

        // ---------- Side missions and people of the Trilhos (approved 04/12/2026) ----------
        // A Patrulha Ferida: Cabo Lia, a Liga scout hiding in the keeper's house; she needs 2 healing potions.
        public static readonly Vector3 Lia = new Vector3(-33, 0, 72);
        // Carga Perdida (Brás): 3 crates of the last train among the tipped wagons.
        public static readonly Vector3[] CaixasDoBras = { new Vector3(-76, 0, 44), new Vector3(-64, 0, 32), new Vector3(-72, 0, 50) };
        public static int CaixasAchadas { get { int n = 0; for (int i = 0; i < CaixasDoBras.Length; i++) if (Historia.Feito("n10_c" + i)) n++; return n; } }
        // Os Núcleos do Tobias: an old engine driver living in a wagon; 3 cores of broken sentinels in the Bosque de Ferro.
        public static readonly Vector3 Tobias = new Vector3(-4, 0, -16);
        public static readonly Vector3[] Nucleos = { new Vector3(34, 0, 26), new Vector3(46, 0, 36), new Vector3(44, 0, 22) };
        public static int NucleosAchados { get { int n = 0; for (int i = 0; i < Nucleos.Length; i++) if (Historia.Feito("n11_n" + i)) n++; return n; } }
        // Lanternas da Linha (found): a note in the keeper's house, 4 lanterns along the line; then the trolley runs
        // between the Desvio (the junction) and the Lago da Foz.
        public static readonly Vector3 RecadoDasLanternas = new Vector3(-34, 0, 64);
        public static readonly Vector3[] Lanternas = { new Vector3(-100, 0, 89), new Vector3(-20, 0, 34), new Vector3(40, 0, -21), new Vector3(100, 0, -81) };
        public static int LanternasAcesas { get { int n = 0; for (int i = 0; i < Lanternas.Length; i++) if (Historia.Feito("n12_l" + i)) n++; return n; } }
        public static readonly Vector3 TroleDesvio = new Vector3(14, 0, 0), TroleLago = new Vector3(118, 0, -110);
        public const string RecadoDoGuarda = "\"As lanternas da linha apagaram. Sem elas o trole não anda: o freio não solta no escuro. Deixei o óleo aqui. — o guarda-linha\"";
        // Thoughts of the hero here; "tri_sino" is the second clue of the Cinco Sinos (a bell with a gear, on Tobias' wagon).
        public static readonly Vector3 SinoDoVagao = new Vector3(-12, 0, -8.8f);
        public static readonly (string id, Vector3 onde, float raio, string texto)[] Pensamentos =
        {
            ("tri_sino", SinoDoVagao, 5, "Outro sino. Igual ao da pedra perto da queda... Mas aqui tem uma engrenagem do lado, não uma semente."),
            ("tri_patio", new Vector3(-42, 0, -28), 14, "A locomotiva parou aqui e nunca mais saiu. Como se alguém tivesse puxado o freio de dentro."),
            ("tri_ponte", new Vector3(86, 0, -70), 8, "Essa ponte range como se fosse cair. E aguentou trem por cem anos."),
            ("tri_torre", new Vector3(100, 0, 30), 16, "A luz da torre pisca num ritmo... Três curtas, uma longa. Quem está mandando sinal?"),
            ("tri_canion", new Vector3(-20, 0, -86), 10, "Lá em cima do penhasco, terra vermelha até onde a vista alcança. Outro mundo começa ali."),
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
            if (scene.name == Cena && Object.FindFirstObjectByType<LugarDosTrilhos>() == null) new GameObject("LugarDosTrilhos").AddComponent<LugarDosTrilhos>();
        }
    }

    public sealed class LugarDosTrilhos : MonoBehaviour
    {
        static readonly Color Verde = new Color(.62f, 1f, .74f), Perigo = new Color(1f, .58f, .46f), Vermelho = new Color(1f, .36f, .3f),
            Antigo = new Color(.72f, .9f, 1f), Breu = new Color(.62f, .3f, 1f), Ferrugem = new Color(1f, .7f, .45f);
        RegionalWorld world; TrilhosVelhos.Canto atual;
        Text titulo, subtitulo; CanvasGroup faixa; float faixaTempo;
        readonly List<EnemyActor> emboscada = new List<EnemyActor>(); bool armada = true; float rearmar; bool chefeVisto;
        Image veu; float queima;
        readonly List<WorldClickTarget> alvos = new List<WorldClickTarget>();

        IEnumerator Start()
        {
            for (int i = 0; i < 300 && (world = FindFirstObjectByType<RegionalWorld>()) == null; i++) yield return null;
            while (world != null && world.Hero == null) yield return null;
            if (world == null) yield break;
            yield return null;
            Faixa();
            world.Enemies.Died += Morreu;
            CriarPedra();
            CriarDiario();
            CriarMissoes();
            foreach (var c in TrilhosVelhos.Cantos) if (c.tipo == NascenteDoRio.Tipo.Breu) CriarZonaDoBreu(c);
            if (Historia.Feito("m6_aceita") && !Historia.Feito("m6_custodio")) Mostrar("Trilhos Velhos", "Siga a linha. Alguma coisa parou a patrulha.", RusticHudTheme.Gold, 4f);
        }

        void OnDestroy()
        {
            if (world != null && world.Enemies != null) { world.Enemies.Died -= Morreu; }
            foreach (var a in alvos) if (a != null) WorldClickTarget.Extras.Remove(a);
        }

        void Update()
        {
            if (world == null || world.Hero == null || faixa == null) return;
            var hero = world.Hero.transform.position; var p = new Vector2(hero.x, hero.z);
            var canto = TrilhosVelhos.CantoEm(p, atual);
            if (canto != atual) { atual = canto; if (canto != null) Mostrar(canto.nome, canto.aviso, Cor(canto.tipo)); }
            if (!chefeVisto && (hero - TrilhosVelhos.Chefe).sqrMagnitude < 20 * 20) { chefeVisto = true; Mostrar("Custódio dos Trilhos", "Guardava a linha · agora é do Breu", Vermelho, 3.2f); }
            if (armada && world.Hero.Health.IsAlive && (hero - TrilhosVelhos.Emboscada).sqrMagnitude < 5 * 5) StartCoroutine(Emboscar());
            if (!armada)
            {
                emboscada.RemoveAll(a => a == null || !a.IsAlive);
                if (emboscada.Count == 0) { rearmar -= Time.deltaTime; if (rearmar <= 0 && (hero - TrilhosVelhos.Emboscada).sqrMagnitude > 20 * 20) armada = true; }
            }
            Queimar(p);
            Pensar(p);
            if (faixaTempo > 0)
            {
                faixaTempo -= Time.unscaledDeltaTime;
                faixa.alpha = Mathf.Clamp01(Mathf.Min((3.6f - faixaTempo) / .35f, faixaTempo / .7f));
            }
            else if (faixa.alpha > 0) faixa.alpha = 0;
        }

        static Color Cor(NascenteDoRio.Tipo t) =>
            t == NascenteDoRio.Tipo.Seguro ? Verde : t == NascenteDoRio.Tipo.Perigo ? Perigo : t == NascenteDoRio.Tipo.Chefe ? Vermelho : t == NascenteDoRio.Tipo.Segredo ? Antigo : t == NascenteDoRio.Tipo.Breu ? Breu : RusticHudTheme.Gold;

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
            var veil = new GameObject("VeuDoBreu", typeof(RectTransform)).GetComponent<RectTransform>();
            veil.SetParent(transform, false);
            var vc = veil.gameObject.AddComponent<Canvas>(); vc.renderMode = RenderMode.ScreenSpaceOverlay; vc.sortingOrder = 440;
            var full = new GameObject("Cor", typeof(RectTransform)).GetComponent<RectTransform>(); full.SetParent(veil, false);
            full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one; full.offsetMin = full.offsetMax = Vector2.zero;
            veu = full.gameObject.AddComponent<Image>(); veu.color = new Color(.25f, .05f, .35f, 0); veu.raycastTarget = false;
        }

        void Mostrar(string nome, string aviso, Color cor, float segundos = 3.6f)
        {
            if (titulo == null) return;
            titulo.text = nome.ToUpperInvariant(); titulo.color = cor;
            subtitulo.text = aviso ?? ""; subtitulo.color = Color.Lerp(cor, Color.white, .55f);
            faixaTempo = Mathf.Max(segundos, 1.2f);
        }

        // ---------- Breu zones (same rule as the Nascente: a part of the maximum life every second) ----------
        void Queimar(Vector2 p)
        {
            TrilhosVelhos.Canto dentro = null;
            foreach (var c in TrilhosVelhos.Cantos) if (c.tipo == NascenteDoRio.Tipo.Breu && Vector2.Distance(p, c.centro) < c.raio) dentro = c;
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
            int damage = Mathf.Max(1, Mathf.CeilToInt(health.Maximum * NascenteDoRio.QueimaDoBreu * .5f));
            health.ApplyPeriodicDamage(damage, "BREU");
            EfeitosDeHabilidade.Explosao(world.Hero.transform.position + Vector3.up * .4f, .5f, Breu, 6);
        }

        void CriarZonaDoBreu(TrilhosVelhos.Canto zona)
        {
            var center = Chao(new Vector3(zona.centro.x, 0, zona.centro.y));
            var root = new GameObject("ZonaDoBreu_" + zona.nome).transform; root.position = center;
            var ps = root.gameObject.AddComponent<ParticleSystem>();
            var main = ps.main; main.startLifetime = 4f; main.startSpeed = .35f; main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            main.startColor = new Color(.22f, .06f, .32f, .55f); main.maxParticles = 140; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission; emission.rateOverTime = 26;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = zona.raio; shape.rotation = new Vector3(-90, 0, 0);
            var colorOver = ps.colorOverLifetime; colorOver.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .3f), new GradientAlphaKey(0, 1) });
            colorOver.color = g;
            root.GetComponent<ParticleSystemRenderer>().sharedMaterial = EfeitosDeHabilidade.Brilho;
            var light = new GameObject("Luz").AddComponent<Light>(); light.transform.SetParent(root, false); light.transform.localPosition = Vector3.up * 2;
            light.type = LightType.Point; light.color = Breu; light.range = zona.raio * 1.4f; light.intensity = 2.2f; light.shadows = LightShadows.None;
            root.gameObject.AddComponent<Respirar>().luz = light;
            var cristal = new GameObject("CristalDoBreu"); cristal.transform.SetParent(root, false);
            var col = cristal.AddComponent<SphereCollider>(); col.radius = 1f; col.center = Vector3.up; WorldClickTarget.Atravessavel(col);
            var target = cristal.AddComponent<WorldClickTarget>(); target.Configure("Cristal do Breu", 2.6f);
            target.Interacting += actor => { if (world != null && actor == world.Hero.transform) Mostrar("Cristal do Breu", "Forte demais. Ainda não dá para tocar nisto.", Breu, 2.6f); };
            WorldClickTarget.Extras.Add(target); alvos.Add(target);
        }

        // ---------- Ambush in the narrow cut ----------
        IEnumerator Emboscar()
        {
            armada = false; rearmar = 120;
            Mostrar("Emboscada!", "Saíram de baixo dos trilhos", Vermelho, 2.4f);
            EfeitosDeHabilidade.Tremer(.35f);
            var pool = world.Enemies;
            var tipos = new List<EnemyDefinition>();
            foreach (var id in new[] { "rato-ferrugem", "rato-ferrugem", "sentinela-trilhos", "fagulha", "rato-ferrugem" })
                for (int i = 0; i < pool.Capacity; i++) if (pool.DefinitionAt(i) != null && pool.DefinitionAt(i).enemyId == id) { tipos.Add(pool.DefinitionAt(i)); break; }
            var hero = world.Hero.transform;
            var frente = hero.forward; frente.y = 0; if (frente.sqrMagnitude < .01f) frente = Vector3.forward; frente.Normalize();
            for (int i = 0; i < tipos.Count; i++)
            {
                float angle = -110 + 220f * i / Mathf.Max(1, tipos.Count - 1);
                var point = hero.position + Quaternion.Euler(0, angle, 0) * frente * 5.5f;
                EfeitosDeHabilidade.Explosao(point + Vector3.up * .3f, 1.1f, Ferrugem, 26);
                yield return new WaitForSeconds(.18f);
                var actor = pool.TrySpawn(tipos[i], point);
                if (actor != null) emboscada.Add(actor);
            }
        }

        // ---------- The Custódio (boss of the shunting yard) ----------
        void Morreu(EnemyActor actor)
        {
            if (actor == null) return;
            if (emboscada.Remove(actor)) world.GetComponent<RegionalInventory>()?.Service?.GrantRegionalEnemyExperience(actor.Health != null ? actor.Health.Nivel : 1);
            if (actor.Profile != null && actor.Profile.kind == EnemyKind.Boss) StartCoroutine(ChefeCaiu(actor.transform.position));
        }

        IEnumerator ChefeCaiu(Vector3 where)
        {
            EfeitosDeHabilidade.Tremer(.6f);
            EfeitosDeHabilidade.Explosao(where + Vector3.up, 2.4f, Ferrugem, 60);
            yield return new WaitForSeconds(.6f);
            if (Historia.Feito("m6_custodio")) yield break;
            Historia.Marcar("m6_custodio");
            world.GetComponent<RegionalInventory>()?.Service?.CollectRegionalGold(80);
            Mostrar("A linha está livre", "Volte ao Refúgio e conte à Nara", RusticHudTheme.Gold, 4.5f);
            yield return new WaitForSeconds(1.5f);
            // What the patrol left in the yard: they are alive, and went on to the station.
            AvisoNaTela.Mostrar("Riscado num vagão: \"Liga. Custódio tomado. Fomos para a Estação Antiga. Estamos vivos.\"", 6);
        }

        // ---------- Side missions and people of the Trilhos (approved 04/12/2026) ----------
        void Ouro(int n) => world.GetComponent<RegionalInventory>()?.Service?.CollectRegionalGold(n);
        void Sumir(WorldClickTarget a) { if (a == null) return; WorldClickTarget.Extras.Remove(a); alvos.Remove(a); Destroy(a.gameObject); }
        bool Heroi(Transform actor) => world != null && actor == world.Hero.transform;

        void CriarMissoes()
        {
            var cobre = Saque.Secundaria;
            Pessoa("Lia", TrilhosVelhos.Lia, FalarComLia, () => !Historia.Feito("n9_feita"));
            Pessoa("Tobias", TrilhosVelhos.Tobias, FalarComTobias, () => true);
            SinoNoVagao();
            // Carga Perdida (Brás): the crates only after he asked.
            if (Historia.Feito("n10_aceita") && !Historia.Feito("n10_feita"))
                for (int i = 0; i < TrilhosVelhos.CaixasDoBras.Length; i++)
                {
                    if (Historia.Feito("n10_c" + i)) continue;
                    int k = i;
                    var c = Alvo("CaixaDoBras" + i, TrilhosVelhos.CaixasDoBras[i], "Pegar a caixa do Brás (marca B)", cobre);
                    c.Interacting += actor =>
                    {
                        if (!Heroi(actor) || Historia.Feito("n10_c" + k)) return;
                        Historia.Marcar("n10_c" + k); Recursos.Ganhar(Recursos.CaixaDoBras, 1, c.transform.position);
                        int n = TrilhosVelhos.CaixasAchadas;
                        Mostrar("Caixas do Brás " + n + "/3", n >= 3 ? "Leve ao Brás, no Refúgio" : "Nos vagões tombados", cobre, 3f);
                        Sumir(c);
                    };
                }
            // Os Núcleos do Tobias: the cores glow in the broken sentinels of the Bosque de Ferro.
            if (Historia.Feito("n11_aceita") && !Historia.Feito("n11_feita"))
                for (int i = 0; i < TrilhosVelhos.Nucleos.Length; i++)
                {
                    if (Historia.Feito("n11_n" + i)) continue;
                    int k = i;
                    var c = Alvo("Nucleo" + i, TrilhosVelhos.Nucleos[i], "Tirar o núcleo da sentinela quebrada", Antigo);
                    c.Interacting += actor =>
                    {
                        if (!Heroi(actor) || Historia.Feito("n11_n" + k)) return;
                        Historia.Marcar("n11_n" + k); Recursos.Ganhar(Recursos.NucleoDeSentinela, 1, c.transform.position);
                        int n = TrilhosVelhos.NucleosAchados;
                        Mostrar("Núcleos " + n + "/3", n >= 3 ? "Leve ao Tobias, no vagão" : "No Bosque de Ferro", cobre, 3f);
                        Sumir(c);
                    };
                }
            // Lanternas da Linha (found): the keeper's note gives the oil; then the four lanterns; then the trolley.
            if (!Historia.Feito("n12_aceita"))
            {
                var recado = Alvo("RecadoDasLanternas", TrilhosVelhos.RecadoDasLanternas, "Ler o recado e pegar o óleo", cobre);
                recado.Interacting += actor =>
                {
                    if (!Heroi(actor) || Historia.Feito("n12_aceita")) return;
                    Historia.Marcar("n12_aceita"); Recursos.Ganhar(Recursos.OleoDeLanterna, 1, recado.transform.position);
                    AvisoNaTela.Mostrar(TrilhosVelhos.RecadoDoGuarda, 7);
                    Mostrar("Lanternas da Linha", "Nova missão · acenda as 4 lanternas ao longo da linha", cobre, 3.6f);
                    Sumir(recado);
                };
            }
            for (int i = 0; i < TrilhosVelhos.Lanternas.Length; i++) Lanterna(i);
            Trole(TrilhosVelhos.TroleDesvio, TrilhosVelhos.TroleLago, "Desvio");
            Trole(TrilhosVelhos.TroleLago, TrilhosVelhos.TroleDesvio, "Lago");
        }

        // A lantern on a post beside the line. Lit = a warm light (and the step saved).
        void Lanterna(int i)
        {
            var at = Chao(TrilhosVelhos.Lanternas[i]);
            var poste = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(poste.GetComponent<Collider>()); poste.name = "Lanterna" + i;
            poste.transform.position = at + Vector3.up * 1.3f; poste.transform.localScale = new Vector3(.14f, 1.3f, .14f);
            var ferro = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")); ferro.SetColor("_BaseColor", new Color(.25f, .22f, .2f));
            poste.GetComponent<Renderer>().sharedMaterial = ferro;
            var caixa = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(caixa.GetComponent<Collider>()); caixa.transform.SetParent(poste.transform, false);
            caixa.transform.localPosition = new Vector3(0, 1.1f, 0); caixa.transform.localScale = new Vector3(3, .22f, 3);
            var vidro = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            caixa.GetComponent<Renderer>().sharedMaterial = vidro;
            var luz = new GameObject("Luz").AddComponent<Light>(); luz.transform.position = at + Vector3.up * 2.9f;
            luz.type = LightType.Point; luz.color = new Color(1f, .8f, .45f); luz.range = 9; luz.intensity = 2.2f; luz.shadows = LightShadows.None;
            void Acesa(bool on) { luz.enabled = on; vidro.SetColor("_BaseColor", on ? new Color(1f, .85f, .5f) : new Color(.18f, .16f, .14f)); }
            bool acesa = Historia.Feito("n12_l" + i); Acesa(acesa);
            if (acesa || Historia.Feito("n12_feita")) return;
            int k = i;
            var go = new GameObject("AcenderLanterna" + i); go.transform.position = at;
            var col = go.AddComponent<SphereCollider>(); col.radius = .9f; col.center = Vector3.up; WorldClickTarget.Atravessavel(col);
            var t = go.AddComponent<WorldClickTarget>(); t.Configure("Acender a lanterna", 2.6f);
            WorldClickTarget.Extras.Add(t); alvos.Add(t);
            t.Interacting += actor =>
            {
                if (!Heroi(actor) || Historia.Feito("n12_l" + k)) return;
                if (!Historia.Feito("n12_aceita")) { Mostrar("Lanterna apagada", "Sem óleo. O guarda-linha devia ter algum na casa dele.", Antigo, 3f); return; }
                Historia.Marcar("n12_l" + k); Acesa(true);
                int n = TrilhosVelhos.LanternasAcesas;
                EfeitosDeHabilidade.Explosao(at + Vector3.up * 2.9f, .9f, new Color(1f, .8f, .45f), 20);
                if (n >= TrilhosVelhos.Lanternas.Length && !Historia.Feito("n12_feita"))
                {
                    Historia.Marcar("n12_feita"); Ouro(40);
                    if (Recursos.Quantos(Recursos.OleoDeLanterna) > 0) Recursos.Servico?.GastarRecurso(Recursos.OleoDeLanterna, 1, "Óleo usado.");
                    Mostrar("A linha acendeu", "O trole voltou a andar · Desvio ↔ Lago do Mangue", new Color(1f, .8f, .45f), 4.5f);
                    AvisoNaTela.Mostrar("Missão concluída: Lanternas da Linha · +40 de ouro", 4);
                }
                else Mostrar("Lanternas " + n + "/" + TrilhosVelhos.Lanternas.Length, "Siga a linha", Saque.Secundaria, 2.6f);
                WorldClickTarget.Extras.Remove(t); alvos.Remove(t); Destroy(go);
            };
        }

        // The trolley: a small cart on the rails. With the line lit it takes you to the other end.
        void Trole(Vector3 aqui, Vector3 destino, string nome)
        {
            var at = Chao(aqui);
            var carro = GameObject.CreatePrimitive(PrimitiveType.Cube); carro.name = "Trole" + nome; Destroy(carro.GetComponent<Collider>());
            carro.transform.position = at + Vector3.up * .55f; carro.transform.localScale = new Vector3(1.8f, .35f, 2.4f);
            var madeira = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")); madeira.SetColor("_BaseColor", new Color(.45f, .3f, .2f));
            carro.GetComponent<Renderer>().sharedMaterial = madeira;
            var alavanca = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(alavanca.GetComponent<Collider>()); alavanca.transform.SetParent(carro.transform, false);
            alavanca.transform.localPosition = new Vector3(0, 2.2f, 0); alavanca.transform.localScale = new Vector3(.08f, 3, .1f); alavanca.GetComponent<Renderer>().sharedMaterial = madeira;
            var col = carro.AddComponent<BoxCollider>(); WorldClickTarget.Atravessavel(col);
            var t = carro.AddComponent<WorldClickTarget>(); t.Configure("Andar de trole", 3f);
            WorldClickTarget.Extras.Add(t); alvos.Add(t);
            t.Interacting += actor =>
            {
                if (!Heroi(actor)) return;
                if (!Historia.Feito("n12_feita")) { Mostrar("Trole", "O freio não solta. A linha está escura.", Antigo, 3f); return; }
                StartCoroutine(Viajar(destino, nome == "Desvio" ? "Lago do Mangue" : "Desvio"));
            };
        }
        IEnumerator Viajar(Vector3 destino, string para)
        {
            Mostrar("Trole", "Rangendo pela linha até o " + para + "...", Antigo, 2.4f);
            EfeitosDeHabilidade.Tremer(.25f);
            yield return new WaitForSeconds(.8f);
            var motor = world.Hero.GetComponent<PlayerMotor>();
            if (motor != null) motor.Teleport(Chao(destino) + Vector3.right * 2.2f, world.Hero.transform.rotation);
        }

        // ---------- People ----------
        readonly Dictionary<string, TextMesh> sinais = new Dictionary<string, TextMesh>();
        readonly Dictionary<string, System.Func<bool>> presentes = new Dictionary<string, System.Func<bool>>();
        void Pessoa(string nome, Vector3 onde, System.Action falar, System.Func<bool> aqui)
        {
            if (!aqui()) { var antigo = GameObject.Find("NPC_" + nome); if (antigo != null) antigo.SetActive(false); return; }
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
            WorldClickTarget.Extras.Add(t); alvos.Add(t);
            var sinal = new GameObject("Sinal").AddComponent<TextMesh>(); sinal.transform.position = Chao(onde) + Vector3.up * 2.6f;
            sinal.fontSize = 80; sinal.characterSize = .06f; sinal.anchor = TextAnchor.MiddleCenter; sinal.fontStyle = FontStyle.Bold;
            sinais[nome] = sinal; AtualizarSinais();
        }
        void AtualizarSinais()
        {
            if (sinais.TryGetValue("Lia", out var l) && l != null)
            {
                l.text = !Historia.Feito("n9_aceita") ? "!" : !Historia.Feito("n9_feita") ? "?" : "";
                l.color = Historia.Feito("n9_aceita") && Recursos.Quantos(Recursos.PocaoCura) < 2 ? Missoes.Cinza : Saque.Secundaria;
            }
            if (sinais.TryGetValue("Tobias", out var o) && o != null)
            {
                o.text = !Historia.Feito("n11_aceita") ? "!" : !Historia.Feito("n11_feita") ? "?" : "";
                o.color = Historia.Feito("n11_aceita") && TrilhosVelhos.NucleosAchados < 3 ? Missoes.Cinza : Saque.Secundaria;
            }
        }
        float sinaisAte;
        void LateUpdate()
        {
            if (Time.unscaledTime > sinaisAte) { sinaisAte = Time.unscaledTime + 2; AtualizarSinais(); }
            var cam = Camera.main;
            foreach (var s in sinais.Values) if (s != null && cam != null) s.transform.rotation = cam.transform.rotation;
        }

        // Cabo Lia: a Liga scout left behind, wounded, hiding in the keeper's house. Two healing potions and she can
        // walk back to the Refúgio (Nara mentions her afterwards).
        void FalarComLia()
        {
            string eu = ConversaDeCampo.Eu;
            if (!Historia.Feito("n9_aceita"))
            {
                ConversaDeCampo.Abrir(() => { Historia.Marcar("n9_aceita"); AtualizarSinais(); Mostrar("A Patrulha Ferida", "Nova missão · 2 poções de cura para a Lia", Saque.Secundaria, 3.6f); },
                    ("Lia", "Para! ...Ah. Você não tem o olho roxo. Desculpa a faca."),
                    ("Lia", "Cabo Lia, da Liga. Batedora da patrulha que a Nara mandou. Os outros seguiram pra Estação. Eu fiquei."),
                    (eu, "Você está ferida."),
                    ("Lia", "A perna. O Custódio me pegou de raspão. Com duas poções de cura eu consigo voltar pro Refúgio sozinha."),
                    ("Lia", "A Iria faz, ou você mesmo, se ela te ensinou. Eu espero aqui. Não tenho muita escolha."));
                return;
            }
            if (!Historia.Feito("n9_feita"))
            {
                if (Recursos.Quantos(Recursos.PocaoCura) < 2)
                { ConversaDeCampo.Abrir(null, ("Lia", "Duas poções de cura. A Iria, na fonte do Refúgio, faz. Ou você mesmo, com três ervas-luz cada.")); return; }
                ConversaDeCampo.Abrir(() =>
                {
                    Recursos.Servico?.GastarRecurso(Recursos.PocaoCura, 2, "Poções entregues à Lia.");
                    Ouro(60); Historia.Marcar("n9_feita"); AtualizarSinais();
                    AvisoNaTela.Mostrar("Missão concluída: A Patrulha Ferida · +60 de ouro", 4);
                    var corpo = GameObject.Find("NPC_Lia"); if (corpo != null) corpo.SetActive(false);
                    if (sinais.TryGetValue("Lia", out var sl) && sl != null) sl.gameObject.SetActive(false);
                },
                    ("Lia", "(bebe as duas de uma vez e faz careta) ...A Iria podia pôr mel nisso."),
                    ("Lia", "Escuta. Antes de eu ser pega: o sino da Estação não está só mudo. Ele está rachado. Eu vi de longe."),
                    ("Lia", "E a luz da torre de sinal, a leste, pisca sozinha. Ninguém liga aquilo há anos."),
                    (eu, "Vai conseguir voltar?"),
                    ("Lia", "Vou. Toma, da Liga. E fala pra Nara que a Lia volta mancando, mas volta."));
                return;
            }
        }

        // Tobias: an old engine driver who lives in a wagon and talks to the machines. He wants three cores of broken
        // sentinels to wake one up as a guard for his wagon. He gives an old gear (the item of the Trilhos for the bells).
        void FalarComTobias()
        {
            string eu = ConversaDeCampo.Eu;
            if (!Historia.Feito("n11_aceita"))
            {
                ConversaDeCampo.Abrir(() => { Historia.Marcar("n11_aceita"); AtualizarSinais(); Mostrar("Os Núcleos do Tobias", "Nova missão · 3 núcleos de sentinela (Bosque de Ferro)", Saque.Secundaria, 3.6f); },
                    ("Tobias", "Shhh. Ela está dormindo. (aponta pra uma chaleira) A Dona Chaleira. Não acorda ela."),
                    ("Tobias", "Tobias. Maquinista. Aposentado, mas ninguém me avisou, então continuo aqui."),
                    ("Tobias", "As sentinelas da linha ficaram doidas com o Breu. Mas as quebradas, lá no Bosque de Ferro... essas ainda têm o núcleo bom."),
                    ("Tobias", "Me traz três núcleos. Eu acordo uma sentinela mansa. Ela vigia o vagão e eu durmo em paz. A Dona Chaleira também."),
                    (eu, "Elas não vão me atacar?"),
                    ("Tobias", "As inteiras vão. As quebradas só reclamam."));
                return;
            }
            if (!Historia.Feito("n11_feita"))
            {
                if (TrilhosVelhos.NucleosAchados < 3)
                { ConversaDeCampo.Abrir(null, ("Tobias", "Três núcleos. Bosque de Ferro, pro nordeste, onde as árvores têm sinal de trem enfiado. Cuidado com as inteiras.")); return; }
                ConversaDeCampo.Abrir(() =>
                {
                    Recursos.Servico?.GastarRecurso(Recursos.NucleoDeSentinela, Mathf.Min(3, Recursos.Quantos(Recursos.NucleoDeSentinela)), "Núcleos entregues ao Tobias.");
                    Recursos.Ganhar(Recursos.Engrenagem, 1, world.Hero.transform.position); Ouro(40);
                    Historia.Marcar("n11_feita"); AtualizarSinais(); Sentinela();
                    AvisoNaTela.Mostrar("Missão concluída: Os Núcleos do Tobias · engrenagem velha · +40 de ouro", 4);
                },
                    ("Tobias", "Três! Olha o brilho. Ainda batem, sabia? Como coração."),
                    ("Tobias", "(encaixa, aperta, bate duas vezes com a chave) ...Acorda, menina. Acorda."),
                    ("Tobias", "Pronto. Ela gostou de você. Toma: uma engrenagem velha. Achei no vagão quando cheguei. Tinha um sino desenhado na parede, do lado dela."),
                    (eu, "Um sino?"),
                    ("Tobias", "Ali, ó. Na parede. Mais velho que a tinta. Eu nunca entendi. Você tem cara de quem entende essas coisas."));
                return;
            }
            ConversaDeCampo.Abrir(null, ("Tobias", "A sentinela está de olho. A Dona Chaleira ainda não confia nela. Dá tempo."));
        }
        // The tame sentinel that floats beside the wagon after the mission.
        void Sentinela()
        {
            var at = Chao(TrilhosVelhos.Tobias + new Vector3(3, 0, 2));
            var corpo = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(corpo.GetComponent<Collider>()); corpo.name = "SentinelaMansa";
            corpo.transform.position = at + Vector3.up * 1.6f; corpo.transform.localScale = new Vector3(.6f, .8f, .6f); corpo.transform.rotation = Quaternion.Euler(0, 45, 0);
            var m = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")); m.SetColor("_BaseColor", new Color(.8f, .62f, .32f));
            corpo.GetComponent<Renderer>().sharedMaterial = m; corpo.AddComponent<Flutuar>();
            var luz = new GameObject("Olho").AddComponent<Light>(); luz.transform.SetParent(corpo.transform, false);
            luz.type = LightType.Point; luz.color = Antigo; luz.range = 4; luz.intensity = 1.5f; luz.shadows = LightShadows.None;
        }
        void SinoNoVagao()
        {
            if (Historia.Feito("n11_feita")) Sentinela();
            // The bell with a gear, painted on the side of Tobias' wagon (the builder puts the wagon; this is the drawing).
            var at = Chao(TrilhosVelhos.SinoDoVagao);
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            var px = new Color32[64 * 64];
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float u = (x - 24) / 14f, v = (y - 34) / 20f;
                    bool sino = v > -1 && v < 1 && Mathf.Abs(u) < .45f + .55f * (1 - (v + 1) / 2) * (1 - (v + 1) / 2) + (v < -.75f ? .35f : 0);
                    float gx = x - 50, gy = y - 34, r = Mathf.Sqrt(gx * gx + gy * gy), ang = Mathf.Atan2(gy, gx);
                    bool engrenagem = (r < 7 && r > 3) || (r >= 7 && r < 9.5f && Mathf.Repeat(ang * 8 / (2 * Mathf.PI), 1) < .5f);
                    px[y * 64 + x] = sino || engrenagem ? new Color32(235, 220, 190, 255) : new Color32(0, 0, 0, 0);
                }
            tex.SetPixels32(px); tex.Apply();
            var placa = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(placa.GetComponent<Collider>()); placa.name = "SinoDoVagao";
            placa.transform.position = at + Vector3.up * 1.4f; placa.transform.rotation = Quaternion.Euler(0, 0, 0); placa.transform.localScale = new Vector3(1.1f, 1.1f, 1);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); mat.SetTexture("_BaseMap", tex);
            mat.SetFloat("_AlphaClip", 1); mat.SetFloat("_Cutoff", .5f); mat.EnableKeyword("_ALPHATEST_ON");
            placa.GetComponent<Renderer>().sharedMaterial = mat;
        }

        float pensarAte;
        void Pensar(Vector2 p)
        {
            if (Time.time < pensarAte) return;
            pensarAte = Time.time + .5f;
            foreach (var t in TrilhosVelhos.Pensamentos)
                if (!Pensamentos.Teve(t.id) && (p - new Vector2(t.onde.x, t.onde.z)).sqrMagnitude < t.raio * t.raio) { Pensamentos.Pensar(t.id, t.texto); break; }
        }

        // ---------- Clickable things ----------
        WorldClickTarget Alvo(string nome, Vector3 at, string texto, Color cor)
        {
            var go = new GameObject(nome); go.transform.position = Chao(at);
            var col = go.AddComponent<SphereCollider>(); col.radius = .9f; col.center = Vector3.up * .8f; WorldClickTarget.Atravessavel(col);
            var luz = new GameObject("Luz").AddComponent<Light>(); luz.transform.SetParent(go.transform, false); luz.transform.localPosition = Vector3.up * 1.6f;
            luz.type = LightType.Point; luz.color = cor; luz.range = 4; luz.intensity = 1.6f; luz.shadows = LightShadows.None;
            go.AddComponent<Respirar>().luz = luz;
            var t = go.AddComponent<WorldClickTarget>(); t.Configure(texto, 2.6f);
            WorldClickTarget.Extras.Add(t); alvos.Add(t);
            return t;
        }

        // The stone map (Téo's side mission, but anyone who explores can find it): the lands of the other side.
        void CriarPedra()
        {
            if (Historia.Feito("m7_pedra")) return;
            var pedra = Alvo("PedraDoMapa", TrilhosVelhos.Pedra, "Olhar a pedra gravada", Antigo);
            pedra.Interacting += actor =>
            {
                if (world == null || actor != world.Hero.transform || Historia.Feito("m7_pedra")) return;
                Historia.Marcar("m7_pedra");
                EfeitosDeHabilidade.Explosao(pedra.transform.position + Vector3.up, 1.4f, Antigo, 40);
                Mostrar("A Pedra Gravada", "Um mapa. Rios, montanhas... e uma curva de rio que você conhece.", Antigo, 5f);
                AvisoNaTela.Mostrar("...É o caminho da minha vila. O mesmo rio. A mesma serra. Mas eu nunca estive aqui.", 6);
                WorldClickTarget.Extras.Remove(pedra); alvos.Remove(pedra);
                // The light goes out; the stone stays (it is part of the place).
                foreach (var l in pedra.GetComponentsInChildren<Light>()) Destroy(l.gameObject);
                Destroy(pedra);
            };
        }

        // Side mission "A Última Viagem": the line keeper's note and the three pages of his diary.
        void CriarDiario()
        {
            if (Historia.Feito("m8_feita")) return;
            var cobre = Saque.Secundaria;
            if (!Historia.Feito("m8_aceita"))
            {
                var bilhete = Alvo("BilheteDoGuarda", TrilhosVelhos.Bilhete, "Ler o bilhete na porta", cobre);
                bilhete.Interacting += actor =>
                {
                    if (world == null || actor != world.Hero.transform || Historia.Feito("m8_aceita")) return;
                    Historia.Marcar("m8_aceita");
                    Mostrar("A Última Viagem", "Nova missão · ache as 3 páginas do diário do guarda-linha", cobre, 3.6f);
                    AvisoNaTela.Mostrar("\"Fui embora com pressa. Perdi o diário pelo caminho, folha por folha. Quem achar, leia.\"", 6);
                    WorldClickTarget.Extras.Remove(bilhete); alvos.Remove(bilhete); Destroy(bilhete.gameObject);
                    CriarPaginas();
                };
            }
            else CriarPaginas();
        }

        void CriarPaginas()
        {
            for (int i = 0; i < TrilhosVelhos.Paginas.Length; i++)
            {
                if (Historia.Feito("m8_p" + i)) continue;
                int index = i;
                var alvo = Alvo("Pagina" + i, TrilhosVelhos.Paginas[i], "Pegar a página", Saque.Secundaria);
                Folha(alvo.transform);
                alvo.Interacting += actor =>
                {
                    if (world == null || actor != world.Hero.transform || Historia.Feito("m8_p" + index)) return;
                    Historia.Marcar("m8_p" + index);
                    int n = TrilhosVelhos.PaginasAchadas;
                    EfeitosDeHabilidade.Explosao(alvo.transform.position + Vector3.up, 1f, Saque.Secundaria, 24);
                    Mostrar("Página " + n + "/3", TrilhosVelhos.Diario[index], Saque.Secundaria, 5.5f);
                    WorldClickTarget.Extras.Remove(alvo); alvos.Remove(alvo); Destroy(alvo.gameObject);
                    if (n >= 3 && !Historia.Feito("m8_feita"))
                    {
                        Historia.Marcar("m8_feita");
                        world.GetComponent<RegionalInventory>()?.Service?.CollectRegionalGold(70);
                        Saque.SoltarRecurso(Recursos.Couro, 2, world.Hero.transform.position + Vector3.up);
                        AvisoNaTela.Mostrar("Missão concluída: A Última Viagem · +70 de ouro", 4);
                    }
                };
            }
        }

        // A page you can see from far: a sheet of paper floating and turning, with a thin column of light over it.
        static void Folha(Transform onde)
        {
            var papel = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(papel.GetComponent<Collider>());
            papel.name = "Papel"; papel.transform.SetParent(onde, false); papel.transform.localPosition = Vector3.up * .9f; papel.transform.localScale = new Vector3(.42f, .02f, .56f);
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", new Color(.96f, .92f, .8f));
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", new Color(.5f, .45f, .3f)); papel.GetComponent<Renderer>().sharedMaterial = m;
            papel.AddComponent<Flutuar>();
            var coluna = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(coluna.GetComponent<Collider>());
            coluna.name = "Coluna"; coluna.transform.SetParent(onde, false); coluna.transform.localPosition = Vector3.up * 3.5f; coluna.transform.localScale = new Vector3(.18f, 3.5f, .18f);
            var r = coluna.GetComponent<Renderer>(); r.sharedMaterial = EfeitosDeHabilidade.Brilho; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", new Color(1f, .85f, .45f, .35f)); r.SetPropertyBlock(block);
        }
        sealed class Flutuar : MonoBehaviour
        {
            float y0; void Start() => y0 = transform.localPosition.y;
            void Update() { transform.localPosition = new Vector3(0, y0 + Mathf.Sin(Time.time * 1.8f) * .15f, 0); transform.Rotate(8 * Time.deltaTime, 50 * Time.deltaTime, 0, Space.Self); }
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
