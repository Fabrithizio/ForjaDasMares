using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // The Correio button on the HUD (10/12/2026) with a red badge counting the unread letters.
    // PeleDeMadeira gives it the wooden ring and its place (PC: in the bottom row; phone: next to the minimap).
    public sealed class BotaoDoCorreio : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() { var go = new GameObject("BotaoDoCorreio"); DontDestroyOnLoad(go); go.AddComponent<BotaoDoCorreio>(); }

        RectTransform botao, selo; Text numero; float proximo; int mostrado = -1;
        void Update()
        {
            if (Time.unscaledTime < proximo) return; proximo = Time.unscaledTime + .5f;
            if (botao == null)
            {
                var r = GameObject.Find("RegionSafeArea"); if (r == null) return;
                var b = RusticHudTheme.IconButton(r.transform, "BotaoCorreio", Vector2.one, new Vector2(-360, -20), HudSymbol.Scroll, () => PainelDoCorreio.Abrir());
                botao = (RectTransform)b.transform; botao.sizeDelta = new Vector2(52, 52);
                selo = RusticHudTheme.Rect(botao, "Selo", Vector2.one, new Vector2(-4, -4), new Vector2(24, 24));
                var g = RusticHudTheme.Panel(selo, new Color(.78f, .12f, .08f, 1), 12); g.borderColor = new Color(1, .85f, .6f); g.border = 1.5f;
                numero = RusticHudTheme.Label(selo, "N", Vector2.one * .5f, Vector2.zero, new Vector2(24, 24), "", 13, TextAnchor.MiddleCenter);
                numero.color = Color.white; numero.fontStyle = FontStyle.Bold;
                mostrado = -1;
            }
            int n = Mercado.Atual != null ? Mercado.Atual.CartasNovas : 0;
            // the wooden skin adds its ring, icon and label later: keep the badge in front
            if (selo.GetSiblingIndex() != botao.childCount - 1) selo.SetAsLastSibling();
            if (n == mostrado) return; mostrado = n;
            selo.gameObject.SetActive(n > 0); numero.text = n > 9 ? "9+" : n.ToString();
        }
    }
}
