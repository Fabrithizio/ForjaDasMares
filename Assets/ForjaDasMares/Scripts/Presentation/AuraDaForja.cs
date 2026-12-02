using UnityEngine;

namespace ForjaDasMares
{
    // The power of the gear in the backpack studio (Fabricio, 01/12/2026):
    //   weapon -> the circle on the wall (from +1) and the wings (from +4; a second, lower pair from +10)
    //   head, armour, gloves, boots -> magic smoke and sparkles rising and turning slowly around the feet, one stream
    //     per piece in its own colour; more and higher with every level
    // Nothing here depends on the pose of the moment: changing gear only changes the effects, never their place.
    // Colours by Forge band (the same as the Forge badge): iron +1..+3, green +4..+6, blue +7..+9, purple +10/+11, gold +12.
    // Pictures: Resources/Estudio/Asa_Luz (one cartoon wing, white) and Circulo_Runas (white, tinted here).
    public static class AuraDaForja
    {
        const string Prefixo = "AuraDaForja_";
        const float Topo = 12f;

        public static int Faixa(int nivel) => nivel >= 12 ? 5 : nivel >= 10 ? 4 : nivel >= 7 ? 3 : nivel >= 4 ? 2 : nivel >= 1 ? 1 : 0;
        public static Color CorDaFaixa(int nivel) =>
            nivel >= 12 ? new Color(1f, .78f, .35f) : nivel >= 10 ? new Color(.78f, .4f, 1f) : nivel >= 7 ? new Color(.4f, .72f, 1f) :
            nivel >= 4 ? new Color(.45f, .95f, .6f) : new Color(.78f, .82f, .86f);

        // hero: the studio copy (turns with it) · chao: the studio floor (does not turn) · parede: the studio camera (the
        // painting hangs on it, so the circle is put just in front of the painted wall).
        public static void Montar(Transform hero, Transform chao, Transform parede, Animator corpo, int arma, int cabeca, int armadura, int luvas, int botas, int layer)
        {
            Limpar(hero); Limpar(chao); Limpar(parede);
            float escala = Mathf.Max(.01f, hero.lossyScale.y);
            var ossoOmbro = corpo != null && corpo.isHuman ? corpo.GetBoneTransform(HumanBodyBones.LeftUpperArm) : null;
            float ombro = ossoOmbro != null ? (ossoOmbro.position.y - hero.position.y) / escala : 1.35f;

            // Weapon, by Forge band: +1..+3 only the circle; +4..+6 a small pair of wings; +7..+9 a bigger pair; +10/+11 a
            // second, lower pair; +12 the full wings (the look Fabricio approved on 01/12). Each band can have its own
            // wing picture (Asa_Verde, Asa_Azul, Asa_Roxa; gold = Asa_Luz); while one is missing, Asa_Luz is used.
            int faixa = Faixa(arma);
            if (faixa >= 2)
            {
                float[] cima = { 0, 0, .56f, .72f, .83f, 1.15f }, baixo = { 0, 0, 0, 0, .5f, .72f };   // gold: the curved wing fills less of its picture
                var asas = Asas(hero, "Asas", ombro, arma, cima[faixa], 30f, 0f, layer);
                if (faixa >= 4) Asas(hero, "AsasDeBaixo", ombro - .16f, arma, baixo[faixa], -18f, .02f, layer);
                if (faixa >= 3) Luzinhas(asas, CorDaFaixa(arma), faixa >= 5 ? 26 : faixa >= 4 ? 16 : 9, layer);
            }
            int n = 0;
            foreach (var nivel in new[] { armadura, botas, luvas, cabeca })
            {
                if (nivel > 0) {
                    // MÍNIMO graphics (weak phones): only the smoke, no swirl or sparkles.
                    Fumaca(chao, CorDaFaixa(nivel), nivel, n, layer);
                    if (!PresentationQuality.Minimo) { Redemoinho(chao, CorDaFaixa(nivel), nivel, n, layer); Brilhos(chao, CorDaFaixa(nivel), nivel, n, layer); }
                }
                n++;
            }
            // The circle on the wall follows the weapon from +1: grey and small, growing and changing colour with every
            // band up to the big gold one at +12; same centre always. Every 30 s it fades out and back in slowly.
            if (faixa >= 1 && parede != null)
            {
                float[] tamanho = { 0, .85f, 1.0f, 1.15f, 1.3f, 1.5f }, luz = { 0, .35f, .45f, .55f, .62f, .7f };
                var centro = parede.InverseTransformPoint(chao.position + Vector3.up * 1.1f);
                var raiz = Raiz(parede, "Parede", new Vector3(centro.x, centro.y, 8.8f), Quaternion.identity, layer);
                var cor = Color.Lerp(Color.white, CorDaFaixa(arma), .75f); cor.a = luz[faixa];
                var c = Figura(raiz, "Runas", Textura("Estudio/Circulo_Runas"), MalhaCentral, cor, layer);
                c.localScale = new Vector3(tamanho[faixa], tamanho[faixa], 1);
                var g = c.gameObject.AddComponent<GirarRunas>(); g.Velocidade = 8f; g.Cor = cor;
            }
        }
        public static void Limpar(Transform root)
        {
            if (root == null) return;
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child != null && child != root && child.name.StartsWith(Prefixo)) { child.gameObject.SetActive(false); Object.Destroy(child.gameObject); }
        }

