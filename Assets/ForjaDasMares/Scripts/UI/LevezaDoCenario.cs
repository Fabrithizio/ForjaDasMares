using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace ForjaDasMares
{
    // Lighter scenery for the weak graphics modes (02/12/2026, measured on Fabricio's phone: the Nascente had 300–670
    // particles and ~250k triangles all the time; the city, 40 and ~90k).
    //  - Scenery particles (water, mist, falls, embers): fewer. MÍNIMO 40%, ECONÔMICO 60% (the flow; one-shot bursts of
    //    combat hits are kept, so blows still feel the same). The backpack studio (layer 31) has its own rule.
    //  - Small scenery (grass, flowers, pebbles, under 1,6 m): disappears when it is small on the screen (far away).
    //  - The ground (Unity Terrain) is swapped for its light twin, a plain mesh with one painted picture made while the
    //    game is built (ChaoLeveNaConstrucao), and casts no shadow. The test of 02/12/2026 showed the outdoor areas are held back by
    //    the cost of each pixel (a third of the resolution gave 30 FPS; menus, scripts, animation and physics changed
    //    nothing; without the Terrain: 30 FPS), and the ground covers most of the screen.
    // EQUILIBRADO and NÍTIDO: nothing changes. Applied when a scene opens and to effects that appear later.
    public sealed class LevezaDoCenario : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() { var go = new GameObject("LevezaDoCenario"); DontDestroyOnLoad(go); go.AddComponent<LevezaDoCenario>(); }

        static float FatorDeParticulas => PresentationQuality.Selected == 0 ? .4f : PresentationQuality.Selected == 1 ? .6f : 1f;
        static float SumirMiudos => PresentationQuality.Selected == 0 ? .05f : PresentationQuality.Selected == 1 ? .03f : 0f;
        const int CamadaDoEstudio = 31;
        readonly HashSet<int> vistos = new HashSet<int>();
        float proximo, segundaPassada = 3f;

        void OnEnable() { SceneManager.sceneLoaded += Abriu; }
        void OnDisable() { SceneManager.sceneLoaded -= Abriu; }
        void Abriu(Scene cena, LoadSceneMode modo) { vistos.Clear(); proximo = 0; Miudos(); segundaPassada = Time.unscaledTime + 3f; }
        void Start() { Miudos(); }

        void Update()
        {
            // a second look a few seconds after a scene opens: places build part of their scenery at start
            if (segundaPassada > 0 && Time.unscaledTime >= segundaPassada) { segundaPassada = 0; Miudos(); }
            if (modoDoChao >= 0 && modoDoChao != PresentationQuality.Selected) Miudos(); // the mode changed in the settings (ground and small things)
            if (Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + 2f;
            float f = FatorDeParticulas;
            if (f >= 1f) return;
            foreach (var p in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
            {
                if (p == null || p.gameObject.layer == CamadaDoEstudio || !vistos.Add(p.GetInstanceID())) continue;
                var e = p.emission;
                if (e.rateOverTimeMultiplier <= 0 && e.rateOverDistanceMultiplier <= 0) continue; // bursts only: combat
                e.rateOverTimeMultiplier *= f; e.rateOverDistanceMultiplier *= f;
                var m = p.main; m.maxParticles = Mathf.Max(4, Mathf.CeilToInt(m.maxParticles * f));
            }
        }

        // MÍNIMO and ECONÔMICO: the ground is the light twin made in the build (ChaoLeveNaConstrucao); the Terrain stops
        // drawing but keeps its collider. EQUILIBRADO and NÍTIDO: the normal Terrain. Without a twin (Play in the Editor)
        // only the lighter Terrain settings apply.
        int modoDoChao = -1;
        void Terreno()
        {
            int modo = PresentationQuality.Selected; modoDoChao = modo;
            bool leve = modo <= 1; int trocados = 0, semGemeo = 0;
            foreach (var t in FindObjectsByType<Terrain>(FindObjectsSortMode.None))
            {
                if (t == null) continue;
                var gemeo = t.transform.Find("ChaoLeve");
                var r = gemeo != null ? gemeo.GetComponent<MeshRenderer>() : null;
                if (r != null) { r.enabled = leve; t.drawHeightmap = !leve; if (leve) trocados++; }
                else if (leve) { semGemeo++; t.basemapDistance = 0; }
                t.drawTreesAndFoliage = modo > 0;
                if (leve) { t.heightmapPixelError = Mathf.Max(t.heightmapPixelError, 20); t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            }
            if (trocados > 0) Debug.Log("LEVEZA: chão leve em " + trocados + " terreno(s)");
            if (semGemeo > 0 && !Application.isEditor) Debug.LogWarning("LEVEZA: " + semGemeo + " terreno(s) sem chão leve — vai pesar no celular");
        }

        // Small things fade out with distance: a one-step LOD that hides them below a share of the screen height.
        // 08/12/2026: only scenery. Before, people made of small pieces (the walking residents), the Erva-luz, notes,
        // names and the "!"/"?" over people vanished too (Fabricio's test). Anything a person can click, read or talk to stays.
        readonly List<LODGroup> criados = new List<LODGroup>();
        float corteAplicado = -1;
        static bool DeGente(MeshRenderer r)
        {
            if (r.GetComponent<TextMesh>() != null) return true;
            var t = r.transform;
            for (int i = 0; t != null && i < 8; i++, t = t.parent)
                foreach (var c in t.GetComponents<MonoBehaviour>())
                {
                    if (c == null) continue;
                    var nome = c.GetType().Name;
                    if (nome == "WorldClickTarget" || nome == "TownResident" || nome == "NpcIdle" || nome == "PontoDeColeta" || nome == "Animator") return true;
                }
            return r.GetComponentInParent<Animator>() != null || r.GetComponentInParent<UnityEngine.AI.NavMeshAgent>() != null;
        }
        void Miudos()
        {
            Terreno();
            float corte = SumirMiudos;
            // the mode went up (EQUILIBRADO/NÍTIDO): everything that was hidden comes back
            if (corte <= 0)
            {
                foreach (var g in criados) if (g != null) Destroy(g);
                criados.Clear(); corteAplicado = -1; return;
            }
            if (!Mathf.Approximately(corte, corteAplicado))
                foreach (var g in criados) if (g != null) { var lods = g.GetLODs(); if (lods.Length == 1) { lods[0].screenRelativeTransitionHeight = corte; g.SetLODs(lods); } }
            corteAplicado = corte;
            int n = 0;
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (r == null || r.gameObject.layer == CamadaDoEstudio || r.GetComponentInParent<LODGroup>() != null) continue;
                if (r.GetComponentInParent<Canvas>() != null || r.GetComponentInParent<Health>() != null || DeGente(r)) continue;
                var tamanho = r.bounds.size;
                if (tamanho.magnitude > 1.6f || tamanho.magnitude < .01f) continue;
                var grupo = r.gameObject.AddComponent<LODGroup>();
                grupo.SetLODs(new[] { new LOD(corte, new Renderer[] { r }) });
                grupo.RecalculateBounds(); criados.Add(grupo);
                n++;
            }
            if (n > 0) Debug.Log("LEVEZA: " + n + " miudezas somem de longe (" + PresentationQuality.ModeName(PresentationQuality.Selected) + ")");
        }
    }
}
