using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // The ability card (Fabricio, 03/12/2026: "explicação melhor, sem bagunça de texto, tipo as armas"): a strip in the
    // colour of the rarity, the picture with its rarity border, name and kind, three number chips (damage in blows of
    // the weapon in hand and its real value, wait, Fôlego) and the two forms, one line each, the one of the weapon in
    // hand lit up. Shown in the HABILIDADES tab when an ability is chosen.
    public sealed class FichaDaHabilidade : MonoBehaviour
    {
        RectTransform raiz; RoundedHudGraphic fundo, faixa, moldura; Image icone; Text nome, tipo, vazio, talentos;
        readonly Text[] chipValor = new Text[3], chipNome = new Text[3];
        Text perto, longe; RoundedHudGraphic pertoFundo, longeFundo;
        static readonly Vector2 Top = new Vector2(0, 1);
        // Opens the talent tree of the ability shown (set by Habilidades).
        public System.Action<string> AoVerTalentos;
        Button botaoTalentos; string mostrado;

        public static FichaDaHabilidade Criar(RectTransform parent, Vector2 at, Vector2 size)
        {
            var r = RusticHudTheme.Rect(parent, "FichaDaHabilidade", Top, at, size);
            var f = r.gameObject.AddComponent<FichaDaHabilidade>(); f.raiz = r; f.Montar(size);
            return f;
        }

        void Montar(Vector2 size)
        {
            fundo = RusticHudTheme.Panel(raiz, new Color(.025f, .055f, .07f, .98f), 14); fundo.border = 2;
            var fx = RusticHudTheme.Rect(raiz, "Faixa", Top, new Vector2(2, -2), new Vector2(size.x - 4, 6));
            faixa = fx.gameObject.AddComponent<RoundedHudGraphic>(); faixa.radius = 3; faixa.border = 0; faixa.raycastTarget = false;
            // Picture with the rarity frame.
            var mold = RusticHudTheme.Rect(raiz, "Moldura", Top, new Vector2(12, -16), new Vector2(76, 76));
            moldura = mold.gameObject.AddComponent<RoundedHudGraphic>(); moldura.radius = 12; moldura.border = 3; moldura.color = new Color(0, 0, 0, .6f); moldura.raycastTarget = false;
            var mask = RusticHudTheme.Rect(mold, "Mascara", Vector2.one * .5f, Vector2.zero, new Vector2(68, 68));
            var shape = mask.gameObject.AddComponent<RoundedHudGraphic>(); shape.radius = 9; shape.border = 0; shape.raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            icone = RusticHudTheme.Rect(mask, "Icone", Vector2.one * .5f, Vector2.zero, new Vector2(68, 68)).gameObject.AddComponent<Image>();
            icone.raycastTarget = false; icone.preserveAspect = true;
            nome = RusticHudTheme.Label(raiz, "Nome", Top, new Vector2(100, -10), new Vector2(270, 30), "", 23); nome.color = RusticHudTheme.Gold;
            tipo = RusticHudTheme.Label(raiz, "Tipo", Top, new Vector2(100, -38), new Vector2(270, 22), "", 15);
            botaoTalentos = RusticHudTheme.Button(raiz, "VerTalentos", Top, new Vector2(size.x - 140, -10), new Vector2(128, 44), "TALENTOS", () => { if (mostrado != null) AoVerTalentos?.Invoke(mostrado); });
            botaoTalentos.GetComponentInChildren<Text>().fontSize = 14;
            talentos = botaoTalentos.GetComponentInChildren<Text>(); talentos.supportRichText = true;
            // Three chips: damage · wait · Fôlego.
            string[] nomes = { "DANO", "ESPERA", "FÔLEGO" };
            float[] larguras = { 196, 102, 100 };
            float x = 100;
            for (int i = 0; i < 3; i++)
            {
                var chip = RusticHudTheme.Rect(raiz, "Chip" + i, Top, new Vector2(x, -64), new Vector2(larguras[i], 32));
                var g = chip.gameObject.AddComponent<RoundedHudGraphic>(); g.radius = 8; g.border = 1; g.color = new Color(.05f, .1f, .12f, 1); g.borderColor = new Color(.3f, .4f, .42f, .8f); g.raycastTarget = false;
                chipNome[i] = RusticHudTheme.Label(chip, "N", new Vector2(0, .5f), new Vector2(8, 0), new Vector2(60, 26), nomes[i], 12); chipNome[i].color = RusticHudTheme.Muted;
                chipValor[i] = RusticHudTheme.Label(chip, "V", new Vector2(1, .5f), new Vector2(-8, 0), new Vector2(larguras[i] - 60, 26), "", 16, TextAnchor.MiddleRight);
                chipValor[i].rectTransform.pivot = new Vector2(1, .5f); chipValor[i].color = RusticHudTheme.Parchment; chipValor[i].fontStyle = FontStyle.Bold;
                x += larguras[i] + 6;
            }
            // The two forms.
            perto = Forma(size, -102, "Perto", out pertoFundo);
            longe = Forma(size, -160, "Longe", out longeFundo);
            vazio = RusticHudTheme.Label(raiz, "Vazio", Vector2.one * .5f, Vector2.zero, new Vector2(size.x - 40, 60), "Toque numa habilidade para ver os detalhes dela aqui.", 16, TextAnchor.MiddleCenter);
            vazio.color = RusticHudTheme.Muted;
        }
        Text Forma(Vector2 size, float y, string nomeForma, out RoundedHudGraphic g)
        {
            var r = RusticHudTheme.Rect(raiz, nomeForma, Top, new Vector2(10, y), new Vector2(size.x - 20, 54));
            g = r.gameObject.AddComponent<RoundedHudGraphic>(); g.radius = 8; g.border = 1.5f; g.raycastTarget = false;
            var t = RusticHudTheme.Label(r, "Texto", Top, new Vector2(10, -3), new Vector2(size.x - 40, 50), "", 14, TextAnchor.UpperLeft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; t.supportRichText = true;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 11; t.resizeTextMaxSize = 14;
            return t;
        }

        public void Mostrar(AbilityDefinition a, HeroCombat combat)
        {
            bool tem = a != null; mostrado = tem ? a.scriptId : null;
            vazio.gameObject.SetActive(!tem);
            foreach (Transform child in raiz) if (child != vazio.transform && child.name != "RusticSurface") child.gameObject.SetActive(tem);
            if (!tem) { fundo.borderColor = RusticHudTheme.Copper; fundo.SetVerticesDirty(); return; }
            var cor = HabilidadesReais.CorDaRaridade(a.scriptId);
            fundo.borderColor = cor; fundo.SetVerticesDirty();
            faixa.color = cor; faixa.SetVerticesDirty();
            moldura.borderColor = cor; moldura.SetVerticesDirty();
            icone.sprite = IconesDeHabilidade.De(a);
            nome.text = a.displayName;
            tipo.text = HabilidadesReais.NomesDeRaridade[HabilidadesReais.Raridade(a.scriptId)] + " · " + HabilidadesReais.NomesDeEstilo[HabilidadesReais.Estilo(a.scriptId)];
            tipo.color = cor;
            int compradas = 0;
            var lista = ArvoreDeTalentos.DaHabilidade(a.scriptId);
            foreach (var t in lista) if (Talentos.Tem(t.id)) compradas++;
            talentos.text = lista.Count > 0 ? "TALENTOS  <color=#7FE0C8>" + compradas + "/4</color>" : "sem talentos";
            botaoTalentos.interactable = lista.Count > 0;
            float g = HabilidadesReais.GolpesDe(a.scriptId);
            float golpe = combat != null ? combat.DanoDoGolpe : 0;
            chipValor[0].text = g <= 0 ? "—" : g.ToString("0.##") + "× golpe" + (golpe > 0 ? "  ≈ " + Mathf.RoundToInt(g * golpe) : "");
            chipValor[1].text = HabilidadesReais.Espera(a).ToString("0") + " s";
            chipValor[2].text = a.energyCost <= 0 ? "vida" : HabilidadesReais.Custo(a).ToString("0");
            bool naMao = combat != null && combat.RangedWeapon;
            perto.text = Linha("PERTO", HabilidadesReais.NomeDaForma(a.scriptId, false), HabilidadesReais.Alcance(a.scriptId, false), a.descricaoEspada);
            longe.text = Linha("LONGE", HabilidadesReais.NomeDaForma(a.scriptId, true), HabilidadesReais.Alcance(a.scriptId, true), a.descricaoCajado);
            Acender(pertoFundo, perto, !naMao, cor); Acender(longeFundo, longe, naMao, cor);
        }
        static string Linha(string forma, string nomeDaForma, string alcance, string texto) =>
            "<b>" + forma + (string.IsNullOrEmpty(nomeDaForma) ? "" : " · " + nomeDaForma) + "</b>" + (string.IsNullOrEmpty(alcance) ? "" : "  <color=#A3BFCC>" + alcance + "</color>") + "\n" + texto;
        static void Acender(RoundedHudGraphic g, Text t, bool aceso, Color cor)
        {
            g.color = aceso ? new Color(cor.r * .18f, cor.g * .18f, cor.b * .18f, 1) : new Color(.03f, .05f, .06f, 1);
            g.borderColor = aceso ? cor : new Color(.25f, .3f, .32f, .6f); g.SetVerticesDirty();
            t.color = aceso ? RusticHudTheme.Parchment : RusticHudTheme.Muted;
        }
    }
}
