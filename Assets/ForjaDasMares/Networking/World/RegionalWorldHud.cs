using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
namespace ForjaDasMares.Networking
{
    [DefaultExecutionOrder(260)]public sealed class RegionalWorldHud:MonoBehaviour
    {
        [SerializeField]RegionalWorld world;
        Text life,objective,hint,controlHint,storyNotice,healthCaption,superCaption,energyCaption;RectTransform healthFill,superFill,energyFill;Image energyImage;EquipmentPaperDoll portrait;PlayerProfile previewProfile=new PlayerProfile();TownHub town;Button movementMode;GameObject death;float poll;InputAction interact, weaponModeKey, mountKey;
        Text mountCaption;
        readonly InputAction[] skillKeys = new InputAction[3];
        readonly Button[] skillButtons = new Button[3];
        readonly Text[] skillLabels = new Text[3];
        public void Configure(RegionalWorld value){world=value;}
        static readonly Vector2 Top=new Vector2(0,1);
        Text Label(Transform parent,string name,Vector2 position,Vector2 size,string text,int font=18)=>RusticHudTheme.Label(parent,name,Top,position,size,text,font);
        void Start()
        {
            var canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;gameObject.AddComponent<GraphicRaycaster>();
            var scale=gameObject.AddComponent<CanvasScaler>();scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1280,720);scale.matchWidthOrHeight=.5f;
            var root=RusticHudTheme.Rect(transform,"RegionSafeArea",Vector2.zero,Vector2.zero,Vector2.zero);root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;
            town=world.GetComponent<TownHub>();BuildVitals(root);if(town!=null)BuildShop(root);BuildJournal(root);
            BuildStoryPanels(root);
            world.Hud = this;
            BuildCatacombPanels(root);
            BuildDamageNumbers(root);
            if (!UnityEngine.Device.Application.isMobilePlatform) BuildHoverLabel(root);
            AlvoNoTopo.Criar(world, root);
            movementMode=RusticHudTheme.Button(root,"MovementHelp",Top,new Vector2(22,-118),new Vector2(300,36),"CONTROLES · AJUDA",()=>{controlHint.gameObject.SetActive(!controlHint.gameObject.activeSelf);});
            controlHint=Label(root,"ControlHint",new Vector2(22,-158),new Vector2(430,56),"",14);
            // The controls now live in the settings (gear); the screen stays clean.
            movementMode.gameObject.SetActive(false);controlHint.gameObject.SetActive(false);
            var quest=RusticHudTheme.Rect(root,"Quest",new Vector2(1,1),new Vector2(-20,-82),new Vector2(350,135));RusticHudTheme.Panel(quest,new Color(.025f,.05f,.045f,.92f),16);objective=Label(quest,"Objective",new Vector2(14,-12),new Vector2(322,115),"",16);quest.gameObject.SetActive(false);
            var map=RusticHudTheme.Rect(root,"LocalMap",new Vector2(1,1),new Vector2(-20,world.Journey!=null?-80:-220),new Vector2(175,175));RusticHudTheme.Panel(map,new Color(.025f,.05f,.045f,.9f),16);var mapContent=RusticHudTheme.Rect(map,"Markers",Vector2.zero,new Vector2(8,8),new Vector2(159,159));mapContent.gameObject.AddComponent<RegionalMap>().Configure(world);
            mapPanel=map.gameObject;mapLegend=Label(root,"MapLegend",new Vector2(1060,world.Journey!=null?-258:-403),new Vector2(200,42),"Branco: você · verde: refúgio\nDourado: missão · azul: passagem",11).gameObject;
            // Old square map replaced by the round minimap (photo of the region, discovered places, turns with the camera).
            mapPanel.SetActive(false);mapLegend.SetActive(false);MiniMapa.Criar(root,world,UnityEngine.Device.Application.isMobilePlatform?-16:-96);
            hint=Label(root,"Interact",new Vector2(350,-625),new Vector2(580,35),"",18);hint.alignment=TextAnchor.MiddleCenter;hint.color=RusticHudTheme.Gold;var promptRect=(RectTransform)hint.transform;promptRect.anchorMin=promptRect.anchorMax=promptRect.pivot=new Vector2(.5f,0);promptRect.anchoredPosition=new Vector2(0,174);
            desktopLegend=Label(root,"Controls",new Vector2(22,-674),new Vector2(1200,35),"Mouse: mover e atacar · "+Teclas.Nome("parado")+": atacar parado · "+Teclas.Nome("hab1")+" / "+Teclas.Nome("hab2")+" / "+Teclas.Nome("hab3")+": habilidades · "+Teclas.Nome("esquiva")+": esquiva · roda: zoom · "+Teclas.Nome("interagir")+": interagir",13).gameObject;desktopLegend.SetActive(false);
            Label(root,"Scope",new Vector2(22,-640),new Vector2(320,24),world.Definition.displayName.ToUpperInvariant()+" · PRÉVIA LOCAL",12).gameObject.SetActive(false);
            {
                var dialogue = RusticHudTheme.Rect(root,"StoryNotice",Top,new Vector2(12,-132),new Vector2(315,126));
                storyPanel = dialogue;
                RusticHudTheme.Panel(dialogue,RusticHudTheme.Ink,14);
                var heading = Label(dialogue,"StoryTitle",new Vector2(13,-6),new Vector2(237,29),"ACOMPANHAMENTO",13);
                heading.color = RusticHudTheme.Gold;
                storyNotice = Label(dialogue,"Message",new Vector2(13,-37),new Vector2(289,77),"",15);
                RusticHudTheme.Button(dialogue,"ToggleStory",Vector2.one,new Vector2(-7,-4),new Vector2(42,29),"−",() =>
                {
                    storyCollapsed = !storyCollapsed;
                    PlayerPrefs.SetInt(MissaoFechadaKey, storyCollapsed ? 1 : 0); // 09/12: kept between places (and games)
                    storyNotice.gameObject.SetActive(!storyCollapsed);
                    FitStory(storyNotice.text);
                    dialogue.Find("ToggleStory").GetComponentInChildren<Text>().text = storyCollapsed ? "+" : "−";
                });
                if (PlayerPrefs.GetInt(MissaoFechadaKey, 0) == 1)
                {
                    storyCollapsed = true; storyNotice.gameObject.SetActive(false);
                    dialogue.Find("ToggleStory").GetComponentInChildren<Text>().text = "+";
                }
                movementMode.gameObject.SetActive(false);
                controlHint.gameObject.SetActive(false);
            }
            death=RusticHudTheme.Rect(root,"Death",Vector2.one*.5f,Vector2.zero,new Vector2(450,180)).gameObject;RusticHudTheme.Panel((RectTransform)death.transform,RusticHudTheme.Ink,20);
            Label(death.transform,"Title",new Vector2(25,-20),new Vector2(400,60),"Você caiu. A Raiz-Mãe vai te puxar de volta.",23);RusticHudTheme.Button(death.transform,"Respawn",Top,new Vector2(25,-100),new Vector2(400,50),"REAPARECER",world.Respawn);death.SetActive(false);
            interact=Teclas.Criar("interagir");interact.AddBinding("<Gamepad>/buttonWest");interact.performed+=OnInteract;interact.Enable();
            weaponModeKey = new InputAction("RegionalWeaponMode", InputActionType.Button); // Tab is now "trocar barra" (Teclas)
            // Tab no longer switches to a heavy mode (there is no heavy attack: the Super is the heavy blow, Q).
            for (int i = 0; i < skillKeys.Length; i++)
            {
                int slot = i;
                var action = Teclas.Criar("hab"+(i+1));
                action.performed += _ => CastRegionalSkill(slot);
                skillKeys[i] = action;
                action.Enable();
            }
            world.Hero.GetComponent<ArenaInput>().PointerBlocked=p=>EventSystem.current!=null&&EventSystem.current.IsPointerOverGameObject();
            if(UnityEngine.Device.Application.isMobilePlatform)BuildTouchControls(root);else BuildPcActions(root);
            if (!world.IsCatacombInstance)
            {
                // One small block on top: MONTAR (and VOLTAR outside the cities, added by AreasDoMundo).
                var bloco = RusticHudTheme.Rect(root,"AcoesTopo",Vector2.one,new Vector2(-186,-16),new Vector2(124,54));
                RusticHudTheme.Panel(bloco,RusticHudTheme.Ink,14).borderColor = RusticHudTheme.Gold;
                var mountButton = RusticHudTheme.Button(bloco,"MountToggle",new Vector2(1,.5f),new Vector2(-6,0),new Vector2(112,42),"",world.ToggleMount);
                mountCaption = mountButton.GetComponentInChildren<Text>();
                mountKey = Teclas.Criar("montar");
                mountKey.performed += _ => world.ToggleMount();
                mountKey.Enable();
            }
            gameObject.AddComponent<CampaignPerformanceHud>().BuildRegional(root,world);
            gameObject.AddComponent<RegionalSettingsMenu>().Build(root,world);
            var inventory=world.GetComponent<RegionalInventory>();if(inventory!=null)gameObject.AddComponent<CoopInventoryHud>().Configure(inventory,root);
            if(town!=null&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-runTests")<0)StartCoroutine(PlayWorldIntro(root));
            StartCoroutine(MontarFileira(root));
            PeleDeMadeira.Vestir(root,this); // 08/12/2026: the painted Raizheim pieces on the PC
            gameObject.AddComponent<LayoutDoHud>().Configurar(root,world);
        }
        // Phone only: MONTAR/VOLTAR, mochila, diário and settings in one row at the bottom middle, between the
        // joystick and the abilities (the minimap has the top corner alone). The PC keeps them on top.
        System.Collections.IEnumerator MontarFileira(RectTransform root)
        {
            if (!UnityEngine.Device.Application.isMobilePlatform) yield break;
            yield return null; yield return null; // the mochila button is made in CoopInventoryHud.Start
            if (PeleDeMadeira.Ativa) yield break; // 09/12/2026: the wooden skin puts them next to the minimap
            var fila = RusticHudTheme.Rect(root,"AcoesBaixo",new Vector2(.5f,0),new Vector2(0,14),new Vector2(10,54));
            var row = fila.gameObject.AddComponent<FileiraDeAcoes>();
            int lugar = int.MaxValue; // where the first of them was among the HUD pieces: windows made later still cover the row
            foreach (var nome in new[]{"AcoesTopo","RegionalInventoryButton","OpenJournal","RegionalSettingsButton"})
                foreach (var t in root.GetComponentsInChildren<RectTransform>(true))
                    if (t.name == nome && t != fila)
                    {
                        if (t.parent == root) lugar = Mathf.Min(lugar, t.GetSiblingIndex());
                        t.SetParent(fila,false); row.Add(t); break;
                    }
            if (lugar != int.MaxValue) fila.SetSiblingIndex(lugar);
        }
        bool storyCollapsed; const string MissaoFechadaKey = "ForjaHudMissaoFechada";
        // ACOMPANHAMENTO: only while there is something to follow; as tall as its lines.
        RectTransform storyPanel;
        void FitStory(string text)
        {
            if (storyPanel == null || storyNotice == null) return;
            text = text ?? "";
            if (PeleDeMadeira.Ativa) text = text.Replace("#E8BD6E", "#7A3A08"); // gold is unreadable on the parchment
            if (storyNotice.text != text) storyNotice.text = text;
            bool show = text.Length > 0;
            if (storyPanel.gameObject.activeSelf != show) storyPanel.gameObject.SetActive(show);
            if (!show) return;
            if (PeleDeMadeira.Ativa)
            {
                // small parchment card (PeleDeMadeira): height from the real wrapped text
                var nr = (RectTransform)storyNotice.transform; nr.sizeDelta = new Vector2(PeleDeMadeira.CartaoL - 20, nr.sizeDelta.y);
                float alto = Mathf.Ceil(storyNotice.preferredHeight) + 2; nr.sizeDelta = new Vector2(PeleDeMadeira.CartaoL - 20, alto);
                storyPanel.sizeDelta = new Vector2(PeleDeMadeira.CartaoL, storyCollapsed ? 30 : 36 + alto);
                return;
            }
            int lines = 1; foreach (char ch in text) if (ch == '\n') lines++;
            var r = (RectTransform)storyNotice.transform; r.sizeDelta = new Vector2(289, lines * 20 + 4);
            storyPanel.sizeDelta = new Vector2(315, storyCollapsed ? 38 : (PeleDeMadeira.Ativa ? 58 : 44) + lines * 20);
        }
        GameObject journalPanel;
        DiarioDeMissoes diario; GameObject mapPanel,mapLegend,desktopLegend; public bool JournalOpen=>journalPanel!=null&&journalPanel.activeSelf;
        void BuildJournal(RectTransform root)
        {
            RusticHudTheme.IconButton(root,"OpenJournal",Vector2.one,new Vector2(-76,-20),HudSymbol.Scroll,()=>
            {
                if(JournalOpen){CloseJournal();return;} journalPanel.SetActive(true);var input=world.Hero.GetComponent<ArenaInput>();input.BlockCommands(true);world.Hero.GetComponent<PlayerMotor>().StopWalking();
                journalPanel.transform.SetAsLastSibling();
                diario.Abrir();
            });
            var full=RusticHudTheme.Rect(root,"MissionJournal",Vector2.zero,Vector2.zero,Vector2.zero);
            full.anchorMax=Vector2.one;
            full.offsetMin=full.offsetMax=Vector2.zero;
            full.gameObject.AddComponent<Image>().color=new Color(.015f,.025f,.02f,.9f);
            journalPanel=full.gameObject;
            var panel=RusticHudTheme.Rect(full,"JournalPanel",Vector2.one*.5f,Vector2.zero,new Vector2(980,640));
            RusticHudTheme.Panel(panel,RusticHudTheme.Ink,24);
            diario=panel.gameObject.AddComponent<DiarioDeMissoes>(); diario.Montar(panel,CloseJournal);
            journalPanel.SetActive(false);
        }
        public void CloseJournal()
        {
            if(!JournalOpen)return;
            journalPanel.SetActive(false);
            world.Hero.GetComponent<ArenaInput>().BlockCommands(false);
        }
        // The journal content is built when it opens and after each click (missions do not change while it is open).
        void RefreshJournal() { }

        GameObject storyModal;
        SalaoDasExploracoes salao;
        Text dialogueBody, dialogueContinue, areaName;
        int dialoguePage;
        static readonly string[] NaraLines =
        {
            "Bem-vindo ao Refúgio, viajante. Pode respirar. Se veio pela estrada, deve estar querendo saber por que aqui dentro é tão calmo.",
            "O santuário mantém a Distorção do lado de fora. Lá fora, até quem cresceu nesta costa pode perder o rumo. Mandei um grupo investigar, mas ainda não voltou.",
            "Eles passaram pelo cais, pela pedreira e pelo jardim. Se quiser ajudar, pegue a estrada sul. Procure pistas em dois desses lugares e leve o que encontrar ao Daro."
        };

        void BuildStoryPanels(RectTransform root)
        {
            var strip = RusticHudTheme.Rect(root, "AreaBanner", new Vector2(.5f,1), new Vector2(0,-20), new Vector2(370,42));
            strip.pivot = new Vector2(.5f,1);
            RusticHudTheme.Panel(strip, RusticHudTheme.Ink, 12);
            areaName = Label(strip,"CurrentArea",new Vector2(8,-3),new Vector2(354,36),"",20);
            areaName.alignment = TextAnchor.MiddleCenter;
            areaName.color = RusticHudTheme.Gold;

            if (world.Journey != null)
            {
                var panel = BuildModal(root, "Nara · Cartógrafa", out storyModal);
                dialogueBody = Label(panel,"Dialogue",new Vector2(28,-78),new Vector2(584,145),"",23);
                var next = RusticHudTheme.Button(panel,"ContinueDialogue",Top,new Vector2(295,-228),new Vector2(315,52),"CONTINUAR",AdvanceDialogue);
                dialogueContinue = next.GetComponentInChildren<Text>();
                RusticHudTheme.Button(panel,"DeclineDialogue",Top,new Vector2(28,-228),new Vector2(235,52),"AGORA NÃO",() => CloseStoryModal());
                storyModal.SetActive(false);
            }
            if (town == null) return;
            // The purple cathedral: the room of the explorations (SalaoDasExploracoes).
            var source = world.GetComponent<RegionalInventory>();
            if (source != null) salao = SalaoDasExploracoes.Build(root, source, blocked =>
            {
                world.Hero.GetComponent<ArenaInput>().BlockCommands(blocked);
                if (blocked) world.Hero.GetComponent<PlayerMotor>().StopWalking();
            });
        }

        void AdvanceDialogue()
        {
            if (dialoguePage < NaraLines.Length - 1)
            {
                dialogueBody.text = NaraLines[++dialoguePage];
                dialogueContinue.text = dialoguePage == NaraLines.Length - 1 ? "ACEITAR INVESTIGAÇÃO" : "CONTINUAR";
                return;
            }
            if (town != null) town.AcceptStoryOffer();
            else world.Journey.AcceptOffer();
            CloseStoryModal();
        }

        RectTransform BuildModal(RectTransform root, string title, out GameObject overlay)
        {
            var full = RusticHudTheme.Rect(root,title,Vector2.zero,Vector2.zero,Vector2.zero);
            full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            full.gameObject.AddComponent<Image>().color = new Color(0,0,0,.76f);
            overlay = full.gameObject;
            var panel = RusticHudTheme.Rect(full,"Panel",Vector2.one*.5f,Vector2.zero,new Vector2(640,310));
            RusticHudTheme.Panel(panel,RusticHudTheme.Ink,24);
            Label(panel,"Title",new Vector2(28,-22),new Vector2(584,44),title,28).color = RusticHudTheme.Gold;
            return panel;
        }

        public void OpenStoryDialogue()
        {
            if (!OpenModal(storyModal)) return;
            dialoguePage = 0;
            dialogueBody.text = NaraLines[0];
            dialogueContinue.text = "CONTINUAR";
        }

        public void OpenExploracoes()
        {
            var input = world.Hero.GetComponent<ArenaInput>();
            if (salao == null || input.CombatBlocked) return;
            input.Desktop?.Cancel();
            CloseJournal();
            salao.Open();
        }

        bool OpenModal(GameObject panel)
        {
            var input = world.Hero.GetComponent<ArenaInput>();
            if (panel == null || input.CombatBlocked) return false;
            input.Desktop?.Cancel();
            world.Hero.GetComponent<PlayerMotor>().StopWalking();
            input.BlockCommands(true);
            panel.transform.SetAsLastSibling();
            panel.SetActive(true);
            return true;
        }

        public bool CloseStoryModal()
        {
            if (salao != null && salao.IsOpen) { salao.Close(); return true; }
            var panel = instanceModal != null && instanceModal.activeSelf ? instanceModal : storyModal;
            if (panel == null || !panel.activeSelf) return false;
            panel.SetActive(false);
            world.Hero.GetComponent<ArenaInput>().BlockCommands(false);
            return true;
        }

        GameObject instanceModal;
        Button enterInstance, leaveInstance;
        readonly Button[] rewardCards = new Button[RegionalWorld.CatacombCardCount];
        Text instanceInfo;
        bool flippingCard, cardCountdownStarted;
        const float CardChoiceSeconds = 5f;

        void BuildCatacombPanels(RectTransform root)
        {
            if (world.IsCatacombInstance)
            {
                var panel = BuildModal(root,"Cartas das Catacumbas",out instanceModal);
                panel.sizeDelta = new Vector2(910,550);
                instanceInfo = Label(panel,"Reward",new Vector2(28,-66),new Vector2(854,45),"",20);
                for (int i = 0; i < rewardCards.Length; i++)
                {
                    int card = i;
                    rewardCards[i] = RusticHudTheme.Button(panel,"Card"+i,Top,new Vector2(28+(i%8)*107,-123-(i/8)*87),
                        new Vector2(99,78),"◆\n"+(i+1),() => SelectCatacombCard(card));
                }
                RusticHudTheme.Button(panel,"CloseCards",Top,new Vector2(28,-482),new Vector2(235,48),"FECHAR",() => CloseStoryModal());
                leaveInstance = RusticHudTheme.Button(panel,"LeaveInstance",Top,new Vector2(572,-482),new Vector2(310,48),"VOLTAR AO REFÚGIO",world.LeaveCatacombInstance);
            }
            else if (town != null)
            {
                var panel = BuildModal(root,"Catacumbas das Marés",out instanceModal);
                instanceInfo = Label(panel,"Rewards",new Vector2(28,-66),new Vector2(584,157),"",20);
                RusticHudTheme.Button(panel,"CancelInstance",Top,new Vector2(28,-232),new Vector2(235,48),"VOLTAR",() => CloseStoryModal());
                enterInstance = RusticHudTheme.Button(panel,"EnterInstance",Top,new Vector2(295,-232),new Vector2(315,48),"ENTRAR SOLO",world.EnterCatacombInstance);
            }
            if (instanceModal != null) instanceModal.SetActive(false);
        }

        public void OpenCatacombEntrance()
        {
            if (enterInstance == null || !OpenModal(instanceModal)) return;
            enterInstance.interactable = true; // test phase: the Catacomb (and its boss) is always open
            instanceInfo.text = "Teste solo · 1 sala, 2 inimigos. Escolha 2 de 32 cartas em 5 s.\n\nOuro · 15 a 40\nPedra de Têmpera · material de fortalecimento\nRuna de Coleta · rara (60 ouro se já possuir)" +
                (enterInstance.interactable ? "" : "\nConclua a investigação de Nara e Daro para entrar.");
        }

        public bool OpenCatacombCards()
        {
            if (leaveInstance == null || !OpenModal(instanceModal)) return false;
            RefreshCatacombCards();
            if (!cardCountdownStarted && !world.CardsFinalized)
            {
                cardCountdownStarted = true;
                StartCoroutine(RunCardCountdown());
            }
            return true;
        }

        void SelectCatacombCard(int card)
        {
            if (!flippingCard && world.ClaimCatacombCard(card)) RefreshCatacombCards();
        }

        System.Collections.IEnumerator RunCardCountdown()
        {
            float deadline = Time.unscaledTime + CardChoiceSeconds;
            while (Time.unscaledTime < deadline && world.CardsRevealed < RegionalWorld.CatacombPicks)
            {
                int remaining = RegionalWorld.CatacombPicks - world.CardsRevealed;
                instanceInfo.text = "Escolha " + remaining + (remaining == 1 ? " carta" : " cartas") +
                    "  ·  " + Mathf.CeilToInt(deadline-Time.unscaledTime) + " s";
                yield return null;
            }

            flippingCard = true;
            foreach (var button in rewardCards) button.interactable = false;
            if (!world.FinalizeCatacombCards())
            {
                flippingCard = false;
                cardCountdownStarted = false;
                instanceInfo.text = "Não foi possível salvar os prêmios. Feche e reabra as cartas para tentar novamente.";
                yield break;
            }

            const float duration = .56f;
            bool revealed = false;
            for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                float width = Mathf.Max(.04f,Mathf.Abs(Mathf.Cos(elapsed/duration*Mathf.PI)));
                foreach (var button in rewardCards) button.transform.localScale = new Vector3(width,1,1);
                if (!revealed && elapsed >= duration*.5f)
                {
                    revealed = true;
                    RefreshCatacombCards();
                }
                yield return null;
            }
            foreach (var button in rewardCards) button.transform.localScale = Vector3.one;
            flippingCard = false;
            RefreshCatacombCards();
        }

