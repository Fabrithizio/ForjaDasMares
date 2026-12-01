using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares
{
    // The jagged burst behind a critical number (Fabricio, 30/11: "falta as pontas que todo crítico tem, que dão a
    // sensação de algo dolorido"). Sharp, uneven spikes, hot white-yellow in the middle and red at the tips.
    // Each Sortear() makes a new uneven shape, so two crits never look the same.
    public sealed class EstrelaDeCritico : MaskableGraphic
    {
        const int Pontas = 14;
        readonly float[] comprimento = new float[Pontas];
        public Color Miolo = new Color(1f, .97f, .75f, 1f), Ponta = new Color(.95f, .18f, .08f, 1f);

        protected override void Awake() { base.Awake(); raycastTarget = false; Sortear(); }

        public void Sortear()
        {
            for (int i = 0; i < Pontas; i++) comprimento[i] = i % 2 == 0 ? Random.Range(.8f, 1f) : Random.Range(.5f, .72f);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            Vector2 c = r.center; float raio = Mathf.Min(r.width, r.height) * .5f;
            var miolo = Miolo * color; var ponta = Ponta * color;
            vh.AddVert(c, miolo, Vector2.zero);
            float passo = Mathf.PI * 2 / Pontas;
            for (int i = 0; i < Pontas; i++)
            {
                float a = i * passo;
                // a spike: tip far out, two valleys close to the middle
                Vector2 tip = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * raio * comprimento[i];
                Vector2 vale = c + new Vector2(Mathf.Cos(a + passo * .5f), Mathf.Sin(a + passo * .5f)) * raio * .3f;
                vh.AddVert(tip, ponta, Vector2.zero);
                vh.AddVert(vale, Color.Lerp(miolo, ponta, .45f), Vector2.zero);
            }
            for (int i = 0; i < Pontas; i++)
            {
                int tip = 1 + i * 2, vale = tip + 1, valeAntes = i == 0 ? Pontas * 2 : tip - 1;
                vh.AddTriangle(0, valeAntes, tip);
                vh.AddTriangle(0, tip, vale);
            }
        }
    }
}
