using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // Status icons (Fabricio, 03/12/2026): small round icons over the enemies and the training dummy for what they
    // are suffering (held, slowed, stunned, cracked armour, marked, burning...), and a row of the hero's own buffs and
    // troubles just above the ability bar (it follows the bar if the player moved it in EDITAR LAYOUT; same on the phone).
    // Red ring = bad, green ring = good. The seconds left are written under each icon. Pictures: Resources/Icones/Estados.
    public sealed class IconesDeEstado : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (FindFirstObjectByType<IconesDeEstado>() != null) return;
            var go = new GameObject("IconesDeEstado"); DontDestroyOnLoad(go); go.AddComponent<IconesDeEstado>();
        }

        const int MaxPorCorpo = 6;
        const float Alcance = 22f;
        Canvas canvas; RectTransform raiz;
        readonly List<Icone> pool = new List<Icone>(); int usados;
        readonly List<EstadosDeCombate.Estado> estados = new List<EstadosDeCombate.Estado>();
        readonly List<Health> corpos = new List<Health>(); float proximaBusca;
        static readonly Dictionary<string, Sprite> figuras = new Dictionary<string, Sprite>();
        HeroCombat heroi; RectTransform barra; float proximaBarra;

        sealed class Icone { public RectTransform rect; public Image img; public Text tempo; }

        void Awake()
        {
            canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 25;
            var scaler = gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            raiz = (RectTransform)transform;
            SceneManager.activeSceneChanged += (a, b) => { heroi = null; barra = null; corpos.Clear(); };
        }

        static Sprite Figura(string id)
        {
            if (figuras.TryGetValue(id, out var s)) return s;
            var t = Resources.Load<Texture2D>("Icones/Estados/" + id);
            s = t != null ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100) : null;
            figuras[id] = s; return s;
        }

        Icone Pegar()
        {
            if (usados < pool.Count) { var x = pool[usados++]; x.rect.gameObject.SetActive(true); return x; }
            var go = new GameObject("Estado", typeof(RectTransform)); go.transform.SetParent(raiz, false);
            var i = new Icone { rect = (RectTransform)go.transform };
            i.img = go.AddComponent<Image>(); i.img.raycastTarget = false; i.img.preserveAspect = true;
            i.tempo = RusticHudTheme.Label(go.transform, "Tempo", new Vector2(.5f, 0), new Vector2(0, -11), new Vector2(60, 20), "", 15, TextAnchor.MiddleCenter);
            var sombra = i.tempo.gameObject.AddComponent<Outline>(); sombra.effectColor = new Color(0, 0, 0, .9f);
            pool.Add(i); usados++;
            return i;
        }

        void LateUpdate()
        {
            usados = 0;
            var cam = Camera.main;
            if (heroi == null) heroi = FindFirstObjectByType<HeroCombat>();
            if (cam != null && heroi != null)
            {
                // Bodies around (searched twice a second): enemies and training dummies.
                if (Time.unscaledTime >= proximaBusca)
                {
                    proximaBusca = Time.unscaledTime + .5f; corpos.Clear();
                    foreach (var h in FindObjectsByType<Health>(FindObjectsSortMode.None))
                        if (h.IsAlive && (h.Faction == CombatFaction.Enemy || h.Faction == CombatFaction.Training) && (h.transform.position - heroi.transform.position).sqrMagnitude < Alcance * Alcance)
                            corpos.Add(h);
                }
                float escala = raiz.rect.width / Mathf.Max(1, Screen.width);
                foreach (var h in corpos)
                {
                    if (h == null || !h.IsAlive) continue;
                    var e = h.GetComponent<EstadosDeCombate>();
                    if (e == null) { if (h.ControlRemaining <= 0 && h.StunRemaining <= 0 && h.GetComponent<CombatAilments>() == null) continue; e = EstadosDeCombate.Of(h); }
                    e.Listar(estados);
                    if (estados.Count == 0) continue;
                    var tela = cam.WorldToScreenPoint(h.transform.position + Vector3.up * Altura(h));
                    if (tela.z <= 0) continue;
                    Linha(new Vector2(tela.x, tela.y) * escala, 38, false);
                }
                // The hero's own row, above the ability bar.
                var eu = heroi.Owner;
                var meus = eu != null ? eu.GetComponent<EstadosDeCombate>() : null;
                if (meus == null && eu != null && (eu.ControlRemaining > 0 || eu.StunRemaining > 0 || eu.ProtectionRemaining > 0)) meus = EstadosDeCombate.Of(eu);
                if (meus != null) { meus.Listar(estados); if (estados.Count > 0) Linha(PontoDaBarra(escala), 48, true); }
            }
            for (int i = usados; i < pool.Count; i++) if (pool[i].rect.gameObject.activeSelf) pool[i].rect.gameObject.SetActive(false);
        }

        static float Altura(Health h)
        {
            var c = h.GetComponentInChildren<Collider>();
            return c != null ? Mathf.Max(1.6f, c.bounds.max.y - h.transform.position.y + .45f) : 2.3f;
        }

        // Where the hero's row sits: just above the ability slots (or low in the middle if the bar is not found).
        Vector2 PontoDaBarra(float escala)
        {
            if (barra == null && Time.unscaledTime >= proximaBarra)
            {
                proximaBarra = Time.unscaledTime + 2;
                var go = GameObject.Find("SkillSlot2");
                barra = go != null ? go.transform as RectTransform : null;
            }
            if (barra != null && barra.gameObject.activeInHierarchy)
            {
                var cantos = new Vector3[4]; barra.GetWorldCorners(cantos);
                var c = barra.GetComponentInParent<Canvas>();
                var camUi = c != null && c.renderMode != RenderMode.ScreenSpaceOverlay ? c.worldCamera : null;
                Vector2 topo = RectTransformUtility.WorldToScreenPoint(camUi, (cantos[1] + cantos[2]) * .5f);
                return topo * escala + new Vector2(0, 44);
            }
            return new Vector2(raiz.rect.width * .5f, 190);
        }

        void Linha(Vector2 centro, float tamanho, bool heroiLinha)
        {
            int n = Mathf.Min(estados.Count, heroiLinha ? 10 : MaxPorCorpo);
            float passo = tamanho + 6, x0 = centro.x - (n - 1) * passo * .5f;
            for (int k = 0; k < n; k++)
            {
                var s = estados[k]; var i = Pegar();
                i.rect.anchorMin = i.rect.anchorMax = Vector2.zero; i.rect.pivot = new Vector2(.5f, .5f);
                i.rect.anchoredPosition = new Vector2(x0 + k * passo, centro.y); i.rect.sizeDelta = Vector2.one * tamanho;
                var fig = Figura(s.id);
                i.img.sprite = fig; i.img.color = fig != null ? Color.white : (s.bom ? new Color(.3f, .85f, .7f) : new Color(.9f, .35f, .25f));
                bool comTempo = s.restante > 0 && s.id != "queimando" && s.id != "sangrando" && s.id != "fratura";
                i.tempo.text = comTempo ? (s.restante < 10 ? s.restante.ToString("0.0") : Mathf.CeilToInt(s.restante).ToString()) : "";
                i.tempo.fontSize = heroiLinha ? 17 : 15;
            }
        }
    }
}

