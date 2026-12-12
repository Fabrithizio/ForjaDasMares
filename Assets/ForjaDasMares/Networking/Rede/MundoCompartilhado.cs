using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace ForjaDasMares.Networking
{
    // The shared open world (10/12/2026, Fabricio: monsters shared, group XP, mission kills count for the group;
    // everyone sees everyone's abilities, Super, effects, mount and damage).
    //
    // · One owner per area: of the players in the same area, the one with the lowest network number (the room's host
    //   when he is there). Only the owner's phone runs the creatures (spawns, AI, attacks); the others draw them as
    //   replicas from his snapshots (10 a second) — the same rule a real server will follow later (it will be the owner).
    // · Your hits on a replica are drawn at once on your phone and sent to the owner, who takes the life off.
    //   (Today the owner trusts the number; with the server, it will check it.)
    // · The owner's creatures also see and hit the other players: each other player has a stand-in body on the
    //   owner's phone (JogadorRemoto); a hit on it is sent to that player, who takes it with his own armour.
    // · A creature dies → everyone in the area gets the mission credit and his own loot; near (40 m) = full XP and
    //   loot, far = 25% of the XP and no loot (numbers to approve).
    // · Effects (abilities, Super, mount, potions), shots and the owner's damage numbers are copied to the others.
    // · 11/12: controls (stun, root, slow, the Corrente's pull) you put on a replica go to the owner, and the owner's
//   snapshot shows them (and burning/bleeding) on the others. Buffs, heals and controls that land on another player's
//   stand-in body (bolha, gelo, cura, a creature's stun...) are sent to him and taken off the stand-in.
// Not yet: special boss mechanics on the non-owner, group scaling.
    public sealed class MundoCompartilhado : MonoBehaviour
    {
        public static MundoCompartilhado Atual { get; private set; }
        const byte TMorte = 1, TDano = 2, TAcerto = 3, TEfeito = 4, TNumero = 5, TCorrente = 6, TControle = 7, TEstado = 8, TCura = 9, TSuper = 10, TTiro = 11, TInimigos = 100;
        const float Perto = 40f, AlcanceDosEfeitos = 60f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            if (Atual != null) return;
            var go = new GameObject("MundoCompartilhado"); DontDestroyOnLoad(go);
            Atual = go.AddComponent<MundoCompartilhado>();
        }

        RedeDoJogo rede; RegionalWorld mundo; EnemyPool pool; CombatParty grupo;
        bool replica, ligado; string cena = "";
        readonly Dictionary<Health, int> slotDe = new Dictionary<Health, int>();
        float proximoRetrato, janelaEfeitos, janelaNumeros; int efeitosNaJanela, numerosNaJanela;

        // what this phone knows of each replica
        struct Alvo { public Vector3 pos; public float giro; public float t; public Vector3 vel; public byte estado; public float ultimoGolpe; public float morreuEm; public bool vivo; public float stun, ctl, proxCtl; }
        Alvo[] alvos = new Alvo[0];

        public bool SouDono => !replica;
        // 11/12 (proposed 10/12, Fabricio asked to show it): +33% XP for each group member within 40 m of you (2x with 4).
        public static float BonusDeXp { get; private set; }
        public static int AliadosPerto { get; private set; }
        void Bonus()
        {
            int n = 0;
            if (ligado && mundo != null && mundo.Hero != null)
                foreach (var j in rede.Remotos)
                    if (j != null && j.Recente && j.Ultimo.cena == cena && j.Corpo != null && (j.Corpo.position - mundo.Hero.transform.position).sqrMagnitude < Perto * Perto && j.Ultimo.vida > 0) n++;
            AliadosPerto = n; BonusDeXp = Mathf.Min(3, n) / 3f;
        }
        public bool Replicando => replica;

        void OnEnable()
        {
            EfeitosDeHabilidade.Espelho += EfeitoLocal;
            CombatEffectPool.Disparou += TiroLocal;
            Health.DamageTaken += DanoLocal;
            Health.GolpeAplicado += GolpeLocal;
            CorrenteViva.Prendeu += CorrenteLocal;
            Health.Curou += CuraLocal;
            HeroCombat.SuperUsada += SuperLocal;
        }
        void OnDisable()
        {
            EfeitosDeHabilidade.Espelho -= EfeitoLocal;
            CombatEffectPool.Disparou -= TiroLocal;
            Health.DamageTaken -= DanoLocal;
            Health.GolpeAplicado -= GolpeLocal;
            CorrenteViva.Prendeu -= CorrenteLocal;
            Health.Curou -= CuraLocal;
            HeroCombat.SuperUsada -= SuperLocal;
            if (rede != null) rede.MensagemDoMundo -= Chegou;
        }

        void Update()
        {
            if (rede == null) { rede = RedeDoJogo.Atual; if (rede == null) return; rede.MensagemDoMundo += Chegou; }
            if (mundo == null || pool == null || mundo.gameObject.scene.name != cena) TrocarDeArea();
            if (mundo == null || pool == null || mundo.Hero == null) return;
            Slots();

            if (!rede.NaSala) { if (ligado) Desligar(); AliadosPerto = 0; BonusDeXp = 0; return; }
            ligado = true;
            Grupo();
            bool deveSerReplica = DonoDaArea() != rede.MeuId;
            if (deveSerReplica && !replica) VirarReplica();
            else if (!deveSerReplica && replica) VirarDono();

            if (!replica && OutrosAqui() && Time.unscaledTime >= proximoRetrato) { proximoRetrato = Time.unscaledTime + .1f; EnviarRetrato(); }
            if (replica) { MoverReplicas(); ControlesDasReplicas(); }
            EstadosDosOutros();
            Bonus();
        }

        // ---------------- area, owner, group ----------------
        void TrocarDeArea()
        {
            if (pool != null) pool.Died -= MorreuAqui;
            mundo = FindFirstObjectByType<RegionalWorld>();
            pool = mundo != null ? mundo.Enemies : null;
            cena = mundo != null ? mundo.gameObject.scene.name : "";
            replica = false; slotDe.Clear(); grupo = null;
            if (pool == null) return;
            pool.Died += MorreuAqui;
            alvos = new Alvo[0];
        }
        // The pool's creatures are made after the area starts: (re)learn which life is which slot.
        void Slots()
        {
            var atores = pool.Actors; if (atores == null || alvos.Length == atores.Length) return;
            alvos = new Alvo[atores.Length]; slotDe.Clear();
            for (int i = 0; i < atores.Length; i++) if (atores[i] != null && atores[i].Health != null) slotDe[atores[i].Health] = i;
        }

        ulong DonoDaArea()
        {
            ulong dono = rede.MeuId;
            foreach (var j in rede.Remotos)
                if (j != null && j.Recente && j.Ultimo.cena == cena && j.Ultimo.quem < dono) dono = j.Ultimo.quem;
            return dono;
        }
        bool OutrosAqui() { foreach (var j in rede.Remotos) if (j != null && j.Recente && j.Ultimo.cena == cena) return true; return false; }

        // The creatures chase and hit whoever of the group is nearest (you or the others' stand-in bodies).
        void Grupo()
        {
            if (grupo == null)
            {
                grupo = mundo.GetComponent<CombatParty>();
                if (grupo == null) grupo = mundo.gameObject.AddComponent<CombatParty>();
                pool.Party = grupo;
            }
            grupo.Set(0, mundo.Hero.Health);
            int k = 1;
            foreach (var j in rede.Remotos) { if (k >= 4) break; var v = j != null ? j.Vida : null; if (v != null) grupo.Set(k++, v); }
            for (; k < 4; k++) grupo.Set(k, null);
        }

        void Desligar()
        {
            ligado = false;
            if (replica) VirarDono();
            if (pool != null) pool.Party = null;
            grupo = null;
        }

        void VirarReplica()
        {
            replica = true;
            mundo.SoltarTudo();
            pool.SomenteReplica = true;
            for (int i = 0; i < alvos.Length; i++) alvos[i] = default;
            rede.Sistema("Outro jogador está cuidando das criaturas desta área.");
        }
        void VirarDono()
        {
            replica = false;
            pool.SomenteReplica = false;
            foreach (var a in pool.Actors) if (a != null && a.IsSpawned) a.Recycle();
        }

        // ---------------- owner: snapshots and deaths ----------------
        void EnviarRetrato()
        {
            var atores = pool.Actors; if (atores == null) return;
            var lista = new List<int>(40);
            var heroi = mundo.Hero.transform.position;
            for (int i = 0; i < atores.Length && lista.Count < 34; i++)
                if (atores[i] != null && atores[i].IsSpawned) lista.Add(i);
            string c = cena;
            rede.EnviarMundo(TInimigos, RedeDoJogo.Todos, (ref FastBufferWriter w) =>
            {
                w.WriteValueSafe(c); w.WriteValueSafe((ushort)lista.Count);
                foreach (int i in lista)
                {
                    var a = atores[i]; var hp = a.Health;
                    w.WriteValueSafe((ushort)i); w.WriteValueSafe(a.transform.position); w.WriteValueSafe(a.transform.eulerAngles.y);
                    w.WriteValueSafe(hp.Current); w.WriteValueSafe(hp.Maximum);
                    w.WriteValueSafe((byte)(a.Brain != null ? a.Brain.State : EnemyState.Idle));
                    w.WriteValueSafe((ushort)Mathf.Clamp(hp.Nivel, 0, 65535));
                    w.WriteValueSafe(Bandeiras(a));
                }
            });
        }

        // 1 camp · 2 stunned · 4 rooted · 8 slowed · bits 4-6 burning/bleeding/fracture (what the others draw)
        byte Bandeiras(EnemyActor a)
        {
            var h = a.Health; int f = mundo.EDeAcampamento(a) ? 1 : 0;
            if (h.IsStunned) f |= 2; else if (h.IsRooted) f |= 4; else if (h.SlowMultiplier < 1) f |= 8;
            var males = a.GetComponent<CombatAilments>(); if (males != null) f |= (males.Bits & 7) << 4;
            return (byte)f;
        }

        void MorreuAqui(EnemyActor a)
        {
            if (replica || !ligado || a == null || !OutrosAqui()) return;
            if (!slotDe.TryGetValue(a.Health, out int slot)) return;
            int nivel = a.Health.Nivel; bool deCampo = mundo.EDeAcampamento(a); var pos = a.transform.position; string c = cena;
            rede.EnviarMundo(TMorte, RedeDoJogo.Todos, (ref FastBufferWriter w) =>
            {
                w.WriteValueSafe(c); w.WriteValueSafe((ushort)slot); w.WriteValueSafe(nivel); w.WriteValueSafe(deCampo); w.WriteValueSafe(pos);
            });
        }

        // ---------------- non-owner: drawing the replicas ----------------
        void ChegouRetrato(FastBufferReader r)
        {
            r.ReadValueSafe(out string c); r.ReadValueSafe(out ushort n);
            if (!replica || c != cena) return;
            var atores = pool.Actors; if (atores == null || alvos.Length != atores.Length) return;
            var visto = new bool[atores.Length];
            for (int k = 0; k < n; k++)
            {
                r.ReadValueSafe(out ushort slot); r.ReadValueSafe(out Vector3 pos); r.ReadValueSafe(out float giro);
                r.ReadValueSafe(out int hp); r.ReadValueSafe(out int max); r.ReadValueSafe(out byte estado);
                r.ReadValueSafe(out ushort nivel); r.ReadValueSafe(out byte flags);
                if (slot >= atores.Length || atores[slot] == null) continue;
                visto[slot] = true;
                var a = atores[slot]; var def = pool.DefinitionAt(slot); if (def == null) continue;
                ref var alvo = ref alvos[slot];
                if (alvo.morreuEm > 0 && hp <= 0) continue;          // its death was already shown
                if (!a.IsSpawned || alvo.t <= 0)
                {
                    a.Health.Configure(Mathf.Max(1, max), CombatFaction.Enemy, def.armor);
                    a.SetReplica(def, hp, max, (EnemyState)estado);
                    a.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, giro, 0));
                    alvo = new Alvo { pos = pos, giro = giro, t = Time.unscaledTime, estado = estado, vivo = hp > 0 };
                    a.Health.DefinirNivel(nivel, Atributos.EscalaDoDanoDoInimigo(nivel));
                    if (a.Motor != null) a.Motor.ColisorDeReplica(hp > 0);
                    Exibir(a, flags, ref alvo);
                    continue;
                }
                float dt = Mathf.Max(.02f, Time.unscaledTime - alvo.t);
                alvo.vel = (pos - alvo.pos) / dt; alvo.vel.y = 0;
                alvo.pos = pos; alvo.giro = giro; alvo.t = Time.unscaledTime;
                if (estado != alvo.estado) { alvo.estado = estado; a.SetReplica(def, hp, max, (EnemyState)estado); a.Health.DefinirNivel(nivel, Atributos.EscalaDoDanoDoInimigo(nivel)); if (a.Motor != null) a.Motor.ColisorDeReplica(hp > 0); }
                // your own hit is shown at once; for a moment an older (higher) life from the owner does not undo it
                bool golpeRecente = Time.unscaledTime - alvo.ultimoGolpe < .45f;
                if (hp != a.Health.Current && !(golpeRecente && hp > a.Health.Current)) a.Health.SetReplicaState(hp, max);
                Exibir(a, flags, ref alvo);
            }
            // gone on the owner's phone (rested far away, or a death already handled): gone here too
            for (int i = 0; i < atores.Length; i++)
                if (!visto[i] && atores[i] != null && atores[i].IsSpawned && alvos[i].morreuEm <= 0) { atores[i].Recycle(); alvos[i] = default; }
        }

        // the owner's controls and ailments, drawn on the replica (a short hold renewed by each snapshot)
        void Exibir(EnemyActor a, byte f, ref Alvo alvo)
        {
            var h = a.Health; if (h == null || !h.IsAlive) return;
            if ((f & 2) != 0 && h.StunRemaining < .2f) h.Stun(.3f);
            if ((f & 4) != 0 && h.ControlRemaining < .2f) h.ApplyControl(ControlEffect.Root, .3f);
            else if ((f & 8) != 0 && h.ControlRemaining < .2f) h.ApplyControl(ControlEffect.Slow, .3f, .5f);
            var males = a.GetComponent<CombatAilments>(); if (males != null) males.Replica((f >> 4) & 7);
            alvo.stun = h.StunRemaining; alvo.ctl = h.ControlRemaining;   // what the owner sent is not sent back
        }

        // Your stun/root/slow/pull on a replica: the owner applies it to the real creature.
        void ControlesDasReplicas()
        {
            var atores = pool.Actors; if (atores == null || alvos.Length != atores.Length) return;
            ulong dono = DonoDaArea(); if (dono == rede.MeuId) return;
            for (int i = 0; i < atores.Length; i++)
            {
                var a = atores[i]; if (a == null || !a.IsSpawned || !a.IsAlive) continue;
                var h = a.Health; ref var alvo = ref alvos[i];
                bool novo = h.StunRemaining > alvo.stun + .05f || h.ControlRemaining > alvo.ctl + .05f;
                bool levado = h.Carried;
                alvo.stun = h.StunRemaining; alvo.ctl = h.ControlRemaining;
                if (!novo && !levado) continue;
                if (!novo && Time.unscaledTime < alvo.proxCtl) continue;
                alvo.proxCtl = Time.unscaledTime + .1f;
                ushort slot = (ushort)i; float st = h.StunRemaining, ct = h.ControlRemaining, sl = h.IsRooted ? 0 : h.SlowMultiplier; bool raiz = h.IsRooted;
                var para = h.CarriedTo;
                rede.EnviarMundo(TControle, dono, (ref FastBufferWriter w) =>
                {
                    w.WriteValueSafe(slot); w.WriteValueSafe(st); w.WriteValueSafe(ct); w.WriteValueSafe(raiz); w.WriteValueSafe(sl);
                    w.WriteValueSafe(levado); w.WriteValueSafe(para);
                });
            }
        }
        void ChegouControle(FastBufferReader r)
        {
            r.ReadValueSafe(out ushort slot); r.ReadValueSafe(out float st); r.ReadValueSafe(out float ct); r.ReadValueSafe(out bool raiz);
            r.ReadValueSafe(out float sl); r.ReadValueSafe(out bool levado); r.ReadValueSafe(out Vector3 para);
            if (replica || pool.Actors == null || slot >= pool.Actors.Length) return;
            var a = pool.Actors[slot]; if (a == null || !a.IsSpawned || !a.IsAlive) return;
            var h = a.Health;
            // limits the owner (later the server) puts on what a player can do to a creature
            if (st > 0) h.Stun(Mathf.Min(st, 4));
            if (ct > 0) h.ApplyControl(raiz ? ControlEffect.Root : ControlEffect.Slow, Mathf.Min(ct, 6), Mathf.Clamp(sl, .05f, 1));
            if (levado && (para - a.transform.position).sqrMagnitude < 15 * 15) h.Carry(para, .2f);
        }

        void MoverReplicas()
        {
            var atores = pool.Actors; if (atores == null) return;
            for (int i = 0; i < atores.Length; i++)
            {
                var a = atores[i]; if (a == null || !a.IsSpawned) continue;
                ref var alvo = ref alvos[i];
                if (alvo.morreuEm > 0) { if (Time.unscaledTime - alvo.morreuEm > 1.5f) { a.Recycle(); alvo = default; } continue; }
                if (alvo.t <= 0) continue;
                // a little ahead along its speed (the snapshot is ~0.1 s old), then smoothly there
                var destino = alvo.pos + alvo.vel * Mathf.Min(.12f, Time.unscaledTime - alvo.t);
                var t = a.transform;
                if ((t.position - destino).sqrMagnitude > 9 * 9) t.position = destino;
                t.position = Vector3.Lerp(t.position, destino, 1 - Mathf.Exp(-14 * Time.deltaTime));
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, alvo.giro, 0), 1 - Mathf.Exp(-12 * Time.deltaTime));
                if (a.Motor != null) a.Motor.VelocidadeDeReplica(alvo.vel);
            }
        }

        void ChegouMorte(FastBufferReader r)
        {
            r.ReadValueSafe(out string c); r.ReadValueSafe(out ushort slot); r.ReadValueSafe(out int nivel);
            r.ReadValueSafe(out bool deCampo); r.ReadValueSafe(out Vector3 pos);
            if (!replica || c != cena || pool.Actors == null || slot >= pool.Actors.Length || alvos.Length != pool.Actors.Length) return;
            var a = pool.Actors[slot]; var def = pool.DefinitionAt(slot); if (a == null || def == null) return;
            if (alvos[slot].morreuEm > 0) return;
            int max = Mathf.Max(1, a.Health.Maximum);
            if (!a.IsSpawned) { a.Health.Configure(max, CombatFaction.Enemy, def.armor); a.transform.position = pos; }
            a.SetReplica(def, 0, max, EnemyState.Dead);
            a.Health.DefinirNivel(nivel, Atributos.EscalaDoDanoDoInimigo(nivel));
            alvos[slot].morreuEm = Time.unscaledTime;
            // rewards on this phone: mission credit for the whole group; loot and full XP only if you were near
            bool perto = (mundo.Hero.transform.position - pos).sqrMagnitude < Perto * Perto;
            mundo.SemSaque = !perto;
            try { pool.NotifyDeath(a); }
            finally { mundo.SemSaque = false; }
            mundo.RecompensaDeReplica(a, deCampo, perto);
        }

        // ---------------- hits ----------------
        void DanoLocal(Health quem, int perdido, bool critico)
        {
            if (!ligado || perdido <= 0 || quem == null) return;
            if (replica)
            {
                // your hit on a replica: tell the owner
                if (!slotDe.TryGetValue(quem, out int slot) || slot >= alvos.Length || pool.Actors[slot] == null || !pool.Actors[slot].IsSpawned) return;
                alvos[slot].ultimoGolpe = Time.unscaledTime;
                ulong dono = DonoDaArea();
                rede.EnviarMundo(TDano, dono, (ref FastBufferWriter w) => { w.WriteValueSafe((ushort)slot); w.WriteValueSafe(perdido); });
                return;
            }
            // owner: one of my creatures hit another player's stand-in body → send it to him
            foreach (var j in rede.Remotos)
                if (j != null && j.Vida == quem)
                {
                    if (j.Hostil && Health.FonteAtual != null && Health.FonteAtual == mundo.Hero.Health) return;   // your PvP hit: CombateEntreJogadores sends it
                    ulong para = j.Ultimo.quem;
                    rede.EnviarMundo(TAcerto, para, (ref FastBufferWriter w) => { w.WriteValueSafe(perdido); w.WriteValueSafe(critico); });
                    return;
                }
        }

        void ChegouDano(FastBufferReader r)
        {
            r.ReadValueSafe(out ushort slot); r.ReadValueSafe(out int quanto);
            if (replica || pool == null || pool.Actors == null || slot >= pool.Actors.Length) return;
            var a = pool.Actors[slot]; if (a == null || !a.IsAlive) return;
            // the armour was already counted on the attacker's phone; never more than the whole life at once
            a.Health.PerderVida(Mathf.Clamp(quanto, 1, a.Health.Maximum), true);
        }

        void ChegouAcerto(FastBufferReader r)
        {
            r.ReadValueSafe(out int quanto); r.ReadValueSafe(out bool critico);
            var h = mundo != null && mundo.Hero != null ? mundo.Hero.Health : null;
            if (h == null || !h.IsAlive || quanto <= 0) return;
            var estados = mundo.Hero.GetComponent<EstadosDeCombate>();
            if (estados != null && estados.Bloqueia(null, quanto)) return;   // the Bolha's block works against the others' creatures too
            h.ApplyDamage(Mathf.Min(quanto, h.Maximum));   // your own armour, shield and dodge count here
        }

        // the owner's damage numbers for the others (theirs reach the owner as hits and show there)
        void GolpeLocal(Health alvo, Health fonte, AttackDefinition ataque, int quanto)
        {
            if (!ligado || replica || fonte == null || mundo == null || mundo.Hero == null || fonte != mundo.Hero.Health) return;
            if (alvo == null || alvo.Faction != CombatFaction.Enemy || !OutrosAqui()) return;
            if (Time.unscaledTime > janelaNumeros) { janelaNumeros = Time.unscaledTime + 1; numerosNaJanela = 0; }
            if (++numerosNaJanela > 15) return;
            var pos = alvo.transform.position + Vector3.up * 1.7f; string c = cena;
            rede.EnviarMundo(TNumero, RedeDoJogo.Todos, (ref FastBufferWriter w) => { w.WriteValueSafe(c); w.WriteValueSafe(pos); w.WriteValueSafe(quanto); });
        }
        void ChegouNumero(FastBufferReader r)
        {
            r.ReadValueSafe(out string c); r.ReadValueSafe(out Vector3 pos); r.ReadValueSafe(out int quanto);
            if (c != cena) return;
            TextoFlutuante.Mostrar(pos, quanto.ToString(), new Color(.65f, .85f, 1f));
        }

        // ---------------- effects and shots ----------------
        void EfeitoLocal(byte tipo, Vector3 a, Vector3 b, Color cor, float raio, string chave, Quaternion giro)
        {
            if (!ligado || mundo == null || mundo.Hero == null || !OutrosAqui()) return;
            if ((a - mundo.Hero.transform.position).sqrMagnitude > AlcanceDosEfeitos * AlcanceDosEfeitos) return;
            if (Time.unscaledTime > janelaEfeitos) { janelaEfeitos = Time.unscaledTime + 1; efeitosNaJanela = 0; }
            if (++efeitosNaJanela > 25) return;
            string c = cena;
            rede.EnviarMundo(TEfeito, RedeDoJogo.Todos, (ref FastBufferWriter w) =>
            {
                w.WriteValueSafe(c); w.WriteValueSafe(tipo); w.WriteValueSafe(a); w.WriteValueSafe(b); w.WriteValueSafe(cor);
                w.WriteValueSafe(raio); w.WriteValueSafe(chave ?? ""); w.WriteValueSafe(giro);
            });
        }
        void ChegouEfeito(FastBufferReader r)
        {
            r.ReadValueSafe(out string c); r.ReadValueSafe(out byte tipo); r.ReadValueSafe(out Vector3 a); r.ReadValueSafe(out Vector3 b);
            r.ReadValueSafe(out Color cor); r.ReadValueSafe(out float raio); r.ReadValueSafe(out string chave); r.ReadValueSafe(out Quaternion giro);
            if (c != cena) return;
            EfeitosDeHabilidade.TocarRemoto(tipo, a, b, cor, Mathf.Clamp(raio, 0, 20), chave, giro);
        }

        // Shots: yours always; the creatures' too when you own the area (so the others can dodge them).
        // 11/12 (Fabricio: "o ataque do convidado sai como um laser"): your shot goes as the real shot (arrow, meteor...)
        // flown on the others' phones from your body, hitting nothing there; only a creature's shot is still a streak.
        float janelaTiros; int tirosNaJanela;
        void TiroLocal(Vector3 origem, Vector3 direcao, AttackDefinition ataque, Health dono, ProjectileLook olhar)
        {
            if (!ligado || dono == null || mundo == null || mundo.Hero == null) return;
            bool meu = dono == mundo.Hero.Health, criatura = dono.Faction == CombatFaction.Enemy && !replica;
            if (!meu && !criatura) return;
            if (meu && ataque != null && OutrosAqui())
            {
                if ((origem - mundo.Hero.transform.position).sqrMagnitude > AlcanceDosEfeitos * AlcanceDosEfeitos) return;
                if (Time.unscaledTime > janelaTiros) { janelaTiros = Time.unscaledTime + 1; tirosNaJanela = 0; }
                if (++tirosNaJanela > 20) return;
                string c = cena, nome = ataque.name;
                rede.EnviarMundo(TTiro, RedeDoJogo.Todos, (ref FastBufferWriter w) =>
                { w.WriteValueSafe(c); w.WriteValueSafe(origem); w.WriteValueSafe(direcao); w.WriteValueSafe(nome); w.WriteValueSafe((byte)olhar); });
                return;
            }
            float alcance = ataque != null ? Mathf.Clamp(ataque.range, 3, 20) : 10;
            var fim = origem + direcao.normalized * alcance;
            EfeitoLocal(2, origem, fim, meu ? new Color(1f, .88f, .55f) : new Color(1f, .35f, .3f), 0, null, Quaternion.identity);
        }

        void ChegouTiro(ulong de, FastBufferReader r)
        {
            r.ReadValueSafe(out string c); r.ReadValueSafe(out Vector3 origem); r.ReadValueSafe(out Vector3 direcao); r.ReadValueSafe(out string nome); r.ReadValueSafe(out byte olhar);
            if (c != cena) return;
            var j = Remoto(de); var ataque = Ataque(nome);
            var meu = mundo.Hero.GetComponent<HeroCombat>();
            if (j == null || j.Vida == null || ataque == null || meu == null || meu.Pool == null)
            {   // unknown blow: the old streak
                float alcance = ataque != null ? Mathf.Clamp(ataque.range, 3, 20) : 10;
                EfeitosDeHabilidade.TocarRemoto(2, origem, origem + direcao.normalized * alcance, new Color(1f, .88f, .55f), 0, null, Quaternion.identity);
                return;
            }
            // flown from his body, on your phone, hitting nothing (the damage happened on his phone)
            meu.Pool.Shoot(origem, direcao, ataque, j.Vida, 0, meu.WallMask, 1, false, (ProjectileLook)Mathf.Clamp(olhar, 0, 2));
        }
        // A blow by its asset name (the same assets are on every phone). Copies made at run time ("X_Corte") use the original.
        static Dictionary<string, AttackDefinition> ataques; static float refeitoEm = -99;
        static AttackDefinition Ataque(string nome)
        {
            if (string.IsNullOrEmpty(nome)) return null;
            for (int tentativa = 0; tentativa < 2; tentativa++)
            {
                if (ataques != null)
                {
                    if (ataques.TryGetValue(nome, out var a) && a != null) return a;
                    int k = nome.LastIndexOf('_');
                    if (k > 0 && ataques.TryGetValue(nome.Substring(0, k), out a) && a != null) return a;
                }
                if (Time.unscaledTime - refeitoEm < 5) return null;
                refeitoEm = Time.unscaledTime;
                ataques = new Dictionary<string, AttackDefinition>();
                foreach (var x in Resources.FindObjectsOfTypeAll<AttackDefinition>()) if (x != null && !ataques.ContainsKey(x.name)) ataques[x.name] = x;
            }
            return null;
        }

        // ---------------- the Corrente (a chain of light from a player to what he holds) ----------------
        void CorrenteLocal(HeroCombat c, Health alvo, float segundos, Color cor)
        {
            if (!ligado || alvo == null || !OutrosAqui()) return;
            int slot = slotDe.TryGetValue(alvo, out int s) ? s : -1;
            var pos = alvo.transform.position; string cn = cena;
            rede.EnviarMundo(TCorrente, RedeDoJogo.Todos, (ref FastBufferWriter w) =>
            { w.WriteValueSafe(cn); w.WriteValueSafe(slot); w.WriteValueSafe(pos); w.WriteValueSafe(segundos); w.WriteValueSafe(cor); });
        }
        void ChegouCorrente(ulong de, FastBufferReader r)
        {
            r.ReadValueSafe(out string c); r.ReadValueSafe(out int slot); r.ReadValueSafe(out Vector3 pos); r.ReadValueSafe(out float segundos); r.ReadValueSafe(out Color cor);
            if (c != cena) return;
            Transform dono = null;
            foreach (var j in rede.Remotos) if (j != null && j.Ultimo.quem == de) dono = j.Corpo;
            if (dono == null) return;
            Transform alvo = slot >= 0 && pool.Actors != null && slot < pool.Actors.Length && pool.Actors[slot] != null ? pool.Actors[slot].transform : null;
            CorrenteDeOutro.Criar(dono, alvo, pos, Mathf.Clamp(segundos, 0, 10), cor);
        }

        // ---------------- buffs, heals and controls on the other players ----------------
        // Something landed on another player's stand-in body on this phone (your Bolha/Gelo/Parede, a creature's stun, a
        // PvP slow): send it to him and take it off the stand-in (so a shield is never counted twice).
        void EstadosDosOutros()
        {
            foreach (var j in rede.Remotos)
            {
                var v = j != null ? j.Vida : null; if (v == null || !v.IsAlive) continue;
                var e = v.GetComponent<EstadosDeCombate>();
                float st = v.StunRemaining, ct = v.ControlRemaining, ps = v.ProtectionRemaining;
                float es = e != null ? e.EscudoRestante : 0, bl = e != null ? e.BloqueioRestante : 0, ve = e != null ? e.VelocidadeRestante : 0;
                float ge = e != null ? e.GeloRestante : 0, sp = e != null ? e.EspinhosRestante : 0;
                if (st <= 0 && ct <= 0 && ps <= 0 && es <= 0 && bl <= 0 && ve <= 0 && ge <= 0 && sp <= 0) continue;
                bool raiz = v.IsRooted; float sl = v.SlowMultiplier, pv = v.Protection;
                int ev = e != null ? e.EscudoValor : 0; bool estoura = e != null && e.EscudoEstoura;
                float refl = e != null ? e.BloqueioReflexo : 0, vm = e != null ? e.VelocidadeMult : 1, gl = e != null ? e.GeloLentidao : 0;
                rede.EnviarMundo(TEstado, j.Ultimo.quem, (ref FastBufferWriter w) =>
                {
                    w.WriteValueSafe(st); w.WriteValueSafe(ct); w.WriteValueSafe(raiz); w.WriteValueSafe(sl);
                    w.WriteValueSafe(pv); w.WriteValueSafe(ps); w.WriteValueSafe(ev); w.WriteValueSafe(es); w.WriteValueSafe(estoura);
                    w.WriteValueSafe(bl); w.WriteValueSafe(refl); w.WriteValueSafe(ve); w.WriteValueSafe(vm); w.WriteValueSafe(ge); w.WriteValueSafe(gl); w.WriteValueSafe(sp);
                });
                v.Soltar(); v.Protect(0, 0); if (e != null) e.LimparBons();
            }
        }
        JogadorRemoto Remoto(ulong quem) { foreach (var j in rede.Remotos) if (j != null && j.Ultimo.quem == quem) return j; return null; }
        bool PertoDeMim(JogadorRemoto j, float metros) => j != null && j.Corpo != null && j.Ultimo.cena == cena && (j.Corpo.position - mundo.Hero.transform.position).sqrMagnitude < metros * metros;

        void ChegouEstado(ulong de, FastBufferReader r)
        {
            r.ReadValueSafe(out float st); r.ReadValueSafe(out float ct); r.ReadValueSafe(out bool raiz); r.ReadValueSafe(out float sl);
            r.ReadValueSafe(out float pv); r.ReadValueSafe(out float ps); r.ReadValueSafe(out int ev); r.ReadValueSafe(out float es); r.ReadValueSafe(out bool estoura);
            r.ReadValueSafe(out float bl); r.ReadValueSafe(out float refl); r.ReadValueSafe(out float ve); r.ReadValueSafe(out float vm);
            r.ReadValueSafe(out float ge); r.ReadValueSafe(out float gl); r.ReadValueSafe(out float sp);
            if (mundo.Hero == null) return;
            var h = mundo.Hero.Health; if (h == null || !h.IsAlive) return;
            if (!PertoDeMim(Remoto(de), 60)) return;     // only from someone in your area (the server will check the same)
            var e = EstadosDeCombate.Of(mundo.Hero);
            if (st > 0) h.Stun(Mathf.Min(st, 3));
            if (ct > 0) h.ApplyControl(raiz ? ControlEffect.Root : ControlEffect.Slow, Mathf.Min(ct, 4), Mathf.Clamp(sl, .2f, 1));
            if (ps > 0) h.Protect(Mathf.Clamp(pv, 0, .5f), Mathf.Min(ps, 10));
            if (e == null) return;
            if (es > 0 && ev > 0) e.Escudo(Mathf.Min(ev, Mathf.RoundToInt(h.Maximum * .3f)), Mathf.Min(es, 8), estoura);
            if (bl > 0) e.BloquearProximo(Mathf.Min(bl, 6), Mathf.Clamp01(refl));
            if (ve > 0) e.Acelerar(Mathf.Clamp(vm, 1, 1.5f), Mathf.Min(ve, 5));
            if (ge > 0) e.GeloNosGolpes(Mathf.Min(ge, 10), Mathf.Clamp(gl, 0, .8f));
            if (sp > 0) e.Espinhos(Mathf.Min(sp, 10));
        }

        // a heal on another player's stand-in (Brotar's circle, the Árvore da Vida...) goes to him
        float janelaCuras; int curasNaJanela;
        void CuraLocal(Health quem, int quanto)
        {
            if (!ligado || quanto <= 0 || quem == null) return;
            foreach (var j in rede.Remotos)
                if (j != null && j.Vida == quem && !j.Hostil)
                {
                    if (Time.unscaledTime > janelaCuras) { janelaCuras = Time.unscaledTime + 1; curasNaJanela = 0; }
                    if (++curasNaJanela > 12) return;
                    rede.EnviarMundo(TCura, j.Ultimo.quem, (ref FastBufferWriter w) => w.WriteValueSafe(quanto));
                    return;
                }
        }
        void ChegouCura(ulong de, FastBufferReader r)
        {
            r.ReadValueSafe(out int quanto);
            if (mundo.Hero == null) return;
            var h = mundo.Hero.Health; if (h == null || !h.IsAlive || quanto <= 0) return;
            if (!PertoDeMim(Remoto(de), 60)) return;
            quanto = Mathf.Min(quanto, Mathf.Max(1, Mathf.RoundToInt(h.Maximum * .2f)));
            if (h.Heal(quanto)) TextoFlutuante.Mostrar(mundo.Hero.transform.position + Vector3.up * 2f, "+" + quanto, new Color(.55f, 1f, .5f));
        }

        // ---------------- the Supers (replayed whole on the others' phones: CorteGiratorio, Tempestade, Touro...) ----------------
        void SuperLocal(HeroCombat c)
        {
            if (!ligado || mundo == null || mundo.Hero == null || c == null || c.gameObject != mundo.Hero.gameObject || !OutrosAqui()) return;
            var equip = mundo.Hero.GetComponent<HeroEquipment>();
            string arma = equip != null && equip.MainWeapon != null ? equip.MainWeapon.itemId : "";
            if (string.IsNullOrEmpty(arma)) return;
            var dir = c.Facing; string cn = cena;
            rede.EnviarMundo(TSuper, RedeDoJogo.Todos, (ref FastBufferWriter w) => { w.WriteValueSafe(cn); w.WriteValueSafe(arma); w.WriteValueSafe(dir); });
        }
        void ChegouSuper(ulong de, FastBufferReader r)
        {
            r.ReadValueSafe(out string c); r.ReadValueSafe(out string arma); r.ReadValueSafe(out Vector3 dir);
            if (c != cena) return;
            var j = Remoto(de); if (j == null || j.Ultimo.arma != arma) return;   // only the weapon he is really holding
            j.SuperDoOutro(arma, dir);
        }

        // ---------------- messages ----------------
        void Chegou(ulong de, byte tipo, FastBufferReader r)
        {
            if (mundo == null || pool == null) return;
            switch (tipo)
            {
                case TInimigos: ChegouRetrato(r); break;
                case TMorte: ChegouMorte(r); break;
                case TDano: ChegouDano(r); break;
                case TAcerto: ChegouAcerto(r); break;
                case TEfeito: ChegouEfeito(r); break;
                case TNumero: ChegouNumero(r); break;
                case TCorrente: ChegouCorrente(de, r); break;
                case TControle: ChegouControle(r); break;
                case TEstado: ChegouEstado(de, r); break;
                case TCura: ChegouCura(de, r); break;
                case TSuper: ChegouSuper(de, r); break;
                case TTiro: ChegouTiro(de, r); break;
            }
        }
    }

    // What the others see of a player's Corrente: only the light (the hold itself happens on the area owner's phone).
    public sealed class CorrenteDeOutro : MonoBehaviour
    {
        Transform dono, alvo; Vector3 ponto; float ate; LineRenderer linha;
        public static void Criar(Transform dono, Transform alvo, Vector3 ponto, float segundos, Color cor)
        {
            var k = new GameObject("CorrenteDeOutro").AddComponent<CorrenteDeOutro>();
            k.dono = dono; k.alvo = alvo; k.ponto = ponto; k.ate = Time.time + segundos;
            k.linha = k.gameObject.AddComponent<LineRenderer>(); k.linha.sharedMaterial = EfeitosDeHabilidade.Brilho; k.linha.positionCount = 2;
            k.linha.widthMultiplier = .12f; k.linha.startColor = cor; k.linha.endColor = Color.Lerp(cor, Color.white, .5f);
            k.linha.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            k.Update();
        }
        void Update()
        {
            if (dono == null || Time.time > ate || (alvo != null && !alvo.gameObject.activeInHierarchy)) { Destroy(gameObject); return; }
            var b = alvo != null ? alvo.position : ponto;
            linha.SetPosition(0, dono.position + Vector3.up * 1.1f); linha.SetPosition(1, b + Vector3.up * 1.1f);
        }
    }
}
