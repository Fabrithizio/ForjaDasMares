using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // HUD pieces drawn in code in the game's own look (08/12/2026, Fabricio: wood + gold, like the Gemini phone picture),
    // made once and kept. When real art arrives (PNGs), it replaces these.
    //  · Anel: a wooden ring with gold rims around the portrait, with two thick empty tubes (life outside, Fôlego inside),
    //    a little gold bell on the top left and a gold knob on the bottom left;
    //  · Placa: a dark wooden plank with a gold frame and a pointed gold cap on the right;
    //  · Plaquinha: the small gold-framed plaque for the level;
    //  · Selo: the round wooden badge with a gold rim behind the "!" and "?" over people.
    // Measures of the ring (texture of 512 px, centre 256): portrait up to 128, inner tube 140–178, outer tube 190–232.
    public static class HudMadeira
    {
        // 08/12/2026 (Fabricio): no bell on the life ring, on PC or phone
        const bool ComSino = false;
        // With the painted art (Resources/HUD/Madeira, 08/12/2026) the ring is PC01_Anel; the radii below were measured on it
        // (in a 512 px scale). Without it, the ring drawn in code.
        public static Texture2D Arte(string nome) => Resources.Load<Texture2D>("HUD/Madeira/" + nome);
        static int temArte = -1;
        public static bool ComArte { get { if (temArte < 0) temArte = Arte("PC01_Anel") != null ? 1 : 0; return temArte == 1; } }
        public static float Furo => ComArte ? 134 : 128;
        public static float Dentro0 => ComArte ? 149 : 140;
        public static float Dentro1 => ComArte ? 170 : 178;
        public static float Fora0 => ComArte ? 199 : 190;
        public static float Fora1 => ComArte ? 221 : 232;
        static Texture2D anel, enfeites, placa, plaquinha, selo;
        // the bell and the knob in a texture of their own, drawn over the bars (the life bar runs under the bell)
        public static Texture2D Enfeites() { if (ComArte) return null; if (enfeites == null) enfeites = Desenhar(true, "HudEnfeites"); return enfeites; }

        static readonly Color Madeira = new Color(.46f, .29f, .15f), MadeiraEscura = new Color(.27f, .16f, .08f);
        static readonly Color OuroClaro = new Color(1f, .87f, .5f), OuroEscuro = new Color(.62f, .41f, .15f), Cano = new Color(.07f, .045f, .03f);

        static Color Ouro(float luz) => Color.Lerp(OuroEscuro, OuroClaro, Mathf.Clamp01(luz));
        static Color Veio(float x, float y, float escala)
        {
            float n = Mathf.PerlinNoise(x * escala * .02f, y * escala * .22f) * .6f + Mathf.PerlinNoise(x * escala * .09f, y * escala * .9f) * .4f;
            float faixa = .5f + .5f * Mathf.Sin((y * escala * .35f) + n * 9f);
            return Color.Lerp(MadeiraEscura, Madeira, .45f + .4f * faixa + .15f * n);
        }
        static float Borda(float d, float a, float b) => Mathf.Clamp01(d - a + .5f) * Mathf.Clamp01(b - d + .5f); // 1 inside [a,b], soft 1 px edges

        public static Texture2D Anel()
        {
            var arte = Arte("PC01_Anel"); if (arte != null) return arte;
            if (anel == null) anel = Desenhar(false, "HudAnel"); return anel;
        }
        static Texture2D Desenhar(bool soEnfeites, string nome)
        {
            const int n = 512; float c = 255.5f; var px = new Color[n * n];
            Vector2 sino = c * Vector2.one + new Vector2(Mathf.Cos(135 * Mathf.Deg2Rad), Mathf.Sin(135 * Mathf.Deg2Rad)) * 236; // top-left (y up)
            Vector2 botao = c * Vector2.one + new Vector2(Mathf.Cos(225 * Mathf.Deg2Rad), Mathf.Sin(225 * Mathf.Deg2Rad)) * 236;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = x - c, dy = y - c, d = Mathf.Sqrt(dx * dx + dy * dy), ang = Mathf.Atan2(dy, dx);
                    float luz = .55f + .45f * (dy / Mathf.Max(1, d)); // lighter on top
                    Color cor = Color.clear;
                    if (!soEnfeites && d <= 254)
                    {
                        // wood body (turned rings), then gold rims and the two tubes
                        cor = Veio(ang * 60, d, 1); cor.a = 1;
                        cor *= .85f + .25f * luz; cor.a = 1;
                        if (d < Furo) cor = new Color(.1f, .07f, .05f, 1);
                        float ouro = Mathf.Max(Borda(d, Furo, Furo + 7), Mathf.Max(Borda(d, Dentro1 + 2, Dentro1 + 7), Mathf.Max(Borda(d, Fora1 + 1, Fora1 + 7), Borda(d, 246, 254))));
                        if (ouro > 0) cor = Color.Lerp(cor, Ouro(luz + .2f * Mathf.Sin(ang * 3)), ouro);
                        float cano = Mathf.Max(Borda(d, Dentro0, Dentro1), Borda(d, Fora0, Fora1));
                        if (cano > 0)
                        {
                            float meio = d < 184 ? Mathf.InverseLerp(Dentro0, Dentro1, d) : Mathf.InverseLerp(Fora0, Fora1, d);
                            var fundo = Cano * (1.3f - .6f * Mathf.Abs(meio - .5f) * 2); fundo.a = 1;
                            cor = Color.Lerp(cor, fundo, cano);
                        }
                        // little gold studs on the wood band, every 30°
                        float passo = Mathf.Repeat(ang * Mathf.Rad2Deg + 15, 30) - 15;
                        if (d > 237 && d < 245 && Mathf.Abs(passo) < 2.2f) cor = Color.Lerp(cor, Ouro(luz + .3f), .9f);
                        cor.a = Mathf.Clamp01(254.5f - d);
                    }
                    // the bell (top left) and the knob (bottom left), over the rim
                    Vector2 p = new Vector2(x, y);
                    float db = Vector2.Distance(p, sino), dk = Vector2.Distance(p, botao);
                    if (soEnfeites && dk < 30) { var k = Ouro(.6f + (y - botao.y) / 60f); k = Color.Lerp(new Color(.25f, .15f, .06f), k, Mathf.Clamp01(26 - dk)); k.a = Mathf.Clamp01(30.5f - dk); cor = Color.Lerp(cor, k, k.a); if (dk < 6 || (Mathf.Abs(x - botao.x) < 3 && dk < 16) || (Mathf.Abs(y - botao.y) < 3 && dk < 16)) cor = Color.Lerp(cor, new Color(.25f, .14f, .05f, 1), .9f); }
                    // bell: a dome on top of a flared skirt, with a clapper
                    Vector2 q = p - sino; float sx = Mathf.Abs(q.x);
                    bool cupula = q.y > -4 && q.y < 26 && sx < 18 - (q.y > 10 ? (q.y - 10) * .55f : 0) + (q.y < 0 ? 4 : 0);
                    bool aba = q.y >= -12 && q.y <= -4 && sx < 24;
                    bool alca = q.y >= 26 && q.y < 34 && sx < 5;
                    bool badalo = Vector2.Distance(q, new Vector2(0, -16)) < 6;
                    if (ComSino && soEnfeites && (cupula || aba || alca || badalo)) { var b = Ouro(.45f + q.y / 50f + (q.x < 0 ? .15f : -.1f)); b.a = 1; if (badalo) b = OuroEscuro * .8f; b.a = 1; cor = b; }
                    px[y * n + x] = cor;
                }
            return Fazer(px, n, n, nome);
        }

        public static Texture2D Placa()
        {
            if (placa != null) return placa;
            const int w = 640, h = 150; var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float ponta = x > w - 70 ? (x - (w - 70)) / 70f : 0; // pointed right end
                    float meia = h * .5f, alt = meia * (1 - ponta * .75f);
                    float dy = Mathf.Abs(y - meia + .5f);
                    if (dy > alt) { px[y * w + x] = Color.clear; continue; }
                    float bordaV = alt - dy, bordaH = x;
                    var cor = Veio(x, y, 1); cor *= .78f; cor.a = 1;
                    float luz = (float)y / h;
                    if (bordaV < 9 || bordaH < 9) cor = Ouro(.35f + luz * .7f);
                    else if (bordaV < 12 || bordaH < 12) cor = new Color(.18f, .1f, .04f, 1);
                    if (ponta > 0 && bordaV < 14) cor = Ouro(.4f + luz * .6f);
                    if (x > w - 52 && dy < alt - 10) cor = Ouro(.45f + luz * .5f - Mathf.Abs(y - meia) / 120f); // the gold cap
                    cor.a = Mathf.Clamp01(alt - dy + .5f);
                    px[y * w + x] = cor;
                }
            placa = Fazer(px, w, h, "HudPlaca"); return placa;
        }

        public static Texture2D Plaquinha()
        {
            var arte = Arte("PC03_PlaquinhaNivel"); if (arte != null) return arte;
            if (plaquinha != null) return plaquinha;
            const int w = 160, h = 64; var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float corte = Mathf.Min(x, w - 1 - x); float dy = Mathf.Abs(y - h * .5f + .5f);
                    if (dy > h * .5f - Mathf.Max(0, 14 - corte)) { px[y * w + x] = Color.clear; continue; }
                    var cor = new Color(.32f, .16f, .08f, 1);
                    float borda = Mathf.Min(corte, h * .5f - dy);
                    if (borda < 6) cor = Ouro(.3f + (float)y / h * .7f);
                    px[y * w + x] = cor;
                }
            plaquinha = Fazer(px, w, h, "HudNivel"); return plaquinha;
        }

        public static Texture2D Selo()
        {
            if (selo != null) return selo;
            const int n = 128; float c = 63.5f; var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                    if (d > 63) { px[y * n + x] = Color.clear; continue; }
                    var cor = Veio(x * 2, y * 2, 1) * .75f; cor.a = 1;
                    if (d > 52) cor = Ouro(.35f + (y - c) / 128f + .4f);
                    else if (d > 49) cor = new Color(.15f, .08f, .03f, 1);
                    cor.a = Mathf.Clamp01(63.5f - d);
                    px[y * n + x] = cor;
                }
            selo = Fazer(px, n, n, "HudSelo"); return selo;
        }

        // A painted piece cut in nine (corners keep their size, the middle stretches): borda in pixels of the art,
        // escala = how big the art's pixels show on the HUD (0.5 = half).
        static readonly System.Collections.Generic.Dictionary<string, Sprite> fatias = new System.Collections.Generic.Dictionary<string, Sprite>();
        public static Image Peca(RectTransform r, string nome, Vector4 borda, float escala)
        {
            var t = Arte(nome); if (t == null) return null;
            string chave = nome + borda;
            if (!fatias.TryGetValue(chave, out var sp) || sp == null)
            { sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect, borda); fatias[chave] = sp; }
            var img = r.gameObject.AddComponent<Image>(); img.sprite = sp; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f / Mathf.Max(.01f, escala); img.raycastTarget = false;
            return img;
        }
        public static RawImage Figura(RectTransform pai, string nome, string arte, Vector2 ancora, Vector2 pos, Vector2 tam)
        {
            var t = Arte(arte); if (t == null) return null;
            var r = RusticHudTheme.Rect(pai, nome, ancora, pos, tam);
            var img = r.gameObject.AddComponent<RawImage>(); img.texture = t; img.raycastTarget = false; return img;
        }

        static Texture2D Fazer(Color[] px, int w, int h, string nome)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = nome, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
            t.SetPixels(px); t.Apply(true, false); return t;
        }
    }
}
