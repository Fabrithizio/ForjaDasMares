using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ForjaDasMares
{
    // The light and colour of each place (08/12/2026, Fabricio: "o jogo não tem peso no ambiente").
    // Made at runtime, on top of what each scene already has:
    //  · colour: more contrast, richer colours and a tint of its own per place (golden afternoon in the Refúgio,
    //    fresh green in the Nascente, cold purple among the shipwrecks...), shadows a little blue and lights a little warm;
    //  · a soft dark edge on the screen (vignette);
    //  · a stronger sun with marked shadows, and an ambient light that is blue from the sky and warm from the ground;
    //  · fog tinted with the colour of the place;
    //  · a soft glow on lights, crystals and magic (only from EQUILIBRADO up).
    // In MÍNIMO only the colour is applied (it costs almost nothing). F9 in the Editor turns it off and on to compare.
    public sealed class AtmosferaDoLugar : MonoBehaviour
    {
        sealed class Clima
        {
            public Color sol = new Color(1f, .93f, .8f); public float solForca = 1.3f; public Vector3 solAngulo = new Vector3(48, -35, 0);
            public Color filtro = Color.white; public float saturacao = 14, contraste = 14, exposicao = .05f;
            public Color sombras = new Color(.35f, .45f, .7f), luzes = new Color(1f, .85f, .62f); public float balanco = -8;
            public Color ceu = new Color(.6f, .7f, .86f), horizonte = new Color(.58f, .58f, .54f), chao = new Color(.36f, .31f, .26f);
            public Color nevoa = new Color(.6f, .68f, .72f); public bool mudaNevoa = true;
            public float vinheta = .26f, brilho = .55f;
        }

        static Clima Para(string cena)
        {
            var c = new Clima();
            string n = cena.ToLowerInvariant();
            if (n.Contains("refugio") || n.Contains("cidade") || n.Contains("vila"))
            { // golden afternoon
                c.sol = new Color(1f, .84f, .62f); c.solForca = 1.4f; c.solAngulo = new Vector3(38, -40, 0);
                c.filtro = new Color(1f, .97f, .91f); c.saturacao = 16; c.contraste = 16;
                c.luzes = new Color(1f, .8f, .52f); c.ceu = new Color(.62f, .7f, .88f); c.horizonte = new Color(.66f, .6f, .5f);
                c.nevoa = new Color(.86f, .76f, .6f);
            }
            else if (n.Contains("nascente"))
            { // fresh green morning
                c.sol = new Color(1f, .95f, .84f); c.solForca = 1.3f; c.filtro = new Color(.96f, 1f, .96f); c.saturacao = 20; c.contraste = 13;
                c.sombras = new Color(.3f, .5f, .62f); c.luzes = new Color(1f, .92f, .7f); c.horizonte = new Color(.55f, .62f, .55f);
                c.nevoa = new Color(.62f, .76f, .74f);
            }
            else if (n.Contains("trilhos") || n.Contains("estacao"))
            { // dusty, warm, late afternoon
                c.sol = new Color(1f, .8f, .58f); c.solForca = 1.35f; c.solAngulo = new Vector3(32, -50, 0);
                c.filtro = new Color(1f, .95f, .88f); c.saturacao = 10; c.contraste = 18; c.luzes = new Color(1f, .76f, .5f);
                c.horizonte = new Color(.66f, .56f, .46f); c.nevoa = new Color(.8f, .68f, .55f);
            }
            else if (n.Contains("mina"))
            { // cold crystal light
                c.sol = new Color(.86f, .92f, 1f); c.solForca = 1.15f; c.filtro = new Color(.92f, .97f, 1f); c.saturacao = 12; c.contraste = 16;
                c.sombras = new Color(.3f, .38f, .75f); c.luzes = new Color(.75f, .9f, 1f); c.ceu = new Color(.5f, .6f, .85f);
                c.nevoa = new Color(.5f, .6f, .75f); c.brilho = .8f;
            }
            else if (n.Contains("foz") || n.Contains("costa"))
            { // bright coast, a little grey-blue on the shipwreck shore
                bool costa = n.Contains("costa");
                c.sol = costa ? new Color(.92f, .9f, .88f) : new Color(1f, .93f, .82f); c.solForca = costa ? 1.15f : 1.35f;
                c.filtro = costa ? new Color(.93f, .96f, 1f) : new Color(1f, .99f, .95f); c.saturacao = costa ? 6 : 16; c.contraste = 15;
                c.nevoa = costa ? new Color(.6f, .66f, .72f) : new Color(.72f, .8f, .86f);
            }
            else if (n.Contains("cemiterio"))
            { // cold purple, the Breu's colour
                c.sol = new Color(.78f, .76f, .95f); c.solForca = 1.05f; c.filtro = new Color(.9f, .88f, 1f); c.saturacao = 4; c.contraste = 20;
                c.sombras = new Color(.38f, .3f, .7f); c.luzes = new Color(.9f, .78f, 1f); c.ceu = new Color(.45f, .45f, .7f); c.chao = new Color(.25f, .2f, .3f);
                c.nevoa = new Color(.42f, .4f, .58f); c.vinheta = .34f; c.brilho = .8f;
            }
            return c;
        }

        static AtmosferaDoLugar atual;
        Volume volume; VolumeProfile perfil; Bloom bloom; Vignette vinheta; bool ligado = true;
        Clima clima; int modoAplicado = -1;
        // what the scene had, to give it back when turned off (F9)
        Color solCor0; float solForca0; Quaternion solRot0; AmbientMode amb0; Color ceu0, hor0, chao0, ambLuz0, nevoa0; Light sol;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            SceneManager.sceneLoaded -= Carregou; SceneManager.sceneLoaded += Carregou;
            Carregou(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }
        static void Carregou(Scene cena, LoadSceneMode modo)
        {
            if (modo != LoadSceneMode.Single) return;
            string n = cena.name.ToLowerInvariant();
            // only the places you walk in (not the title screen or the character studio)
            if (!(n.StartsWith("area_") || n.Contains("refugio") || n.Contains("cidade"))) return;
            if (atual != null) Destroy(atual.gameObject);
            atual = new GameObject("AtmosferaDoLugar").AddComponent<AtmosferaDoLugar>();
            SceneManager.MoveGameObjectToScene(atual.gameObject, cena);
            atual.Montar(cena.name);
        }

        void Montar(string cena)
        {
            clima = Para(cena);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional && (sol == null || l.intensity > sol.intensity)) sol = l;
            if (sol != null) { solCor0 = sol.color; solForca0 = sol.intensity; solRot0 = sol.transform.rotation; }
            amb0 = RenderSettings.ambientMode; ceu0 = RenderSettings.ambientSkyColor; hor0 = RenderSettings.ambientEquatorColor; chao0 = RenderSettings.ambientGroundColor; ambLuz0 = RenderSettings.ambientLight; nevoa0 = RenderSettings.fogColor;

            perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            var cor = perfil.Add<ColorAdjustments>(true);
            cor.saturation.Override(clima.saturacao); cor.contrast.Override(clima.contraste); cor.postExposure.Override(clima.exposicao); cor.colorFilter.Override(clima.filtro);
            var tons = perfil.Add<SplitToning>(true);
            tons.shadows.Override(Color.Lerp(Color.grey, clima.sombras, .55f)); tons.highlights.Override(Color.Lerp(Color.grey, clima.luzes, .45f)); tons.balance.Override(clima.balanco);
            vinheta = perfil.Add<Vignette>(true); vinheta.intensity.Override(clima.vinheta); vinheta.smoothness.Override(.45f); vinheta.color.Override(new Color(.08f, .05f, .03f));
            bloom = perfil.Add<Bloom>(true); bloom.threshold.Override(.95f); bloom.intensity.Override(clima.brilho); bloom.scatter.Override(.62f);
            volume = gameObject.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 50; volume.sharedProfile = perfil;
            Aplicar();
        }

        void Aplicar()
        {
            int m = PresentationQuality.Selected; modoAplicado = m;
            volume.weight = ligado ? 1 : 0;
            // set to zero (not switched off) below the mode, so an older colour volume in the scene can't add its own
            bloom.intensity.Override(m >= 2 ? clima.brilho : 0);
            vinheta.intensity.Override(m >= 1 ? clima.vinheta : 0);
            if (!ligado)
            {
                if (sol != null) { sol.color = solCor0; sol.intensity = solForca0; sol.transform.rotation = solRot0; }
                RenderSettings.ambientMode = amb0; RenderSettings.ambientSkyColor = ceu0; RenderSettings.ambientEquatorColor = hor0; RenderSettings.ambientGroundColor = chao0; RenderSettings.ambientLight = ambLuz0; RenderSettings.fogColor = nevoa0;
                return;
            }
            if (sol != null)
            {
                sol.color = clima.sol; sol.intensity = clima.solForca; sol.transform.rotation = Quaternion.Euler(clima.solAngulo);
                sol.shadowStrength = .85f;
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = clima.ceu; RenderSettings.ambientEquatorColor = clima.horizonte; RenderSettings.ambientGroundColor = clima.chao;
            if (clima.mudaNevoa && RenderSettings.fog) RenderSettings.fogColor = clima.nevoa;
        }

        void Update()
        {
            if (PresentationQuality.Selected != modoAplicado) Aplicar();
#if UNITY_EDITOR
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && k.f9Key.wasPressedThisFrame) { ligado = !ligado; Aplicar(); Debug.Log("ATMOSFERA " + (ligado ? "ligada" : "desligada")); }
            // F12: saves this view, without the HUD, as the background of the title screen
            if (k != null && k.f12Key.wasPressedThisFrame) StartCoroutine(FotoDoMenu());
#endif
        }
#if UNITY_EDITOR
        // F12 in the Editor: a postcard of the place for the title screen. In the Refúgio a camera of its own frames the
        // Raiz-Mãe from the front, low and wide; elsewhere it uses the game camera. No HUD, no names over heads.
        System.Collections.IEnumerator FotoDoMenu()
        {
            var principal = Camera.main; if (principal == null) yield break;
            var marcas = new System.Collections.Generic.List<Renderer>();
            foreach (var t in FindObjectsByType<TextMesh>(FindObjectsSortMode.None)) { var r = t.GetComponent<Renderer>(); if (r.enabled) { r.enabled = false; marcas.Add(r); } }
            Camera cam = principal; GameObject temp = null;
            var no = GameObject.Find("No do Refugio");
            if (no != null)
            {
                var b = new Bounds(no.transform.position, Vector3.one);
                foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    var rb = r.bounds; if (rb.size.y < 2.5f || rb.size.y > 40) continue;
                    var d = rb.center - no.transform.position; d.y = 0; if (d.magnitude < 12) b.Encapsulate(rb);
                }
                var frente = no.transform.position - b.center; frente.y = 0; if (frente.sqrMagnitude < .01f) frente = Vector3.back; frente.Normalize();
                frente = Quaternion.Euler(0, 28, 0) * frente; // a little from the side: more depth
                float alto = Mathf.Max(6, b.size.y);
                temp = new GameObject("CameraDoPostal"); cam = temp.AddComponent<Camera>(); cam.CopyFrom(principal);
                cam.fieldOfView = 50; cam.transform.position = b.center + frente * alto * 2.1f + Vector3.up * (alto * .1f + 1.6f);
                cam.transform.LookAt(b.center + Vector3.up * alto * .1f);
                cam.transform.Rotate(0, -15, 0, Space.World); // the tree to the right: the buttons of the menu stay on the left
                var dados = cam.GetUniversalAdditionalCameraData(); dados.renderPostProcessing = true;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.96f, .8f, .55f); // a late-afternoon sky, not the flat teal
            }
            yield return new WaitForEndOfFrame();
            const int w = 1920, h = 1080;
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            var antes = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = antes;
            var ativo = RenderTexture.active; RenderTexture.active = rt;
            var foto = new Texture2D(w, h, TextureFormat.RGB24, false); foto.ReadPixels(new Rect(0, 0, w, h), 0, 0); foto.Apply();
            RenderTexture.active = ativo; RenderTexture.ReleaseTemporary(rt);
            if (temp != null) Destroy(temp);
            foreach (var r in marcas) if (r != null) r.enabled = true;
            string pasta = System.IO.Path.Combine(Application.dataPath, "ForjaDasMares/Resources/MenuArt");
            System.IO.Directory.CreateDirectory(pasta);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(pasta, "FundoRaizheim.png"), foto.EncodeToPNG());
            Destroy(foto);
            UnityEditor.AssetDatabase.Refresh();
            Debug.Log("FUNDO DO MENU salvo (Resources/MenuArt/FundoRaizheim.png)");
        }
#endif
        void OnDestroy() { if (perfil != null) Destroy(perfil); if (atual == this) atual = null; }
    }
}
