using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // Small building blocks shared by the Correio and the Leilão windows (10/12/2026): wooden window, labels with
    // the game's fonts, typing fields, scroll lists, the Âmbar icon and the bag item picker. Everything is placed from
    // the top-left corner of its parent (x right, y down).
    // Shrinks a window so it always fits inside its parent (the safe area), with a small margin.
    public sealed class CaberNaTela : MonoBehaviour
    {
        void LateUpdate()
        {
            var r = (RectTransform)transform; var pai = r.parent as RectTransform; if (pai == null) return;
            var tam = r.sizeDelta; var area = pai.rect.size;
            float s = Mathf.Min(1f, (area.x - 24) / Mathf.Max(1, tam.x), (area.y - 24) / Mathf.Max(1, tam.y));
            s = Mathf.Max(.3f, s);
            if (Mathf.Abs(r.localScale.x - s) > .001f) r.localScale = new Vector3(s, s, 1);
        }
    }

    public sealed class PassarPorCima : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public ItemInstance item;
        public void OnPointerEnter(PointerEventData e) => UiMercado.MostrarFicha(item, e.position);
        public void OnPointerExit(PointerEventData e) => UiMercado.EsconderFicha();
        void OnDisable() => UiMercado.EsconderFicha();
    }

    public static class UiMercado
    {
        static Font alegreya, cinzel;
        public static Font Alegreya => alegreya != null ? alegreya : alegreya = Resources.Load<Font>("Fontes/Alegreya/static/Alegreya-Medium");
        public static Font Cinzel => cinzel != null ? cinzel : cinzel = Resources.Load<Font>("Fontes/Cinzel/static/Cinzel-Bold");
        public static readonly Color Ambar = new Color(1f, .72f, .25f);
        static readonly Vector2 TL = new Vector2(0, 1);

        public static RectTransform Tela(Transform raiz, string nome)
        {
            var t = RusticHudTheme.Rect(raiz, nome, Vector2.zero, Vector2.zero, Vector2.zero);
            t.anchorMax = Vector2.one; t.offsetMin = t.offsetMax = Vector2.zero;
            var fundo = t.gameObject.AddComponent<Image>(); fundo.color = new Color(.02f, .01f, 0, .72f);
            return t;
        }
        public static RectTransform Janela(RectTransform tela, Vector2 tam, string titulo, System.Action fechar)
        {
            var j = RusticHudTheme.Rect(tela, "Janela", Vector2.one * .5f, Vector2.zero, tam);
            var g = RusticHudTheme.Panel(j, new Color(.14f, .09f, .05f, .99f), 16); g.gradient = true; g.topColor = new Color(.22f, .14f, .07f, 1);
            g.borderColor = RusticHudTheme.Gold; g.border = 2.5f; g.raycastTarget = true;
            var t = Texto(j, "Titulo", 24, 14, tam.x - 48, 40, titulo, 28, TextAnchor.MiddleLeft); t.font = Cinzel ?? t.font; t.color = RusticHudTheme.Gold;
            var x = RusticHudTheme.Button(j, "Fechar", Vector2.one, new Vector2(-14, -14), new Vector2(42, 42), "×", () => fechar());
            x.GetComponentInChildren<Text>().fontSize = 26;
            j.gameObject.AddComponent<CaberNaTela>();   // 11/12: never bigger than the screen (it was cut on small screens)
            return j;
        }
        public static Text Texto(Transform p, string nome, float x, float y, float w, float h, string valor, int tam = 16, TextAnchor a = TextAnchor.MiddleLeft)
        {
            var t = RusticHudTheme.Label(p, nome, TL, new Vector2(x, -y), new Vector2(w, h), valor, tam, a);
            if (Alegreya != null) t.font = Alegreya;
            t.supportRichText = true; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
        public static Button Botao(Transform p, string nome, float x, float y, float w, float h, string rotulo, UnityEngine.Events.UnityAction acao, int tam = 15)
        {
            var b = RusticHudTheme.Button(p, nome, TL, new Vector2(x, -y), new Vector2(w, h), rotulo, acao);
            var t = b.GetComponentInChildren<Text>(); t.fontSize = tam; if (Alegreya != null) t.font = Alegreya; t.fontStyle = FontStyle.Bold;
            return b;
        }
        public static RectTransform Caixa(Transform p, string nome, float x, float y, float w, float h, float alfa = .55f)
        {
            var r = RusticHudTheme.Rect(p, nome, TL, new Vector2(x, -y), new Vector2(w, h));
            var g = RusticHudTheme.Panel(r, new Color(.05f, .03f, .015f, alfa), 10); g.borderColor = new Color(.74f, .55f, .25f, .55f); g.border = 1.2f;
            return r;
        }
        public static InputField Campo(Transform p, string nome, float x, float y, float w, float h, string dica, bool varias = false, bool numero = false)
        {
            var caixa = RusticHudTheme.Rect(p, nome, TL, new Vector2(x, -y), new Vector2(w, h));
            var cg = RusticHudTheme.Panel(caixa, new Color(.04f, .025f, .01f, 1), 8); cg.borderColor = RusticHudTheme.Copper; cg.border = 1.2f; cg.raycastTarget = true;
            var texto = RusticHudTheme.Label(caixa, "Texto", Vector2.zero, Vector2.zero, Vector2.zero, "", 16, varias ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
            Esticar(texto.rectTransform, 10, varias ? 6 : 0); texto.color = Color.white; texto.supportRichText = false; if (Alegreya != null) texto.font = Alegreya;
            var d = RusticHudTheme.Label(caixa, "Dica", Vector2.zero, Vector2.zero, Vector2.zero, dica, 15, varias ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
            Esticar(d.rectTransform, 10, varias ? 6 : 0); d.color = new Color(1, 1, 1, .35f); d.fontStyle = FontStyle.Italic; if (Alegreya != null) d.font = Alegreya;
            var f = caixa.gameObject.AddComponent<InputField>(); f.textComponent = texto; f.placeholder = d; f.targetGraphic = cg;
            f.lineType = varias ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;
            if (numero) { f.contentType = InputField.ContentType.IntegerNumber; f.keyboardType = TouchScreenKeyboardType.NumberPad; }
            f.shouldHideMobileInput = false; f.caretColor = Color.white; f.customCaretColor = true; f.caretWidth = 2;
            return f;
        }
        static void Esticar(RectTransform r, float lado, float cima)
        { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(.5f, .5f); r.offsetMin = new Vector2(lado, cima); r.offsetMax = new Vector2(-lado, -cima); }

        // A vertical list with a scroll bar; returns the content (add rows of fixed height with Linha).
        public static RectTransform Lista(Transform p, string nome, float x, float y, float w, float h)
        {
            var area = Caixa(p, nome, x, y, w, h, .4f);
            var vista = RusticHudTheme.Rect(area, "Vista", Vector2.zero, Vector2.zero, Vector2.zero); Esticar(vista, 4, 4); vista.offsetMax = new Vector2(-16, -4);
            vista.gameObject.AddComponent<RectMask2D>();
            var img = vista.gameObject.AddComponent<Image>(); img.color = new Color(0, 0, 0, .01f);
            var conteudo = RusticHudTheme.Rect(vista, "Conteudo", TL, Vector2.zero, new Vector2(w - 24, 0));
            conteudo.anchorMin = new Vector2(0, 1); conteudo.anchorMax = new Vector2(1, 1); conteudo.offsetMin = new Vector2(0, conteudo.offsetMin.y); conteudo.offsetMax = new Vector2(0, 0);
            var sr = area.gameObject.AddComponent<ScrollRect>(); sr.viewport = vista; sr.content = conteudo; sr.horizontal = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 30;
            var barra = RusticHudTheme.Rect(area, "Barra", new Vector2(1, 1), new Vector2(-4, -4), new Vector2(8, h - 8));
            var bi = barra.gameObject.AddComponent<Image>(); bi.color = new Color(0, 0, 0, .35f);
            var puxador = RusticHudTheme.Rect(barra, "Puxador", Vector2.zero, Vector2.zero, Vector2.zero); Esticar(puxador, 0, 0);
            var pi = puxador.gameObject.AddComponent<Image>(); pi.color = new Color(RusticHudTheme.Gold.r, RusticHudTheme.Gold.g, RusticHudTheme.Gold.b, .8f);
            var sb = barra.gameObject.AddComponent<Scrollbar>(); sb.handleRect = puxador; sb.targetGraphic = pi; sb.direction = Scrollbar.Direction.BottomToTop;
            sr.verticalScrollbar = sb; sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return conteudo;
        }
        public static void Limpar(RectTransform conteudo) { EsconderFicha(); for (int i = conteudo.childCount - 1; i >= 0; i--) Object.Destroy(conteudo.GetChild(i).gameObject); conteudo.sizeDelta = new Vector2(conteudo.sizeDelta.x, 0); }
        // One clickable row at the bottom of the list.
        public static Button Linha(RectTransform conteudo, float altura, UnityEngine.Events.UnityAction acao, bool marcada = false)
        {
            float y = conteudo.sizeDelta.y;
            var r = RusticHudTheme.Rect(conteudo, "Linha", TL, new Vector2(0, -y), new Vector2(0, altura - 4));
            r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.offsetMin = new Vector2(2, r.offsetMin.y); r.offsetMax = new Vector2(-2, r.offsetMax.y);
            var g = RusticHudTheme.Panel(r, marcada ? new Color(.32f, .2f, .08f, .95f) : new Color(.18f, .115f, .06f, .9f), 8);
            g.borderColor = marcada ? RusticHudTheme.Gold : new Color(.5f, .37f, .17f, .6f); g.border = marcada ? 2 : 1; g.raycastTarget = true;
            var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = g; b.onClick.AddListener(acao);
            conteudo.sizeDelta = new Vector2(conteudo.sizeDelta.x, y + altura);
            return b;
        }

        public static RawImage IconeAmbar(Transform p, float x, float y, float tam)
        {
            var r = RusticHudTheme.Rect(p, "IconeAmbar", TL, new Vector2(x, -y), Vector2.one * tam);
            var img = r.gameObject.AddComponent<RawImage>(); img.texture = HudMadeira.Arte("ICO_Ambar"); img.raycastTarget = false;
            if (img.texture == null) img.color = Ambar;
            return img;
        }
        // "1.234 Âmbar" with the icon, at the top right of a window.
        public static Text Saldo(RectTransform janela)
        {
            var t = Texto(janela, "Saldo", janela.sizeDelta.x - 330, 18, 210, 34, "", 20, TextAnchor.MiddleRight); t.color = Ambar; t.fontStyle = FontStyle.Bold;
            IconeAmbar(janela, janela.sizeDelta.x - 114, 16, 38);
            return t;
        }

        // ---- 11/12: the item itself (picture + the backpack's item card on hover / touch) ----
        public static RectTransform IconeDoItem(Transform p, float x, float y, float tam, ItemInstance it, ProgressionCatalog cat)
        {
            var d = cat != null && it != null ? cat.Find(it.definitionId) : null;
            var q = RusticHudTheme.Rect(p, "IconeDoItem", TL, new Vector2(x, -y), Vector2.one * tam);
            var g = RusticHudTheme.Panel(q, new Color(.06f, .08f, .11f, 1), 8); g.border = 1.6f; g.raycastTarget = true;
            g.borderColor = d != null ? Cor(ItemDescriptions.RarityColor(d, it)) : RusticHudTheme.Copper;
            if (d != null && d.icon != null)
            {
                var arte = RusticHudTheme.Rect(q, "Arte", Vector2.one * .5f, Vector2.zero, Vector2.one * (tam - 6)).gameObject.AddComponent<RawImage>();
                arte.texture = d.icon.texture; arte.uvRect = ForgeSlot.ItemUv(d); arte.raycastTarget = false;
            }
            if (it != null && it.forgeLevel > 0)
            {
                var f = RusticHudTheme.Label(q, "Forja", new Vector2(1, 1), new Vector2(-2, -1), new Vector2(tam, 16), "+" + it.forgeLevel, 12, TextAnchor.UpperRight);
                f.color = new Color(1f, .85f, .4f); f.fontStyle = FontStyle.Bold; f.gameObject.AddComponent<Outline>().effectColor = Color.black;
            }
            FichaAoPassar(q.gameObject, it);
            return q;
        }
        static Color Cor(string hex) { return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white; }

        static RectTransform ficha; static FichaDoItem fichaVista;
        // Shows the full item card (FichaDoItem, the same as the backpack) beside the pointer while over this object.
        public static void FichaAoPassar(GameObject alvo, ItemInstance it)
        {
            if (alvo == null || it == null || string.IsNullOrEmpty(it.instanceId)) return;
            // only enter/exit (an EventTrigger would also eat the scroll wheel and the drag of the lists)
            var p = alvo.GetComponent<PassarPorCima>(); if (p == null) p = alvo.AddComponent<PassarPorCima>();
            p.item = it;
        }
        public static void MostrarFicha(ItemInstance it, Vector2 tela)
        {
            var cat = Mercado.Catalogo(); var raiz = GameObject.Find("RegionSafeArea"); if (cat == null || raiz == null) return;
            if (ficha == null)
            {
                ficha = RusticHudTheme.Rect(raiz.transform, "FichaDoMercado", TL, Vector2.zero, new Vector2(340, 100));
                var g = ficha.gameObject.AddComponent<RoundedHudGraphic>(); g.radius = 13; g.raycastTarget = false;
                fichaVista = FichaDoItem.Criar(ficha);
            }
            ficha.gameObject.SetActive(true); ficha.SetAsLastSibling();
            fichaVista.Mostrar(cat, it, null, null);
            // beside the pointer, kept inside the screen
            var pai = (RectTransform)ficha.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(pai, tela, null, out var local);
            var area = pai.rect; var tam = ficha.sizeDelta;
            float x = local.x + 24, y = local.y + 20;
            if (x + tam.x > area.xMax) x = local.x - 24 - tam.x;
            y = Mathf.Clamp(y, area.yMin + tam.y, area.yMax);
            ficha.anchorMin = ficha.anchorMax = new Vector2(.5f, .5f);
            ficha.anchoredPosition = new Vector2(x - area.center.x, y - area.center.y);
        }
        public static void EsconderFicha() { if (ficha != null) ficha.gameObject.SetActive(false); }

        public static string NomeDoItem(ItemInstance it, ProgressionCatalog cat)
        {
            var d = cat != null && it != null ? cat.Find(it.definitionId) : null;
            if (d == null) return "Item";
            string cor = ItemDescriptions.RarityColor(d, it);
            return "<color=" + cor + ">" + d.displayName + (it.forgeLevel > 0 ? " +" + it.forgeLevel : "") + "</color>";
        }
        public static string Raridade(ItemInstance it, ProgressionCatalog cat)
        {
            var d = cat != null && it != null ? cat.Find(it.definitionId) : null;
            if (d == null) return "";
            return (d.unique ? "Única" : RusticHudTheme.RarityName(it.rarity)) + " · Nv " + Atributos.NivelDoItem(it);
        }

        // Fills a list with the bag items that can be traded (not bound, not equipped, not runes).
        public static void ItensNegociaveis(RectTransform conteudo, ProfileService s, ProgressionCatalog cat, string escolhido, System.Action<string> escolher)
        {
            Limpar(conteudo);
            if (s == null) return;
            var itens = new List<ItemInstance>(s.Profile.inventory);
            itens.Sort((a, b) => b.rarity.CompareTo(a.rarity));
            int n = 0;
            foreach (var it in itens)
            {
                if (s.MotivoSemNegociar(it.instanceId) != null) continue;
                string id = it.instanceId;
                var b = Linha(conteudo, 50, () => escolher(id), id == escolhido);
                IconeDoItem(b.transform, 4, 2, 42, it, cat);
                Texto(b.transform, "Nome", 54, 4, 360, 22, NomeDoItem(it, cat), 16);
                Texto(b.transform, "Info", 54, 25, 360, 18, Raridade(it, cat), 12).color = RusticHudTheme.Muted;
                FichaAoPassar(b.gameObject, it);
                n++;
            }
            if (n == 0) Texto(conteudo, "Vazio", 10, 10, 360, 60, "Nenhum item que possa ser negociado.\nItens equipados uma vez ficam vinculados.", 14).color = RusticHudTheme.Muted;
        }

        public static void BloquearHeroi(bool sim)
        {
            var w = Object.FindFirstObjectByType<RegionalWorld>();
            if (w == null || w.Hero == null) return;
            var input = w.Hero.GetComponent<ArenaInput>(); if (input == null) return;
            if (sim) input.Desktop?.Cancel();
            input.BlockCommands(sim);
        }
    }
}
