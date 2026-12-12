using System;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace ForjaDasMares.Networking
{
    // The group that stays (11/12/2026, Fabricio: "quando você está em um grupo e sai do jogo e voltar, continuar no
    // mesmo grupo é importante"). The group lives on the server (Cloud Code script "Grupos" + Cloud Save), not in the
    // room: who is in it and which room is open now.
    //  · Opening the game (in an area, out of any room): if your group has an open room, you go into it; if not, your
    //    game opens one and tells the server, so the others come into yours when they open the game.
    //  · Whoever keeps the room tells the server every 25 s; a room nobody renewed for 45 s counts as closed.
    //  · Entering a friend's room with the code makes you part of his group (and takes you out of the old one).
    //  · Only the SAIR DO GRUPO button takes you out of the group. Closing the game does not.
    public sealed class GrupoNaNuvem : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() { var go = new GameObject("GrupoNaNuvem"); DontDestroyOnLoad(go); go.AddComponent<GrupoNaNuvem>(); }

        RedeDoJogo rede; bool ligado, ocupado; float proximaVolta = 8, proximaBatida, procurarMundo; bool temMundo;
        string codigoQueFalhou = "", trocarPara = "";
        public static int Membros { get; private set; }

        void Update()
        {
            if (rede == null)
            {
                rede = RedeDoJogo.Atual; if (rede == null) return;
                rede.SalaAberta += Abriu; rede.EntrarFalhou += Falhou; rede.DeixouOGrupo += Deixou;
            }
            if (Time.unscaledTime >= procurarMundo) { procurarMundo = Time.unscaledTime + 1; temMundo = FindFirstObjectByType<RegionalWorld>() != null; }
            if (!temMundo) return;

            if (rede.Estado == RedeDoJogo.Fase.Fora && trocarPara.Length > 0) { var c = trocarPara; trocarPara = ""; rede.Entrar(c); return; }
            if (rede.Estado == RedeDoJogo.Fase.Fora && !ocupado && Time.unscaledTime >= proximaVolta) { proximaVolta = Time.unscaledTime + 15; Voltar(); }
            if (rede.Estado == RedeDoJogo.Fase.NaSala && rede.SouAnfitriao && !ocupado && Time.unscaledTime >= proximaBatida) { proximaBatida = Time.unscaledTime + 25; Sessao(false); }
        }

        // ---------------- what the game does ----------------
        async void Voltar()
        {
            ocupado = true;
            try
            {
                var r = await Chamar("meu", "{}");
                if (r == null) { proximaVolta = Time.unscaledTime + 120; return; }   // no server (or no script yet): try much later
                if (!r.ok || !r.TemGrupo) { Membros = 0; proximaVolta = Time.unscaledTime + 60; return; }
                Membros = r.grupo.membros != null ? r.grupo.membros.Length : 0;
                if (Membros < 2) { proximaVolta = Time.unscaledTime + 60; return; }   // alone in it: nothing to go back to
                if (rede.Estado != RedeDoJogo.Fase.Fora) return;
                if (r.grupo.codigo.Length > 0 && r.grupo.host != r.eu && r.grupo.codigo != codigoQueFalhou)
                { rede.Sistema("Voltando para o seu grupo..."); rede.Entrar(r.grupo.codigo); }
                else { rede.Sistema("Abrindo a sala do seu grupo..."); rede.CriarSala(); }
            }
            finally { ocupado = false; }
        }

        void Abriu(bool criei)
        {
            if (criei) { proximaBatida = Time.unscaledTime + 25; Sessao(true); }
            else Juntar(rede.Codigo, rede.HostDaSessao);
        }
        void Falhou(string codigo) { codigoQueFalhou = codigo ?? ""; proximaVolta = Time.unscaledTime + 2; }
        async void Deixou() { Membros = 0; await Chamar("sair", "{}"); }

        [Serializable] class DSessao { public string codigo; public bool forcar; }
        [Serializable] class DJuntar { public string host, codigo; }

        async void Sessao(bool agoraMesmo)
        {
            if (string.IsNullOrEmpty(rede.Codigo)) return;
            bool forcar = codigoQueFalhou.Length > 0;
            var r = await Chamar("sessao", JsonUtility.ToJson(new DSessao { codigo = rede.Codigo, forcar = forcar }));
            if (r == null || !r.ok) return;
            codigoQueFalhou = "";
            if (r.TemGrupo) Membros = r.grupo.membros != null ? r.grupo.membros.Length : 0;
            // someone of the group already keeps a live room: close this one and go there
            if (r.outra && r.TemGrupo && r.grupo.codigo.Length > 0 && rede.Jogadores <= 1)
            {
                rede.Sistema("Seu grupo já está numa sala. Indo para ela...");
                trocarPara = r.grupo.codigo; rede.Sair(false);
            }
        }

        async void Juntar(string codigo, string host)
        {
            if (string.IsNullOrEmpty(codigo) || string.IsNullOrEmpty(host)) return;
            for (int tentativa = 0; tentativa < 3; tentativa++)
            {
                var r = await Chamar("juntar", JsonUtility.ToJson(new DJuntar { host = host, codigo = codigo }));
                if (r != null && r.ok) { if (r.TemGrupo) Membros = r.grupo.membros != null ? r.grupo.membros.Length : 0; return; }
                await Task.Delay(3000);   // the room's keeper may not have told the server yet
            }
        }

        void OnApplicationQuit()
        {
            // the room closes with you: tell the server, so the others don't try to come into a dead room
            if (rede != null && rede.Estado == RedeDoJogo.Fase.NaSala && rede.SouAnfitriao) _ = Chamar("fim", "{}");
        }

        // ---------------- the server call (same way as the Mercado) ----------------
        const string ProjetoPadrao = "d8fae52c-f0ba-4d51-8e2b-faf465d77c7a";
        static string Projeto => string.IsNullOrEmpty(Application.cloudProjectId) ? ProjetoPadrao : Application.cloudProjectId;

        [Serializable] class Envelope { public Resposta output; }
        [Serializable] public class Membro { public string id, nome; }
        [Serializable] public class Grupo { public string id = "", lider = "", codigo = "", host = ""; public Membro[] membros; }
        [Serializable] public class Resposta
        {
            public bool ok, outra; public string erro = "", eu = ""; public long agora; public Grupo grupo;
            public bool TemGrupo => grupo != null && !string.IsNullOrEmpty(grupo.id);
        }

        static async Task<Resposta> Chamar(string acao, string dadosJson)
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            catch (Exception e) { Debug.LogWarning("GRUPO login: " + e.Message); return null; }
            string corpo = "{\"params\":{\"acao\":\"" + acao + "\",\"dados\":" + (string.IsNullOrEmpty(dadosJson) ? "{}" : dadosJson) + "}}";
            using (var req = new UnityWebRequest("https://cloud-code.services.api.unity.com/v1/projects/" + Projeto + "/scripts/Grupos", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(corpo));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("Authorization", "Bearer " + AuthenticationService.Instance.AccessToken);
                req.timeout = 15;
                var fim = new TaskCompletionSource<bool>();
                req.SendWebRequest().completed += _ => fim.TrySetResult(true);
                await fim.Task;
                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning("GRUPO " + acao + ": " + req.responseCode + " " + req.error + " " + req.downloadHandler.text);
                    return null;
                }
                try { return JsonUtility.FromJson<Envelope>(req.downloadHandler.text)?.output; }
                catch (Exception e) { Debug.LogWarning("GRUPO json: " + e.Message); return null; }
            }
        }
    }
}