        void RefreshCatacombCards()
        {
            bool finished = world.CardsFinalized;
            int remaining = RegionalWorld.CatacombPicks - world.CardsRevealed;
            instanceInfo.text = finished ? "Prêmios salvos  ·  suas cartas estão marcadas em dourado." :
                "Escolha " + remaining + (remaining == 1 ? " carta." : " cartas.");
            leaveInstance.interactable = finished && !flippingCard;
            for (int i = 0; i < rewardCards.Length; i++)
            {
                bool picked = world.IsCardRevealed(i);
                var button = rewardCards[i];
                var card = button.GetComponent<RoundedHudGraphic>();
                var label = button.GetComponentInChildren<Text>();
                button.interactable = !finished && !picked && !flippingCard && remaining > 0;
                button.targetGraphic.canvasRenderer.SetColor(Color.white);
                card.border = picked ? 3 : 1;
                card.borderColor = picked ? RusticHudTheme.Gold : RusticHudTheme.Copper;
                int reward = world.VisibleCardReward(i);
                card.color = finished
                    ? reward == RegionalWorld.RuneCard ? new Color(.24f,.15f,.41f) :
                      reward == RegionalWorld.StoneCard ? new Color(.11f,.29f,.31f) : new Color(.28f,.20f,.09f)
                    : picked ? new Color(.24f,.21f,.12f) : new Color(.10f,.14f,.19f);
                label.fontSize = finished ? 13 : 17;
                label.text = finished ? (reward == RegionalWorld.RuneCard ? "◆\nRuna" :
                    reward == RegionalWorld.StoneCard ? "◈\nTêmpera" : "●\n"+reward+" ouro") :
                    picked ? "✓\nEscolhida" : "◆\n"+(i+1);
                label.color = picked ? RusticHudTheme.Gold : RusticHudTheme.Parchment;
                card.SetVerticesDirty();
            }
        }

