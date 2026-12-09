using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // The item card of the backpack (option A chosen by Fabricio on 02/12/2026, "carta" like DDTank):
    //  - top band in the rarity colour, big picture, name, kind, and the Forge in a gold seal (+8);
    //  - a ruler of 12 marks in the colours of the Forge bands (how far to +12);
    //  - the main bonus in a big number (and how much of it is Forge), each attribute with a bar to its ceiling;
    //  - Super, binding, level and hints; the change of combat power;
    //  - for a bag item over an equipped one, the comparison side by side (option C) at the bottom.
    public sealed class FichaDoItem : MonoBehaviour
    {
        const float Largura = 340f;
        static readonly Vector2 Top = new Vector2(0, 1);
        static readonly Color Fundo = new Color(.035f, .03f, .055f, .98f), Ouro = new Color(.91f, .74f, .43f), Apagado = new Color(.62f, .68f, .72f);
        static readonly Color Bom = new Color(.5f, .88f, .54f), Ruim = new Color(1f, .48f, .43f), Trilho = new Color(.16f, .14f, .2f);

        RectTransform raiz, corpo;
        RoundedHudGraphic moldura;

        public static FichaDoItem Criar(RectTransform tooltip)
        {
            foreach (Transform t in tooltip) Destroy(t.gameObject);
            var ficha = tooltip.gameObject.AddComponent<FichaDoItem>();
            ficha.raiz = tooltip;
            ficha.moldura = tooltip.GetComponent<RoundedHudGraphic>();
            return ficha;
        }

        public void Mostrar(ProgressionCatalog catalog, ItemInstance item, ItemInstance compare, int? poder)
        {
            if (corpo != null) Destroy(corpo.gameObject);
            corpo = RusticHudTheme.Rect(raiz, "Ficha", Top, Vector2.zero, new Vector2(Largura, 10));
            var d = item != null ? catalog.Find(item.definitionId) : null;
            if (d == null) { raiz.sizeDelta = new Vector2(Largura, 60); Texto("Item não encontrado.", 14, 14, Largura - 28, 30, Apagado, 14); return; }
            Color raridade = Cor(ItemDescriptions.RarityColor(d, item));
            if (moldura != null) { moldura.color = Fundo; moldura.borderColor = raridade; moldura.border = 2f; }

            // ---- Top band ----
            var faixa = RusticHudTheme.Rect(corpo, "Topo", Top, Vector2.zero, new Vector2(Largura, 78));
            var fg = faixa.gameObject.AddComponent<RoundedHudGraphic>(); fg.radius = 13; fg.raycastTarget = false;
            fg.color = Color.Lerp(Fundo, raridade, .38f); fg.gradient = true; fg.topColor = Color.Lerp(Fundo, raridade, .62f);
            var quadro = RusticHudTheme.Rect(faixa, "Quadro", Top, new Vector2(10, -10), new Vector2(58, 58));
            var qg = quadro.gameObject.AddComponent<RoundedHudGraphic>(); qg.radius = 9; qg.border = 1.5f; qg.color = new Color(.06f, .08f, .11f, 1); qg.borderColor = Ouro; qg.raycastTarget = false;
            if (d.icon != null)
            {
                var arte = RusticHudTheme.Rect(quadro, "Arte", Top, new Vector2(3, -3), new Vector2(52, 52)).gameObject.AddComponent<RawImage>();
                arte.texture = d.icon.texture; arte.uvRect = ForgeSlot.ItemUv(d); arte.raycastTarget = false;
            }
            bool forjavel = Atributos.UsaForja(d.slot);
            float larguraNome = forjavel && item.forgeLevel > 0 ? 196 : 254;
            var nome = Texto(d.displayName, 78, 10, larguraNome, 26, Color.white, 16); nome.fontStyle = FontStyle.Bold;
            Texto((d.unique ? "Única" : RusticHudTheme.RarityName(item.rarity)) + " · " + ItemDescriptions.PieceName(d), 78, 36, larguraNome, 18, Color.Lerp(raridade, Color.white, .55f), 13);
            Texto(ItemDescriptions.BindTag(item) + "  <color=#f0a35e>Nível " + Atributos.NivelDoItem(item) + "</color>", 78, 54, larguraNome, 18, Apagado, 12);
            if (forjavel && item.forgeLevel > 0)
            {
                var selo = RusticHudTheme.Rect(faixa, "Selo", Top, new Vector2(Largura - 66, -16), new Vector2(54, 40));
                var sg = selo.gameObject.AddComponent<RoundedHudGraphic>(); sg.radius = 9; sg.raycastTarget = false;
                Color cf = Cor(ItemDescriptions.ForgeColor(item.forgeLevel));
                sg.color = Color.Lerp(cf, Color.white, .1f); sg.gradient = true; sg.topColor = Color.Lerp(cf, Color.white, .45f);
                var n = RusticHudTheme.Label(selo, "N", Top, Vector2.zero, new Vector2(54, 40), "+" + item.forgeLevel, 22, TextAnchor.MiddleCenter);
                n.color = new Color(.16f, .1f, .03f); n.fontStyle = FontStyle.Bold; n.raycastTarget = false;
            }
            float y = 86;

            // ---- Forge ruler ----
            if (forjavel)
            {
                float passo = (Largura - 28) / ForgeRules.MaxLevel;
                for (int i = 0; i < ForgeRules.MaxLevel; i++)
                {
                    var marca = RusticHudTheme.Rect(corpo, "Marca" + i, Top, new Vector2(14 + i * passo, -y), new Vector2(passo - 4, 7));
                    var mg = marca.gameObject.AddComponent<RoundedHudGraphic>(); mg.radius = 2; mg.raycastTarget = false;
                    mg.color = i < item.forgeLevel ? Cor(ItemDescriptions.ForgeColor(i + 1)) : Trilho;
                }
                Texto(item.forgeLevel >= ForgeRules.MaxLevel ? "FORJA MÁXIMA" : "Forja +" + item.forgeLevel + " de +" + ForgeRules.MaxLevel, 14, y + 10, Largura - 28, 16, Apagado, 11);
                y += 30;
            }

            if (d.rune)
            {
                y = Paragrafo(!string.IsNullOrEmpty(d.description) ? d.description : "Runa: o efeito dela chega numa atualização.", y, new Color(.91f, .85f, .69f), 14);
                y = Paragrafo("Encaixe na aba Runas para usar.", y, Apagado, 12);
                Fechar(y); return;
            }

            // ---- Main bonus ----
            var other = compare != null ? catalog.Find(compare.definitionId) : null;
            var bonus = Atributos.BonusDe(d.slot);
            if (bonus != Atributos.Bonus.Nenhum)
            {
                float valor = Atributos.ValorDoBonus(d, item);
                bool inteiro = bonus == Atributos.Bonus.Dano || bonus == Atributos.Bonus.Armadura || bonus == Atributos.Bonus.Vida;
                string grande = ItemDescriptions.BonusValue(bonus, valor);
                var g = Texto(grande, 14, y - 2, 130, 40, Ouro, 32); g.fontStyle = FontStyle.Bold;
                float xNome = 14 + Mathf.Min(130, g.preferredWidth) + 8;
                string extra = "<color=#9fb3b8>" + ItemDescriptions.BonusName(bonus).ToLowerInvariant() + "</color>";
                if (forjavel && item.forgeLevel > 0 && inteiro)
                {
                    float semForja = valor / (d.slot == EquipmentSlot.MainHand ? Atributos.Forja(item.forgeLevel) : Atributos.ForjaDaRoupa(item.forgeLevel));
                    extra += "\n<size=11><color=#7d9095>" + Mathf.RoundToInt(semForja) + " + " + Mathf.RoundToInt(valor - semForja) + " da Forja</color></size>";
                }
                if (other != null)
                {
                    float diff = valor - Atributos.ValorDoBonus(other, compare);
                    string ds = inteiro ? Mathf.RoundToInt(diff).ToString() : (diff * 100).ToString("0.#") + "%";
                    if (Mathf.Abs(diff) > .001f) extra += "  <b><color=" + (diff > 0 ? "#7be07b>+" : "#ff7a6e>") + ds + "</color></b>";
                }
                Texto(extra, xNome, y + 4, Largura - xNome - 14, 36, Apagado, 14);
                y += 46;
            }

            // ---- Attributes with bars ----
            float qualidade = Atributos.Qualidade(d, item); string rotulo = d.unique ? null : Atributos.RotuloDaQualidade(qualidade);
            Texto(d.unique ? "Atributos" : "Atributos · qualidade " + Mathf.RoundToInt(qualidade * 100) + "%", 14, y, Largura - 28, 16, Apagado, 12);
            if (rotulo != null)
            {
                var etiqueta = RusticHudTheme.Rect(corpo, "Qualidade", Top, new Vector2(Largura - 14 - 96, -(y - 2)), new Vector2(96, 20));
                var eg = etiqueta.gameObject.AddComponent<RoundedHudGraphic>(); eg.radius = 6; eg.raycastTarget = false;
                eg.color = rotulo == "PERFEITA" ? new Color(1f, .78f, .3f) : rotulo == "Excelente" ? new Color(.62f, .42f, .95f) : new Color(.25f, .55f, .35f);
                var et = RusticHudTheme.Label(etiqueta, "T", Top, Vector2.zero, new Vector2(96, 20), rotulo, 12, TextAnchor.MiddleCenter);
                et.color = rotulo == "PERFEITA" ? new Color(.25f, .15f, .02f) : Color.white; et.fontStyle = FontStyle.Bold; et.raycastTarget = false;
            }
            y += 20;
            for (int i = 0; i < Atributos.Quantos; i++)
            {
                var tipo = (Atributos.Tipo)i;
                int v = Atributos.DoItem(d, item, tipo), teto = Atributos.Teto(d, item, tipo);
                if (teto <= 0 && v <= 0) continue;
                int refinado = Atributos.Refino(item, tipo);
                string linha = ItemDescriptions.AttributeName(tipo) + "  <b><color=#efe6d2>" + v + "</color></b><color=#7d9095> / " + teto + "</color>"
                               + (refinado > 0 ? "  <color=#c79bff><b>+" + refinado + "</b></color>" : "");
                if (other != null)
                {
                    int diff = v - Atributos.DoItem(other, compare, tipo);
                    if (diff != 0) linha += "  <b><color=" + (diff > 0 ? "#7be07b>+" : "#ff7a6e>") + diff + "</color></b>";
                }
                Texto(linha, 14, y, Largura - 28, 18, Apagado, 13);
                Barra(14, y + 19, Largura - 28, teto > 0 ? Mathf.Clamp01((float)v / teto) : 0);
                y += 30;
            }

            string super = MecanicasDeArma.NomeDaSuper(d);
            if (!string.IsNullOrEmpty(super)) { var s = Texto("Super · " + super, 14, y + 2, Largura - 28, 20, new Color(.91f, .69f, .29f), 14); s.fontStyle = FontStyle.Bold; y += 26; }
            // 09/12/2026: the style's own advantage (JeitoDaArma), the same one shown on the first choice
            if (d.slot == EquipmentSlot.MainHand && d.attacks != null && d.attacks.Length > 0 && d.attacks[0] != null)
            {
                bool longe = d.attacks[0].shape == AttackShape.Projectile;
                var v = Texto("Vantagem · " + (longe ? JeitoDaArma.LongeNome + "  <color=#cfe7c8>" + JeitoDaArma.LongeTexto : JeitoDaArma.PertoNome + "  <color=#cfe7c8>" + JeitoDaArma.PertoTexto) + "</color>",
                    14, y + 2, Largura - 28, 20, new Color(.62f, .9f, .55f), 13);
                v.fontStyle = FontStyle.Bold; y += 24;
            }
            y = Paragrafo((d.unique ? "Única: os atributos sobem com a Forja, até o máximo no +12. "
                                    : "") + "Refine no Téo para subir cada atributo até +" + Atributos.MaxRefino + "."
                          + "\nDesmontar: " + Atributos.CristaisDoItem(d, item) + " cristais de refino", y + 4, new Color(.49f, .56f, .58f), 12);

            // ---- Combat power ----
            if (poder.HasValue)
            {
                var tira = RusticHudTheme.Rect(corpo, "Poder", Top, new Vector2(12, -y - 4), new Vector2(Largura - 24, 30));
                var tg = tira.gameObject.AddComponent<RoundedHudGraphic>(); tg.radius = 8; tg.raycastTarget = false;
                int p = poder.Value;
                tg.color = p > 0 ? new Color(.1f, .22f, .12f, 1) : p < 0 ? new Color(.25f, .08f, .08f, 1) : new Color(.12f, .12f, .15f, 1);
                var pt = RusticHudTheme.Label(tira, "T", Top, Vector2.zero, new Vector2(Largura - 24, 30),
                    p == 0 ? "Poder de combate sem mudança" : "Poder de combate  " + (p > 0 ? "▲ +" : "▼ −") + Mathf.Abs(p).ToString("N0"), 14, TextAnchor.MiddleCenter);
                pt.color = p > 0 ? Bom : p < 0 ? Ruim : Apagado; pt.fontStyle = FontStyle.Bold; pt.raycastTarget = false;
                y += 40;
            }

            // ---- Side by side with the equipped one ----
            if (other != null)
            {
                Texto("Comparando com o equipado", 14, y + 2, Largura - 28, 16, Apagado, 11);
                y += 20;
                float meio = (Largura - 34) / 2;
                MiniCarta(14, y, meio, "ESTE", d, item, false);
                MiniCarta(20 + meio, y, meio, "EQUIPADO", other, compare, true);
                y += 88;
            }
            Fechar(y);
        }

        void MiniCarta(float x, float y, float largura, string titulo, EquipmentDefinition d, ItemInstance item, bool equipado)
        {
            var c = RusticHudTheme.Rect(corpo, titulo, Top, new Vector2(x, -y), new Vector2(largura, 80));
            var g = c.gameObject.AddComponent<RoundedHudGraphic>(); g.radius = 9; g.raycastTarget = false;
            g.color = new Color(.07f, .06f, .1f, 1); g.border = equipado ? 1.5f : 0; g.borderColor = new Color(.4f, .35f, .5f, 1);
            var bonus = Atributos.BonusDe(d.slot);
            string forja = item.forgeLevel > 0 ? " <color=" + ItemDescriptions.ForgeColor(item.forgeLevel) + ">+" + item.forgeLevel + "</color>" : "";
            Rotulo(c, titulo, 8, 4, largura - 16, 14, Apagado, 10);
            Rotulo(c, "<b>" + d.displayName + "</b>" + forja, 8, 17, largura - 16, 30, Color.white, 12);   // long names wrap to 2 lines
            if (bonus != Atributos.Bonus.Nenhum)
            {
                var v = Rotulo(c, ItemDescriptions.BonusValue(bonus, Atributos.ValorDoBonus(d, item)) + " <size=11><color=#9fb3b8>" + ItemDescriptions.BonusName(bonus).ToLowerInvariant() + "</color></size>", 8, 50, largura - 16, 26, Ouro, 18);
                v.fontStyle = FontStyle.Bold;
            }
        }

        void Barra(float x, float y, float largura, float cheio)
        {
            var t = RusticHudTheme.Rect(corpo, "Trilho", Top, new Vector2(x, -y), new Vector2(largura, 5));
            var tg = t.gameObject.AddComponent<RoundedHudGraphic>(); tg.radius = 2.5f; tg.color = Trilho; tg.raycastTarget = false;
            if (cheio <= 0) return;
            var f = RusticHudTheme.Rect(t, "Cheio", Top, Vector2.zero, new Vector2(Mathf.Max(5, largura * cheio), 5));
            var fg = f.gameObject.AddComponent<RoundedHudGraphic>(); fg.radius = 2.5f; fg.raycastTarget = false;
            fg.color = cheio >= .999f ? new Color(1f, .8f, .3f) : Ouro;
        }

        float Paragrafo(string texto, float y, Color cor, int fonte)
        {
            var t = Texto(texto, 14, y, Largura - 28, 10, cor, fonte);
            float h = Mathf.Max(fonte + 4, t.preferredHeight);
            t.rectTransform.sizeDelta = new Vector2(Largura - 28, h);
            return y + h + 6;
        }

        void Fechar(float y)
        {
            float h = y + 12;
            corpo.sizeDelta = new Vector2(Largura, h);
            raiz.sizeDelta = new Vector2(Largura, h);
        }

        Text Texto(string valor, float x, float y, float largura, float altura, Color cor, int fonte) => Rotulo(corpo, valor, x, y, largura, altura, cor, fonte);

        static Text Rotulo(RectTransform pai, string valor, float x, float y, float largura, float altura, Color cor, int fonte)
        {
            var t = RusticHudTheme.Label(pai, "Texto", Top, new Vector2(x, -y), new Vector2(largura, altura), valor, fonte, TextAnchor.UpperLeft);
            t.color = cor; t.supportRichText = true; t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap;
            return t;
        }

        static Color Cor(string hex) => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;
    }
}
