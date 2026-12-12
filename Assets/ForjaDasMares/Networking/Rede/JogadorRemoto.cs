using System.Collections.Generic;
using UnityEngine;

namespace ForjaDasMares.Networking
{
    // Another player, drawn on this phone (09/12/2026). Only while he is in the same area as you.
    // His body is a copy of your hero object with everything that plays removed (no input, movement, combat or
    // colliders): only the model, the animation and the weapon in hand, driven by his messages. The position is drawn
    // a tenth of a second behind, between two messages, so it moves smoothly even with an uneven connection.
    public sealed class JogadorRemoto : MonoBehaviour
    {
        public string Nome { get; private set; } = "";
        public RedeDoJogo.Pacote Ultimo { get; private set; }
        public Transform Corpo => corpo != null ? corpo.transform : null;
        // 10/12/2026 (shared world): his life on this phone is a stand-in the creatures can hit (MundoCompartilhado
        // sends the hit to him); when the last message came; how fast he moves (for the wolf's legs).
        public Health Vida => corpo != null ? vida : null;
        public float UltimaVez { get; private set; }
        public float Velocidade { get; private set; }
        public bool Recente => tem && Time.unscaledTime - UltimaVez < 3;
        GameObject lobo; Vector3 posAnterior;
        bool tem;

        struct Amostra { public float t; public Vector3 pos; public float giro; }
        readonly List<Amostra> amostras = new List<Amostra>();
        const float Atraso = .1f;

        GameObject corpo; HeroPresentation visual; HeroEquipment equip; Health vida; TextMesh placa; Transform raizDaPlaca, barraVida, barraFolego;
        string armaMostrada; int versaoDoCorpo = -1; RegionalWorld mundo;

        // PvP (CombateEntreJogadores): while hostile to you, a second collider on the creatures' layer lets your weapon
        // and abilities find his body; it stays on the players' side, so the creatures keep hitting him too.
        bool hostil; GameObject alvoPvp;
        public bool Hostil => hostil && corpo != null;
        public void DefinirHostil(bool sim, int camadaInimiga)
        {
            if (corpo == null || vida == null || sim == hostil) return;
            hostil = sim; vida.HostilAosJogadores = sim;
            if (alvoPvp == null)
            {
                alvoPvp = new GameObject("AlvoPvP"); alvoPvp.transform.SetParent(corpo.transform, false);
                var c = alvoPvp.AddComponent<CapsuleCollider>(); c.radius = .45f; c.height = 1.8f; c.center = Vector3.up * .9f;
            }
            alvoPvp.layer = camadaInimiga; alvoPvp.SetActive(sim);
        }

        // His weapon's Super, replayed on his body here (the look only; the damage happened on his phone).
        HeroCombat fantoche;
        public void SuperDoOutro(string arma, Vector3 direcao)
        {
            if (corpo == null || mundo == null) return;
            var inv = mundo.GetComponent<RegionalInventory>();
            var def = inv != null && inv.Catalog != null && !string.IsNullOrEmpty(arma) ? inv.Catalog.Find(arma) : null;
            if (def == null) return;
            if (fantoche == null)
            {
                var meu = mundo.Hero.GetComponent<HeroCombat>();
                fantoche = HeroCombat.Fantoche(corpo.transform, vida, meu != null ? meu.Pool : null, meu != null ? meu.WallMask : 0);
                if (visual != null) visual.FantocheDaSuper = fantoche;
            }
            fantoche.SuperDoOutro(def, direcao);
        }

        public void Receber(RedeDoJogo.Pacote p)
        {
            Ultimo = p; tem = true; UltimaVez = Time.unscaledTime; Nome = string.IsNullOrEmpty(p.nome) ? "Jogador" : p.nome;
            amostras.Add(new Amostra { t = Time.unscaledTime, pos = p.pos, giro = p.giro });
            if (amostras.Count > 30) amostras.RemoveAt(0);
        }

        void Update()
        {
            if (mundo == null) mundo = FindFirstObjectByType<RegionalWorld>();
            bool mesmaArea = tem && mundo != null && mundo.Hero != null && Ultimo.cena == mundo.gameObject.scene.name;
            if (!mesmaArea) { if (corpo != null) Destroy(corpo); corpo = null; return; }
            if (corpo == null && !Criar()) return;

            // position: between the two messages around "now - Atraso"
            float alvo = Time.unscaledTime - Atraso; Vector3 pos = amostras[amostras.Count - 1].pos; float giro = amostras[amostras.Count - 1].giro;
            for (int i = amostras.Count - 1; i > 0; i--)
            {
                var a = amostras[i - 1]; var b = amostras[i];
                if (a.t <= alvo && alvo <= b.t)
                {
                    float k = Mathf.InverseLerp(a.t, b.t, alvo);
                    pos = Vector3.Lerp(a.pos, b.pos, k); giro = Mathf.LerpAngle(a.giro, b.giro, k); break;
                }
            }
            // a jump far away (teleport, area entry): no sliding across the map
            if ((corpo.transform.position - pos).sqrMagnitude > 25 * 25) corpo.transform.position = pos;
            corpo.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, giro, 0));
            var passo = pos - posAnterior; passo.y = 0; posAnterior = pos;
            Velocidade = Mathf.Lerp(Velocidade, Mathf.Min(passo.magnitude, 2) / Mathf.Max(Time.deltaTime, .001f), 1 - Mathf.Exp(-12 * Time.deltaTime));

