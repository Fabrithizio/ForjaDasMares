using System.Collections.Generic;
using UnityEngine;

namespace ForjaDasMares.Networking
{
    // The orange-roofed house on the east side of the Refúgio (next to Daro) becomes the Leilão (10/12/2026):
    // a "LEILÃO" sign over the door, the whole house lights up under the mouse, and clicking it (or walking to it and
    // pressing Usar) opens PainelDoLeilao. Added at runtime when the town has a house at that spot.
    public sealed class CasaDoLeilao : MonoBehaviour
    {
        // 11/12/2026: the same for the Salão das Ligas — the inn on the west side, by the west gate (Fabricio's picture).
        struct Predio { public Vector3 lugar; public string nome, placa; public System.Action abrir; }
        static readonly Predio[] Predios =
        {
            new Predio { lugar = new Vector3(28, 0, -8), nome = "Leilão", placa = "LEILÃO", abrir = PainelDoLeilao.Abrir },          // CidadeNovaInstaller: "CasaA" (28,0,-8)
            new Predio { lugar = new Vector3(-25, 0, 6), nome = "Salão das Ligas", placa = "SALÃO DAS LIGAS", abrir = () => PainelDeRede.AbrirNaAba(2) }, // "Estalagem" (-25,0,6)
        };
        Predio predio;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Ganchar() { UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, __) => Procurar(); Procurar(); }

        static void Procurar()
        {
            if (FindFirstObjectByType<TownHub>() == null || FindFirstObjectByType<CasaDoLeilao>() != null) return;
            var todos = FindObjectsByType<Transform>(FindObjectsSortMode.None);
            foreach (var p in Predios)
            {
                Transform casa = null; float melhor = 2.5f * 2.5f;
                foreach (var t in todos)
                {
                    if (!(t.name.StartsWith("Casa") || t.name.StartsWith("Estalagem")) || t.parent == null || t.parent.name.StartsWith("Casa") || t.parent.name.StartsWith("Estalagem")) continue;
                    var d = t.position - p.lugar; d.y = 0;
                    if (d.sqrMagnitude < melhor) { melhor = d.sqrMagnitude; casa = t; }
                }
                if (casa != null) casa.gameObject.AddComponent<CasaDoLeilao>().predio = p;
            }
        }

        WorldClickTarget alvo;
        void Start()
        {
            var pecas = new List<Renderer>();
            foreach (var r in GetComponentsInChildren<Renderer>()) if (!(r is ParticleSystemRenderer)) pecas.Add(r);
            if (pecas.Count == 0) return;
            var caixa = pecas[0].bounds; foreach (var r in pecas) caixa.Encapsulate(r.bounds);

            // the door side faces the centre of the town
            var frente = -new Vector3(transform.position.x, 0, transform.position.z).normalized;
            if (frente.sqrMagnitude < .1f) frente = transform.forward;
            float raio = Mathf.Max(caixa.extents.x, caixa.extents.z);
            var porta = new Vector3(caixa.center.x, transform.position.y, caixa.center.z) + frente * (raio * .8f + 1.2f);
            if (UnityEngine.AI.NavMesh.SamplePosition(porta, out var chao, 4, UnityEngine.AI.NavMesh.AllAreas)) porta = chao.position;

            var uso = new GameObject("UsoLeilao"); uso.transform.position = porta;
            uso.transform.rotation = Quaternion.LookRotation(new Vector3(caixa.center.x, porta.y, caixa.center.z) - porta);
            uso.transform.SetParent(transform, true);
            alvo = uso.AddComponent<WorldClickTarget>(); alvo.Configure(predio.nome, 4f);
            alvo.Realce = pecas.ToArray();
            alvo.ClicavelEmVolta(raio * .85f, caixa.center);
            var abrir = predio.abrir; alvo.Interacting += _ => abrir?.Invoke();
            WorldClickTarget.Extras.Add(alvo);

            // the sign
            var placa = new GameObject("PlacaLeilao").AddComponent<TextMesh>();
            placa.transform.SetParent(transform, false);
            placa.transform.position = new Vector3(caixa.center.x, caixa.max.y + .9f, caixa.center.z) + frente * raio * .3f;
            placa.text = predio.placa; placa.fontSize = 64; placa.characterSize = .09f; placa.anchor = TextAnchor.MiddleCenter;
            placa.color = new Color(1f, .78f, .32f);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null) { placa.font = font; placa.GetComponent<MeshRenderer>().sharedMaterial = font.material; }
            placa.gameObject.AddComponent<OlharCamera>();
        }
        void OnDestroy() { if (alvo != null) WorldClickTarget.Extras.Remove(alvo); }
    }
}