        // Level up: a fanfare and a line on the screen (the level comes from the experience; 26/11).
        int nivelVisto;
        void NivelSubiu()
        {
            var bag = world != null ? world.GetComponent<RegionalInventory>() : null;
            var profile = bag != null && bag.Service != null ? bag.Service.Profile : null;
            if (profile == null || bag.Catalog == null) return;
            int nivel = ProgressionStats.Level(profile.experience, bag.Catalog.maximumLevel);
            if (nivelVisto > 0 && nivel > nivelVisto) FestaDoNivel.Mostrar(world.Hero != null ? world.Hero.transform : null, nivel); // 08/12/2026: pillar of light + panel (Drakensang)
            nivelVisto = nivel;
        }
        void RefreshArea()
        {
            string name = world.Definition.displayName;
            float nearest = 27f * 27f;
            if (town == null)
            {
                foreach (var mark in world.Definition.landmarks)
                {
                    var offset = mark.position - world.Hero.transform.position;
                    offset.y = 0;
                    if (offset.sqrMagnitude >= nearest) continue;
                    nearest = offset.sqrMagnitude;
                    name = mark.label;
                }
            }
            areaName.text = name;
        }

        // The forge hub of the Refúgio (shop, Forge and Fusion): see BancaDoTeo.
        BancaDoTeo banca;
        public bool ShopOpen=>banca!=null&&banca.IsOpen;
        void BuildShop(RectTransform root)
        {
            var source=world.GetComponent<RegionalInventory>();
            if(source==null)return;
            banca=BancaDoTeo.Build(root,source,blocked=>
            {
                world.Hero.GetComponent<ArenaInput>().BlockCommands(blocked);
                if(blocked)world.Hero.GetComponent<PlayerMotor>().StopWalking();
            });
        }
        public void OpenShop()
        {
            if(banca==null)return;
            CloseJournal();
            banca.Open();
        }
        // ESC closes the Forge first (back to the hub), then the hub.
        public void CloseShop()
        {
            if(ShopOpen)banca.Close();
        }
        public void CloseShopAll()
        {
            for(int i=0;i<2&&ShopOpen;i++)banca.Close(); // the Forge first, then the hub (the Forge stays if it is mid-animation)
        }
        public bool IntroOpen { get; private set; }
        const string IntroSeenKey="Forja.WorldIntro.v3";
        System.Collections.IEnumerator PlayWorldIntro(RectTransform root)
        {
            if(PlayerPrefs.GetInt(IntroSeenKey+CampaignHome.LocalAccountId)!=0)yield break;
            var overlay=RusticHudTheme.Rect(root,"WorldIntro",Vector2.zero,Vector2.zero,Vector2.zero);
            overlay.anchorMax=Vector2.one;
            overlay.offsetMin=overlay.offsetMax=Vector2.zero;
            IntroOpen = true;
            // Inventory builds its buttons later. Give the introduction its own sorting layer.
            var introCanvas = overlay.gameObject.AddComponent<Canvas>();
            introCanvas.overrideSorting = true;
            introCanvas.sortingOrder = 100;
            overlay.gameObject.AddComponent<GraphicRaycaster>();
            overlay.gameObject.AddComponent<Image>().color=Color.black;
            overlay.gameObject.AddComponent<RectMask2D>();
            MenuArtwork.Fill(overlay,"IntroArt","MenuArt/RoutesBackdrop",Color.white);
            var artwork=overlay.Find("IntroArt");
            var controls = RusticHudTheme.Rect(overlay,"IntroSafeArea",Vector2.zero,Vector2.zero,Vector2.zero);
            var safe = Screen.safeArea;
            var resolution = new Vector2(Screen.width,Screen.height);
            controls.anchorMin = new Vector2(safe.xMin / resolution.x,safe.yMin / resolution.y);
            controls.anchorMax = new Vector2(safe.xMax / resolution.x,safe.yMax / resolution.y);
            controls.offsetMin = controls.offsetMax = Vector2.zero;
            var caption=RusticHudTheme.Label(controls,"Story",new Vector2(.5f,0),new Vector2(0,65),new Vector2(0,100),"",25,TextAnchor.MiddleCenter);
            caption.rectTransform.anchorMin = new Vector2(.08f,0);
            caption.rectTransform.anchorMax = new Vector2(.92f,0);
            var shade=caption.gameObject.AddComponent<Outline>();
            shade.effectColor=Color.black;
            bool skipped=false;
            RusticHudTheme.Button(controls,"SkipIntro",new Vector2(1,1),new Vector2(-25,-22),new Vector2(195,48),"PULAR",()=>skipped=true);
            var input=world.Hero.GetComponent<ArenaInput>();
            input.BlockCommands(true);
            var frame=RusticHudTheme.Rect(overlay,"Video",Vector2.zero,Vector2.zero,Vector2.zero);
            frame.anchorMax=Vector2.one;
            frame.offsetMin=frame.offsetMax=Vector2.zero;
            frame.SetSiblingIndex(0);
            var screen=frame.gameObject.AddComponent<RawImage>();
            screen.raycastTarget=false;
            var aspect=frame.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
            aspect.aspectRatio=16f/9f;
            var texture=new RenderTexture(1280,720,0);
            screen.texture=texture;
            var video=overlay.gameObject.AddComponent<UnityEngine.Video.VideoPlayer>();
            video.playOnAwake=false;
            video.source=UnityEngine.Video.VideoSource.Url;
            video.url=Application.streamingAssetsPath+"/Opening/Forja-das-Mares-Cinematica.mp4";
            video.renderMode=UnityEngine.Video.VideoRenderMode.RenderTexture;
            video.targetTexture=texture;
            video.audioOutputMode=UnityEngine.Video.VideoAudioOutputMode.Direct;
            // Direct audio skips the game's listener, so it gets the general and music volumes by hand.
            video.SetDirectAudioVolume(0,Volumes.De(Volumes.Geral)*Volumes.De(Volumes.Musica));
            bool finished=false,failed=false;
            video.loopPointReached+=_=>finished=true;
            video.errorReceived+=(_,message)=>{failed=true;Debug.LogWarning("Abertura: "+message);};
            video.Prepare();
            float deadline=Time.realtimeSinceStartup+8;
            while(!video.isPrepared&&!failed&&!skipped&&Time.realtimeSinceStartup<deadline)
            {
                if(Keyboard.current?.escapeKey.wasPressedThisFrame==true)skipped=true;
                yield return null;
            }
            if(video.isPrepared&&!failed&&!skipped)
            {
                if(artwork!=null)artwork.gameObject.SetActive(false);
                if (video.width > 0 && video.height > 0) aspect.aspectRatio = (float)video.width / video.height;
                video.Play();
                deadline=Time.realtimeSinceStartup+40;
                while(!finished&&!failed&&!skipped&&Time.realtimeSinceStartup<deadline)
                {
                    double t=video.time;
                    caption.text=t<8?"No Refúgio, os caminhos ainda levam para casa. Dizem que é por causa do santuário.":t<19?"Lá fora, a Distorção muda as estradas e as lembranças de quem passa pela névoa.":t<29?"Quando a névoa baixa, ruínas reaparecem. Nas pedras, há marcas de alguém que chegou primeiro.":"";
                    if(Keyboard.current?.escapeKey.wasPressedThisFrame==true)skipped=true;
                    yield return null;
                }
            }
            video.Stop();
            video.targetTexture=null;
            Destroy(texture);
            overlay.gameObject.SetActive(false);
            Destroy(overlay.gameObject);
            IntroOpen = false;
            input.BlockCommands(false);
            if(finished||skipped)PlayerPrefs.SetInt(IntroSeenKey+CampaignHome.LocalAccountId,1);
            PlayerPrefs.Save();
        }

