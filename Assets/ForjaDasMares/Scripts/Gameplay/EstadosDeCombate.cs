using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForjaDasMares
{
    // Statuses left by the abilities on anyone with Health (hero or enemy), with their visible effect:
    // marked (next hit stronger), vulnerable (takes more damage), shield (absorbs), block (cancels the next hit
    // and returns part of it), life steal and frost on the hero's hits. Health asks this component on every hit.
    // 03/12/2026: broken armour (Quebra-Couraça), sentence (+25% of all damage), faster (speed buff), thorns, enchanted
    // weapon, marks with more than one charge; and the list of what is on a body, for the status icons.
    public sealed class EstadosDeCombate : MonoBehaviour
    {
        Health health;
        float markUntil, markBonus; Health markSource; int markCharges;
        float vulnUntil, vulnBonus;
        float shieldUntil; int shieldLeft; bool shieldBurst;
        float blockUntil, blockReflect;
        float stealUntil; int stealPerHit;
        float frostUntil, frostSlow = .5f;
        float couracaUntil, couracaScale = 1; Health couracaSource; bool estilhacos;
        float sentencaUntil;
        float velUntil, velMult = 1;
        float espinhosUntil;
        float encantoUntil;
        float roubaUntil, roubaPct;
        // Secret abilities (03/12/2026) and the "exposed" of the Sopro.
        float pactoUntil, breuUntil, ecoUntil, pedraUntil, expostoUntil; float pedraGuardado;
        public static event System.Action<Health> BreuAcabou, PedraAcabou;
        // Hooks of each ability's hit (marking, burning...), by the AttackDefinition that hit.
        public static readonly Dictionary<AttackDefinition, Action<Health, Health>> AoAcertar = new Dictionary<AttackDefinition, Action<Health, Health>>();
        // A mark was spent by a hit (target, who marked): the talents of the Marca do Raio act here.
        public static event Action<Health, Health> MarcaEstourou;
        // A shield broke (owner): the Bolha's "Devolução" talent.
        public static event Action<Health> EscudoQuebrou;

        public static EstadosDeCombate Of(Component c)
        {
            if (c == null) return null;
            var e = c.GetComponent<EstadosDeCombate>();
            return e != null ? e : c.gameObject.AddComponent<EstadosDeCombate>();
        }
        void Awake() => health = GetComponent<Health>();
        static float Now => Time.time;

        public bool Marcado => Now < markUntil;
        public bool Vulneravel => Now < vulnUntil;
        public bool ComEscudo => Now < shieldUntil && shieldLeft > 0;
        public bool Bloqueando => Now < blockUntil;
        public bool CouracaQuebrada => Now < couracaUntil;
        public bool Sentenciado => Now < sentencaUntil;
        public bool Encantado => Now < encantoUntil;
        public bool ComEspinhos => Now < espinhosUntil;
        public bool Estilhacos => CouracaQuebrada && estilhacos;
        public Health QuemQuebrou => couracaSource;
        // What multiplies this body's armour (1 = whole; Quebra-Couraça 0,25 = −75%).
        public float Armadura => CouracaQuebrada ? couracaScale : 1;
        // What multiplies this body's walking speed (hero buffs).
        public float Velocidade => Now < velUntil ? velMult : 1;
        // Life back from each hit given (fraction of the damage), Seiva Roubada.
        public float RouboPorDano => Now < roubaUntil ? roubaPct : 0;
        public bool Pacto => Now < pactoUntil;
        public bool Breu => Now < breuUntil;
        public bool Eco => Now < ecoUntil;
        public bool Pedra => Now < pedraUntil;
        public bool Exposto => Now < expostoUntil;
        // Coração de Pedra: the damage held while it lasts.
        public void GuardarNaPedra(int dano) => pedraGuardado += dano;
        public void Pactuar(float s) => pactoUntil = Now + s;
        public void VirarBreu(float s) { breuUntil = Now + s; breuAvisar = true; }
        public void Ecoar(float s) => ecoUntil = Now + s;
        public void QuebrarEco() => ecoUntil = 0;
        public void Petrificar(float s) { pedraUntil = Now + s; pedraGuardado = 0; pedraAvisar = true; }
        public void Expor(float s) => expostoUntil = Now + s;
        public int PedraGuardada => Mathf.RoundToInt(pedraGuardado);
        bool breuAvisar, pedraAvisar;
        // Sopro: wipes every good status (shield, block, speed, enchant, frost, life steal, thorns, protection).
        // Returns how many were wiped.
        public int LimparBons()
        {
            int n = 0;
            if (ComEscudo) { shieldUntil = 0; shieldLeft = 0; n++; }
            if (Bloqueando) { blockUntil = 0; n++; }
            if (Now < velUntil) { velUntil = 0; n++; }
            if (Encantado) { encantoUntil = 0; n++; }
            if (Now < frostUntil) { frostUntil = 0; n++; }
            if (Now < stealUntil || Now < roubaUntil) { stealUntil = roubaUntil = 0; n++; }
            if (ComEspinhos) { espinhosUntil = 0; n++; }
            if (health != null && health.ProtectionRemaining > 0) { health.Protect(0, 0); n++; }
            return n;
        }
        // Ar Puro: wipes the bad ones (and frees from what holds).
        public void LimparRuins()
        {
            markUntil = vulnUntil = couracaUntil = sentencaUntil = expostoUntil = 0;
            GetComponent<CombatAilments>()?.Clear();
            health?.Soltar();
        }

        // Readouts for the training dummy (BonecoDeTreino): seconds left of each status.
        public float MarcaRestante => Mathf.Max(0, markUntil - Now);
        public float MarcaBonus => markBonus;
        public float VulneravelRestante => Mathf.Max(0, vulnUntil - Now);
        public float VulneravelBonus => vulnBonus;
        public float EscudoRestante => ComEscudo ? shieldUntil - Now : 0;
        public int EscudoValor => ComEscudo ? shieldLeft : 0;
        public float BloqueioRestante => Mathf.Max(0, blockUntil - Now);
        public float CouracaRestante => Mathf.Max(0, couracaUntil - Now);
        public float SentencaRestante => Mathf.Max(0, sentencaUntil - Now);
        public float VelocidadeRestante => Mathf.Max(0, velUntil - Now);
        public float EncantoRestante => Mathf.Max(0, encantoUntil - Now);
        public float GeloRestante => Mathf.Max(0, frostUntil - Now);
        public float RouboRestante => Mathf.Max(Mathf.Max(0, stealUntil - Now), Mathf.Max(0, roubaUntil - Now));
        public float EspinhosRestante => Mathf.Max(0, espinhosUntil - Now);
        // what a buff carries (to send it to another player: MundoCompartilhado)
        public float VelocidadeMult => velMult;
        public float BloqueioReflexo => blockReflect;
        public float GeloLentidao => 1 - frostSlow;
        public bool EscudoEstoura => shieldBurst;
        // Clears every status at once (the dummy's reset).
        public void Limpar()
        {
            markUntil = vulnUntil = shieldUntil = blockUntil = stealUntil = frostUntil = couracaUntil = sentencaUntil = velUntil = espinhosUntil = encantoUntil = roubaUntil = 0;
            pactoUntil = breuUntil = ecoUntil = pedraUntil = expostoUntil = 0; pedraGuardado = 0; breuAvisar = pedraAvisar = false;
            shieldLeft = 0; markSource = null; couracaSource = null; markCharges = 0;
        }

        public void Marcar(Health by, float bonus, float seconds, int cargas = 1) { markSource = by; markBonus = bonus; markUntil = Now + seconds; markCharges = Mathf.Max(1, cargas); }
        public void Enfraquecer(float bonus, float seconds) { vulnBonus = Mathf.Max(vulnBonus * (Vulneravel ? 1 : 0), bonus); vulnUntil = Now + seconds; }
        public void Escudo(int amount, float seconds, bool estouraAoQuebrar = false) { if (Exposto) return; shieldLeft = Mathf.Max(ComEscudo ? shieldLeft : 0, amount); shieldUntil = Now + seconds; shieldBurst = estouraAoQuebrar; }
        public void BloquearProximo(float seconds, float reflect) { if (Exposto) return; blockUntil = Now + seconds; blockReflect = reflect; }
        public void RouboDeVida(int perHit, float seconds) { stealPerHit = perHit; stealUntil = Now + seconds; }
        public void GeloNosGolpes(float seconds, float lentidao = .5f) { frostUntil = Now + seconds; frostSlow = Mathf.Clamp(1 - lentidao, .05f, 1); }
        public void QuebrarCouraca(Health by, float seconds, float quanto = .75f, bool comEstilhacos = false)
        { couracaSource = by; couracaScale = Mathf.Clamp01(1 - quanto); couracaUntil = Mathf.Max(couracaUntil, Now + seconds); estilhacos = comEstilhacos || (estilhacos && CouracaQuebrada); }
        public void Sentenciar(float seconds) => sentencaUntil = Now + seconds;
        public void Acelerar(float mult, float seconds) { if (Exposto) return; velMult = Mathf.Max(velMult * (Now < velUntil ? 1 : 0), mult); velUntil = Now + seconds; }
        public void Espinhos(float seconds) => espinhosUntil = Now + seconds;
        public void Encantar(float seconds) { if (!Exposto) encantoUntil = Now + seconds; }
        public void RoubarPorDano(float pct, float seconds) { roubaPct = pct; roubaUntil = Now + seconds; }

        // ---------- Called by Health ----------
        // Extra damage taken (vulnerable, sentenced, marked by the attacker). The mark is spent by the hit.
        public float Multiplicador(Health source)
        {
            float m = 1;
            if (Vulneravel) m *= 1 + vulnBonus;
            if (Sentenciado) m *= 1.25f;
            if (Eco) m *= 1.3f;   // the echo's price: +30% damage taken
            if (Marcado && source != null && source == markSource)
            {
                m *= 1 + markBonus;
                if (--markCharges <= 0) markUntil = 0;
                EfeitosDeHabilidade.Explosao(transform.position, 1.6f, EfeitosDeHabilidade.Cor(Elemento.Raio), 30);
                EfeitosDeHabilidade.Extra("marca_descarga", transform.position + Vector3.up, Color.yellow);
                MarcaEstourou?.Invoke(health, source);
            }
            return m;
        }
        // A block cancels the hit and returns part of it to whoever attacked.
        public bool Bloqueia(Health source, int damage)
        {
            if (!Bloqueando) return false;
            blockUntil = 0;
            EfeitosDeHabilidade.Explosao(transform.position + Vector3.up * .2f, 1.4f, EfeitosDeHabilidade.Cor(Elemento.Agua), 30);
            if (source != null && source != health && source.IsAlive && blockReflect > 0) source.ApplyDamage(Mathf.Max(1, Mathf.RoundToInt(damage * blockReflect)));
            return true;
        }
        // A shield eats damage before the life.
        public int Absorve(int damage)
        {
            if (!ComEscudo) return damage;
            int eaten = Mathf.Min(shieldLeft, damage);
            shieldLeft -= eaten;
            if (shieldLeft <= 0)
            {
                shieldUntil = 0; EfeitosDeHabilidade.Explosao(transform.position + Vector3.up, 1.2f, EfeitosDeHabilidade.Cor(Elemento.Agua), 25);
                if (shieldBurst) EscudoQuebrou?.Invoke(health);
            }
            return damage - eaten;
        }
        // The hero hit someone: life steal and frost.
        public void Acertou(Health target)
        {
            if (Now < stealUntil && health != null) health.Heal(stealPerHit);
            if (Now < frostUntil && target != null) target.ApplyControl(ControlEffect.Slow, 1.5f, frostSlow);
        }
        // Someone hit this body: thorns slow and hurt back.
        public void Apanhou(Health source, int damage)
        {
            if (!ComEspinhos || source == null || source == health || !source.IsAlive) return;
            source.ApplyControl(ControlEffect.Slow, 1.5f, .5f);
            source.ApplyDamage(Mathf.Max(1, Mathf.RoundToInt(damage * .2f)));
        }

        // ---------- What is on this body (for the status icons and the training dummy) ----------
        public struct Estado { public string id, nome; public float restante; public bool bom; }
        public void Listar(List<Estado> lista)
        {
            lista.Clear();
            void Add(string id, string nome, float s, bool bom) { if (s > 0) lista.Add(new Estado { id = id, nome = nome, restante = s, bom = bom }); }
            if (health != null)
            {
                Add("atordoado", "Atordoado", health.StunRemaining, false);
                if (health.IsRooted) Add("preso", "Preso", health.ControlRemaining, false);
                else if (health.ControlRemaining > 0) Add("lento", "Lento", health.ControlRemaining, false);
                if (health.ProtectionRemaining > 0) Add("protegido", "Protegido", health.ProtectionRemaining, true);
            }
            Add("couraca", "Couraça quebrada", CouracaRestante, false);
            Add("sentenca", "Sentença", SentencaRestante, false);
            Add("vulneravel", "Vulnerável", VulneravelRestante, false);
            Add("marca", "Marcado", MarcaRestante, false);
            var males = GetComponent<CombatAilments>();
            if (males != null)
            {
                int bits = males.Bits;
                if ((bits & 2) != 0) Add("queimando", "Queimando", 1, false);
                if ((bits & 1) != 0) Add("sangrando", "Sangrando", 1, false);
                if ((bits & 4) != 0) Add("fratura", "Fratura", 1, false);
            }
            Add("escudo", "Escudo", EscudoRestante, true);
            Add("bloqueio", "Bloqueando", BloqueioRestante, true);
            Add("rapido", "Rápido", VelocidadeRestante, true);
            Add("encanto", "Arma encantada", EncantoRestante, true);
            Add("gelo", "Golpes gelados", GeloRestante, true);
            Add("roubo", "Roubo de vida", RouboRestante, true);
            Add("espinhos", "Espinhos", EspinhosRestante, true);
            Add("exposto", "Exposto", Mathf.Max(0, expostoUntil - Now), false);
            Add("pacto", "Pacto de Sangue", Mathf.Max(0, pactoUntil - Now), true);
            Add("breu", "Avatar do Breu", Mathf.Max(0, breuUntil - Now), true);
            Add("eco", "Eco", Mathf.Max(0, ecoUntil - Now), true);
            Add("pedra", "Coração de Pedra", Mathf.Max(0, pedraUntil - Now), true);
        }

        // ---------- Visible statuses ----------
        readonly Dictionary<string, GameObject> auras = new Dictionary<string, GameObject>();
        void Update()
        {
            bool alive = health == null || health.IsAlive;
            // The end of the secrets with a price (the price is charged by whoever listens).
            if (breuAvisar && !Breu) { breuAvisar = false; if (alive) BreuAcabou?.Invoke(health); }
            if (pedraAvisar && !Pedra) { pedraAvisar = false; if (alive) PedraAcabou?.Invoke(health); }
            Aura("breu", alive && Breu, Elemento.Nenhum, true, null);
            Aura("pedra", alive && Pedra, Elemento.Nenhum, false, null);
            Aura("pacto", alive && Pacto, Elemento.Fogo, true, null);
            Aura("marca", alive && Marcado, Elemento.Raio, false, "marca_aura");
            Aura("vuln", alive && Vulneravel, Elemento.Fogo, true, "brasa_aura");
            Aura("escudo", alive && ComEscudo, Elemento.Agua, false, "bolha_aura");
            Aura("bloqueio", alive && Bloqueando, Elemento.Agua, false, "bolha_aura");
            Aura("roubo", alive && (Now < stealUntil || Now < roubaUntil), Elemento.Seiva, true, "brotar_aura");
            Aura("gelo", alive && (Now < frostUntil || ComEspinhos), Elemento.Gelo, true, null);
            Aura("couraca", alive && CouracaQuebrada, Elemento.Nenhum, true, null);
            Aura("encanto", alive && Encantado, Elemento.Raio, true, null);
            bool held = alive && health != null && health.ControlMultiplier < 1 && !health.IsStunned;
            Aura("preso", held, Elemento.Seiva, true, null);
        }
        void Aura(string key, bool on, Elemento e, bool rising, string pack)
        {
            auras.TryGetValue(key, out var current);
            if (on && current == null)
            {
                var root = new GameObject("Estado_" + key); root.transform.SetParent(transform, false);
                EfeitosDeHabilidade.Aura(root.transform, EfeitosDeHabilidade.Cor(e), rising, rising ? .6f : .45f);
                if (pack != null) EfeitosDeHabilidade.ExtraLoop(pack, root.transform, Vector3.up * (rising ? .1f : 1f), .7f);
                auras[key] = root;
            }
            else if (!on && current != null) { Destroy(current); auras[key] = null; }
        }
    }
}
