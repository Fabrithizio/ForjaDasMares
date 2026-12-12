using System;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace ForjaDasMares.Networking
{
    // The phone's side of the Correio, the Leilão and the Âmbar (10/12/2026).
    // Everything of value lives on the server (Unity Cloud Code script "Mercado" + Cloud Save): the Âmbar balance,
    // the letters and the auction lots. The phone only asks ("send this letter", "bid this much") and shows the answer.
    // Items: the item leaves the bag first and only then goes to the server; if the server says no, it comes back.
    // (The bag itself still lives on the phone until the inventory moves to the server — the next step of the online.)
    public sealed class Mercado : MonoBehaviour
    {
        public static Mercado Atual { get; private set; }
        public int Ambar { get; private set; }
        public int CartasNovas { get; private set; }
        public bool Conectado { get; private set; }
        public string UltimoErro { get; private set; } = "";
        public event Action Mudou;
        long diferencaDoRelogio;   // server ms - phone ms
        public long AgoraNoServidor => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + diferencaDoRelogio;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() { if (Atual != null) return; var go = new GameObject("Mercado"); DontDestroyOnLoad(go); Atual = go.AddComponent<Mercado>(); }

        // ---------------- the server call ----------------
        const string ProjetoPadrao = "d8fae52c-f0ba-4d51-8e2b-faf465d77c7a";
        static string Projeto => string.IsNullOrEmpty(Application.cloudProjectId) ? ProjetoPadrao : Application.cloudProjectId;

        static async Task<bool> Login()
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
                return true;
            }
            catch (Exception e) { Debug.LogWarning("MERCADO login: " + e.Message); return false; }
        }

        [Serializable] class Envelope { public Resposta output; }
        [Serializable] public class Resposta
        {
            public bool ok; public string erro = ""; public int ambar; public long agora; public int novas; public string eu = ""; public bool arrematou;
            public Carta[] cartas; public Lote[] lotes; public ItemInstance item; public Lote lote;
            public bool TemItem => item != null && !string.IsNullOrEmpty(item.instanceId);
        }
        [Serializable] public class Carta
        {
            public string id, tipo, estado, de, deNome, paraNome, titulo, texto; public ItemInstance item; public int ambar, preco; public long expira, enviada; public bool lida;
            public bool TemItem => item != null && !string.IsNullOrEmpty(item.instanceId);
            public bool Cobranca => tipo == "cobranca";
        }
        [Serializable] public class Lote
        {
            public string id, vendedor, vendedorNome, nomeItem, categoria, quemLance, quemLanceNome; public ItemInstance item;
            public int raridade, forja, inicial, final, lance; public long expira, criado;
            public int LanceMinimo => lance > 0 ? Mathf.CeilToInt(lance * 1.05f) : inicial;
        }

        async Task<Resposta> Chamar(string acao, string dadosJson)
        {
            if (!await Login()) return Falha("Sem conexão com o servidor.");
            string corpo = "{\"params\":{\"acao\":\"" + acao + "\",\"dados\":" + (string.IsNullOrEmpty(dadosJson) ? "{}" : dadosJson) + "}}";
            using (var req = new UnityWebRequest("https://cloud-code.services.api.unity.com/v1/projects/" + Projeto + "/scripts/Mercado", "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(corpo));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("Authorization", "Bearer " + AuthenticationService.Instance.AccessToken);
                req.timeout = 20;
                var fim = new TaskCompletionSource<bool>();
                req.SendWebRequest().completed += _ => fim.TrySetResult(true);
                await fim.Task;
                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning("MERCADO " + acao + ": " + req.responseCode + " " + req.error + " " + req.downloadHandler.text);
                    Conectado = false;
                    return Falha(req.responseCode == 404 ? "O servidor do mercado ainda não foi instalado (script Mercado)." : "Sem resposta do servidor. Tente de novo.");
                }
                Resposta r = null;
                try { r = JsonUtility.FromJson<Envelope>(req.downloadHandler.text)?.output; } catch (Exception e) { Debug.LogWarning("MERCADO json: " + e.Message); }
                if (r == null) return Falha("Resposta estranha do servidor.");
                Conectado = true;
                if (r.ok) { Ambar = r.ambar; if (r.agora > 0) diferencaDoRelogio = r.agora - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); }
                UltimoErro = r.ok ? "" : r.erro;
                Mudou?.Invoke();
                return r;
            }
        }
        Resposta Falha(string erro) { UltimoErro = erro; Mudou?.Invoke(); return new Resposta { ok = false, erro = erro }; }

        // JSON for the "dados" parameter.
        [Serializable] class DNome { public string nome; }
        [Serializable] class DId { public string id; }
        [Serializable] class DQuantidade { public int quantidade; }
        [Serializable] class DEnviar { public string para, titulo, texto; public ItemInstance item; public int ambar, preco, horas; }
        [Serializable] class DAnunciar { public ItemInstance item; public string nomeItem, categoria; public int raridade, inicial, final, horas; }
        [Serializable] class DLance { public string id; public int valor; }
        [Serializable] class DBusca { public string categoria, busca; }
        static string J(object o) => JsonUtility.ToJson(o);

        // ---------------- the game side ----------------
        public static ProfileService Servico() { var inv = FindFirstObjectByType<RegionalInventory>(); return inv != null ? inv.Service : null; }
        public static ProgressionCatalog Catalogo() { var inv = FindFirstObjectByType<RegionalInventory>(); return inv != null ? inv.Catalog : null; }

        float proximaChecagem; string ultimoMundo;
        void Update()
        {
            // once per area (and every 2 minutes): sign in, register the character's name, count new letters
            var w = FindFirstObjectByType<RegionalWorld>();
            string agora = w != null ? w.gameObject.scene.name : "";
            if (w == null) return;
            if (agora != ultimoMundo || Time.unscaledTime > proximaChecagem) { ultimoMundo = agora; proximaChecagem = Time.unscaledTime + 120; Entrar(); }
        }
        async void Entrar()
        {
            var r = await Chamar("entrar", J(new DNome { nome = CampaignHome.CharacterName }));
            if (r.ok) { CartasNovas = r.novas; Mudou?.Invoke(); }
        }

        public Task<Resposta> Saldo() => Chamar("saldo", null);
        public Task<Resposta> AmbarDeTeste(int quantos) => Chamar("ambarTeste", J(new DQuantidade { quantidade = quantos }));

        public async Task<Resposta> Cartas()
        {
            var r = await Chamar("cartas", null);
            if (r.ok && r.cartas != null) { int n = 0; foreach (var c in r.cartas) if (!c.lida) n++; CartasNovas = n; Mudou?.Invoke(); }
            return r;
        }
        public Task<Resposta> Ler(string id) => Chamar("ler", J(new DId { id = id }));
        public Task<Resposta> Apagar(string id) => Chamar("apagar", J(new DId { id = id }));
        public Task<Resposta> Recusar(string id) => Chamar("recusar", J(new DId { id = id }));
        public async Task<Resposta> Pegar(Carta c) => await Receber("pegar", c.id, c.TemItem);
        public async Task<Resposta> Aceitar(Carta c) => await Receber("aceitar", c.id, c.TemItem);

        // The item arrives in the bag; check the space first, so the server never hands over an item that can't fit.
        async Task<Resposta> Receber(string acao, string id, bool temItem)
        {
            var s = Servico();
            if (temItem && (s == null || !s.CabeNaMochila)) return Falha("Mochila cheia: libere um espaço primeiro.");
            var r = await Chamar(acao, J(new DId { id = id }));
            if (r.ok && r.TemItem && s != null && !s.ReceberDoServidor(r.item))
                Debug.LogError("MERCADO: item recebido mas não coube na mochila: " + JsonUtility.ToJson(r.item));
            return r;
        }

        // Sends a letter; the item (optional) leaves the bag first and comes back if the server refuses.
        public async Task<Resposta> Enviar(string para, string titulo, string texto, string itemId, int ambar, int preco, int horas)
        {
            ItemInstance item = null; var s = Servico();
            if (!string.IsNullOrEmpty(itemId))
            {
                if (s == null) return Falha("Mochila indisponível.");
                var motivo = s.MotivoSemNegociar(itemId); if (motivo != null) return Falha(motivo);
                item = Copia(s.Profile.Item(itemId));
                if (!s.EntregarAoServidor(itemId)) return Falha(s.Message);
            }
            var r = await Chamar("enviar", J(new DEnviar { para = para, titulo = titulo, texto = texto, item = item, ambar = ambar, preco = preco, horas = horas }));
            if (!r.ok && item != null) s.ReceberDoServidor(item);
            return r;
        }

        public Task<Resposta> Leilao(string categoria, string busca) => Chamar("leilao", J(new DBusca { categoria = categoria ?? "", busca = busca ?? "" }));
        public Task<Resposta> Lance(string id, int valor) => Chamar("lance", J(new DLance { id = id, valor = valor }));
        public Task<Resposta> Comprar(string id) => Chamar("comprar", J(new DId { id = id }));
        public Task<Resposta> Cancelar(string id) => Chamar("cancelar", J(new DId { id = id }));
        public async Task<Resposta> Anunciar(string itemId, int inicial, int final, int horas)
        {
            var s = Servico(); var cat = Catalogo();
            if (s == null || cat == null) return Falha("Mochila indisponível.");
            var motivo = s.MotivoSemNegociar(itemId); if (motivo != null) return Falha(motivo);
            var item = Copia(s.Profile.Item(itemId)); var d = cat.Find(item.definitionId);
            if (!s.EntregarAoServidor(itemId)) return Falha(s.Message);
            var r = await Chamar("anunciar", J(new DAnunciar { item = item, nomeItem = d != null ? d.displayName : "Item", categoria = Categoria(d), raridade = (int)item.rarity, inicial = inicial, final = final, horas = horas }));
            if (!r.ok) s.ReceberDoServidor(item);
            return r;
        }

        static ItemInstance Copia(ItemInstance i) => i == null ? null : JsonUtility.FromJson<ItemInstance>(JsonUtility.ToJson(i));
        public static string Categoria(EquipmentDefinition d)
        {
            if (d == null) return "outros";
            switch (d.slot)
            {
                case EquipmentSlot.MainHand: case EquipmentSlot.OffHand: return "armas";
                case EquipmentSlot.Accessory: case EquipmentSlot.Ring2: case EquipmentSlot.Artifact: return "acessorios";
                default: return "roupas";
            }
        }
        public string Tempo(long expira)
        {
            long ms = expira - AgoraNoServidor; if (ms <= 0) return "acabou";
            long min = ms / 60000; if (min < 60) return min + " min";
            long h = min / 60; return h < 48 ? h + " h " + (min % 60) + " min" : (h / 24) + " dias";
        }
    }
}