        // 08/12/2026 (Fabricio, art from Gemini in Resources/HUD): the portrait inside a steel-and-gold ring. The ring's outer
        // groove holds the life (red, 65% of the circle, from the bottom up the left side) and the Super charging (purple, the
        // rest of it); the inner groove holds the Fôlego (blue, the right half). The left half of the inner groove is free for
        // something later. Beside it, the name plate (name, level, life and Fôlego) and the coins under it; the little
        // knob at the bottom left opens the talents. The XP runs in a thin bar at the bottom of the screen.
        Image vidaArco, folegoArco, superArco; Text moedasTexto, cristaisTexto, ambarTexto, nivelTexto; RectTransform xpFill, nivelRect; Text xpTexto; float textoX, xpLargura = 558;
        static float Anel = 122f;
        void BuildVitals(RectTransform root)
        {
            // 08/12/2026 (third version): the painted pieces (Resources/HUD/Madeira, PC01–PC03 and PC11) when they are there.
            // Ring with the portrait and the bars in its tubes; a wooden plate behind it with name, level, life · Fôlego and money.
            bool celular = UnityEngine.Device.Application.isMobilePlatform;
            Anel = celular ? 122f : 150f; float k = Anel / 150f;
            var panel=RusticHudTheme.Rect(root,"HeroVitals",Top,new Vector2(8,-6),new Vector2(Anel+330*k,Anel+6));
            float cx=Anel*.5f, cy=Anel*.5f;
            // 09/12/2026 (Fabricio): no wooden plate — a dark band that fades out to the right (it starts under the ring),
            // thin gold lines that fade the same way; name, level, life · Fôlego and money lined up on it.
            float placaX=Anel*.5f, placaH=Anel*.58f, placaW=330*k;
            var placa=RusticHudTheme.Rect(panel,"Placa",Top,new Vector2(placaX,-Anel*.14f),new Vector2(placaW,placaH));
            var fundo=placa.gameObject.AddComponent<RawImage>();fundo.texture=Degrade(new Color(.07f,.045f,.025f),.88f);fundo.raycastTarget=false;
            foreach(float y in new[]{0f,-placaH+2*k})
            {
                var fio=RusticHudTheme.Rect(placa,"Fio",Top,new Vector2(0,y),new Vector2(placaW,2*k));
                var fi=fio.gameObject.AddComponent<RawImage>();fi.texture=Degrade(new Color(.86f,.66f,.3f),1f);fi.raycastTarget=false;
            }
            textoX=Anel-placaX+10*k;
            Font titulo=Resources.Load<Font>("Fontes/Cinzel/static/Cinzel-Bold"),texto=Resources.Load<Font>("Fontes/Alegreya/static/Alegreya-Medium");
            float l1=-placaH*.08f, l2=-placaH*.42f, l3=-placaH*.7f;
            life=RusticHudTheme.Label(placa,"HeroName",Top,new Vector2(textoX,l1),new Vector2(190*k,26*k),"",Mathf.RoundToInt(20*k));life.color=new Color(.99f,.94f,.82f);life.fontStyle=FontStyle.Bold;life.horizontalOverflow=HorizontalWrapMode.Overflow;
            if(titulo!=null){life.font=titulo;life.fontStyle=FontStyle.Normal;}
            life.gameObject.AddComponent<Shadow>().effectColor=new Color(0,0,0,.8f);
            nivelRect=RusticHudTheme.Rect(placa,"Nivel",Top,new Vector2(textoX+150*k,l1-1*k),new Vector2(52*k,24*k));var nvArte=nivelRect.gameObject.AddComponent<RawImage>();nvArte.texture=HudMadeira.Plaquinha();nvArte.raycastTarget=false;
            nivelTexto=RusticHudTheme.Label(nivelRect,"Texto",Vector2.one*.5f,Vector2.zero,new Vector2(52*k,24*k),"",Mathf.RoundToInt(13*k),TextAnchor.MiddleCenter);nivelTexto.color=new Color(1f,.9f,.62f);nivelTexto.fontStyle=FontStyle.Bold;
            if(titulo!=null){nivelTexto.font=titulo;}
            nivelTexto.gameObject.AddComponent<Shadow>().effectColor=new Color(0,0,0,.8f);
            healthCaption=RusticHudTheme.Label(placa,"HealthValue",Top,new Vector2(textoX,l2),new Vector2(240*k,18*k),"",Mathf.RoundToInt(15*k));healthCaption.supportRichText=true;healthCaption.horizontalOverflow=HorizontalWrapMode.Overflow;
            if(texto!=null)healthCaption.font=texto;
            healthCaption.gameObject.AddComponent<Shadow>().effectColor=new Color(0,0,0,.7f);
            // money: each picture centred on its number's line
            float ic=16*k;
            if(HudMadeira.Figura(placa,"IcoMoeda","ICO_Moeda",Top,new Vector2(textoX,l3-1*k),new Vector2(ic,ic))!=null)
            {
                moedasTexto=RusticHudTheme.Label(placa,"Moedas",Top,new Vector2(textoX+ic+5*k,l3),new Vector2(70*k,ic+2*k),"",Mathf.RoundToInt(15*k));
                HudMadeira.Figura(placa,"IcoCristal","ICO_Cristal",Top,new Vector2(textoX+90*k,l3-1*k),new Vector2(ic,ic));
                cristaisTexto=RusticHudTheme.Label(placa,"Cristais",Top,new Vector2(textoX+90*k+ic+5*k,l3),new Vector2(70*k,ic+2*k),"",Mathf.RoundToInt(15*k));
                if(texto!=null)cristaisTexto.font=texto;
                cristaisTexto.gameObject.AddComponent<Shadow>().effectColor=new Color(0,0,0,.7f);
                // 10/12: Âmbar, the premium currency (the balance lives on the server — Mercado)
                HudMadeira.Figura(placa,"IcoAmbar","ICO_Ambar",Top,new Vector2(textoX+180*k,l3-2*k),new Vector2(ic+4*k,ic+4*k));
                ambarTexto=RusticHudTheme.Label(placa,"Ambar",Top,new Vector2(textoX+180*k+ic+8*k,l3),new Vector2(70*k,ic+2*k),"",Mathf.RoundToInt(15*k));
                if(texto!=null)ambarTexto.font=texto;
                ambarTexto.color=new Color(1f,.8f,.38f);ambarTexto.fontStyle=FontStyle.Bold;
                ambarTexto.gameObject.AddComponent<Shadow>().effectColor=new Color(0,0,0,.7f);
            }
            else moedasTexto=RusticHudTheme.Label(placa,"Moedas",Top,new Vector2(textoX,l3),new Vector2(220*k,18*k),"",Mathf.RoundToInt(13*k));
            if(texto!=null)moedasTexto.font=texto;
            moedasTexto.supportRichText=true;moedasTexto.gameObject.AddComponent<Shadow>().effectColor=new Color(0,0,0,.7f);
            foreach(var t in new[]{life,healthCaption,moedasTexto,cristaisTexto,ambarTexto,nivelTexto})if(t!=null){t.verticalOverflow=VerticalWrapMode.Overflow;t.alignment=t==nivelTexto?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;}
            // the ring, the portrait in its hole and the bars in its tubes
            var anel=RusticHudTheme.Rect(panel,"Anel",Top,Vector2.zero,new Vector2(Anel,Anel));
            var a=anel.gameObject.AddComponent<RawImage>();a.texture=HudMadeira.Anel();a.raycastTarget=false;
            float furo=Anel*(HudMadeira.Furo-2)/512f;
            var frame=RusticHudTheme.Rect(anel,"Portrait",Top,new Vector2(cx-furo,-(cy-furo)),new Vector2(furo*2,furo*2));RusticHudTheme.Panel(frame,new Color(.1f,.07f,.05f),furo);frame.gameObject.AddComponent<Mask>().showMaskGraphic=true;
            var image=RusticHudTheme.Rect(frame,"Hero",Vector2.one*.5f,Vector2.zero,new Vector2(furo*2,furo*2)).gameObject.AddComponent<RawImage>();image.raycastTarget=false;portrait=frame.gameObject.AddComponent<EquipmentPaperDoll>();portrait.Configure(image,true);
            vidaArco=Arco(anel,"Vida",cx,cy,HudMadeira.Fora0+1,HudMadeira.Fora1-1,new Color(.9f,.2f,.17f),Image.Origin360.Bottom,false); // 09/12: the outer tube all round, counter-clockwise, starting just past the talent knob (bottom left)
            {var vr=vidaArco.rectTransform;var meio=vr.anchoredPosition+new Vector2(vr.sizeDelta.x*.5f,-vr.sizeDelta.y*.5f);vr.pivot=new Vector2(.5f,.5f);vr.anchoredPosition=meio;vr.localEulerAngles=new Vector3(0,0,-34);} // turn around its own centre
            superArco=Arco(anel,"Super",cx,cy,HudMadeira.Fora0+1,HudMadeira.Fora1-1,new Color(.66f,.4f,.95f),Image.Origin360.Bottom,false);
            folegoArco=Arco(anel,"Folego",cx,cy,HudMadeira.Dentro0+1,HudMadeira.Dentro1-1,new Color(.2f,.75f,.85f),Image.Origin360.Top,true);
            energyImage=folegoArco;superArco.gameObject.SetActive(false); // the Super lives on its own button now
            // marks every tenth, so you see at a glance how much is left; the inner tube's left half is kept for later
            if(!HudMadeira.ComArte){var marcas=RusticHudTheme.Rect(anel,"Marcas",Top,Vector2.zero,new Vector2(Anel,Anel)).gameObject.AddComponent<RawImage>();marcas.texture=Marcas();marcas.raycastTarget=false;} // the painted ring has its own dividers
            var enf=HudMadeira.Enfeites();
            if(enf!=null){var enfeites=RusticHudTheme.Rect(anel,"Enfeites",Top,Vector2.zero,new Vector2(Anel,Anel)).gameObject.AddComponent<RawImage>();enfeites.texture=enf;enfeites.raycastTarget=false;}
            // the knob at the bottom left: talents
            var botao=RusticHudTheme.Rect(anel,"Talentos",Top,HudMadeira.ComArte?new Vector2(Anel*.13f,-Anel*.71f):new Vector2(Anel*.05f,-Anel*.76f),new Vector2(Anel*.17f,Anel*.17f));
            var alvo=botao.gameObject.AddComponent<Image>();alvo.color=new Color(0,0,0,0);
            botao.gameObject.AddComponent<Button>().onClick.AddListener(()=>FindFirstObjectByType<MochilaPanel>()?.OpenPage(2));
            // compatibility with the old bars (other code still sets them)
            var oculto=RusticHudTheme.Rect(panel,"Antigo",Top,Vector2.zero,Vector2.zero);oculto.gameObject.SetActive(false);
            healthFill=RusticHudTheme.Rect(oculto,"Vida",Top,Vector2.zero,Vector2.zero);energyFill=RusticHudTheme.Rect(oculto,"Folego",Top,Vector2.zero,Vector2.zero);superFill=RusticHudTheme.Rect(oculto,"Super",Top,Vector2.zero,Vector2.zero);
            energyCaption=RusticHudTheme.Label(oculto,"EnergyValue",Top,Vector2.zero,Vector2.zero,"",11);superCaption=RusticHudTheme.Label(oculto,"SuperValue",Top,Vector2.zero,Vector2.zero,"",11);
            // XP: a purple bar at the bottom of the screen, in a bronze frame (PC11)
            xpLargura=celular?558:600;
            var moldura=RusticHudTheme.Rect(root,"MolduraXP",new Vector2(.5f,0),new Vector2(0,0),new Vector2(xpLargura+24,22));
            bool comMoldura=HudMadeira.Peca(moldura,"PC11_MolduraXP",new Vector4(60,20,60,20),.3f)!=null;
            if(!comMoldura)moldura.gameObject.SetActive(false);
            var xp=RusticHudTheme.Rect(root,"BarraXP",new Vector2(.5f,0),new Vector2(0,comMoldura?7:4),new Vector2(xpLargura,8));
            var trilho=xp.gameObject.AddComponent<RoundedHudGraphic>();trilho.color=new Color(.06f,.04f,.03f,.95f);trilho.radius=4f;trilho.border=comMoldura?0:1.5f;trilho.borderColor=new Color(.78f,.58f,.26f);trilho.raycastTarget=false;
            xpFill=RusticHudTheme.Rect(xp,"Cheio",new Vector2(0,.5f),new Vector2(1,0),new Vector2(0,6));
            var cheio=xpFill.gameObject.AddComponent<RoundedHudGraphic>();cheio.color=new Color(.62f,.42f,.95f);cheio.gradient=true;cheio.topColor=new Color(.82f,.66f,1f);cheio.radius=3f;cheio.border=0;cheio.raycastTarget=false;
            xpTexto=RusticHudTheme.Label(xp,"Texto",new Vector2(.5f,1),new Vector2(0,11),new Vector2(300,14),"",10,TextAnchor.MiddleCenter);xpTexto.color=new Color(.98f,.88f,.6f,.9f);
            xpTexto.gameObject.AddComponent<Outline>().effectColor=new Color(0,0,0,.8f);
        }
        // Thin dark lines across the tubes: the life tube in 10 parts (90% of the circle, from the bottom, counter-clockwise),
        // the Fôlego half in 10 parts, a thicker divider at the top and bottom of the inner tube.
        static Texture2D marcasTex;
        static Texture2D Marcas()
        {
            if(marcasTex!=null)return marcasTex;
            const int n=512;float c=255.5f;var px=new Color32[n*n];var tinta=new Color32(22,13,6,235);
            float f0=HudMadeira.Fora0,f1=HudMadeira.Fora1,d0=HudMadeira.Dentro0,d1=HudMadeira.Dentro1;
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float dx=x-c,dy=y-c,r=Mathf.Sqrt(dx*dx+dy*dy);bool fora=r>=f0&&r<=f1,dentro=r>=d0&&r<=d1;if(!fora&&!dentro)continue;
                float ang=Mathf.Atan2(dy,dx)*Mathf.Rad2Deg;
                float larg=1.3f*512f/Mathf.Max(60f,Anel)/r*Mathf.Rad2Deg; // about 1.3 screen px wide
                bool linha=false;
                if(fora){float a=Mathf.Repeat(ang+90f,360f);for(int i=0;i<=10;i++){if(Mathf.Abs(Mathf.DeltaAngle(a,32.4f*i))<larg){linha=true;break;}}}
                if(dentro){float a=Mathf.Repeat(90f-ang,360f);if(a<=180f+larg){for(int i=0;i<=10;i++){float w=(i==0||i==10)?larg*2.2f:larg;if(Mathf.Abs(Mathf.DeltaAngle(a,18f*i))<w){linha=true;break;}}}}
                if(linha)px[y*n+x]=tinta;
            }
            marcasTex=new Texture2D(n,n,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};marcasTex.SetPixels32(px);marcasTex.Apply(true,true);
            return marcasTex;
        }
        // A colour that stays solid for the first half and fades to nothing on the right.
        static readonly System.Collections.Generic.Dictionary<Color,Texture2D> degrades=new System.Collections.Generic.Dictionary<Color,Texture2D>();
        static Texture2D Degrade(Color cor,float alfa)
        {
            if(degrades.TryGetValue(cor,out var t)&&t!=null)return t;
            t=new Texture2D(256,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            for(int x=0;x<256;x++){float u=x/255f;var c=cor;c.a=alfa*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.45f,1f,u)));t.SetPixel(x,0,c);}
            t.Apply();degrades[cor]=t;return t;
        }
        // One bar in a groove of the ring: a filled annulus between two radii (measured on the 1024 px art).
        static readonly System.Collections.Generic.Dictionary<string,Sprite> arcos=new System.Collections.Generic.Dictionary<string,Sprite>();
        static Image Arco(RectTransform anel,string nome,float cx,float cy,float r0,float r1,Color cor,Image.Origin360 origem,bool horario)
        {
            float raio=Anel*r1/512f;
            string chave=r0+"-"+r1;
            if(!arcos.TryGetValue(chave,out var sprite)||sprite==null)
            {
                const int n=256;var tex=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                float dentro=r0/r1,meio=n*.5f;var px=new Color32[n*n];
                for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                {
                    float d=Mathf.Sqrt((x+.5f-meio)*(x+.5f-meio)+(y+.5f-meio)*(y+.5f-meio))/meio;
                    float a=Mathf.Clamp01((1-d)*n*.5f)*Mathf.Clamp01((d-dentro)*n*.5f);
                    // a little lighter in the middle of the groove, like liquid in a tube
                    float t=Mathf.InverseLerp(dentro,1,d),brilho=1-Mathf.Abs(t-.45f)*1.1f;
                    byte v=(byte)(255*Mathf.Lerp(.7f,1f,brilho));
                    px[y*n+x]=new Color32(v,v,v,(byte)(255*a));
                }
                tex.SetPixels32(px);tex.Apply();
                sprite=Sprite.Create(tex,new Rect(0,0,n,n),Vector2.one*.5f,100);arcos[chave]=sprite;
            }
            var r=RusticHudTheme.Rect(anel,nome,Top,new Vector2(cx-raio,-(cy-raio)),new Vector2(raio*2,raio*2));
            var img=r.gameObject.AddComponent<Image>();img.sprite=sprite;img.type=Image.Type.Filled;img.fillMethod=Image.FillMethod.Radial360;
            img.fillOrigin=(int)origem;img.fillClockwise=horario;img.fillAmount=0;img.color=cor;img.raycastTarget=false;
            return img;
        }
        Button CombatAction(RectTransform root, string name, Vector2 position, float size, string caption,
            HudSymbol symbol, Color accent, UnityEngine.Events.UnityAction action, bool round = false)
        {
            var button = RusticHudTheme.Button(root,name,new Vector2(1,0),position,Vector2.one*size,"",action);
            var surface = button.GetComponent<RoundedHudGraphic>();
            surface.radius = round ? size / 2 : 9;
            surface.border = 2;
            surface.borderColor = Color.Lerp(RusticHudTheme.Gold, accent, .26f);
            surface.color = new Color(.014f,.031f,.052f,.98f);
            surface.topColor = Color.Lerp(surface.color,accent,.32f);
            var inset = RusticHudTheme.Rect(button.transform,"Inlay",Vector2.one*.5f,Vector2.zero,Vector2.one*(size-8));
            var rim = RusticHudTheme.Panel(inset,new Color(.035f,.065f,.095f,.54f),round ? size/2-4 : 6);
            rim.borderColor = accent;
            rim.border = 1;
            RusticHudTheme.Icon(button.transform,symbol,Vector2.one*.5f,new Vector2(0,size*.11f),size*.49f).color = accent;
            var label = button.GetComponentInChildren<Text>();
            label.text = caption;
            label.fontStyle = FontStyle.Bold;
            label.fontSize = 11;
            label.rectTransform.anchoredPosition = new Vector2(0,-size*.27f);
            label.rectTransform.sizeDelta = new Vector2(size-5,18);
            label.transform.SetAsLastSibling();
            return button;
        }

        void BuildPcActions(RectTransform root)
        {
            var input = world.Hero.GetComponent<ArenaInput>();
            // Docked to the bottom edge and compact, so it covers as little of the world as possible.
            // Clean bar (decided with Fabricio): bar tab I/II, the 3 abilities, the Super and the dodge.
            // No attack button (the mouse attacks) and no F: "use" only shows up near something.
            var dock = RusticHudTheme.Rect(root,"CombatDock",new Vector2(.5f,0),new Vector2(0,-10),new Vector2(436,74)); // last 56 px: the potion pocket (Pocoes)
            RusticHudTheme.Panel(dock,RusticHudTheme.Ink,15).borderColor = RusticHudTheme.Gold;
            BuildSkillBar(dock,18);
            dodgeButton = CombatAction(dock,"RegionalDodge",new Vector2(-70,18),52,Teclas.Nome("esquiva"),HudSymbol.Dodge,new Color(.55f,.86f,1),input.RequestDodge);
            dodgeShade = Shade(dodgeButton,52,false); dodgeSize = 52;
            useButton = RusticHudTheme.Button(root,"Usar",new Vector2(.5f,0),new Vector2(0,96),new Vector2(320,40),"",world.Interact);
            useLabel = useButton.GetComponentInChildren<Text>(); useLabel.fontSize = 16;
            useButton.gameObject.SetActive(false);
        }

        Button attackMode;
        // 09/12/2026: the Super's picture fills its circle and follows the weapon in hand (Resources/HUD/Super/SUP_*.png).
        RawImage superArte; HeroEquipment equipamento; string superArteNome;
        void SuperArte()
        {
            if (attackMode == null) return;
            if (equipamento == null) equipamento = world.Hero != null ? world.Hero.GetComponentInChildren<HeroEquipment>() : null;
            if (equipamento == null) equipamento = FindFirstObjectByType<HeroEquipment>();
            var arma = equipamento != null ? equipamento.MainWeapon : null;
            string nome = arma == null ? "SUP_Padrao" : !string.IsNullOrEmpty(arma.itemId) && arma.itemId.StartsWith("netuno") ? "SUP_Touro"
                : !string.IsNullOrEmpty(arma.itemId) && arma.itemId.StartsWith("coracao") ? "SUP_Coracao"
                : arma.category == WeaponCategory.Sword ? "SUP_Espada" : arma.category == WeaponCategory.Staff ? "SUP_Cajado" : arma.category == WeaponCategory.Bow ? "SUP_Arco" : "SUP_Padrao";
            if (nome == superArteNome) return;
            var tex = Resources.Load<Texture2D>("HUD/Super/" + nome); if (tex == null) return;
            superArteNome = nome;
            if (superArte == null)
            {
                var r = RusticHudTheme.Rect(attackMode.transform, "ArteSuper", Vector2.one * .5f, Vector2.zero, Vector2.one * (buttonSize - 2));
                r.SetSiblingIndex(1); // over the button's background, under the recharge cover and the number
                superArte = r.gameObject.AddComponent<RawImage>(); superArte.raycastTarget = false;
                foreach (var hi in attackMode.GetComponentsInChildren<HudIcon>(true)) hi.enabled = false;
                var arte = attackMode.transform.Find("Arte"); if (arte != null) arte.gameObject.SetActive(false);
                var inlay = attackMode.transform.Find("Inlay"); if (inlay != null) inlay.gameObject.SetActive(false);
            }
            superArte.texture = tex;
        }
        void BuildSkillBar(RectTransform root,float height)
        {
            bool touch = UnityEngine.Device.Application.isMobilePlatform;
            float size = touch ? 68 : 52, step = touch ? 76 : 58, first = touch ? -286 : -318;
            // Phone (Fabricio chose "two arcs"): 1, 2, 3 curve around the attack button; Super and I/II low (left of 2, above 1), potion on top;
            // the dodge sits low, next to the attack. Positions are the buttons' lower-right corners.
            var arco = new[] { new Vector2(-177,104), new Vector2(-122,180), new Vector2(-33,205) };
            barTab = touch
                ? RusticHudTheme.Button(root,"TrocarBarra",new Vector2(1,0),new Vector2(-245,206),new Vector2(44,44),"I",() => Habilidades.Atual?.Trocar())
                : RusticHudTheme.Button(root,"TrocarBarra",new Vector2(1,0),new Vector2(-378,height),new Vector2(40,size),"I",() => Habilidades.Atual?.Trocar());
            if (touch) barTab.GetComponent<RoundedHudGraphic>().radius = 22;
            barTabLabel = barTab.GetComponentInChildren<Text>(); barTabLabel.fontSize = touch ? 20 : 17; barTabLabel.color = RusticHudTheme.Gold;
            for (int i = 0; i < skillButtons.Length; i++)
            {
                int slot = i;
                var symbol = i == 0 ? HudSymbol.SpellBolt : i == 1 ? HudSymbol.SpellBurst : HudSymbol.SpellPrison;
                Color accent = i == 0 ? new Color(.26f,.83f,1) : i == 1 ? new Color(.48f,.58f,1) : new Color(.79f,.51f,1);
                skillButtons[i] = CombatAction(root,"SkillSlot"+(i+1),touch ? arco[i] : new Vector2(first+step*i,height),size,"",symbol,accent,() => CastRegionalSkill(slot),touch);
                skillLabels[i] = skillButtons[i].GetComponentInChildren<Text>();
                skillArt[i] = Art(skillButtons[i],size,touch); skillSymbols[i] = skillButtons[i].GetComponentInChildren<HudIcon>();
                skillShades[i] = Shade(skillButtons[i],size,touch);
                SegurarParaVer.Em(skillButtons[i],() => Habilidades.Atual != null ? Habilidades.Atual.DicaDoSlot(slot) : "");
            }
            buttonSize = size;
            attackMode = CombatAction(root,"Super",touch ? new Vector2(-176,241) : new Vector2(-132,height),size,"SUPER",HudSymbol.Fury,RusticHudTheme.Gold,world.Hero.GetComponent<ArenaInput>().RequestSuper,true);
            superShade = Shade(attackMode,size,true);
            SuperPronto.Em(attackMode,() => { var c = world.Hero != null ? world.Hero.GetComponent<HeroCombat>() : null; return c != null && c.CanUseWeapon && c.SuperReady; });
            SegurarParaVer.Em(attackMode,() => "SUPER\nGolpe especial forte.\nEnche 1% a cada acerto e com esquivas perfeitas.\nDepois de 10 segundos fora de combate, esvazia 5% por segundo.");
        }

        // Dark cover over a button that drains from the top while it recharges (with the seconds on the label).
        Button useButton, dodgeButton, barTab; Text useLabel, barTabLabel;
        readonly RectTransform[] skillShades = new RectTransform[3]; readonly float[] skillMax = new float[3];
        readonly Image[] skillArt = new Image[3]; readonly HudIcon[] skillSymbols = new HudIcon[3];
        // The ability's picture inside the button (rounded like the button).
        static Image Art(Button button, float size, bool round)
        {
            var mask = RusticHudTheme.Rect(button.transform,"Arte",Vector2.one*.5f,Vector2.zero,Vector2.one*(size-8));
            var shape = mask.gameObject.AddComponent<RoundedHudGraphic>(); shape.radius = round ? (size-8)/2 : 6; shape.border = 0; shape.raycastTarget = false;
            mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var art = RusticHudTheme.Rect(mask,"Imagem",Vector2.one*.5f,Vector2.zero,Vector2.one*(size-8));
            var image = art.gameObject.AddComponent<Image>(); image.raycastTarget = false; image.preserveAspect = true;
            mask.gameObject.SetActive(false);
            return image;
        }
        RectTransform superShade, dodgeShade; float buttonSize = 52, dodgeSize = 52, dodgeMax;
        static RectTransform Shade(Button button, float size, bool round)
        {
            var shade = RusticHudTheme.Rect(button.transform,"Recarga",new Vector2(.5f,0),new Vector2(0,3),new Vector2(size-6,0));
            shade.anchorMin = new Vector2(0,0); shade.anchorMax = new Vector2(1,0); shade.pivot = new Vector2(.5f,0);
            var g = shade.gameObject.AddComponent<RoundedHudGraphic>(); g.color = new Color(0,0,0,.62f); g.border = 0; g.radius = round ? size/2-3 : 7; g.raycastTarget = false;
            button.GetComponentInChildren<Text>().transform.SetAsLastSibling();
            return shade;
        }
        static void SetShade(RectTransform shade, float size, float fraction)
        {
            if (shade == null) return;
            shade.sizeDelta = new Vector2(-6,(size-6)*Mathf.Clamp01(fraction)); shade.anchoredPosition = new Vector2(0,3);
        }

        RectTransform touchSafeArea;
        Rect lastTouchSafeArea;
        Vector2Int lastTouchResolution;
        void RefreshTouchSafeArea()
        {
            if (touchSafeArea == null) return;
            var resolution = new Vector2Int(Screen.width, Screen.height);
            var area = Screen.safeArea;
            if (resolution == lastTouchResolution && area == lastTouchSafeArea) return;
            lastTouchResolution = resolution;
            lastTouchSafeArea = area;
            touchSafeArea.anchorMin = new Vector2(area.xMin / resolution.x, area.yMin / resolution.y);
            touchSafeArea.anchorMax = new Vector2(area.xMax / resolution.x, area.yMax / resolution.y);
            touchSafeArea.offsetMin = touchSafeArea.offsetMax = Vector2.zero;
        }

        void BuildTouchControls(RectTransform root)
        {
            touchSafeArea = RusticHudTheme.Rect(root,"TouchSafeArea",Vector2.zero,Vector2.zero,Vector2.zero);
            RefreshTouchSafeArea();
            var input=world.Hero.GetComponent<ArenaInput>();var stick=RusticHudTheme.Rect(touchSafeArea,"RegionalStick",Vector2.zero,new Vector2(116,133),new Vector2(160,160));stick.pivot=Vector2.one*.5f;
            var ring=stick.gameObject.AddComponent<RoundedHudGraphic>();ring.color=new Color(.12f,.19f,.16f,.65f);ring.radius=80;
            var thumb=RusticHudTheme.Rect(stick,"Thumb",Vector2.one*.5f,Vector2.zero,new Vector2(52,52));var cap=thumb.gameObject.AddComponent<RoundedHudGraphic>();cap.color=RusticHudTheme.Gold;cap.radius=26;cap.raycastTarget=false;
            stick.gameObject.AddComponent<TouchMoveStick>().Configure(input,thumb);
            CombatAction(touchSafeArea,"RegionalAttack",new Vector2(-22,46),112,"ATAQUE",HudSymbol.Sword,RusticHudTheme.Gold,() => { },true).gameObject.AddComponent<HoldAttackButton>().Configure(input);
            dodgeButton = CombatAction(touchSafeArea,"RegionalDodge",new Vector2(-164,8),78,"ESQUIVA",HudSymbol.Dodge,new Color(.55f,.86f,1),input.RequestDodge,true); dodgeShade = Shade(dodgeButton,78,true); dodgeSize = 78;
            // USAR only shows up near something to use.
            useButton = CombatAction(touchSafeArea,"RegionalInteract",new Vector2(-262,20),74,"USAR",HudSymbol.Interact,RusticHudTheme.Gold,world.Interact,true);
            useButton.gameObject.SetActive(false);
            BuildSkillBar(touchSafeArea,172);
            movementMode.gameObject.SetActive(false);
            controlHint.gameObject.SetActive(false);
            foreach(string name in new[]{"Controls","Scope","MapLegend"}){var label=root.Find(name);if(label!=null)label.gameObject.SetActive(false);}
            var prompt=(RectTransform)hint.transform;prompt.anchorMin=prompt.anchorMax=prompt.pivot=new Vector2(.5f,0);prompt.anchoredPosition=new Vector2(0,84);
        }
        // First word of the ability's name, short enough for the button.
        static string Short(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            var word = name.Split(' ')[0].ToUpperInvariant();
            return word.Length > 7 ? word.Substring(0, 7) : word;
        }
        void CastRegionalSkill(int slot)
        {
            var input = world.Hero.GetComponent<ArenaInput>();
            if (input.CombatBlocked) return;
            var combat = world.Hero.GetComponent<HeroCombat>();
            var desk = input.Desktop;
            if (desk != null) desk.AimAtPointer = true;
            bool cast = combat.TryRegionalSkill(slot);
            if (desk != null) desk.AimAtPointer = false;
            if (cast) { desk?.PararAuto(); desk?.StopForAbility(); }
        }

        void OnWeaponMode(InputAction.CallbackContext _)
        {
            if (!world.Hero.Health.IsAlive || world.Hero.GetComponent<ArenaInput>().CombatBlocked) return;
            world.Hero.GetComponent<HeroCombat>().ToggleWeaponMode();
        }

        void OnInteract(InputAction.CallbackContext _){if((journalPanel==null||!journalPanel.activeSelf)&&!world.Hero.GetComponent<ArenaInput>().CombatBlocked)world.Interact();}
        // The hero's parts, looked up once per hero (02/12/2026: this Update runs every frame on the phone).
        Component heroiCacheado; HeroCombat HeroiCombate; PlayerMotor HeroiMotor; HeroPresentation HeroiVisual; ArenaInput HeroiEntrada;
        void CacheDoHeroi()
        {
            if (world.Hero == heroiCacheado && HeroiCombate != null) return;
            heroiCacheado = world.Hero;
            HeroiCombate = world.Hero.GetComponent<HeroCombat>(); HeroiMotor = world.Hero.GetComponent<PlayerMotor>();
            HeroiVisual = world.Hero.GetComponent<HeroPresentation>(); HeroiEntrada = world.Hero.GetComponent<ArenaInput>();
        }
        void Update()
        {
            RefreshTouchSafeArea();
            CacheDoHeroi();
            if (mountCaption != null) mountCaption.text = world.Chamando ? "CHAMANDO " + Mathf.RoundToInt(world.ChamandoProgresso * 100) + "%" : (world.IsMounted ? "DESCER" : "MONTAR") + (UnityEngine.Device.Application.isMobilePlatform ? "" : " · " + Teclas.Nome("montar"));
            var combat=HeroiCombate;
            if (attackMode != null)
            {
                // The Super is the heavy blow: it charges by hitting enemies and is released with Q or this button.
                attackMode.interactable = combat.CanUseWeapon && combat.SuperReady;
                attackMode.GetComponentInChildren<Text>().text = combat.SuperReady ? (UnityEngine.Device.Application.isMobilePlatform ? "SUPER" : "") : Mathf.RoundToInt(combat.SuperProgress * 100) + "%";
                SetShade(superShade, buttonSize, combat.CanUseWeapon ? 1 - combat.SuperProgress : 1);
                SuperArte();
                if (barTabLabel != null) barTabLabel.text = Habilidades.Atual != null && Habilidades.Atual.BarraAtiva == 1 ? "II" : "I";
                for (int i = 0; i < skillButtons.Length; i++)
                {
                    bool unlocked = combat.RegionalSkillUnlocked(i);
                    float remaining = combat.RegionalSkillCooldown(i);
                    skillButtons[i].interactable = unlocked && remaining <= 0 && world.Hero.Health.IsAlive;
                    var learned = combat.RegionalSkill(i);
                    string role = learned != null ? Short(learned.displayName) : (i == 0 ? "ALVO" : i == 1 ? "ÁREA" : "CTRL");
                    var picture = IconesDeHabilidade.De(learned);
                    if (skillArt[i] != null)
                    {
                        skillArt[i].sprite = picture; skillArt[i].transform.parent.gameObject.SetActive(picture != null);
                        // The ability's rarity in the frame of the button (03/12/2026).
                        var frame = skillButtons[i].GetComponent<RoundedHudGraphic>();
                        if (frame != null && learned != null) { var rc = HabilidadesReais.CorDaRaridade(learned.scriptId); if (frame.borderColor != rc) { frame.borderColor = rc; frame.border = 2.5f; frame.SetVerticesDirty(); } }
                        if (skillSymbols[i] != null) skillSymbols[i].enabled = picture == null;
                    }
                    // With a picture: only the key (or the seconds left). Without: key and short name.
                    skillLabels[i].text = !unlocked ? "—" : remaining > 0 ? Mathf.CeilToInt(remaining)+"s" : picture != null ? (i+1).ToString() : (i+1)+" · "+role;
                    skillMax[i] = remaining <= 0 ? 0 : Mathf.Max(skillMax[i], remaining);
                    SetShade(skillShades[i], buttonSize, !unlocked ? 1 : skillMax[i] > 0 ? remaining / skillMax[i] : 0);
                }
                if (dodgeButton != null)
                {
                    var motor = HeroiMotor; float wait = motor.DodgeCooldownRemaining;
                    dodgeMax = wait <= 0 ? 0 : Mathf.Max(dodgeMax, wait);
                    var folego = EnergiaInterior.Of(world.Hero);
                    bool tired = folego.Current + .01f < folego.dodgeCost * folego.DodgeMultiplier;
                    SetShade(dodgeShade, dodgeSize, tired ? 1 : dodgeMax > 0 ? wait / dodgeMax : 0);
                }
            }
            poll-=Time.unscaledDeltaTime;if(poll>0)return;poll=.1f;
            NivelSubiu();
            RefreshArea();
            movementMode.GetComponentInChildren<Text>().text="CONTROLES · AJUDA";
            controlHint.text=UnityEngine.Device.Application.isMobilePlatform?"Joystick: mover · ataque: mira automática\nInteragir: conversar e investigar":"Chão: andar · alvo: atacar sem perseguir\nShift + ataque: disparar parado sem alvo";
            var hero=world.Hero;string heroTitle=AccountService.Genders[Mathf.Clamp(AccountService.Character!=null?AccountService.Character.gender:0,0,1)];
            var bolsa=world.GetComponent<RegionalInventory>();var perfil=bolsa!=null&&bolsa.Service!=null?bolsa.Service.Profile:null;
            int nivel=perfil!=null&&bolsa.Catalog!=null?ProgressionStats.Level(perfil.experience,bolsa.Catalog.maximumLevel):1;
            life.text=string.IsNullOrEmpty(CampaignHome.CharacterName)?heroTitle:CampaignHome.CharacterName;nivelTexto.text="Nv "+nivel;if(nivelRect!=null)nivelRect.anchoredPosition=new Vector2(textoX+Mathf.Min(life.preferredWidth,190*Anel/150f)+10,nivelRect.anchoredPosition.y);
            var energia=EnergiaInterior.Of(hero);
            healthCaption.text="<color=#FF8A7A>Vida</color> "+hero.Health.Current+" / "+hero.Health.Maximum+"  ·  <color=#6FD8E8>"+EnergiaInterior.Nome+"</color> "+Mathf.FloorToInt(energia.Current);
            vidaArco.fillAmount=.939f*hero.Health.Current/Mathf.Max(1,hero.Health.Maximum);
            folegoArco.fillAmount=.5f*energia.Fraction;
            energyImage.color=Time.time-energia.LastFail<.45f?new Color(.95f,.25f,.2f):new Color(.2f,.75f,.85f);
            float focus=HeroiCombate.SuperProgress;superArco.fillAmount=.35f*focus;superArco.color=focus>=1?Color.Lerp(new Color(.62f,.36f,.92f),Color.white,.35f+.35f*Mathf.Sin(Time.time*6)):new Color(.62f,.36f,.92f);
            if(perfil!=null)
            {
                if(cristaisTexto!=null){moedasTexto.text=perfil.coins.ToString("N0");cristaisTexto.text=perfil.cristais.ToString("N0");if(ambarTexto!=null)ambarTexto.text=Mercado.Atual!=null&&Mercado.Atual.Conectado?Mercado.Atual.Ambar.ToString("N0"):"—";}else moedasTexto.text="<color=#F2C24E>●</color> "+perfil.coins.ToString("N0")+"     <color=#8FD3F2>◆</color> "+perfil.cristais.ToString("N0");
                int maximo=bolsa.Catalog!=null?bolsa.Catalog.maximumLevel:30;
                bool topo=nivel>=maximo;int dentro=ProgressionStats.ExperienceInLevel(perfil.experience,maximo),precisa=ProgressionStats.RequiredExperience(nivel);
                float k=topo?1:Mathf.Clamp01((float)dentro/Mathf.Max(1,precisa));
                xpFill.sizeDelta=new Vector2((xpLargura-2)*k,6);xpTexto.text=topo?"Nível máximo":"XP "+dentro+" / "+precisa;
            }
            portrait.Refresh(HeroiVisual,world.GetComponent<RegionalInventory>()?.Service?.Profile??previewProfile,hero.Current.heroId);
            // New places of the world (sketches): just the name and what to do there, no old challenge portal.
            if(AreasDoMundo.Selvagem(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name))objective.text=world.Definition.displayName.ToUpperInvariant()+"\nExplore. Siga as setas no chão para os lugares vizinhos.";
            else objective.text=world.Definition.displayName.ToUpperInvariant()+"\nPatrulhas derrotadas: "+world.ClearedCount+" / "+world.Definition.camps.Length+"\n"+(world.PortalReady?(world.IsCatacombInstance?"Escolha suas duas cartas.":"O portal dos desafios está aberto."):(world.IsCatacombInstance?"Derrote os dois inimigos da sala.":"Derrote a primeira patrulha de cada local."));
            var navigationNotice=HeroiEntrada.Desktop?.Notice;hint.text=string.IsNullOrEmpty(navigationNotice)?world.InteractionHint:navigationNotice;death.SetActive(!hero.Health.IsAlive);
            if(world.Journey!=null){objective.text=world.Journey.Definition.title.ToUpperInvariant()+"\n"+world.Journey.Objective;hint.text=string.IsNullOrEmpty(world.Journey.Hint)?world.InteractionHint:world.Journey.Hint;}
            FitStory(town!=null?town.CurrentNotice:Historia.Objetivo);
            if(town!=null){hint.text=town.Hint;bool established=world.Journey!=null&&world.Journey.Accepted;mapPanel.SetActive(false);mapLegend.SetActive(false);desktopLegend.SetActive(false);} if(world.Journey!=null){objective.transform.parent.gameObject.SetActive(false);desktopLegend.SetActive(false);RefreshJournal();}
            if(town==null){var perto=WorldClickTarget.MaisPerto(world.Hero.transform);hint.text=perto!=null?"F · "+perto.Label:world.Journey==null?(world.InteractionHint??""):hint.text;}
            if(world.GoldFeedback!=null)hint.text=world.GoldFeedback;
            if(UnityEngine.Device.Application.isMobilePlatform)hint.text=hint.text.Replace("F · ","INTERAGIR · ");
            // The "use" button only shows up when there is something to use nearby.
            if(useButton!=null)
            {
                bool near=hint.text.StartsWith("F · ")||hint.text.StartsWith("INTERAGIR · ");
                useButton.gameObject.SetActive(near&&!HeroiEntrada.CombatBlocked);
                if(near&&useLabel!=null){useLabel.text=hint.text;hint.text="";}
            }
        }
        void LateUpdate()
        {
            UpdateDamageNumbers();
            UpdateHoverLabel();
            if (UnityEngine.Device.Application.isMobilePlatform && Touchscreen.current is Touchscreen screen)
            {
                var finger = screen.primaryTouch;
                if (finger.press.wasReleasedThisFrame &&
                    !world.Hero.GetComponent<ArenaInput>().CombatBlocked &&
                    (finger.position.ReadValue()-finger.startPosition.ReadValue()).sqrMagnitude < 25*25 &&
                    (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(finger.touchId.ReadValue())))
                    world.TryTouchGold(finger.position.ReadValue());
            }
        }

        RectTransform hoverRoot, hoverBox;
        Text hoverText;
        void BuildHoverLabel(RectTransform root)
        {
            hoverRoot = root;
            hoverBox = RusticHudTheme.Rect(root,"HoveredWorldItem",Vector2.one*.5f,Vector2.zero,new Vector2(240,38));
            RusticHudTheme.Panel(hoverBox,RusticHudTheme.Ink,12);
            hoverText = RusticHudTheme.Label(hoverBox,"Name",Vector2.one*.5f,Vector2.zero,new Vector2(222,34),"",17,TextAnchor.MiddleCenter);
            hoverText.color = RusticHudTheme.Gold;
            hoverBox.gameObject.SetActive(false);
        }

        void UpdateHoverLabel()
        {
            if (hoverBox == null) return;
            var input = world.Hero.GetComponent<ArenaInput>();
            var target = input.Desktop?.HoveredInteraction;
            // Only people and things show their name by the mouse; enemies go to the top of the screen (AlvoNoTopo).
            string title = target != null && target.isActiveAndEnabled ? target.HoverLabel ?? target.Label : null;
            bool visible = !input.CombatBlocked && !string.IsNullOrEmpty(title);
            hoverBox.gameObject.SetActive(visible);
            if (!visible) return;
            hoverText.text = title;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hoverRoot,input.PointerPosition,null,out var cursor);
            var bounds = hoverRoot.rect;
            hoverBox.anchoredPosition = new Vector2(
                Mathf.Clamp(cursor.x,bounds.xMin+124,bounds.xMax-124)-bounds.center.x,
                Mathf.Clamp(cursor.y+37,bounds.yMin+23,bounds.yMax-23)-bounds.center.y);
        }

        const float DamageLifetime = .92f;
        sealed class DamagePopup
        {
            public Text Text;
            public Health Victim;
            public bool CrystalMarker, Critical;
            public EstrelaDeCritico Star;
            public Vector3 Position;
            public float Big = 1;
            public float Age, Drift;
            public Color Tint;
        }
        DamagePopup[] damagePopups;
        RectTransform damageLayer;
        Camera damageCamera;
        int nextPopup;

        void BuildDamageNumbers(RectTransform root)
        {
            damageLayer = RusticHudTheme.Rect(root,"DamageNumbers",Vector2.zero,Vector2.zero,Vector2.zero);
            damageLayer.anchorMax = Vector2.one;
            damageLayer.offsetMin = damageLayer.offsetMax = Vector2.zero;
            damageLayer.SetAsFirstSibling();
            damageCamera = Camera.main;
            damagePopups = new DamagePopup[24];
            for (int i=0;i<damagePopups.Length;i++)
            {
                // The jagged burst of a critical sits behind its number (created first, so it is drawn under it).
                var star = new GameObject("Estrela", typeof(RectTransform)).AddComponent<EstrelaDeCritico>();
                star.rectTransform.SetParent(damageLayer, false); star.rectTransform.sizeDelta = new Vector2(190, 150);
                star.gameObject.SetActive(false);
                var label = RusticHudTheme.Label(damageLayer,"Damage",Vector2.zero,Vector2.zero,new Vector2(165,52),"",25,TextAnchor.MiddleCenter);
                label.rectTransform.pivot = Vector2.one * .5f;
                label.fontStyle = FontStyle.Bold;
                var outline = label.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0,0,0,.9f);
                outline.effectDistance = new Vector2(2,-2);
                label.gameObject.SetActive(false);
                damagePopups[i] = new DamagePopup { Text = label, Star = star, Age = DamageLifetime };
            }
            Health.DamageTaken += ShowDamage;
            Health.CrystalShattered += ShowShatter;
            Health.CrystalApplied += ShowCrystal;
        }

        void ShowDamage(Health victim, int amount, bool critical)
        {
            bool incoming = victim == world.Hero.Health;
            if (!incoming && victim.Faction != CombatFaction.Enemy && victim.Faction != CombatFaction.Training) return;
            if (amount <= 0 || damageCamera == null) return;
            var popup = damagePopups[nextPopup];
            nextPopup = (nextPopup + 1) % damagePopups.Length;
            popup.Victim = victim;
            popup.CrystalMarker = false;
            popup.Position = victim.transform.position + Vector3.up * (incoming ? 2f : 1.55f);
            popup.Age = 0;
            popup.Drift = (nextPopup % 5 - 2) * 15;
            popup.Tint = incoming ? new Color(1,.32f,.32f) : critical ? new Color(1,.8f,.24f) : RusticHudTheme.Parchment;
            bool periodic = victim.PeriodicDamageLabel != null;
            popup.Critical = critical && !incoming;
            if (popup.Critical) { ShowCritical(popup, victim, amount); return; }
            popup.Big = 1;
            popup.Text.rectTransform.sizeDelta = new Vector2(periodic ? 225 : 165,52);
            popup.Text.fontSize = periodic ? 17 : 24;
            popup.Text.text = (incoming ? "−" : "") + amount + (victim.PeriodicDamageLabel != null ? "  " + victim.PeriodicDamageLabel : "");
        }

        // Critical hits (Fabricio, 30/11: "o crítico tem que ser muito satisfatório"): a big golden number that bursts
        // in and settles, "CRÍTICO!" over it, a burst of sparks on the enemy, a short shake, a tiny freeze of the blow
        // and a louder sound. Crits in a row grow a little each time (up to 5 in a row).
        float lastCritical; int criticalStreak;
        void ShowCritical(DamagePopup popup, Health victim, int amount)
        {
            criticalStreak = Time.unscaledTime - lastCritical < 1.2f ? Mathf.Min(criticalStreak + 1, 5) : 1;
            lastCritical = Time.unscaledTime;
            popup.Big = 1 + (criticalStreak - 1) * .12f;
            popup.Position = victim.transform.position + Vector3.up * 1.9f;
            popup.Drift = (nextPopup % 3 - 1) * 8;
            popup.Text.rectTransform.sizeDelta = new Vector2(300, 110);
            popup.Text.fontSize = Mathf.RoundToInt(44 * popup.Big);
            popup.Star.Sortear(); popup.Star.rectTransform.localEulerAngles = new Vector3(0, 0, Random.Range(0f, 360f));
            popup.Text.text = "<size=" + Mathf.RoundToInt(18 * popup.Big) + ">CRÍTICO!" + (criticalStreak > 1 ? " ×" + criticalStreak : "") + "</size>\n" + amount;
            var near = world.Hero != null ? (world.Hero.transform.position - victim.transform.position).sqrMagnitude : 0;
            if (near > 20 * 20) return; // someone else's crit far away: just the number
            EfeitosDeHabilidade.Explosao(victim.transform.position + Vector3.up * 1.1f, .55f, new Color(1f, .78f, .25f), 16);
            // No pause of time here (02/12/2026): the game is online, stopping the clock would stop everyone.
            EfeitosDeHabilidade.Tremer(.22f + .05f * criticalStreak);
        }

        void ShowCrystal(Health victim)
        {
            if (damageCamera == null) return;
            foreach (var existing in damagePopups)
                if (existing.CrystalMarker && existing.Victim == victim && existing.Age < DamageLifetime) return;
            var popup = damagePopups[nextPopup];
            nextPopup = (nextPopup + 1) % damagePopups.Length;
            popup.Victim = victim;
            popup.CrystalMarker = true;
            popup.Critical = false; popup.Big = 1;
            popup.Age = 0;
            popup.Drift = 0;
            popup.Tint = new Color(.56f,.9f,1f);
            popup.Text.fontSize = 17;
            popup.Text.text = "◆ CRISTALIZADO";
            popup.Text.rectTransform.sizeDelta = new Vector2(180,36);
        }

        void ShowShatter(Health victim)
        {
            var popup = damagePopups[(nextPopup + damagePopups.Length - 1) % damagePopups.Length];
            if (popup.Victim != victim || popup.Age != 0) return;
            popup.Tint = new Color(.56f,.9f,1f);
            popup.Text.fontSize = 21;
            popup.Text.text += "\nESTILHAÇO PRISMÁTICO";
            popup.Text.rectTransform.sizeDelta = new Vector2(270,62);
        }

        void UpdateDamageNumbers()
        {
            if (damageCamera == null || damagePopups == null) return;
            foreach (var popup in damagePopups)
            {
                if (popup.Age >= DamageLifetime) continue;
                if (popup.CrystalMarker)
                {
                    if (popup.Victim == null || !popup.Victim.isActiveAndEnabled || !popup.Victim.IsCrystallized)
                    {
                        popup.Age = DamageLifetime;
                        popup.Text.gameObject.SetActive(false);
                        continue;
                    }
                    popup.Position = popup.Victim.transform.position + Vector3.up * 2.3f;
                }
                else popup.Age += Time.unscaledDeltaTime * (popup.Critical ? .7f : 1);
                Vector3 view = damageCamera.WorldToViewportPoint(popup.Position);
                bool visible = popup.Age < DamageLifetime && view.z > 0 && view.x > 0 && view.x < 1 && view.y > 0 && view.y < 1;
                popup.Text.gameObject.SetActive(visible);
                popup.Star.gameObject.SetActive(visible && popup.Critical);
                if (!visible) continue;
                float t = popup.Age / DamageLifetime;
                var rect = popup.Text.rectTransform;
                rect.anchoredPosition = Vector2.Scale(new Vector2(view.x,view.y),damageLayer.rect.size)
                    + new Vector2(popup.Drift * (.65f + t),42f * t);
                if (popup.Critical)
                {
                    // Bursts in big (×2.3), snaps to a little under its size, settles; trembles while it lands.
                    float k = Mathf.Clamp01(t / .14f);
                    float scale = k < 1 ? Mathf.Lerp(2.3f, .92f, k * k) : Mathf.Lerp(.92f, 1f, Mathf.Clamp01((t - .14f) / .1f));
                    rect.localScale = Vector3.one * scale;
                    if (t < .2f) rect.anchoredPosition += Random.insideUnitCircle * 5f * (1 - t / .2f);
                    Color hot = t < .07f ? Color.white : popup.Tint;
                    hot.a = 1 - Mathf.InverseLerp(.7f, 1, t);
                    popup.Text.color = hot;
                    // The burst: snaps open bigger than the number, then shrinks and fades fast (a sting, not a decoration).
                    var star = popup.Star.rectTransform;
                    star.anchoredPosition = rect.anchoredPosition + new Vector2(0, -12);
                    float open = Mathf.Clamp01(t / .08f);
                    star.localScale = Vector3.one * popup.Big * (t < .08f ? Mathf.Lerp(.4f, 1.35f, open) : Mathf.Lerp(1.35f, .9f, Mathf.Clamp01((t - .08f) / .3f)));
                    star.localEulerAngles += new Vector3(0, 0, 40f * Time.unscaledDeltaTime);
                    popup.Star.color = new Color(1, 1, 1, 1 - Mathf.InverseLerp(.35f, .75f, t));
                    continue;
                }
                float punch = Mathf.Sin(Mathf.Clamp01(t * 5f) * Mathf.PI) * .28f;
                rect.localScale = Vector3.one * (1 + punch);
                Color color = popup.Tint;
                color.a = 1 - Mathf.InverseLerp(.56f,1,t);
                popup.Text.color = color;
            }
        }

        void OnDestroy(){mountKey?.Dispose();weaponModeKey?.Dispose();foreach(var key in skillKeys)key?.Dispose();Health.DamageTaken-=ShowDamage;Health.CrystalShattered-=ShowShatter;Health.CrystalApplied-=ShowCrystal;if(interact!=null){interact.performed-=OnInteract;interact.Dispose();}if(world!=null&&world.Hero!=null)world.Hero.GetComponent<ArenaInput>().PointerBlocked=null;}
    }
    public sealed class RegionalMap:MaskableGraphic
    {
        RegionalWorld world;float poll;public void Configure(RegionalWorld value){world=value;raycastTarget=false;}
        void Update(){poll-=Time.unscaledDeltaTime;if(poll<=0){poll=.15f;SetVerticesDirty();}}
        Vector2 Point(Vector3 p){var b=world.Definition.bounds;return new Vector2((p.x-b.min.x)/b.size.x,(p.z-b.min.z)/b.size.z)*rectTransform.rect.size+rectTransform.rect.min;}
        void Dot(VertexHelper vh,Vector3 point,Color tint,float size){Vector2 p=Point(point);int n=vh.currentVertCount;vh.AddVert(p+new Vector2(-size,-size),tint,Vector2.zero);vh.AddVert(p+new Vector2(-size,size),tint,Vector2.zero);vh.AddVert(p+new Vector2(size,size),tint,Vector2.zero);vh.AddVert(p+new Vector2(size,-size),tint,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
        void Path(VertexHelper vh,Vector3 a,Vector3 b)
        {Vector2 start=Point(a),end=Point(b),delta=end-start;var side=new Vector2(-delta.y,delta.x).normalized*.8f;int n=vh.currentVertCount;var tint=new Color(.65f,.53f,.3f,.8f);vh.AddVert(start-side,tint,Vector2.zero);vh.AddVert(start+side,tint,Vector2.zero);vh.AddVert(end+side,tint,Vector2.zero);vh.AddVert(end-side,tint,Vector2.zero);vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);}
        void DrawQuestMarkers(VertexHelper vh)
        {
            var journey = world.Journey;
            if (journey == null || !journey.Accepted || journey.Completed) return;
            foreach (var point in journey.Definition.points)
            {
                if (journey.ClueCount >= journey.Definition.requiredClues)
                {
                    if (point.interaction == RegionalInteraction.Artificer)
                        Dot(vh, point.position, RusticHudTheme.Gold, 7);
                }
                else if (point.interaction == RegionalInteraction.Clue && world.Definition.regionId == "costa-ato1" && !journey.HasClue(point.clue))
                    Dot(vh, point.position, RusticHudTheme.Gold, 7);
            }
        }
        protected override void OnPopulateMesh(VertexHelper vh){vh.Clear();if(world==null)return;if(world.Definition.connections!=null&&world.Definition.connections.Length>0){foreach(var edge in world.Definition.connections)Path(vh,edge.from,edge.to);}else for(int i=1;i<world.Definition.route.Length;i++)Path(vh,world.Definition.route[i-1],world.Definition.route[i]);Dot(vh,world.Definition.refuge,Color.green,4);for(int i=0;i<world.Definition.camps.Length;i++)Dot(vh,world.Definition.camps[i].center,world.IsCampCleared(i)?Color.gray:new Color(1,.4f,.2f),4);if(world.Definition.landmarks!=null)foreach(var mark in world.Definition.landmarks)Dot(vh,mark.position,mark.color,3);DrawQuestMarkers(vh);Dot(vh,world.Definition.portal,Color.cyan,4);Dot(vh,world.Hero.transform.position,Color.white,3);}
    }
    // Lines up its buttons side by side every frame (VOLTAR makes the MONTAR block wider when it arrives).
    public sealed class FileiraDeAcoes : MonoBehaviour
    {
        const float Altura = 54, Espaco = 8;
        readonly System.Collections.Generic.List<RectTransform> itens = new System.Collections.Generic.List<RectTransform>();
        public void Add(RectTransform item) { item.anchorMin = item.anchorMax = item.pivot = Vector2.zero; itens.Add(item); }
        void LateUpdate()
        {
            float x = 0;
            foreach (var item in itens)
            {
                if (item == null || !item.gameObject.activeSelf) continue;
                item.anchoredPosition = new Vector2(x, (Altura - item.sizeDelta.y) * .5f);
                x += item.sizeDelta.x + Espaco;
            }
            var self = (RectTransform)transform;
            float largura = Mathf.Max(0, x - Espaco);
            if (!Mathf.Approximately(self.sizeDelta.x, largura)) self.sizeDelta = new Vector2(largura, Altura);
        }
    }
}
