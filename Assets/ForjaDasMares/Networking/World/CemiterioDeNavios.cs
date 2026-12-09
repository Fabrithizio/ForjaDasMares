using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // O Cemitério de Navios (Chapter 1, main mission 13 "O Faroleiro", end of Act 1, approved 05/12/2026).
    // A beach of wrecks east of the Foz; a stone path goes out over the sea to the lighthouse islet. The path is under
    // water until the Capitão Afogado falls in the Costa (mission 12). On the islet: the Faroleiro (Bento), a grey
    // giant with the stolen bell of the Estação fused to his back. The fight (designed with Fabricio, 05/12):
    //  - the lighthouse beam sweeps the islet: standing in it burns; hide behind rocks and overturned hulls;
    //  - drowned sailors climb out of the sea; while any of them is alive, the Faroleiro heals;
    //  - the three tolls: 1… 2… 3, and whoever is in the open dies; only salt circles and the hulls protect;
    //  - right after a toll the four chains glow for a few seconds: break them all and the bell falls (he is stunned,
    //    the healing stops, the light goes out); then the fallen bell can be rung against him (stuns him);
    //  - every minute the tide rises for a while and more drowned come.
    public static class CemiterioDeNavios
    {
        public const string Cena = "Area_Cemiterio";
        public static readonly EstacaoAntiga.Canto[] Cantos =
        {
            new EstacaoAntiga.Canto("Entrada do Emaranhado", -90, 0, 12, NascenteDoRio.Tipo.Seguro, "Cem raízes mortas e nenhum pássaro"),
            new EstacaoAntiga.Canto("Raízes Retorcidas", -62, 30, 13, NascenteDoRio.Tipo.Perigo, "As raízes rangem sozinhas"),
            new EstacaoAntiga.Canto("Troncos Partidos", -56, -30, 13, NascenteDoRio.Tipo.Perigo, "Uma floresta de troncos mortos"),
            new EstacaoAntiga.Canto("Caminho de Raízes", 15, 0, 6, NascenteDoRio.Tipo.Calmo, "Só se abre quando o Breu recua"),
            new EstacaoAntiga.Canto("Raiz Oca", 70, 0, 24, NascenteDoRio.Tipo.Chefe, "A luz que mente"),
        };

        public static readonly Vector2[] Contorno =
        {
            new Vector2(-120, 60), new Vector2(-60, 70), new Vector2(-20, 40), new Vector2(-10, 8), new Vector2(40, 8), new Vector2(48, 24), new Vector2(70, 32), new Vector2(96, 22),
            new Vector2(102, 0), new Vector2(96, -22), new Vector2(70, -32), new Vector2(48, -24), new Vector2(40, -8), new Vector2(-10, -8), new Vector2(-20, -40), new Vector2(-60, -70),
            new Vector2(-120, -60), new Vector2(-130, 0),
        };
        public static VilaDaFoz.Borda BordaDe(int i) => i >= 16 ? VilaDaFoz.Borda.Mata : VilaDaFoz.Borda.Mar;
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

        public static readonly Vector2[][] Estradas =
        {
            new[] { new Vector2(-150, 0), new Vector2(-110, 0), new Vector2(-60, 0), new Vector2(-14, 0), new Vector2(44, 0), new Vector2(62, 0) },
        };
        public static readonly Vector2[][] Trilhos = new Vector2[0][];

        public static readonly Vector3 Chegada = new Vector3(-108, .1f, 0);
        public static readonly Vector3 Chefe = new Vector3(66, 0, 0);
        public static readonly Vector2 Farol = new Vector2(84, 6);
        public static readonly Vector2 Ilha = new Vector2(70, 0);
        public const float RaioDaIlha = 26;
        // Cover on the islet: three overturned hulls (also safe from the tolls) and big rocks.
        public static readonly Vector2[] Cascos = { new Vector2(58, 16), new Vector2(84, -14), new Vector2(60, -18) };
        // The four chain anchors, and the places where salt circles can appear.
        public static readonly Vector2[] Correntes = { new Vector2(56, 12), new Vector2(86, 16), new Vector2(86, -14), new Vector2(54, -12) };
        public static readonly Vector2[] Sal = { new Vector2(64, 10), new Vector2(76, 12), new Vector2(78, -6), new Vector2(64, -10), new Vector2(52, 2), new Vector2(70, -20), new Vector2(72, 20) };

        public static readonly (string id, Vector3 onde, float raio, string texto)[] Pensamentos =
        {
            ("cem_chegada", new Vector3(-100, 0, 0), 12, "Daqui dá pra ouvir a Raiz Oca. Não a luz. O vento batendo no sino lá dentro, devagar, como quem respira."),
            ("cem_cascos", new Vector3(-62, 0, 30), 12, "Cada raiz dessas já foi uma árvore viva. O Breu comeu todas por dentro."),
            ("cem_caminho", new Vector3(10, 0, 0), 8, "As raízes ainda estão sujas de Breu. Ontem estavam debaixo dele."),
            ("cem_ilha", new Vector3(50, 0, 0), 10, "Ele está lá em cima. Enorme. E o sino nas costas dele... é o sino da Estação."),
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
            if (scene.name == Cena && Object.FindFirstObjectByType<LugarDoCemiterio>() == null) new GameObject("LugarDoCemiterio").AddComponent<LugarDoCemiterio>();
        }
    }

    public sealed class LugarDoCemiterio : MonoBehaviour
    {
        static readonly Color Verde = new Color(.62f, 1f, .74f), Perigo = new Color(1f, .58f, .46f), Vermelho = new Color(1f, .36f, .3f), Luz = new Color(1f, .75f, .4f);
        RegionalWorld world; EstacaoAntiga.Canto atual;
        Text titulo, subtitulo, contagem; CanvasGroup faixa; float faixaTempo;
        readonly List<WorldClickTarget> alvos = new List<WorldClickTarget>();

        IEnumerator Start()
        {
            for (int i = 0; i < 300 && (world = FindFirstObjectByType<RegionalWorld>()) == null; i++) yield return null;
            while (world != null && world.Hero == null) yield return null;
            if (world == null) yield break;
            yield return null;
            Faixa();
            world.Enemies.Died += Morreu;
            if (Historia.Feito("m13_aceita") && !Historia.Feito("m13_chegou")) Historia.Marcar("m13_chegou");
            // The tide: the stone path is under water until the Capitão Afogado falls (mission 12).
            var mare = GameObject.Find("MareAlta");
            if (mare != null) mare.SetActive(!Historia.Feito("m12_feita"));
            if (!Historia.Feito("m12_feita")) Mostrar("Raízes fechadas", "O Breu cobre o caminho de raízes", RusticHudTheme.Gold, 4f);
            Arena();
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
            var canto = CemiterioDeNavios.CantoEm(p, atual);
            if (canto != atual) { atual = canto; if (canto != null) Mostrar(canto.nome, canto.aviso, canto.tipo == NascenteDoRio.Tipo.Seguro ? Verde : canto.tipo == NascenteDoRio.Tipo.Perigo ? Perigo : canto.tipo == NascenteDoRio.Tipo.Chefe ? Vermelho : RusticHudTheme.Gold); }
            if (!Historia.Feito("m13_ilha") && Historia.Feito("m13_aceita") && Vector2.Distance(p, CemiterioDeNavios.Ilha) < CemiterioDeNavios.RaioDaIlha) Historia.Marcar("m13_ilha");
            Pensar(p);
            Luta(hero);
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
            // The toll counter, big in the middle of the screen (its own canvas group: always visible while it counts).
            var cg = new GameObject("Badaladas", typeof(RectTransform)); cg.transform.SetParent(root, false);
            contagem = RusticHudTheme.Label((RectTransform)cg.transform, "Numero", new Vector2(.5f, .5f), new Vector2(0, 120), new Vector2(900, 120), "", 90, TextAnchor.MiddleCenter);
            contagem.fontStyle = FontStyle.Bold; contagem.raycastTarget = false; contagem.color = new Color(1f, .85f, .5f);
            var o3 = contagem.gameObject.AddComponent<Outline>(); o3.effectColor = new Color(0, 0, 0, .95f); o3.effectDistance = new Vector2(3, -3);
            var ignore = cg.AddComponent<CanvasGroup>(); ignore.ignoreParentGroups = true; ignore.blocksRaycasts = false;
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

        // ================== The fight with the Faroleiro ==================
        EnemyActor faroleiro; EnemyDefinition marujo;
        readonly List<EnemyActor> afogados = new List<EnemyActor>();
        Transform facho; float fachoAngulo; bool sinoCaiu; bool luzApagada;
        float proximaBadalada, proximaOnda, proximaMare, mareAte, curaAte, avisoLuzAte, janelaCorrentes, sinoPronto;
        int badalada; float badaladaEm;
        readonly List<GameObject> circulos = new List<GameObject>();
        readonly GameObject[] correntes = new GameObject[4]; readonly bool[] quebrada = new bool[4];
        GameObject sinoNoChao; Light luzDoFarol; Transform mar; float marY;

        void Arena()
        {
            for (int i = 0; i < world.Enemies.Capacity; i++) { var d = world.Enemies.DefinitionAt(i); if (d != null && d.enemyId == "marujo-afogado") marujo = d; }
            var agua = GameObject.Find("Rio"); if (agua != null) { mar = agua.transform; marY = mar.position.y; }
            var topo = new Vector3(CemiterioDeNavios.Farol.x, Chao(new Vector3(CemiterioDeNavios.Farol.x, 0, CemiterioDeNavios.Farol.y)).y + 14, CemiterioDeNavios.Farol.y);
            luzDoFarol = new GameObject("LuzDoFarol").AddComponent<Light>(); luzDoFarol.transform.position = topo;
            luzDoFarol.type = LightType.Point; luzDoFarol.color = Luz; luzDoFarol.range = 45; luzDoFarol.intensity = 3; luzDoFarol.shadows = LightShadows.None;
            // The beam: a long flat glowing blade from the lamp down to the ground, turning.
            facho = new GameObject("Facho").transform; facho.position = new Vector3(topo.x, Chao(topo).y + .1f, topo.z);
            var lamina = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(lamina.GetComponent<Collider>()); lamina.transform.SetParent(facho, false);
            lamina.transform.localPosition = new Vector3(0, .15f, 17); lamina.transform.localScale = new Vector3(5.5f, .05f, 34);
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000;
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One); m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetColor("_BaseColor", new Color(1f, .8f, .45f, .35f));
            lamina.GetComponent<Renderer>().sharedMaterial = m; lamina.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            facho.gameObject.SetActive(false);
            // The chains: glowing posts with a chain toward the lighthouse; clickable only in the window after a toll.
            for (int i = 0; i < 4; i++)
            {
                int k = i; var at = Chao(new Vector3(CemiterioDeNavios.Correntes[i].x, 0, CemiterioDeNavios.Correntes[i].y));
                var go = new GameObject("Corrente" + i); go.transform.position = at;
                // 09/12: a thick dark root from the ground up toward the Raiz Oca, where it holds the bell
                var pm = Raizes.Material(new Color(.22f, .17f, .13f), .2f, Color.black);
                var dir = (new Vector3(CemiterioDeNavios.Farol.x, at.y, CemiterioDeNavios.Farol.y) - at); var len = dir.magnitude * .55f; var fr = dir.normalized;
                var raiz = Raizes.Raiz(go.transform, "RaizDoSino", new List<Vector3> { Vector3.down * .6f, Vector3.up * 1.2f + fr * .6f, Vector3.up * 2.6f + fr * len * .45f, Vector3.up * 4.4f + fr * len }, .5f, .18f, pm, false, 400 + i);
                raiz.transform.localPosition = Vector3.zero;
                var col = go.AddComponent<CapsuleCollider>(); col.radius = .8f; col.height = 2.4f; col.center = Vector3.up * 1.2f; WorldClickTarget.Atravessavel(col);
                var t = go.AddComponent<WorldClickTarget>(); t.Configure("Partir a raiz", 3f);
                t.Interacting += actor => { if (Heroi(actor)) QuebrarCorrente(k); };
                WorldClickTarget.Extras.Add(t); alvos.Add(t);
                correntes[i] = go;
                go.SetActive(!Historia.Feito("m13_faroleiro"));
            }
        }

        bool LutaAtiva(Vector3 hero)
        {
            if (Historia.Feito("m13_faroleiro") || !Historia.Feito("m12_feita")) return false;
            if (faroleiro == null || !faroleiro.IsAlive)
            {
                faroleiro = null;
                foreach (var a in world.Enemies.Actors) if (a != null && a.IsAlive && a.Profile != null && a.Profile.enemyId == "faroleiro") { faroleiro = a; break; }
            }
            return faroleiro != null && Vector2.Distance(new Vector2(hero.x, hero.z), CemiterioDeNavios.Ilha) < CemiterioDeNavios.RaioDaIlha + 6;
        }

        void Luta(Vector3 hero)
        {
            bool ativa = LutaAtiva(hero);
            facho.gameObject.SetActive(ativa && !luzApagada);
            if (luzDoFarol != null) luzDoFarol.intensity = luzApagada ? 0 : 3 + Mathf.Sin(Time.time * .9f) * 1.2f;
            if (!ativa) { if (contagem != null && badalada == 0) contagem.text = ""; if (proximaBadalada == 0) return; ResetarLuta(); return; }
            if (proximaBadalada == 0) { proximaBadalada = Time.time + 18; proximaOnda = Time.time + 6; proximaMare = Time.time + 60; Mostrar("Bento, o Enraizado", "o guardião da Raiz Oca · tomado pelo Breu", Vermelho, 3.6f); }
            var vida = world.Hero.Health;

            // 1) The beam: it burns whoever stands in it in the open.
            if (!luzApagada)
            {
                fachoAngulo += Time.deltaTime * 26; facho.rotation = Quaternion.Euler(0, fachoAngulo, 0);
                var paraHeroi = new Vector3(hero.x - facho.position.x, 0, hero.z - facho.position.z);
                if (paraHeroi.magnitude < 34 && Vector3.Angle(facho.forward, paraHeroi) < 8 && !Coberto(hero, facho.position + Vector3.up * 14))
                {
                    if (Time.time > curaAte) { curaAte = Time.time + .5f; vida.ApplyPeriodicDamage(Mathf.Max(1, Mathf.RoundToInt(vida.Maximum * .03f)), "Luz do farol"); }
                    if (Time.time > avisoLuzAte) { avisoLuzAte = Time.time + 8; AvisoNaTela.Mostrar("A luz queima. Sai dela! Atrás das pedras, debaixo dos arcos de raiz.", 2.5f); }
                }
            }

            // 2) The drowned: while any is alive, the Faroleiro heals.
            afogados.RemoveAll(a => a == null || !a.IsAlive);
            if (Time.time > proximaOnda && marujo != null && !sinoCaiu)
            {
                proximaOnda = Time.time + (Time.time < mareAte ? 9 : 15);
                int n = Time.time < mareAte ? 3 : 2;
                for (int i = 0; i < n; i++)
                {
                    float ang = Random.Range(0f, Mathf.PI * 2); var at = new Vector3(CemiterioDeNavios.Ilha.x + Mathf.Cos(ang) * 20, 0, CemiterioDeNavios.Ilha.y + Mathf.Sin(ang) * 20);
                    var a = world.Enemies.TrySpawn(marujo, Chao(at)); if (a != null) afogados.Add(a);
                }
                if (afogados.Count > 0) AvisoNaTela.Mostrar("Enraizados brotam do Breu. Enquanto viverem, ele se cura.", 2.5f);
            }
            if (afogados.Count > 0 && !sinoCaiu && Time.time > curaAte + .5f && Time.frameCount % 60 == 0)
                faroleiro.Health.Heal(Mathf.RoundToInt(faroleiro.Health.Maximum * .012f * afogados.Count));

            // 3) The three tolls (only while the bell is on his back).
            if (!sinoCaiu && Time.time > proximaBadalada && badalada == 0) { badalada = 1; badaladaEm = Time.time; Circulos(); contagem.text = "1"; EfeitosDeHabilidade.Tremer(.2f); }
            if (badalada > 0)
            {
                float t = Time.time - badaladaEm;
                if (badalada == 1 && t > 1.6f) { badalada = 2; contagem.text = "2"; EfeitosDeHabilidade.Tremer(.25f); }
                else if (badalada == 2 && t > 3.2f)
                {
                    badalada = 0; contagem.text = "3"; EfeitosDeHabilidade.Tremer(.7f);
                    EfeitosDeHabilidade.Explosao(new Vector3(CemiterioDeNavios.Ilha.x, hero.y + 1, CemiterioDeNavios.Ilha.y), 4, Luz, 80);
                    if (!Protegido(hero)) { vida.PerderVida(vida.Current, true); AvisoNaTela.Mostrar("O som atravessou tudo. ...No aberto, ninguém aguenta a terceira.", 4); }
                    foreach (var c in circulos) if (c != null) Destroy(c); circulos.Clear();
                    proximaBadalada = Time.time + 22; janelaCorrentes = Time.time + 6;
                    if (System.Array.Exists(quebrada, q => !q)) Mostrar("As raízes do sino brilham!", "Parta-as agora (alguns segundos)", Luz, 3f);
                    StartCoroutine(Apagar(contagem, 1.2f));
                }
            }
            // Chains glow during the window.
            for (int i = 0; i < 4; i++)
                if (correntes[i] != null && !quebrada[i])
                {
                    var r = correntes[i].GetComponentInChildren<Renderer>(); if (r == null) continue;
                    r.transform.localScale = Vector3.one * (Time.time < janelaCorrentes ? 1 + Mathf.Sin(Time.time * 12) * .04f : 1); // throbs while it can be broken
                    r.sharedMaterial.SetColor("_EmissionColor", Time.time < janelaCorrentes ? Luz * (2 + Mathf.Sin(Time.time * 10)) : Color.black);
                }

            // 4) The tide: every minute it rises for twenty seconds (more drowned).
            if (Time.time > proximaMare) { proximaMare = Time.time + 60; mareAte = Time.time + 20; Mostrar("O Breu sobe", "Mais Enraizados vêm com ele", Perigo, 3f); }
            if (mar != null) mar.position = Vector3.MoveTowards(mar.position, new Vector3(mar.position.x, marY + (Time.time < mareAte ? .35f : 0), mar.position.z), Time.deltaTime * .3f);
        }

        IEnumerator Apagar(Text t, float s) { yield return new WaitForSeconds(s); if (t != null && badalada == 0) t.text = ""; }

        void ResetarLuta()
        {
            proximaBadalada = 0; badalada = 0; if (contagem != null) contagem.text = "";
            foreach (var c in circulos) if (c != null) Destroy(c); circulos.Clear();
            // If the hero fell or left, the fight starts over: chains back, bell back on his back.
            if (!Historia.Feito("m13_faroleiro"))
            {
                for (int i = 0; i < 4; i++) { quebrada[i] = false; if (correntes[i] != null) correntes[i].SetActive(true); }
                sinoCaiu = false; luzApagada = false; if (sinoNoChao != null) Destroy(sinoNoChao);
            }
        }

        bool Coberto(Vector3 hero, Vector3 fonte)
        {
            var alvo = hero + Vector3.up * 1.2f;
            return Physics.Linecast(fonte, alvo, out var hit, 1 << 9, QueryTriggerInteraction.Ignore) && (hit.point - alvo).sqrMagnitude > 1;
        }
        bool Protegido(Vector3 hero)
        {
            var p = new Vector2(hero.x, hero.z);
            foreach (var c in circulos) if (c != null && Vector2.Distance(p, new Vector2(c.transform.position.x, c.transform.position.z)) < 2.6f) return true;
            foreach (var c in CemiterioDeNavios.Cascos) if (Vector2.Distance(p, c) < 2.6f) return true;
            return false;
        }
        static Material vivaMat, discoMat;
        void Circulos()
        {
            var lista = new List<Vector2>(CemiterioDeNavios.Sal);
            for (int i = 0; i < 3 && lista.Count > 0; i++)
            {
                int k = Random.Range(0, lista.Count); var at = Chao(new Vector3(lista[k].x, 0, lista[k].y)); lista.RemoveAt(k);
                // 09/12: a circle of living root (green, glowing) sprouting from the ground, with a soft green glow inside
                var c = new GameObject("CirculoDeRaiz"); c.transform.position = at;
                if (vivaMat == null) vivaMat = Raizes.Material(Raizes.Viva, .3f, new Color(.25f, .8f, .2f));
                Raizes.Raiz(c.transform, "Anel", Raizes.Anel(Vector3.zero, 2.4f), .22f, .22f, vivaMat, false, k);
                var brilho = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(brilho.GetComponent<Collider>()); brilho.transform.SetParent(c.transform, false);
                brilho.transform.localPosition = Vector3.up * .04f; brilho.transform.localScale = new Vector3(4.6f, .01f, 4.6f);
                if (discoMat == null)
                {
                    discoMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    discoMat.SetFloat("_Surface", 1); discoMat.SetOverrideTag("RenderType", "Transparent"); discoMat.renderQueue = 3000;
                    discoMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha); discoMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One); discoMat.SetInt("_ZWrite", 0);
                    discoMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); discoMat.SetColor("_BaseColor", new Color(.4f, 1f, .35f, .28f));
                }
                brilho.GetComponent<Renderer>().sharedMaterial = discoMat; brilho.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                circulos.Add(c);
            }
            AvisoNaTela.Mostrar("Ele ergue os braços. Círculos de raiz viva no chão... ou debaixo de um arco de raiz!", 3);
        }

        void QuebrarCorrente(int i)
        {
            if (faroleiro == null || quebrada[i]) return;
            if (Time.time > janelaCorrentes) { AvisoNaTela.Mostrar("Dura demais. Só depois que o sino toca ela fica frágil.", 2.5f); return; }
            quebrada[i] = true; correntes[i].SetActive(false);
            EfeitosDeHabilidade.Explosao(correntes[i].transform.position + Vector3.up, 1.2f, Luz, 20);
            int restam = 0; foreach (var q in quebrada) if (!q) restam++;
            if (restam > 0) { Mostrar("Raiz partida", restam + " de 4 ainda presas", Luz, 2.5f); return; }
            // All four: the bell falls. He is stunned, the drowned stop healing him, the light goes out.
            sinoCaiu = true; luzApagada = true;
            faroleiro.Health.Stun(8);
            EfeitosDeHabilidade.Tremer(.8f);
            Mostrar("O sino caiu!", "Toque o sino contra ele · a luz apagou", Saque.Principal, 4f);
            foreach (var a in afogados) if (a != null && a.IsAlive) a.Health.PerderVida(a.Health.Current, true);
            SinoCaido(faroleiro.transform.position + faroleiro.transform.right * 3);
        }

        // The fallen bell: ringing it (click) stuns the Faroleiro for 3 seconds, every 20 seconds.
        void SinoCaido(Vector3 onde)
        {
            var at = Chao(onde);
            sinoNoChao = new GameObject("SinoCaido"); sinoNoChao.transform.position = at;
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor", new Color(.72f, .55f, .3f)); m.SetFloat("_Metallic", .8f); m.SetFloat("_Smoothness", .6f);
            var corpo = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(corpo.GetComponent<Collider>()); corpo.transform.SetParent(sinoNoChao.transform, false);
            corpo.transform.localPosition = new Vector3(0, .7f, 0); corpo.transform.localScale = new Vector3(1.4f, .7f, 1.4f); corpo.transform.localRotation = Quaternion.Euler(0, 0, 70);
            corpo.GetComponent<Renderer>().sharedMaterial = m;
            var col = sinoNoChao.AddComponent<SphereCollider>(); col.radius = 1.2f; col.center = Vector3.up * .7f; WorldClickTarget.Atravessavel(col);
            var t = sinoNoChao.AddComponent<WorldClickTarget>(); t.Configure("Tocar o sino", 3f);
            WorldClickTarget.Extras.Add(t); alvos.Add(t);
            t.Interacting += actor =>
            {
                if (!Heroi(actor) || faroleiro == null || !faroleiro.IsAlive) return;
                if (Time.time < sinoPronto) { AvisoNaTela.Mostrar("O sino ainda vibra. Espera.", 1.5f); return; }
                sinoPronto = Time.time + 20; faroleiro.Health.Stun(3);
                EfeitosDeHabilidade.Explosao(at + Vector3.up, 2.5f, Luz, 40); EfeitosDeHabilidade.Tremer(.4f);
                AvisoNaTela.Mostrar("O som volta contra ele. Ele cambaleia.", 2);
            };
        }

        // ================== He falls: Bento is freed ==================
        void Morreu(EnemyActor actor)
        {
            if (actor == null || actor.Profile == null || actor.Profile.enemyId != "faroleiro") return;
            StartCoroutine(FaroleiroCaiu(actor.transform.position));
        }
        IEnumerator FaroleiroCaiu(Vector3 where)
        {
            EfeitosDeHabilidade.Tremer(1f);
            EfeitosDeHabilidade.Explosao(where + Vector3.up * 2, 4, new Color(.7f, .6f, .9f), 120);
            yield return new WaitForSeconds(1.2f);
            if (Historia.Feito("m13_faroleiro")) yield break;
            Historia.Marcar("m13_faroleiro"); ResetarLuta(); luzApagada = true; facho.gameObject.SetActive(false);
            foreach (var c in correntes) if (c != null) c.SetActive(false);
            foreach (var a in afogados) if (a != null && a.IsAlive) a.Health.PerderVida(a.Health.Current, true);
            Ouro(300);
            string eu = ConversaDeCampo.Eu;
            ConversaDeCampo.Abrir(() =>
            {
                Recursos.Ganhar(Recursos.SinoDaEstacao, 1, where);
                Historia.Marcar("m13_sino");
                Mostrar("O sino da Estação", "Leve-o à Raiz-Mãe da Estação Antiga", Saque.Principal, 4.5f);
            },
                ("Bento", "(a casca racha e cai em pedaços, as raízes soltam dos ombros. Por baixo, um velho magro, de olhos claros, tremendo de frio)"),
                ("Bento", "...Que barulho é esse? Ah. É o vento nas folhas. Faz tanto tempo que eu não ouvia folha nenhuma sem o sino por cima."),
                (eu, "Você é quem guardava a Raiz Oca."),
                ("Bento", "Bento. Era esse o nome. O Amaro me deixou a luz quando subiu no último trem. 'Não deixa ela apagar.' Eu não deixei."),
                ("Bento", "Aí veio a escuridão pelas raízes. Ela entrou devagar. Dizia que a luz era pouca. Que eu precisava de um sino pra chamar quem estava perdido."),
                ("Bento", "Eu fui buscar o sino da Estação. E toquei. E eles vieram... direto pro Emaranhado. Toda noite. Eu não conseguia parar."),
                (eu, "Foi esse sino que me puxou pra cá. Três badaladas, de noite."),
                ("Bento", "(olha pra você por muito tempo) ...Não, filho. Eu toquei. Mas não fui eu quem te chamou."),
                ("Bento", "Quem chama mora lá em cima. No Sino Primeiro, nos picos. Eu só fazia eco. Toda badalada minha respondia a uma dele."),
                ("Bento", "Leva o sino de volta pra Estação. Ele é de lá. E me deixa aqui. Eu fico com a luz. Dessa vez, apagada."));
        }

        float pensarAte;
        void Pensar(Vector2 p)
        {
            if (Time.time < pensarAte) return;
            pensarAte = Time.time + .5f;
            foreach (var t in CemiterioDeNavios.Pensamentos)
                if (!Pensamentos.Teve(t.id) && (p - new Vector2(t.onde.x, t.onde.z)).sqrMagnitude < t.raio * t.raio) { Pensamentos.Pensar(t.id, t.texto); break; }
        }
        static Vector3 Chao(Vector3 p)
        {
            if (Physics.Raycast(new Vector3(p.x, 60, p.z), Vector3.down, out var hit, 120, 1 << 8, QueryTriggerInteraction.Ignore)) return hit.point;
            return p;
        }
    }
}
