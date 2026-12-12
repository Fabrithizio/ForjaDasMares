using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ForjaDasMares.Networking.Editor
{
    // 12/12/2026 (Fabricio: "tem um áudio de batida bem baixo repetindo o tempo todo"): while the game plays in the
    // Editor, notes every sound that starts (and every loop that comes round again): the clip, the object that plays
    // it, its volume, whether it loops, how far it is from the ears. Every 2 s it writes the list, most repeated first,
    // to Logs/sons-tocando.txt (Claude reads it from there). Editor only; nothing of this goes into the game.
    [InitializeOnLoad]
    static class EspiaoDeSom
    {
        sealed class Registro { public string clip, onde; public int vezes; public bool loop; public float volume, distancia, espacial; public double ultima; }
        static readonly Dictionary<string, Registro> vistos = new Dictionary<string, Registro>();
        static readonly Dictionary<int, (bool tocando, int clip, float tempo)> antes = new Dictionary<int, (bool, int, float)>();
        static double proximaOlhada, proximaEscrita, comecou;

        static EspiaoDeSom()
        {
            EditorApplication.update += Olhar;
            EditorApplication.playModeStateChanged += m => { if (m == PlayModeStateChange.EnteredPlayMode) { vistos.Clear(); antes.Clear(); comecou = EditorApplication.timeSinceStartup; } };
        }

        // Off by default (the "tec tec" was found on 12/12); turn on from the menu when hunting a sound again.
        const string Chave = "Forja.EspiaoDeSom";
        static bool Ligado => EditorPrefs.GetBool(Chave, false);
        [MenuItem("Forja/Sons/Anotar os sons que tocam (Logs/sons-tocando.txt)")]
        static void Trocar() { EditorPrefs.SetBool(Chave, !Ligado); Debug.Log("ESPIAO DE SOM " + (Ligado ? "ligado" : "desligado")); }
        [MenuItem("Forja/Sons/Anotar os sons que tocam (Logs/sons-tocando.txt)", true)]
        static bool Marcar() { Menu.SetChecked("Forja/Sons/Anotar os sons que tocam (Logs/sons-tocando.txt)", Ligado); return true; }

        static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }

        static void Olhar()
        {
            if (!Ligado || !EditorApplication.isPlaying || EditorApplication.isPaused) return;
            double agora = EditorApplication.timeSinceStartup;
            if (agora < proximaOlhada) return;
            proximaOlhada = agora + .05;
            var ouvido = Object.FindFirstObjectByType<AudioListener>();
            foreach (var s in Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            {
                if (s == null) continue;
                int id = s.GetInstanceID(); int clip = s.clip != null ? s.clip.GetInstanceID() : 0;
                antes.TryGetValue(id, out var a);
                bool tocando = s.isPlaying;
                float tempo = s.clip != null ? s.time : 0;   // a source without a plain clip warns on .time
                bool comecouAgora = tocando && (!a.tocando || a.clip != clip || tempo + .05f < a.tempo);
                antes[id] = (tocando, clip, tempo);
                if (!comecouAgora) continue;
                string nome = s.clip != null ? s.clip.name : "(PlayOneShot, sem clip fixo)";
                string onde = Caminho(s.transform);
                string chave = nome + " | " + onde;
                if (!vistos.TryGetValue(chave, out var r)) vistos[chave] = r = new Registro { clip = nome, onde = onde };
                r.vezes++; r.loop = s.loop; r.volume = s.volume; r.espacial = s.spatialBlend; r.ultima = agora - comecou;
                r.distancia = ouvido != null ? Vector3.Distance(ouvido.transform.position, s.transform.position) : -1;
            }
            if (agora >= proximaEscrita) { proximaEscrita = agora + 2; Escrever(agora - comecou); }
        }

        static void Escrever(double segundos)
        {
            var sb = new StringBuilder();
            sb.AppendLine("SONS em " + segundos.ToString("0") + " s de jogo (" + System.DateTime.Now.ToString("HH:mm:ss") + ") — mais repetidos primeiro");
            foreach (var r in vistos.Values.OrderByDescending(x => x.vezes))
                sb.AppendLine(r.vezes.ToString().PadLeft(4) + "x  " + r.clip + "  · vol " + r.volume.ToString("0.00") + (r.loop ? " · LOOP" : "") +
                    " · 3D " + r.espacial.ToString("0.0") + " · " + (r.distancia < 0 ? "?" : r.distancia.ToString("0") + " m") +
                    " · última aos " + r.ultima.ToString("0") + " s\n        " + r.onde);
            try { Directory.CreateDirectory("Logs"); File.WriteAllText(Path.Combine("Logs", "sons-tocando.txt"), sb.ToString()); } catch { }
        }
    }
}
