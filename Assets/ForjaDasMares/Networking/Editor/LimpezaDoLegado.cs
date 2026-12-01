#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForjaDasMares.Networking.Editor
{
    // The big clean-up of everything old (Fabricio, 30/11/2026: "não quero nada legado").
    // Two steps, so nothing is deleted before he sees the list:
    //   1) LISTA: finds what the game does not use and writes Logs/limpeza-legado.txt (nothing is deleted).
    //   2) APAGAR: after his ok, moves to the trash exactly the files of that list that are still unused.
    // "Not used" = no build scene, nothing in Resources and no project setting depends on it, AND no code (game or
    // tools) mentions it by name: the tools load the original models (Modelo.fbx of each weapon) by path to build the
    // weapons, so those stay.
    [InitializeOnLoad]
    static class LimpezaDoLegado
    {
        // 1 = make the list. 2 = delete what is on the list (only after Fabricio's ok).
        static readonly int Etapa = 2; // 30/11 11:29: Fabricio approved groups A and B (group C, his own art and the FX pack, was taken out of the list)
        const string Pref = "Forja.LimpezaDoLegado.Etapa";
        const string Relatorio = "Logs/limpeza-legado.txt", Lista = "Logs/limpeza-legado-lista.txt";
        static readonly string[] Genericos = { "Modelo", "Textura", "Malha", "Material", "Icone", "Icon", "Albedo", "Normal", "Base", "Mesh" };

        static LimpezaDoLegado() { EditorApplication.update += Tentar; }

        static void Tentar()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            EditorApplication.update -= Tentar;
            if (EditorPrefs.GetInt(Pref, 0) >= Etapa) return;
            EditorPrefs.SetInt(Pref, Etapa);
            if (Etapa == 1) FazerLista(); else Apagar();
        }

        [MenuItem("Forja/Projeto/Limpeza do legado · fazer a lista (não apaga)")]
        static void FazerLista()
        {
            var sobra = SemUso(out var codigo);
            var texto = new StringBuilder();
            texto.AppendLine("Limpeza do legado · " + System.DateTime.Now.ToString("dd/MM/yyyy HH:mm") + " · NADA FOI APAGADO AINDA");
            texto.AppendLine("Vai para a lixeira só depois do ok do Fabricio (etapa 2).");
            texto.AppendLine();
            long total = 0;
            foreach (var grupo in sobra.GroupBy(Grupo).OrderByDescending(g => g.Sum(Tamanho)))
            {
                long soma = grupo.Sum(Tamanho); total += soma;
                texto.AppendLine("== " + grupo.Key + "  (" + grupo.Count() + " arquivos, " + Mb(soma) + ")");
                foreach (var p in grupo.OrderBy(x => x)) texto.AppendLine("   " + p);
                texto.AppendLine();
            }
            texto.Insert(0, "TOTAL: " + sobra.Count + " arquivos, " + Mb(total) + "\n");
            File.WriteAllText(Relatorio, texto.ToString());
            File.WriteAllLines(Lista, sobra);
            Debug.Log("LIMPEZA DO LEGADO: lista pronta em " + Relatorio + " (" + sobra.Count + " arquivos). Nada foi apagado.");
        }

        static void Apagar()
        {
            if (!File.Exists(Lista)) { Debug.LogWarning("LIMPEZA DO LEGADO: não há lista aprovada."); return; }
            var aprovados = new HashSet<string>(File.ReadAllLines(Lista).Where(l => l.Length > 0));
            // Only what is still unused now (something may have started being used since the list).
            var agora = new HashSet<string>(SemUso(out _));
            var apagar = aprovados.Where(agora.Contains).ToArray();
            var falhas = new List<string>();
            AssetDatabase.MoveAssetsToTrash(apagar, falhas);
            int pastas = ApagarPastasVazias("Assets");
            AssetDatabase.Refresh();
            File.AppendAllText(Relatorio, "\n\nAPAGADO em " + System.DateTime.Now.ToString("dd/MM/yyyy HH:mm") + ": " + (apagar.Length - falhas.Count) + " arquivos para a lixeira, " + pastas + " pastas vazias." +
                (falhas.Count > 0 ? "\nNão foi possível: " + string.Join(", ", falhas) : "") +
                "\nFicaram de fora (passaram a ser usados): " + string.Join(", ", aprovados.Where(a => !agora.Contains(a))));
            Debug.Log("LIMPEZA DO LEGADO: " + (apagar.Length - falhas.Count) + " arquivos foram para a lixeira.");
        }

        static List<string> SemUso(out string codigo)
        {
            // What the game uses: build scenes, Resources, render settings, app icons and their dependencies.
            var raizes = new List<string>();
            raizes.AddRange(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path));
            var todos = AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/")).ToArray();
            raizes.AddRange(todos.Where(p => p.Contains("/Resources/")));
            AdicionarObjeto(raizes, GraphicsSettings.defaultRenderPipeline);
            for (int i = 0; i < QualitySettings.names.Length; i++) AdicionarObjeto(raizes, QualitySettings.GetRenderPipelineAssetAt(i));
            foreach (var icone in PlayerSettings.GetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, IconKind.Any)) AdicionarObjeto(raizes, icone);
            var usados = new HashSet<string>(AssetDatabase.GetDependencies(raizes.ToArray(), true));

            // Every line of code (game and tools): what it names stays.
            var textos = todos.Where(p => p.EndsWith(".cs")).ToDictionary(p => p, p => File.ReadAllText(p));
            codigo = string.Join("\n", textos.Values);
            string texto = codigo;

            var sobra = new List<string>();
            foreach (var p in todos)
            {
                if (AssetDatabase.IsValidFolder(p) || usados.Contains(p) || Protegido(p)) continue;
                string nome = Path.GetFileNameWithoutExtension(p);
                if (p.EndsWith(".cs"))
                {
                    // A script stays if any other code names one of the types it declares (or it is part of a
                    // partial class, or declares nothing we can read).
                    var tipos = Regex.Matches(textos[p], @"\b(?:class|struct|enum|interface)\s+(\w+)").Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
                    if (tipos.Count == 0 || Regex.IsMatch(textos[p], @"\bpartial\s+class\b") || textos[p].Contains("RuntimeInitializeOnLoadMethod")) continue;
                    bool citado = false;
                    foreach (var tipo in tipos)
                    {
                        var regra = new Regex(@"\b" + Regex.Escape(tipo) + @"\b");
                        foreach (var o in textos) if (o.Key != p && regra.IsMatch(o.Value)) { citado = true; break; }
                        if (citado) break;
                    }
                    if (!citado) sobra.Add(p);
                    continue;
                }
                if (p.EndsWith(".shader") && CitaShader(p, texto)) continue;
                bool generico = Genericos.Any(g => nome.StartsWith(g, System.StringComparison.OrdinalIgnoreCase));
                string pasta = Path.GetFileName(Path.GetDirectoryName(p));
                if (!generico && nome.Length >= 4 && texto.Contains(nome)) continue;
                if (generico && texto.Contains(pasta)) continue;
                sobra.Add(p);
            }
            return sobra;
        }

        static bool CitaShader(string caminho, string codigo)
        {
            var m = Regex.Match(File.ReadAllText(caminho), "Shader\\s+\"([^\"]+)\"");
            return m.Success && codigo.Contains(m.Groups[1].Value);
        }

        // Never touched: project settings, the network list, streamed video, tool code, packages' editor parts, docs.
        static bool Protegido(string p) =>
            p.StartsWith("Assets/Settings/") || p.StartsWith("Assets/StreamingAssets/") || p == "Assets/DefaultNetworkPrefabs.asset" ||
            p.Contains("/Editor/") || p.EndsWith(".asmdef") || p.EndsWith(".asmref") || p.EndsWith(".inputactions") && p.Contains("InputSystem_Actions") ||
            p.EndsWith("CREDITOS.txt") || p.EndsWith(".unity") && EditorBuildSettings.scenes.Any(s => s.path == p);

        static void AdicionarObjeto(List<string> lista, Object objeto)
        {
            if (objeto == null) return;
            string caminho = AssetDatabase.GetAssetPath(objeto);
            if (!string.IsNullOrEmpty(caminho)) lista.Add(caminho);
        }

        static string Grupo(string p)
        {
            var partes = p.Split('/');
            return partes.Length > 3 && partes[1] == "ForjaDasMares" ? string.Join("/", partes.Take(4)) : string.Join("/", partes.Take(Mathf.Min(3, partes.Length - 1)));
        }

        static long Tamanho(string p) { try { return new FileInfo(p).Length; } catch { return 0; } }
        static string Mb(long bytes) => (bytes / 1048576f).ToString("0.0") + " MB";

        static int ApagarPastasVazias(string raiz)
        {
            int n = 0;
            foreach (var sub in AssetDatabase.GetSubFolders(raiz)) n += ApagarPastasVazias(sub);
            if (raiz != "Assets" && !Directory.EnumerateFileSystemEntries(raiz).Any(e => !e.EndsWith(".meta")))
                if (AssetDatabase.MoveAssetToTrash(raiz)) n++;
            return n;
        }
    }
}
#endif
