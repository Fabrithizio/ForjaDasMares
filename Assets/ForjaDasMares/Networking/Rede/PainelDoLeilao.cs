using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // The Leilão window (10/12/2026), DDTank style. Opens at the orange-roofed house in the Refúgio (CasaDoLeilao).
    //  · Comprar: categories + search; each lot shows the current bid, the buy-now price and the time left.
    //    A bid must be at least 5% above the current one; a bid in the last 5 minutes adds 5 minutes.
    //  · Vender: pick an unbound item, the starting price, an optional buy-now price and the duration (6/12/24/48 h).
    //    No fee. The money arrives by mail when it sells; unsold items come back by mail.
    //  · Meus: your lots (cancel if nobody bid yet) and the lots where you hold the highest bid.
    // The server (Mercado.js) holds the Âmbar of every bid; whoever is outbid gets it back by mail.
    public sealed class PainelDoLeilao : MonoBehaviour
    {
        static PainelDoLeilao atual;
        public static void Abrir()
        {
            if (atual == null)
            {
                var r = GameObject.Find("RegionSafeArea"); if (r == null) return;
                var go = new GameObject("PainelDoLeilao", typeof(RectTransform)); go.transform.SetParent(r.transform, false);
                atual = go.AddComponent<PainelDoLeilao>(); atual.Montar();
            }
            atual.gameObject.SetActive(true); atual.transform.SetAsLastSibling();
            UiMercado.BloquearHeroi(true);
            atual.Aba(0);
        }

        const float W = 1100, H = 680;
        static readonly string[] Categorias = { "", "armas", "roupas", "acessorios", "outros" };
        static readonly string[] NomesCategorias = { "TUDO", "ARMAS", "ROUPAS", "ACESSÓRIOS", "OUTROS" };
        static readonly int[] Horas = { 6, 12, 24, 48 };

        RectTransform janela, abaComprar, abaVender, abaMeus, listaLotes, detalhe, listaItens, listaMeus;
        Text saldo, status; readonly List<Button> abas = new List<Button>(), categorias = new List<Button>(), prazos = new List<Button>();
        InputField campoBusca, campoLance, campoInicial, campoFinal;
        int aba, categoria, horas = 24; string loteAberto, itemEscolhido, eu = ""; bool ocupado;
        Mercado.Lote[] lotes = new Mercado.Lote[0];
        readonly List<KeyValuePair<Text, long>> relogios = new List<KeyValuePair<Text, long>>();
        float proximoRelogio, proximaBusca;

        void Montar()
        {
            var tela = (RectTransform)transform; tela.anchorMin = Vector2.zero; tela.anchorMax = Vector2.one; tela.offsetMin = tela.offsetMax = Vector2.zero;
            var fundo = gameObject.AddComponent<Image>(); fundo.color = new Color(.02f, .01f, 0, .72f);
            janela = UiMercado.Janela(tela, new Vector2(W, H), "LEILÃO", Fechar);
            saldo = UiMercado.Saldo(janela);
            string[] nomes = { "COMPRAR", "VENDER", "MEUS" };
            for (int i = 0; i < 3; i++) { int q = i; abas.Add(UiMercado.Botao(janela, "Aba" + i, 24 + i * 188, 64, 180, 40, nomes[i], () => Aba(q), 16)); }
            status = UiMercado.Texto(janela, "Status", 24, H - 40, W - 48, 28, "", 15, TextAnchor.MiddleCenter); status.color = new Color(1f, .85f, .55f);
            var corpo = new Vector2(W, H - 160);

            // --- Comprar ---
            abaComprar = RusticHudTheme.Rect(janela, "Comprar", new Vector2(0, 1), new Vector2(0, -116), corpo);
            for (int i = 0; i < Categorias.Length; i++) { int c = i; categorias.Add(UiMercado.Botao(abaComprar, "Cat" + i, 24 + i * 124, 0, 118, 38, NomesCategorias[i], () => { categoria = c; Buscar(); }, 13)); }
            campoBusca = UiMercado.Campo(abaComprar, "Busca", 660, 0, 280, 38, "procurar pelo nome");
            UiMercado.Botao(abaComprar, "Buscar", 948, 0, 128, 38, "BUSCAR", Buscar, 14);
            listaLotes = UiMercado.Lista(abaComprar, "Lotes", 24, 48, 640, corpo.y - 58);
            detalhe = UiMercado.Caixa(abaComprar, "Detalhe", 680, 48, W - 704, corpo.y - 58);

            // --- Vender ---
            abaVender = RusticHudTheme.Rect(janela, "Vender", new Vector2(0, 1), new Vector2(0, -116), corpo);
            UiMercado.Texto(abaVender, "LItem", 24, 0, 560, 22, "Escolha o item (itens equipados uma vez ficam vinculados e não podem ser vendidos)", 13).color = RusticHudTheme.Muted;
            listaItens = UiMercado.Lista(abaVender, "Itens", 24, 26, 600, corpo.y - 36);
            UiMercado.Texto(abaVender, "LInicial", 650, 26, 420, 22, "Lance inicial (Âmbar)", 14).color = UiMercado.Ambar;
            campoInicial = UiMercado.Campo(abaVender, "Inicial", 650, 50, 420, 44, "ex.: 100", false, true); campoInicial.characterLimit = 7;
            UiMercado.Texto(abaVender, "LFinal", 650, 104, 420, 22, "Preço final / compra direta (opcional)", 14).color = UiMercado.Ambar;
            campoFinal = UiMercado.Campo(abaVender, "Final", 650, 128, 420, 44, "0 = só lances", false, true); campoFinal.characterLimit = 7;
            UiMercado.Texto(abaVender, "LPrazo", 650, 184, 420, 22, "Duração", 14).color = RusticHudTheme.Muted;
            for (int i = 0; i < Horas.Length; i++) { int h = Horas[i]; prazos.Add(UiMercado.Botao(abaVender, "P" + h, 650 + i * 106, 208, 100, 40, h + " h", () => { horas = h; Prazos(); }, 15)); }
            UiMercado.Texto(abaVender, "Regras", 650, 262, 420, 130,
                "• Sem taxa para anunciar.\n• Cada lance tem que ser 5% maior que o anterior.\n• Lance nos últimos 5 minutos estende o leilão em 5 minutos.\n• Vendeu: o Âmbar chega pelo correio. Não vendeu: o item volta pelo correio.", 13).color = RusticHudTheme.Muted;
            UiMercado.Botao(abaVender, "Anunciar", 650, corpo.y - 58, 420, 50, "ANUNCIAR", Anunciar, 18);

            // --- Meus ---
            abaMeus = RusticHudTheme.Rect(janela, "Meus", new Vector2(0, 1), new Vector2(0, -116), corpo);
            listaMeus = UiMercado.Lista(abaMeus, "ListaMeus", 24, 0, W - 48, corpo.y - 10);
        }

        void Update()
        {
            var m = Mercado.Atual; if (m == null) return;
            saldo.text = m.Ambar.ToString("N0") + " Âmbar";
            if (Time.unscaledTime > proximoRelogio)
            {
                proximoRelogio = Time.unscaledTime + 1;
                foreach (var r in relogios) if (r.Key != null) r.Key.text = m.Tempo(r.Value);
            }
            if (aba != 1 && Time.unscaledTime > proximaBusca && !ocupado) Buscar();   // keep the bids fresh while the window is open
        }
        void Fechar() { gameObject.SetActive(false); UiMercado.BloquearHeroi(false); }

        void Aba(int qual)
        {
            aba = qual; status.text = "";
            abaComprar.gameObject.SetActive(qual == 0); abaVender.gameObject.SetActive(qual == 1); abaMeus.gameObject.SetActive(qual == 2);
            for (int i = 0; i < abas.Count; i++) Marcar(abas[i], i == qual);
            if (qual == 1) { Itens(); Prazos(); } else Buscar();
        }
        static void Marcar(Button b, bool sim) { var g = b.GetComponent<RoundedHudGraphic>(); if (g != null) { g.borderColor = sim ? RusticHudTheme.Gold : RusticHudTheme.Copper; g.SetVerticesDirty(); } }

        async void Buscar()
        {
            if (Mercado.Atual == null || ocupado) return;
            ocupado = true; proximaBusca = Time.unscaledTime + 20;
            var r = aba == 0 ? await Mercado.Atual.Leilao(Categorias[categoria], campoBusca.text) : await Mercado.Atual.Leilao("", "");
            ocupado = false; if (this == null) return;
            if (!r.ok) { status.text = r.erro; return; }
            lotes = r.lotes ?? new Mercado.Lote[0]; eu = r.eu ?? "";
            if (aba == 0) Lista(); else if (aba == 2) Meus();
        }

        // ---------------- Comprar ----------------
        void Lista()
        {
            for (int i = 0; i < categorias.Count; i++) Marcar(categorias[i], i == categoria);
            UiMercado.Limpar(listaLotes); relogios.Clear();
            var cat = Mercado.Catalogo();
            if (lotes.Length == 0) UiMercado.Texto(listaLotes, "Vazio", 12, 12, 560, 40, "Nada à venda aqui ainda.", 15).color = RusticHudTheme.Muted;
            foreach (var l in lotes)
            {
                var lote = l;
                var b = UiMercado.Linha(listaLotes, 66, () => { loteAberto = lote.id; Lista(); }, l.id == loteAberto);
                UiMercado.IconeDoItem(b.transform, 6, 5, 52, l.item, cat);
                UiMercado.FichaAoPassar(b.gameObject, l.item);
                UiMercado.Texto(b.transform, "Nome", 66, 4, 300, 26, UiMercado.NomeDoItem(l.item, cat), 16);
                UiMercado.Texto(b.transform, "Info", 66, 32, 300, 22, UiMercado.Raridade(l.item, cat) + (l.vendedor == eu ? "  · <color=#9fe08f>seu</color>" : l.quemLance == eu ? "  · <color=#9fe08f>seu lance</color>" : ""), 13).color = RusticHudTheme.Muted;
                var preco = UiMercado.Texto(b.transform, "Preco", 370, 4, 240, 26, (l.lance > 0 ? "Lance " : "Inicial ") + (l.lance > 0 ? l.lance : l.inicial).ToString("N0"), 15, TextAnchor.MiddleRight); preco.color = UiMercado.Ambar;
                var tempo = UiMercado.Texto(b.transform, "Tempo", 370, 32, 240, 22, Mercado.Atual.Tempo(l.expira), 13, TextAnchor.MiddleRight); tempo.color = RusticHudTheme.Muted;
                relogios.Add(new KeyValuePair<Text, long>(tempo, l.expira));
            }
            Detalhe();
        }
        void Detalhe()
        {
            for (int i = detalhe.childCount - 1; i >= 0; i--) if (detalhe.GetChild(i).name != "RusticSurface") Destroy(detalhe.GetChild(i).gameObject);
            Mercado.Lote l = null; foreach (var x in lotes) if (x.id == loteAberto) l = x;
            float w = detalhe.sizeDelta.x - 40;
            if (l == null) { UiMercado.Texto(detalhe, "Nada", 20, 20, w, 60, "Escolha um item da lista.", 15).color = RusticHudTheme.Muted; return; }
            var cat = Mercado.Catalogo(); var it = l.item;
            UiMercado.IconeDoItem(detalhe, 20, 14, 56, it, cat);
            UiMercado.Texto(detalhe, "Nome", 86, 14, w - 66, 30, "<b>" + UiMercado.NomeDoItem(it, cat) + "</b>", 18);
            UiMercado.Texto(detalhe, "Info", 86, 46, w - 66, 22, UiMercado.Raridade(it, cat) + "  ·  <i>passe o mouse no item para ver a ficha</i>", 12).color = RusticHudTheme.Muted;
            UiMercado.Texto(detalhe, "Atrib", 20, 76, w, 22, "Atq " + it.ataque + " · Def " + it.defesa + " · Agi " + it.agilidade + " · Sorte " + it.sorte, 14);
            UiMercado.Texto(detalhe, "Vendedor", 20, 102, w, 22, "Vendedor: " + Escapar(l.vendedorNome), 14).color = RusticHudTheme.Muted;
            var tempo = UiMercado.Texto(detalhe, "Tempo", 20, 128, w, 22, Mercado.Atual.Tempo(l.expira), 14); tempo.color = RusticHudTheme.Muted;
            relogios.Add(new KeyValuePair<Text, long>(tempo, l.expira));
            string atualTxt = l.lance > 0 ? "Lance atual: <b>" + l.lance.ToString("N0") + "</b> (" + Escapar(l.quemLanceNome) + ")" : "Sem lances. Inicial: <b>" + l.inicial.ToString("N0") + "</b>";
            UiMercado.Texto(detalhe, "Atual", 20, 162, w, 26, atualTxt, 16).color = UiMercado.Ambar;
            if (l.final > 0) UiMercado.Texto(detalhe, "Final", 20, 190, w, 26, "Compra direta: <b>" + l.final.ToString("N0") + "</b>", 16).color = UiMercado.Ambar;
            float yb = detalhe.sizeDelta.y - 120;
            if (l.vendedor == eu) { UiMercado.Texto(detalhe, "Seu", 20, yb, w, 40, "Esse item é seu.", 15).color = RusticHudTheme.Muted; return; }
            if (l.quemLance == eu) UiMercado.Texto(detalhe, "SeuLance", 20, yb - 34, w, 26, "<color=#9fe08f>O maior lance é seu.</color>", 15);
            campoLance = UiMercado.Campo(detalhe, "Lance", 20, yb, 180, 46, "", false, true); campoLance.characterLimit = 7;
            campoLance.text = l.LanceMinimo.ToString();
            UiMercado.Botao(detalhe, "DarLance", 210, yb, w - 190, 46, "DAR LANCE (mín. " + l.LanceMinimo.ToString("N0") + ")", () => Lance(l), 14);
            if (l.final > 0) UiMercado.Botao(detalhe, "Comprar", 20, yb + 56, w, 46, "COMPRAR JÁ POR " + l.final.ToString("N0"), () => Comprar(l), 15);
        }
        async void Lance(Mercado.Lote l)
        {
            if (ocupado) return;
            int.TryParse(campoLance.text, out int valor);
            if (valor < l.LanceMinimo) { status.text = "O lance mínimo é " + l.LanceMinimo.ToString("N0") + " Âmbar."; return; }
            if (valor > Mercado.Atual.Ambar) { status.text = "Âmbar insuficiente."; return; }
            ocupado = true; status.text = "Enviando lance...";
            var r = await Mercado.Atual.Lance(l.id, valor);
            ocupado = false; if (this == null) return;
            status.text = r.ok ? (r.arrematou ? "Arrematado! O item chega pelo correio." : "Lance feito! Se alguém cobrir, seu Âmbar volta pelo correio.") : r.erro;
            Buscar();
        }
        async void Comprar(Mercado.Lote l)
        {
            if (ocupado) return;
            if (l.final > Mercado.Atual.Ambar) { status.text = "Âmbar insuficiente."; return; }
            ocupado = true; status.text = "Comprando...";
            var r = await Mercado.Atual.Comprar(l.id);
            ocupado = false; if (this == null) return;
            status.text = r.ok ? "Comprado! O item chega pelo correio." : r.erro;
            loteAberto = null; Buscar();
        }

        // ---------------- Vender ----------------
        void Itens() => UiMercado.ItensNegociaveis(listaItens, Mercado.Servico(), Mercado.Catalogo(), itemEscolhido, id => { itemEscolhido = id; Itens(); });
        void Prazos() { for (int i = 0; i < prazos.Count; i++) Marcar(prazos[i], Horas[i] == horas); }
        async void Anunciar()
        {
            if (ocupado || Mercado.Atual == null) return;
            int.TryParse(campoInicial.text, out int inicial); int.TryParse(campoFinal.text, out int final);
            if (string.IsNullOrEmpty(itemEscolhido)) { status.text = "Escolha o item que vai vender."; return; }
            if (inicial < 1) { status.text = "Coloque o lance inicial."; return; }
            if (final > 0 && final < inicial) { status.text = "O preço final tem que ser maior que o inicial."; return; }
            ocupado = true; status.text = "Anunciando...";
            var r = await Mercado.Atual.Anunciar(itemEscolhido, inicial, final, horas);
            ocupado = false; if (this == null) return;
            if (!r.ok) { status.text = r.erro; Itens(); return; }
            status.text = "Anunciado! Acompanhe na aba MEUS.";
            itemEscolhido = null; campoInicial.text = campoFinal.text = ""; Itens();
        }

        // ---------------- Meus ----------------
        void Meus()
        {
            UiMercado.Limpar(listaMeus); relogios.Clear();
            var cat = Mercado.Catalogo(); int n = 0;
            foreach (var l in lotes)
            {
                bool meu = l.vendedor == eu, meuLance = l.quemLance == eu;
                if (!meu && !meuLance) continue; n++;
                var lote = l;
                var b = UiMercado.Linha(listaMeus, 66, () => { });
                UiMercado.IconeDoItem(b.transform, 6, 5, 52, l.item, cat);
                UiMercado.FichaAoPassar(b.gameObject, l.item);
                UiMercado.Texto(b.transform, "Nome", 66, 4, 330, 26, UiMercado.NomeDoItem(l.item, cat), 16);
                UiMercado.Texto(b.transform, "Info", 66, 32, 330, 22, meu ? "Você está vendendo" : "<color=#9fe08f>O maior lance é seu</color>", 13).color = RusticHudTheme.Muted;
                // 11/12: what you asked for it, not only the current bid
                UiMercado.Texto(b.transform, "Anuncio", 400, 4, 230, 26, "Inicial " + l.inicial.ToString("N0") + (l.final > 0 ? " · Final " + l.final.ToString("N0") : ""), 14).color = UiMercado.Ambar;
                UiMercado.Texto(b.transform, "Preco", 400, 32, 230, 22, l.lance > 0 ? "Lance " + l.lance.ToString("N0") + (meu ? " (" + Escapar(l.quemLanceNome) + ")" : "") : "Sem lances", 13).color = new Color(1f, .9f, .7f);
                var tempo = UiMercado.Texto(b.transform, "Tempo", 640, 18, 150, 22, Mercado.Atual.Tempo(l.expira), 13); tempo.color = RusticHudTheme.Muted;
                relogios.Add(new KeyValuePair<Text, long>(tempo, l.expira));
                if (meu && l.lance == 0) UiMercado.Botao(b.transform, "Cancelar", W - 230, 10, 150, 42, "CANCELAR", () => Cancelar(lote), 14);
            }
            if (n == 0) UiMercado.Texto(listaMeus, "Vazio", 12, 12, 700, 40, "Você não tem itens à venda nem lances ativos.", 15).color = RusticHudTheme.Muted;
        }
        async void Cancelar(Mercado.Lote l)
        {
            if (ocupado) return; ocupado = true; status.text = "Cancelando...";
            var r = await Mercado.Atual.Cancelar(l.id);
            ocupado = false; if (this == null) return;
            status.text = r.ok ? "Cancelado: o item voltou pelo correio." : r.erro;
            Buscar();
        }

        static string Escapar(string s) => (s ?? "").Replace("<", "‹").Replace(">", "›");
    }
}
