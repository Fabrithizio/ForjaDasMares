using System;
using System.Collections.Generic;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Networking.PlayerConnection;
using UnityEngine.SceneManagement;
namespace ForjaDasMares.Networking
{
    // Performance probe for test builds (02/12/2026): every 2 s it measures the frame (FPS, slowest 5%, CPU and GPU time),
    // what is drawn (draw calls, SetPass, triangles), memory, garbage per frame and live particles, and sends one line to
    // the Unity Editor over the cable (EditorConnection → Logs/desempenho.txt, see DesempenhoDoCelular). Also in the
    // device log under "DESEMPENHO". Only in test builds on the device (never in the Editor or the final game).
    // 02/12/2026 (w160): the line also shows the work of the main thread ("scripts") and of the render thread ("envio"),
    // apart from the waiting. And the first time the player enters an outdoor area (scene "Area_...") the probe runs a
    // TEST by itself: after 10 s, every 8 s it turns one thing off and measures again — screen menus off, picture at a
    // third of the resolution, no camera at all (only scripts), time stopped (no animation and physics), no ground
    // (Terrain) — then puts all back. The lines say "TESTE <step>". Stand still during the minute of the test.
    public sealed class MedidorDeDesempenho : MonoBehaviour
    {
        public static readonly Guid Canal = new Guid("5f1d1c7e-8a2b-4c51-9a77-2f0b6a1d4e90");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() { if (Application.isEditor || !Debug.isDebugBuild) return; var go = new GameObject("MedidorDeDesempenho"); DontDestroyOnLoad(go); go.hideFlags = HideFlags.HideInHierarchy; go.AddComponent<MedidorDeDesempenho>(); }

        ProfilerRecorder draws, setpass, tris, main, gc, sistema;
        readonly float[] quadros = new float[240]; int n;
        float proximo; readonly FrameTiming[] tempos = new FrameTiming[1]; double gpuSoma, cpuSoma, mainSoma, renderSoma; int gpuN;
        readonly StringBuilder linha = new StringBuilder(256);

        // The test: one step every 8 s.
        static readonly string[] Etapas = { "normal", "sem menus na tela", "resolucao 1/3", "sem camera (so scripts)", "tempo parado (sem animacao e fisica)", "sem o chao (Terrain)", "normal de novo" };
        readonly HashSet<string> testadas = new HashSet<string>();
        int etapa = -1; float proximaEtapa; string cenaDoTeste;
        // 04/12/2026: the automatic TEST (it turns things off for a minute) only runs when asked in the test panel,
        // so a real playthrough on the phone is not disturbed. The 2-second lines keep going (they change nothing).
        public static bool TesteAoEntrar;
        static MedidorDeDesempenho atual;
        public static bool Existe => atual != null;
        public static void TestarAgora() { if (atual != null && atual.etapa < 0) { atual.cenaDoTeste = SceneManager.GetActiveScene().name; atual.etapa = 0; atual.proximaEtapa = Time.unscaledTime + 3f; } }
        readonly List<Canvas> canvasDesligados = new List<Canvas>();
        readonly List<Camera> camerasDesligadas = new List<Camera>();
        readonly List<Terrain> terrenosDesligados = new List<Terrain>();
        float escalaAntiga = -1, tempoAntigo = 1;

