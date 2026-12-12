using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace ForjaDasMares.Networking
{
    // The game's network base (09/12/2026, Fabricio: "um sistema que funcione para tudo: PvP, mundo aberto e as
    // instâncias, já pensando no online").
    //  · Rooms through Unity's online services (Relay + Lobby, "sessions"): one player creates a room and gets a short
    //    code; the other types the code. Works in the same house and far away (the Relay picks the nearest region, there
    //    is one in São Paulo). Sign-in is anonymous (no login screen).
    //  · Netcode for GameObjects carries small named messages; no scene sync: each phone loads its own areas, and each
    //    player sees the others who are in the same area.
    //  · Your own hero never waits for the network: it moves and fights on your phone; the others' heroes are drawn from
    //    their messages, smoothed (JogadorRemoto).
    //  · Who creates the room is the "host" (relays the messages). Later the same messages can go through a real server
    //    (channels of 15–20 players) without changing the game.
    public sealed class RedeDoJogo : MonoBehaviour
    {
        public static RedeDoJogo Atual { get; private set; }
        public const int MaximoDeJogadores = 4;
        const string MsgEstado = "forja.estado", MsgSaiu = "forja.saiu", MsgChat = "forja.chat", MsgMundo = "forja.mundo";

        public enum Fase { Fora, Conectando, NaSala }
        public Fase Estado { get; private set; }
        public string Codigo { get; private set; } = "";
        public string Aviso { get; private set; } = "";
        public bool SouAnfitriao => NetworkManager.Singleton != null && NetworkManager.Singleton.IsHost;
        public int Ping { get; private set; }
        public event Action Mudou;

        ISession sessao; float desde;
        NetworkManager rede;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            if (Atual != null) return;
            var go = new GameObject("RedeDoJogo"); DontDestroyOnLoad(go);
            Atual = go.AddComponent<RedeDoJogo>();
        }

        void Avisar(string texto) { Aviso = texto; Mudou?.Invoke(); }
        // Things worth a line in the chat's "Sistema" tab too (joins, leaves, falls).
        void AvisarNoChat(string texto) { Avisar(texto); Sistema(texto); }

        // ---------------- Chat (09/12/2026) ----------------
        // Canal 0 = everyone in the room, 1 = the group (today the room IS the group), 2 = system lines (only on this phone).
        public struct Mensagem { public ulong quem; public string nome; public byte canal; public string texto; public float hora; }
        public readonly List<Mensagem> Historico = new List<Mensagem>();
        public event Action<Mensagem> NovaMensagem;
        void Guardar(Mensagem m) { Historico.Add(m); if (Historico.Count > 80) Historico.RemoveAt(0); NovaMensagem?.Invoke(m); }
        public void Sistema(string texto) => Guardar(new Mensagem { quem = ulong.MaxValue, nome = "Sistema", canal = 2, texto = texto, hora = Time.unscaledTime });

        public void EnviarMensagem(string texto, byte canal = 0)
        {
            texto = (texto ?? "").Trim(); if (texto.Length == 0) return;
            if (texto.Length > 120) texto = texto.Substring(0, 120);
            texto = texto.Replace("<", "‹").Replace(">", "›");
            var m = new Mensagem { quem = rede != null ? rede.LocalClientId : 0, nome = CampaignHome.CharacterName, canal = canal, texto = texto, hora = Time.unscaledTime };
            Guardar(m);
            if (Estado != Fase.NaSala || rede == null || !rede.IsListening) return;
            if (rede.IsServer) RepassarChat(m, rede.LocalClientId); else EnviarChat(m, NetworkManager.ServerClientId);
        }
        void EnviarChat(Mensagem m, ulong para)
        {
            var w = new FastBufferWriter(512, Allocator.Temp, 1024);
            try { w.WriteValueSafe(m.quem); w.WriteValueSafe(m.nome ?? ""); w.WriteValueSafe(m.canal); w.WriteValueSafe(m.texto ?? ""); rede.CustomMessagingManager.SendNamedMessage(MsgChat, para, w, NetworkDelivery.ReliableSequenced); }
            finally { w.Dispose(); }
        }
        void RepassarChat(Mensagem m, ulong deQuem) { foreach (var id in rede.ConnectedClientsIds) if (id != deQuem && id != rede.LocalClientId) EnviarChat(m, id); }
        void ChegouChat(ulong remetente, FastBufferReader r)
        {
            var m = new Mensagem();
            try { r.ReadValueSafe(out m.quem); r.ReadValueSafe(out m.nome); r.ReadValueSafe(out m.canal); r.ReadValueSafe(out m.texto); } catch { return; }
            m.hora = Time.unscaledTime;
            if (rede.IsServer) { m.quem = remetente; RepassarChat(m, remetente); }
            if (m.quem == rede.LocalClientId) return;
            m.texto = (m.texto ?? "").Replace("<", "‹").Replace(">", "›");
            Guardar(m);
        }

        // ---------------- Services and the network object ----------------
        async Task<bool> Servicos()
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
                if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
                return true;
            }
            catch (Exception e) { Debug.LogWarning("REDE: serviços " + e.Message); Avisar("Sem internet ou serviço fora do ar. Tente de novo."); return false; }
        }

        void GarantirRede()
        {
            if (rede != null) return;
            rede = NetworkManager.Singleton;
            if (rede == null)
            {
                var go = new GameObject("NetworkManager"); DontDestroyOnLoad(go);
                var transporte = go.AddComponent<UnityTransport>();
                rede = go.AddComponent<NetworkManager>();
                rede.NetworkConfig = new NetworkConfig { NetworkTransport = transporte, EnableSceneManagement = false, ConnectionApproval = false, TickRate = 30 };
            }
            rede.OnServerStarted += Registrar;
            rede.OnClientStarted += Registrar;
            rede.OnClientDisconnectCallback += AlguemSaiu;
        }

        bool registrado;
        void Registrar()
        {
            if (registrado || rede.CustomMessagingManager == null) return;
            rede.CustomMessagingManager.RegisterNamedMessageHandler(MsgEstado, ChegouEstado);
            rede.CustomMessagingManager.RegisterNamedMessageHandler(MsgSaiu, ChegouSaida);
            rede.CustomMessagingManager.RegisterNamedMessageHandler(MsgChat, ChegouChat);
            rede.CustomMessagingManager.RegisterNamedMessageHandler(MsgMundo, ChegouMundo);
            registrado = true;
        }

        // ---------------- Rooms ----------------
        // Raise this number every time what the players send to each other changes (new message, new field).
        public const int VersaoDaRede = 4;   // 3: mount flag + shared world messages (10/12)

        // 11/12: the group that stays (GrupoNaNuvem) follows the rooms: opened (true = you made it), a code that failed,
        // and the SAIR DO GRUPO button.
        public event Action<bool> SalaAberta;
        public event Action<string> EntrarFalhou;
        public event Action DeixouOGrupo;
        public string HostDaSessao => sessao != null ? sessao.Host : "";

        public async void CriarSala()
        {
            if (Estado != Fase.Fora) return;
            Estado = Fase.Conectando; Avisar("Criando a sala...");
            if (!await Servicos()) { Estado = Fase.Fora; Mudou?.Invoke(); return; }
            GarantirRede();
            try
            {
                var opcoes = new SessionOptions
                {
                    MaxPlayers = MaximoDeJogadores, IsPrivate = true,
                    // 10/12: the room carries the network version; an old game can't join a new one (and vice versa)
                    SessionProperties = new Dictionary<string, SessionProperty> { { "versao", new SessionProperty(VersaoDaRede.ToString(), VisibilityPropertyOptions.Public) } }
                }.WithRelayNetwork();
                sessao = await MultiplayerService.Instance.CreateSessionAsync(opcoes);
                Codigo = sessao.Code; Estado = Fase.NaSala; desde = Time.unscaledTime; registrado = false; Registrar();
                AvisarNoChat("Sala criada. Passe o código: " + Codigo);
                SalaAberta?.Invoke(true);
            }
            catch (Exception e) { Debug.LogWarning("REDE: criar " + e); Estado = Fase.Fora; Avisar("Não deu para criar a sala: " + Curto(e)); }
        }

        public async void Entrar(string codigo)
        {
            codigo = (codigo ?? "").Trim().ToUpperInvariant();
            if (Estado != Fase.Fora || codigo.Length < 4) { if (codigo.Length < 4) Avisar("Digite o código da sala."); return; }
            Estado = Fase.Conectando; Avisar("Entrando na sala " + codigo + "...");
            if (!await Servicos()) { Estado = Fase.Fora; Mudou?.Invoke(); return; }
            GarantirRede();
            try
            {
                sessao = await MultiplayerService.Instance.JoinSessionByCodeAsync(codigo);
                if (!sessao.Properties.TryGetValue("versao", out var v) || v.Value != VersaoDaRede.ToString())
                {
                    try { await sessao.LeaveAsync(); } catch { }
                    if (rede != null && rede.IsListening) rede.Shutdown();
                    sessao = null; Estado = Fase.Fora; Mudou?.Invoke();
                    Avisar("Essa sala é de outra versão do jogo. Os dois precisam atualizar para a mesma versão.");
                    EntrarFalhou?.Invoke(codigo);
                    return;
                }
                Codigo = sessao.Code; Estado = Fase.NaSala; desde = Time.unscaledTime; registrado = false; Registrar();
                AvisarNoChat("Você entrou na sala " + Codigo + ".");
                SalaAberta?.Invoke(false);
            }
            catch (Exception e) { Debug.LogWarning("REDE: entrar " + e); Estado = Fase.Fora; Avisar("Não achei a sala " + codigo + ". Confira o código."); EntrarFalhou?.Invoke(codigo); }
        }

        // The SAIR DO GRUPO button: leaves the room and the group. Sair(false): only the room (the group stays).
        public void Sair() => Sair(true);
        public async void Sair(bool deixarOGrupo)
        {
            if (Estado == Fase.Fora) return;
            if (deixarOGrupo) DeixouOGrupo?.Invoke();
            try { if (sessao != null) await sessao.LeaveAsync(); } catch (Exception e) { Debug.LogWarning("REDE: sair " + e.Message); }
            if (rede != null && rede.IsListening) rede.Shutdown();
            sessao = null; Codigo = ""; Estado = Fase.Fora; registrado = false;
            LimparRemotos();
            Avisar("Você saiu da sala.");
        }
        static string Curto(Exception e) { var m = e.Message; return m.Length > 80 ? m.Substring(0, 80) : m; }

        void OnApplicationQuit() { try { sessao?.LeaveAsync(); } catch { } }

        // ---------------- What each player sends ----------------
        public struct Pacote
        {
            public ulong quem; public string nome, cena, arma; public Vector3 pos; public float giro;
            public byte estado, variante, genero, montado, nivel, folego, pvp; public int versao; public float progresso, impacto, carga; public int vida, vidaMax;
            public void Escrever(ref FastBufferWriter w)
            {
                w.WriteValueSafe(quem); w.WriteValueSafe(nome ?? ""); w.WriteValueSafe(cena ?? ""); w.WriteValueSafe(arma ?? "");
                w.WriteValueSafe(pos); w.WriteValueSafe(giro); w.WriteValueSafe(estado); w.WriteValueSafe(variante); w.WriteValueSafe(genero);
                w.WriteValueSafe(versao); w.WriteValueSafe(progresso); w.WriteValueSafe(impacto); w.WriteValueSafe(carga); w.WriteValueSafe(vida); w.WriteValueSafe(vidaMax); w.WriteValueSafe(montado); w.WriteValueSafe(nivel); w.WriteValueSafe(folego); w.WriteValueSafe(pvp);
            }
            public static Pacote Ler(FastBufferReader r)
            {
                var p = new Pacote();
                r.ReadValueSafe(out p.quem); r.ReadValueSafe(out p.nome); r.ReadValueSafe(out p.cena); r.ReadValueSafe(out p.arma);
                r.ReadValueSafe(out p.pos); r.ReadValueSafe(out p.giro); r.ReadValueSafe(out p.estado); r.ReadValueSafe(out p.variante); r.ReadValueSafe(out p.genero);
                r.ReadValueSafe(out p.versao); r.ReadValueSafe(out p.progresso); r.ReadValueSafe(out p.impacto); r.ReadValueSafe(out p.carga); r.ReadValueSafe(out p.vida); r.ReadValueSafe(out p.vidaMax); r.ReadValueSafe(out p.montado); r.ReadValueSafe(out p.nivel); r.ReadValueSafe(out p.folego); r.ReadValueSafe(out p.pvp);
                return p;
            }
        }

        // 15 times a second: small enough for phones, smooth enough with interpolation.
        const float Intervalo = 1f / 15f;
        float proximoEnvio, proximoPing;
        RegionalWorld mundo; HeroPresentation heroiVisual; HeroEquipment heroiEquip;

        void Update()
        {
            if (Estado != Fase.NaSala || rede == null) return;
            if (!rede.IsListening) { if (Time.unscaledTime - desde > 8 && !rede.ShutdownInProgress) Caiu(); return; }
            if (Time.unscaledTime >= proximoPing) { proximoPing = Time.unscaledTime + .5f; MedirPing(); }
            if (Time.unscaledTime < proximoEnvio) return;
            proximoEnvio = Time.unscaledTime + Intervalo;
            if (mundo == null) { mundo = FindFirstObjectByType<RegionalWorld>(); heroiVisual = null; }
            if (mundo == null || mundo.Hero == null) return;
            if (heroiVisual == null) { heroiVisual = mundo.Hero.GetComponent<HeroPresentation>(); heroiEquip = mundo.Hero.GetComponent<HeroEquipment>(); }
            var t = mundo.Hero.transform; var hp = mundo.Hero.Health;
            var p = new Pacote
            {
                quem = rede.LocalClientId, nome = CampaignHome.CharacterName, cena = mundo.gameObject.scene.name,
                arma = heroiEquip != null && heroiEquip.MainWeapon != null ? heroiEquip.MainWeapon.itemId : "",
                pos = t.position, giro = t.eulerAngles.y,
                genero = (byte)(AccountService.Character != null ? Mathf.Clamp(AccountService.Character.gender, 0, 1) : 0),
                vida = hp != null ? hp.Current : 0, vidaMax = hp != null ? hp.Maximum : 1,
                montado = (byte)(mundo.IsMounted ? 1 : 0),
                nivel = (byte)Mathf.Clamp(NivelAqui(), 1, 255),
                folego = (byte)Mathf.RoundToInt(100 * (EnergiaInterior.Of(mundo.Hero) != null ? EnergiaInterior.Of(mundo.Hero).Fraction : 1)),
                pvp = (byte)(CombateEntreJogadores.VermelhoAgora ? 1 : 0),
            };
            if (heroiVisual != null)
            {
                p.estado = (byte)heroiVisual.State; p.progresso = heroiVisual.ActionProgress; p.variante = (byte)Mathf.Clamp(heroiVisual.ActionVariant, 0, 255);
                p.versao = heroiVisual.ActionVersion; p.impacto = heroiVisual.ActionImpact; p.carga = heroiVisual.ChargeProgress;
            }
            if (rede.IsServer) Repassar(p, rede.LocalClientId);
            else Enviar(p, NetworkManager.ServerClientId);
        }

        void Enviar(Pacote p, ulong para)
        {
            var w = new FastBufferWriter(256, Allocator.Temp, 2048);
            try { p.Escrever(ref w); rede.CustomMessagingManager.SendNamedMessage(MsgEstado, para, w, NetworkDelivery.UnreliableSequenced); }
            finally { w.Dispose(); }
        }
        // The host passes every player's state to all the others.
        void Repassar(Pacote p, ulong deQuem)
        {
            foreach (var id in rede.ConnectedClientsIds) if (id != deQuem && id != rede.LocalClientId) Enviar(p, id);
        }

        void ChegouEstado(ulong remetente, FastBufferReader r)
        {
            Pacote p;
            try { p = Pacote.Ler(r); } catch (Exception e) { Debug.LogWarning("REDE: pacote ruim " + e.Message); return; }
            if (rede.IsServer) { p.quem = remetente; Repassar(p, remetente); }
            if (p.quem == rede.LocalClientId) return;
            Receber(p);
        }

        static RegionalInventory inventarioAqui;
        static int NivelAqui() { if (inventarioAqui == null) inventarioAqui = UnityEngine.Object.FindFirstObjectByType<RegionalInventory>(); return inventarioAqui != null && inventarioAqui.Service != null ? inventarioAqui.Service.NivelDoHeroi : 1; }

        // ---------------- Shared world (10/12/2026, MundoCompartilhado) ----------------
        // One message for everything of the shared world: [from][to][kind][data]. "to" = Todos for everyone in the room.
        // Clients send to the host; the host delivers to itself and passes on (later a real server does the same).
        public const ulong Todos = ulong.MaxValue;
        public ulong MeuId => rede != null ? rede.LocalClientId : 0;
        public bool NaSala => Estado == Fase.NaSala && rede != null && rede.IsListening;
        public delegate void Escritor(ref FastBufferWriter w);
        public delegate void Leitor(ulong de, byte tipo, FastBufferReader r);
        public event Leitor MensagemDoMundo;

        // Kinds from 100 up are frequent snapshots (may be lost, the next one replaces them); below 100 always arrive.
        // 21 (a player's profile) can be bigger than one packet: it goes in pieces.
        static NetworkDelivery Entrega(byte tipo) => tipo >= 100 ? NetworkDelivery.UnreliableSequenced : tipo == 21 ? NetworkDelivery.ReliableFragmentedSequenced : NetworkDelivery.ReliableSequenced;
        public void EnviarMundo(byte tipo, ulong para, Escritor escrever)
        {
            if (!NaSala) return;
            var w = new FastBufferWriter(256, Allocator.Temp, tipo == 21 ? 60000 : 1300);
            try
            {
                w.WriteValueSafe(rede.LocalClientId); w.WriteValueSafe(para); w.WriteValueSafe(tipo);
                escrever(ref w);
                var entrega = Entrega(tipo);
                if (rede.IsServer)
                {
                    foreach (var id in rede.ConnectedClientsIds)
                        if (id != rede.LocalClientId && (para == Todos || para == id)) rede.CustomMessagingManager.SendNamedMessage(MsgMundo, id, w, entrega);
                }
                else rede.CustomMessagingManager.SendNamedMessage(MsgMundo, NetworkManager.ServerClientId, w, entrega);
            }
            catch (Exception e) { Debug.LogWarning("REDE: mundo " + e.Message); }
            finally { w.Dispose(); }
        }

        void ChegouMundo(ulong remetente, FastBufferReader r)
        {
            ulong de, para; byte tipo;
            try { r.ReadValueSafe(out de); r.ReadValueSafe(out para); r.ReadValueSafe(out tipo); } catch { return; }
            if (rede.IsServer)
            {
                de = remetente;   // the host never believes the "from" written by a client
                // pass it on to the others it is meant for
                int resto = r.Length - r.Position;
                if (resto >= 0 && (para == Todos || (para != rede.LocalClientId)))
                {
                    var dados = new byte[resto];
                    if (resto > 0) r.ReadBytesSafe(ref dados, resto);
                    var w = new FastBufferWriter(64 + resto, Allocator.Temp);
                    try
                    {
                        w.WriteValueSafe(de); w.WriteValueSafe(para); w.WriteValueSafe(tipo); if (resto > 0) w.WriteBytesSafe(dados, resto);
                        foreach (var id in rede.ConnectedClientsIds)
                            if (id != rede.LocalClientId && id != remetente && (para == Todos || para == id)) rede.CustomMessagingManager.SendNamedMessage(MsgMundo, id, w, Entrega(tipo));
                    }
                    finally { w.Dispose(); }
                    if (para != Todos) return;   // it was for someone else
                    // for everyone: read it here too, from a fresh reader over the same bytes
                    using (var copia = new FastBufferReader(dados, Allocator.Temp)) Entregar(de, tipo, copia);
                    return;
                }
            }
            Entregar(de, tipo, r);
        }
        void Entregar(ulong de, byte tipo, FastBufferReader r)
        {
            try { MensagemDoMundo?.Invoke(de, tipo, r); }
            catch (Exception e) { Debug.LogWarning("REDE: mensagem do mundo " + tipo + " " + e.Message); }
        }

        // ---------------- The other players ----------------
        readonly Dictionary<ulong, JogadorRemoto> remotos = new Dictionary<ulong, JogadorRemoto>();
        public int Jogadores => Estado == Fase.NaSala ? 1 + remotos.Count : 0;
        public IEnumerable<JogadorRemoto> Remotos => remotos.Values;

        void Receber(Pacote p)
        {
            if (!remotos.TryGetValue(p.quem, out var j) || j == null)
            {
                j = new GameObject("Jogador_" + p.quem).AddComponent<JogadorRemoto>(); DontDestroyOnLoad(j.gameObject);
                remotos[p.quem] = j; AvisarNoChat((string.IsNullOrEmpty(p.nome) ? "Alguém" : p.nome) + " entrou na sala.");
            }
            j.Receber(p);
        }

        void AlguemSaiu(ulong id)
        {
            if (rede != null && rede.IsServer && id != rede.LocalClientId)
            {
                // tell the others
                var w = new FastBufferWriter(16, Allocator.Temp);
                try { w.WriteValueSafe(id); foreach (var c in rede.ConnectedClientsIds) if (c != id && c != rede.LocalClientId) rede.CustomMessagingManager.SendNamedMessage(MsgSaiu, c, w, NetworkDelivery.Reliable); }
                finally { w.Dispose(); }
            }
            Remover(id);
            if (rede != null && !rede.IsServer && id == rede.LocalClientId) Caiu();
        }
        void ChegouSaida(ulong remetente, FastBufferReader r) { r.ReadValueSafe(out ulong id); Remover(id); }
        void Remover(ulong id)
        {
            if (remotos.TryGetValue(id, out var j)) { if (j != null) { AvisarNoChat(j.Nome + " saiu da sala."); Destroy(j.gameObject); } remotos.Remove(id); }
        }
        void LimparRemotos() { foreach (var j in remotos.Values) if (j != null) Destroy(j.gameObject); remotos.Clear(); }

        void Caiu()
        {
            sessao = null; Codigo = ""; Estado = Fase.Fora; registrado = false; LimparRemotos();
            AvisarNoChat("A conexão com a sala caiu.");
        }

        void MedirPing()
        {
            var t = rede != null ? rede.NetworkConfig.NetworkTransport as UnityTransport : null;
            if (t == null) { Ping = 0; return; }
            if (!rede.IsServer) { Ping = (int)t.GetCurrentRtt(NetworkManager.ServerClientId); return; }
            int maior = 0; foreach (var id in rede.ConnectedClientsIds) if (id != rede.LocalClientId) maior = Mathf.Max(maior, (int)t.GetCurrentRtt(id));
            Ping = maior;
        }
    }
}