        static float T(int nivel) => Mathf.Clamp01(nivel / Topo);

        static Transform Raiz(Transform parent, string nome, Vector3 at, Quaternion rotation, int layer)
        {
            var t = new GameObject(Prefixo + nome).transform;
            t.SetParent(parent, false); t.localPosition = at; t.localRotation = rotation; t.gameObject.layer = layer;
            return t;
        }

        // A pair of wings from the picture: each wing's root sits on the back, between the shoulder blades; it opens
        // upward (the top pair) or down and out (the lower pair) and beats slowly.
        static string ImagemDaAsa(int nivel) { int f = Faixa(nivel); return f >= 5 ? "Estudio/Asa_Luz" : f == 4 ? "Estudio/Asa_Roxa" : f == 3 ? "Estudio/Asa_Azul" : "Estudio/Asa_Verde"; }
        static Transform Asas(Transform hero, string nome, float altura, int nivel, float comprimento, float abertura, float atras, int layer)
        {
            var costas = Raiz(hero, nome, new Vector3(0, altura - .08f, -.1f - atras), Quaternion.identity, layer);
            var cor = Color.Lerp(Color.white, CorDaFaixa(nivel), .5f); cor.a = Mathf.Lerp(.6f, .95f, T(nivel));
            for (int lado = -1; lado <= 1; lado += 2)
            {
                var pivo = Raiz(costas, "Asa", new Vector3(lado * .015f, 0, 0), Quaternion.identity, layer);
                var bater = pivo.gameObject.AddComponent<BaterDeAsa>(); bater.Lado = lado; bater.Ritmo = Faixa(nivel) >= 5 ? 2.6f : 1.6f;
                var imagem = Textura(ImagemDaAsa(nivel)); if (imagem == null) imagem = Textura("Estudio/Asa_Luz");
                var asa = Figura(pivo, "Pena", imagem, MalhaDaAsa, cor, layer);
                asa.localRotation = Quaternion.Euler(0, 0, lado * abertura);
                asa.localScale = new Vector3(lado * comprimento, comprimento, 1);
            }
            return costas;
        }

        // Pictures share one material each (Sprites/Default: alpha blend on every platform); the colour goes per object.
        static readonly System.Collections.Generic.Dictionary<Texture2D, Material> materiais = new System.Collections.Generic.Dictionary<Texture2D, Material>();
        static Transform Figura(Transform parent, string nome, Texture2D textura, Mesh malha, Color cor, int layer)
        {
            var t = Raiz(parent, nome, Vector3.zero, Quaternion.identity, layer);
            if (textura == null) return t;
            if (!materiais.TryGetValue(textura, out var m) || m == null) { m = new Material(Shader.Find("Sprites/Default")) { mainTexture = textura }; materiais[textura] = m; }
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = malha;
            var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            var bloco = new MaterialPropertyBlock(); bloco.SetColor("_Color", cor); r.SetPropertyBlock(bloco);
            return t;
        }
        static Texture2D Textura(string caminho) { var t = Resources.Load<Texture2D>(caminho); if (t != null) t.wrapMode = TextureWrapMode.Clamp; return t; }

