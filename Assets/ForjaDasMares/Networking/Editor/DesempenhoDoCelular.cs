using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Networking.PlayerConnection;
using UnityEngine;
using UnityEngine.Networking.PlayerConnection;

namespace ForjaDasMares.Networking.Editor
{
    // Receives the lines of MedidorDeDesempenho from the phone (test build, connected by cable to this Editor) and writes
    // them to Logs/desempenho.txt, so the measurements can be read without anyone copying numbers (02/12/2026).
    [InitializeOnLoad]
    static class DesempenhoDoCelular
    {
        static readonly string Arquivo = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/desempenho.txt"));
        static DesempenhoDoCelular()
        {
            EditorConnection.instance.Initialize();
            // Each recompile runs this again on the same connection: take the old listener off first, or every line is
            // written once per recompile (the file had each line 12 times).
            EditorConnection.instance.Unregister(MedidorDeDesempenho.Canal, Receber);
            EditorConnection.instance.Register(MedidorDeDesempenho.Canal, Receber);
        }
        static string ultima;
        static void Receber(MessageEventArgs args)
        {
            // Old listeners can survive a recompile: a line equal to the last one is the same line again.
            string texto = Encoding.UTF8.GetString(args.data);
            if (texto == ultima) return;
            ultima = texto;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Arquivo));
                File.AppendAllText(Arquivo, texto + Environment.NewLine);
            }
            catch (Exception e) { Debug.LogWarning("DESEMPENHO: não consegui gravar o arquivo: " + e.Message); }
        }
    }
}
