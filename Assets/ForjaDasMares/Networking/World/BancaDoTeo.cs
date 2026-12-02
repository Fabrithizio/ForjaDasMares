using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // Banca do Téo (30/11/2026): the forge hub of the Refúgio. On the left an illustrated banner with Téo; on the right
    // three big doors: LOJA (buy starter gear), FORJA (strengthen pieces, compose stones) and REFINO (dismantle any piece into crystals, refine attributes).
    // The banner uses Resources/MenuArt/ForjaDoTeo when that picture exists; until then a warm-tinted backdrop.
    public sealed class BancaDoTeo : MonoBehaviour
    {
        static readonly Color GoldBorder = new Color(.86f, .66f, .32f, 1f);
        static readonly Color Ember = new Color(1f, .55f, .2f);
        static readonly Vector2 WindowSize = new Vector2(1180, 660);
        static readonly Vector2 Top = new Vector2(0, 1);

        // Shop: the starter weapons and the first clothes and rings (Fabricio, 30/11: a way to get stronger at the start).
        // Everything Common, at the buyer's level (its numbers follow the level ruler).
        static readonly string[] ShopItems =
        {
            "initiation-warrior", "initiation-arcanist", "initiation-ranger",
            "item-tunica-do-aprendiz", "item-elmo-do-templo", "item-botas-reforcadas",
            "item-luvas-runicas", "item-anel-de-cobre-simples", "item-anel-da-vitalidade",
        };
        // Prices at level 1; on the gold ruler they grow with the band of the items sold (02/12/2026).
        static readonly int[] ShopPrices = { 45, 45, 45, 30, 35, 35, 40, 30, 45 };
        int Preco(int i) => Atributos.Ouro(ShopPrices[i], Atributos.Faixa(inventory.Service.NivelDoHeroi));
        static readonly string[] Falas =
        {
            "\"Ferro bom aguenta o martelo. Gente boa também.\"",
            "\"Duas peças iguais viram uma melhor. Nada se perde na minha banca.\"",
            "\"Do +5 pra cima, leve o Selo. Eu aviso, mas ninguém escuta.\"",
            "\"Quatro pedras pequenas fazem uma grande. Paciência é metade da Forja.\"",
        };

        RegionalInventory inventory;
        ForgePanel forge;
        RectTransform full, window, home, shopView, embers;
        Text goldText, bagText, feedback, quote, infoText;
        RectTransform info;
        readonly List<Button> buyButtons = new List<Button>();
        readonly List<RectTransform> sparks = new List<RectTransform>();
        readonly List<float> sparkSpeed = new List<float>();
        System.Action<bool> block;
        bool wasInForge;

        public bool IsOpen => gameObject.activeSelf;

        public static BancaDoTeo Build(Transform parent, RegionalInventory source, System.Action<bool> blockInput)
        {
            var root = RusticHudTheme.Rect(parent, "TownShop", Vector2.zero, Vector2.zero, Vector2.zero);
            root.anchorMax = Vector2.one; root.offsetMin = root.offsetMax = Vector2.zero;
            root.gameObject.AddComponent<Image>().color = new Color(.015f, .012f, .01f, .9f);
            var banca = root.gameObject.AddComponent<BancaDoTeo>();
            banca.inventory = source; banca.full = root; banca.block = blockInput;
            banca.BuildLayout();
            banca.forge = ForgePanel.Build(root, source);
            root.gameObject.SetActive(false);
            return banca;
        }

        // ---------- Layout ----------

        void BuildLayout()
        {
            // Named ShopPanel: the Forge hides it while it is open (ForgePanel.Open).
            window = RusticHudTheme.Rect(full, "ShopPanel", Vector2.one * .5f, Vector2.zero, WindowSize);
            BuildBanner();

            var right = Box(window, "Balcao", 440, 0, 740, 660);
            Label(right, "O QUE VAI SER HOJE?", 28, 16, 420, 40, 26, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            RusticHudTheme.Icon(right, HudSymbol.Coin, Top, new Vector2(470, -22), 26);
            goldText = Label(right, "", 502, 16, 110, 40, 19, TextAnchor.MiddleLeft); goldText.color = RusticHudTheme.Gold;
            RusticHudTheme.Icon(right, HudSymbol.Bag, Top, new Vector2(612, -22), 26);
            bagText = Label(right, "", 644, 16, 90, 40, 17, TextAnchor.MiddleLeft); bagText.color = RusticHudTheme.Parchment;

            home = Area(right, "Portas");
            var weapon = inventory.Catalog.Find(ShopItems[0]);
            var ring = inventory.Catalog.Find(ShopItems[3]);
            Door(home, 0, "LOJA", "Armas, roupas e anéis para começar a jornada.", ItemArt(weapon, out Rect uvA), uvA, OpenShopView);
            Door(home, 1, "FORJA", "Fortaleça arma, cabeça, armadura, luvas e botas até o +12. Junte pedras para subir de nível.",
                Resources.Load<Texture2D>("Forge/pedra_nv5"), ForgeSlot.FullUv, () => OpenForge(ForgePanel.Fortalecer));
            Door(home, 2, "REFINO", "Desmonte peças em cristais e use-os para subir os atributos até +10. Nunca falha.",
                ItemArt(ring, out Rect uvB), uvB, () => OpenForge(ForgePanel.Refino));

            BuildShopView(right);
            feedback = Label(right, "", 28, 548, 690, 40, 16, TextAnchor.MiddleCenter); feedback.color = RusticHudTheme.Parchment;
            var close = RusticHudTheme.Button(right, "Sair", Top, new Vector2(520, -596), new Vector2(196, 46), "SAIR · ESC", Close);
            close.GetComponentInChildren<Text>().fontSize = 17;
        }

        void BuildBanner()
        {
            var banner = RusticHudTheme.Rect(window, "Ilustracao", Top, Vector2.zero, new Vector2(430, 660));
            var frame = RusticHudTheme.Panel(banner, new Color(.05f, .03f, .02f, 1), 22); frame.borderColor = GoldBorder; frame.border = 2.5f;
            bool hasArt = Resources.Load<Texture2D>("MenuArt/ForjaDoTeo") != null;
            var art = MenuArtwork.Fill(banner, "Arte", hasArt ? "MenuArt/ForjaDoTeo" : "MenuArt/RoutesBackdrop", hasArt ? Color.white : new Color(1f, .62f, .38f, 1));
            art.rectTransform.offsetMin = new Vector2(6, 6); art.rectTransform.offsetMax = new Vector2(-6, -6);
            // A dark plate under the text, so it reads over any picture.
            var plate = RusticHudTheme.Rect(banner, "Placa", Vector2.zero, Vector2.zero, Vector2.zero);
            plate.anchorMax = new Vector2(1, 0); plate.offsetMin = new Vector2(6, 6); plate.offsetMax = new Vector2(-6, 210);
            var plateGraphic = plate.gameObject.AddComponent<RoundedHudGraphic>(); plateGraphic.radius = 16; plateGraphic.border = 0; plateGraphic.raycastTarget = false;
            plateGraphic.color = new Color(.02f, .012f, .008f, .82f);
            embers = RusticHudTheme.Rect(banner, "Brasas", Vector2.zero, Vector2.zero, Vector2.zero);
            embers.anchorMax = Vector2.one; embers.offsetMin = embers.offsetMax = Vector2.zero;
            for (int i = 0; i < 18; i++)
            {
                var spark = RusticHudTheme.Rect(embers, "Brasa", Vector2.zero, new Vector2(Random.Range(30, 400), Random.Range(0, 640)), Vector2.one * Random.Range(3f, 7f));
                var g = spark.gameObject.AddComponent<RoundedHudGraphic>(); g.radius = 4; g.border = 0; g.raycastTarget = false;
                g.color = new Color(Ember.r, Random.Range(.4f, .8f), Ember.b, Random.Range(.4f, .9f));
                sparks.Add(spark); sparkSpeed.Add(Random.Range(25f, 70f));
            }
            var title = Label(banner, "FORJA DO TÉO", 26, 470, 380, 50, 36, TextAnchor.MiddleLeft); title.color = RusticHudTheme.Gold; title.fontStyle = FontStyle.Bold;
            title.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .9f);
            Label(banner, "Mestre artesão do Refúgio do Último Sino", 28, 518, 380, 24, 16, TextAnchor.MiddleLeft).color = new Color(1f, .78f, .5f);
            quote = Label(banner, "", 28, 552, 376, 80, 16, TextAnchor.UpperLeft); quote.color = RusticHudTheme.Parchment; quote.fontStyle = FontStyle.Italic;
            // The card of a piece for sale: over the picture while the mouse is on it (PC) or after a tap (phone).
            info = RusticHudTheme.Rect(banner, "FichaDaLoja", Top, new Vector2(14, -14), new Vector2(402, 632));
            var infoBack = RusticHudTheme.Panel(info, new Color(.02f, .05f, .06f, .96f), 18); infoBack.borderColor = GoldBorder; infoBack.border = 2; infoBack.raycastTarget = false;
            infoText = Label(info, "", 24, 22, 356, 590, 17, TextAnchor.UpperLeft); infoText.color = RusticHudTheme.Parchment; infoText.supportRichText = true;
            info.gameObject.SetActive(false);
        }

        void Door(RectTransform parent, int index, string title, string text, Texture art, Rect uv, UnityEngine.Events.UnityAction action)
        {
            var button = RusticHudTheme.Button(parent, "Porta" + title, Top, new Vector2(24, -74 - index * 156), new Vector2(692, 142), "", action);
            var back = button.GetComponent<RoundedHudGraphic>();
            back.radius = 18; back.gradient = true; back.color = new Color(.03f, .07f, .085f, 1); back.topColor = new Color(.08f, .15f, .17f, 1);
            back.borderColor = GoldBorder; back.border = 2; back.SetVerticesDirty();
            var tile = RusticHudTheme.Rect(button.transform, "Arte", Top, new Vector2(14, -11), new Vector2(120, 120));
            var tileBack = tile.gameObject.AddComponent<RoundedHudGraphic>(); tileBack.radius = 16; tileBack.border = 1.5f; tileBack.raycastTarget = false;
            tileBack.gradient = true; tileBack.color = new Color(.12f, .06f, .02f, 1); tileBack.topColor = new Color(.3f, .16f, .05f, 1); tileBack.borderColor = new Color(1f, .7f, .35f, .7f);
            Picture(tile, art, uv, new Vector2(10, -10), 100, 1);
            var name = Label((RectTransform)button.transform, title, 156, 22, 420, 40, 30, TextAnchor.MiddleLeft); name.color = RusticHudTheme.Gold; name.fontStyle = FontStyle.Bold;
            var about = Label((RectTransform)button.transform, text, 158, 64, 440, 60, 16, TextAnchor.UpperLeft); about.color = RusticHudTheme.Parchment;
            Label((RectTransform)button.transform, "›", 618, 30, 60, 80, 64, TextAnchor.MiddleCenter).color = RusticHudTheme.Gold;
            var label = button.GetComponentInChildren<Text>(); if (label != null && label.text == "") label.gameObject.SetActive(false);
        }

        static void Picture(RectTransform parent, Texture texture, Rect uv, Vector2 position, float size, float alpha)
        {
            if (texture == null) return;
            var image = RusticHudTheme.Rect(parent, "Imagem", Top, position, Vector2.one * size).gameObject.AddComponent<RawImage>();
            image.texture = texture; image.uvRect = uv; image.raycastTarget = false; image.color = new Color(1, 1, 1, alpha);
        }

        static Texture ItemArt(EquipmentDefinition item, out Rect uv)
        {
            uv = ForgeSlot.ItemUv(item);
            return item != null && item.icon != null ? item.icon.texture : null;
        }

        void BuildShopView(RectTransform parent)
        {
            shopView = Area(parent, "Loja");
            var back = RusticHudTheme.Button(shopView, "VoltarPortas", Top, new Vector2(24, -70), new Vector2(150, 40), "‹  VOLTAR", OpenHome);
            back.GetComponentInChildren<Text>().fontSize = 16;
            Label(shopView, "LOJA DO TÉO", 196, 70, 300, 40, 22, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            for (int i = 0; i < ShopItems.Length; i++)
            {
                var item = inventory.Catalog.Find(ShopItems[i]);
                if (item == null) { buyButtons.Add(null); continue; }
                int index = i;
                // 3 columns × 3 rows of cards.
                var card = RusticHudTheme.Rect(shopView, "Item" + i, Top, new Vector2(24 + (i % 3) * 232, -122 - (i / 3) * 140), new Vector2(222, 132));
                var g = RusticHudTheme.Panel(card, new Color(.03f, .07f, .085f, 1), 14); g.gradient = true; g.topColor = new Color(.07f, .13f, .15f, 1); g.borderColor = new Color(.86f, .66f, .32f, .55f); g.border = 1.5f;
                var tile = RusticHudTheme.Rect(card, "Arte", Top, new Vector2(10, -10), new Vector2(74, 74));
                var tileBack = tile.gameObject.AddComponent<RoundedHudGraphic>(); tileBack.radius = 10; tileBack.border = 1.5f; tileBack.raycastTarget = false;
                tileBack.color = new Color(.05f, .1f, .12f, 1); tileBack.borderColor = RusticHudTheme.Parchment;
                Picture(tile, ItemArt(item, out Rect uv), uv, new Vector2(3, -3), 68, 1);
                var name = Label(card, item.displayName, 92, 8, 124, 40, 14, TextAnchor.UpperLeft); name.color = RusticHudTheme.Gold; name.fontStyle = FontStyle.Bold;
                Label(card, RusticHudTheme.SlotName(item.slot), 92, 50, 124, 18, 13, TextAnchor.MiddleLeft).color = RusticHudTheme.Muted;
                var buy = RusticHudTheme.Button(card, "Comprar", Top, new Vector2(10, -92), new Vector2(202, 32), "COMPRAR · " + Preco(i) + " OURO", () => Buy(index));
                buy.GetComponentInChildren<Text>().fontSize = 13;
                buy.GetComponent<RoundedHudGraphic>().borderColor = GoldBorder;
                buyButtons.Add(buy);
                // Mouse over (PC) or tap on the card (phone): its card on the left.
                var trigger = card.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                AddTrigger(trigger, UnityEngine.EventSystems.EventTriggerType.PointerEnter, () => ShowInfo(index));
                AddTrigger(trigger, UnityEngine.EventSystems.EventTriggerType.PointerClick, () => ShowInfo(index));
                if (!UnityEngine.Device.Application.isMobilePlatform) AddTrigger(trigger, UnityEngine.EventSystems.EventTriggerType.PointerExit, HideInfo);
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Test line: the unique weapons without depending on luck. Not in the final build.
            var test = RusticHudTheme.Button(shopView, "Teste", Top, new Vector2(420, -70), new Vector2(296, 40), "TESTE · armas Únicas grátis", GiveTestItems);
            test.GetComponentInChildren<Text>().fontSize = 13; test.GetComponentInChildren<Text>().color = new Color(1f, .62f, .82f);
#endif
        }

        static void AddTrigger(UnityEngine.EventSystems.EventTrigger trigger, UnityEngine.EventSystems.EventTriggerType type, System.Action action)
        {
            var entry = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => action());
            trigger.triggers.Add(entry);
        }
        void ShowInfo(int index)
        {
            var item = inventory.Catalog.Find(ShopItems[index]);
            if (item == null) return;
            infoText.text = ItemDescriptions.ForSale(item, Atributos.Faixa(inventory.Service.NivelDoHeroi));
            info.gameObject.SetActive(true);
        }
        void HideInfo() => info.gameObject.SetActive(false);

        static RectTransform Box(RectTransform parent, string name, float x, float y, float width, float height)
        {
            var rect = RusticHudTheme.Rect(parent, name, Top, new Vector2(x, -y), new Vector2(width, height));
            var graphic = RusticHudTheme.Panel(rect, new Color(.025f, .06f, .075f, .98f), 22);
            graphic.gradient = true; graphic.topColor = new Color(.05f, .12f, .14f, .98f);
            graphic.borderColor = GoldBorder; graphic.border = 2.5f;
            return rect;
        }

        static RectTransform Area(RectTransform parent, string name)
        {
            var rect = RusticHudTheme.Rect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero);
            rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        static Text Label(RectTransform parent, string value, float x, float y, float width, float height, int font, TextAnchor align)
        {
            var text = RusticHudTheme.Label(parent, "Texto", Top, new Vector2(x, -y), new Vector2(width, height), value, font, align);
            text.raycastTarget = false;
            return text;
        }

        // ---------- Open / close ----------

        public void Open()
        {
            if (inventory == null || inventory.Service == null) return;
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            window.gameObject.SetActive(true);
            window.localScale = Vector3.one * UiWindowScale.For(full, WindowSize);
            if (forge != null && forge.IsOpen) forge.Close();
            block?.Invoke(true);
            quote.text = Falas[Random.Range(0, Falas.Length)];
            feedback.text = "";
            OpenHome();
        }

        // ESC: first closes the Forge (back to the hub), then the hub.
        public void Close()
        {
            if (forge != null && forge.IsOpen) { forge.Close(); if (forge.IsOpen) return; Refresh(); return; }
            gameObject.SetActive(false);
            block?.Invoke(false);
        }

        void OpenHome() { home.gameObject.SetActive(true); shopView.gameObject.SetActive(false); HideInfo(); Refresh(); }
        void OpenShopView() { home.gameObject.SetActive(false); shopView.gameObject.SetActive(true); feedback.text = "Tudo comum e do seu nível. Os atributos de cada peça são sorteados."; Refresh(); }
        void OpenForge(int mode) { feedback.text = ""; forge?.Open(mode); }

        void Buy(int index)
        {
            var service = inventory.Service;
            service.BuyCommonEquipment(ShopItems[index], Preco(index));
            feedback.text = service.Message;
            SonsDoJogo.Tocar("UI_Clique", .5f);
            Refresh();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        static readonly string[] TestItemIds = { "coracao-v1", "netuno-v3" };
        void GiveTestItems()
        {
            var service = inventory.Service;
            int given = 0;
            foreach (var id in TestItemIds) if (service.GrantTestEquipment(id, ItemRarity.Legendary)) given++;
            feedback.text = given > 0 ? given + " arma(s) única(s) foram para a mochila." : service.Message;
            Refresh();
        }
#endif

        void Refresh()
        {
            var profile = inventory.Service.Profile;
            int used = InventoryRules.BagCount(profile), capacity = inventory.Catalog.inventoryCapacity;
            goldText.text = profile.coins.ToString("N0");
            bagText.text = used + "/" + capacity;
            for (int i = 0; i < buyButtons.Count; i++)
                if (buyButtons[i] != null)
                {
                    buyButtons[i].interactable = profile.coins >= Preco(i) && used < capacity && profile.expedition == null;
                    buyButtons[i].GetComponentInChildren<Text>().text = "COMPRAR · " + Preco(i) + " OURO";
                }
        }

        void Update()
        {
            // Embers rising from the furnace, wrapping back to the bottom.
            for (int i = 0; i < sparks.Count; i++)
            {
                var p = sparks[i].anchoredPosition;
                p.y += sparkSpeed[i] * Time.unscaledDeltaTime;
                p.x += Mathf.Sin(Time.unscaledTime * 1.7f + i) * 12f * Time.unscaledDeltaTime;
                if (p.y > 640) { p.y = 0; p.x = Random.Range(30f, 400f); }
                sparks[i].anchoredPosition = p;
            }
            // Back from the Forge: gold and bag may have changed.
            bool forgeOpen = forge != null && forge.IsOpen;
            if (wasInForge && !forgeOpen) Refresh();
            wasInForge = forgeOpen;
        }
    }
}
