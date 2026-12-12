using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace ForjaDasMares.Networking
{
    // The bag on the server, 1st step (11/12/2026, Fabricio: "faz o de salvar no server, já adianta para depois").
    //  · Every save of your character (bag, equipment, level, missions) sends a copy to the server (Cloud Code script
    //    "Mochila"), at most every 30 s, and at once when the game goes to the background or closes.
    //  · Opening the game: if this device lost the save (and the server has one of this same account), it comes back.
    // Next steps: a real login (the same account on any device) and then the server DECIDING the bag (loot, forge,
    // shop, mail and auction change it there first; the phone only shows it).
    public sealed class MochilaNaNuvem : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() { var go = new GameObject("MochilaNaNuvem"); DontDestroyOnLoad(go); go.AddComponent<MochilaNaNuvem>(); }

        public static string Situacao { get; private set; } = "";
        string pendente, contaPendente; float podeEnviarEm; bool enviando, conferiu; float conferirEm = 3;

        void OnEnable() { ProfileStore.Salvou += Salvou; }
        void OnDisable() { ProfileStore.Salvou -= Salvou; }

        static string Conta => CampaignHome.LocalAccountId;
        static string Caminho()
        {
            var pasta = CampaignHome.LocalAccountFolder; var conta = Conta;
            if (string.IsNullOrEmpty(pasta) || !Guid.TryParseExact(conta, "N", out var g)) return null;
            return Path.GetFullPath(Path.Combine(pasta, g.ToString("N"), "progress-v2.json"));
        }

        void Salvou(string caminho, string texto)
        {
            var meu = Caminho();
            if (meu == null || !string.Equals(Path.GetFullPath(caminho), meu, StringComparison.OrdinalIgnoreCase)) return;   // only your character's save
            pendente = texto; contaPendente = Conta;
        }

        void Update()
        {
            if (!conferiu && Time.unscaledTime >= conferirEm) { conferirEm = Time.unscaledTime + 5; Conferir(); }
            if (pendente != null && !enviando && Time.unscaledTime >= podeEnviarEm) Enviar();
        }
        void OnApplicationPause(bool pausado) { if (pausado && pendente != null && !enviando) Enviar(); }
        void OnApplicationQuit() { if (pendente != null && !enviando) Enviar(); }

        [Serializable] class DSalvar { public string conta, envelope; }
        [Serializable] class Envelope { public Resposta output; }
        [Serializable] class Resposta { public bool ok, tem; public string erro = "", conta = "", envelope = ""; public long salvoEm; }

        async void Enviar()
        {
            enviando = true; podeEnviarEm = Time.unscaledTime + 30;
            string texto = pendente, conta = contaPendente; pendente = null;
            try
            {
                var r = await Chamar("salvar", JsonUtility.ToJson(new DSalvar { conta = conta, envelope = texto }));
                if (r == null || !r.ok) { if (pendente == null) { pendente = texto; contaPendente = conta; } Situacao = r == null ? "sem conexão" : r.erro; }
                else Situacao = "salvo no servidor";
            }
            finally { enviando = false; }
        }

        // Before the area loads: a device without the save gets it back from the server (same account only).
        async void Conferir()
        {
            var caminho = Caminho(); if (caminho == null) return;   // no character yet: look again later
            conferiu = true;
            if (File.Exists(caminho) || File.Exists(caminho + ".bak")) return;
            var r = await Chamar("baixar", "{}");
            if (r == null || !r.ok || !r.tem || r.conta != Conta || string.IsNullOrEmpty(r.envelope)) return;
            if (File.Exists(caminho)) return;   // the game made a new one meanwhile: keep it
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(caminho));
                File.WriteAllText(caminho, r.envelope, new UTF8Encoding(false));
                Situacao = "salvamento recuperado do servidor";
                Debug.Log("MOCHILA: salvamento recuperado do servidor em " + caminho);
            }
            catch (Exception e) { Debug.LogWarning("MOCHILA: não deu para gravar o salvamento recuperado: " + e.Message); }
        }

        // ---------------- the server call (same way as the Mercado) ----------------
        const string ProjetoPadrao = "d8fae52c-f0ba-4d51-8e2b-faf465d77c7a";
        static string Projeto => string.IsNullOrEmpty(Application.cloudProjectId) ? ProjetoPadrao : Application.cloudProjectId;
        static async Task<Resposta> Chamar(string acao, string dadosJson)
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            catch (Exception e) { Debug.LogWarning("MOCHILA login: " + e.Message); return null; }
            string corpo = "{\"params\":{\"acao\":\"" + acao + "\",\"dados\":" + (string.IsNullOrEmpty(dadosJson) ? "{}" : dadosJson) + "}}";
            using (var req = new UnityWebRequest("https://cloud-code.services.api.unity.com/v1/projects/" + Projeto + "/scripts/Mochila", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(corpo));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("Authorization", "Bearer " + AuthenticationService.Instance.AccessToken);
                req.timeout = 25;
                var fim = new TaskCompletionSource<bool>();
                req.SendWebRequest().completed += _ => fim.TrySetResult(true);
                await fim.Task;
                if (req.result != UnityWebRequest.Result.Success) { Debug.LogWarning("MOCHILA " + acao + ": " + req.responseCode + " " + req.error); return null; }
                try { return JsonUtility.FromJson<Envelope>(req.downloadHandler.text)?.output; }
                catch (Exception e) { Debug.LogWarning("MOCHILA json: " + e.Message); return null; }
            }
        }
    }
}
