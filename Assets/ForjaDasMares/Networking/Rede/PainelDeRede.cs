using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // The SOCIAL window (11/12/2026, Fabricio: "é nossa área de amizades, guilda, grupo"). Was "Jogar junto".
    //  · GRUPO: create a group (shows the code) or enter a friend's code; while in it, the members with life and area.
    //  · AMIGOS, LIGA and PVP: placeholders until those systems exist (friends list, the Ligas of the Salão das Ligas,
    //    X1 in the Arena das Raízes).
    // While in a group, a small line under the place's banner shows the code, how many are playing and the ping.
    public sealed class PainelDeRede : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() { var go = new GameObject("PainelDeRede"); DontDestroyOnLoad(go); go.AddComponent<PainelDeRede>(); }
        static PainelDeRede atual;
        public static void AbrirNaAba(int aba) { if (atual != null) atual.Abrir(aba); }

        const float W = 900, H = 560;
        RectTransform raiz, tela, janela, abaGrupo, abaAmigos, abaLiga, abaPvp, membros, rivais; Button vermelho;
        readonly List<Button> abas = new List<Button>();
        Text status, codigo, linhaDaSala, titulo; InputField campo; Button criar, entrar, sair, copiar;
        float proximo, proximaLista; int aba;

        void Awake() { atual = this; }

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
                if (naSala) linhaDaSala.text = "Grupo " + rede.Codigo + "  ·  " + rede.Jogadores + (rede.Jogadores == 1 ? " jogador" : " jogadores") + (rede.SouAnfitriao ? "" : "  ·  ping " + rede.Ping + " ms");
            }
            if (tela != null && tela.gameObject.activeSelf) Atualizar(rede);
        }

        void Montar(RectTransform r)
        {
            raiz = r;
            var b = RusticHudTheme.IconButton(r, "BotaoRede", Vector2.one, new Vector2(-240, -20), HudSymbol.Hero, () => Abrir(0));
            ((RectTransform)b.transform).sizeDelta = new Vector2(52, 52);
            // the wooden frame, the place (next to the minimap / in the bottom row) and the label come from PeleDeMadeira

            linhaDaSala = RusticHudTheme.Label(r, "LinhaDaSala", new Vector2(.5f, 1), new Vector2(0, -64), new Vector2(420, 20), "", 14, TextAnchor.MiddleCenter);
            linhaDaSala.rectTransform.pivot = new Vector2(.5f, 1); linhaDaSala.color = new Color(.62f, .9f, 1f);
            linhaDaSala.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .9f); linhaDaSala.raycastTarget = false;
            linhaDaSala.gameObject.SetActive(false);

            tela = UiMercado.Tela(r, "TelaSocial");
            janela = UiMercado.Janela(tela, new Vector2(W, H), "SOCIAL", Fechar);
            string[] nomes = { "GRUPO", "AMIGOS", "LIGA", "PVP" };
            for (int i = 0; i < nomes.Length; i++) { int k = i; abas.Add(UiMercado.Botao(janela, "Aba" + i, 24 + i * 168, 64, 160, 40, nomes[i], () => Aba(k), 16)); }
            var corpo = new Vector2(W, H - 130);

            // --- GRUPO ---
            abaGrupo = RusticHudTheme.Rect(janela, "Grupo", new Vector2(0, 1), new Vector2(0, -116), corpo);
            status = UiMercado.Texto(abaGrupo, "Status", 24, 0, 380, 60, "", 15); status.color = new Color(.95f, .9f, .78f);
            codigo = UiMercado.Texto(abaGrupo, "Codigo", 24, 64, 380, 60, "", 40, TextAnchor.MiddleCenter); codigo.color = new Color(1f, .88f, .55f); codigo.fontStyle = FontStyle.Bold;
            copiar = UiMercado.Botao(abaGrupo, "Copiar", 124, 128, 180, 38, "COPIAR CÓDIGO", () => { var rd = RedeDoJogo.Atual; if (rd != null) GUIUtility.systemCopyBuffer = rd.Codigo; }, 13);
            criar = UiMercado.Botao(abaGrupo, "Criar", 24, 128, 380, 48, "CRIAR GRUPO", () => RedeDoJogo.Atual?.CriarSala(), 17);
            campo = UiMercado.Campo(abaGrupo, "CampoCodigo", 24, 190, 240, 48, "código do amigo");
            campo.characterLimit = 8; campo.characterValidation = InputField.CharacterValidation.Alphanumeric; campo.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            campo.onValueChanged.AddListener(v => { var u = v.ToUpperInvariant(); if (u != v) campo.text = u; });
            entrar = UiMercado.Botao(abaGrupo, "Entrar", 274, 190, 130, 48, "ENTRAR", () => RedeDoJogo.Atual?.Entrar(campo.text), 16);
            sair = UiMercado.Botao(abaGrupo, "Sair", 24, 190, 380, 48, "SAIR DO GRUPO", () => RedeDoJogo.Atual?.Sair(), 16);
            UiMercado.Texto(abaGrupo, "Regras", 24, 250, 380, 176,
                "• Até 4 jogadores por grupo.\n• As criaturas são as mesmas para todos na mesma área.\n• Cada um tem o próprio saque.\n• Missões contam para o grupo inteiro.\n• Fechou o jogo? Ao voltar, você volta para o mesmo grupo. Só SAIR DO GRUPO tira você dele.", 13).color = RusticHudTheme.Muted;
            UiMercado.Texto(abaGrupo, "LMembros", 430, 0, 440, 24, "Membros", 15).color = RusticHudTheme.Gold;
            membros = UiMercado.Lista(abaGrupo, "Membros", 430, 28, 446, corpo.y - 40);

            // --- AMIGOS / LIGA / PVP (to come) ---
            abaAmigos = Placeholder("Amigos", "Amigos",
                "Em breve:\n\n• Adicionar amigos pelo nome do personagem.\n• Ver quem está online e em que área.\n• Convidar para o grupo com um toque.\n• Conversa privada.");
            abaLiga = Placeholder("Liga", "Ligas",
                "As Ligas se desbloqueiam mais adiante na história.\n\nO Salão das Ligas fica no Refúgio: lá cada jogador escolhe a Liga que combina com o seu jeito de jogar e passa a fazer parte dela.\n\nVantagens, nomes e símbolos das Ligas: a definir.");
            // --- PVP (11/12, for testing: CombateEntreJogadores) ---
            abaPvp = RusticHudTheme.Rect(janela, "Pvp", new Vector2(0, 1), new Vector2(0, -116), corpo);
            UiMercado.Texto(abaPvp, "Titulo", 24, 0, 380, 30, "Nome vermelho", 20).color = RusticHudTheme.Gold;
            vermelho = UiMercado.Botao(abaPvp, "Vermelho", 24, 40, 380, 48, "", CombateEntreJogadores.TrocarNomeVermelho, 16);
            UiMercado.Texto(abaPvp, "RegrasPvp", 24, 100, 380, 220,
                "• Só vale fora das cidades.\n• Dois jogadores com o nome vermelho podem se atacar no mundo aberto. Lá, cair é cair de verdade.\n" +
                "• X1: desafie alguém do grupo que esteja na mesma área. Um círculo aparece entre vocês; quem cair ou sair dele, perde. Ninguém morre no X1.\n" +
                "• Em teste: dano entre jogadores pela metade.", 13).color = new Color(.92f, .87f, .76f);
            UiMercado.Texto(abaPvp, "LDesafio", 430, 0, 440, 24, "Desafiar para um X1", 15).color = RusticHudTheme.Gold;
            rivais = UiMercado.Lista(abaPvp, "Rivais", 430, 28, 446, corpo.y - 40);
            tela.gameObject.SetActive(false);
        }

        RectTransform Placeholder(string nome, string titulo, string texto)
        {
            var r = RusticHudTheme.Rect(janela, nome, new Vector2(0, 1), new Vector2(0, -116), new Vector2(W, H - 130));
            var t = UiMercado.Texto(r, "Titulo", 24, 0, W - 48, 30, titulo, 20); t.color = RusticHudTheme.Gold;
            UiMercado.Texto(r, "Texto", 24, 40, W - 48, 300, texto, 16).color = new Color(.92f, .87f, .76f);
            return r;
        }

        void Abrir(int qual)
        {
            if (tela == null) return;
            tela.gameObject.SetActive(true); tela.SetAsLastSibling();
            UiMercado.BloquearHeroi(true);
            Aba(qual);
        }
        void Fechar() { if (tela != null) tela.gameObject.SetActive(false); UiMercado.BloquearHeroi(false); }

        void Aba(int qual)
        {
            aba = qual;
            abaGrupo.gameObject.SetActive(qual == 0); abaAmigos.gameObject.SetActive(qual == 1);
            abaLiga.gameObject.SetActive(qual == 2); abaPvp.gameObject.SetActive(qual == 3);
            for (int i = 0; i < abas.Count; i++) { var g = abas[i].GetComponent<RoundedHudGraphic>(); if (g != null) { g.borderColor = i == qual ? RusticHudTheme.Gold : RusticHudTheme.Copper; g.SetVerticesDirty(); } }
            proximaLista = 0;
        }

        void Atualizar(RedeDoJogo rede)
        {
            if (aba == 3) { Pvp(rede); return; }
            if (aba != 0) return;
            var f = rede.Estado; bool fora = f == RedeDoJogo.Fase.Fora, dentro = f == RedeDoJogo.Fase.NaSala;
            status.text = rede.Aviso.Length > 0 ? rede.Aviso
                : dentro ? "Passe este código para quem vai jogar com você:"
                : "Crie um grupo e passe o código, ou digite o código de um amigo.";
            codigo.text = dentro ? rede.Codigo : "";
            criar.gameObject.SetActive(fora); campo.gameObject.SetActive(fora); entrar.gameObject.SetActive(fora);
            sair.gameObject.SetActive(dentro); copiar.gameObject.SetActive(dentro);
            if (Time.unscaledTime >= proximaLista) { proximaLista = Time.unscaledTime + .5f; Membros(rede, dentro); }
        }

        void Pvp(RedeDoJogo rede)
        {
            var mundo = FindFirstObjectByType<RegionalWorld>();
            bool selva = mundo != null && AreasDoMundo.Selvagem(mundo.gameObject.scene.name);
            var t = vermelho.GetComponentInChildren<Text>();
            t.text = CombateEntreJogadores.NomeVermelho ? (selva ? "NOME VERMELHO: LIGADO" : "LIGADO (sem efeito na cidade)") : "NOME VERMELHO: DESLIGADO";
            t.color = CombateEntreJogadores.NomeVermelho ? new Color(1f, .45f, .4f) : new Color(1f, .92f, .72f);
            if (Time.unscaledTime < proximaLista) return;
            proximaLista = Time.unscaledTime + .5f;
            UiMercado.Limpar(rivais);
            if (rede.Estado != RedeDoJogo.Fase.NaSala) { UiMercado.Texto(UiMercado.Linha(rivais, 56, () => Aba(0)).transform, "Nada", 12, 4, 420, 48, "Entre num grupo para desafiar alguém (aba GRUPO).", 14).color = RusticHudTheme.Muted; return; }
            if (CombateEntreJogadores.EmDuelo) UiMercado.Texto(UiMercado.Linha(rivais, 40, () => { }).transform, "Duelo", 12, 4, 420, 32, "Em X1 contra " + CombateEntreJogadores.RivalNome, 15).color = new Color(1f, .55f, .3f);
            string aqui = mundo != null ? mundo.gameObject.scene.name : "";
            foreach (var j in rede.Remotos)
            {
                if (j == null) continue; var u = j.Ultimo; ulong quem = u.quem; string nome = j.Nome; bool junto = u.cena == aqui;
                var b = UiMercado.Linha(rivais, 56, () => { if (junto) { CombateEntreJogadores.Desafiar(quem, nome); Fechar(); } });
                UiMercado.Texto(b.transform, "Nome", 12, 4, 300, 24, nome + "  · Nv " + u.nivel + ((u.pvp & 1) != 0 ? "  · vermelho" : ""), 16).color = (u.pvp & 1) != 0 ? new Color(1f, .5f, .45f) : new Color(1f, .92f, .72f);
                UiMercado.Texto(b.transform, "Onde", 12, 28, 280, 20, junto ? "na mesma área" : "em outra área", 13).color = new Color(.62f, .9f, 1f);
                if (junto) UiMercado.Texto(b.transform, "Desafiar", 280, 14, 140, 28, "DESAFIAR ›", 14, TextAnchor.MiddleRight).color = RusticHudTheme.Gold;
            }
        }

        void Membros(RedeDoJogo rede, bool dentro)
        {
            UiMercado.Limpar(membros);
            var mundo = FindFirstObjectByType<RegionalWorld>();
            string aqui = mundo != null ? mundo.gameObject.scene.name : "";
            var hp = mundo != null && mundo.Hero != null ? mundo.Hero.Health : null;
            Membro(CampaignHome.CharacterName + " (você)" + (rede.SouAnfitriao && dentro ? " · líder" : ""), hp != null ? hp.Current : 0, hp != null ? hp.Maximum : 1, "", null);
            if (!dentro) return;
            foreach (var j in rede.Remotos)
            {
                if (j == null) continue; var u = j.Ultimo;
                ulong quem = u.quem; string nome = j.Nome;
                Membro(j.Nome + (u.quem == 0 ? " · líder" : "") + "  · Nv " + u.nivel, u.vida, u.vidaMax, u.cena == aqui ? "aqui" : "em outra área", () => PainelDePerfil.Abrir(quem, nome));
            }
        }
        void Membro(string nome, int vida, int max, string onde, UnityEngine.Events.UnityAction perfil)
        {
            var b = UiMercado.Linha(membros, 56, perfil ?? (() => { }));
            if (perfil != null) UiMercado.Texto(b.transform, "Ver", 300, 4, 120, 22, "ver perfil ›", 12, TextAnchor.MiddleRight).color = RusticHudTheme.Gold;
            UiMercado.Texto(b.transform, "Nome", 12, 4, 300, 24, nome, 16).color = new Color(1f, .92f, .72f);
            UiMercado.Texto(b.transform, "Vida", 12, 28, 200, 20, "Vida " + vida + " / " + Mathf.Max(1, max), 13).color = new Color(1f, .55f, .5f);
            if (!string.IsNullOrEmpty(onde)) UiMercado.Texto(b.transform, "Onde", 220, 28, 200, 20, onde, 13, TextAnchor.MiddleRight).color = new Color(.62f, .9f, 1f);
        }
    }
}