namespace ForjaDasMares.Networking
{
    // Keeps the talents of the hero playing here (from the saved profile) where the abilities read them while they
    // run (Talentos.Tem). Follows every change of the profile (new talent, redistribution, another hero).
    public sealed class TalentosDoHeroi : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (FindFirstObjectByType<TalentosDoHeroi>() != null) return;
            var go = new GameObject("TalentosDoHeroi"); DontDestroyOnLoad(go); go.AddComponent<TalentosDoHeroi>();
        }
        RegionalInventory inventario; int revisao = -1; string assinatura; float proximaBusca;
        void Update()
        {
            if (inventario == null)
            {
                if (Time.unscaledTime < proximaBusca) return;
                proximaBusca = Time.unscaledTime + 1; inventario = FindFirstObjectByType<RegionalInventory>(); revisao = -1;
                if (inventario == null) return;
            }
            if (inventario.Service == null || inventario.World == null || inventario.World.Hero == null || inventario.World.Hero.Current == null) return;
            if (inventario.Revision == revisao) return;
            revisao = inventario.Revision;
            var heroi = inventario.World.Hero.Current.heroId;
            var lista = HeroTalents.Escolhas(inventario.Service.Profile, heroi);
            string s = heroi + ":" + string.Join(",", lista);
            if (s == assinatura) return;
            assinatura = s; Talentos.Definir(lista);
        }
    }
}
