using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // The Raizheim HUD on the PC (08/12/2026, Fabricio's layout picture, with OUR buttons and keys):
    //  · top left: ring + plate (RegionalWorldHud.BuildVitals) and the mission parchment under it;
    //  · top middle: the place's banner;
    //  · top right: the minimap in its bronze frame, with Mochila, Diário, Mapa and Ajustes in a column to its left;
    //  · bottom left: Montar and Voltar;
    //  · bottom middle: the action bar — Q W E, the Super in the big circle, Espaço (dodge), 4 (potion) — and the XP bar;
    //  · the "F · ..." strip above the bar.
    // It only dresses and places what the HUD already builds (same buttons, same keys). Pieces made later (the potion,
    // VOLTAR) are dressed when they show up. Runs before LayoutDoHud takes the default positions.
    // Phone (09/12/2026, Fabricio): the abilities, Super, potion, USAR, attack and dodge stay where they are — only their
    // frames and icons change; the joystick gets the painted base and knob; Mochila, Diário, Ajustes, Montar and Voltar
    // go next to the minimap (top right), in two rows.
    public sealed class PeleDeMadeira : MonoBehaviour
    {
        RectTransform root;
        static bool Cel => UnityEngine.Device.Application.isMobilePlatform;
        public static bool Ativa { get; private set; }
        public static void Vestir(RectTransform root, Component hud)
        {
            if (!HudMadeira.ComArte) return;
            hud.gameObject.AddComponent<PeleDeMadeira>().root = root; Ativa = true;
        }

        // The action bar art (PC09, 1024 x 232): centres of its 3 squares, the circle and the 2 squares.
        const float BarraLargura = 475f, Fator = 475f / 595f, ArteL = 1024f, ArteA = 232f;
        static readonly float[] Centros = { 122.5f, 254f, 385.5f, 573f, 764.5f, 897.5f };
        static float Escala => BarraLargura / ArteL;
        static Vector2 NaBarra(int i, float y = 118f) => new Vector2((Centros[i] - ArteL / 2) * Escala, (ArteA - y) * Escala);

        IEnumerator Start()
        {
            yield return null; yield return null;
            Tudo();
            // late pieces (potion, VOLTAR, …)
            for (int i = 0; i < 40; i++) { yield return new WaitForSecondsRealtime(.25f); Tudo(); }
        }

        void Tudo()
        {
            if (Cel) Combate(); else Barra();
            Missao(); Faixa(); Mapa(); Botoes(); Montar();
            if (!Cel) Usar();
        }

        RectTransform Achar(string nome)
        {
            foreach (var t in root.GetComponentsInChildren<RectTransform>(true)) if (t.name == nome) return t;
            return null;
        }
        static bool Feito(Component c, string marca)
        {
            if (c.transform.Find(marca) != null) return true;
            return false;
        }
        static RectTransform Marca(Transform t, string marca)
        {
            var m = RusticHudTheme.Rect(t, marca, Vector2.one * .5f, Vector2.zero, Vector2.zero); m.gameObject.SetActive(false); return m;
        }
        static void Apagar(Component c)
        {
            var g = c.GetComponent<RoundedHudGraphic>(); if (g != null) { g.color = new Color(0, 0, 0, 0); g.topColor = g.color; g.border = 0; }
            var inlay = c.transform.Find("Inlay"); if (inlay != null) inlay.gameObject.SetActive(false);
            var sup = c.transform.Find("RusticSurface"); if (sup != null) { var sg = sup.GetComponent<RoundedHudGraphic>(); if (sg != null) { sg.color = new Color(0, 0, 0, 0); sg.border = 0; } }
        }
        static RawImage Fundo(RectTransform r, string arte, float escala = 1f)
        {
            var t = HudMadeira.Arte(arte); if (t == null) return null;
            var f = RusticHudTheme.Rect(r, "Arte_" + arte, Vector2.one * .5f, Vector2.zero, r.sizeDelta * escala);
            f.SetAsFirstSibling();
            var img = f.gameObject.AddComponent<RawImage>(); img.texture = t; img.raycastTarget = false; return img;
        }
        static void Por(RectTransform r, Vector2 ancora, Vector2 pivo, Vector2 pos)
        {
            r.anchorMin = r.anchorMax = ancora; r.pivot = pivo; r.anchoredPosition = pos;
        }

        // ---------- action bar ----------
        RectTransform dock;
        void Barra()
        {
            if (dock == null)
            {
                dock = Achar("CombatDock"); if (dock == null) return;
                Apagar(dock);
                Por(dock, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 17));
                dock.sizeDelta = new Vector2(BarraLargura, ArteA * Escala);
                var fundo = Fundo(dock, "PC09_BarraAcoes");
                if (fundo != null) ((RectTransform)fundo.transform).sizeDelta = dock.sizeDelta;
                // the XP bar right under it
                var xp = Achar("BarraXP"); if (xp != null) xp.anchoredPosition = new Vector2(0, 7);
            }
            Vaga("SkillSlot1", 0, 1.02f); Vaga("SkillSlot2", 1, 1.02f); Vaga("SkillSlot3", 2, 1.02f);
            Vaga("Super", 3, 1.66f, true);
            Vaga("RegionalDodge", 4, 1.02f);
            Vaga("Pocao", 5, 1.24f);
            // PC: no I / II tab (Tab still switches the bar)
            var tab = Achar("TrocarBarra"); if (tab != null && tab.gameObject.activeSelf) tab.gameObject.SetActive(false);
            // the keys on the little plaques under the slots
            if (dock != null && dock.Find("Teclas") == null)
            {
                var teclas = RusticHudTheme.Rect(dock, "Teclas", new Vector2(.5f, 0), Vector2.zero, Vector2.zero);
                string[] ids = { "hab1", "hab2", "hab3", "super", "esquiva", "pocao" };
                for (int i = 0; i < ids.Length; i++)
                {
                    string nome = ids[i] == "super" ? "" : Teclas.Nome(ids[i]); if (nome.Length > 6) nome = nome.Substring(0, 6);
                    var t = RusticHudTheme.Label(teclas, "Tecla_" + ids[i], new Vector2(.5f, 0), NaBarra(i, ids[i] == "super" ? 209f : 201f), new Vector2(60, 16), nome.ToUpperInvariant(), 11, TextAnchor.MiddleCenter);
                    t.rectTransform.pivot = new Vector2(.5f, .5f); t.color = new Color(1f, .9f, .62f); t.fontStyle = FontStyle.Bold;
                    t.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .9f);
                }
            }
        }
        void Vaga(string nome, int i, float escala, bool redondo = false)
        {
            var b = Achar(nome); if (b == null || dock == null || Feito(b, "Madeira")) return;
            Marca(b, "Madeira");
            if (b.parent != dock) b.SetParent(dock, true);
            Por(b, new Vector2(.5f, 0), new Vector2(.5f, .5f), NaBarra(i, redondo ? 115.5f : 118.5f));
            b.localScale = Vector3.one * escala * Fator;
            Apagar(b);
            // the dark inside of the slot comes from the bar art; a thin dark lining keeps the icon readable
            var g = b.GetComponent<RoundedHudGraphic>(); if (g != null) { g.color = new Color(.05f, .03f, .02f, .55f); g.topColor = new Color(.12f, .08f, .05f, .55f); }
            // the key now sits on the plaque under the slot
            if (nome == "RegionalDodge") { var t = b.GetComponentInChildren<Text>(); if (t != null) t.enabled = false; }
            if (nome == "Pocao") { var k = b.Find("Tecla"); if (k != null) k.gameObject.SetActive(false); }
            // the dodge: the painted chevrons (ICO_Esquiva) instead of the drawn symbol
            if (nome == "RegionalDodge" && HudMadeira.Arte("ICO_Esquiva") != null)
            {
                foreach (var hi in b.GetComponentsInChildren<HudIcon>(true)) hi.enabled = false;
                HudMadeira.Figura(b, "IconeEsquiva", "ICO_Esquiva", Vector2.one * .5f, Vector2.zero, new Vector2(44, 30));
            }
            // the Super's picture fills its big circle
            if (redondo) foreach (Transform c in b) if (c.name != "Recarga" && c.GetComponent<Text>() == null && c.name != "Madeira") c.localScale = Vector3.one * 1.9f;
        }

        // ---------- phone: the combat buttons keep their places and sizes; only frames and icons change ----------
        void Combate()
        {
            for (int i = 1; i <= 3; i++) Moldura("SkillSlot" + i, 1.16f, .74f);
            Moldura("Super", 1.16f, .76f);
            Moldura("TrocarBarra", 1.2f, 0);
            Moldura("Pocao", 1.2f, 0);
            Botao("RegionalDodge", "ICO_Esquiva");
            Botao("RegionalInteract", "ICO_Usar");
            Ataque(); Joystick();
        }
        // Round wooden frame (PC08) behind the button; the ability / Super picture shrinks into its wooden middle.
        void Moldura(string nome, float fora, float dentro)
        {
            var b = Achar(nome); if (b == null) return;
            float s = b.sizeDelta.x;
            if (!Feito(b, "Madeira"))
            {
                Marca(b, "Madeira"); Apagar(b);
                Fundo(b, "PC08_BotaoRedondo", fora);
                var t = b.GetComponentInChildren<Text>(); if (t != null && t.GetComponent<Outline>() == null) t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .85f);
            }
            if (dentro <= 0) return;
            // made later too (the Super's picture follows the weapon), so checked every pass
            foreach (Transform c in b)
            {
                if (c.name != "Arte" && c.name != "ArteSuper") continue;
                var cr = (RectTransform)c; if (cr.sizeDelta.x <= 0) continue;
                c.localScale = Vector3.one * (s * dentro / cr.sizeDelta.x);
            }
        }
        // Round wooden button with a painted icon (dodge, USAR); its word stays at the bottom.
        void Botao(string nome, string icone)
        {
            var b = Achar(nome); if (b == null || Feito(b, "Madeira")) return;
            Marca(b, "Madeira"); Apagar(b);
            float s = b.sizeDelta.x;
            Fundo(b, "PC08_BotaoRedondo", 1.1f);
            if (HudMadeira.Arte(icone) != null)
            {
                foreach (var hi in b.GetComponentsInChildren<HudIcon>(true)) hi.enabled = false;
                HudMadeira.Figura(b, "Icone", icone, Vector2.one * .5f, new Vector2(0, s * .08f), Vector2.one * s * .5f);
            }
            Rotulo(b);
        }
        static void Rotulo(RectTransform b)
        {
            var t = b.GetComponentInChildren<Text>(); if (t == null) return;
            t.transform.SetAsLastSibling(); t.color = new Color(1f, .92f, .72f);
            if (t.GetComponent<Outline>() == null) t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .9f);
        }
        // The attack: the big framed button (CEL03) with the crossed swords; ATAQUE on its little plaque.
        void Ataque()
        {
            var b = Achar("RegionalAttack"); if (b == null || Feito(b, "Madeira")) return;
            var tex = HudMadeira.Arte("CEL03_BotaoAtaque"); if (tex == null) return;
            Marca(b, "Madeira"); Apagar(b);
            float s = b.sizeDelta.x, alto = s * 1.22f;
            var f = RusticHudTheme.Rect(b, "Arte_CEL03", Vector2.one * .5f, new Vector2(0, -s * .03f), new Vector2(alto * 490f / 512f, alto));
            f.SetAsFirstSibling();
            var img = f.gameObject.AddComponent<RawImage>(); img.texture = tex; img.raycastTarget = false;
            if (HudMadeira.Arte("ICO_Ataque") != null)
            {
                foreach (var hi in b.GetComponentsInChildren<HudIcon>(true)) hi.enabled = false;
                HudMadeira.Figura(b, "Icone", "ICO_Ataque", Vector2.one * .5f, new Vector2(0, s * .06f), Vector2.one * s * .5f);
            }
            var t = b.GetComponentInChildren<Text>();
            if (t != null)
            {
                Rotulo(b);
                t.rectTransform.anchoredPosition = new Vector2(0, -alto * .44f); t.rectTransform.sizeDelta = new Vector2(s * .7f, 18); t.fontSize = 12;
            }
        }
        // The joystick: painted base (CEL01) and the golden knob (CEL02).
        void Joystick()
        {
            var st = Achar("RegionalStick"); if (st == null || Feito(st, "Madeira")) return;
            if (HudMadeira.Arte("CEL01_JoystickBase") == null) return;
            Marca(st, "Madeira"); Apagar(st);
            Fundo(st, "CEL01_JoystickBase", 1.06f);
            var th = st.Find("Thumb") as RectTransform;
            if (th != null && HudMadeira.Arte("CEL02_JoystickManopla") != null)
            {
                Apagar(th);
                HudMadeira.Figura(th, "Manopla", "CEL02_JoystickManopla", Vector2.one * .5f, Vector2.zero, Vector2.one * 64);
            }
        }

        // ---------- mission card: a small piece of parchment right of the ring, under the name band ----------
        public const float CartaoL = 250f;
        void Missao()
        {
            var r = Achar("StoryNotice"); if (r == null || Feito(r, "Madeira")) return;
            Marca(r, "Madeira");
            Apagar(r);
            Por(r, new Vector2(0, 1), new Vector2(0, 1), Cel ? new Vector2(10, -134) : new Vector2(158, -114)); // phone: under the ring
            var f = RusticHudTheme.Rect(r, "Pergaminho", Vector2.zero, Vector2.zero, Vector2.zero);
            f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = new Vector2(-3, -4); f.offsetMax = new Vector2(3, 2); f.SetAsFirstSibling();
            if (HudMadeira.Peca(f, "PC04_Papel", new Vector4(40, 50, 40, 20), .4f) == null) f.gameObject.SetActive(false);
            Font texto = Resources.Load<Font>("Fontes/Alegreya/static/Alegreya-Medium"), titulo = Resources.Load<Font>("Fontes/Cinzel/static/Cinzel-Bold");
            foreach (var t in r.GetComponentsInChildren<Text>(true))
            {
                if (t.name == "StoryTitle")
                {
                    t.text = "MISSÃO"; t.color = new Color(.36f, .2f, .07f); t.fontSize = 13; t.fontStyle = FontStyle.Bold; if (titulo != null) { t.font = titulo; t.fontStyle = FontStyle.Normal; }
                    var tr = t.rectTransform; tr.anchoredPosition = new Vector2(10, -5); tr.sizeDelta = new Vector2(180, 20);
                }
                else if (t.name == "Message")
                {
                    t.color = new Color(.24f, .14f, .06f); t.fontSize = 14; if (texto != null) t.font = texto; t.lineSpacing = .95f;
                    var tr = t.rectTransform; tr.anchoredPosition = new Vector2(10, -26);
                }
            }
            var toggle = r.Find("ToggleStory");
            if (toggle != null)
            {
                Apagar(toggle);
                var tt = toggle.GetComponentInChildren<Text>(); if (tt != null) { tt.color = new Color(.36f, .2f, .07f); tt.fontSize = 16; }
                var tr = (RectTransform)toggle; tr.sizeDelta = new Vector2(24, 20); tr.anchoredPosition = new Vector2(-4, -3);
            }
        }

        // ---------- the place's banner and the "F · ..." strip ----------
        RectTransform faixaUsar; Text dica;
        void Faixa()
        {
            var r = Achar("AreaBanner");
            if (r != null && !Feito(r, "Madeira"))
            {
                Marca(r, "Madeira"); Apagar(r);
                r.sizeDelta = new Vector2(430, 46); r.anchoredPosition = new Vector2(0, -10);
                var f = RusticHudTheme.Rect(r, "Faixa", Vector2.zero, Vector2.zero, Vector2.zero);
                f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero; f.SetAsFirstSibling();
                HudMadeira.Peca(f, "PC05_FaixaLugar", new Vector4(150, 30, 150, 30), .27f);
                var t = r.GetComponentInChildren<Text>(); if (t != null) { t.color = new Color(1f, .9f, .66f); var tr = t.rectTransform; tr.anchoredPosition = new Vector2(38, -5); tr.sizeDelta = new Vector2(354, 36); }
            }
            if (faixaUsar == null)
            {
                var h = Achar("Interact"); if (h == null) return;
                dica = h.GetComponent<Text>();
                // 11/12 (Fabricio: "tamanho desse F" — far too big): a small strip
                faixaUsar = RusticHudTheme.Rect(h.parent, "FaixaInteracao", new Vector2(.5f, 0), new Vector2(0, Cel ? 78 : 132), new Vector2(250, 26));
                faixaUsar.pivot = new Vector2(.5f, 0);
                faixaUsar.SetSiblingIndex(h.GetSiblingIndex());
                if (HudMadeira.Peca(faixaUsar, "PC06_FaixaInteracao", new Vector4(170, 30, 60, 30), .12f) == null) { Destroy(faixaUsar.gameObject); faixaUsar = null; return; }
                HudMadeira.Figura(faixaUsar, "Icone", "ICO_Interagir", new Vector2(0, .5f), new Vector2(3, 0), new Vector2(20, 20));
                var hr = (RectTransform)h; hr.anchoredPosition = new Vector2(10, Cel ? 80 : 134); hr.sizeDelta = new Vector2(210, 22);
                if (dica != null) { dica.color = new Color(1f, .9f, .66f); dica.fontSize = 11; if (dica.GetComponent<Shadow>() == null) dica.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .8f); }
            }
        }

        // The USAR button (PC: "F · Falar com ...") becomes the same strip, clickable.
        void Usar()
        {
            var u = Achar("Usar"); if (u == null || Feito(u, "Madeira")) return;
            Marca(u, "Madeira"); Apagar(u);
            Por(u, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 132));
            u.sizeDelta = new Vector2(250, 26);
            var f = RusticHudTheme.Rect(u, "Faixa", Vector2.zero, Vector2.zero, Vector2.zero);
            f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero; f.SetAsFirstSibling();
            HudMadeira.Peca(f, "PC06_FaixaInteracao", new Vector4(170, 30, 60, 30), .12f);
            HudMadeira.Figura(u, "Icone", "ICO_Interagir", new Vector2(0, .5f), new Vector2(3, 0), new Vector2(20, 20));
            var t = u.GetComponentInChildren<Text>();
            if (t != null)
            {
                t.transform.SetAsLastSibling();
                var tr = t.rectTransform; tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(.5f, .5f); tr.anchoredPosition = new Vector2(10, 0); tr.sizeDelta = new Vector2(210, 22);
                t.color = new Color(1f, .9f, .66f); t.fontSize = 11; t.resizeTextForBestFit = true; t.resizeTextMinSize = 8; t.resizeTextMaxSize = 11; t.alignment = TextAnchor.MiddleCenter;
                if (t.GetComponent<Shadow>() == null) t.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .8f);
            }
        }

        Text xpOrigem, xpPlaca;
        void LateUpdate()
        {
            // the XP numbers on the plaque under the Super (09/12: "coloca o número do XP no lugar do R")
            if (xpPlaca == null && dock != null) { var t = dock.Find("Teclas/Tecla_super"); if (t != null) { xpPlaca = t.GetComponent<Text>(); xpPlaca.fontSize = 10; xpPlaca.rectTransform.sizeDelta = new Vector2(90, 16); } }
            if (xpOrigem == null) { var x = Achar("BarraXP"); if (x != null) { var t = x.Find("Texto"); if (t != null) { xpOrigem = t.GetComponent<Text>(); xpOrigem.enabled = false; } } }
            if (xpPlaca != null && xpOrigem != null) { string v = xpOrigem.text.Replace("XP ", "").Replace(" / ", "/"); if (xpPlaca.text != v) xpPlaca.text = v; }
            if (faixaUsar != null && dica != null) faixaUsar.gameObject.SetActive(dica.isActiveAndEnabled && !string.IsNullOrEmpty(dica.text));
        }

        // ---------- minimap ----------
        void Mapa()
        {
            var m = Achar("MiniMapa"); if (m == null || Feito(m, "Madeira")) return;
            var moldura = m.Find("Moldura"); if (moldura == null) return;
            Marca(m, "Madeira");
            m.anchoredPosition = Cel ? new Vector2(-44, -40) : new Vector2(-50, -46);
            var raw = moldura.GetComponent<RawImage>(); if (raw != null) raw.texture = HudMadeira.Arte("PC07_Minimapa");
            var mr = (RectTransform)moldura; mr.offsetMin = new Vector2(-28, -28); mr.offsetMax = new Vector2(28, 28);
            foreach (var nome in new[] { "Menos", "Mais" })
            {
                var b = m.Find(nome); if (b == null) continue;
                Redondo((RectTransform)b, 30, null);
                ((RectTransform)b).anchoredPosition = nome == "Menos" ? new Vector2(-22, -14) : new Vector2(22, -14);
            }
            // PC: the world map button leaves the ring and joins the row (Botoes). Phone: it stays between − and +.
            if (Cel) { var mm = m.Find("MapaMundo") as RectTransform; if (mm != null) { Marca(mm, "Madeira"); Redondo(mm, 38, "ICO_Mapa"); } }
        }

        // ---------- Mochila, Diário, Mapa, Ajustes: a row in the bottom right corner (nothing next to the minimap) ----------
        // Phone: two rows left of the minimap — Mochila · Diário · Ajustes on top, Montar · Voltar under them.
        const float ColA = -277, ColB = -341, ColC = -405, Linha1 = -46, Linha2 = -120;
        void Botoes()
        {
            if (Cel)
            {
                Linha("RegionalSettingsButton", new Vector2(ColA, Linha1), "ICO_Ajustes", "Ajustes", "");
                Linha("OpenJournal", new Vector2(ColB, Linha1), "ICO_Diario", "Diário", "");
                Linha("RegionalInventoryButton", new Vector2(ColC, Linha1), "ICO_Mochila", "Mochila", "");
                Linha("BotaoRede", new Vector2(ColC, Linha2), "ICO_Social", "Social", ""); // 11/12: next to Montar/Voltar
                Linha("BotaoConversa", new Vector2(ColC - 64, Linha1), "ICO_Conversa", "Conversa", ""); // the folded chat
                Linha("BotaoCorreio", new Vector2(ColC - 64, Linha2), "ICO_Correio", "Correio", ""); // 10/12: mail (PainelDoCorreio)
                return;
            }
            Linha("RegionalInventoryButton", 3, "ICO_Mochila", "Mochila", Teclas.Nome("mochila"));
            Linha("OpenJournal", 2, "ICO_Diario", "Diário", "");
            Linha("MapaMundo", 1, "ICO_Mapa", "Mapa", Teclas.Nome("mapa"));
            Linha("RegionalSettingsButton", 0, "ICO_Ajustes", "Ajustes", "Esc");
            Linha("BotaoCorreio", 4, "ICO_Correio", "Correio", ""); // 10/12: mail (PainelDoCorreio)
            // 11/12 (Fabricio): Social on the other side, next to Montar and Voltar; the chat is a fixed panel, no button
            Linha("BotaoRede", new Vector2(18 + 184, 26 + 46), "ICO_Social", "Social", "", Vector2.zero);
            Linha("BotaoConversa", new Vector2(18 + 256, 26 + 46), "ICO_Conversa", "Conversa", "Enter", Vector2.zero); // 11/12: the folded chat lives here
        }
        void Linha(string nome, int i, string icone, string rotulo, string tecla) => Linha(nome, new Vector2(-44 - 68 * i, 52), icone, rotulo, tecla, new Vector2(1, 0));
        void Linha(string nome, Vector2 pos, string icone, string rotulo, string tecla) => Linha(nome, pos, icone, rotulo, tecla, Vector2.one);
        void Linha(string nome, Vector2 pos, string icone, string rotulo, string tecla, Vector2 ancora)
        {
            var b = Achar(nome); if (b == null || Feito(b, "Madeira")) return;
            Marca(b, "Madeira");
            if (b.parent != root) b.SetParent(root, false);
            b.localScale = Vector3.one;
            Por(b, ancora, new Vector2(.5f, .5f), pos);
            Redondo(b, 52, icone);
            var t = RusticHudTheme.Label(b, "Rotulo", new Vector2(.5f, 0), new Vector2(0, -2), new Vector2(90, 16), rotulo + (string.IsNullOrEmpty(tecla) ? "" : " [" + tecla + "]"), 11, TextAnchor.UpperCenter);
            t.rectTransform.pivot = new Vector2(.5f, 1); t.color = new Color(1f, .92f, .72f); t.fontStyle = FontStyle.Bold;
            t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .85f);
        }
        static void Redondo(RectTransform b, float tam, string icone)
        {
            b.sizeDelta = Vector2.one * tam;
            var g = b.GetComponent<RoundedHudGraphic>(); if (g != null) { g.color = new Color(0, 0, 0, 0); g.topColor = g.color; g.border = 0; g.radius = tam / 2; }
            var arte = Fundo(b, "PC08_BotaoRedondo", 1.12f);
            if (icone == null || HudMadeira.Arte(icone) == null) return;   // no painted icon yet: keep the drawn symbol
            foreach (var hi in b.GetComponentsInChildren<HudIcon>(true)) hi.enabled = false;
            HudMadeira.Figura(b, "Icone", icone, Vector2.one * .5f, Vector2.zero, Vector2.one * tam * .7f);
        }

        // ---------- Montar and Voltar: bottom left ----------
        void Montar()
        {
            var bloco = Achar("AcoesTopo"); if (bloco == null) return;
            if (!Feito(bloco, "Madeira"))
            {
                Marca(bloco, "Madeira"); Apagar(bloco);
                // phone: the block's lower-left corner sits so that Montar lands under Diário and Voltar under Ajustes
                if (Cel) { if (bloco.parent != root) bloco.SetParent(root, false); bloco.localScale = Vector3.one; Por(bloco, Vector2.one, Vector2.zero, new Vector2(ColB - 40, Linha2 - 46)); }
                else Por(bloco, Vector2.zero, Vector2.zero, new Vector2(18, 26));
                bloco.sizeDelta = new Vector2(150, 80);
            }
            Acao(bloco, "MountToggle", new Vector2(40, 46), "ICO_Montar");
            Acao(bloco, "Voltar", new Vector2(Cel ? 40 + (ColA - ColB) : 112, 46), "ICO_Voltar");
        }
        static void Acao(RectTransform bloco, string nome, Vector2 pos, string icone)
        {
            var b = bloco.Find(nome) as RectTransform; if (b == null || Feito(b, "Madeira")) return;
            Marca(b, "Madeira");
            Por(b, Vector2.zero, new Vector2(.5f, .5f), pos);
            Redondo(b, Cel ? 52 : 54, icone);
            var t = b.GetComponentInChildren<Text>();
            if (t != null)
            {
                t.transform.SetAsLastSibling();
                var tr = t.rectTransform; tr.anchorMin = tr.anchorMax = new Vector2(.5f, 0); tr.pivot = new Vector2(.5f, 1); tr.anchoredPosition = new Vector2(0, -2); tr.sizeDelta = new Vector2(120, 16);
                t.fontSize = 11; t.fontStyle = FontStyle.Bold; t.color = new Color(1f, .92f, .72f); t.alignment = TextAnchor.UpperCenter;
                if (t.GetComponent<Outline>() == null) t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .85f);
            }
        }
    }

}
