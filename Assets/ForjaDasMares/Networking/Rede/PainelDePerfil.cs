using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // Another player's profile (11/12/2026, Fabricio: "quero poder ver o perfil do outro jogador ... clicando no nome").
    // Opens from his frame on the left, from the Social window's member list and from his name in the chat.
    // It looks like your own Mochila: his body on the stage (same studio pose, wings and mist of his Forge), his 10
    // pieces with the full item card on hover, his level, name, PC and the 5 numbers.
    // The data is asked to his phone (message 20) and comes back as one message (21). It is only for showing; nothing
    // in it changes anything (later the server will answer this from his saved profile).
    public sealed class PainelDePerfil : MonoBehaviour
    {
        public const byte TPedir = 20, TPerfil = 21;
        static PainelDePerfil atual;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() { var go = new GameObject("PainelDePerfil"); DontDestroyOnLoad(go); atual = go.AddComponent<PainelDePerfil>(); }

        [Serializable] public class Perfil
        {
            public string nome = "", heroId = ""; public int nivel, pc, vida, dano, ataque, armadura, defesa, genero;
            public ItemInstance[] itens = new ItemInstance[0];
        }

        static readonly string[] Rotulos = { "Cabeça", "Luvas", "Armadura", "Calças", "Botas", "Arma", "Manto", "Anel", "Anel", "Colar" };
        static readonly EquipmentSlot[] Espacos = { EquipmentSlot.Head, EquipmentSlot.Hands, EquipmentSlot.Armor, EquipmentSlot.Legs, EquipmentSlot.Feet,
            EquipmentSlot.MainHand, EquipmentSlot.Cloak, EquipmentSlot.Accessory, EquipmentSlot.Ring2, EquipmentSlot.Artifact };

        RedeDoJogo rede; RectTransform tela, janela, palco, numeros; Text status, titulo; RawImage imagem; EquipmentPaperDoll boneco;
        ulong pedidoDe; float pedidoEm;

        // ---------------- open ----------------
        public static void Abrir(ulong quem, string nome) { if (atual != null) atual.Pedir(quem, nome); }

        void Pedir(ulong quem, string nome)
        {
            var r = RedeDoJogo.Atual; if (r == null || !r.NaSala) return;
            if (tela == null && !Montar()) return;
            tela.gameObject.SetActive(true); tela.SetAsLastSibling(); UiMercado.BloquearHeroi(true);
            titulo.text = "PERFIL · " + Escapar(nome).ToUpperInvariant();
            Limpar(); status.text = "Buscando o perfil de " + Escapar(nome) + "...";
            pedidoDe = quem; pedidoEm = Time.unscaledTime;
            r.EnviarMundo(TPedir, quem, (ref FastBufferWriter w) => { w.WriteValueSafe((byte)1); });
        }
        void Fechar() { if (tela != null) tela.gameObject.SetActive(false); UiMercado.BloquearHeroi(false); UiMercado.EsconderFicha(); }

        void Update()
        {
            if (rede == null) { rede = RedeDoJogo.Atual; if (rede == null) return; rede.MensagemDoMundo += Chegou; }
            if (tela != null && tela.gameObject.activeSelf && pedidoEm > 0 && Time.unscaledTime - pedidoEm > 6 && status.text.StartsWith("Buscando"))
                status.text = "O jogador não respondeu. Tente de novo.";
        }
        void OnDestroy() { if (rede != null) rede.MensagemDoMundo -= Chegou; }

        void Chegou(ulong de, byte tipo, FastBufferReader r)
        {
            if (tipo == TPedir) { Responder(de); return; }
            if (tipo != TPerfil) return;
            r.ReadValueSafe(out string json);
            if (de != pedidoDe || tela == null || !tela.gameObject.activeSelf) return;
            Perfil p = null; try { p = JsonUtility.FromJson<Perfil>(json); } catch { }
            if (p == null) { status.text = "Perfil ilegível."; return; }
            pedidoEm = 0; Mostrar(p, de);
        }

        // ---------------- my side: answer with my profile ----------------
        void Responder(ulong para)
        {
            var inv = FindFirstObjectByType<RegionalInventory>(); var s = inv != null ? inv.Service : null;
            var cat = inv != null ? inv.Catalog : null; var hero = inv != null && inv.World != null && inv.World.Hero != null ? inv.World.Hero.Current : null;
            if (s == null || cat == null || hero == null) return;
            var perfil = s.Profile; var stats = ProgressionStats.Calculate(hero, perfil, cat);
            var p = new Perfil
            {
                nome = CampaignHome.CharacterName, heroId = hero.heroId,
                nivel = ProgressionStats.Level(perfil.experience, cat.maximumLevel), pc = ProgressionStats.Poder(stats),
                vida = stats.maximumHealth, dano = stats.damage, ataque = stats.ataque, armadura = stats.armadura, defesa = stats.defesa,
                genero = AccountService.Character != null ? Mathf.Clamp(AccountService.Character.gender, 0, 1) : 0,
            };
            var set = perfil.Loadout(hero.heroId);
            p.itens = new ItemInstance[set != null ? set.items.Length : 0];
            for (int i = 0; i < p.itens.Length; i++) p.itens[i] = perfil.Item(set.items[i]) ?? new ItemInstance();
            string json = JsonUtility.ToJson(p);
            rede.EnviarMundo(TPerfil, para, (ref FastBufferWriter w) => { w.WriteValueSafe(json); });
        }

        // ---------------- the window ----------------
        const float W = 640, H = 720;
        readonly RectTransform[] espacos = new RectTransform[10];
        bool Montar()
        {
            var raiz = GameObject.Find("RegionSafeArea"); if (raiz == null) return false;
            tela = UiMercado.Tela(raiz.transform, "TelaPerfil");
            janela = UiMercado.Janela(tela, new Vector2(W, H), "PERFIL", Fechar);
            titulo = janela.Find("Titulo").GetComponent<Text>();
            palco = UiMercado.Caixa(janela, "Palco", 20, 64, W - 40, 520, .9f);
            imagem = RusticHudTheme.Rect(palco, "Personagem", new Vector2(0, 1), new Vector2(4, -4), new Vector2(W - 48, 512)).gameObject.AddComponent<RawImage>();
            imagem.raycastTarget = false;
            boneco = imagem.gameObject.AddComponent<EquipmentPaperDoll>();
            boneco.Configure(imagem); boneco.Studio((int)(W - 48), 512);
            for (int i = 0; i < 10; i++)
            {
                bool direita = i >= 5; int linha = i % 5;
                var e = UiMercado.Caixa(palco, "Espaco" + i, direita ? W - 40 - 92 : 14, 12 + linha * 100, 78, 78, .85f);
                var t = UiMercado.Texto(palco, "Rotulo" + i, direita ? W - 40 - 100 : 6, 92 + linha * 100, 94, 16, Rotulos[i], 12, TextAnchor.MiddleCenter); t.color = new Color(1f, .92f, .72f);
                espacos[i] = e;
            }
            numeros = UiMercado.Caixa(janela, "Numeros", 20, 594, W - 40, 106, .9f);
            status = UiMercado.Texto(numeros, "Status", 14, 8, W - 68, 30, "", 16);
            tela.gameObject.SetActive(false);
            return true;
        }

        void Limpar()
        {
            foreach (var e in espacos) if (e != null) for (int i = e.childCount - 1; i >= 0; i--) if (e.GetChild(i).name != "RusticSurface") Destroy(e.GetChild(i).gameObject);
            for (int i = numeros.childCount - 1; i >= 0; i--) { var c = numeros.GetChild(i); if (c.name != "RusticSurface" && c.name != "Status") Destroy(c.gameObject); }
            imagem.enabled = false;
        }

        void Mostrar(Perfil p, ulong de)
        {
            Limpar(); var cat = Mercado.Catalogo();
            // the pieces, in the same places as your Mochila
            for (int i = 0; i < 10; i++)
            {
                int at = (int)Espacos[i];
                var it = at < p.itens.Length ? p.itens[at] : null;
                if (it == null || string.IsNullOrEmpty(it.instanceId)) continue;
                UiMercado.IconeDoItem(espacos[i], 3, 3, 72, it, cat);
            }
            // the stage: his body if he is in this area (his real look), otherwise yours dressed in his pieces
            HeroPresentation corpo = null;
            foreach (var j in RedeDoJogo.Atual.Remotos) if (j != null && j.Ultimo.quem == de && j.Corpo != null) corpo = j.Corpo.GetComponent<HeroPresentation>();
            if (corpo == null) { var w = FindFirstObjectByType<RegionalWorld>(); if (w != null && w.Hero != null) corpo = w.Hero.GetComponent<HeroPresentation>(); }
            var perfil = new PlayerProfile();
            var set = new HeroLoadout { heroId = p.heroId, items = new string[Mathf.Max(EquipmentSlots.Count, p.itens.Length)] };
            for (int i = 0; i < p.itens.Length; i++)
                if (p.itens[i] != null && !string.IsNullOrEmpty(p.itens[i].instanceId)) { perfil.inventory.Add(p.itens[i]); set.items[i] = p.itens[i].instanceId; }
            perfil.loadouts.Add(set);
            imagem.enabled = true;
            if (corpo != null) boneco.Refresh(corpo, perfil, p.heroId);
            // level, name, PC and the 5 numbers
            status.text = "";
            var nv = UiMercado.Caixa(numeros, "Nivel", 14, 8, 36, 36, 1f);
            UiMercado.Texto(nv, "N", 0, 0, 36, 36, p.nivel.ToString(), 16, TextAnchor.MiddleCenter).color = RusticHudTheme.Gold;
            UiMercado.Texto(numeros, "Nome", 58, 8, 220, 36, "<b>" + Escapar(p.nome) + "</b>", 18).color = new Color(1f, .92f, .72f);
            UiMercado.Texto(numeros, "PC", W - 300, 8, 240, 36, "<color=#F9C775>PC</color>  " + p.pc.ToString("N0"), 22, TextAnchor.MiddleRight);
            string[] nomes = { "Vida", "Dano", "Ataque", "Armadura", "Defesa" };
            int[] valores = { p.vida, p.dano, p.ataque, p.armadura, p.defesa };
            float larg = (W - 68) / 5f;
            for (int i = 0; i < 5; i++)
            {
                var c = UiMercado.Caixa(numeros, "Chip" + i, 14 + i * larg, 52, larg - 8, 46, .7f);
                UiMercado.Texto(c, "Rotulo", 8, 2, larg - 20, 18, nomes[i], 12).color = RusticHudTheme.Muted;
                UiMercado.Texto(c, "Valor", 8, 20, larg - 20, 24, valores[i].ToString("N0"), 17).color = Color.white;
            }
        }

        static string Escapar(string s) => (s ?? "").Replace("<", "‹").Replace(">", "›");
    }
}
