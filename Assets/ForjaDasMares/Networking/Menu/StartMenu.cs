using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // First scene of the game: enters the account automatically, creates the character when there is none,
    // then shows the main menu. Everything is built in code, so the scene only holds this component.
    public sealed class StartMenu : MonoBehaviour
    {
        public const string FirstGameScene = "RefugioUltimoSino";
        const string VolumeKey = "CampaignMasterVolume";
        public const string TestCreationKey = "ForjaTestarCriacao";

        GameObject loading, creation, menu, options, confirmDelete, accounts;
        RectTransform accountList;
        Text creationError, lookLabel, characterLabel, accountLabel, volumeLabel;
        InputField nameField;
        readonly Button[] genderButtons = new Button[2];
        int chosenLook = 2, chosenGender;
        // 3D preview of the character: its own camera draws into a picture shown on the menu.
        const int PreviewLayer = 31;
        Camera previewCamera; RenderTexture previewTexture; Transform previewStage; RawImage previewImage;
        readonly GameObject[] previewModels = new GameObject[2];
        float previewYaw, previewZoom = 1; float pinchStart = -1, pinchZoom = 1;
        bool travelling;

        void Awake()
        {
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, .8f));
            if (Camera.main == null)
            {
                var cameraObject = new GameObject("MenuCamera", typeof(Camera), typeof(AudioListener));
                cameraObject.tag = "MainCamera";
                var view = cameraObject.GetComponent<Camera>();
                view.clearFlags = CameraClearFlags.SolidColor;
                view.backgroundColor = new Color(.02f, .04f, .06f);
            }
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Camera.main.cullingMask &= ~(1 << PreviewLayer);
            TrilhaSonora.Tocar("Tema"); // the game's theme on the title screen
            BuildInterface();
        }

        IEnumerator Start()
        {
            Show(loading);
            yield return null;
            AccountService.SignIn();
            yield return new WaitForSecondsRealtime(.6f);
            // Test from the editor (menu Forja/Personagem/Testar tela de criação): open creation even with a character.
            bool test = PlayerPrefs.GetInt(TestCreationKey, 0) == 1;
            if (test) { PlayerPrefs.DeleteKey(TestCreationKey); PlayerPrefs.Save(); }
            if (AccountService.HasCharacter && !test) OpenMenu(); else OpenCreation();
        }

        void BuildInterface()
        {
            var canvasObject = new GameObject("MenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = .5f;
            var root = (RectTransform)canvasObject.transform;
            // 08/12/2026 (Fabricio chose "Menu A"): the game itself behind (a capture of the Refúgio's Raiz-Mãe,
            // Resources/MenuArt/FundoRaizheim — F12 in the Editor saves a new one), warm dark on the left for the buttons,
            // the Raizheim logo, wooden buttons with gold rims.
            if (Resources.Load<Texture2D>(Fundo) != null) MenuArtwork.Fill(root, "Fundo", Fundo, new Color(.92f, .88f, .82f));
            else Cheio(root, "Fundo", Entardecer());
            Cheio(root, "Sombra", Lateral());

            loading = Page(root, "Carregando", false);
            Logo(loading.transform, new Vector2(.5f, .5f), new Vector2(0, 40), 520);
            Label(loading, "Carregando...", 0, 560, 1280, 50, 22, TextAnchor.MiddleCenter).color = RusticHudTheme.Gold;

            BuildPreview(root);
            BuildCreation(root);
            BuildMenu(root);
            BuildOptions(root);
            BuildConfirmDelete(root);
            BuildAccounts(root);
            // every other button of the menu pages in wood too, and the letters of the game (when the fonts are in)
            foreach (var b in root.GetComponentsInChildren<Button>(true)) if (b.GetComponent<Madeirado>() == null) Madeira(b, 0);
            Letras(root);
        }

        // ---------- the Raizheim look (08/12/2026) ----------
        const string Fundo = "MenuArt/FundoRaizheim";
        sealed class Madeirado : MonoBehaviour { }
        static readonly Color OuroBorda = new Color(.85f, .64f, .25f);
        static void Madeira(Button b, int fonte, bool ouro = false, bool perigo = false)
        {
            b.gameObject.AddComponent<Madeirado>();
            var g = b.GetComponent<RoundedHudGraphic>(); if (g == null) return;
            g.radius = 11; g.border = 3; g.gradient = true;
            g.color = ouro ? new Color(.78f, .52f, .18f) : new Color(.33f, .19f, .09f, .97f);
            g.topColor = ouro ? new Color(1f, .86f, .48f) : new Color(.56f, .35f, .17f, .97f);
            g.borderColor = ouro ? new Color(1f, .94f, .74f) : perigo ? new Color(.74f, .35f, .22f) : OuroBorda;
            foreach (var t in b.GetComponentsInChildren<Text>(true))
            {
                if (fonte > 0) t.fontSize = fonte; t.fontStyle = FontStyle.Bold;
                t.color = ouro ? new Color(.25f, .12f, .03f) : perigo ? new Color(.97f, .76f, .64f) : new Color(1f, .91f, .69f);
                if (!ouro && t.GetComponent<Shadow>() == null) t.gameObject.AddComponent<Shadow>().effectColor = new Color(.12f, .06f, .02f, .9f);
            }
        }
        static void Logo(Transform pai, Vector2 ancora, Vector2 pos, float largura)
        {
            var t = Resources.Load<Texture2D>("MenuArt/RaizheimLogo");
            if (t == null) { RusticHudTheme.Label(pai, "Titulo", ancora, pos, new Vector2(largura, 120), "RAIZHEIM", 72, TextAnchor.MiddleCenter).color = new Color(1f, .85f, .45f); return; }
            var r = RusticHudTheme.Rect(pai, "Logo", ancora, pos, new Vector2(largura, largura * t.height / t.width));
            var img = r.gameObject.AddComponent<RawImage>(); img.texture = t; img.raycastTarget = false;
        }
        static void Cheio(RectTransform root, string nome, Texture2D t)
        {
            var r = RusticHudTheme.Rect(root, nome, Vector2.zero, Vector2.zero, Vector2.zero); r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var img = r.gameObject.AddComponent<RawImage>(); img.texture = t; img.raycastTarget = false;
        }
        // until there is a capture of the game: a late-afternoon gold, darker at the edges
        static Texture2D Entardecer()
        {
            const int w = 128, h = 72; var t = new Texture2D(w, h, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    float dx = (x - w * .68f) / w, dy = (y - h * .62f) / h, d = Mathf.Sqrt(dx * dx * 1.2f + dy * dy * 2.2f);
                    var c = Color.Lerp(new Color(.98f, .76f, .38f), new Color(.6f, .3f, .12f), Mathf.Clamp01(d * 1.9f));
                    t.SetPixel(x, y, Color.Lerp(c, new Color(.16f, .08f, .04f), Mathf.Clamp01(d * 1.9f - .9f)));
                }
            t.Apply(); return t;
        }
        // warm dark on the left (where the buttons are), clear on the right
        static Texture2D Lateral()
        {
            const int w = 256; var t = new Texture2D(w, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int x = 0; x < w; x++) { float u = x / (w - 1f); t.SetPixel(x, 0, new Color(.12f, .06f, .02f, Mathf.Lerp(.86f, 0, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.05f, .62f, u))))); }
            t.Apply(); return t;
        }
        // Cinzel for titles and buttons, Alegreya for the rest (free, OFL) — Resources/Fontes; until then the built-in font.
        static void Letras(RectTransform root)
        {
            Font titulo = Resources.Load<Font>("Fontes/Cinzel/static/Cinzel-Bold") ?? Resources.Load<Font>("Fontes/Cinzel-Bold"), texto = Resources.Load<Font>("Fontes/Alegreya/static/Alegreya-Medium") ?? Resources.Load<Font>("Fontes/Alegreya-Medium");
            foreach (var t in root.GetComponentsInChildren<Text>(true))
            {
                bool forte = t.GetComponentInParent<Button>() != null || t.fontSize >= 30;
                var f = forte ? titulo : texto; if (f != null) t.font = f;
            }
        }

        void BuildCreation(RectTransform root)
        {
            creation = Page(root, "CriarPersonagem", true);
            Label(creation, "CRIAR PERSONAGEM", 65, 50, 900, 64, 38).color = RusticHudTheme.Gold;
            Label(creation, "Escolha seu expedicionário e dê um nome a ele.\nRoupas, chapéus e outros estilos você ganha jogando.", 65, 115, 560, 70, 19);
            Label(creation, "Personagem", 65, 205, 300, 30, 18).color = RusticHudTheme.Gold;
            genderButtons[0] = Button(creation, "Masculino", 65, 240, 270, "MASCULINO", () => ChooseGender(0));
            genderButtons[1] = Button(creation, "Feminino", 355, 240, 270, "FEMININO", () => ChooseGender(1));
            Label(creation, "Nome", 65, 330, 300, 30, 18).color = RusticHudTheme.Gold;
            nameField = Field(creation, "Nome", 65, 365, 560, "Nome do personagem", AccountService.MaxNameLength);
            lookLabel = Label(creation, "", 65, 440, 560, 40, 18);
            creationError = Label(creation, "", 65, 480, 560, 60, 18);
            creationError.color = new Color(1f, .62f, .55f);
            Button(creation, "CriarEEntrar", 65, 600, 560, "CRIAR E ENTRAR", ConfirmCreation);
            ChooseGender(chosenGender);
        }

        void BuildMenu(RectTransform root)
        {
            menu = Page(root, "Menu", false);
            Logo(menu.transform, new Vector2(0, 1), new Vector2(50, -14), 470);
            // the character on a piece of parchment
            var cartao = RusticHudTheme.Rect(menu.transform, "Personagem", new Vector2(0, 1), new Vector2(90, -338), new Vector2(390, 58));
            var papel = RusticHudTheme.Panel(cartao, new Color(.89f, .79f, .57f), 8); papel.gradient = true; papel.topColor = new Color(.96f, .89f, .74f); papel.border = 2; papel.borderColor = new Color(.54f, .35f, .18f);
            characterLabel = RusticHudTheme.Label(cartao, "Texto", new Vector2(0, .5f), new Vector2(16, 0), new Vector2(360, 54), "", 17);
            characterLabel.color = new Color(.23f, .14f, .06f); characterLabel.lineSpacing = .9f;
            Madeira(RusticHudTheme.Button(menu.transform, "Jogar", new Vector2(0, 1), new Vector2(90, -408), new Vector2(390, 66), "JOGAR", Play), 26, true);
            Madeira(RusticHudTheme.Button(menu.transform, "Configuracoes", new Vector2(0, 1), new Vector2(90, -488), new Vector2(188, 50), "CONFIGURAÇÕES", () => Show(options)), 15);
            Madeira(RusticHudTheme.Button(menu.transform, "Sair", new Vector2(0, 1), new Vector2(292, -488), new Vector2(188, 50), "SAIR", Application.Quit), 15);
            Madeira(RusticHudTheme.Button(menu.transform, "TrocarConta", new Vector2(0, 1), new Vector2(90, -552), new Vector2(188, 38), "TROCAR DE CONTA", OpenAccounts), 12);
            Madeira(RusticHudTheme.Button(menu.transform, "ApagarPersonagem", new Vector2(0, 1), new Vector2(292, -552), new Vector2(188, 38), "APAGAR PERSONAGEM", () => Show(confirmDelete)), 12, false, true);
            accountLabel = Label(menu, "", 92, 652, 900, 40, 14);
            accountLabel.color = new Color(1f, .93f, .8f, .7f);
            Label(menu, "versão " + Application.version, 92, 696, 300, 18, 12).color = new Color(1f, .93f, .8f, .5f);
        }

        void BuildOptions(RectTransform root)
        {
            options = Page(root, "Configuracoes", true);
            Label(options, "CONFIGURAÇÕES", 50, 40, 1100, 70, 34);
            Label(options, "Volume geral", 50, 165, 500, 60, 24);
            Button(options, "Menos", 50, 235, 240, "DIMINUIR", () => Volume(-.1f));
            Button(options, "Mais", 320, 235, 240, "AUMENTAR", () => Volume(.1f));
            volumeLabel = Label(options, "", 600, 235, 400, 60, 24);
            Label(options, "Mais opções (gráficos, música, controles) continuam no menu dentro do jogo.", 50, 330, 1150, 45, 18);
            Button(options, "Voltar", 50, 620, 500, "VOLTAR", OpenMenu);
            Volume(0);
        }

        void BuildConfirmDelete(RectTransform root)
        {
            confirmDelete = Page(root, "ConfirmarApagar", true);
            Label(confirmDelete, "APAGAR PERSONAGEM?", 150, 170, 1000, 80, 36).color = RusticHudTheme.Gold;
            Label(confirmDelete, "Todo o progresso dele será perdido: itens, ouro, nível e história.\nIsso não pode ser desfeito.", 150, 260, 1000, 90, 22);
            Button(confirmDelete, "Cancelar", 150, 420, 430, "CANCELAR", OpenMenu);
            Button(confirmDelete, "Confirmar", 690, 420, 430, "APAGAR", () => { AccountService.DeleteCharacter(); OpenCreation(); });
        }

        // ---------- Switch account (saved on this device) ----------
        void BuildAccounts(RectTransform root)
        {
            accounts = Page(root, "Contas", true);
            Label(accounts, "TROCAR DE CONTA", 65, 50, 900, 64, 38).color = RusticHudTheme.Gold;
            Label(accounts, "Contas salvas neste aparelho. Escolha uma ou crie uma nova para começar do zero.", 65, 115, 1100, 40, 19);
            accountList = RusticHudTheme.Rect(accounts.transform, "Lista", new Vector2(0, 1), new Vector2(65, -170), new Vector2(1150, 400));
            Button(accounts, "NovaConta", 65, 600, 540, "NOVA CONTA", () => { AccountService.NewAccount(); OpenCreation(); });
            Button(accounts, "VoltarContas", 675, 600, 540, "VOLTAR", OpenMenu);
        }

        void OpenAccounts()
        {
            foreach (Transform child in accountList) Destroy(child.gameObject);
            var list = AccountService.LocalAccounts();
            string active = AccountService.Peek()?.accountId;
            for (int i = 0; i < list.Length && i < 6; i++)
            {
                var account = list[i];
                string who = account.HasCharacter ? account.character.name + " · " + AccountService.Genders[Mathf.Clamp(account.character.gender, 0, 1)] : "sem personagem";
                string label = (account.accountId == active ? "▶ " : "") + who + "   (" + AccountService.ShortIdOf(account.accountId) + ")";
                string id = account.accountId;
                RusticHudTheme.Button(accountList, "Conta" + i, new Vector2(0, 1), new Vector2(i % 2 * 575, -(i / 2) * 75), new Vector2(560, 60), label, () => { AccountService.UseAccount(id); OpenMenu(); });
            }
            Show(accounts);
        }

        void ChooseGender(int index)
        {
            chosenGender = Mathf.Clamp(index, 0, 1);
            for (int i = 0; i < genderButtons.Length; i++)
            {
                var graphic = genderButtons[i] != null ? genderButtons[i].GetComponent<RoundedHudGraphic>() : null;
                if (graphic == null) continue;
                bool active = i == chosenGender;
                graphic.borderColor = active ? RusticHudTheme.Gold : RusticHudTheme.Copper;
                graphic.border = active ? 3f : 1.5f;
                graphic.SetVerticesDirty();
            }
            lookLabel.text = AccountService.Genders[chosenGender] + " · roupa inicial de expedicionário";
            ShowPreview(chosenGender);
        }

        // ---------- 3D preview (drag to turn, wheel or two fingers to zoom) ----------
        void BuildPreview(RectTransform root)
        {
            previewTexture = new RenderTexture(720, 960, 24, RenderTextureFormat.ARGB32) { name = "PreviewPersonagem", antiAliasing = 4 };
            previewStage = new GameObject("PalcoPersonagem").transform;
            previewStage.position = new Vector3(0, -500, 0);
            var cameraObject = new GameObject("CameraPersonagem");
            cameraObject.transform.SetParent(previewStage, false);
            previewCamera = cameraObject.AddComponent<Camera>();
            previewCamera.clearFlags = CameraClearFlags.SolidColor; previewCamera.backgroundColor = new Color(0, 0, 0, 0);
            previewCamera.cullingMask = 1 << PreviewLayer; previewCamera.targetTexture = previewTexture;
            previewCamera.fieldOfView = 26; previewCamera.nearClipPlane = .1f; previewCamera.farClipPlane = 30;
            var lightObject = new GameObject("LuzPersonagem");
            lightObject.transform.SetParent(previewStage, false);
            lightObject.transform.rotation = Quaternion.Euler(32, 155, 0);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.25f; light.color = new Color(1f, .95f, .88f); light.shadows = LightShadows.None;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.62f, .62f, .68f);

            var rect = RusticHudTheme.Rect(root, "PreviewPersonagem", new Vector2(0, 1), new Vector2(0, 0), new Vector2(540, 720));
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(300, -10);
            previewImage = rect.gameObject.AddComponent<RawImage>();
            previewImage.texture = previewTexture;
            var drag = rect.gameObject.AddComponent<PreviewDragArea>();
            drag.Dragged = dx => previewYaw -= dx * .45f;
            drag.Scrolled = dy => previewZoom = Mathf.Clamp(previewZoom - dy * .08f, .55f, 1.15f);
            Label(rect.gameObject, "Arraste para girar · role ou use dois dedos para aproximar", 0, 690, 540, 26, 14, TextAnchor.MiddleCenter).color = RusticHudTheme.Muted;
            rect.gameObject.SetActive(false);
        }

        void ShowPreview(int gender)
        {
            if (previewStage == null) return;
            for (int i = 0; i < previewModels.Length; i++)
            {
                if (previewModels[i] == null && i == gender)
                {
                    var prefab = Resources.Load<GameObject>("Personagens/" + (i == 0 ? "Masculino" : "Feminino"));
                    if (prefab == null) continue;
                    previewModels[i] = Instantiate(prefab, previewStage);
                    previewModels[i].transform.localPosition = Vector3.zero;
                    foreach (var t in previewModels[i].GetComponentsInChildren<Transform>(true)) t.gameObject.layer = PreviewLayer;
                    // Until real "standing" animations arrive, the body is kept alive by code (breathing, arms down, looking around).
                    foreach (var animator in previewModels[i].GetComponentsInChildren<Animator>(true)) animator.enabled = false;
                    previewModels[i].AddComponent<NpcIdle>();
                }
                if (previewModels[i] != null) previewModels[i].SetActive(i == gender);
            }
        }

        void Update()
        {
            if (previewCamera == null || previewImage == null || !previewImage.gameObject.activeInHierarchy) return;
            // Two fingers on the phone: pinch to zoom the preview.
            var screen = UnityEngine.InputSystem.Touchscreen.current;
            int pressed = 0; Vector2 a = default, b = default;
            if (screen != null) foreach (var touch in screen.touches) if (touch.press.isPressed) { if (pressed == 0) a = touch.position.ReadValue(); else if (pressed == 1) b = touch.position.ReadValue(); pressed++; }
            if (pressed >= 2) { float d = Vector2.Distance(a, b); if (pinchStart < 0) { pinchStart = d; pinchZoom = previewZoom; } else if (d > 1) previewZoom = Mathf.Clamp(pinchZoom * pinchStart / d, .55f, 1.15f); }
            else pinchStart = -1;
            foreach (var model in previewModels) if (model != null && model.activeSelf) model.transform.localRotation = Quaternion.Euler(0, 180 + previewYaw, 0);
            // Close: looks at the face; far: the whole body.
            float t = Mathf.InverseLerp(.55f, 1.15f, previewZoom);
            var look = new Vector3(0, Mathf.Lerp(1.4f, .92f, t), 0);
            previewCamera.transform.localPosition = look + new Vector3(0, .15f, Mathf.Lerp(-2.4f, -7.4f, t));
            previewCamera.transform.LookAt(previewStage.position + look);
        }

        void ConfirmCreation()
        {
            string error = AccountService.ValidateName(nameField.text);
            if (error != null) { creationError.text = error; return; }
            if (AccountService.CreateCharacter(nameField.text, chosenLook, chosenGender) == null) { creationError.text = "Não foi possível criar o personagem."; return; }
            Play();
        }

        void OpenCreation()
        {
            nameField.text = "";
            creationError.text = "";
            Show(creation);
        }

        void OpenMenu()
        {
            var character = AccountService.Character;
            if (character == null) { OpenCreation(); return; }
            characterLabel.text = "<b>" + character.name + "</b>\n" + AccountService.Genders[Mathf.Clamp(character.gender, 0, AccountService.Genders.Length - 1)];
            accountLabel.text = "Conta de convidado neste aparelho · " + AccountService.ShortId +
                "\nEntrar com Google e salvar na nuvem: em breve.";
            Show(menu);
        }

        void Play()
        {
            if (travelling || !AccountService.HasCharacter) return;
            travelling = true;
            Show(loading);
            SceneManager.LoadSceneAsync(Historia.PrimeiraCena); // the home village until the prologue is done
        }

        void Volume(float step)
        {
            AudioListener.volume = Mathf.Clamp01(AudioListener.volume + step);
            PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
            PlayerPrefs.Save();
            if (volumeLabel != null) volumeLabel.text = Mathf.RoundToInt(AudioListener.volume * 100) + "%";
        }

        void Show(GameObject page)
        {
            foreach (var each in new[] { loading, creation, menu, options, confirmDelete, accounts })
                if (each != null) each.SetActive(each == page);
            bool preview = page == creation;
            if (previewImage != null) { previewImage.gameObject.SetActive(preview); previewImage.transform.SetAsLastSibling(); }
            if (previewCamera != null) previewCamera.enabled = preview;
        }

        static GameObject Page(Transform parent, string name, bool panel)
        {
            var rect = RusticHudTheme.Rect(parent, name, Vector2.one * .5f, Vector2.zero, new Vector2(1280, 720));
            if (panel) RusticHudTheme.Panel(rect, new Color(.025f, .05f, .045f, .96f), 25);
            return rect.gameObject;
        }

        static Text Label(GameObject page, string value, float x, float y, float width, float height, int font, TextAnchor align = TextAnchor.MiddleLeft) =>
            RusticHudTheme.Label(page.transform, "Texto", new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, height), value, font, align);

        static Button Button(GameObject page, string name, float x, float y, float width, string text, UnityEngine.Events.UnityAction action) =>
            RusticHudTheme.Button(page.transform, name, new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, 60), text, action);

        static InputField Field(GameObject page, string name, float x, float y, float width, string placeholder, int limit)
        {
            var rect = RusticHudTheme.Rect(page.transform, name, new Vector2(0, 1), new Vector2(x, -y), new Vector2(width, 60));
            rect.gameObject.AddComponent<Image>().color = RusticHudTheme.Surface;
            var field = rect.gameObject.AddComponent<InputField>();
            field.textComponent = Label(rect.gameObject, "", 12, 0, width - 24, 60, 22);
            var hint = Label(rect.gameObject, placeholder, 12, 0, width - 24, 60, 18);
            hint.color = RusticHudTheme.Muted;
            field.placeholder = hint;
            field.characterLimit = limit;
            return field;
        }
    }
}
