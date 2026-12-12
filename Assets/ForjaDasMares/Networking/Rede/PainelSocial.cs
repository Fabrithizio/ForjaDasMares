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
        // 11/12/2026: the chat is always there (left side), with the channels the game will have.
        static readonly string[] NomesDasAbas = { "Todos", "Global", "Grupo", "Liga", "Privado", "Sistema" };
        readonly Button[] abas = new Button[6];
        Font alegreya, cinzel;
        bool inscrito;

        sealed class Quadro { public RectTransform r; public Text inicial, nome, vida, onde, nivel, estilo; public RectTransform barra, folego; public RoundedHudGraphic fundo; public ulong quem; public string nomeDele; }
        Text bonus;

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
            if (chat.gameObject.activeSelf == recolhido) { if (recolhido) chat.gameObject.SetActive(false); else Abrir(); }
            Quadros(rede);
            if (aviso != null && aviso.gameObject.activeSelf && Time.unscaledTime > avisoAte) aviso.gameObject.SetActive(false);
            Teclado();
            // while typing, the hero's keys sleep
            bool digitando = campo != null && campo.isFocused;
            if (digitando != bloqueado) { bloqueado = digitando; Bloquear(digitando); }
        }
        bool bloqueado, recolhido; int enviadoEm = -10; Vector2 tamanho; RectTransform corpoDoChat; Text seta;

        // ---------- building ----------
        void Montar(RectTransform r)
        {
            raiz = r;
            alegreya = Resources.Load<Font>("Fontes/Alegreya/static/Alegreya-Medium"); cinzel = Resources.Load<Font>("Fontes/Cinzel/static/Cinzel-Bold");
            grupo = RusticHudTheme.Rect(r, "QuadrosDoGrupo", new Vector2(0, 1), Cel ? new Vector2(10, -262) : new Vector2(16, -236), new Vector2(230, 200));
            quadros.Clear();


            // 11/12 (Fabricio): folded, the chat is just a small round icon next to Montar / Social (PeleDeMadeira places it)
            botao = RusticHudTheme.IconButton(r, "BotaoConversa", Vector2.zero, new Vector2(274, 72), HudSymbol.Scroll, () => Recolher(!recolhido));
            ((RectTransform)botao.transform).sizeDelta = new Vector2(52, 52);

            aviso = RusticHudTheme.Label(r, "AvisoDeConversa", new Vector2(.5f, 1), new Vector2(0, -88), new Vector2(560, 22), "", 15, TextAnchor.MiddleCenter);
            aviso.rectTransform.pivot = new Vector2(.5f, 1); aviso.supportRichText = true; aviso.color = new Color(.95f, .92f, .82f);
            if (alegreya != null) aviso.font = alegreya;
            aviso.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .9f); aviso.gameObject.SetActive(false);

            // chat window
            var tam = Cel ? new Vector2(560, 250) : new Vector2(440, 210);
            // PC: bottom left, above Montar/Voltar. Phone: left side, under the group frames (above the joystick).
            chat = Cel ? RusticHudTheme.Rect(r, "Conversa", new Vector2(0, 1), new Vector2(10, -470), tam) : RusticHudTheme.Rect(r, "Conversa", Vector2.zero, new Vector2(16, 118), tam);
            tamanho = tam;
            var f = RusticHudTheme.Panel(chat, new Color(.1f, .065f, .035f, .86f), 12); f.borderColor = new Color(RusticHudTheme.Gold.r, RusticHudTheme.Gold.g, RusticHudTheme.Gold.b, .7f); f.border = 1.5f; f.raycastTarget = true;
            float larg = (tam.x - 50) / NomesDasAbas.Length;
            for (int i = 0; i < NomesDasAbas.Length; i++)
            {
                int k = i;
                abas[i] = RusticHudTheme.Button(chat, "Aba" + NomesDasAbas[i], new Vector2(0, 1), new Vector2(8 + i * larg, -6), new Vector2(larg - 4, 26), NomesDasAbas[i], () => { aba = k; Redesenhar(); });
                var t = abas[i].GetComponentInChildren<Text>(); t.fontSize = 12; if (alegreya != null) t.font = alegreya;
            }
            var dobrar = RusticHudTheme.Button(chat, "Recolher", Vector2.one, new Vector2(-8, -6), new Vector2(28, 26), "▼", () => Recolher(!recolhido));
            seta = dobrar.GetComponentInChildren<Text>();
            // what folds away: the lines, the field and ENVIAR (the tabs stay as a thin bar)
            corpoDoChat = RusticHudTheme.Rect(chat, "Corpo", Vector2.zero, Vector2.zero, Vector2.zero);
            corpoDoChat.anchorMin = Vector2.zero; corpoDoChat.anchorMax = Vector2.one; corpoDoChat.offsetMin = Vector2.zero; corpoDoChat.offsetMax = new Vector2(0, -36);
            log = RusticHudTheme.Label(corpoDoChat, "Linhas", new Vector2(0, 1), new Vector2(12, -2), new Vector2(tam.x - 24, tam.y - 88), "", Cel ? 15 : 14, TextAnchor.LowerLeft);
            log.supportRichText = true; log.horizontalOverflow = HorizontalWrapMode.Wrap; log.verticalOverflow = VerticalWrapMode.Truncate; log.color = new Color(.93f, .89f, .8f);
            if (alegreya != null) log.font = alegreya;
            log.enabled = false;   // 11/12: the lines are separate texts now (a click on a name opens the little menu)
            // field + send
            var caixa = RusticHudTheme.Rect(corpoDoChat, "Campo", Vector2.zero, new Vector2(8, 8), new Vector2(tam.x - 106, 38));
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
            // PC: Enter sends (onSubmit — while typing the keyboard's game keys are off, see GuardaDoTeclado);
            // phone: closing the keyboard with "done" sends.
            campo.onSubmit.AddListener(_ => Enviar());
            campo.onEndEdit.AddListener(v => { if (Cel) Enviar(); });
            RusticHudTheme.Button(corpoDoChat, "Enviar", new Vector2(1, 0), new Vector2(-8, 8), new Vector2(86, 38), "ENVIAR", Enviar);
            chat.gameObject.SetActive(false);
            Recolher(Cel);   // phone starts folded (little room); PC starts open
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
            var rede = RedeDoJogo.Atual; if (rede == null) return;
            bool naSala = rede.Estado == RedeDoJogo.Fase.NaSala;
            string nao = null;
            switch (aba)
            {
                case 1: nao = "O canal Global chega quando o jogo tiver servidor."; break;
                case 3: nao = "Você ainda não faz parte de uma Liga."; break;
                case 4: nao = "A conversa privada chega junto com a lista de amigos."; break;
                case 5: nao = "O canal Sistema é só para avisos do jogo."; break;
                default: if (!naSala) nao = "Entre num grupo (botão Social) para conversar."; break;
            }
            if (nao != null) { rede.Sistema(nao); Redesenhar(); return; }
            rede.EnviarMensagem(t, (byte)(aba == 2 ? 1 : 0));
            campo.text = ""; enviadoEm = Time.frameCount;
            if (!Cel) campo.DeactivateInputField();
        }
        void Teclado()
        {
            if (Cel || chat == null || campo.isFocused) return;
            if (Time.frameCount - enviadoEm > 20 && EnterAgora()) { if (recolhido) Recolher(false); campo.Select(); campo.ActivateInputField(); }
        }
        void Abrir() { chat.gameObject.SetActive(true); Redesenhar(); }
        void Recolher(bool sim)
        {
            if (sim && campo != null && campo.isFocused) campo.DeactivateInputField();
            recolhido = sim;
            chat.gameObject.SetActive(!sim);
            if (!sim) Redesenhar();
        }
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
            if ((chat.gameObject.activeSelf && !recolhido) || m.canal == 2 && m.quem == ulong.MaxValue && !Cel) return;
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
                // Todos: everything · Global: open messages · Grupo: the group's (today the room is the group)
                // Liga / Privado: nothing yet · Sistema: the game's notices
                if (aba == 1 && m.canal != 0) continue;
                if (aba == 2 && m.canal == 2) continue;
                if (aba == 3 || aba == 4) continue;
                if (aba == 5 && m.canal != 2) continue;
                sb.Insert(0, Linha(m) + "\n"); n++;
            }
            if (n == 0 && (aba == 3 || aba == 4)) sb.Append("<i><color=#a89878>" + (aba == 3 ? "As Ligas se desbloqueiam mais adiante na história." : "Conversa privada: em breve, junto com os amigos.") + "</color></i>");
            log.text = sb.ToString().TrimEnd('\n');
            Linhas();
            for (int i = 0; i < abas.Length; i++) if (abas[i] != null) { var g = abas[i].GetComponent<RoundedHudGraphic>(); if (g != null) g.borderColor = i == aba ? RusticHudTheme.Gold : RusticHudTheme.Copper; }
        }

        // One text per message, from the bottom up; a player's line can be clicked (menu: Ver perfil).
        void Linhas()
        {
            var caixa = log.rectTransform;
            for (int i = caixa.childCount - 1; i >= 0; i--) Destroy(caixa.GetChild(i).gameObject);
            var rede = RedeDoJogo.Atual; var h = rede.Historico;
            float largura = caixa.rect.width, alto = caixa.rect.height, y = 0;
            if (aba == 3 || aba == 4) { Linha(caixa, log.text, 0, largura, null); return; }
            for (int i = h.Count - 1; i >= 0; i--)
            {
                var m = h[i];
                if (aba == 1 && m.canal != 0) continue;
                if (aba == 2 && m.canal == 2) continue;
                if (aba == 5 && m.canal != 2) continue;
                bool jogador = m.quem != ulong.MaxValue && m.quem != rede.MeuId;
                var t = Linha(caixa, Linha(m), y, largura, jogador ? m : (RedeDoJogo.Mensagem?)null);
                y += t.rectTransform.sizeDelta.y;
                if (y > alto) { Destroy(t.gameObject); break; }
            }
        }
        Text Linha(RectTransform caixa, string texto, float y, float largura, RedeDoJogo.Mensagem? m)
        {
            var t = RusticHudTheme.Label(caixa, "Linha", Vector2.zero, new Vector2(0, y), new Vector2(largura, 20), texto, log.fontSize, TextAnchor.LowerLeft);
            t.supportRichText = true; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.color = log.color;
            if (alegreya != null) t.font = alegreya;
            t.rectTransform.sizeDelta = new Vector2(largura, Mathf.Max(18, t.preferredHeight + 2));
            if (m.HasValue)
            {
                var msg = m.Value; t.raycastTarget = true;
                var b = t.gameObject.AddComponent<Button>(); b.targetGraphic = t; b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => MenuDoJogador(msg.quem, msg.nome));
            }
            return t;
        }

        // The little menu over a player's name.
        RectTransform menu;
        void MenuDoJogador(ulong quem, string nome)
        {
            if (menu != null) Destroy(menu.gameObject);
            menu = RusticHudTheme.Rect(raiz, "MenuDoJogador", Vector2.zero, Vector2.zero, Vector2.zero);
            menu.anchorMin = Vector2.zero; menu.anchorMax = Vector2.one; menu.offsetMin = menu.offsetMax = Vector2.zero;
            var fundo = menu.gameObject.AddComponent<Image>(); fundo.color = new Color(0, 0, 0, .01f);
            var fora = menu.gameObject.AddComponent<Button>(); fora.targetGraphic = fundo; fora.onClick.AddListener(() => Destroy(menu.gameObject));
            var mouse = UnityEngine.InputSystem.Pointer.current != null ? UnityEngine.InputSystem.Pointer.current.position.ReadValue() : new Vector2(200, 200);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(menu, mouse, null, out var local);
            var caixa = RusticHudTheme.Rect(menu, "Caixa", new Vector2(.5f, .5f), local - menu.rect.center + new Vector2(95, 79), new Vector2(170, 148));
            var g = RusticHudTheme.Panel(caixa, new Color(.12f, .08f, .04f, .98f), 10); g.borderColor = RusticHudTheme.Gold; g.border = 1.5f; g.raycastTarget = true;
            var t = RusticHudTheme.Label(caixa, "Nome", new Vector2(.5f, 1), new Vector2(0, -6), new Vector2(160, 22), nome, 14, TextAnchor.MiddleCenter);
            t.color = RusticHudTheme.Gold; t.fontStyle = FontStyle.Bold; if (alegreya != null) t.font = alegreya;
            var ver = RusticHudTheme.Button(caixa, "VerPerfil", new Vector2(.5f, 1), new Vector2(0, -32), new Vector2(150, 32), "Ver perfil", () => { Destroy(menu.gameObject); PainelDePerfil.Abrir(quem, nome); });
            var x1 = RusticHudTheme.Button(caixa, "Desafiar", new Vector2(.5f, 1), new Vector2(0, -70), new Vector2(150, 32), "Desafiar X1", () => { Destroy(menu.gameObject); CombateEntreJogadores.Desafiar(quem, nome); });
            var amigo = RusticHudTheme.Button(caixa, "Amigo", new Vector2(.5f, 1), new Vector2(0, -108), new Vector2(150, 32), "Adicionar amigo", () => { });
            amigo.interactable = false;
            foreach (var x in new[] { ver, x1, amigo }) { var tx = x.GetComponentInChildren<Text>(); tx.fontSize = 13; if (alegreya != null) tx.font = alegreya; }
        }

        // ---------- group frames ----------
        void Quadros(RedeDoJogo rede)
        {
            int i = 0;
            if (bonus == null)
            {
                bonus = RusticHudTheme.Label(grupo, "BonusDeXp", new Vector2(0, 1), new Vector2(2, 2), new Vector2(240, 18), "", 12, TextAnchor.LowerLeft);
                bonus.rectTransform.pivot = new Vector2(0, 0); bonus.supportRichText = true; if (alegreya != null) bonus.font = alegreya;
                bonus.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .9f);
            }
            bool naSala = rede.Estado == RedeDoJogo.Fase.NaSala;
            int perto = MundoCompartilhado.AliadosPerto;
            bonus.text = naSala ? (perto > 0 ? "<color=#b9f07a>XP do grupo +" + Mathf.RoundToInt(MundoCompartilhado.BonusDeXp * 100) + "%</color> <color=#c8b890>(" + perto + (perto == 1 ? " aliado perto)" : " aliados perto)") + "</color>" : "<color=#c8b890>Fique perto do grupo: +33% de XP por aliado</color>") : "";
            if (rede.Estado == RedeDoJogo.Fase.NaSala)
            {
                var mundo = FindFirstObjectByType<RegionalWorld>();
                string aqui = mundo != null ? mundo.gameObject.scene.name : "";
                var cat = Mercado.Catalogo();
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
                    q.folego.anchorMax = new Vector2(Mathf.Clamp01(u.folego / 100f), 1);
                    q.nivel.text = u.nivel > 0 ? u.nivel.ToString() : "?";
                    var arma = cat != null && !string.IsNullOrEmpty(u.arma) ? cat.Find(u.arma) : null;
                    q.estilo.text = arma != null ? "Estilo · " + ItemDescriptions.Category(arma) : "";
                    q.quem = u.quem; q.nomeDele = nome;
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
            q.r = RusticHudTheme.Rect(grupo, "Aliado" + i, new Vector2(0, 1), new Vector2(0, -i * 68), new Vector2(240, 62));
            q.fundo = RusticHudTheme.Panel(q.r, new Color(.15f, .095f, .05f, .9f), 10); q.fundo.borderColor = new Color(.74f, .55f, .25f, .8f); q.fundo.border = 1.4f;
            q.fundo.raycastTarget = true;
            // 11/12: click his frame to see his profile
            var clique = q.r.gameObject.AddComponent<Button>(); clique.targetGraphic = q.fundo; var esse = q;
            clique.onClick.AddListener(() => PainelDePerfil.Abrir(esse.quem, esse.nomeDele));
            var retrato = RusticHudTheme.Rect(q.r, "Retrato", new Vector2(0, .5f), new Vector2(6, 0), new Vector2(42, 42));
            var rg = RusticHudTheme.Panel(retrato, new Color(.24f, .16f, .09f, 1), 21); rg.borderColor = RusticHudTheme.Gold; rg.border = 2;
            q.inicial = RusticHudTheme.Label(retrato, "Inicial", Vector2.one * .5f, Vector2.zero, new Vector2(40, 40), "?", 22, TextAnchor.MiddleCenter);
            q.inicial.color = RusticHudTheme.Gold; if (cinzel != null) q.inicial.font = cinzel; q.inicial.verticalOverflow = VerticalWrapMode.Overflow;
            // level seal under the portrait
            var selo = RusticHudTheme.Rect(retrato, "Nivel", new Vector2(.5f, 0), new Vector2(0, -6), new Vector2(26, 16));
            var sg = RusticHudTheme.Panel(selo, new Color(.1f, .06f, .03f, 1), 7); sg.borderColor = RusticHudTheme.Gold; sg.border = 1.2f;
            q.nivel = RusticHudTheme.Label(selo, "N", Vector2.one * .5f, Vector2.zero, new Vector2(26, 16), "", 11, TextAnchor.MiddleCenter);
            q.nivel.color = Color.white; q.nivel.fontStyle = FontStyle.Bold;
            q.nome = RusticHudTheme.Label(q.r, "Nome", new Vector2(0, 1), new Vector2(56, -4), new Vector2(164, 20), "", 15, TextAnchor.MiddleLeft);
            q.nome.color = new Color(1f, .92f, .72f); q.nome.fontStyle = FontStyle.Bold; if (alegreya != null) q.nome.font = alegreya; q.nome.verticalOverflow = VerticalWrapMode.Overflow;
            q.onde = RusticHudTheme.Label(q.r, "Onde", new Vector2(1, 1), new Vector2(-8, -5), new Vector2(110, 16), "", 11, TextAnchor.MiddleRight);
            q.onde.color = new Color(.62f, .9f, 1f); q.onde.fontStyle = FontStyle.Italic;
            q.estilo = RusticHudTheme.Label(q.r, "Estilo", new Vector2(0, 1), new Vector2(56, -22), new Vector2(120, 14), "", 11, TextAnchor.MiddleLeft);
            q.estilo.color = new Color(.85f, .78f, .62f); q.estilo.fontStyle = FontStyle.Italic;
            // fôlego: a thin turquoise line under the life
            var trilhoF = RusticHudTheme.Rect(q.r, "TrilhoFolego", new Vector2(0, 0), new Vector2(56, 5), new Vector2(172, 5));
            var tf = RusticHudTheme.Panel(trilhoF, new Color(.03f, .05f, .05f, 1), 2);
            q.folego = RusticHudTheme.Rect(trilhoF, "Folego", Vector2.zero, Vector2.zero, Vector2.zero);
            q.folego.anchorMin = Vector2.zero; q.folego.anchorMax = Vector2.one; q.folego.offsetMin = q.folego.offsetMax = Vector2.zero;
            RusticHudTheme.Panel(q.folego, new Color(.25f, .85f, .8f, 1), 2);
            var trilho = RusticHudTheme.Rect(q.r, "Trilho", new Vector2(0, 0), new Vector2(56, 13), new Vector2(172, 14));
            var tg = RusticHudTheme.Panel(trilho, new Color(.05f, .03f, .02f, 1), 5); tg.borderColor = new Color(.45f, .32f, .15f); tg.border = 1;
            q.barra = RusticHudTheme.Rect(trilho, "Vida", Vector2.zero, Vector2.zero, Vector2.zero);
            q.barra.anchorMin = Vector2.zero; q.barra.anchorMax = Vector2.one; q.barra.offsetMin = new Vector2(1.5f, 1.5f); q.barra.offsetMax = new Vector2(-1.5f, -1.5f);
            var bg = RusticHudTheme.Panel(q.barra, new Color(.78f, .16f, .12f, 1), 4); bg.gradient = true; bg.topColor = new Color(.95f, .35f, .25f, 1);
            q.vida = RusticHudTheme.Label(trilho, "Numero", Vector2.one * .5f, Vector2.zero, new Vector2(172, 14), "", 11, TextAnchor.MiddleCenter);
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
