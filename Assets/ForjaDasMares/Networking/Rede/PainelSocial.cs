using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // The social side of a room (09/12/2026, Fabricio: "conversa e ver nome, imagem e vida dos aliados"):
    //  · Group frames on the left, under the mission card: each ally's portrait (his initial), name, life bar and,
    //    when he is in another area, where he is.
    //  · The chat: tabs Todos / Grupo / Sistema, a few last lines and a field to write. On PC it stays open at the
    //    bottom left while you are in a room (Enter writes, Enter again sends). On the phone it opens from the
    //    "Conversa" button; a new message shows for a few seconds under the place's banner.
    // Today the room is the group (up to 4). With channels (15–20 players) "Todos" and "Grupo" will split.
    public sealed class PainelSocial : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() { var go = new GameObject("PainelSocial"); DontDestroyOnLoad(go); go.AddComponent<PainelSocial>(); }

        static bool Cel => UnityEngine.Device.Application.isMobilePlatform;
        RectTransform raiz, grupo, chat; Text log, aviso; InputField campo; Button botao; int aba; float avisoAte, proximo;
        readonly List<Quadro> quadros = new List<Quadro>();
        readonly Button[] abas = new Button[3];
        Font alegreya, cinzel;
        bool inscrito;

        sealed class Quadro { public RectTransform r; public Text inicial, nome, vida, onde; public RectTransform barra; public RoundedHudGraphic fundo; }

        void Update()
        {
            var rede = RedeDoJogo.Atual; if (rede == null) return;
            if (!inscrito) { rede.NovaMensagem += Chegou; inscrito = true; }
            if (Time.unscaledTime >= proximo)
            {
                proximo = Time.unscaledTime + 1f;
                if (raiz == null) { var r = GameObject.Find("RegionSafeArea"); if (r != null) Montar((RectTransform)r.transform); }
            }
            if (raiz == null) return;
            bool naSala = rede.Estado == RedeDoJogo.Fase.NaSala;
            if (botao != null && botao.gameObject.activeSelf != naSala) botao.gameObject.SetActive(naSala);
            if (!naSala && chat.gameObject.activeSelf) Fechar();
            if (naSala && !Cel && !chat.gameObject.activeSelf && !fechadoNoPc) Abrir();
            Quadros(rede);
            if (aviso != null && aviso.gameObject.activeSelf && Time.unscaledTime > avisoAte) aviso.gameObject.SetActive(false);
            Teclado();
            // while typing, the hero's keys sleep
            bool digitando = campo != null && campo.isFocused;
            if (digitando != bloqueado) { bloqueado = digitando; Bloquear(digitando); }
        }
        bool bloqueado, fechadoNoPc; int enviadoEm = -10;

        // ---------- building ----------
        void Montar(RectTransform r)
        {
            raiz = r;
            alegreya = Resources.Load<Font>("Fontes/Alegreya/static/Alegreya-Medium"); cinzel = Resources.Load<Font>("Fontes/Cinzel/static/Cinzel-Bold");
            grupo = RusticHudTheme.Rect(r, "QuadrosDoGrupo", new Vector2(0, 1), Cel ? new Vector2(10, -262) : new Vector2(16, -236), new Vector2(230, 200));
            quadros.Clear();

            botao = RusticHudTheme.IconButton(r, "BotaoConversa", Vector2.one, new Vector2(-300, -20), HudSymbol.Scroll, () => { if (chat.gameObject.activeSelf) { Fechar(); fechadoNoPc = true; } else { Abrir(); fechadoNoPc = false; } });
            ((RectTransform)botao.transform).sizeDelta = new Vector2(52, 52);
            botao.gameObject.SetActive(false);

            aviso = RusticHudTheme.Label(r, "AvisoDeConversa", new Vector2(.5f, 1), new Vector2(0, -88), new Vector2(560, 22), "", 15, TextAnchor.MiddleCenter);
            aviso.rectTransform.pivot = new Vector2(.5f, 1); aviso.supportRichText = true; aviso.color = new Color(.95f, .92f, .82f);
            if (alegreya != null) aviso.font = alegreya;
            aviso.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .9f); aviso.gameObject.SetActive(false);

            // chat window
            var tam = Cel ? new Vector2(540, 236) : new Vector2(390, 190);
            chat = Cel ? RusticHudTheme.Rect(r, "Conversa", new Vector2(.5f, 1), new Vector2(0, -84), tam) : RusticHudTheme.Rect(r, "Conversa", Vector2.zero, new Vector2(16, 118), tam);
            var f = RusticHudTheme.Panel(chat, new Color(.1f, .065f, .035f, .86f), 12); f.borderColor = new Color(RusticHudTheme.Gold.r, RusticHudTheme.Gold.g, RusticHudTheme.Gold.b, .7f); f.border = 1.5f; f.raycastTarget = true;
            string[] nomes = { "Todos", "Grupo", "Sistema" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                abas[i] = RusticHudTheme.Button(chat, "Aba" + nomes[i], new Vector2(0, 1), new Vector2(8 + i * 86, -6), new Vector2(82, 26), nomes[i], () => { aba = k; Redesenhar(); });
                var t = abas[i].GetComponentInChildren<Text>(); t.fontSize = 13; if (alegreya != null) t.font = alegreya;
            }
            var fechar = RusticHudTheme.Button(chat, "Fechar", Vector2.one, new Vector2(-8, -6), new Vector2(28, 26), "×", () => { Fechar(); fechadoNoPc = true; });
            log = RusticHudTheme.Label(chat, "Linhas", new Vector2(0, 1), new Vector2(12, -38), new Vector2(tam.x - 24, tam.y - 88), "", Cel ? 15 : 14, TextAnchor.LowerLeft);
            log.supportRichText = true; log.horizontalOverflow = HorizontalWrapMode.Wrap; log.verticalOverflow = VerticalWrapMode.Truncate; log.color = new Color(.93f, .89f, .8f);
            if (alegreya != null) log.font = alegreya;
            // field + send
            var caixa = RusticHudTheme.Rect(chat, "Campo", Vector2.zero, new Vector2(8, 8), new Vector2(tam.x - 106, 38));
            var cg = RusticHudTheme.Panel(caixa, new Color(.05f, .035f, .02f, 1), 8); cg.borderColor = RusticHudTheme.Copper; cg.border = 1.2f; cg.raycastTarget = true;
            var texto = RusticHudTheme.Label(caixa, "Texto", Vector2.zero, Vector2.zero, Vector2.zero, "", 15, TextAnchor.MiddleLeft);
            texto.rectTransform.anchorMin = Vector2.zero; texto.rectTransform.anchorMax = Vector2.one; texto.rectTransform.offsetMin = new Vector2(8, 0); texto.rectTransform.offsetMax = new Vector2(-8, 0);
            texto.color = Color.white; texto.supportRichText = false;
            var dica = RusticHudTheme.Label(caixa, "Dica", Vector2.zero, Vector2.zero, Vector2.zero, Cel ? "Escreva uma mensagem..." : "Enter para escrever...", 14, TextAnchor.MiddleLeft);
            dica.rectTransform.anchorMin = Vector2.zero; dica.rectTransform.anchorMax = Vector2.one; dica.rectTransform.offsetMin = new Vector2(8, 0); dica.rectTransform.offsetMax = new Vector2(-8, 0);
            dica.color = new Color(1, 1, 1, .35f); dica.fontStyle = FontStyle.Italic;
            campo = caixa.gameObject.AddComponent<InputField>(); campo.textComponent = texto; campo.placeholder = dica; campo.targetGraphic = cg;
            campo.characterLimit = 120; campo.lineType = InputField.LineType.SingleLine; campo.shouldHideMobileInput = false;
            campo.caretColor = Color.white; campo.customCaretColor = true; campo.caretWidth = 2;
            campo.onEndEdit.AddListener(v => { if (Cel || EnterAgora()) Enviar(); });
            RusticHudTheme.Button(chat, "Enviar", new Vector2(1, 0), new Vector2(-8, 8), new Vector2(86, 38), "ENVIAR", Enviar);
            chat.gameObject.SetActive(false);
            Redesenhar();
        }

        static bool EnterAgora()
        {
            var k = UnityEngine.InputSystem.Keyboard.current;
            return k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame);
        }

        // ---------- chat ----------
        void Enviar()
        {
            if (campo == null) return;
            var t = campo.text; if (string.IsNullOrWhiteSpace(t)) return;
            RedeDoJogo.Atual?.EnviarMensagem(t, (byte)(aba == 1 ? 1 : 0));
            campo.text = ""; enviadoEm = Time.frameCount;
            if (!Cel) campo.DeactivateInputField();
        }
        void Teclado()
        {
            if (Cel || chat == null || !chat.gameObject.activeSelf || campo.isFocused) return;
            if (Time.frameCount - enviadoEm > 1 && EnterAgora()) { campo.Select(); campo.ActivateInputField(); }
        }
        void Abrir() { chat.gameObject.SetActive(true); chat.SetAsLastSibling(); Redesenhar(); }
        void Fechar() { if (chat != null) chat.gameObject.SetActive(false); if (bloqueado) { bloqueado = false; Bloquear(false); } }
        static void Bloquear(bool sim)
        {
            var w = FindFirstObjectByType<RegionalWorld>();
            var input = w != null && w.Hero != null ? w.Hero.GetComponent<ArenaInput>() : null;
            if (input != null) input.BlockCommands(sim);
        }

        void Chegou(RedeDoJogo.Mensagem m)
        {
            if (raiz == null) return;
            Redesenhar();
            if (chat.gameObject.activeSelf || m.canal == 2 && m.quem == ulong.MaxValue && !Cel) return;
            aviso.text = Linha(m); aviso.gameObject.SetActive(true); avisoAte = Time.unscaledTime + 5;
        }
        static string Linha(RedeDoJogo.Mensagem m)
        {
            if (m.canal == 2) return "<color=#9fd7ff>[Sistema]</color> " + m.texto;
            string cor = m.canal == 1 ? "#8fe08a" : "#f0c060";
            string tag = m.canal == 1 ? "[Grupo] " : "";
            return "<color=" + cor + ">" + tag + (string.IsNullOrEmpty(m.nome) ? "Jogador" : m.nome) + ":</color> " + m.texto;
        }
        void Redesenhar()
        {
            if (log == null || RedeDoJogo.Atual == null) return;
            var h = RedeDoJogo.Atual.Historico; var sb = new StringBuilder(); int n = 0;
            for (int i = h.Count - 1; i >= 0 && n < (Cel ? 7 : 6); i--)
            {
                var m = h[i];
                if (aba == 1 && m.canal == 2) continue;
                if (aba == 2 && m.canal != 2) continue;
                sb.Insert(0, Linha(m) + "\n"); n++;
            }
            log.text = sb.ToString().TrimEnd('\n');
            for (int i = 0; i < 3; i++) if (abas[i] != null) { var g = abas[i].GetComponent<RoundedHudGraphic>(); if (g != null) g.borderColor = i == aba ? RusticHudTheme.Gold : RusticHudTheme.Copper; }
        }

        // ---------- group frames ----------
        void Quadros(RedeDoJogo rede)
        {
            int i = 0;
            if (rede.Estado == RedeDoJogo.Fase.NaSala)
            {
                var mundo = FindFirstObjectByType<RegionalWorld>();
                string aqui = mundo != null ? mundo.gameObject.scene.name : "";
                foreach (var j in rede.Remotos)
                {
                    if (j == null) continue;
                    if (i >= quadros.Count) quadros.Add(NovoQuadro(i));
                    var q = quadros[i++]; var u = j.Ultimo;
                    if (!q.r.gameObject.activeSelf) q.r.gameObject.SetActive(true);
                    string nome = j.Nome; q.nome.text = nome; q.inicial.text = nome.Length > 0 ? nome.Substring(0, 1).ToUpperInvariant() : "?";
                    float f = u.vidaMax > 0 ? Mathf.Clamp01(u.vida / (float)u.vidaMax) : 0;
                    q.barra.anchorMax = new Vector2(f, 1);
                    q.vida.text = u.vida + " / " + u.vidaMax;
                    bool junto = u.cena == aqui;
                    q.onde.text = junto ? "" : "em " + NomeDaArea(u.cena);
                    q.fundo.color = junto ? new Color(.15f, .095f, .05f, .9f) : new Color(.1f, .08f, .06f, .7f);
                }
            }
            for (; i < quadros.Count; i++) if (quadros[i].r.gameObject.activeSelf) quadros[i].r.gameObject.SetActive(false);
        }

        Quadro NovoQuadro(int i)
        {
            var q = new Quadro();
            q.r = RusticHudTheme.Rect(grupo, "Aliado" + i, new Vector2(0, 1), new Vector2(0, -i * 58), new Vector2(226, 52));
            q.fundo = RusticHudTheme.Panel(q.r, new Color(.15f, .095f, .05f, .9f), 10); q.fundo.borderColor = new Color(.74f, .55f, .25f, .8f); q.fundo.border = 1.4f;
            var retrato = RusticHudTheme.Rect(q.r, "Retrato", new Vector2(0, .5f), new Vector2(6, 0), new Vector2(42, 42));
            var rg = RusticHudTheme.Panel(retrato, new Color(.24f, .16f, .09f, 1), 21); rg.borderColor = RusticHudTheme.Gold; rg.border = 2;
            q.inicial = RusticHudTheme.Label(retrato, "Inicial", Vector2.one * .5f, Vector2.zero, new Vector2(40, 40), "?", 22, TextAnchor.MiddleCenter);
            q.inicial.color = RusticHudTheme.Gold; if (cinzel != null) q.inicial.font = cinzel; q.inicial.verticalOverflow = VerticalWrapMode.Overflow;
            q.nome = RusticHudTheme.Label(q.r, "Nome", new Vector2(0, 1), new Vector2(56, -4), new Vector2(164, 20), "", 15, TextAnchor.MiddleLeft);
            q.nome.color = new Color(1f, .92f, .72f); q.nome.fontStyle = FontStyle.Bold; if (alegreya != null) q.nome.font = alegreya; q.nome.verticalOverflow = VerticalWrapMode.Overflow;
            q.onde = RusticHudTheme.Label(q.r, "Onde", new Vector2(1, 1), new Vector2(-8, -5), new Vector2(110, 16), "", 11, TextAnchor.MiddleRight);
            q.onde.color = new Color(.62f, .9f, 1f); q.onde.fontStyle = FontStyle.Italic;
            var trilho = RusticHudTheme.Rect(q.r, "Trilho", new Vector2(0, 0), new Vector2(56, 8), new Vector2(160, 14));
            var tg = RusticHudTheme.Panel(trilho, new Color(.05f, .03f, .02f, 1), 5); tg.borderColor = new Color(.45f, .32f, .15f); tg.border = 1;
            q.barra = RusticHudTheme.Rect(trilho, "Vida", Vector2.zero, Vector2.zero, Vector2.zero);
            q.barra.anchorMin = Vector2.zero; q.barra.anchorMax = Vector2.one; q.barra.offsetMin = new Vector2(1.5f, 1.5f); q.barra.offsetMax = new Vector2(-1.5f, -1.5f);
            var bg = RusticHudTheme.Panel(q.barra, new Color(.78f, .16f, .12f, 1), 4); bg.gradient = true; bg.topColor = new Color(.95f, .35f, .25f, 1);
            q.vida = RusticHudTheme.Label(trilho, "Numero", Vector2.one * .5f, Vector2.zero, new Vector2(160, 14), "", 11, TextAnchor.MiddleCenter);
            q.vida.color = Color.white; q.vida.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .9f); q.vida.verticalOverflow = VerticalWrapMode.Overflow;
            return q;
        }

        static string NomeDaArea(string cena)
        {
            if (string.IsNullOrEmpty(cena)) return "?";
            string c = cena.ToLowerInvariant();
            if (c.Contains("refugio")) return "Refúgio"; if (c.Contains("nascente")) return "Nascente"; if (c.Contains("trilhos")) return "Trilhos";
            if (c.Contains("estacao")) return "Estação"; if (c.Contains("mina")) return "Mina"; if (c.Contains("foz")) return "Mangue";
            if (c.Contains("costa")) return "Charco"; if (c.Contains("cemiterio")) return "Emaranhado";
            return cena.Replace("Area_", "");
        }
    }
}
