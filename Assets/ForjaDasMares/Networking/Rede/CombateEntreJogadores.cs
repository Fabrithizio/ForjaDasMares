using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // PvP for testing (11/12/2026, Fabricio: "X1 na Arena e nome vermelho no mundo aberto ... testar o pvp para saber se é viável").
    //
    // · NOME VERMELHO: a switch in Social › PVP. It only counts outside the cities. Two players who both have it on can
    //   hit each other in the open world, and a fall there is a real fall.
    // · X1: a challenge (Social › PVP, or the menu over a player's name). Accepted → a ring of 14 m between the two,
    //   3 s of countdown, then the fight. Nobody dies: the hit that would bring you to 0 leaves you at 1 and you lose.
    //   Leaving the ring also loses. (A proper Arena das Raízes place comes when the map for it is chosen.)
    // · How a hit works: on your phone the other player's body turns hostile (your weapon can find it; the creatures still
    //   hit him), your weapon and abilities hit it normally, and the damage is sent to him. HIS phone checks it (is PvP on between us, same
    //   area, near enough, not too much at once) and takes it with his own armour and dodge. With the server, the server
    //   will make these same checks.
    // Numbers: full damage (Fabricio 11/12: "dano completo"), ring 14 m. The only limit is a sanity one: one hit never
    // more than your whole life (a number above that can only be a cheat).
    public sealed class CombateEntreJogadores : MonoBehaviour
    {
        public static CombateEntreJogadores Atual { get; private set; }
        const byte TGolpe = 30, TConvite = 31, TResposta = 32, TFim = 33;
        public const float RaioDoDuelo = 14f, FatorDeDano = 1f, MaximoPorGolpe = 1f;
        const ulong Ninguem = ulong.MaxValue;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            if (Atual != null) return;
            var go = new GameObject("CombateEntreJogadores"); DontDestroyOnLoad(go);
            Atual = go.AddComponent<CombateEntreJogadores>();
        }

        // ---------------- red name ----------------
        static bool nomeVermelho;
        public static bool NomeVermelho => nomeVermelho;
        public static void TrocarNomeVermelho()
        {
            nomeVermelho = !nomeVermelho;
            RedeDoJogo.Atual?.Sistema(nomeVermelho ? "Nome vermelho LIGADO: fora das cidades, quem também estiver vermelho pode te atacar."
                                                  : "Nome vermelho desligado.");
        }
        // What the others see: red only outside the cities.
        public static bool VermelhoAgora
        {
            get
            {
                if (!nomeVermelho) return false;
                var m = Atual != null ? Atual.mundo : null;
                return m != null && AreasDoMundo.Selvagem(m.gameObject.scene.name);
            }
        }

        // ---------------- duel state ----------------
        public static bool EmDuelo => Atual != null && Atual.rival != Ninguem;
        public static string RivalNome => Atual != null ? Atual.rivalNome : "";
        ulong rival = Ninguem; string rivalNome = ""; Vector3 centro; float comecaEm; int contagem;
        ulong convidei = Ninguem; float conviteAte;                  // the challenge I sent
        ulong meConvidou = Ninguem; string quemConvidou = ""; float recebidoAte;   // the challenge I received
        RectTransform popup; LineRenderer anel;

        RedeDoJogo rede; RegionalWorld mundo; int camadaInimiga = -1;
        float janela; int golpesNaJanela;

        void OnEnable() { Health.DamageTaken += DanoLocal; }
        void OnDisable() { Health.DamageTaken -= DanoLocal; if (rede != null) rede.MensagemDoMundo -= Chegou; }

        void Update()
        {
            if (rede == null) { rede = RedeDoJogo.Atual; if (rede == null) return; rede.MensagemDoMundo += Chegou; }
            if (mundo == null) { mundo = FindFirstObjectByType<RegionalWorld>(); camadaInimiga = -1; }
            if (mundo == null || mundo.Hero == null) { Anel(false); return; }
            if (camadaInimiga < 0) camadaInimiga = Camada();

            if (!rede.NaSala) { if (rival != Ninguem) Encerrar(null); convidei = meConvidou = Ninguem; Popup(false); }

            foreach (var j in rede.Remotos) if (j != null) j.DefinirHostil(Hostil(j), camadaInimiga);

            if (convidei != Ninguem && Time.unscaledTime > conviteAte) { convidei = Ninguem; rede.Sistema("O desafio não foi respondido."); }
            if (meConvidou != Ninguem && Time.unscaledTime > recebidoAte) { meConvidou = Ninguem; Popup(false); }
            Duelo();
        }

        // the enemy layer = the first layer your weapon hits
        int Camada()
        {
            var c = mundo.Hero.GetComponent<HeroCombat>();
            int mask = c != null ? c.TargetMask : 0;
            for (int i = 0; i < 32; i++) if ((mask & (1 << i)) != 0) return i;
            return 10;
        }

        JogadorRemoto Remoto(ulong quem) { foreach (var j in rede.Remotos) if (j != null && j.Ultimo.quem == quem) return j; return null; }

        // Can I hit this player (and he me)?
        bool Hostil(JogadorRemoto j)
        {
            if (j == null || !j.Recente || j.Corpo == null || mundo == null || j.Ultimo.cena != mundo.gameObject.scene.name) return false;
            if (rival == j.Ultimo.quem && Time.unscaledTime >= comecaEm) return true;
            return VermelhoAgora && (j.Ultimo.pvp & 1) != 0;
        }

        // ---------------- hits ----------------
        void DanoLocal(Health quem, int perdido, bool critico)
        {
            if (rede == null || !rede.NaSala || perdido <= 0 || quem == null) return;
            foreach (var j in rede.Remotos)
            {
                if (j == null || j.Vida != quem) continue;
                if (!Hostil(j) || Health.FonteAtual == null || Health.FonteAtual != mundo.Hero.Health) return;   // a creature's hit goes by MundoCompartilhado
                if (Time.unscaledTime > janela) { janela = Time.unscaledTime + 1; golpesNaJanela = 0; }
                if (++golpesNaJanela > 20) return;
                var de = mundo.Hero.transform.position;
                rede.EnviarMundo(TGolpe, j.Ultimo.quem, (ref FastBufferWriter w) => { w.WriteValueSafe(perdido); w.WriteValueSafe(critico); w.WriteValueSafe(de); });
                return;
            }
        }

        // His phone checks everything before taking it (the server will make the same checks).
        void ChegouGolpe(ulong de, FastBufferReader r)
        {
            r.ReadValueSafe(out int quanto); r.ReadValueSafe(out bool critico); r.ReadValueSafe(out Vector3 dePos);
            var j = Remoto(de); var h = mundo.Hero.Health;
            if (j == null || h == null || !h.IsAlive || !Hostil(j) || quanto <= 0) return;
            if ((j.Corpo.position - mundo.Hero.transform.position).sqrMagnitude > 30 * 30) return;   // too far for any weapon
            int dano = Mathf.Clamp(Mathf.RoundToInt(quanto * FatorDeDano), 1, Mathf.Max(1, Mathf.RoundToInt(h.Maximum * MaximoPorGolpe)));
            var estados = mundo.Hero.GetComponent<EstadosDeCombate>();
            if (estados != null && estados.Bloqueia(null, dano)) return;
            bool duelo = rival == de;
            if (duelo && dano >= h.Current)
            {
                h.PerderVida(h.Current - 1);
                Perdi("Você caiu");
                return;
            }
            h.ApplyDamage(dano);   // your own armour, shield and dodge count here
            TextoFlutuante.Mostrar(mundo.Hero.transform.position + Vector3.up * 2f, dano.ToString(), new Color(1f, .4f, .35f));
            if (!h.IsAlive) rede.Sistema("Você foi derrotado por " + j.Nome + ".");
        }

        // ---------------- X1 ----------------
        public static void Desafiar(ulong quem, string nome)
        {
            var a = Atual; if (a == null || a.rede == null || !a.rede.NaSala || a.mundo == null) return;
            var j = a.Remoto(quem);
            if (j == null || j.Ultimo.cena != a.mundo.gameObject.scene.name) { a.rede.Sistema("Para desafiar, " + nome + " precisa estar na mesma área que você."); return; }
            if (a.rival != Ninguem) { a.rede.Sistema("Você já está num X1."); return; }
            a.convidei = quem; a.conviteAte = Time.unscaledTime + 20;
            string meu = CampaignHome.CharacterName;
            a.rede.EnviarMundo(TConvite, quem, (ref FastBufferWriter w) => w.WriteValueSafe(meu ?? ""));
            a.rede.Sistema("Desafio de X1 enviado para " + nome + ".");
        }

        void ChegouConvite(ulong de, FastBufferReader r)
        {
            r.ReadValueSafe(out string nome);
            var j = Remoto(de);
            if (rival != Ninguem || j == null) { rede.EnviarMundo(TResposta, de, (ref FastBufferWriter w) => { w.WriteValueSafe(false); w.WriteValueSafe(Vector3.zero); }); return; }
            meConvidou = de; quemConvidou = string.IsNullOrEmpty(nome) ? j.Nome : nome; recebidoAte = Time.unscaledTime + 20;
            rede.Sistema(quemConvidou + " te desafiou para um X1.");
            Popup(true);
        }

        void Responder(bool sim)
        {
            ulong para = meConvidou; meConvidou = Ninguem; Popup(false);
            var j = Remoto(para);
            if (para == Ninguem) return;
            if (!sim || j == null || j.Corpo == null) { rede.EnviarMundo(TResposta, para, (ref FastBufferWriter w) => { w.WriteValueSafe(false); w.WriteValueSafe(Vector3.zero); }); return; }
            var c = (mundo.Hero.transform.position + j.Corpo.position) * .5f;
            rede.EnviarMundo(TResposta, para, (ref FastBufferWriter w) => { w.WriteValueSafe(true); w.WriteValueSafe(c); });
            Comecar(para, j.Nome, c);
        }

        void ChegouResposta(ulong de, FastBufferReader r)
        {
            r.ReadValueSafe(out bool sim); r.ReadValueSafe(out Vector3 c);
            if (convidei != de) return;
            convidei = Ninguem;
            var j = Remoto(de);
            if (!sim || j == null) { rede.Sistema((j != null ? j.Nome : "O jogador") + " recusou o X1."); return; }
            // the centre comes from him: never far from where we both are
            if ((c - mundo.Hero.transform.position).sqrMagnitude > 40 * 40) c = (mundo.Hero.transform.position + j.Corpo.position) * .5f;
            Comecar(de, j.Nome, c);
        }

        void Comecar(ulong quem, string nome, Vector3 c)
        {
            rival = quem; rivalNome = nome; centro = c; comecaEm = Time.unscaledTime + 3; contagem = 4;
            rede.Sistema("X1 contra " + nome + ": fique dentro do círculo. Quem cair ou sair, perde.");
            Anel(true);
        }

        void Duelo()
        {
            if (rival == Ninguem) { Anel(false); return; }
            var j = Remoto(rival);
            if (j == null || !j.Recente || j.Ultimo.cena != mundo.gameObject.scene.name) { Encerrar("O X1 acabou: " + rivalNome + " saiu."); return; }
            float falta = comecaEm - Time.unscaledTime;
            int n = Mathf.CeilToInt(falta);
            if (n != contagem && n >= 0) { contagem = n; AvisoNaTela.Mostrar(n > 0 ? n.ToString() : "LUTE!", .9f); }
            var h = mundo.Hero.Health;
            if (falta <= 0)
            {
                var d = mundo.Hero.transform.position - centro; d.y = 0;
                if (d.sqrMagnitude > RaioDoDuelo * RaioDoDuelo) { Perdi("Você saiu do círculo"); return; }
                if (h != null && !h.IsAlive) { Perdi("Você caiu"); return; }
            }
        }

        void Perdi(string porque)
        {
            ulong para = rival; string nome = rivalNome;
            rede.EnviarMundo(TFim, para, (ref FastBufferWriter w) => w.WriteValueSafe((byte)1));
            AvisoNaTela.Mostrar("DERROTA", 2.5f);
            Encerrar(porque + ": " + nome + " venceu o X1.");
        }

        void ChegouFim(ulong de, FastBufferReader r)
        {
            r.ReadValueSafe(out byte perdeu);
            if (de != rival || perdeu != 1) return;
            AvisoNaTela.Mostrar("VITÓRIA", 2.5f);
            Encerrar("Você venceu o X1 contra " + rivalNome + "!");
        }

        void Encerrar(string aviso)
        {
            rival = Ninguem; rivalNome = ""; Anel(false);
            if (!string.IsNullOrEmpty(aviso)) rede?.Sistema(aviso);
        }

        // ---------------- the ring ----------------
        void Anel(bool ligado)
        {
            if (!ligado) { if (anel != null) Destroy(anel.gameObject); anel = null; return; }
            if (anel == null)
            {
                anel = new GameObject("AnelDoX1").AddComponent<LineRenderer>();
                anel.sharedMaterial = EfeitosDeHabilidade.Brilho; anel.loop = true; anel.positionCount = 64; anel.widthMultiplier = .18f;
                anel.startColor = anel.endColor = new Color(1f, .45f, .2f, .9f);
                anel.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            for (int i = 0; i < 64; i++)
            {
                float a = i * Mathf.PI * 2 / 64;
                var p = centro + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * RaioDoDuelo;
                if (Physics.Raycast(p + Vector3.up * 8, Vector3.down, out var chao, 20, ~0, QueryTriggerInteraction.Ignore)) p.y = chao.point.y;
                anel.SetPosition(i, p + Vector3.up * .15f);
            }
        }

        // ---------------- the challenge popup ----------------
        void Popup(bool mostrar)
        {
            if (!mostrar) { if (popup != null) Destroy(popup.gameObject); popup = null; return; }
            if (popup != null) Destroy(popup.gameObject);
            var raiz = GameObject.Find("RegionSafeArea"); if (raiz == null) return;
            popup = RusticHudTheme.Rect((RectTransform)raiz.transform, "DesafioX1", new Vector2(.5f, 1), new Vector2(0, -110), new Vector2(420, 120));
            popup.pivot = new Vector2(.5f, 1);
            var g = RusticHudTheme.Panel(popup, new Color(.14f, .09f, .05f, .97f), 12); g.borderColor = RusticHudTheme.Gold; g.border = 2f; g.raycastTarget = true;
            var t = UiMercado.Texto(popup, "Texto", 16, 10, 388, 44, quemConvidou + " te desafiou para um X1.", 17, TextAnchor.MiddleCenter);
            t.color = new Color(1f, .9f, .7f); t.font = UiMercado.Alegreya ?? t.font;
            UiMercado.Botao(popup, "Aceitar", 30, 62, 170, 44, "ACEITAR", () => Responder(true), 15);
            UiMercado.Botao(popup, "Recusar", 220, 62, 170, 44, "RECUSAR", () => Responder(false), 15);
        }

        // ---------------- messages ----------------
        void Chegou(ulong de, byte tipo, FastBufferReader r)
        {
            if (mundo == null || mundo.Hero == null) return;
            switch (tipo)
            {
                case TGolpe: ChegouGolpe(de, r); break;
                case TConvite: ChegouConvite(de, r); break;
                case TResposta: ChegouResposta(de, r); break;
                case TFim: ChegouFim(de, r); break;
            }
        }
    }
}
