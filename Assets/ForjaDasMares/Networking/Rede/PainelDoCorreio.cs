using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // The Correio window (10/12/2026). Two tabs:
    //  · Caixa: the letters (they stay until you delete them). A letter can carry an item and/or Âmbar ("Pegar"),
    //    or be a CHARGE: someone sends an item with a price and a deadline — "Aceitar" pays and takes the item,
    //    "Recusar" (or the deadline running out) sends the item back to whoever sent it.
    //  · Escrever: to (character name), title, text, one item (only unbound ones), Âmbar to send, and an optional
    //    price with a deadline (1 h, 5 h, 1 dia, 3 dias).
    // Everything is decided by the server (Mercado.js); this window only asks and shows.
    public sealed class PainelDoCorreio : MonoBehaviour
    {
        static PainelDoCorreio atual;
        public static void Abrir(string para = null)
        {
            if (atual == null)
            {
                var r = GameObject.Find("RegionSafeArea"); if (r == null) return;
                var go = new GameObject("PainelDoCorreio", typeof(RectTransform)); go.transform.SetParent(r.transform, false);
                atual = go.AddComponent<PainelDoCorreio>(); atual.Montar();
            }
            atual.gameObject.SetActive(true); atual.transform.SetAsLastSibling();
            UiMercado.BloquearHeroi(true);
            if (!string.IsNullOrEmpty(para)) { atual.Aba(1); atual.campoPara.text = para; } else atual.Aba(0);
        }
        public static bool Aberto => atual != null && atual.gameObject.activeSelf;

        const float W = 1000, H = 640;
        RectTransform janela, abaCaixa, abaEscrever, listaCartas, detalhe, listaItens;
        Text saldo, status; Button botaoCaixa, botaoEscrever;
        InputField campoPara, campoTitulo, campoTexto, campoAmbar, campoPreco;
        RectTransform linhaPrazo; readonly List<Button> prazos = new List<Button>();
        static readonly int[] Horas = { 1, 5, 24, 72 };
        int horas = 24; string itemEscolhido; bool ocupado;
        Mercado.Carta[] cartas = new Mercado.Carta[0]; string cartaAberta;

        void Montar()
        {
            var tela = (RectTransform)transform; tela.anchorMin = Vector2.zero; tela.anchorMax = Vector2.one; tela.offsetMin = tela.offsetMax = Vector2.zero;
            var fundo = gameObject.AddComponent<Image>(); fundo.color = new Color(.02f, .01f, 0, .72f);
            janela = UiMercado.Janela(tela, new Vector2(W, H), "CORREIO", Fechar);
            saldo = UiMercado.Saldo(janela);
            botaoCaixa = UiMercado.Botao(janela, "AbaCaixa", 24, 64, 180, 40, "CAIXA", () => Aba(0), 16);
            botaoEscrever = UiMercado.Botao(janela, "AbaEscrever", 212, 64, 180, 40, "ESCREVER", () => Aba(1), 16);
            status = UiMercado.Texto(janela, "Status", 24, H - 40, W - 48, 28, "", 15, TextAnchor.MiddleCenter); status.color = new Color(1f, .85f, .55f);

            // --- Caixa ---
            abaCaixa = RusticHudTheme.Rect(janela, "Caixa", new Vector2(0, 1), new Vector2(0, -116), new Vector2(W, H - 160));
            listaCartas = UiMercado.Lista(abaCaixa, "Cartas", 24, 0, 380, H - 170);
            detalhe = UiMercado.Caixa(abaCaixa, "Detalhe", 420, 0, W - 444, H - 170);

            // --- Escrever ---
            abaEscrever = RusticHudTheme.Rect(janela, "Escrever", new Vector2(0, 1), new Vector2(0, -116), new Vector2(W, H - 160));
            UiMercado.Texto(abaEscrever, "LPara", 24, 0, 300, 22, "Para (nome do personagem)", 14).color = RusticHudTheme.Muted;
            campoPara = UiMercado.Campo(abaEscrever, "Para", 24, 24, 460, 42, "nome"); campoPara.characterLimit = 20;
            UiMercado.Texto(abaEscrever, "LTitulo", 24, 74, 300, 22, "Título", 14).color = RusticHudTheme.Muted;
            campoTitulo = UiMercado.Campo(abaEscrever, "Titulo", 24, 98, 460, 42, "assunto"); campoTitulo.characterLimit = 40;
            UiMercado.Texto(abaEscrever, "LTexto", 24, 148, 300, 22, "Mensagem", 14).color = RusticHudTheme.Muted;
            campoTexto = UiMercado.Campo(abaEscrever, "Texto", 24, 172, 460, 150, "escreva aqui...", true); campoTexto.characterLimit = 400;
            UiMercado.Texto(abaEscrever, "LAmbar", 24, 334, 220, 22, "Enviar Âmbar", 14).color = UiMercado.Ambar;
            campoAmbar = UiMercado.Campo(abaEscrever, "Ambar", 24, 358, 220, 42, "0", false, true); campoAmbar.characterLimit = 7;
            UiMercado.Texto(abaEscrever, "LPreco", 264, 334, 220, 22, "Cobrar pelo item (Âmbar)", 14).color = UiMercado.Ambar;
            campoPreco = UiMercado.Campo(abaEscrever, "Preco", 264, 358, 220, 42, "0 = presente", false, true); campoPreco.characterLimit = 7;
            campoPreco.onValueChanged.AddListener(_ => AtualizarPrazo());
            linhaPrazo = RusticHudTheme.Rect(abaEscrever, "Prazo", new Vector2(0, 1), new Vector2(24, -410), new Vector2(460, 40));
            UiMercado.Texto(linhaPrazo, "LPrazo", 0, 0, 70, 40, "Prazo:", 14).color = RusticHudTheme.Muted;
            string[] rotulos = { "1 h", "5 h", "1 dia", "3 dias" };
            for (int i = 0; i < Horas.Length; i++) { int h = Horas[i]; prazos.Add(UiMercado.Botao(linhaPrazo, "P" + h, 70 + i * 98, 0, 92, 40, rotulos[i], () => { horas = h; AtualizarPrazo(); }, 14)); }
            UiMercado.Texto(abaEscrever, "LItem", 510, 0, 460, 22, "Anexar item (só itens nunca equipados)", 14).color = RusticHudTheme.Muted;
            listaItens = UiMercado.Lista(abaEscrever, "Itens", 510, 24, W - 534, 360);
            UiMercado.Botao(abaEscrever, "SemItem", 510, 394, 180, 40, "SEM ITEM", () => { itemEscolhido = null; Itens(); }, 14);
            UiMercado.Botao(abaEscrever, "Enviar", W - 224, 394, 200, 48, "ENVIAR", Enviar, 18);
        }

        void Update()
        {
            var m = Mercado.Atual; if (m != null) saldo.text = m.Ambar.ToString("N0") + " Âmbar";
        }
        void Fechar() { gameObject.SetActive(false); UiMercado.BloquearHeroi(false); }

        void Aba(int qual)
        {
            abaCaixa.gameObject.SetActive(qual == 0); abaEscrever.gameObject.SetActive(qual == 1);
            Marcar(botaoCaixa, qual == 0); Marcar(botaoEscrever, qual == 1);
            status.text = "";
            if (qual == 0) Carregar(); else { Itens(); AtualizarPrazo(); }
        }
        static void Marcar(Button b, bool sim) { var g = b.GetComponent<RoundedHudGraphic>(); if (g != null) { g.borderColor = sim ? RusticHudTheme.Gold : RusticHudTheme.Copper; g.SetVerticesDirty(); } }

        // ---------------- Caixa ----------------
        async void Carregar()
        {
            if (Mercado.Atual == null) return;
            status.text = "Buscando cartas...";
            var r = await Mercado.Atual.Cartas();
            if (this == null) return;
            status.text = r.ok ? "" : r.erro;
            cartas = r.ok && r.cartas != null ? r.cartas : new Mercado.Carta[0];
            Lista();
        }
        void Lista()
        {
            UiMercado.Limpar(listaCartas);
            if (cartas.Length == 0) UiMercado.Texto(listaCartas, "Vazio", 12, 12, 340, 40, "Nenhuma carta.", 15).color = RusticHudTheme.Muted;
            foreach (var c in cartas)
            {
                var carta = c;
                var b = UiMercado.Linha(listaCartas, 64, () => Abrir(carta), c.id == cartaAberta);
                string marcas = (c.TemItem ? " · item" : "") + (c.ambar > 0 ? " · " + c.ambar + " Âmbar" : "");
                UiMercado.Texto(b.transform, "Titulo", 12, 4, 330, 24, (c.lida ? "" : "<color=#ffcf6b>● </color>") + "<b>" + Escapar(c.titulo) + "</b>", 16);
                string linha2 = c.Cobranca ? "<color=#ffb347>Cobrança: " + c.preco + " Âmbar · " + Mercado.Atual.Tempo(c.expira) + "</color>" : "de " + Escapar(c.deNome) + marcas;
                UiMercado.Texto(b.transform, "De", 12, 30, 330, 24, linha2, 13).color = RusticHudTheme.Muted;
            }
            Detalhe();
        }
        async void Abrir(Mercado.Carta c)
        {
            cartaAberta = c.id; Lista();
            if (!c.lida) { c.lida = true; await Mercado.Atual.Ler(c.id); }
        }
        void Detalhe()
        {
            for (int i = detalhe.childCount - 1; i >= 0; i--) if (detalhe.GetChild(i).name != "RusticSurface") Destroy(detalhe.GetChild(i).gameObject);
            Mercado.Carta c = null; foreach (var x in cartas) if (x.id == cartaAberta) c = x;
            float w = detalhe.sizeDelta.x - 40;
            if (c == null) { UiMercado.Texto(detalhe, "Nada", 20, 20, w, 40, "Escolha uma carta.", 15).color = RusticHudTheme.Muted; return; }
            var t = UiMercado.Texto(detalhe, "Titulo", 20, 14, w, 30, Escapar(c.titulo), 22); t.color = RusticHudTheme.Gold; t.fontStyle = FontStyle.Bold;
            UiMercado.Texto(detalhe, "De", 20, 46, w, 22, "de " + Escapar(c.deNome) + "  ·  " + Data(c.enviada), 13).color = RusticHudTheme.Muted;
            UiMercado.Texto(detalhe, "Texto", 20, 78, w, 170, string.IsNullOrEmpty(c.texto) ? "<i>(sem mensagem)</i>" : Escapar(c.texto), 16);
            float y = 260; var cat = Mercado.Catalogo();
            if (c.TemItem)
            {
                var caixa = UiMercado.Caixa(detalhe, "Item", 20, y, w, 56, .7f);
                UiMercado.IconeDoItem(caixa, 4, 4, 48, c.item, cat);
                UiMercado.FichaAoPassar(caixa.gameObject, c.item);
                UiMercado.Texto(caixa, "Nome", 60, 4, w - 72, 26, UiMercado.NomeDoItem(c.item, cat), 17);
                UiMercado.Texto(caixa, "Info", 60, 30, w - 72, 20, UiMercado.Raridade(c.item, cat), 13).color = RusticHudTheme.Muted;
                y += 64;
            }
            if (c.ambar > 0) { UiMercado.IconeAmbar(detalhe, 20, y, 30); UiMercado.Texto(detalhe, "Ambar", 56, y, w, 30, c.ambar.ToString("N0") + " Âmbar", 18).color = UiMercado.Ambar; y += 38; }
            float yb = detalhe.sizeDelta.y - 62;
            if (c.Cobranca)
            {
                UiMercado.Texto(detalhe, "Preco", 20, y, w, 48, "<color=#ffb347><b>Preço: " + c.preco.ToString("N0") + " Âmbar</b></color>\nResponda em " + Mercado.Atual.Tempo(c.expira) + ". Se não responder, o item volta.", 15);
                UiMercado.Botao(detalhe, "Aceitar", 20, yb, 230, 46, "PAGAR E RECEBER", () => Acao(() => Mercado.Atual.Aceitar(c), "Item recebido!"), 15);
                UiMercado.Botao(detalhe, "Recusar", 262, yb, 150, 46, "RECUSAR", () => Acao(() => Mercado.Atual.Recusar(c.id), "Recusado: o item voltou para quem enviou."), 15);
            }
            else if (c.TemItem || c.ambar > 0) UiMercado.Botao(detalhe, "Pegar", 20, yb, 200, 46, "PEGAR", () => Acao(() => Mercado.Atual.Pegar(c), "Recebido!"), 16);
            else UiMercado.Botao(detalhe, "Apagar", 20, yb, 150, 46, "APAGAR", () => { cartaAberta = null; Acao(() => Mercado.Atual.Apagar(c.id), "Carta apagada."); }, 15);
            if (!string.IsNullOrEmpty(c.de)) UiMercado.Botao(detalhe, "Responder", w - 150, yb, 170, 46, "RESPONDER", () => { Aba(1); campoPara.text = c.deNome; campoTitulo.text = "Re: " + c.titulo; }, 15);
        }
        async void Acao(System.Func<System.Threading.Tasks.Task<Mercado.Resposta>> pedido, string sucesso)
        {
            if (ocupado) return; ocupado = true; status.text = "...";
            var r = await pedido();
            ocupado = false; if (this == null) return;
            status.text = r.ok ? sucesso : r.erro;
            Carregar();
        }

        // ---------------- Escrever ----------------
        void Itens() => UiMercado.ItensNegociaveis(listaItens, Mercado.Servico(), Mercado.Catalogo(), itemEscolhido, id => { itemEscolhido = id; Itens(); });
        void AtualizarPrazo()
        {
            int.TryParse(campoPreco.text, out int preco);
            linhaPrazo.gameObject.SetActive(preco > 0);
            for (int i = 0; i < prazos.Count; i++) Marcar(prazos[i], Horas[i] == horas);
        }
        async void Enviar()
        {
            if (ocupado || Mercado.Atual == null) return;
            int.TryParse(campoAmbar.text, out int ambar); int.TryParse(campoPreco.text, out int preco);
            string para = campoPara.text.Trim();
            if (para.Length < 2) { status.text = "Escreva o nome de quem vai receber."; return; }
            if (preco > 0 && string.IsNullOrEmpty(itemEscolhido)) { status.text = "Para cobrar, escolha o item que vai junto."; return; }
            if (ambar < 0 || preco < 0) { status.text = "Valores inválidos."; return; }
            if (ambar > Mercado.Atual.Ambar) { status.text = "Âmbar insuficiente."; return; }
            ocupado = true; status.text = "Enviando...";
            var r = await Mercado.Atual.Enviar(para, campoTitulo.text, campoTexto.text, itemEscolhido, ambar, preco, horas);
            ocupado = false; if (this == null) return;
            if (!r.ok) { status.text = r.erro; Itens(); return; }
            status.text = "Carta enviada para " + para + "!";
            itemEscolhido = null; campoTitulo.text = campoTexto.text = campoAmbar.text = campoPreco.text = "";
            Itens();
        }

        static string Escapar(string s) => (s ?? "").Replace("<", "‹").Replace(">", "›");   // player text never becomes rich-text tags
        string Data(long ms)
        {
            if (ms <= 0) return "";
            var d = System.DateTimeOffset.FromUnixTimeMilliseconds(ms).ToLocalTime();
            return d.ToString("dd/MM HH:mm");
        }
    }
}