        void OnEnable()
        {
            draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            setpass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
            gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            sistema = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
            SceneManager.activeSceneChanged += CenaMudou;
            atual = this;
        }
        void OnDisable()
        {
            SceneManager.activeSceneChanged -= CenaMudou;
            Desfazer();
            draws.Dispose(); setpass.Dispose(); tris.Dispose(); main.Dispose(); gc.Dispose(); sistema.Dispose();
        }
        void CenaMudou(Scene antes, Scene depois)
        {
            if (etapa >= 0) { Desfazer(); etapa = -1; Enviar("TESTE interrompido: mudou de lugar"); }
            if (TesteAoEntrar && depois.name.StartsWith("Area_") && !testadas.Contains(depois.name)) { testadas.Add(depois.name); cenaDoTeste = depois.name; etapa = 0; proximaEtapa = Time.unscaledTime + 10f; }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0 && dt < 1 && n < quadros.Length) quadros[n++] = dt * 1000f;
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, tempos) > 0 && tempos[0].cpuFrameTime > 0)
            {
                gpuSoma += tempos[0].gpuFrameTime; cpuSoma += tempos[0].cpuFrameTime;
                mainSoma += tempos[0].cpuMainThreadFrameTime - tempos[0].cpuMainThreadPresentWaitTime;
                renderSoma += tempos[0].cpuRenderThreadFrameTime; gpuN++;
            }
            if (etapa >= 0 && Time.unscaledTime >= proximaEtapa) ProximaEtapa();
            if (Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + 2f;
            if (n == 0) return;
            float soma = 0; for (int i = 0; i < n; i++) soma += quadros[i];
            Array.Sort(quadros, 0, n); float p95 = quadros[Mathf.Clamp(Mathf.CeilToInt(n * .95f) - 1, 0, n - 1)], media = soma / n;
            int particulas = 0, sistemas = 0;
            foreach (var p in FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)) if (p.isPlaying) { sistemas++; particulas += p.particleCount; }
            linha.Clear();
            linha.Append("DESEMPENHO ").Append(DateTime.Now.ToString("HH:mm:ss")).Append(" | ").Append(SceneManager.GetActiveScene().name)
                .Append(" | ").Append(PresentationQuality.ModeName(PresentationQuality.Selected));
            if (etapa > 0) linha.Append(" | TESTE ").Append(Etapas[etapa - 1]);
            linha.Append(" | fps ").Append((1000f / media).ToString("0")).Append(" p95 ").Append(p95.ToString("0.0")).Append("ms")
                .Append(" | cpu ").Append(gpuN > 0 ? (cpuSoma / gpuN).ToString("0.0") : (main.Valid ? (Media(main) / 1e6).ToString("0.0") : "?")).Append("ms")
                .Append(" gpu ").Append(gpuN > 0 ? (gpuSoma / gpuN).ToString("0.0") : "?").Append("ms")
                .Append(" scripts ").Append(gpuN > 0 ? (mainSoma / gpuN).ToString("0.0") : "?").Append("ms")
                .Append(" envio ").Append(gpuN > 0 ? (renderSoma / gpuN).ToString("0.0") : "?").Append("ms")
                .Append(" | draws ").Append(draws.LastValue).Append(" setpass ").Append(setpass.LastValue).Append(" tris ").Append((tris.LastValue / 1000).ToString()).Append("k")
                .Append(" | lixo/quadro ").Append((gc.LastValue / 1024).ToString()).Append("KB mem ").Append((sistema.LastValue / 1048576).ToString()).Append("MB")
                .Append(" | particulas ").Append(particulas).Append(" em ").Append(sistemas)
                .Append(" | tela ").Append(Screen.width).Append("x").Append(Screen.height);
            Enviar(linha.ToString());
            n = 0; gpuSoma = cpuSoma = mainSoma = renderSoma = 0; gpuN = 0;
        }

        void ProximaEtapa()
        {
            Desfazer();
            etapa++;
            if (etapa > Etapas.Length) { etapa = -1; Enviar("TESTE fim em " + cenaDoTeste); return; }
            proximaEtapa = Time.unscaledTime + 8f;
            // Throw away the frames of the change itself: measure only the steady part of each step.
            n = 0; gpuSoma = cpuSoma = mainSoma = renderSoma = 0; gpuN = 0; proximo = Time.unscaledTime + 3f;
            Enviar("TESTE passo " + etapa + ": " + Etapas[etapa - 1]);
            switch (etapa)
            {
                case 2:
                    foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c.enabled && c.isRootCanvas) { c.enabled = false; canvasDesligados.Add(c); }
                    break;
                case 3:
                    if (EscalaDaImagem != null) { escalaAntiga = (float)EscalaDaImagem.GetValue(QualitySettings.renderPipeline); EscalaDaImagem.SetValue(QualitySettings.renderPipeline, Mathf.Max(.1f, escalaAntiga / 3f)); }
                    break;
                case 4:
                    foreach (var cam in Camera.allCameras) if (cam.enabled) { cam.enabled = false; camerasDesligadas.Add(cam); }
                    break;
                case 5:
                    tempoAntigo = Time.timeScale; Time.timeScale = 0;
                    break;
                case 6:
                    foreach (var t in FindObjectsByType<Terrain>(FindObjectsSortMode.None)) if (t.enabled) { t.enabled = false; terrenosDesligados.Add(t); }
                    break;
            }
        }
        // The picture resolution of the pipeline in use. This assembly does not reference URP, so it is reached by name.
        static System.Reflection.PropertyInfo EscalaDaImagem
        {
            get { var rp = QualitySettings.renderPipeline; return rp == null ? null : rp.GetType().GetProperty("renderScale"); }
        }
        // Puts back whatever the current step turned off.
        void Desfazer()
        {
            foreach (var c in canvasDesligados) if (c != null) c.enabled = true;
            canvasDesligados.Clear();
            foreach (var cam in camerasDesligadas) if (cam != null) cam.enabled = true;
            camerasDesligadas.Clear();
            foreach (var t in terrenosDesligados) if (t != null) t.enabled = true;
            terrenosDesligados.Clear();
            if (escalaAntiga > 0 && EscalaDaImagem != null) EscalaDaImagem.SetValue(QualitySettings.renderPipeline, escalaAntiga);
            escalaAntiga = -1;
            if (etapa == 5) Time.timeScale = tempoAntigo;
        }
        void Enviar(string texto)
        {
            Debug.Log(texto);
            if (PlayerConnection.instance.isConnected) PlayerConnection.instance.Send(Canal, Encoding.UTF8.GetBytes(texto));
        }
        static double Media(ProfilerRecorder r)
        {
            int c = r.Count; if (c == 0) return 0; double s = 0;
            for (int i = 0; i < c; i++) s += r.GetSample(i).Value;
            return s / c;
        }
    }
}
