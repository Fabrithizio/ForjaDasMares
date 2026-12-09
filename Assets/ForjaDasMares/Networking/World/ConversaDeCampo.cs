using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // A short talk with someone out in the world (04/12/2026): people live in the areas too, not only in the cities
    // (Fabricio: "mais coisa acontecendo no mapa"). A box at the bottom of the screen, one line at a time; click, tap,
    // E, Space or Enter goes on. While it is open the hero does not take commands.
    public sealed class ConversaDeCampo : MonoBehaviour
    {
        public static bool Aberta => atual != null;
        static ConversaDeCampo atual;
        (string quem, string fala)[] falas; int indice; Action fim;
        Text nome, texto; float pronto;
        ArenaInput input;

        public static string Eu => string.IsNullOrEmpty(CampaignHome.CharacterName) ? "Você" : CampaignHome.CharacterName;

        public static void Abrir(Action fim, params (string quem, string fala)[] falas)
        {
            if (atual != null || falas == null || falas.Length == 0) return;
            atual = new GameObject("ConversaDeCampo").AddComponent<ConversaDeCampo>();
            atual.falas = falas; atual.fim = fim; atual.Montar();
        }

        void Montar()
        {
            var go = new GameObject("UI", typeof(RectTransform)); go.transform.SetParent(transform, false);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 29000;
            var scaler = go.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            go.AddComponent<GraphicRaycaster>();
            var box = RusticHudTheme.Rect((RectTransform)go.transform, "Caixa", new Vector2(.5f, 0), new Vector2(0, 150), new Vector2(1180, 190));
            var back = RusticHudTheme.Panel(box, new Color(.03f, .06f, .07f, .95f), 18); back.borderColor = RusticHudTheme.Gold; back.border = 2;
            nome = RusticHudTheme.Label(box, "Nome", new Vector2(0, 1), new Vector2(30, -16), new Vector2(600, 34), "", 24);
            nome.color = RusticHudTheme.Gold; nome.fontStyle = FontStyle.Bold;
            texto = RusticHudTheme.Label(box, "Fala", new Vector2(0, 1), new Vector2(30, -56), new Vector2(1120, 110), "", 22, TextAnchor.UpperLeft);
            texto.horizontalOverflow = HorizontalWrapMode.Wrap; texto.verticalOverflow = VerticalWrapMode.Overflow;
            var dica = RusticHudTheme.Label(box, "Dica", new Vector2(1, 0), new Vector2(-24, 12), new Vector2(300, 24), UnityEngine.Device.Application.isMobilePlatform ? "toque para seguir ▸" : "clique ou E para seguir ▸", 15, TextAnchor.MiddleRight);
            dica.color = RusticHudTheme.Muted;
            var w = FindFirstObjectByType<RegionalWorld>();
            input = w != null && w.Hero != null ? w.Hero.GetComponent<ArenaInput>() : null;
            if (input != null) { input.Desktop?.Cancel(); input.BlockCommands(true); }
            Mostrar();
        }

        void Mostrar()
        {
            nome.text = falas[indice].quem; texto.text = falas[indice].fala; SonsDoJogo.Balao();
            pronto = Time.unscaledTime + .25f; // the press that opened the talk does not skip the first line
        }

        void Update()
        {
            if (Time.unscaledTime < pronto) return;
            bool seguir = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                || (Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.fKey.wasPressedThisFrame))
                || (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame);
            if (!seguir) return;
            indice++;
            if (indice < falas.Length) { Mostrar(); return; }
            Fechar();
        }

        void Fechar()
        {
            if (input != null) input.BlockCommands(false);
            atual = null;
            var f = fim; fim = null;
            Destroy(gameObject);
            f?.Invoke();
        }
        void OnDestroy() { if (atual == this) { atual = null; if (input != null) input.BlockCommands(false); } }
    }
}
