using System;
using UnityEngine;

namespace ForjaDasMares
{
    public enum CombatFaction { Training, Player, Enemy }
    public sealed class Health : MonoBehaviour
    {
        [SerializeField, Min(1)] int maximum = 100;
        int current;
        [SerializeField] CombatFaction faction;
        [SerializeField] PlayerMotor dodgeSource;
        [SerializeField] MonoBehaviour defenseSource;
        IHitDefense defense;
        float armor, protection, protectionTime, controlTime, stunTime, slow = 1f;
        bool rooted;
        Health crystalOwner;
        public static event Action<Health> CrystalShattered, CrystalApplied;
        public bool IsCrystallized => IsAlive && rooted && controlTime > 0 && crystalOwner != null;
        public int Current => current;
        public int Maximum => maximum;
        public bool IsAlive => current > 0;
        public float ControlMultiplier => stunTime > 0 ? 0 : controlTime <= 0f ? 1f : rooted ? 0f : slow;
        public bool IsStunned => stunTime > 0;
        // Readouts for the training dummy (BonecoDeTreino): what holds this body and for how long.
        public float ControlRemaining => controlTime;
        public float StunRemaining => stunTime;
        public bool IsRooted => rooted && controlTime > 0;
        public float Armor => armor;
        public float SlowMultiplier => controlTime > 0 && !rooted ? slow : 1f;
        public float ProtectionRemaining => protectionTime;
        public float Protection => protectionTime > 0 ? protection : 0;
        public CombatFaction Faction => faction;
        public static event Action<Health, int, bool> DamageTaken;
        public event Action Changed;
        public event Action Damaged;
        public event Action<Vector3, float> Impact;
        public event Action<Health> DealtHit;
        // Every hit that landed (target, source, attack, damage before armour): the enchanted weapon, splinters and the
        // other talents of the abilities listen here (HabilidadesReais).
        public static event Action<Health, Health, AttackDefinition, int> GolpeAplicado;
        void Awake() { defense = defenseSource as IHitDefense; Restore(); }
        void Update()
        {
            if (protectionTime > 0f) { protectionTime = Mathf.Max(0, protectionTime - Time.deltaTime); if (protectionTime == 0) Changed?.Invoke(); }
            if (controlTime > 0f) { controlTime = Mathf.Max(0, controlTime - Time.deltaTime); if (controlTime == 0) Changed?.Invoke(); }
            if (stunTime > 0) { stunTime = Mathf.Max(0, stunTime - Time.deltaTime); if (stunTime == 0) Changed?.Invoke(); }
            // Regeneration (09/12/2026): life per second, little by little (whole points).
            if (RegeneracaoPorSegundo > 0 && IsAlive && current < maximum)
            {
                regenAcumulada += RegeneracaoPorSegundo * Time.deltaTime;
                if (regenAcumulada >= 1) { int n = Mathf.FloorToInt(regenAcumulada); regenAcumulada -= n; current = Mathf.Min(maximum, current + n); Changed?.Invoke(); }
            }
            else regenAcumulada = 0;
        }
        // Life regained per second. Heroes start with RegeneracaoBase; items or talents can add to it later.
        public const float RegeneracaoBase = .5f;
        public float RegeneracaoPorSegundo { get; set; }
        float regenAcumulada;
        public void Configure(int hitPoints, CombatFaction team, float reduction = 0f, PlayerMotor dodge = null)
        { maximum = Mathf.Max(1, hitPoints); faction = team; armor = Mathf.Clamp(reduction, 0, 0.75f); dodgeSource = dodge; RegeneracaoPorSegundo = team == CombatFaction.Player ? RegeneracaoBase : 0; Restore(); }
        // Level of this body (enemies: from their area, NivelDosInimigos; heroes: their own). 0 = no level.
        public int Nivel { get; private set; }
        // What multiplies every blow this body gives (enemies: by level, Atributos.EscalaDoDanoDoInimigo).
        public float EscalaDeDano { get; private set; } = 1;
        public void DefinirNivel(int nivel, float escalaDeDano = 1) { Nivel = Mathf.Max(0, nivel); EscalaDeDano = Mathf.Max(0, escalaDeDano); }
        // PvP (11/12/2026): another player's body that is hostile to you (red name / X1) takes your hits though it is on
        // the players' side (the creatures keep hitting it too). Never true for your own hero.
        public bool HostilAosJogadores { get; set; }
        public bool CanReceiveFrom(Health source) => IsAlive && source != this && (source == null || source.faction != faction || (HostilAosJogadores && source.faction == CombatFaction.Player));
        // Who is giving the hit being applied right now (null = a creature's periodic damage, a trap...): the network
        // needs to know if the damage on a player's body came from you (PvP) or from a creature.
        public static Health FonteAtual { get; private set; }
        public void ConfigureDefense(MonoBehaviour modifier) { defenseSource = modifier; defense = modifier as IHitDefense; }
        // Carried by a blow (the Netuno's bull and whirlpool): whoever moves this body takes it to CarriedTo instead
        // of walking (EnemyMotor, the animals, the training targets). Renewed every frame by the blow; it ends by itself.
        Vector3 carriedTo; float carriedUntil;
        public bool Carried => IsAlive && Time.time < carriedUntil;
        public Vector3 CarriedTo => carriedTo;
        // Avatar do Breu: nothing holds this body (no root, slow, stun or being carried).
        bool Livre { get { var e = GetComponent<EstadosDeCombate>(); return e != null && e.Breu; } }
        public void Carry(Vector3 point, float duration)
        { if (!IsAlive || Livre) return; carriedTo = point; carriedUntil = Time.time + Mathf.Max(0, duration); stunTime = Mathf.Max(stunTime, duration); }
        // Frees this body from what holds it (root, slow, stun): Brotar's "Raiz Amiga".
        public void Soltar() { controlTime = 0; stunTime = 0; crystalOwner = null; Changed?.Invoke(); }
        public void Stun(float duration) { if (Livre) return; stunTime = Mathf.Max(stunTime, Mathf.Max(0, duration)); Changed?.Invoke(); }
        public void Protect(float reduction, float duration)
        { protection = Mathf.Clamp(reduction, 0, 0.8f); protectionTime = Mathf.Max(0, duration); Changed?.Invoke(); }
        // Root or slow from an ability without a hit (frost on the weapon, roots...).
        public void ApplyControl(ControlEffect effect, float duration, float slowMultiplier = .5f)
        {
            if (!IsAlive || effect == ControlEffect.None || duration <= 0 || Livre) return;
            rooted = effect == ControlEffect.Root; crystalOwner = null; slow = Mathf.Clamp(slowMultiplier, .05f, 1f);
            controlTime = Mathf.Max(controlTime, duration); Changed?.Invoke();
        }
        public void Push(Vector3 direction,float force){if(IsAlive)Impact?.Invoke(direction,Mathf.Clamp(force,0,5));}
        public bool ApplyHit(AttackDefinition attack, Vector3 direction, Health source, float damageScale = 1, bool critical = false)
        {
            float build=source!=null?source.GetComponent<CombatBuildEffects>()?.Against(this)??1:1;
            float multiplier = defense != null ? Mathf.Clamp01(defense.DamageMultiplier(direction, source, attack)) : 1;
            bool shatter = attack.prismaticEffect == PrismaticEffect.Shatter && IsCrystallized && crystalOwner == source;
            float comboMultiplier = shatter ? 1.5f : 1f;
            if (!CanReceiveFrom(source) || multiplier <= 0) return false;
            // Statuses from abilities: a block cancels the hit; marked or vulnerable bodies take more.
            var estados = GetComponent<EstadosDeCombate>();
            // The giver's level scale (enemies), and a hero hitting an enemy above his level does less (Atributos.PenalidadeDeNivel).
            float escala = source != null ? source.EscalaDeDano : 1;
            if (source != null && source.faction == CombatFaction.Player && faction == CombatFaction.Enemy && Nivel > 0 && source.Nivel > 0) escala *= Atributos.PenalidadeDeNivel(Nivel, source.Nivel);
            int planned = Mathf.Max(1, Mathf.RoundToInt(attack.damage * Mathf.Max(0, damageScale) * multiplier * build * comboMultiplier * escala));
            if (estados != null && estados.Bloqueia(source, planned)) return false;
            if (estados != null) planned = Mathf.Max(1, Mathf.RoundToInt(planned * estados.Multiplicador(source)));
            bool entrou; FonteAtual = source;
            try { entrou = ApplyDamage(planned, critical); } finally { FonteAtual = null; }
            if (!entrou) return false;
            if (shatter)
            {
                crystalOwner = null;
                controlTime = 0;
                CrystalShattered?.Invoke(this);
                Changed?.Invoke();
            }
            if (attack.control != ControlEffect.None && attack.controlDuration > 0f && !Livre)
            { rooted = attack.control == ControlEffect.Root; crystalOwner = rooted && attack.prismaticEffect == PrismaticEffect.Imprison ? source : null; slow = Mathf.Clamp(attack.slowMultiplier, 0.05f, 1f); controlTime = attack.controlDuration; if (IsCrystallized) CrystalApplied?.Invoke(this); Changed?.Invoke(); }
            if (attack.knockback > 0) Impact?.Invoke(direction, attack.knockback);
            if (source != null) source.DealtHit?.Invoke(this);
            if (estados != null) estados.Apanhou(source, planned);
            var dele = source != null ? source.GetComponent<EstadosDeCombate>() : null;
            if (dele != null && dele.RouboPorDano > 0) source.Heal(Mathf.Max(1, Mathf.RoundToInt(planned * dele.RouboPorDano)));
            GolpeAplicado?.Invoke(this, source, attack, planned);
            if (source != null) source.GetComponent<EstadosDeCombate>()?.Acertou(this);
            if (EstadosDeCombate.AoAcertar.TryGetValue(attack, out var hook)) hook(this, source);
            return true;
        }
        public string PeriodicDamageLabel { get; private set; }
        public void ApplyPeriodicDamage(int damage, string label)
        {
            PeriodicDamageLabel = label;
            try { ApplyDamage(damage); }
            finally { PeriodicDamageLabel = null; }
        }
        public bool ApplyDamage(int damage) => ApplyDamage(damage, false);
        bool ApplyDamage(int damage, bool critical)
        {
            if(damage<=0||current<=0)return false;if(dodgeSource!=null&&dodgeSource.IsInvulnerable){dodgeSource.ConfirmPerfectDodge();return false;}
            var shield=GetComponent<EstadosDeCombate>();if(shield!=null){damage=shield.Absorve(damage);if(damage<=0){Changed?.Invoke();return true;}}
            int finalDamage = ProgressionStats.MitigatedDamage(damage,armor*(GetComponent<CombatAilments>()?.DefenseScale??1)*(shield!=null?shield.Armadura:1),Mathf.Max(protectionTime>0?protection:0,GetComponent<CombatBuildEffects>()?.Shelter??0));
            // Coração de Pedra: nothing gets through while it lasts; it is kept for later (half of it, at the end).
            if (shield != null && shield.Pedra) { shield.GuardarNaPedra(finalDamage); DamageTaken?.Invoke(this, 0, critical); Changed?.Invoke(); return true; }
            int lost = Mathf.Min(current, finalDamage);
            current -= lost;
            DamageTaken?.Invoke(this, lost, critical);
            Damaged?.Invoke();
            Changed?.Invoke();
            return true;
        }
        // Life lost straight away (no armour, no shield): the price of the Pacto de Sangue and of the Coração de Pedra.
        // Never below 1 unless 'podeMatar'.
        public void PerderVida(int quanto, bool podeMatar = false)
        {
            if (quanto <= 0 || current <= 0) return;
            int lost = Mathf.Min(quanto, podeMatar ? current : current - 1);
            if (lost <= 0) return;
            current -= lost; DamageTaken?.Invoke(this, lost, false); Damaged?.Invoke(); Changed?.Invoke();
        }
        public void Restore() { GetComponent<CombatAilments>()?.Clear();current = maximum; crystalOwner = null; protectionTime = controlTime = stunTime = 0f; Changed?.Invoke(); }
        public void ApplyAttributes(int hitPoints, float reduction)
        {
            // 09/12/2026 (Fabricio): when the maximum changes, the life you are MISSING stays the same — a piece that gives
            // +20 gives +20 now, and entering an area (base life first, then the equipment) starts full, not at the base 72.
            int novo = Mathf.Max(1, hitPoints), falta = Mathf.Max(0, maximum - current);
            maximum = novo; armor = Mathf.Clamp(reduction, 0, .75f);
            if (current > 0) current = Mathf.Clamp(maximum - falta, 1, maximum);
            Changed?.Invoke();
        }
        // Every heal that landed (body, life gained): a heal on another player's stand-in is sent to him (MundoCompartilhado).
        public static event Action<Health, int> Curou;
        public bool Heal(int amount)
        {
            if (!IsAlive || amount <= 0 || current >= maximum) return false;
            int antes = current; current = Mathf.Min(maximum, current + amount); Changed?.Invoke();
            Curou?.Invoke(this, current - antes); return true;
        }
        public bool Revive(float fraction)
        {
            if (IsAlive || float.IsNaN(fraction) || float.IsInfinity(fraction) || fraction <= 0) return false;
            current = Mathf.Max(1, Mathf.RoundToInt(maximum * Mathf.Clamp01(fraction)));
            crystalOwner = null; protectionTime = controlTime = stunTime = 0; Changed?.Invoke(); return true;
        }
        // Presentation-only replicas call this after an authenticated host snapshot.
        public void SetReplicaState(int hitPoints, int capacity)
        { int previous = current; maximum = Mathf.Clamp(capacity, 1, 100000); current = Mathf.Clamp(hitPoints, 0, maximum); if (previous > current) Damaged?.Invoke(); Changed?.Invoke(); }
    }
}