            var u = Ultimo;
            visual.ApplyReplica((HeroState)u.estado, u.progresso, u.variante, u.versao, u.impacto, u.carga);
            if (vida != null) vida.SetReplicaState(Mathf.Max(0, u.vida), Mathf.Max(1, u.vidaMax));   // 0 when he fell: the creatures leave him
            if (u.arma != armaMostrada || ExpedicionarioCorpo.Version != versaoDoCorpo) MostrarArma();
            Montaria(u.montado == 1);
            if (fantoche != null) fantoche.PassoDoOutro(Time.deltaTime);
            if (placa != null) Placa(u);
        }

        // 11/12 (Fabricio approved): level + name (blue = your group, red = PvP / red name), a thin life bar and the
        // fôlego under it; hidden beyond 30 m so a full city stays clean.
        void Placa(RedeDoJogo.Pacote u)
        {
            var cam = Camera.main;
            bool ver = cam != null && (cam.transform.position - raizDaPlaca.position).sqrMagnitude < 30 * 30;
            if (raizDaPlaca.gameObject.activeSelf != ver) raizDaPlaca.gameObject.SetActive(ver);
            if (!ver) return;
            raizDaPlaca.rotation = Quaternion.LookRotation(raizDaPlaca.position - cam.transform.position);
            string texto = "<size=34><color=#e8c77a>Nv " + u.nivel + "</color></size>  " + Nome;
            if (placa.text != texto) placa.text = texto;
            var cor = hostil || (u.pvp & 1) != 0 ? new Color(1f, .36f, .3f) : new Color(.62f, .9f, 1f);
            if (placa.color != cor) placa.color = cor;
            Encher(barraVida, Mathf.Clamp01(u.vida / (float)Mathf.Max(1, u.vidaMax)), .045f, .07f);
            Encher(barraFolego, Mathf.Clamp01(u.folego / 100f), -.045f, .03f);
        }
        const float LarguraDaBarra = .9f;
        static void Encher(Transform barra, float k, float y, float altura)
        {
            barra.localScale = new Vector3(Mathf.Max(.001f, LarguraDaBarra * k), altura, 1);
            barra.localPosition = new Vector3(-LarguraDaBarra * .5f * (1 - k), y, -.002f);
        }
        static Material unlit;
        static Transform Quadro(Transform pai, string nome, Color cor, Vector3 pos, Vector2 tam)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); q.name = nome; Destroy(q.GetComponent<Collider>());
            if (unlit == null) { var sh = Shader.Find("Universal Render Pipeline/Unlit"); unlit = new Material(sh != null ? sh : Shader.Find("Sprites/Default")); }
            var r = q.GetComponent<MeshRenderer>(); r.sharedMaterial = unlit; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var b = new MaterialPropertyBlock(); b.SetColor("_BaseColor", cor); b.SetColor("_Color", cor); r.SetPropertyBlock(b);
            q.transform.SetParent(pai, false); q.transform.localPosition = pos; q.transform.localScale = new Vector3(tam.x, tam.y, 1);
            return q.transform;
        }

        void MostrarArma()
        {
            if (equip == null || mundo == null) return;
            var inv = mundo.GetComponent<RegionalInventory>();
            var def = inv != null && inv.Catalog != null && !string.IsNullOrEmpty(Ultimo.arma) ? inv.Catalog.Find(Ultimo.arma) : null;
            equip.MostrarArmasRemotas(def);
            armaMostrada = Ultimo.arma; versaoDoCorpo = ExpedicionarioCorpo.Version;
        }

        // His blue wolf (the same as yours, RegionalWorld.BuildMount), under his body while he rides.
        void Montaria(bool montado)
        {
            if (montado == (lobo != null)) return;
            if (!montado) { Destroy(lobo); lobo = null; return; }
            var prefab = Resources.Load<GameObject>("Animais/Lobo"); if (prefab == null) return;
            lobo = new GameObject("Montaria"); lobo.transform.SetParent(corpo.transform, false);
            var wolf = Instantiate(prefab, lobo.transform, false);
            wolf.transform.localScale *= 1.8f;
            foreach (var c in wolf.GetComponentsInChildren<Collider>()) c.enabled = false;
            lobo.AddComponent<MontariaLobo>().Configure(corpo.transform, wolf, () => Velocidade);
        }

        static readonly System.Type[] Manter =
        {
            typeof(Transform), typeof(Renderer), typeof(MeshFilter), typeof(Animator), typeof(HeroPresentation), typeof(HeroModelView),
            typeof(Health), typeof(HeroEquipment), typeof(EquipmentMeshView), typeof(ParticleSystem), typeof(LODGroup),
        };
        static bool Fica(Component c) { foreach (var t in Manter) if (t.IsInstanceOfType(c)) return true; return false; }

        bool Criar()
        {
            var molde = mundo.Hero.gameObject;
            var caixa = new GameObject("CaixaDoRemoto"); caixa.SetActive(false);
            corpo = Instantiate(molde, caixa.transform);
            corpo.name = "Remoto_" + Nome;
            // weapons out of the copied body first (they hang in its hand), then the copied body goes: the right one is
            // made again for this player (ExpedicionarioCorpo, with his gender)
            equip = corpo.GetComponent<HeroEquipment>();
            if (equip != null) equip.SoltarArmas(corpo.transform);
            foreach (var t in corpo.GetComponentsInChildren<Transform>(true)) if (t != null && t.name == "Expedicionario") DestroyImmediate(t.gameObject);
            // everything that plays goes: scripts first, then physics and the rest
            for (int passo = 0; passo < 3; passo++)
                foreach (var c in corpo.GetComponentsInChildren<Component>(true))
                {
                    if (c == null || Fica(c)) continue;
                    if (passo == 0 && !(c is MonoBehaviour)) continue;
                    DestroyImmediate(c);
                }
            foreach (var t in corpo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
            visual = corpo.GetComponent<HeroPresentation>(); vida = corpo.GetComponent<Health>();
            // a body the creatures can find and hit (on the hero's layer); the hit itself goes to him over the network
            // the layer the creatures look for: the one of the hero's own body collider (11/12: the root's layer was not it)
            var colisorDoHeroi = molde.GetComponentInChildren<Collider>();
            corpo.layer = colisorDoHeroi != null ? colisorDoHeroi.gameObject.layer : molde.layer;
            var capsula = corpo.AddComponent<CapsuleCollider>(); capsula.radius = .4f; capsula.height = 1.8f; capsula.center = Vector3.up * .9f;
            if (vida != null) vida.Configure(Mathf.Max(1, Ultimo.vidaMax), CombatFaction.Player);
            if (visual == null) { Destroy(caixa); corpo = null; return false; }
            visual.ReplicaGender = Ultimo.genero;
            visual.MostrarComoReplica(mundo.Hero.Selected);
            corpo.transform.SetParent(null, false);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(corpo, mundo.gameObject.scene);
            Destroy(caixa);
            corpo.transform.position = amostras.Count > 0 ? amostras[amostras.Count - 1].pos : Ultimo.pos;
            corpo.AddComponent<ExpedicionarioCorpo>();
            // 11/12: the blade's slashes and the special weapons' looks (drops, hearts...) follow his blows
            corpo.AddComponent<CortesDaEspada>().Configure(visual);
            armaMostrada = null; versaoDoCorpo = -1; lobo = null; posAnterior = corpo.transform.position;
            hostil = false; alvoPvp = null; fantoche = null;
            // level, name, life and fôlego above the head
            raizDaPlaca = new GameObject("Placa").transform; raizDaPlaca.SetParent(corpo.transform, false); raizDaPlaca.localPosition = Vector3.up * 2.3f;
            Quadro(raizDaPlaca, "Fundo", new Color(.05f, .03f, .02f, 1), new Vector3(0, .015f, 0), new Vector2(LarguraDaBarra + .04f, .14f));
            barraVida = Quadro(raizDaPlaca, "Vida", new Color(.85f, .16f, .14f, 1), Vector3.zero, new Vector2(LarguraDaBarra, .07f));
            barraFolego = Quadro(raizDaPlaca, "Folego", new Color(.25f, .85f, .8f, 1), Vector3.zero, new Vector2(LarguraDaBarra, .03f));
            var go = new GameObject("Nome"); go.transform.SetParent(raizDaPlaca, false); go.transform.localPosition = new Vector3(0, .11f, 0);
            placa = go.AddComponent<TextMesh>(); placa.anchor = TextAnchor.LowerCenter; placa.alignment = TextAlignment.Center; placa.richText = true;
            placa.characterSize = .05f; placa.fontSize = 48; placa.color = new Color(.62f, .9f, 1f);
            var fonte = Resources.Load<Font>("Fontes/Alegreya/static/Alegreya-Medium") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            placa.font = fonte; go.GetComponent<MeshRenderer>().sharedMaterial = fonte.material;
            return true;
        }

        void OnDestroy() { if (corpo != null) Destroy(corpo); }
    }
}
