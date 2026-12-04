using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // The training dummy (03/12/2026, Fabricio: "ser o boneco de teste mesmo"). Every city has one (the scene's
    // "TrainingDummy"; a city without one gets one next to the arrival point). It is for testing the weapons and the
    // abilities, so it shows everything:
    //  - takes every hit and every ability (put on a layer the hero's attacks reach) and never dies (it refills itself);
    //  - moves: pushes and knockbacks slide it, pulls carry it, roots and stuns hold it; it wobbles on every hit;
    //  - a panel only while it is being hit (Fabricio, 03/12: no clutter on the screen): it opens on a hit, closes 10 s
    //    after the last one (or at once with its X; then it stays closed until the next round of hits): last hit, biggest hit, total, damage per second (last 5 s), hits, how far it
    //    was pushed, and every status on it with the seconds left (held, slowed, stunned, marked, vulnerable, shield,
    //    block, burning, bleeding, fracture, carried);
    //  - after the first hit a RESETAR button appears: back to its place, full life, no statuses, counters cleared;
    //  - without hits for 8 s it walks back to its place by itself, healed and clean (the counters stay to be read; the
    //    next hit starts a new count).
    public sealed class BonecoDeTreino : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Ligar() { SceneManager.sceneLoaded -= Abriu; SceneManager.sceneLoaded += Abriu; Garantir(); }
        static void Abriu(Scene cena, LoadSceneMode modo) => Garantir();

        // A city is a scene with a TownHub. Its dummy is the "TrainingDummy" object, or a new one.
        static void Garantir()
        {
            var hub = FindFirstObjectByType<TownHub>();
            if (hub == null) return;
            if (FindFirstObjectByType<BonecoDeTreino>() != null) return;
            var dummy = GameObject.Find("TrainingDummy");
            if (dummy == null)
            {
                Vector3 at = hub.ArrivalPoints != null && hub.ArrivalPoints.Length > 0 ? hub.ArrivalPoints[0] + new Vector3(6, 0, 4) : hub.transform.position + new Vector3(6, 0, 4);
                dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                dummy.name = "TrainingDummy"; dummy.transform.position = at + Vector3.up;
                Debug.Log("BONECO: esta cidade não tinha boneco de treino; criei um em " + at);
            }
            dummy.AddComponent<BonecoDeTreino>();
        }

        const float Volta = 8f, RaioMaximo = 12f;
        Health health; EstadosDeCombate estados; HeroCombat heroi;
        Vector3 casa, velocidade; Quaternion rotacaoCasa; float baseY;
        Vector3 inclinacao, giro; // wobble: a spring that tilts it away from each hit
        float ultimoGolpe = -99, inicio = -1, total, maior, ultimo, maiorEmpurrao; int golpes; string ultimoTexto = "—";
        readonly Queue<(float t, float dano)> recentes = new Queue<(float, float)>();
        bool voltando, sessaoFechada = true, fechado; float mostrarAte = -1;
        const float Mostrar = 10f;
        GameObject painel; RectTransform painelRect; Text texto; Button botao;

        void Awake()
        {
            health = GetComponent<Health>();
            if (health == null) { health = gameObject.AddComponent<Health>(); health.Configure(100000, CombatFaction.Training); }
            estados = EstadosDeCombate.Of(health);
            var antigo = GetComponent<TrainingTargetMotion>(); if (antigo != null) antigo.enabled = false;
            casa = transform.position; rotacaoCasa = transform.rotation; baseY = casa.y;
            // 40% armour, like an enemy: so the Quebra-Couraça (−75%) shows in the numbers.
            health.ApplyAttributes(health.Maximum, .4f);
        }
        void OnEnable()
        {
            if (health == null) return;
            health.Impact += Empurrado;
            Health.DamageTaken += Tomou;
        }
        void OnDisable()
        {
            if (health != null) health.Impact -= Empurrado;
            Health.DamageTaken -= Tomou;
            if (painel != null) painel.SetActive(false);
        }
        void OnDestroy() { if (painel != null) Destroy(painel.transform.root.gameObject); }

        void Start()
        {
            heroi = FindFirstObjectByType<HeroCombat>();
            // The hero's blows and abilities only touch the layers in his target mask: put the dummy on one of them.
            if (heroi != null && (heroi.TargetMask & (1 << gameObject.layer)) == 0)
            {
                for (int l = 0; l < 32; l++)
                    if ((heroi.TargetMask & (1 << l)) != 0 && l != heroi.gameObject.layer)
                    { foreach (var t in GetComponentsInChildren<Transform>(true)) t.gameObject.layer = l; Debug.Log("BONECO: camada " + l + " (os golpes do herói alcançam)"); break; }
            }
            CriarPainel();
        }

        // ---------- What happens to it ----------
        void Empurrado(Vector3 direcao, float forca)
        {
            direcao.y = 0; if (direcao.sqrMagnitude < .0001f) return;
            velocidade += direcao.normalized * forca; // the same push an enemy without resistance takes (EnemyMotor)
            velocidade = Vector3.ClampMagnitude(velocidade, 10f);
            Balancar(direcao.normalized, forca * 6);
        }
        void Tomou(Health vitima, int dano, bool critico)
        {
            if (vitima != health || dano <= 0) return;
            float agora = Time.time;
            if (sessaoFechada) { NovaContagem(); sessaoFechada = false; }
            if (inicio < 0) inicio = agora;
            ultimoGolpe = agora; voltando = false; mostrarAte = agora + Mostrar;
            golpes++; total += dano; ultimo = dano; maior = Mathf.Max(maior, dano);
            recentes.Enqueue((agora, dano));
            string periodico = health.PeriodicDamageLabel;
            ultimoTexto = dano + (critico ? "  CRÍTICO" : "") + (periodico != null ? "  (" + periodico.ToLowerInvariant() + ")" : "");
            if (heroi != null) { var de = transform.position - heroi.transform.position; de.y = 0; if (de.sqrMagnitude > .01f) Balancar(de.normalized, critico ? 14 : 7); }
            // Never dies: tops itself up before the life runs out.
            if (health.Current < health.Maximum * .2f) health.Heal(health.Maximum);
            if (botao != null) botao.gameObject.SetActive(true);
        }
        void Balancar(Vector3 direcao, float graus)
        {
            var eixo = Vector3.Cross(Vector3.up, direcao);
            giro += eixo * Mathf.Clamp(graus, 0, 25) * 9f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            // Carried by a blow (pull, bull, whirlpool): goes where it is taken.
            if (health.Carried)
            {
                var para = health.CarriedTo - transform.position; para.y = 0;
                transform.position += para * Mathf.Min(1, 14 * dt); velocidade = Vector3.zero;
            }
            else if (velocidade.sqrMagnitude > .0004f)
            {
                var passo = velocidade * dt * (health.IsRooted || health.IsStunned ? 0 : 1);
                if (passo.sqrMagnitude > 0 && heroi != null && Physics.SphereCast(transform.position + Vector3.up * .2f, .35f, passo.normalized, out var bateu, passo.magnitude, heroi.WallMask, QueryTriggerInteraction.Ignore))
                { passo = passo.normalized * Mathf.Max(0, bateu.distance - .05f); velocidade = Vector3.zero; Balancar(-passo.normalized, 10); }
                transform.position += passo;
                velocidade = Vector3.MoveTowards(velocidade, Vector3.zero, 20f * dt);
            }
            // Back home by itself after a while without hits.
            if (!voltando && golpes > 0 && Time.time - ultimoGolpe > Volta && Fora()) voltando = true;
            if (voltando)
            {
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(casa.x, transform.position.y, casa.z), 4f * dt);
                if (!Fora()) { voltando = false; Limpo(); sessaoFechada = true; }
            }
            else if (golpes > 0 && Time.time - ultimoGolpe > Volta && !sessaoFechada) { Limpo(); sessaoFechada = true; }
            // Never too far from its place, and always on its feet.
            var deCasa = transform.position - casa; deCasa.y = 0;
            if (deCasa.magnitude > RaioMaximo) transform.position = new Vector3(casa.x, transform.position.y, casa.z) + deCasa.normalized * RaioMaximo;
            transform.position = new Vector3(transform.position.x, baseY, transform.position.z);
            maiorEmpurrao = Mathf.Max(maiorEmpurrao, Mathf.Min(deCasa.magnitude, RaioMaximo));
            // Wobble spring.
            giro += (-inclinacao * 90f - giro * 9f) * dt;
            inclinacao += giro * dt * Mathf.Deg2Rad;
            inclinacao = Vector3.ClampMagnitude(inclinacao, .45f);
            transform.rotation = Quaternion.AngleAxis(inclinacao.magnitude * Mathf.Rad2Deg, inclinacao.sqrMagnitude > 0 ? inclinacao.normalized : Vector3.right) * rotacaoCasa;
            while (recentes.Count > 0 && Time.time - recentes.Peek().t > 5f) recentes.Dequeue();
            AtualizarPainel();
        }
        bool Fora() { var d = transform.position - casa; d.y = 0; return d.sqrMagnitude > .01f; }

        // Back to normal: life, statuses (keeps the counters).
        void Limpo()
        {
            health.Restore(); estados.Limpar();
            velocidade = Vector3.zero;
        }
        void NovaContagem() { fechado = false; inicio = -1; total = maior = ultimo = maiorEmpurrao = 0; golpes = 0; recentes.Clear(); ultimoTexto = "—"; }
        public void Resetar()
        {
            transform.position = casa; transform.rotation = rotacaoCasa; inclinacao = giro = Vector3.zero;
            Limpo(); NovaContagem(); sessaoFechada = true; voltando = false;
            Physics.SyncTransforms();
            if (botao != null) botao.gameObject.SetActive(false);
            EfeitosDeHabilidade.Explosao(casa, 1.4f, RusticHudTheme.Gold, 25);
        }

        // ---------- The panel ----------
        void CriarPainel()
        {
            var canvasGo = new GameObject("BonecoDeTreino_Painel", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            // Top right, under the minimap; it grows downwards with its lines. Solid background (nothing shows through).
            var rect = RusticHudTheme.Rect(canvasGo.transform, "Painel", new Vector2(1, .70f), new Vector2(-20, 0), new Vector2(330, 300));
            rect.pivot = new Vector2(1, 1);
            var fundo = rect.gameObject.AddComponent<Image>(); fundo.color = new Color(.03f, .07f, .1f, 1f); fundo.raycastTarget = true;
            var borda = rect.gameObject.AddComponent<Outline>(); borda.effectColor = RusticHudTheme.Copper; borda.effectDistance = new Vector2(2, -2);
            painel = rect.gameObject; painelRect = rect;
            RusticHudTheme.Label(rect, "Titulo", new Vector2(.5f, 1), new Vector2(-10, -24), new Vector2(260, 28), "BONECO DE TREINO", 19, TextAnchor.MiddleCenter).color = RusticHudTheme.Gold;
            texto = RusticHudTheme.Label(rect, "Texto", new Vector2(.5f, 1), Vector2.zero, Vector2.zero, "", 15, TextAnchor.UpperLeft);
            var tr = texto.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.pivot = new Vector2(.5f, 1); tr.offsetMin = new Vector2(18, 64); tr.offsetMax = new Vector2(-18, -50);
            texto.supportRichText = true; texto.verticalOverflow = VerticalWrapMode.Truncate; texto.horizontalOverflow = HorizontalWrapMode.Wrap; texto.lineSpacing = 1.05f;
            botao = RusticHudTheme.Button(rect, "Resetar", new Vector2(.5f, 0), new Vector2(0, 30), new Vector2(200, 40), "RESETAR", Resetar);
            botao.gameObject.SetActive(false);
            var fechar = RusticHudTheme.Button(rect, "Fechar", new Vector2(1, 1), new Vector2(-24, -22), new Vector2(36, 32), "X", () => { fechado = true; painel.SetActive(false); });
            fechar.transform.SetAsLastSibling();
            painel.SetActive(false);
        }

        readonly StringBuilder sb = new StringBuilder(512);
        readonly List<EstadosDeCombate.Estado> lista = new List<EstadosDeCombate.Estado>();
        float proximoTexto;
        void AtualizarPainel()
        {
            if (painel == null) return;
            bool mostrar = !fechado && Time.time < mostrarAte && heroi != null && (heroi.transform.position - transform.position).sqrMagnitude < 25 * 25;
            if (painel.activeSelf != mostrar) painel.SetActive(mostrar);
            if (!mostrar || Time.unscaledTime < proximoTexto) return;
            proximoTexto = Time.unscaledTime + .1f;
            float dps = 0; foreach (var r in recentes) dps += r.dano; dps /= 5f;
            float duracao = inicio >= 0 ? Mathf.Max(.1f, ultimoGolpe - inicio) : 0;
            sb.Clear();
            sb.Append("Último golpe: <b>").Append(ultimoTexto).Append("</b>\n");
            sb.Append("Maior golpe: ").Append(Mathf.RoundToInt(maior)).Append("\n");
            sb.Append("Dano total: ").Append(Mathf.RoundToInt(total)).Append(golpes > 0 ? "  em " + duracao.ToString("0.0") + " s" : "").Append("\n");
            sb.Append("Dano por segundo (5 s): <b>").Append(Mathf.RoundToInt(dps)).Append("</b>\n");
            sb.Append("Golpes: ").Append(golpes).Append("   Empurrado até: ").Append(maiorEmpurrao.ToString("0.0")).Append(" m\n");
            float armadura = health.Armor * estados.Armadura * (GetComponent<CombatAilments>()?.DefenseScale ?? 1);
            sb.Append("Armadura: ").Append(Mathf.RoundToInt(armadura * 100)).Append("%").Append(estados.CouracaQuebrada ? "  <color=#FF9E40>(quebrada)</color>" : "").Append("\n");
            sb.Append("\n<color=#E8BD6E>Estados</color>\n");
            estados.Listar(lista);
            int n = lista.Count;
            foreach (var x in lista)
            {
                sb.Append(x.bom ? "<color=#7FE0C8>• " : "• ").Append(x.nome);
                if (x.id == "lento") sb.Append(" ").Append(Mathf.RoundToInt((1 - health.SlowMultiplier) * 100)).Append("%");
                if (x.id == "marca") sb.Append(" +").Append(Mathf.RoundToInt(estados.MarcaBonus * 100)).Append("%");
                if (x.id == "vulneravel") sb.Append(" +").Append(Mathf.RoundToInt(estados.VulneravelBonus * 100)).Append("%");
                if (x.id == "escudo") sb.Append(" (").Append(estados.EscudoValor).Append(")");
                if (x.id != "queimando" && x.id != "sangrando" && x.id != "fratura") sb.Append("  ").Append(x.restante.ToString("0.0")).Append(" s");
                if (x.bom) sb.Append("</color>");
                sb.Append("\n");
            }
            if (health.Carried) { sb.Append("• Sendo carregado\n"); n++; }
            if (n == 0) sb.Append("<color=#A3BFCC>nenhum</color>\n");
            if (golpes > 0 && !sessaoFechada) sb.Append("\n<color=#A3BFCC>Volta sozinho ").Append(Mathf.Max(0, Volta - (Time.time - ultimoGolpe)).ToString("0")).Append(" s sem golpes</color>");
            texto.text = sb.ToString();
            int linhas = 1; for (int i = 0; i < sb.Length; i++) if (sb[i] == '\n') linhas++;
            painelRect.sizeDelta = new Vector2(330, 50 + 64 + (linhas + 1) * 20);
        }
    }
}
