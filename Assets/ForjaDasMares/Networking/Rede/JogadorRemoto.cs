using System.Collections.Generic;
using UnityEngine;

namespace ForjaDasMares.Networking
{
    // Another player, drawn on this phone (09/12/2026). Only while he is in the same area as you.
    // His body is a copy of your hero object with everything that plays removed (no input, movement, combat or
    // colliders): only the model, the animation and the weapon in hand, driven by his messages. The position is drawn
    // a tenth of a second behind, between two messages, so it moves smoothly even with an uneven connection.
    public sealed class JogadorRemoto : MonoBehaviour
    {
        public string Nome { get; private set; } = "";
        public RedeDoJogo.Pacote Ultimo { get; private set; }
        public Transform Corpo => corpo != null ? corpo.transform : null;
        bool tem;

        struct Amostra { public float t; public Vector3 pos; public float giro; }
        readonly List<Amostra> amostras = new List<Amostra>();
        const float Atraso = .1f;

        GameObject corpo; HeroPresentation visual; HeroEquipment equip; Health vida; TextMesh placa;
        string armaMostrada; int versaoDoCorpo = -1; RegionalWorld mundo;

        public void Receber(RedeDoJogo.Pacote p)
        {
            Ultimo = p; tem = true; Nome = string.IsNullOrEmpty(p.nome) ? "Jogador" : p.nome;
            amostras.Add(new Amostra { t = Time.unscaledTime, pos = p.pos, giro = p.giro });
            if (amostras.Count > 30) amostras.RemoveAt(0);
        }

        void Update()
        {
            if (mundo == null) mundo = FindFirstObjectByType<RegionalWorld>();
            bool mesmaArea = tem && mundo != null && mundo.Hero != null && Ultimo.cena == mundo.gameObject.scene.name;
            if (!mesmaArea) { if (corpo != null) Destroy(corpo); corpo = null; return; }
            if (corpo == null && !Criar()) return;

            // position: between the two messages around "now - Atraso"
            float alvo = Time.unscaledTime - Atraso; Vector3 pos = amostras[amostras.Count - 1].pos; float giro = amostras[amostras.Count - 1].giro;
            for (int i = amostras.Count - 1; i > 0; i--)
            {
                var a = amostras[i - 1]; var b = amostras[i];
                if (a.t <= alvo && alvo <= b.t)
                {
                    float k = Mathf.InverseLerp(a.t, b.t, alvo);
                    pos = Vector3.Lerp(a.pos, b.pos, k); giro = Mathf.LerpAngle(a.giro, b.giro, k); break;
                }
            }
            // a jump far away (teleport, area entry): no sliding across the map
            if ((corpo.transform.position - pos).sqrMagnitude > 25 * 25) corpo.transform.position = pos;
            corpo.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, giro, 0));

            var u = Ultimo;
            visual.ApplyReplica((HeroState)u.estado, u.progresso, u.variante, u.versao, u.impacto, u.carga);
            if (vida != null) vida.SetReplicaState(Mathf.Max(1, u.vida), Mathf.Max(1, u.vidaMax));
            if (u.arma != armaMostrada || ExpedicionarioCorpo.Version != versaoDoCorpo) MostrarArma();
            if (placa != null)
            {
                var cam = Camera.main;
                if (cam != null) placa.transform.rotation = Quaternion.LookRotation(placa.transform.position - cam.transform.position);
                string texto = Nome + "\n" + u.vida + " / " + u.vidaMax; if (placa.text != texto) placa.text = texto;
            }
        }

        void MostrarArma()
        {
            if (equip == null || mundo == null) return;
            var inv = mundo.GetComponent<RegionalInventory>();
            var def = inv != null && inv.Catalog != null && !string.IsNullOrEmpty(Ultimo.arma) ? inv.Catalog.Find(Ultimo.arma) : null;
            equip.MostrarArmasRemotas(def);
            armaMostrada = Ultimo.arma; versaoDoCorpo = ExpedicionarioCorpo.Version;
        }

        static readonly System.Type[] Manter =
        {
            typeof(Transform), typeof(Renderer), typeof(MeshFilter), typeof(Animator), typeof(HeroPresentation), typeof(HeroModelView),
            typeof(Health), typeof(HeroEquipment), typeof(EquipmentMeshView), typeof(ParticleSystem), typeof(LODGroup),
        };
        static bool Fica(Component c) { foreach (var t in Manter) if (t.IsInstanceOfType(c)) return true; return false; }

        bool Criar()
        {
            var molde = mundo.Hero.gameObject;
            var caixa = new GameObject("CaixaDoRemoto"); caixa.SetActive(false);
            corpo = Instantiate(molde, caixa.transform);
            corpo.name = "Remoto_" + Nome;
            // weapons out of the copied body first (they hang in its hand), then the copied body goes: the right one is
            // made again for this player (ExpedicionarioCorpo, with his gender)
            equip = corpo.GetComponent<HeroEquipment>();
            if (equip != null) equip.SoltarArmas(corpo.transform);
            foreach (var t in corpo.GetComponentsInChildren<Transform>(true)) if (t != null && t.name == "Expedicionario") DestroyImmediate(t.gameObject);
            // everything that plays goes: scripts first, then physics and the rest
            for (int passo = 0; passo < 3; passo++)
                foreach (var c in corpo.GetComponentsInChildren<Component>(true))
                {
                    if (c == null || Fica(c)) continue;
                    if (passo == 0 && !(c is MonoBehaviour)) continue;
                    DestroyImmediate(c);
                }
            foreach (var t in corpo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
            visual = corpo.GetComponent<HeroPresentation>(); vida = corpo.GetComponent<Health>();
            if (visual == null) { Destroy(caixa); corpo = null; return false; }
            visual.ReplicaGender = Ultimo.genero;
            visual.MostrarComoReplica(mundo.Hero.Selected);
            corpo.transform.SetParent(null, false);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(corpo, mundo.gameObject.scene);
            Destroy(caixa);
            corpo.transform.position = amostras.Count > 0 ? amostras[amostras.Count - 1].pos : Ultimo.pos;
            corpo.AddComponent<ExpedicionarioCorpo>();
            armaMostrada = null; versaoDoCorpo = -1;
            // name and life above the head
            var go = new GameObject("Placa"); go.transform.SetParent(corpo.transform, false); go.transform.localPosition = Vector3.up * 2.35f;
            placa = go.AddComponent<TextMesh>(); placa.anchor = TextAnchor.LowerCenter; placa.alignment = TextAlignment.Center;
            placa.characterSize = .06f; placa.fontSize = 48; placa.color = new Color(.62f, .9f, 1f);
            var fonte = Resources.Load<Font>("Fontes/Alegreya/static/Alegreya-Medium") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            placa.font = fonte; go.GetComponent<MeshRenderer>().sharedMaterial = fonte.material;
            return true;
        }

        void OnDestroy() { if (corpo != null) Destroy(corpo); }
    }
}
