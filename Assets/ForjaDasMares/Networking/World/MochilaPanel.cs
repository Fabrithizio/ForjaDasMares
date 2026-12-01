using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // Personagem e Mochila (RPG regional). Opens on the character with the equipment around it and the
    // inventory beside it. Status, Talentos, Runas and Recursos are tabs.
    // Same visual kit as the Forja (ForgeSlot, rounded gold frames, UiWindowScale).
    public sealed class MochilaPanel : MonoBehaviour
    {
        static readonly Color GoldBorder = new Color(.86f, .66f, .32f, 1f);
        static readonly Color EmptyBorder = new Color(.55f, .45f, .3f, .55f);
        static readonly Color LockedBorder = new Color(.35f, .32f, .28f, .6f);
        static readonly Color Cyan = new Color(.4f, .9f, .95f);
        static readonly Vector2 WindowSize = new Vector2(1180, 760);

        // Equipment spaces shown around the character. slot == null means "not created yet" (locked).
        sealed class EquipSpace
        {
            public string label; public EquipmentSlot? slot; public HudSymbol symbol;
            public EquipSpace(string l, EquipmentSlot? s, HudSymbol h) { label = l; slot = s; symbol = h; }
        }
        static readonly EquipSpace[] Spaces =
        {
            // Left column: what is worn. Right column: what is held and carried. (26/11: head, cloak, hands and feet opened.)
            // From top to bottom like the body (Fabricio, 30/11): head, gloves, armour, trousers, boots.
            new EquipSpace("Cabeça", EquipmentSlot.Head, HudSymbol.Hero),
            new EquipSpace("Luvas", EquipmentSlot.Hands, HudSymbol.Shield),
            new EquipSpace("Armadura", EquipmentSlot.Armor, HudSymbol.Armor),
            new EquipSpace("Calças", EquipmentSlot.Legs, HudSymbol.Armor),
            new EquipSpace("Botas", EquipmentSlot.Feet, HudSymbol.Dodge),
            new EquipSpace("Arma", EquipmentSlot.MainHand, HudSymbol.Sword),
            new EquipSpace("Manto", EquipmentSlot.Cloak, HudSymbol.Armor), // mantles and capes (took the second hand's place)
            new EquipSpace("Anel", EquipmentSlot.Accessory, HudSymbol.Accessory),
            new EquipSpace("Anel", EquipmentSlot.Ring2, HudSymbol.Accessory),
            new EquipSpace("Colar", EquipmentSlot.Artifact, HudSymbol.Artifact),
        };
        static readonly string[] FilterNames = { "TODOS", "ARMAS", "ROUPAS", "ACESSÓRIOS" };
        // Which items each filter shows (ROUPAS = everything worn on the body). The runes do not show in the bag: they
        // live in the Runas tab. The ORDEM button only orders what is shown; it never hides anything.
        static readonly EquipmentSlot[][] FilterSlots =
        {
            null,
            new[] { EquipmentSlot.MainHand, EquipmentSlot.OffHand },
            new[] { EquipmentSlot.Armor, EquipmentSlot.Head, EquipmentSlot.Cloak, EquipmentSlot.Hands, EquipmentSlot.Feet, EquipmentSlot.Legs },
            new[] { EquipmentSlot.Accessory, EquipmentSlot.Artifact },
        };
        bool Matches(EquipmentDefinition d) => !d.rune && (FilterSlots[filter] == null || System.Array.IndexOf(FilterSlots[filter], d.slot) >= 0);
        static readonly string[] SortNames = { "RARIDADE", "NÍVEL", "TIPO" };
        // Bag grid: 6 columns, 5 rows in view (the rest scrolls). Cells 20% bigger than before (Fabricio, 29/11),
        // so the items' art can be seen.
        const int Columns = 6, Rows = 5; const float Cell = 90, CellArt = 82;

        RegionalInventory inventory;
        Action<bool> blockInput;
        Action<int> openLegacy;
        RectTransform full, window, equipPage, statusPage, resourcePage, talentPage, runePage, skillPage, tooltip;
        // Talentos
        Text talentPoints, talentFeedback, resetLabel;
        Button resetButton;
        readonly Text[] talentRanks = new Text[6], talentTotals = new Text[6];
        readonly Button[] talentButtons = new Button[6];
        readonly RoundedHudGraphic[][] talentPips = new RoundedHudGraphic[6][];
        bool pendingReset;
        // Runas
        Text runeFeedback;
        Text tooltipText, nameText, levelText, powerText, xpText, countText, goldText, noticeText, actionLabel, discardLabel, sortLabel;
        RectTransform xpFill;
        readonly ForgeSlot[] equipSlots = new ForgeSlot[Spaces.Length];
        readonly List<ForgeSlot> bagSlots = new List<ForgeSlot>();
        readonly Button[] pageTabs = new Button[6];
        readonly Button[] filterTabs = new Button[FilterNames.Length];
        readonly Text[] chipValues = new Text[5];
        readonly List<Text> statValues = new List<Text>(), statNotes = new List<Text>();
        readonly Text[] stoneCounts = new Text[ForgeRules.StoneLevels];
        Text luckCount, sealCount, deliveryCount, resourceGold;
        Button actionButton, discardButton, claimButton;
        RawImage portrait;
        EquipmentPaperDoll paperDoll;
        readonly List<ItemInstance> shown = new List<ItemInstance>();

        int page, filter, sort, lastRevision = -1;
        string selected, pendingDiscard, lastNotice;
        float lastClickTime; string lastClickId;

        public bool IsOpen => gameObject.activeSelf;

        public static MochilaPanel Build(Transform parent, RegionalInventory source, Action<bool> block, Action<int> legacy)
        {
            var root = RusticHudTheme.Rect(parent, "Mochila", Vector2.zero, Vector2.zero, Vector2.zero);
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;
            root.gameObject.AddComponent<Image>().color = new Color(.005f, .01f, .015f, .62f);
            var panel = root.gameObject.AddComponent<MochilaPanel>();
            panel.inventory = source; panel.full = root; panel.blockInput = block; panel.openLegacy = legacy;
            panel.BuildLayout();
            root.gameObject.SetActive(false);
            return panel;
        }

        // ---------- Layout ----------

        void BuildLayout()
        {
            window = RusticHudTheme.Rect(full, "Janela", Vector2.one * .5f, Vector2.zero, WindowSize);

            var header = Box(window, "Cabecalho", 0, 0, 1180, 70, 18);
            RusticHudTheme.Icon(header, HudSymbol.Hero, Top, new Vector2(20, -13), 44);
            Label(header, "PERSONAGEM", 74, 8, 260, 34, 28, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            Label(header, "Equipamentos, status e recursos", 76, 40, 260, 20, 13, TextAnchor.MiddleLeft).color = RusticHudTheme.Muted;
            string[] tabs = { "EQUIPAMENTO", "STATUS", "TALENTOS", "RUNAS", "RECURSOS", "HABILIDADES" };
            HudSymbol[] tabIcons = { HudSymbol.Sword, HudSymbol.Scroll, HudSymbol.Fury, HudSymbol.Rune, HudSymbol.Coin, HudSymbol.SpellBurst };
            for (int i = 0; i < tabs.Length; i++)
            {
                int pick = i;
                pageTabs[i] = RusticHudTheme.Button(header, "Aba" + i, Top, new Vector2(330 + i * 128, -13), new Vector2(124, 44), tabs[i], () => SetPage(pick));
                var text = pageTabs[i].GetComponentInChildren<Text>();
                text.fontSize = 12; text.rectTransform.anchoredPosition = new Vector2(13, 0); text.rectTransform.sizeDelta = new Vector2(94, 40);
                RusticHudTheme.Icon(pageTabs[i].transform, tabIcons[i], new Vector2(0, .5f), new Vector2(10, 0), 22);
            }
            var close = RusticHudTheme.Button(header, "Fechar", Top, new Vector2(1118, -13), new Vector2(46, 44), "X", Close);
            close.GetComponentInChildren<Text>().fontSize = 20;

            BuildEquipPage();
            BuildStatusPage();
            BuildTalentPage();
            BuildRunePage();
            BuildResourcePage();
            // Learned abilities and the two bars (built by Habilidades when the page is first opened).
            skillPage = Area(window, "Habilidades");

            noticeText = Label(window, "", 20, 726, 1140, 28, 16, TextAnchor.MiddleCenter);
            noticeText.color = RusticHudTheme.Parchment;
            var shadow = noticeText.gameObject.AddComponent<Outline>(); shadow.effectColor = new Color(0, 0, 0, .9f);

            tooltip = RusticHudTheme.Rect(window, "Detalhes", Top, Vector2.zero, new Vector2(330, 430));
            var tip = RusticHudTheme.Panel(tooltip, new Color(.02f, .045f, .055f, .98f), 14); tip.borderColor = GoldBorder; tip.border = 2;
            tooltipText = RusticHudTheme.Label(tooltip, "Texto", Top, new Vector2(16, -12), new Vector2(298, 406), "", 14, TextAnchor.UpperLeft);
            tooltipText.horizontalOverflow = HorizontalWrapMode.Wrap; tooltipText.supportRichText = true;
            tooltip.gameObject.SetActive(false);
        }

        void BuildEquipPage()
        {
            equipPage = Area(window, "Equipamento");

            // Left: the character, framed by the equipment.
            var hero = Box(equipPage, "Heroi", 0, 80, 580, 640, 22);
            // The studio (30/11/2026): the hero's own stage fills the whole area above the bar; the slots sit on top of it.
            var portraitRect = RusticHudTheme.Rect(hero, "Personagem", Top, new Vector2(6, -6), new Vector2(568, 522));
            portrait = portraitRect.gameObject.AddComponent<RawImage>();
            paperDoll = portraitRect.gameObject.AddComponent<EquipmentPaperDoll>();
            paperDoll.Configure(portrait);
            paperDoll.Studio(568, 522);

            for (int i = 0; i < Spaces.Length; i++)
            {
                bool right = i >= 5; int row = i % 5;
                var slot = Slot(hero, "Equip_" + Spaces[i].label, right ? 484 : 20, -(20 + row * 100), 76, Spaces[i].label);
                int index = i;
                slot.clicked = s => { if (s.HasContent) EquippedClicked((string)s.content); };
                slot.dropped = (source, target) => { if (source.fromBag) EquipFromBag((string)source.content, index); };
                equipSlots[i] = slot;
                if (Spaces[i].slot == null) DrawLock(slot.Rect);
                else
                {
                    var hint = RusticHudTheme.Icon(slot.Rect, Spaces[i].symbol, Vector2.one * .5f, Vector2.zero, 38);
                    hint.name = "Dica"; hint.color = new Color(.6f, .55f, .4f, .35f); hint.transform.SetSiblingIndex(1);
                }
            }

            // Identity and the main status under the character.
            // A slim bar: PC in the middle, a thin XP line, then the 5 main numbers (Fabricio, 30/11).
            var band = RusticHudTheme.Rect(hero, "Identidade", Top, new Vector2(6, -534), new Vector2(568, 100));
            var bandBack = RusticHudTheme.Panel(band, new Color(.02f, .045f, .055f, .96f), 16); bandBack.border = 0;
            // Layout A (Fabricio, 30/11): level and name on the left of the bar, PC in the middle.
            var medal = RusticHudTheme.Rect(band, "Nivel", Top, new Vector2(10, -2), new Vector2(32, 32));
            var medalBack = medal.gameObject.AddComponent<RoundedHudGraphic>();
            medalBack.radius = 16; medalBack.border = 2; medalBack.gradient = true; medalBack.raycastTarget = false;
            medalBack.color = new Color(.12f, .08f, .02f, 1); medalBack.topColor = new Color(.26f, .18f, .05f, 1); medalBack.borderColor = new Color(.93f, .62f, .15f, 1);
            levelText = Label(medal, "", 0, 0, 32, 32, 15, TextAnchor.MiddleCenter); levelText.color = new Color(1f, .85f, .45f); levelText.fontStyle = FontStyle.Bold;
            nameText = Label(band, "", 50, 2, 150, 32, 18, TextAnchor.MiddleLeft); nameText.color = RusticHudTheme.Gold; nameText.fontStyle = FontStyle.Bold;
            nameText.horizontalOverflow = HorizontalWrapMode.Wrap; nameText.resizeTextForBestFit = true; nameText.resizeTextMinSize = 12; nameText.resizeTextMaxSize = 18;
            powerText = Label(band, "", 200, 2, 220, 32, 24, TextAnchor.MiddleCenter);
            powerText.color = new Color(1f, .85f, .45f); powerText.fontStyle = FontStyle.Bold; powerText.supportRichText = true;
            xpText = Label(band, "", 430, 8, 124, 22, 11, TextAnchor.MiddleRight); xpText.color = RusticHudTheme.Muted;
            var track = RusticHudTheme.Rect(band, "BarraXp", Top, new Vector2(18, -36), new Vector2(532, 8));
            var trackBack = RusticHudTheme.Panel(track, new Color(.06f, .1f, .12f, 1), 4); trackBack.border = 0;
            xpFill = RusticHudTheme.Rect(track, "Preenchimento", new Vector2(0, .5f), Vector2.zero, new Vector2(0, 8)); xpFill.pivot = new Vector2(0, .5f);
            var fill = xpFill.gameObject.AddComponent<RoundedHudGraphic>(); fill.radius = 4; fill.border = 0; fill.color = new Color(.25f, .75f, 1f); fill.raycastTarget = false;
            // Only the 5 main numbers here; the rest lives on the Status page (Fabricio, 30/11).
            string[] chipNames = { "Vida", "Dano", "Ataque", "Armadura", "Defesa" };
            HudSymbol[] chipIcons = { HudSymbol.Heart, HudSymbol.Sword, HudSymbol.Fury, HudSymbol.Armor, HudSymbol.Shield };
            for (int i = 0; i < chipNames.Length; i++)
            {
                var chip = RusticHudTheme.Rect(band, "Status" + i, Top, new Vector2(14 + i * 109, -50), new Vector2(104, 44));
                var back = RusticHudTheme.Panel(chip, new Color(.04f, .08f, .095f, 1), 10); back.borderColor = new Color(.86f, .66f, .32f, .3f); back.border = 1;
                RusticHudTheme.Icon(chip, chipIcons[i], new Vector2(0, .5f), new Vector2(6, 0), 20);
                Label(chip, chipNames[i], 30, 4, 70, 16, 11, TextAnchor.MiddleLeft).color = RusticHudTheme.Muted;
                chipValues[i] = Label(chip, "", 30, 20, 70, 22, 15, TextAnchor.MiddleLeft);
                chipValues[i].fontStyle = FontStyle.Bold;
            }

            // Right: inventory.
            var bag = Box(equipPage, "Inventario", 590, 80, 590, 640, 22);
            RusticHudTheme.Icon(bag, HudSymbol.Bag, Top, new Vector2(20, -14), 36);
            Label(bag, "INVENTÁRIO", 64, 10, 220, 30, 24, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            Label(bag, "Itens que o personagem carrega", 66, 38, 260, 18, 13, TextAnchor.MiddleLeft).color = RusticHudTheme.Muted;
            countText = Label(bag, "", 300, 12, 110, 30, 18, TextAnchor.MiddleRight); countText.color = RusticHudTheme.Parchment;
            RusticHudTheme.Icon(bag, HudSymbol.Coin, Top, new Vector2(430, -17), 24);
            goldText = Label(bag, "", 458, 12, 112, 30, 17, TextAnchor.MiddleLeft); goldText.color = RusticHudTheme.Gold;
            for (int i = 0; i < FilterNames.Length; i++)
            {
                int pick = i;
                filterTabs[i] = RusticHudTheme.Button(bag, "Filtro" + i, Top, new Vector2(20 + i * 139, -66), new Vector2(133, 34), FilterNames[i], () => { filter = pick; page = 0; Refresh(); });
                filterTabs[i].GetComponentInChildren<Text>().fontSize = 12;
            }
            // The grid grows with the bag capacity; extra rows scroll.
            int rows = Mathf.Max(Rows, Mathf.CeilToInt(inventory.Catalog.inventoryCapacity / (float)Columns));
            var viewport = RusticHudTheme.Rect(bag, "Visor", Top, new Vector2((590 - Columns * Cell) * .5f + (Cell - CellArt) * .5f, -112), new Vector2(Columns * Cell, Rows * Cell));
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            viewport.gameObject.AddComponent<RectMask2D>();
            var grid = RusticHudTheme.Rect(viewport, "Grade", Top, Vector2.zero, new Vector2(Columns * Cell, rows * Cell));
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport; scroll.content = grid; scroll.horizontal = false; scroll.vertical = rows > Rows;
            scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 30;
            // A thin bar at the side shows there is more bag below (and can be dragged).
            if (rows > Rows)
            {
                var barRect = RusticHudTheme.Rect(bag, "Rolagem", Top, new Vector2(viewport.anchoredPosition.x + Columns * Cell + 2, -112), new Vector2(8, Rows * Cell - 8));
                barRect.gameObject.AddComponent<Image>().color = new Color(.05f, .1f, .12f, .9f);
                var handle = RusticHudTheme.Rect(barRect, "Alca", Top, Vector2.zero, new Vector2(8, 40));
                handle.anchorMin = Vector2.zero; handle.anchorMax = Vector2.one; handle.offsetMin = handle.offsetMax = Vector2.zero;
                var handleImage = handle.gameObject.AddComponent<Image>(); handleImage.color = new Color(.86f, .66f, .32f, .8f);
                var bar = barRect.gameObject.AddComponent<Scrollbar>();
                bar.handleRect = handle; bar.targetGraphic = handleImage; bar.direction = Scrollbar.Direction.BottomToTop;
                scroll.verticalScrollbar = bar; scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            }
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < Columns; column++)
                {
                    var slot = Slot(grid, "Item" + bagSlots.Count, column * Cell, -row * Cell, CellArt, null);
                    slot.fromBag = true;
                    slot.clicked = BagClicked;
                    slot.dropped = (source, target) => { if (!source.fromBag) Unequip((string)source.content); };
                    bagSlots.Add(slot);
                }

            actionButton = ActionButton(bag, "Equipar", 20, 186, HudSymbol.Sword, Act, out actionLabel);
            var sortButton = ActionButton(bag, "Ordenar", 214, 182, HudSymbol.Scroll, () => { sort = (sort + 1) % SortNames.Length; Refresh(); }, out sortLabel);
            discardButton = ActionButton(bag, "Descartar", 404, 166, HudSymbol.Coin, Discard, out discardLabel);
            sortButton.name = "Ordenar";
        }

        void BuildStatusPage()
        {
            statusPage = Area(window, "Status");
            var box = Box(statusPage, "Quadro", 0, 80, 1180, 640, 22);
            Label(box, "VISÃO GERAL DO PERSONAGEM", 26, 14, 600, 32, 22, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            Label(box, "Valores atuais com equipamento, talentos e nível.", 28, 44, 600, 20, 14, TextAnchor.MiddleLeft).color = RusticHudTheme.Muted;
            // With the attribute system (30/11/2026): each line says in one short line where it comes from.
            HudSymbol[] icons = { HudSymbol.Heart, HudSymbol.Sword, HudSymbol.Fury, HudSymbol.Shield, HudSymbol.Armor, HudSymbol.Dodge, HudSymbol.SpellBurst, HudSymbol.Target, HudSymbol.SpellBolt, HudSymbol.Hourglass, HudSymbol.Compass, HudSymbol.Hero };
            string[] names = { "Vida máxima", "Dano por golpe", "Ataque", "Defesa", "Armadura", "Agilidade", "Sorte", "Chance de crítico", "Dano crítico", "Ataques por segundo", "Velocidade", "Recarga de habilidades" };
            string[] notes = new string[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int column = i % 2, row = i / 2;
                var line = RusticHudTheme.Rect(box, "Linha" + i, Top, new Vector2(24 + column * 570, -80 - row * 88), new Vector2(560, 78));
                var back = RusticHudTheme.Panel(line, new Color(.04f, .08f, .095f, 1), 14); back.borderColor = new Color(.86f, .66f, .32f, .3f); back.border = 1;
                RusticHudTheme.Icon(line, icons[i], new Vector2(0, .5f), new Vector2(16, 0), 38);
                Label(line, names[i], 70, 10, 300, 28, 19, TextAnchor.MiddleLeft);
                var note = Label(line, notes[i] ?? "", 70, 40, 320, 24, 13, TextAnchor.MiddleLeft); note.color = RusticHudTheme.Muted;
                statNotes.Add(note);
                var value = Label(line, "", 380, 0, 164, 78, 24, TextAnchor.MiddleRight);
                value.color = Cyan; value.fontStyle = FontStyle.Bold;
                statValues.Add(value);
            }
        }

        void BuildResourcePage()
        {
            resourcePage = Area(window, "Recursos");
            var box = Box(resourcePage, "Quadro", 0, 80, 1180, 640, 22);
            Label(box, "RECURSOS E MOEDAS", 26, 14, 600, 32, 22, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            Label(box, "Moedas e materiais guardados pelo personagem.", 28, 44, 600, 20, 14, TextAnchor.MiddleLeft).color = RusticHudTheme.Muted;

            var gold = RusticHudTheme.Rect(box, "Ouro", Top, new Vector2(24, -84), new Vector2(360, 110));
            var goldBack = RusticHudTheme.Panel(gold, new Color(.13f, .095f, .04f, 1), 16); goldBack.borderColor = GoldBorder; goldBack.border = 2;
            RusticHudTheme.Icon(gold, HudSymbol.Coin, new Vector2(0, .5f), new Vector2(22, 0), 52);
            resourceGold = Label(gold, "", 92, 18, 250, 44, 34, TextAnchor.MiddleLeft); resourceGold.color = RusticHudTheme.Gold;
            Label(gold, "Ouro", 94, 62, 250, 24, 16, TextAnchor.MiddleLeft).color = RusticHudTheme.Muted;

            var deliveries = RusticHudTheme.Rect(box, "Entregas", Top, new Vector2(400, -84), new Vector2(360, 110));
            var deliveryBack = RusticHudTheme.Panel(deliveries, new Color(.04f, .08f, .095f, 1), 16); deliveryBack.borderColor = new Color(.86f, .66f, .32f, .4f);
            RusticHudTheme.Icon(deliveries, HudSymbol.Bag, new Vector2(0, .5f), new Vector2(22, 0), 52);
            deliveryCount = Label(deliveries, "", 92, 18, 250, 44, 30, TextAnchor.MiddleLeft);
            Label(deliveries, "Itens em ENTREGAS (mochila cheia)", 94, 62, 260, 24, 14, TextAnchor.MiddleLeft).color = RusticHudTheme.Muted;
            claimButton = RusticHudTheme.Button(box, "PegarEntregas", Top, new Vector2(776, -116), new Vector2(240, 46), "PEGAR ENTREGAS",
                () => inventory.Request(CoopInventoryAction.ClaimAllDeliveries, null, EquipmentSlot.MainHand, false, 0));

            Label(box, "MATERIAIS DA FORJA", 26, 216, 600, 30, 18, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            for (int i = 0; i < ForgeRules.StoneLevels; i++)
            {
                var slot = ForgeSlot.Create(box, "Pedra" + (i + 1), new Vector2(24 + i * 150, -256), 110, "Pedra Nv" + (i + 1));
                var texture = Resources.Load<Texture2D>("Forge/pedra_nv" + (i + 1));
                slot.Show("pedra", texture, ForgeSlot.FullUv, StoneColor(i + 1));
                stoneCounts[i] = slot.count; slot.count.fontSize = 20;
            }
            var luck = ForgeSlot.Create(box, "Amuleto", new Vector2(24 + 5 * 150, -256), 110, "Amuleto da Sorte");
            luck.Show("sorte", Resources.Load<Texture2D>("Forge/amuleto_sorte"), ForgeSlot.FullUv, GoldBorder);
            luckCount = luck.count; luck.count.fontSize = 20;
            var seal = ForgeSlot.Create(box, "Selo", new Vector2(24 + 6 * 150, -256), 110, "Selo de Proteção");
            seal.Show("selo", Resources.Load<Texture2D>("Forge/selo_protecao"), ForgeSlot.FullUv, GoldBorder);
            sealCount = seal.count; seal.count.fontSize = 20;
            Label(box, "Pedras, amuletos e selos são usados na Forja do mestre artesão de cada cidade.", 26, 420, 1100, 24, 15, TextAnchor.MiddleLeft).color = RusticHudTheme.Muted;
            // Things gathered and hunted in the world (Recursos.cs).
            Label(box, "COLETA E CAÇA", 26, 460, 600, 30, 18, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            for (int i = 0; i < Recursos.Todos.Length; i++)
            {
                var cell = RusticHudTheme.Rect(box, "Recurso" + i, Top, new Vector2(24 + i * 226, -500), new Vector2(214, 74));
                var back = RusticHudTheme.Panel(cell, new Color(.04f, .08f, .095f, 1), 14); back.borderColor = Recursos.Cor(Recursos.Todos[i]); back.border = 2;
                Label(cell, Recursos.Nome(Recursos.Todos[i]), 14, 8, 190, 26, 16, TextAnchor.MiddleLeft).color = Recursos.Cor(Recursos.Todos[i]);
                worldCounts[i] = Label(cell, "0", 14, 36, 190, 32, 24, TextAnchor.MiddleLeft);
            }
        }
        readonly Text[] worldCounts = new Text[Recursos.Todos.Length];


        // ---------- Talentos ----------

        static readonly HudSymbol[] TalentIcons = { HudSymbol.Heart, HudSymbol.Sword, HudSymbol.Shield, HudSymbol.Dodge, HudSymbol.Target, HudSymbol.Hourglass };
        static readonly Color[] TalentColors =
        {
            new Color(.95f, .35f, .38f), new Color(1f, .62f, .25f), new Color(.35f, .65f, 1f),
            new Color(.35f, .9f, .55f), new Color(.75f, .45f, 1f), new Color(1f, .85f, .35f)
        };

        void BuildTalentPage()
        {
            talentPage = Area(window, "Talentos");
            var box = Box(talentPage, "Quadro", 0, 80, 1180, 640, 22);
            Label(box, "TALENTOS", 26, 14, 400, 32, 22, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            Label(box, "Ganhe 1 ponto a cada nível e fortaleça o seu personagem.", 28, 44, 600, 20, 14, TextAnchor.MiddleLeft).color = RusticHudTheme.Muted;
            var pointsBox = RusticHudTheme.Rect(box, "Pontos", Top, new Vector2(760, -16), new Vector2(390, 52));
            var pointsBack = RusticHudTheme.Panel(pointsBox, new Color(.03f, .11f, .12f, 1), 14); pointsBack.borderColor = new Color(.4f, .9f, .95f, .6f); pointsBack.border = 2;
            talentPoints = Label(pointsBox, "", 0, 0, 390, 52, 22, TextAnchor.MiddleCenter);
            talentPoints.color = Cyan; talentPoints.fontStyle = FontStyle.Bold;

            var rules = inventory.Catalog.talents;
            for (int i = 0; i < 6 && i < rules.Length; i++)
            {
                int index = i, column = i % 3, row = i / 3;
                var card = RusticHudTheme.Rect(box, "Talento" + i, Top, new Vector2(24 + column * 380, -88 - row * 214), new Vector2(368, 200));
                var back = RusticHudTheme.Panel(card, new Color(.035f, .075f, .09f, 1), 16);
                back.gradient = true; back.topColor = new Color(.06f, .12f, .14f, 1);
                back.borderColor = Color.Lerp(TalentColors[i], GoldBorder, .5f); back.border = 2;
                var tile = RusticHudTheme.Rect(card, "Icone", Top, new Vector2(16, -16), new Vector2(78, 78));
                var tileBack = tile.gameObject.AddComponent<RoundedHudGraphic>();
                tileBack.radius = 16; tileBack.border = 2.5f; tileBack.color = new Color(TalentColors[i].r * .2f, TalentColors[i].g * .2f, TalentColors[i].b * .2f, 1);
                tileBack.borderColor = TalentColors[i]; tileBack.raycastTarget = false;
                var icon = RusticHudTheme.Icon(tile, TalentIcons[i], Vector2.one * .5f, Vector2.zero, 46); icon.color = TalentColors[i];
                Label(card, rules[i].displayName, 108, 14, 180, 30, 22, TextAnchor.MiddleLeft).color = RusticHudTheme.Parchment;
                talentRanks[i] = Label(card, "", 270, 14, 82, 30, 18, TextAnchor.MiddleRight);
                Label(card, "+" + TalentValue(rules[i], 1) + " " + StatName(rules[i].stat) + " por ponto", 108, 46, 250, 22, 14, TextAnchor.MiddleLeft).color = RusticHudTheme.Muted;
                talentPips[i] = new RoundedHudGraphic[Mathf.Max(1, rules[i].maximumRank)];
                for (int p = 0; p < talentPips[i].Length; p++)
                {
                    var pip = RusticHudTheme.Rect(card, "Ponto" + p, Top, new Vector2(108 + p * 48, -78), new Vector2(42, 12));
                    var g = pip.gameObject.AddComponent<RoundedHudGraphic>(); g.radius = 6; g.border = 1; g.raycastTarget = false;
                    talentPips[i][p] = g;
                }
                talentTotals[i] = Label(card, "", 16, 104, 336, 26, 16, TextAnchor.MiddleLeft);
                talentButtons[i] = RusticHudTheme.Button(card, "Melhorar", Top, new Vector2(16, -142), new Vector2(336, 44), "MELHORAR",
                    () => { pendingReset = false; inventory.Request(CoopInventoryAction.SpendTalent, null, EquipmentSlot.MainHand, false, (int)inventory.Catalog.talents[index].id); });
                talentButtons[i].GetComponent<RoundedHudGraphic>().borderColor = TalentColors[i];
            }

            resetButton = RusticHudTheme.Button(box, "Redistribuir", Top, new Vector2(24, -530), new Vector2(360, 46), "", ResetTalents);
            resetLabel = resetButton.GetComponentInChildren<Text>();
            resetButton.GetComponent<RoundedHudGraphic>().borderColor = GoldBorder;
            talentFeedback = Label(box, "", 404, 522, 750, 62, 15, TextAnchor.MiddleLeft);
            talentFeedback.color = RusticHudTheme.Muted;
        }

        static string StatName(ItemStat stat) =>
            stat == ItemStat.Health ? "Vida" : stat == ItemStat.Damage ? "Dano" : stat == ItemStat.Defense ? "Defesa"
            : stat == ItemStat.AttackSpeed ? "Vel. de ataque" : stat == ItemStat.CriticalChance ? "Crítico"
            : stat == ItemStat.CooldownReduction ? "Recarga" : stat == ItemStat.MoveSpeed ? "Movimento" : "Bônus";

        static string TalentValue(TalentRule rule, int ranks)
        {
            float value = rule.perRank * ranks;
            bool flat = rule.stat == ItemStat.Health || rule.stat == ItemStat.Defense;
            return flat ? Mathf.RoundToInt(value).ToString() : (value * 100).ToString("0.#") + "%";
        }

        void RefreshTalents(PlayerProfile profile, ProgressionCatalog catalog)
        {
            int free = HeroTalents.Available(profile, HeroId, catalog);
            talentPoints.text = free == 1 ? "1 PONTO LIVRE" : free + " PONTOS LIVRES";
            var rules = catalog.talents;
            for (int i = 0; i < 6 && i < rules.Length; i++)
            {
                int rank = HeroTalents.Rank(profile, HeroId, rules[i].id), max = rules[i].maximumRank;
                talentRanks[i].text = rank + " / " + max;
                talentRanks[i].color = rank >= max ? RusticHudTheme.Gold : RusticHudTheme.Parchment;
                for (int p = 0; p < talentPips[i].Length; p++)
                {
                    bool on = p < rank;
                    talentPips[i][p].color = on ? TalentColors[i] : new Color(.06f, .1f, .12f, 1);
                    talentPips[i][p].borderColor = on ? Color.white * .9f : new Color(.4f, .45f, .45f, .5f);
                    talentPips[i][p].SetVerticesDirty();
                }
                talentTotals[i].text = "Atual: <color=#7EE8F0>+" + TalentValue(rules[i], rank) + " " + StatName(rules[i].stat) + "</color>";
                talentTotals[i].supportRichText = true;
                bool can = free > 0 && rank < max;
                talentButtons[i].interactable = can;
                talentButtons[i].GetComponentInChildren<Text>().text = rank >= max ? "NÍVEL MÁXIMO" : free > 0 ? "MELHORAR  +" + TalentValue(rules[i], 1) : "SEM PONTOS LIVRES";
            }
            int cost = HeroTalents.ResetCost(profile, HeroId, catalog);
            bool spent = HeroTalents.Spent(profile, HeroId) > 0;
            resetButton.interactable = spent;
            resetLabel.text = !spent ? "REDISTRIBUIR PONTOS" : pendingReset ? "CONFIRMAR · " + cost + " OURO" : "REDISTRIBUIR · " + cost + " OURO";
            talentFeedback.text = "1 ponto por nível depois do primeiro. Redistribuir devolve todos os pontos e custa ouro.";
        }

        void ResetTalents()
        {
            if (!pendingReset) { pendingReset = true; Refresh(); return; }
            pendingReset = false;
            inventory.Request(CoopInventoryAction.ResetTalents, null, EquipmentSlot.MainHand, true, 0);
            Refresh();
        }

        // ---------- Runas ----------

        void BuildRunePage()
        {
            // Runes are rare items: set one in a socket and it works at once (Fabricio, 30/11/2026). 4 sockets.
            runePage = Area(window, "Runas");
            var box = Box(runePage, "Runas", 0, 80, 1180, 640, 22);
            Label(box, "RUNAS", 26, 14, 400, 32, 22, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            Label(box, "Toque numa runa da coleção para encaixar; toque no encaixe para tirar. Passe por cima para ver o efeito.", 28, 44, 1100, 20, 14, TextAnchor.MiddleLeft).color = RusticHudTheme.Muted;

            Label(box, "ENCAIXES ATIVOS", 26, 86, 400, 26, 17, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            for (int i = 0; i < ProfileService.EncaixesDeRuna; i++)
            {
                var socket = RuneSlot(box, "Encaixe" + (i + 1), 26 + i * 150, -124, 120, "Encaixe " + (i + 1));
                socket.dropped = (source, target) => { if (source.content is string id && source.fromBag) RuneItem(id); };
                itemRuneSockets.Add(socket);
            }

            Label(box, "COLEÇÃO", 26, 300, 400, 26, 17, TextAnchor.MiddleLeft).color = RusticHudTheme.Gold;
            // The rune items in the bag (10 per row, 2 rows).
            for (int i = 0; i < 20; i++)
            {
                var slot = RuneSlot(box, "Colecao" + (i + 1), 26 + (i % 10) * 112, -338 - (i / 10) * 112, 100, null);
                slot.fromBag = true;
                itemRuneStore.Add(slot);
            }
            runeFeedback = Label(box, "", 26, 584, 1128, 40, 16, TextAnchor.MiddleCenter);
            runeFeedback.color = RusticHudTheme.Muted;
        }

        ForgeSlot RuneSlot(RectTransform parent, string name, float x, float y, float size, string caption)
        {
            var slot = ForgeSlot.Create(parent, name, new Vector2(x, y), size, caption);
            slot.dragLayer = full;
            slot.clicked = s => { if (s.content is string id) RuneTapped(id); };
            // PC: the details open with the mouse over the rune. Phone: there is no mouse, so the first tap shows the
            // details and a second tap on the same rune sets it (or takes it out).
            if (!UnityEngine.Device.Application.isMobilePlatform)
            {
                slot.hovered = ShowDetails;
                slot.unhovered = _ => tooltip.gameObject.SetActive(false);
            }
            return slot;
        }

        string runeShown;
        void RuneTapped(string id)
        {
            if (UnityEngine.Device.Application.isMobilePlatform && runeShown != id)
            {
                var item = Profile.Item(id);
                if (item != null) { runeShown = id; ShowItem(item, true); runeFeedback.text = "Toque de novo para " + (Profile.runas != null && Profile.runas.Contains(id) ? "tirar." : "encaixar."); }
                return;
            }
            runeShown = null;
            tooltip.gameObject.SetActive(false);
            RuneItem(id);
        }

        readonly List<ForgeSlot> itemRuneSockets = new List<ForgeSlot>(), itemRuneStore = new List<ForgeSlot>();
        // A rune item: into a free socket, or back to the collection if it is already set.
        void RuneItem(string id)
        {
            if (!inventory.CanManage) { inventory.SetNotice(inventory.BlockReason); return; }
            inventory.Service.EquiparRuna(id);
            runeFeedback.text = inventory.Service.Message;
            Refresh();
        }
        void RefreshItemRunes(PlayerProfile profile, ProgressionCatalog catalog)
        {
            var set = profile.runas ?? new List<string>();
            for (int i = 0; i < itemRuneSockets.Count; i++)
            {
                var item = i < set.Count ? profile.Item(set[i]) : null;
                if (item == null) { itemRuneSockets[i].SetEmpty(EmptyBorder); continue; }
                var texture = ItemTexture(item, out Rect uv);
                itemRuneSockets[i].Show(item.instanceId, texture, uv, RarityColor(item));
            }
            int n = 0;
            foreach (var item in profile.inventory)
            {
                var d = catalog.Find(item.definitionId);
                if (d == null || !d.rune || set.Contains(item.instanceId) || n >= itemRuneStore.Count) continue;
                var texture = ItemTexture(item, out Rect uv);
                itemRuneStore[n++].Show(item.instanceId, texture, uv, RarityColor(item));
            }
            for (; n < itemRuneStore.Count; n++) itemRuneStore[n].SetEmpty(EmptyBorder);
        }

        // ---------- Small builders ----------

        static readonly Vector2 Top = new Vector2(0, 1);

        static RectTransform Box(RectTransform parent, string name, float x, float y, float width, float height, float radius)
        {
            var rect = RusticHudTheme.Rect(parent, name, Top, new Vector2(x, -y), new Vector2(width, height));
            var graphic = RusticHudTheme.Panel(rect, new Color(.025f, .06f, .075f, .98f), radius);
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

        static Text Label(RectTransform parent, string value, float x, float y, float width, float height, int font, TextAnchor align) =>
            RusticHudTheme.Label(parent, "Texto", Top, new Vector2(x, -y), new Vector2(width, height), value, font, align);

        ForgeSlot Slot(Transform parent, string name, float x, float y, float size, string label)
        {
            var slot = ForgeSlot.Create(parent, name, new Vector2(x, y), size, label);
            slot.dragLayer = full;
            slot.hovered = ShowDetails;
            // PC: the details close when the mouse leaves the item. Phone: a tap keeps the selected item's details open.
            slot.unhovered = _ => { if (selected == null || !UnityEngine.Device.Application.isMobilePlatform) tooltip.gameObject.SetActive(false); else ShowSelectedDetails(); };
            return slot;
        }

        static Button ActionButton(RectTransform parent, string name, float x, float width, HudSymbol symbol, UnityEngine.Events.UnityAction action, out Text label)
        {
            var button = RusticHudTheme.Button(parent, name, Top, new Vector2(x, -584), new Vector2(width, 44), "", action);
            label = button.GetComponentInChildren<Text>();
            label.fontSize = 15; label.rectTransform.anchoredPosition = new Vector2(14, 0);
            RusticHudTheme.Icon(button.transform, symbol, new Vector2(0, .5f), new Vector2(14, 0), 22);
            button.GetComponent<RoundedHudGraphic>().borderColor = GoldBorder;
            return button;
        }

        // A small padlock drawn with rounded shapes (no texture needed).
        static void DrawLock(RectTransform slot)
        {
            var shackle = RusticHudTheme.Rect(slot, "Cadeado_Arco", Vector2.one * .5f, new Vector2(0, 9), new Vector2(26, 30));
            var arc = shackle.gameObject.AddComponent<RoundedHudGraphic>();
            arc.radius = 13; arc.border = 4; arc.color = new Color(0, 0, 0, 0); arc.borderColor = new Color(.62f, .56f, .45f, .8f); arc.raycastTarget = false;
            var body = RusticHudTheme.Rect(slot, "Cadeado_Corpo", Vector2.one * .5f, new Vector2(0, -8), new Vector2(36, 28));
            var box = body.gameObject.AddComponent<RoundedHudGraphic>();
            box.radius = 6; box.border = 0; box.color = new Color(.62f, .56f, .45f, .9f); box.raycastTarget = false;
            var hole = RusticHudTheme.Rect(body, "Fechadura", Vector2.one * .5f, new Vector2(0, 1), new Vector2(7, 11));
            var key = hole.gameObject.AddComponent<RoundedHudGraphic>();
            key.radius = 3.5f; key.border = 0; key.color = new Color(.1f, .1f, .1f, .9f); key.raycastTarget = false;
        }

        static Color StoneColor(int level) =>
            level == 1 ? new Color(.35f, .9f, .45f) : level == 2 ? new Color(.35f, .85f, 1f) : level == 3 ? new Color(1f, .45f, .7f)
            : level == 4 ? new Color(.7f, .45f, 1f) : new Color(1f, .8f, .35f);

        // ---------- Open / close ----------

        public void Open()
        {
            if (inventory == null || inventory.Service == null) return;
            transform.SetAsLastSibling();
            if (!gameObject.activeSelf) SonsDoJogo.Tocar("UI_Mochila", .45f);
            gameObject.SetActive(true);
            window.localScale = Vector3.one * UiWindowScale.For(full, WindowSize, 1.1f);
            blockInput?.Invoke(true);
            selected = pendingDiscard = null;
            lastNotice = inventory.Notice;
            noticeText.text = "";
            paperDoll.SetVisible(true);
            SetPage(0);
        }

        public void OpenPage(int value)
        {
            if (!IsOpen) Open();
            SetPage(Mathf.Clamp(value, 0, 5));
        }

        public void Close()
        {
            if (!IsOpen) return;
            tooltip.gameObject.SetActive(false);
            paperDoll.SetVisible(false);
            gameObject.SetActive(false);
            blockInput?.Invoke(false);
        }

        void SetPage(int value)
        {
            page = value;
            pendingReset = false;
            equipPage.gameObject.SetActive(page == 0);
            statusPage.gameObject.SetActive(page == 1);
            talentPage.gameObject.SetActive(page == 2);
            runePage.gameObject.SetActive(page == 3);
            resourcePage.gameObject.SetActive(page == 4);
            skillPage.gameObject.SetActive(page == 5);
            if (page == 5) Habilidades.Atual?.MontarNa(skillPage);
            tooltip.gameObject.SetActive(false);
            for (int i = 0; i < pageTabs.Length; i++) Highlight(pageTabs[i], i == page);
            Refresh();
        }

        void Update()
        {
            if (inventory == null || inventory.Service == null) return;
            if (inventory.Revision != lastRevision) Refresh();
            if (inventory.Notice != lastNotice)
            {
                lastNotice = inventory.Notice;
                noticeText.text = lastNotice;
            }
        }

        // ---------- Refresh ----------

        PlayerProfile Profile => inventory.Service.Profile;
        string HeroId => inventory.World.Hero.Current.heroId;

        void Refresh()
        {
            if (inventory == null || inventory.Service == null) return;
            lastRevision = inventory.Revision;
            var profile = Profile;
            var catalog = inventory.Catalog;
            var hero = inventory.World.Hero.Current;
            var stats = hero != null ? ProgressionStats.Calculate(hero, profile, catalog) : default;

            if (page == 0) RefreshEquipment(profile, catalog, hero, stats);
            else if (page == 1) RefreshStatus(profile, catalog, stats);
            else if (page == 2) RefreshTalents(profile, catalog);
            else if (page == 3) RefreshItemRunes(profile, catalog);
            else if (page == 4) RefreshResources(profile);
        }

        void RefreshEquipment(PlayerProfile profile, ProgressionCatalog catalog, HeroDefinition hero, StatSnapshot stats)
        {
            string name = CampaignHome.CharacterName;
            nameText.text = string.IsNullOrEmpty(name) ? (hero != null ? hero.displayName : "Herói") : name;
            int level = ProgressionStats.Level(profile.experience, catalog.maximumLevel);
            levelText.text = level.ToString();
            powerText.text = "<color=#F9C775>PC</color>  " + ProgressionStats.Poder(stats).ToString("N0");
            int inLevel = ProgressionStats.ExperienceInLevel(profile.experience, catalog.maximumLevel);
            int needed = ProgressionStats.RequiredExperience(level);
            bool max = level >= catalog.maximumLevel;
            xpText.text = max ? "Nível máximo" : "XP " + inLevel + " / " + needed;
            xpFill.sizeDelta = new Vector2(532 * (max ? 1 : Mathf.Clamp01((float)inLevel / needed)), 8);

            chipValues[0].text = stats.maximumHealth.ToString("N0");
            chipValues[1].text = stats.damage.ToString("N0");
            chipValues[2].text = stats.ataque.ToString("N0");
            chipValues[3].text = stats.armadura.ToString("N0");
            chipValues[4].text = stats.defesa.ToString("N0");

            var set = profile.Loadout(HeroId);
            for (int i = 0; i < Spaces.Length; i++)
            {
                var slot = equipSlots[i];
                var hint = slot.Rect.Find("Dica");
                if (Spaces[i].slot == null) { slot.SetEmpty(LockedBorder); continue; }
                int at = (int)Spaces[i].slot.Value;
                var item = set != null && at < set.items.Length ? profile.Item(set.items[at]) : null;
                if (item == null) { slot.SetEmpty(EmptyBorder); if (hint != null) hint.gameObject.SetActive(true); continue; }
                if (hint != null) hint.gameObject.SetActive(false);
                var texture = ItemTexture(item, out Rect uv);
                slot.Show(item.instanceId, texture, uv, item.instanceId == selected ? Color.white : RarityColor(item), "", item.forgeLevel > 0 ? "+" + item.forgeLevel : "");
            }

            shown.Clear();
            foreach (var item in profile.inventory)
            {
                if (InventoryRules.Equipped(profile, item.instanceId)) continue;
                var definition = catalog.Find(item.definitionId);
                if (definition == null) continue;
                if (!Matches(definition)) continue;
                shown.Add(item);
            }
            shown.Sort(Compare);
            for (int i = 0; i < bagSlots.Count; i++)
            {
                var slot = bagSlots[i];
                if (i >= shown.Count) { slot.frame.border = 2f; slot.SetEmpty(EmptyBorder); continue; }
                var item = shown[i];
                bool usable = ProgressionStats.CanEquip(profile, catalog, HeroId, item, catalog.Find(item.definitionId).slot, out _);
                var texture = ItemTexture(item, out Rect uv);
                slot.Show(item.instanceId, texture, uv, item.instanceId == selected ? Color.white : RarityColor(item), "", item.forgeLevel > 0 ? "+" + item.forgeLevel : "", !usable);
                slot.frame.border = item.instanceId == selected ? 3.5f : 2f;
                slot.frame.SetVerticesDirty();
            }
            countText.text = InventoryRules.BagCount(profile) + " / " + catalog.inventoryCapacity;
            goldText.text = profile.coins.ToString("N0");
            for (int i = 0; i < filterTabs.Length; i++) Highlight(filterTabs[i], i == filter);
            sortLabel.text = "ORDEM: " + SortNames[sort];

            var chosen = selected != null ? profile.Item(selected) : null;
            if (chosen == null) selected = null;
            bool equipped = chosen != null && InventoryRules.Equipped(profile, chosen.instanceId);
            actionLabel.text = equipped ? "DESEQUIPAR" : "EQUIPAR";
            actionButton.interactable = chosen != null;
            discardButton.interactable = chosen != null && !equipped;
            discardLabel.text = chosen != null && pendingDiscard == chosen.instanceId
                ? "CONFIRMAR +" + InventoryRules.SellValue(catalog, chosen)
                : "RECICLAR";
            paperDoll.Refresh(inventory.World.Hero.GetComponent<HeroPresentation>(), profile, HeroId);
        }

        void RefreshStatus(PlayerProfile profile, ProgressionCatalog catalog, StatSnapshot stats)
        {
            int Pct(float v) => Mathf.RoundToInt(v * 100);
            string[] values =
            {
                stats.maximumHealth.ToString("N0"),
                stats.damage.ToString("N0"),
                stats.ataque.ToString("N0"),
                stats.defesa.ToString("N0"),
                stats.armadura.ToString("N0"),
                stats.agilidade.ToString("N0"),
                stats.sorte.ToString("N0"),
                Pct(stats.criticalChance) + "%",
                stats.criticalDamage.ToString("N0"),
                stats.attacksPerSecond.ToString("0.00"),
                stats.speed.ToString("0.0") + " m/s",
                "-" + Pct(1 - stats.cooldownMultiplier) + "%",
            };
            string[] notes =
            {
                "Vem do nível e das calças.",
                "Arma e Forja, aumentado pelo Ataque.",
                "Aumenta o dano em " + Pct(Atributos.Copo(Atributos.TetoDano, stats.ataque, stats.level)) + "%.",
                "Aumenta a armadura em " + Pct(Atributos.Copo(Atributos.TetoArmadura, stats.defesa, stats.level)) + "%.",
                "Reduz " + Pct(stats.defense) + "% do dano recebido.",
                "Velocidade +" + Pct(Atributos.Copo(Atributos.TetoVelocidade, stats.agilidade, stats.level)) + "%.",
                "Chance de crítico +" + Pct(Atributos.Copo(Atributos.TetoCritico, stats.sorte, stats.level)) + "%.",
                "5% base, mais a Sorte e o colar.",
                "Golpe crítico (×" + stats.criticalMultiplier.ToString("0.0#") + ").",
                "Vem da arma e das luvas.",
                "Vem da Agilidade e das botas.",
                "Vem dos talentos.",
            };
            for (int i = 0; i < statValues.Count; i++) { statValues[i].text = values[i]; statNotes[i].text = notes[i]; }
        }

        void RefreshResources(PlayerProfile profile)
        {
            resourceGold.text = profile.coins.ToString("N0");
            deliveryCount.text = profile.deliveries.Count.ToString();
            claimButton.interactable = profile.deliveries.Count > 0;
            for (int i = 0; i < stoneCounts.Length; i++) stoneCounts[i].text = inventory.Service.ForgeStoneCount(i + 1).ToString();
            luckCount.text = profile.luckCharms.ToString();
            sealCount.text = profile.protectionSeals.ToString();
            for (int i = 0; i < worldCounts.Length; i++) if (worldCounts[i] != null) worldCounts[i].text = inventory.Service.Recurso(Recursos.Todos[i]).ToString();
        }

        int Compare(ItemInstance a, ItemInstance b)
        {
            var catalog = inventory.Catalog;
            var da = catalog.Find(a.definitionId); var db = catalog.Find(b.definitionId);
            int result = 0;
            if (sort == 0) result = b.rarity.CompareTo(a.rarity);
            else if (sort == 1) result = db.minimumLevel.CompareTo(da.minimumLevel);
            else result = da.slot.CompareTo(db.slot);
            if (result == 0) result = b.forgeLevel.CompareTo(a.forgeLevel);
            if (result == 0) result = string.Compare(da.displayName, db.displayName, StringComparison.Ordinal);
            return result;
        }

        static void Highlight(Button button, bool active)
        {
            var graphic = button.GetComponent<RoundedHudGraphic>();
            graphic.borderColor = active ? GoldBorder : RusticHudTheme.Copper;
            graphic.border = active ? 2.5f : 1.5f;
            graphic.topColor = active ? new Color(.2f, .17f, .08f, 1) : new Color(.084f, .16f, .19f, RusticHudTheme.Surface.a);
            graphic.SetVerticesDirty();
            var text = button.GetComponentInChildren<Text>();
            if (text != null) text.color = active ? RusticHudTheme.Gold : RusticHudTheme.Parchment;
        }

        Texture ItemTexture(ItemInstance item, out Rect uv)
        {
            var definition = inventory.Catalog.Find(item.definitionId);
            uv = ForgeSlot.ItemUv(definition);
            return definition != null && definition.icon != null ? definition.icon.texture : null;
        }

        Color RarityColor(ItemInstance item)
        {
            var rarity = inventory.Catalog.Rarity(item.rarity);
            var color = rarity != null ? rarity.color : GoldBorder;
            color.a = 1;
            return color;
        }

        // ---------- Actions ----------

        void BagClicked(ForgeSlot slot)
        {
            if (!slot.HasContent) { selected = pendingDiscard = null; tooltip.gameObject.SetActive(false); Refresh(); return; }
            string id = (string)slot.content;
            bool doubleClick = id == lastClickId && Time.unscaledTime - lastClickTime < .35f;
            lastClickId = id; lastClickTime = Time.unscaledTime;
            if (doubleClick) { selected = id; Act(); return; }
            Select(id, false);
        }

        // An equipped item: one click shows it, two clicks send it back to the backpack (Fabricio, 27/11).
        void EquippedClicked(string id)
        {
            bool doubleClick = id == lastClickId && Time.unscaledTime - lastClickTime < .35f;
            lastClickId = id; lastClickTime = Time.unscaledTime;
            if (doubleClick) { selected = id; Unequip(id); return; }
            Select(id, true);
        }

        void Select(string id, bool fromEquipment)
        {
            selected = id; pendingDiscard = null;
            Refresh();
            ShowSelectedDetails();
        }

        void Act()
        {
            var item = selected != null ? Profile.Item(selected) : null;
            if (item == null) return;
            if (InventoryRules.Equipped(Profile, item.instanceId)) { Unequip(item.instanceId); return; }
            var definition = inventory.Catalog.Find(item.definitionId);
            if (definition == null) return;
            inventory.Request(CoopInventoryAction.Equip, item.instanceId, Destino(definition), false, 0);
        }
        // Where the EQUIP button puts an item: a ring goes to the free ring slot (the first one if both are taken).
        EquipmentSlot Destino(EquipmentDefinition definition)
        {
            if (definition.slot != EquipmentSlot.Accessory) return definition.slot;
            var set = Profile.Loadout(HeroId);
            bool first = set != null && Profile.Item(set.items[(int)EquipmentSlot.Accessory]) != null;
            bool second = set != null && set.items.Length > (int)EquipmentSlot.Ring2 && Profile.Item(set.items[(int)EquipmentSlot.Ring2]) != null;
            if (!first) return EquipmentSlot.Accessory;
            if (!second) return EquipmentSlot.Ring2;
            // Both rings taken: the new one replaces the weaker (Fabricio, 30/11).
            return Forca(Profile.Item(set.items[(int)EquipmentSlot.Ring2])) < Forca(Profile.Item(set.items[(int)EquipmentSlot.Accessory])) ? EquipmentSlot.Ring2 : EquipmentSlot.Accessory;
        }
        // How strong a worn item is, to pick the weaker ring: its main bonus plus its 4 attributes.
        float Forca(ItemInstance item)
        {
            var d = item != null ? inventory.Catalog.Find(item.definitionId) : null;
            if (d == null) return 0;
            float sum = Atributos.ValorDoBonus(d, item) * 3;
            for (int i = 0; i < Atributos.Quantos; i++) sum += Atributos.DoItem(d, item, (Atributos.Tipo)i);
            return sum;
        }

        void EquipFromBag(string id, int space)
        {
            var item = Profile.Item(id);
            var definition = item != null ? inventory.Catalog.Find(item.definitionId) : null;
            if (definition == null) return;
            if (Spaces[space].slot == null) { SonsDoJogo.Tocar("UI_Erro", .4f); inventory.SetNotice(Spaces[space].label + ": espaço ainda bloqueado. Chega em uma atualização futura."); return; }
            if (!EquipmentSlots.Fits(definition.slot, Spaces[space].slot.Value)) { SonsDoJogo.Tocar("UI_Erro", .4f); inventory.SetNotice("Este item não vai no espaço " + Spaces[space].label + "."); return; }
            selected = id;
            inventory.Request(CoopInventoryAction.Equip, id, Spaces[space].slot.Value, false, 0);
        }

        // How much stronger or weaker the hero gets by wearing this bag item (Combat Power). The arrow never lies: it is
        // the same calculation as the hero's real numbers.
        string PowerChange(ItemInstance item, bool fromBag)
        {
            var hero = inventory.World != null ? inventory.World.Hero.Current : null;
            var definition = inventory.Catalog.Find(item.definitionId);
            if (!fromBag || hero == null || definition == null || definition.rune) return "";
            if (!ProgressionStats.CanEquip(Profile, inventory.Catalog, HeroId, item, Destino(definition), out _)) return "";
            int before = ProgressionStats.Poder(ProgressionStats.Calculate(hero, Profile, inventory.Catalog));
            int after = ProgressionStats.Poder(ProgressionStats.Calculate(hero, Profile, inventory.Catalog, item.instanceId, Destino(definition), true));
            int delta = after - before;
            if (delta == 0) return "\n<b>Poder de combate</b>  sem mudança";
            return "\n<b>Poder de combate</b>  <b><color=" + (delta > 0 ? "#7be07b>▲ +" : "#ff7a6e>▼ −") + Mathf.Abs(delta).ToString("N0") + "</color></b>";
        }

        void Unequip(string id)
        {
            var set = Profile.Loadout(HeroId);
            if (set == null) return;
            for (int i = 0; i < set.items.Length; i++)
                if (set.items[i] == id) { inventory.Request(CoopInventoryAction.Unequip, null, (EquipmentSlot)i, false, 0); return; }
        }

        void Discard()
        {
            if (selected == null) return;
            if (pendingDiscard != selected) { pendingDiscard = selected; Refresh(); return; }
            inventory.Request(CoopInventoryAction.Discard, selected, EquipmentSlot.MainHand, true, 0);
            selected = pendingDiscard = null;
            tooltip.gameObject.SetActive(false);
            Refresh();
        }

        // ---------- Details ----------

        void ShowDetails(ForgeSlot slot)
        {
            var item = slot.content is string id ? Profile.Item(id) : null;
            if (item == null) return;
            ShowItem(item, slot.fromBag);
        }

        void ShowSelectedDetails()
        {
            var item = selected != null ? Profile.Item(selected) : null;
            if (item == null) { tooltip.gameObject.SetActive(false); return; }
            ShowItem(item, !InventoryRules.Equipped(Profile, item.instanceId));
        }

        void ShowItem(ItemInstance item, bool fromBag)
        {
            if (page != 0 && page != 3) return;
            ItemInstance compare = null;
            var definition = inventory.Catalog.Find(item.definitionId);
            if (fromBag && page == 0 && definition != null && !definition.rune)
            {
                var set = Profile.Loadout(HeroId);
                if (set != null) compare = Profile.Item(set.items[(int)definition.slot]);
            }
            tooltipText.text = ItemDescriptions.Describe(inventory.Catalog, item, compare) + PowerChange(item, fromBag);
            // Bag item: details over the character side. Equipped item: details over the bag side.
            tooltip.anchoredPosition = page == 3 ? new Vector2(830, -100) : fromBag ? new Vector2(236, -100) : new Vector2(614, -100);
            tooltip.gameObject.SetActive(true);
            tooltip.SetAsLastSibling();
        }
    }
}
