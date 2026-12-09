using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // The "Jogar junto" button and window (09/12/2026): create a room (shows the code) or type a friend's code and
    // enter; while in a room, a small line under the place's banner shows the code, how many are playing and the ping.
    // The PvP modes (X1 first) will open from this same window.
    public sealed class PainelDeRede : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() { var go = new GameObject("PainelDeRede"); DontDestroyOnLoad(go); go.AddComponent<PainelDeRede>(); }

        RectTransform raiz, janela; Text status, codigo, linhaDaSala; InputField campo; Button criar, entrar, sair;
        float proximo;

        void Update()
        {
            if (Time.unscaledTime >= proximo)
            {
                proximo = Time.unscaledTime + 1f;
                if (raiz == null) { var r = GameObject.Find("RegionSafeArea"); if (r != null) Montar((RectTransform)r.transform); }
            }
            if (raiz == null) return;
            var rede = RedeDoJogo.Atual; if (rede == null) return;
            if (linhaDaSala != null)
            {
                bool naSala = rede.Estado == RedeDoJogo.Fase.NaSala;
                if (linhaDaSala.gameObject.activeSelf != naSala) linhaDaSala.gameObject.SetActive(naSala);
                if (naSala) linhaDaSala.text = "Sala " + rede.Codigo + "  ·  " + rede.Jogadores + (rede.Jogadores == 1 ? " jogador" : " jogadores") + (rede.SouAnfitriao ? "" : "  ·  ping " + rede.Ping + " ms");
            }
            if (janela != null && janela.gameObject.activeSelf) Atualizar(rede);
        }

        void Montar(RectTransform r)
        {
            raiz = r;
            var b = RusticHudTheme.IconButton(r, "BotaoRede", Vector2.one, new Vector2(-240, -20), HudSymbol.Sword, Abrir);
            ((RectTransform)b.transform).sizeDelta = new Vector2(52, 52);
            // the wooden frame, the place (next to the minimap / in the bottom row) and the label come from PeleDeMadeira

            linhaDaSala = RusticHudTheme.Label(r, "LinhaDaSala", new Vector2(.5f, 1), new Vector2(0, -64), new Vector2(420, 20), "", 14, TextAnchor.MiddleCenter);
            linhaDaSala.rectTransform.pivot = new Vector2(.5f, 1); linhaDaSala.color = new Color(.62f, .9f, 1f);
            linhaDaSala.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .9f); linhaDaSala.raycastTarget = false;
            linhaDaSala.gameObject.SetActive(false);

            // the window
            janela = RusticHudTheme.Rect(r, "JanelaDeRede", Vector2.one * .5f, Vector2.zero, new Vector2(460, 360));
            janela.pivot = Vector2.one * .5f;
            var fundo = RusticHudTheme.Panel(janela, new Color(.15f, .095f, .05f, .98f), 16); fundo.borderColor = RusticHudTheme.Gold; fundo.border = 2; fundo.raycastTarget = true; // the window catches touches (they don't fall into the world)
            var titulo = RusticHudTheme.Label(janela, "Titulo", new Vector2(.5f, 1), new Vector2(0, -16), new Vector2(400, 34), "JOGAR JUNTO", 24, TextAnchor.MiddleCenter);
            titulo.rectTransform.pivot = new Vector2(.5f, 1); titulo.color = RusticHudTheme.Gold;
            var cinzel = Resources.Load<Font>("Fontes/Cinzel/static/Cinzel-Bold"); if (cinzel != null) titulo.font = cinzel;
            status = RusticHudTheme.Label(janela, "Status", new Vector2(.5f, 1), new Vector2(0, -56), new Vector2(410, 46), "", 15, TextAnchor.MiddleCenter);
            status.rectTransform.pivot = new Vector2(.5f, 1); status.color = new Color(.95f, .9f, .78f); status.horizontalOverflow = HorizontalWrapMode.Wrap;
            codigo = RusticHudTheme.Label(janela, "Codigo", new Vector2(.5f, 1), new Vector2(0, -104), new Vector2(300, 52), "", 40, TextAnchor.MiddleCenter);
            codigo.rectTransform.pivot = new Vector2(.5f, 1); codigo.color = new Color(1f, .9f, .62f); codigo.fontStyle = FontStyle.Bold;

            criar = RusticHudTheme.Button(janela, "Criar", new Vector2(.5f, 1), new Vector2(0, -166), new Vector2(300, 44), "CRIAR SALA", () => RedeDoJogo.Atual?.CriarSala());
            ((RectTransform)criar.transform).pivot = new Vector2(.5f, 1);
            // code field + enter
            var caixa = RusticHudTheme.Rect(janela, "Campo", new Vector2(.5f, 1), new Vector2(-62, -222), new Vector2(176, 44));
            caixa.pivot = new Vector2(.5f, 1);
            var cg = RusticHudTheme.Panel(caixa, new Color(.06f, .04f, .02f, 1), 8); cg.borderColor = RusticHudTheme.Copper; cg.border = 1.5f; cg.raycastTarget = true; // 09/12 fix: without this the field could not be touched
            var texto = RusticHudTheme.Label(caixa, "Texto", Vector2.zero, Vector2.zero, Vector2.zero, "", 22, TextAnchor.MiddleCenter);
            texto.rectTransform.anchorMin = Vector2.zero; texto.rectTransform.anchorMax = Vector2.one; texto.rectTransform.offsetMin = new Vector2(8, 0); texto.rectTransform.offsetMax = new Vector2(-8, 0);
            texto.color = Color.white; texto.supportRichText = false;
            var dica = RusticHudTheme.Label(caixa, "Dica", Vector2.zero, Vector2.zero, Vector2.zero, "código", 18, TextAnchor.MiddleCenter);
            dica.rectTransform.anchorMin = Vector2.zero; dica.rectTransform.anchorMax = Vector2.one; dica.rectTransform.offsetMin = dica.rectTransform.offsetMax = Vector2.zero;
            dica.color = new Color(1, 1, 1, .35f); dica.fontStyle = FontStyle.Italic;
            campo = caixa.gameObject.AddComponent<InputField>(); campo.textComponent = texto; campo.placeholder = dica; campo.targetGraphic = cg;
            campo.keyboardType = TouchScreenKeyboardType.ASCIICapable; campo.shouldHideMobileInput = false; campo.caretColor = Color.white; campo.customCaretColor = true; campo.caretWidth = 2;
            campo.characterLimit = 8; campo.characterValidation = InputField.CharacterValidation.Alphanumeric;
            campo.onValueChanged.AddListener(v => { var u = v.ToUpperInvariant(); if (u != v) campo.text = u; });
            entrar = RusticHudTheme.Button(janela, "Entrar", new Vector2(.5f, 1), new Vector2(92, -222), new Vector2(116, 44), "ENTRAR", () => RedeDoJogo.Atual?.Entrar(campo.text));
            ((RectTransform)entrar.transform).pivot = new Vector2(.5f, 1);
            sair = RusticHudTheme.Button(janela, "Sair", new Vector2(.5f, 1), new Vector2(0, -222), new Vector2(300, 44), "SAIR DA SALA", () => RedeDoJogo.Atual?.Sair());
            ((RectTransform)sair.transform).pivot = new Vector2(.5f, 1);
            var pvp = RusticHudTheme.Label(janela, "PvP", new Vector2(.5f, 0), new Vector2(0, 60), new Vector2(410, 20), "PvP · X1 na Arena das Raízes — em breve", 13, TextAnchor.MiddleCenter);
            pvp.rectTransform.pivot = new Vector2(.5f, 0); pvp.color = RusticHudTheme.Muted;
            var fechar = RusticHudTheme.Button(janela, "Fechar", new Vector2(.5f, 0), new Vector2(0, 14), new Vector2(160, 38), "FECHAR", Fechar);
            ((RectTransform)fechar.transform).pivot = new Vector2(.5f, 0);
            janela.gameObject.SetActive(false);
        }

        void Abrir()
        {
            if (janela == null) return;
            janela.gameObject.SetActive(true); janela.SetAsLastSibling();
            Bloquear(true);
        }
        void Fechar() { if (janela != null) janela.gameObject.SetActive(false); Bloquear(false); }
        static void Bloquear(bool sim)
        {
            var w = FindFirstObjectByType<RegionalWorld>();
            var input = w != null && w.Hero != null ? w.Hero.GetComponent<ArenaInput>() : null;
            if (input != null) input.BlockCommands(sim);
        }

        void Atualizar(RedeDoJogo rede)
        {
            var f = rede.Estado;
            status.text = rede.Aviso.Length > 0 ? rede.Aviso : "Crie uma sala e passe o código, ou digite o código de um amigo.";
            codigo.text = f == RedeDoJogo.Fase.NaSala ? rede.Codigo : "";
            criar.gameObject.SetActive(f == RedeDoJogo.Fase.Fora);
            campo.gameObject.SetActive(f == RedeDoJogo.Fase.Fora); entrar.gameObject.SetActive(f == RedeDoJogo.Fase.Fora);
            sair.gameObject.SetActive(f == RedeDoJogo.Fase.NaSala);
        }
    }
}
