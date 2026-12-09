using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // Salão das Explorações (02/12/2026): clicking the purple cathedral of the Refúgio opens the room, like the instance
    // room of DDTank. Left: the party (you and three places to invite friends). Right: which exploration, its picture
    // and story, the difficulty (enemies at your level, +2, +4, +6), the recommended level, what can be won, and how
    // the rewards come (cards to turn at the end). The challenges themselves do not exist yet: START waits for them.
    // Each city will have its own hall with its own explorations (data below).
    public sealed class SalaoDasExploracoes : MonoBehaviour
    {
        static readonly Color GoldBorder = new Color(.86f, .66f, .32f, 1f);
        static readonly Color Roxo = new Color(.55f, .32f, .85f);
        static readonly Vector2 WindowSize = new Vector2(1180, 660);
        static readonly Vector2 Top = new Vector2(0, 1);

        sealed class Exploracao
        {
            public string nome, historia; public int nivelDe, nivelAte, fases;
            public string[] premios;   // item ids shown in "PODE GANHAR"
            public bool pronta;        // false = room only, the challenge is still being built
        }
        // Explorations of the Refúgio's hall. To add one: a new entry here (the hall of each city has its own list).
        static readonly Exploracao[] DoRefugio =
        {
            new Exploracao
            {
                nome = "Poço da Seiva Escura", nivelDe = 1, nivelAte = 5, fases = 3,
                historia = "Algo escurece o rio desde a Nascente. Desçam juntos até o poço antigo e descubram o que se esconde na água parada.",
                premios = new[] { ProfileService.CintoDeColeta, "item-tunica-do-aprendiz", "item-elmo-do-templo", "item-botas-reforcadas", "item-luvas-runicas", "item-anel-da-vitalidade", "initiation-warrior", "initiation-arcanist", "initiation-ranger" },
            },
        };
        static readonly string[] Dificuldades = { "NORMAL", "DIFÍCIL", "HEROICO", "PESADELO" };
        static readonly int[] AcimaDoNivel = { 0, 2, 4, 6 };
        public const int CartasParaVirar = 2;

        RegionalInventory inventory;
        RectTransform full, window, premiosArea;
        Text titulo, historia, nivelTexto, dificuldadeTexto, feedback, nomeHeroi, infoHeroi;
        readonly List<Button> botoesDificuldade = new List<Button>();
        System.Action<bool> block;
        int escolhida, dificuldade;

        public bool IsOpen => gameObject.activeSelf;

        public static SalaoDasExploracoes Build(Transform parent, RegionalInventory source, System.Action<bool> blockInput)
        {
            var root = RusticHudTheme.Rect(parent, "SalaoDasExploracoes", Vector2.zero, Vector2.zero, Vector2.zero);
            root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            root.gameObject.AddComponent<Image>().color = new Color(.02f, .01f, .03f, .9f);
            var salao = root.gameObject.AddComponent<SalaoDasExploracoes>();
            salao.inventory = source; salao.full = root; salao.block = blockInput;
            salao.Montar();
            root.gameObject.SetActive(false);
            return salao;
        }

        void Montar()
        {
            window = RusticHudTheme.Rect(full, "Janela", Vector2.one * .5f, Vector2.zero, WindowSize);

            // ---- The party ----
            var sala = Box(window, "Sala", 0, 0, 440, 660);
            Label(sala, "SALA", 24, 16, 300, 40, 26, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            Label(sala, "Até 4 exploradores", 24, 52, 380, 24, 15, TextAnchor.MiddleLeft).color = RusticHudTheme.Muted;
            for (int i = 0; i < 4; i++)
            {
                var vaga = RusticHudTheme.Rect(sala, "Vaga" + i, Top, new Vector2(24 + (i % 2) * 200, -92 - (i / 2) * 250), new Vector2(190, 238));
                var g = RusticHudTheme.Panel(vaga, new Color(.04f, .05f, .08f, 1), 16); g.gradient = true; g.topColor = new Color(.1f, .07f, .16f, 1);
                g.borderColor = i == 0 ? GoldBorder : new Color(.55f, .45f, .7f, .45f); g.border = i == 0 ? 2.5f : 1.5f;
                if (i == 0)
                {
                    RusticHudTheme.Icon(vaga, HudSymbol.Hero, Top, new Vector2(55, -30), 80);
                    nomeHeroi = Label(vaga, "", 10, 124, 170, 30, 18, TextAnchor.MiddleCenter); nomeHeroi.color = RusticHudTheme.Gold; nomeHeroi.fontStyle = FontStyle.Bold;
                    infoHeroi = Label(vaga, "", 10, 156, 170, 50, 15, TextAnchor.UpperCenter); infoHeroi.color = RusticHudTheme.Parchment;
                    Label(vaga, "LÍDER", 10, 206, 170, 22, 13, TextAnchor.MiddleCenter).color = GoldBorder;
                }
                else
                {
                    var convidar = RusticHudTheme.Button(vaga, "Convidar", Top, new Vector2(20, -94), new Vector2(150, 50), "+  CONVIDAR", Convidar);
                    convidar.GetComponentInChildren<Text>().fontSize = 15;
                    Label(vaga, "Vaga livre", 10, 160, 170, 24, 14, TextAnchor.MiddleCenter).color = RusticHudTheme.Muted;
                }
            }

            // ---- The exploration ----
            var painel = Box(window, "Exploracao", 456, 0, 724, 660);
            Label(painel, "SALÃO DAS EXPLORAÇÕES", 28, 16, 500, 40, 24, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            var sair = RusticHudTheme.Button(painel, "Sair", Top, new Vector2(604, -16), new Vector2(100, 40), "SAIR", Close);
            sair.GetComponentInChildren<Text>().fontSize = 15;

            var banner = RusticHudTheme.Rect(painel, "Banner", Top, new Vector2(28, -66), new Vector2(668, 150));
            var bg = RusticHudTheme.Panel(banner, new Color(.08f, .04f, .14f, 1), 16); bg.gradient = true; bg.topColor = new Color(.28f, .14f, .42f, 1);
            bg.borderColor = Roxo; bg.border = 2f;
            titulo = Label(banner, "", 20, 12, 628, 40, 28, TextAnchor.MiddleLeft); titulo.color = new Color(.95f, .88f, 1f); titulo.fontStyle = FontStyle.Bold;
            historia = Label(banner, "", 20, 56, 628, 84, 16, TextAnchor.UpperLeft); historia.color = RusticHudTheme.Parchment;

            Label(painel, "DIFICULDADE", 28, 230, 300, 26, 16, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            for (int i = 0; i < Dificuldades.Length; i++)
            {
                int d = i;
                var b = RusticHudTheme.Button(painel, "Dificuldade" + i, Top, new Vector2(28 + i * 168, -260), new Vector2(158, 42), Dificuldades[i], () => EscolherDificuldade(d));
                b.GetComponentInChildren<Text>().fontSize = 15;
                botoesDificuldade.Add(b);
            }
            dificuldadeTexto = Label(painel, "", 28, 308, 668, 24, 15, TextAnchor.MiddleLeft); dificuldadeTexto.color = RusticHudTheme.Parchment;
            nivelTexto = Label(painel, "", 28, 332, 668, 24, 15, TextAnchor.MiddleLeft); nivelTexto.color = RusticHudTheme.Muted;

            Label(painel, "PODE GANHAR", 28, 366, 300, 26, 16, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            Label(painel, "No fim, cada explorador vira " + CartasParaVirar + " cartas.", 330, 366, 366, 26, 14, TextAnchor.MiddleRight).color = RusticHudTheme.Muted;
            premiosArea = RusticHudTheme.Rect(painel, "Premios", Top, new Vector2(28, -396), new Vector2(668, 150));

            feedback = Label(painel, "", 28, 552, 668, 30, 15, TextAnchor.MiddleLeft); feedback.color = new Color(.85f, .78f, 1f);
            var convidarTodos = RusticHudTheme.Button(painel, "ConvidarAmigos", Top, new Vector2(28, -596), new Vector2(210, 48), "CONVIDAR", Convidar);
            convidarTodos.GetComponentInChildren<Text>().fontSize = 16;
            var iniciar = RusticHudTheme.Button(painel, "Iniciar", Top, new Vector2(436, -596), new Vector2(260, 48), "INICIAR", Iniciar);
            iniciar.GetComponentInChildren<Text>().fontSize = 18; iniciar.GetComponent<RoundedHudGraphic>().borderColor = GoldBorder;
        }

        // ---------- Open / close ----------

        public void Open()
        {
            if (inventory == null || inventory.Service == null) return;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            window.localScale = Vector3.one * UiWindowScale.For(full, WindowSize);
            block?.Invoke(true);
            feedback.text = "";
            Mostrar();
        }
        public void Close()
        {
            gameObject.SetActive(false);
            block?.Invoke(false);
        }

        void Mostrar()
        {
            var e = DoRefugio[Mathf.Clamp(escolhida, 0, DoRefugio.Length - 1)];
            var service = inventory.Service;
            int nivel = service.NivelDoHeroi;
            nomeHeroi.text = string.IsNullOrEmpty(CampaignHome.CharacterName) ? "Você" : CampaignHome.CharacterName;
            var heroi = inventory.World != null && inventory.World.Hero != null ? inventory.World.Hero.Current : null;
            int pc = heroi != null ? ProgressionStats.Poder(ProgressionStats.Calculate(heroi, service.Profile, inventory.Catalog)) : 0;
            infoHeroi.text = "Nível " + nivel + "\nPC " + pc.ToString("N0");
            titulo.text = e.nome + "   <size=16><color=#C9B6E8>" + e.fases + " fases</color></size>";
            titulo.supportRichText = true;
            historia.text = e.historia;
            EscolherDificuldade(dificuldade);
            foreach (Transform t in premiosArea) Destroy(t.gameObject);
            for (int i = 0; i < e.premios.Length && i < 18; i++)
            {
                var item = inventory.Catalog.Find(e.premios[i]);
                if (item == null) continue;
                var tile = RusticHudTheme.Rect(premiosArea, "Premio" + i, Top, new Vector2((i % 9) * 74, -(i / 9) * 74), new Vector2(66, 66));
                var g = tile.gameObject.AddComponent<RoundedHudGraphic>(); g.radius = 10; g.border = 1.5f;
                g.color = new Color(.06f, .05f, .1f, 1); g.borderColor = new Color(.7f, .55f, .95f, .8f);
                if (item.icon != null)
                {
                    var art = RusticHudTheme.Rect(tile, "Arte", Top, new Vector2(4, -4), new Vector2(58, 58)).gameObject.AddComponent<RawImage>();
                    art.texture = item.icon.texture; art.uvRect = ForgeSlot.ItemUv(item); art.raycastTarget = false;
                }
                var nome = item.displayName;
                var trigger = tile.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                var entrar = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter };
                entrar.callback.AddListener(_ => feedback.text = nome);
                trigger.triggers.Add(entrar);
                var tocar = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerClick };
                tocar.callback.AddListener(_ => feedback.text = nome);
                trigger.triggers.Add(tocar);
            }
        }

        void EscolherDificuldade(int d)
        {
            dificuldade = Mathf.Clamp(d, 0, Dificuldades.Length - 1);
            for (int i = 0; i < botoesDificuldade.Count; i++)
            {
                var g = botoesDificuldade[i].GetComponent<RoundedHudGraphic>();
                if (g != null) { g.borderColor = i == dificuldade ? GoldBorder : new Color(.5f, .42f, .62f, .6f); g.border = i == dificuldade ? 3f : 1.5f; }
            }
            var e = DoRefugio[Mathf.Clamp(escolhida, 0, DoRefugio.Length - 1)];
            int nivel = inventory.Service.NivelDoHeroi, acima = AcimaDoNivel[dificuldade];
            dificuldadeTexto.text = dificuldade == 0
                ? "Inimigos do seu nível (" + nivel + "). Prêmios normais."
                : "Inimigos " + acima + " níveis acima do seu (" + (nivel + acima) + "). Cartas mais raras.";
            nivelTexto.text = "Nível recomendado: " + (e.nivelDe + acima) + " – " + (e.nivelAte + acima);
        }

        static RectTransform Box(RectTransform parent, string name, float x, float y, float width, float height)
        {
            var rect = RusticHudTheme.Rect(parent, name, Top, new Vector2(x, -y), new Vector2(width, height));
            var graphic = RusticHudTheme.Panel(rect, new Color(.03f, .025f, .06f, .98f), 22);
            graphic.gradient = true; graphic.topColor = new Color(.09f, .06f, .14f, .98f);
            graphic.borderColor = GoldBorder; graphic.border = 2.5f;
            return rect;
        }
        static Text Label(RectTransform parent, string value, float x, float y, float width, float height, int font, TextAnchor align)
        {
            var text = RusticHudTheme.Label(parent, "Texto", Top, new Vector2(x, -y), new Vector2(width, height), value, font, align);
            text.raycastTarget = false;
            return text;
        }

        void Convidar() { feedback.text = "Os convites para amigos chegam junto com o jogo online."; }

        void Iniciar()
        {
            var e = DoRefugio[Mathf.Clamp(escolhida, 0, DoRefugio.Length - 1)];
            feedback.text = e.pronta ? "" : "Os desafios desta exploração ainda estão sendo construídos.";
        }
    }
}