        // The wing picture's root (the shoulder) is at its left edge, a third up: the mesh pivots there, one unit wide.
        static Mesh asaMalha, centroMalha;
        static Mesh MalhaDaAsa => asaMalha != null ? asaMalha : asaMalha = Quadro(.04f, .33f, 582f / 1024f);
        static Mesh MalhaCentral => centroMalha != null ? centroMalha : centroMalha = Quadro(.5f, .5f, 1f);
        static Mesh Quadro(float u0, float v0, float altura)
        {
            var m = new Mesh { name = "AuraQuadro" };
            float x0 = -u0, x1 = 1 - u0, y0 = -v0 * altura, y1 = (1 - v0) * altura;
            m.vertices = new[] { new Vector3(x0, y0), new Vector3(x1, y0), new Vector3(x0, y1), new Vector3(x1, y1) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static ParticleSystem Sistema(Transform parent, string nome, int layer, bool local)
        {
            var go = new GameObject(Prefixo + nome); go.transform.SetParent(parent, false); go.layer = layer;
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = EfeitosDeHabilidade.Brilho; renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var main = system.main;
            main.loop = true; main.playOnAwake = true; main.useUnscaledTime = true; main.maxParticles = 300; main.prewarm = true;
            main.simulationSpace = local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            var fade = system.colorOverLifetime; fade.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .25f), new GradientAlphaKey(.8f, .6f), new GradientAlphaKey(0, 1) });
            fade.color = g;
            return system;
        }

        // Motes of light drifting slowly up and off the wings (not flames).
        static void Luzinhas(Transform asas, Color cor, int quantas, int layer)
        {
            var s = Sistema(asas, "Luzinhas", layer, false);
            var main = s.main; main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.8f); main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.015f, .045f);
            main.startColor = new ParticleSystem.MinMaxGradient(Color.white, cor);
            var v = s.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
            v.x = new ParticleSystem.MinMaxCurve(-.04f, .04f); v.y = new ParticleSystem.MinMaxCurve(.06f, .18f); v.z = new ParticleSystem.MinMaxCurve(-.02f, .02f);
            var e = s.emission; e.rateOverTime = quantas;
            var shape = s.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(1.5f, .7f, .1f); shape.position = new Vector3(0, .3f, 0);
            s.Play();
        }

        // The magic smoke at the feet (the reference picture of 01/12): soft puffs of light rising slowly from the floor,
        // turning slowly around the hero and spreading out, gone by the waist. One stream per piece in its own colour, so
        // pieces of different levels mix their colours; all at +12 make it all gold. More, bigger and higher with every level.
        static Material fumaca;
        static void Fumaca(Transform chao, Color cor, int nivel, int ordem, int layer)
        {
            float t = T(nivel);
            var s = Sistema(chao, "Fumaca", layer, true);
            if (fumaca == null) { var tex = Textura("Estudio/Fumaca"); fumaca = new Material(EfeitosDeHabilidade.Brilho); if (tex != null) fumaca.mainTexture = tex; }
            var r = s.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = fumaca; r.sortingFudge = 2;
            s.transform.localPosition = new Vector3(0, .02f, 0); s.transform.localRotation = Quaternion.Euler(0, ordem * 90f + 45f, 0);
            var main = s.main; main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 4.2f); main.startSpeed = 0; main.maxParticles = 60;
            main.startSize = new ParticleSystem.MinMaxCurve(.22f, .34f + .12f * t);
            main.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            var c = cor; c.a = Mathf.Lerp(.16f, .3f, t);
            main.startColor = new ParticleSystem.MinMaxGradient(c, Color.Lerp(c, Color.white, .3f));
            var v = s.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local;
            v.x = new ParticleSystem.MinMaxCurve(0, 0); v.z = new ParticleSystem.MinMaxCurve(0, 0);
            float alto = Mathf.Lerp(.35f, .85f, t) / 3.6f;   // gone by the waist at +12
            v.y = new ParticleSystem.MinMaxCurve(alto * .6f, alto * 1.2f);
            v.orbitalY = new ParticleSystem.MinMaxCurve(ordem % 2 == 0 ? 1f : -1f);
            v.radial = new ParticleSystem.MinMaxCurve(.01f, .04f);   // spreading out
            var e = s.emission; e.rateOverTime = Mathf.Lerp(3, 7, t);
            // a ring away from the feet (Fabricio, 01/12: "mais larga, mais longe dos pés")
            var shape = s.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = .62f; shape.radiusThickness = .3f;
            shape.rotation = new Vector3(90, 0, 0); shape.arc = 360;
            var spin = s.rotationOverLifetime; spin.enabled = true; spin.z = new ParticleSystem.MinMaxCurve(-.4f, .4f);
            var fade = s.colorOverLifetime; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .2f), new GradientAlphaKey(.5f, .6f), new GradientAlphaKey(0, 1) });
            fade.color = g;
            var size = s.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .7f, 1, 1.5f));
            s.Play();
        }

        // The swirl (Fabricio's drawing of 01/12): a few heads of light running round the feet, away from them, leaving
        // soft trails that curl up like a whirlwind. Same colour and turning way as the piece's smoke.
        static void Redemoinho(Transform chao, Color cor, int nivel, int ordem, int layer)
        {
            float t = T(nivel);
            var s = Sistema(chao, "Redemoinho", layer, true);
            s.transform.localPosition = new Vector3(0, .03f, 0); s.transform.localRotation = Quaternion.Euler(0, ordem * 90f, 0);
            var main = s.main; main.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 3.4f); main.startSpeed = 0; main.maxParticles = 20;
            main.startSize = new ParticleSystem.MinMaxCurve(.03f, .05f);
            var c = cor; c.a = Mathf.Lerp(.5f, .85f, t);
            main.startColor = new ParticleSystem.MinMaxGradient(c, Color.Lerp(c, Color.white, .4f));
            var v = s.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local;
            v.x = new ParticleSystem.MinMaxCurve(0, 0); v.z = new ParticleSystem.MinMaxCurve(0, 0);
            v.y = new ParticleSystem.MinMaxCurve(.06f, .1f + .12f * t);
            v.orbitalY = new ParticleSystem.MinMaxCurve(ordem % 2 == 0 ? 1.7f : -1.7f);
            var e = s.emission; e.rateOverTime = Mathf.Lerp(1.2f, 3f, t);
            var shape = s.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = .66f; shape.radiusThickness = .15f;
            shape.rotation = new Vector3(90, 0, 0); shape.arc = 360;
            var trail = s.trails; trail.enabled = true; trail.mode = ParticleSystemTrailMode.PerParticle; trail.lifetime = new ParticleSystem.MinMaxCurve(.35f);
            trail.minVertexDistance = .02f; trail.worldSpace = false; trail.dieWithParticles = true; trail.inheritParticleColor = true;
            trail.widthOverTrail = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0, 1, 1)); trail.ratio = 1;
            var tg = new Gradient(); tg.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.8f, 1) });
            trail.colorOverTrail = new ParticleSystem.MinMaxGradient(tg);
            var r = s.GetComponent<ParticleSystemRenderer>(); r.trailMaterial = EfeitosDeHabilidade.Brilho;
            s.Play();
        }

        // The sparkles at the feet (Fabricio, 01/12: "são só brilhos, não uma névoa que roda"): small points of light
        // scattered around the feet, twinkling and rising gently to the waist, more and higher with every level; they do
        // not turn. One stream per piece, in the colour of its own Forge band (the colours mix).
        static void Brilhos(Transform chao, Color cor, int nivel, int ordem, int layer)
        {
            float t = T(nivel);
            var s = Sistema(chao, "Brilhos", layer, true);
            s.transform.localPosition = new Vector3(0, .02f, 0); s.transform.localRotation = Quaternion.Euler(0, ordem * 90f, 0);
            var main = s.main; main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3f); main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(.018f, .035f + .015f * t);
            var c = cor; c.a = Mathf.Lerp(.7f, 1f, t);
            main.startColor = new ParticleSystem.MinMaxGradient(c, Color.Lerp(c, Color.white, .6f));
            var v = s.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local;
            v.x = new ParticleSystem.MinMaxCurve(-.015f, .015f); v.z = new ParticleSystem.MinMaxCurve(-.015f, .015f);
            float alto = Mathf.Lerp(.35f, .9f, t) / 2.4f;   // to the waist at +12
            v.y = new ParticleSystem.MinMaxCurve(alto * .3f, alto * 1.2f);
            var e = s.emission; e.rateOverTime = Mathf.Lerp(5, 14, t);
            var shape = s.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = .5f; shape.radiusThickness = 1f;
            shape.rotation = new Vector3(90, 0, 0); shape.arc = 360;
            var fade = s.colorOverLifetime; var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                      new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .1f), new GradientAlphaKey(.55f, .55f), new GradientAlphaKey(0, 1) });
            fade.color = g;
            // twinkle: each point swells and shrinks a few times while it rises
            var pisca = new AnimationCurve(new Keyframe(0, .3f), new Keyframe(.12f, 1.2f), new Keyframe(.25f, .45f), new Keyframe(.4f, 1.1f),
                                           new Keyframe(.55f, .4f), new Keyframe(.7f, .9f), new Keyframe(.85f, .35f), new Keyframe(1, .2f));
            var size = s.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1, pisca);
            s.Play();
        }
    }

    // Beats a wing slowly.
    public sealed class BaterDeAsa : MonoBehaviour
    {
        public int Lado; public float Ritmo = 1.6f;
        void Update()
        {
            float a = Mathf.Sin(Time.unscaledTime * Ritmo) * 6f;
            transform.localRotation = Quaternion.Euler(0, Lado * (14f + a * .6f), Lado * a);
        }
    }

    // Turns a rune circle on its own face; every 30 s it fades out (1.3 s) and back in (1.3 s).
    public sealed class GirarRunas : MonoBehaviour
    {
        public float Velocidade; public Color Cor = Color.white;
        MeshRenderer r; MaterialPropertyBlock bloco;
        void Update()
        {
            transform.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * Velocidade);
            if (r == null) { r = GetComponent<MeshRenderer>(); bloco = new MaterialPropertyBlock(); if (r == null) return; }
            float ciclo = Time.unscaledTime % 30f, luz = ciclo < 2.6f ? (Mathf.Cos(ciclo / 2.6f * Mathf.PI * 2f) + 1f) * .5f : 1f;
            var c = Cor; c.a *= luz; bloco.SetColor("_Color", c); r.SetPropertyBlock(bloco);
        }
    }
}
