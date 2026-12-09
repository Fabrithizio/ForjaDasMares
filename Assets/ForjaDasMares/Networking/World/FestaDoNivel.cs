using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // Level up (08/12/2026, Fabricio's Drakensang video): a pillar of light falls on the hero, rings of light open on the
    // ground, sparks rise, a short bright chime, and a panel in the middle of the screen: "Nível 3 · +1 ponto de talento".
    // The music of the place keeps playing (the old fanfare was a long song that sounded like the music had stopped).
    public sealed class FestaDoNivel : MonoBehaviour
    {
        static readonly Color Ouro = new Color(1f, .86f, .45f), Celeste = new Color(.6f, .9f, 1f);

        public static void Mostrar(Transform heroi, int nivel)
        {
            if (heroi == null) return;
            new GameObject("FestaDoNivel").AddComponent<FestaDoNivel>().StartCoroutine2(heroi, nivel);
        }
        void StartCoroutine2(Transform heroi, int nivel) { StartCoroutine(Pilar(heroi)); StartCoroutine(Painel(nivel)); Som(); }

        // ---------- the pillar ----------
        IEnumerator Pilar(Transform heroi)
        {
            var root = new GameObject("PilarDoNivel").transform; root.position = heroi.position;
            var pilar = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Destroy(pilar.GetComponent<Collider>());
            pilar.transform.SetParent(root, false);
            var m = new Material(EfeitosDeHabilidade.Brilho); m.SetColor("_BaseColor", Celeste); if (m.HasProperty("_Color")) m.SetColor("_Color", Celeste);
            var r = pilar.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var luz = new GameObject("Luz").AddComponent<Light>(); luz.transform.SetParent(root, false); luz.transform.localPosition = Vector3.up * 1.5f;
            luz.type = LightType.Point; luz.color = Celeste; luz.range = 9; luz.shadows = LightShadows.None;
            EfeitosDeHabilidade.Explosao(heroi.position + Vector3.up * .15f, 2.2f, Celeste, 30);
            float dur = 1.6f;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                if (heroi != null) root.position = heroi.position;
                float k = t / dur;
                // falls from the sky in the first fifth, then widens and fades
                float queda = Mathf.Clamp01(t / .25f);
                float largura = Mathf.Lerp(.25f, 1.3f, Mathf.SmoothStep(0, 1, k));
                float altura = Mathf.Lerp(18f, 9f, queda);
                pilar.transform.localScale = new Vector3(largura, altura * .5f, largura);
                pilar.transform.localPosition = Vector3.up * (altura * .5f);
                var c = Celeste; c.a = (1 - k) * .55f; m.SetColor("_BaseColor", c); if (m.HasProperty("_Color")) m.SetColor("_Color", c);
                luz.intensity = Mathf.Lerp(9f, 0f, k);
                if (Mathf.Abs(t - .3f) < Time.deltaTime || Mathf.Abs(t - .7f) < Time.deltaTime)
                    EfeitosDeHabilidade.Coluna(root.position, .9f, Color.Lerp(Celeste, Ouro, t));
                yield return null;
            }
            Destroy(root.gameObject); Destroy(m);
        }

        // ---------- the panel ----------
        IEnumerator Painel(int nivel)
        {
            yield return new WaitForSecondsRealtime(.35f);
            var go = new GameObject("NivelUI", typeof(RectTransform)); go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30500;
            var scaler = go.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = .5f;
            var box = RusticHudTheme.Rect((RectTransform)go.transform, "Caixa", new Vector2(.5f, .5f), new Vector2(0, -170), new Vector2(460, 150));
            var fundo = RusticHudTheme.Panel(box, new Color(.03f, .06f, .08f, .92f), 16); fundo.borderColor = Ouro; fundo.border = 2;
            var titulo = RusticHudTheme.Label(box, "Titulo", new Vector2(.5f, 1), new Vector2(0, -42), new Vector2(440, 60), "NÍVEL " + nivel, 46, TextAnchor.MiddleCenter);
            titulo.color = Ouro; titulo.fontStyle = FontStyle.Bold; titulo.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .9f);
            var sub = RusticHudTheme.Label(box, "Ponto", new Vector2(.5f, 0), new Vector2(0, 34), new Vector2(440, 30), "+1 ponto de talento  ·  vida e atributos maiores", 18, TextAnchor.MiddleCenter);
            sub.color = RusticHudTheme.Parchment;
            var grupo = box.gameObject.AddComponent<CanvasGroup>(); grupo.blocksRaycasts = false; grupo.interactable = false;
            for (float t = 0; t < .35f; t += Time.unscaledDeltaTime) { float k = t / .35f; grupo.alpha = k; box.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, Mathf.SmoothStep(0, 1, k)); yield return null; }
            grupo.alpha = 1; box.localScale = Vector3.one;
            yield return new WaitForSecondsRealtime(2.6f);
            for (float t = 0; t < .6f; t += Time.unscaledDeltaTime) { grupo.alpha = 1 - t / .6f; yield return null; }
            Destroy(gameObject);
        }

        // ---------- the chime ----------
        // Resources/Som/Efeitos/Nivel_Subir if it exists (a Kenney sound, later); otherwise a short bright arpeggio made here.
        static AudioClip sino;
        static void Som()
        {
            if (SonsDoJogo.Um("Nivel_Subir") != null) { SonsDoJogo.Tocar("Nivel_Subir", .6f); return; }
            if (sino == null)
            {
                const int rate = 44100; float dur = 1.1f; int n = Mathf.RoundToInt(rate * dur); var data = new float[n];
                float[] notas = { 523.25f, 659.25f, 783.99f, 1046.5f };
                for (int k = 0; k < notas.Length; k++)
                {
                    int inicio = Mathf.RoundToInt(rate * k * .09f);
                    for (int i = inicio; i < n; i++)
                    {
                        float t = (float)(i - inicio) / rate, env = Mathf.Exp(-t * (k == notas.Length - 1 ? 3f : 6f)) * Mathf.Clamp01(t * 400f);
                        data[i] += (Mathf.Sin(2 * Mathf.PI * notas[k] * t) + .35f * Mathf.Sin(4 * Mathf.PI * notas[k] * t)) * env * .18f;
                    }
                }
                sino = AudioClip.Create("NivelSino", n, 1, rate, false); sino.SetData(data, 0);
            }
            CombatAudioPool.Play(sino, .7f);
        }
    }
}
