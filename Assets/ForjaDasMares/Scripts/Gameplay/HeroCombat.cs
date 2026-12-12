using UnityEngine;

namespace ForjaDasMares
{
    public sealed class HeroCombat : MonoBehaviour
    {
        [SerializeField] PlayerMotor motor;
        [SerializeField] Health health;
        [SerializeField] Transform origin;
        [SerializeField] CombatEffectPool pool;
        [SerializeField] LayerMask targets, geometry, allies;
        [SerializeField] CombatFlowDefinition flow;
        bool wasHeld;float heavyBuffer;float heldTime, heavyCooldown, superBuffer, furyRemaining;
        AbilityDefinition weaponAbility, castingAbility;
        AbilityDefinition[] regionalSkills;
        System.Func<int> regionalSkillCount;
        // Waiting time of each ability (not of each slot), so swapping bars does not reset or share it.
        readonly System.Collections.Generic.Dictionary<AbilityDefinition, float> abilityCooldowns = new System.Collections.Generic.Dictionary<AbilityDefinition, float>();
        readonly System.Collections.Generic.List<AbilityDefinition> cooldownKeys = new System.Collections.Generic.List<AbilityDefinition>();
        float CooldownOf(AbilityDefinition a) => a != null && abilityCooldowns.TryGetValue(a, out var v) ? v : 0;

        // Sets what is left of an ability's wait (talents: second use, faster wait after a hit). 0 = ready now.
        public void DefinirEspera(AbilityDefinition a, float seconds)
        { if (a == null) return; if (seconds <= 0) abilityCooldowns.Remove(a); else abilityCooldowns[a] = seconds; }
        public float EsperaDe(AbilityDefinition a) => CooldownOf(a);
        public float MultiplicadorDeEspera => cooldownMultiplier;
        public void ConfigureRegionalSkills(AbilityDefinition[] skills, System.Func<int> unlocked)
        {
            regionalSkills = skills;
            regionalSkillCount = unlocked;
        }

        public AbilityDefinition RegionalSkill(int slot) =>
            regionalSkills != null && slot >= 0 && slot < regionalSkills.Length ? regionalSkills[slot] : null;
        public bool RegionalSkillUnlocked(int slot) => RegionalSkill(slot) != null && slot < (regionalSkillCount?.Invoke() ?? 0);
        public float RegionalSkillCooldown(int slot) => CooldownOf(RegionalSkill(slot));

        // Abilities answer at once (Fabricio, 03/12/2026: full control, no stuck actions): pressed during a basic attack,
        // the attack is cut and the ability starts, turned to where the player aims; pressed during another ability, it is
        // kept for a moment and starts as soon as that one ends. Where it lands (jumps, thrown things) is the aimed point.
        int guardada = -1; float guardadaAte; Vector3 miraGuardada; Vector3? pontoGuardado, miraForcada;
        public Vector3? PontoMirado { get; private set; }
        bool PodeHabilidade => profile != null && health.IsAlive && !health.IsStunned && !(active && special) && !motor.IsDodging && !motor.IsCharging;
        public bool TryRegionalSkill(int slot)
        {
            if (!RegionalSkillUnlocked(slot) || CooldownOf(regionalSkills[slot]) > 0) return false;
            if (active && special && health.IsAlive)
            {
                guardada = slot; guardadaAte = Time.time + .45f;
                miraGuardada = motor.Commands is IWorldAimCommands aimed ? aimed.AimDirection : facing;
                pontoGuardado = motor.Commands is IWorldAimPoint ap && ap.PontoAlvo(out var p) ? p : (Vector3?)null;
                return true;
            }
            if (!PodeHabilidade) return false;
            PontoMirado = motor.Commands is IWorldAimPoint mira && mira.PontoAlvo(out var ponto) ? ponto : (Vector3?)null;
            return Lancar(slot);
        }
        bool Lancar(int slot)
        {
            var ability = regionalSkills[slot];
            // Pacto de Sangue: abilities cost life instead of Fôlego (1 point of Fôlego = 0,2% of the life).
            var estados = GetComponent<EstadosDeCombate>();
            if (estados != null && estados.Pacto) health.PerderVida(Mathf.Max(1, Mathf.RoundToInt(health.Maximum * HabilidadesReais.Custo(ability) * .002f)));
            else if (!EnergiaInterior.Of(this).TrySpend(HabilidadesReais.Custo(ability))) return false;
            active = false; // a basic attack in progress is cut
            abilityCooldowns[ability] = HabilidadesReais.Espera(ability) * cooldownMultiplier;
            StartAbility(ability);
            return true;
        }
        // Damage of one basic blow of the weapon in hand (what "1 golpe" means on the ability cards).
        public float DanoDoGolpe => BasicAttack != null ? BasicAttack.damage * damageMultiplier : 0;
        System.Func<bool> hasRegionalWeapon, hasRegionalSkill;
        public bool CanUseWeapon=>hasRegionalWeapon?.Invoke()??true;
        public bool CanUseSkill=>hasRegionalSkill?.Invoke()??true;
        public bool HeavyMode {get;private set;}
        public void ConfigureRegionalRules(System.Func<bool> weapon,System.Func<bool> skill)
        {
            hasRegionalWeapon=weapon;
            hasRegionalSkill=skill;
        }
        public void ToggleWeaponMode()
        {
            if(CanUseWeapon&&flow!=null&&!IsBusy){HeavyMode=!HeavyMode;CancelCharge();}
        }
        public float FuryRemaining=>furyRemaining;
        public AbilityDefinition Ability=>weaponAbility!=null?weaponAbility:profile!=null?profile.special:null;
        // Super (the heavy blow), decided with Fabricio: hard to fill and rewarding.
        // (26/11) Each hit on an enemy gives 1 point, a perfect dodge 30; taking damage costs nothing.
        // After 10 s without hitting or being hit it drains 5 points a second; fighting again restarts the 10 s.
        float superCharge, lastCombat = -100, lastHealth = -1;
        public const float SuperPerfectDodge = 30, SuperPerHit = 1f, SuperLostOnHit = 0, SuperDrainPerSecond = 5, SuperIdleSeconds = 10; // 1% per hit; after 10 s out of combat it drains 5% a second
        public void AddSuper(float points) { if (ultimate || furyRemaining > 0) return; superCharge = Mathf.Clamp01(superCharge + points / 100f); lastCombat = Time.time; }
        bool heavy, ultimate;
        public bool EnhancedControls => flow != null;
        public float ChargeProgress => flow == null ? 0 : Mathf.Clamp01(heldTime / Mathf.Max(.2f, flow.holdDuration));
        public float SuperProgress => Mathf.Clamp01(superCharge);
        public bool SuperReady => flow != null && SuperProgress >= 1;
        public bool SuperQueued => superBuffer > 0;
        public bool IsHeavy => active && heavy;
        public bool IsSuper => active && ultimate;
        public int AnimationVariant { get; private set; }
        public int ActionVersion { get; private set; }
        public float ImpactTime => active ? (heavy ? Mathf.Max(.05f,flow.heavyWindup) : currentAttack.windup / (special ? 1 : AttackSpeed)) / length : .25f;
        public Vector3 StrikeOrigin=>origin!=null?origin.position:transform.position+Vector3.up;
        // Where shots leave from (the body moves it to the tip of a staff held in the hand).
        public Transform StrikePoint=>origin;
        // What the scripted abilities (HabilidadesReais) need to act.
        public Health Owner => health;
        public PlayerMotor Motor => motor;
        public DamageResolver Resolver => resolver;
        public int WallMask => geometry;
        public int AllyMask => allies;
        public Vector3 Facing => facing;
        public float StrikeScale => strikeScale;
        public bool Critical => strikeCritical;
        // Ranged weapon (staff, bow...): abilities take their far form.
        public bool RangedWeapon => BasicAttack != null && BasicAttack.shape == AttackShape.Projectile;
        // Tip of the weapon in the hand (staff). Shots leave from it when it is in front of the hero,
        // and bend toward the line the hero aims at, so they never fly off to the side.
        public Transform Muzzle { get; set; }
        Vector3 ShotFrom(Vector3 facing)
        {
            // Always the same point: in front of the chest, whatever the arm is doing in the animation,
            // so every shot leaves from the same place and flies straight where the hero aims.
            Vector3 o = origin.position, front = o + facing * .45f;
            return Physics.Linecast(o, front, geometry, QueryTriggerInteraction.Ignore) ? o + facing * .05f : front;
        }
        Vector3 ShotDirection(Vector3 start, Vector3 direction)
        {
            Vector3 target = origin.position + direction * Mathf.Max(3f, currentAttack != null ? currentAttack.range : 3f);
            Vector3 d = target - start; d.y = 0;
            return d.sqrMagnitude > .0001f ? d.normalized : direction;
        }
        bool OriginClear=>!Physics.Linecast(transform.position+Vector3.up,origin.position,geometry,QueryTriggerInteraction.Ignore)&&!Physics.CheckSphere(origin.position,.04f,geometry,QueryTriggerInteraction.Ignore);
        public float EffectRange => currentAttack != null ? currentAttack.range * (heavy && flow != null ? Mathf.Max(1,flow.heavyRangeMultiplier) : 1) : 2;
        public void ConfigureFlow(CombatFlowDefinition settings) { flow = settings; superBuffer = heldTime = heavyCooldown = furyRemaining = 0; superCharge = 0; }
        void OnEnable() { if(health != null) { health.DealtHit -= ConfirmedHit; health.DealtHit += ConfirmedHit; } }
        void OnDisable() { if(health != null) health.DealtHit -= ConfirmedHit; heldTime = superBuffer = 0; }
        void ConfirmedHit(Health target)
        { if(!ultimate && furyRemaining<=0 && (mecanica == null || !mecanica.SemCarga) && health.IsAlive && (target.Faction == CombatFaction.Enemy || target.Faction == CombatFaction.Training)) AddSuper(SuperPerHit); }
        readonly DamageResolver resolver = new DamageResolver();
        readonly Collider[] nearbyAllies = new Collider[24];
        HeroDefinition profile;
        AttackDefinition currentAttack;
        Vector3 facing;
        float elapsed, length, specialCooldown;
        int combo;
        bool active, special, resolved, chargeWindow;
        AttackDefinition[] equipmentAttacks;
        bool strikeCritical;
        float criticalMultiplier=1.5f;
        public int GeometryMask=>geometry.value;
        public int TargetMask=>targets.value;
        float damageMultiplier = 1, attackSpeed = 1, cooldownMultiplier = 1, criticalChance, elementalDamage, strikeScale = 1;
        bool twinStrike, secondResolved;
        AttackDefinition legendaryEcho;
        // A special weapon's own Super (EquipmentDefinition.superAttack) and its own way of playing (MecanicasDeArma:
        // passive, what its Super does). Kept while the same weapon stays in the hand (so the passive's charge is not lost).
        AttackDefinition weaponHeavy, weaponSuper;
        MecanicaDeArma mecanica;
        ProjectileLook shotLook; // what the weapon in hand shoots: arrow (bow), meteor (staff), ball (others)
        public MecanicaDeArma Mecanica => mecanica;
        // True while the weapon itself is out of the hand because of its Super (the hand model hides).
        public bool ArmaLancada => mecanica != null && mecanica.ArmaFora;
        public void ApplyWeaponMoves(EquipmentDefinition weapon)
        {
            weaponSuper = weapon != null ? weapon.superAttack : null;
            shotLook = weapon == null ? ProjectileLook.Ball : weapon.category == WeaponCategory.Bow ? ProjectileLook.Arrow : weapon.category == WeaponCategory.Staff ? ProjectileLook.Meteor : ProjectileLook.Ball;
            if (mecanica == null || mecanica.Arma != weapon) { mecanica?.Zerar(); mecanica = MecanicasDeArma.Criar(weapon); }
        }
        bool echoResolved;
        public AttackDefinition BasicAttack => equipmentAttacks != null && equipmentAttacks.Length > 0 ? equipmentAttacks[0] : profile != null ? profile.attacks[0] : null;
        public float AttackSpeed => Mathf.Min(2.5f,(GetComponent<CombatBuildEffects>()?.Tempo??1)*attackSpeed*(furyRemaining>0&&flow!=null?Mathf.Clamp(flow.furyAttackSpeed,1,2):1));
        public void AddTargets(int mask)=>targets|=mask;
        public void ApplyEquipment(AttackDefinition[] attacks, StatSnapshot stats, float rarityPower, bool twin, AttackDefinition echo = null, AbilityDefinition ability = null)
        { if (health != null) health.DefinirNivel(stats.level); equipmentAttacks = attacks; weaponAbility=ability; damageMultiplier = stats.damageMultiplier * rarityPower; attackSpeed = stats.attackSpeed; cooldownMultiplier = stats.cooldownMultiplier; criticalChance = stats.criticalChance;criticalMultiplier=stats.criticalMultiplier>=1?stats.criticalMultiplier:1.5f; elementalDamage = stats.elementalDamage; twinStrike = twin; legendaryEcho = echo; }
        public bool IsAttacking => active && !special;
        public bool IsUsingSpecial => active && special;
        public bool IsBusy => active;
        public bool MovementWindowOpen=>!active||NormalizedTime>=ImpactTime+.04f;
        public void CancelCharge(){wasHeld=false;heldTime=heavyBuffer=0;}
        public float NormalizedTime => active ? Mathf.Clamp01(elapsed / length) : 0;
        public float SpecialCooldownRemaining => regionalSkills != null ? CooldownOf(RegionalSkill(0)) : specialCooldown;
        public HeroDefinition Profile => profile;
        public CombatEffectPool Pool => pool;
        public void Configure(PlayerMotor player, Health owner, Transform strike, CombatEffectPool effects, int targetMask, int wallMask, int allyMask)
        { motor = player; health = owner; origin = strike; pool = effects; targets = targetMask; geometry = wallMask; allies = allyMask; }
        public void ApplyHero(HeroDefinition hero) { profile = hero; equipmentAttacks = null; weaponAbility=null; legendaryEcho = null; weaponHeavy = weaponSuper = null; mecanica?.Zerar(); mecanica = null; damageMultiplier = attackSpeed = cooldownMultiplier = 1; criticalChance = elementalDamage = 0; twinStrike = false; combo = 0; ResetCombat(); }
        // ---- 11/12/2026 (multiplayer): the copy on another player's body that only DRAWS his weapon's Super ----
        // (no target layer: it hits nothing; the damage happened on his phone).
        bool fantoche;
        public static event System.Action<HeroCombat> SuperUsada;
        public static HeroCombat Fantoche(Transform corpo, Health dono, CombatEffectPool efeitos, int paredes)
        {
            var go = new GameObject("FantocheDaSuper"); go.SetActive(false);
            go.transform.SetParent(corpo, false);
            var c = go.AddComponent<HeroCombat>();
            c.fantoche = true; c.health = dono; c.origin = go.transform; c.pool = efeitos; c.targets = 0; c.geometry = paredes; c.allies = 0;
            c.enabled = false; go.SetActive(true);
            return c;
        }
        public void SuperDoOutro(EquipmentDefinition arma, Vector3 direcao)
        {
            if (!fantoche || arma == null) return;
            if (mecanica == null || mecanica.Arma != arma) { mecanica?.Zerar(); mecanica = MecanicasDeArma.Criar(arma); }
            if (mecanica == null) return;
            facing = direcao.sqrMagnitude > .0001f ? direcao.normalized : transform.forward; strikeScale = 1; strikeCritical = false;
            var golpe = arma.superAttack != null ? arma.superAttack : arma.attacks != null && arma.attacks.Length > 0 ? arma.attacks[0] : null;
            if (golpe == null) return;
            EfeitosDeHabilidade.DoOutro(() => mecanica.Super(this, golpe));
        }
        public void PassoDoOutro(float dt)
        {
            if (!fantoche || mecanica == null) return;
            facing = transform.parent != null ? transform.parent.forward : transform.forward;
            EfeitosDeHabilidade.DoOutro(() => mecanica.Passo(this, dt));
        }
        void OnDestroy() { if (fantoche) mecanica?.Zerar(); }

        void Awake()
        {
            if (fantoche) return;
            if (motor == null || health == null || origin == null || pool == null)
            { Debug.LogError("HeroCombat has incomplete scene references.", this); enabled = false; }
        }
        void Update()
        {
            if (motor.Commands is IHeroCommands input)
            {
                if (input.TakeSpecial()) TrySpecial();
                bool pressed = input.TakeAttack();
                var continuous = motor.Commands as IContinuousCombatCommands;
                if(continuous != null && continuous.CombatBlocked) heldTime = superBuffer = heavyBuffer = 0;
                else ProcessAttackInput(continuous != null && continuous.AttackHeld, pressed, continuous != null && continuous.TakeSuper(), Time.deltaTime);
            }
            Simulate(Time.deltaTime);
        }
        public void ProcessAttackInput(bool held, bool pressed, bool superRequested, float deltaTime)
        {
            if (!health.IsAlive || health.IsStunned || motor.IsDodging) { wasHeld=false;heavyBuffer=0;heldTime = superBuffer = 0; return; }
            // No heavy attack on the weapon any more (decided with Fabricio): holding just keeps attacking.
            // The heavy blow is the Super, charged by hitting enemies; each weapon will have its own.
            wasHeld = held; heldTime = 0; heavyBuffer = 0;
            if(flow != null && superRequested && SuperReady)superBuffer = Mathf.Max(.1f,flow.superInputBuffer);
            if(superBuffer > 0 && TrySuper()){superBuffer = 0;return;}
            if(pressed || held) TryAttack();
        }
        bool CanStart => profile != null && health.IsAlive && !health.IsStunned && !active && !motor.IsDodging && !motor.IsCharging;
        public bool TryAttack()
        {
            if(!CanUseWeapon)return false;
            var attacks = equipmentAttacks ?? (profile != null ? profile.attacks : null);
            if (!CanStart || attacks == null || attacks.Length == 0) return false;
            currentAttack = attacks[combo % attacks.Length]; combo++;
            Begin(false, (currentAttack.windup + currentAttack.recovery + (twinStrike ? .08f : 0)) / AttackSpeed); AnimationVariant = RangedWeapon ? 0 : (combo-1)%3; return true;
        }
        public bool TryHeavy()
        {
            if(!CanUseWeapon || flow == null || heavyCooldown > 0 || !CanStart || BasicAttack == null) return false;
            currentAttack = weaponHeavy != null ? weaponHeavy : BasicAttack.returningProjectile && weaponAbility != null ? weaponAbility.hit : BasicAttack; Begin(false, Mathf.Max(flow.heavyWindup+.1f,flow.heavyDuration)); heavy = true; AnimationVariant = 3;
            strikeScale *= Mathf.Max(1,flow.heavyMultiplier); heldTime = 0; heavyCooldown = Mathf.Max(.1f,flow.heavyCooldown); motor.LockFacing(flow.heavyWindup); return true;
        }
        public bool TrySuper()
        {
            if(!CanUseWeapon || !CanStart || !SuperReady) return false;
            // The weapon's own Super asset, or (common weapons and the boomerang) a Super written in MecanicasDeArma,
            // which starts from the weapon's basic blow. Without this the R key did nothing on those weapons.
            var own = weaponSuper != null ? weaponSuper : mecanica != null && mecanica.TemSuper ? BasicAttack : null;
            if(own!=null)
            {
                currentAttack = own; Begin(true, Mathf.Max(currentAttack.windup + currentAttack.recovery, mecanica != null ? mecanica.SuperTempo : 0)); ultimate = true; AnimationVariant = 4;
                superCharge = 0; heldTime = superBuffer = 0; motor.LockFacing(currentAttack.windup); return true;
            }
            if(flow.furyDuration>0)
            {
                if(furyRemaining>0)return false;
                furyRemaining=Mathf.Clamp(flow.furyDuration,.1f,12);superCharge=0;heldTime=superBuffer=0;return true;
            }
            if(flow.superAttack==null)return false;
            currentAttack = flow.superAttack; Begin(true, currentAttack.windup + currentAttack.recovery); ultimate = true; AnimationVariant = 4;
            superCharge = 0; heldTime = superBuffer = 0; motor.LockFacing(currentAttack.windup); return true;
        }
        public bool TrySpecial()
        {
            if (regionalSkills != null) return TryRegionalSkill(0);
            if (!CanUseSkill || !CanStart || specialCooldown > 0 || Ability == null) return false;
            if (!EnergiaInterior.Of(this).TrySpend(Ability.energyCost)) return false;
            specialCooldown = Ability.cooldown * cooldownMultiplier;
            StartAbility(Ability);
            return true;
        }
        void StartAbility(AbilityDefinition ability)
        {
            castingAbility = ability;
            currentAttack = ability.hit;
            float extra = ability.effect == AbilityEffect.ProtectionCharge ? ability.chargeDuration : 0;
            Begin(true, currentAttack.windup + currentAttack.recovery + extra);
            if (currentAttack.prismaticEffect != PrismaticEffect.None)
                AnimationVariant = currentAttack.prismaticEffect == PrismaticEffect.Shatter ? 5 : currentAttack.prismaticEffect == PrismaticEffect.Pulse ? 6 : 7;
        }
        void Begin(bool ability, float duration)
        {
            active = true; special = ability; elapsed = 0; length = Mathf.Max(0.05f, duration); resolved = chargeWindow = false;
            heavy = ultimate = false; AnimationVariant = 0; ActionVersion++;
            var desired = miraForcada ?? (motor.Commands is IWorldAimCommands aimed ? aimed.AimDirection : Vector3.zero);
            desired.y = 0;
            facing = desired.sqrMagnitude > .0001f ? desired.normalized : transform.forward;
            facing.y = 0; facing.Normalize();
            transform.rotation = Quaternion.LookRotation(facing);
            strikeCritical = Random.value < criticalChance;
            strikeScale = (GetComponent<CombatBuildEffects>()?.ConsumeCounter()??1)*ProgressionStats.StrikeMultiplier(damageMultiplier,elementalDamage,strikeCritical,criticalMultiplier);
            secondResolved = echoResolved = false; // A cast keeps its pose aligned with the committed shot while movement stays free.
            motor.LockFacing(currentAttack.windup / (ability ? 1 : AttackSpeed)); resolver.Clear();
        }
        public void Simulate(float deltaTime)
        {
            if (mecanica != null)
            {
                bool daSuper = mecanica.SemCarga;   // while the Super runs, its effects stay here (the others replay it)
                if (daSuper) EfeitosDeHabilidade.Local++;
                try { mecanica.Passo(this, Mathf.Max(0, deltaTime)); }
                finally { if (daSuper) EfeitosDeHabilidade.Local--; }
            }
            // An ability pressed during another one starts as soon as that one ends.
            if (guardada >= 0 && !(active && special))
            {
                int slot = guardada; guardada = -1;
                if (Time.time <= guardadaAte && PodeHabilidade && RegionalSkillUnlocked(slot) && CooldownOf(regionalSkills[slot]) <= 0)
                { miraForcada = miraGuardada; PontoMirado = pontoGuardado; Lancar(slot); miraForcada = null; }
            }
            heavyBuffer=Mathf.Max(0,heavyBuffer-Mathf.Max(0,deltaTime));furyRemaining=Mathf.Max(0,furyRemaining-Mathf.Max(0,deltaTime));
            // Super: taking a hit costs charge; out of the fight it slowly drains.
            if (health != null)
            {
                float now = health.Current;
                if (lastHealth >= 0 && now < lastHealth && health.IsAlive) lastCombat = Time.time; // being hit keeps you in combat (the charge is kept)
                lastHealth = now;
            }
            if (superCharge > 0 && Time.time - lastCombat > SuperIdleSeconds) superCharge = Mathf.Max(0, superCharge - SuperDrainPerSecond / 100f * Mathf.Max(0, deltaTime));
            if (abilityCooldowns.Count > 0)
            {
                cooldownKeys.Clear(); cooldownKeys.AddRange(abilityCooldowns.Keys);
                foreach (var key in cooldownKeys) { float left = abilityCooldowns[key] - Mathf.Max(0, deltaTime); if (left <= 0) abilityCooldowns.Remove(key); else abilityCooldowns[key] = left; }
            }
            specialCooldown = Mathf.Max(0, specialCooldown - Mathf.Max(0, deltaTime));
            heavyCooldown = Mathf.Max(0, heavyCooldown - Mathf.Max(0,deltaTime));
            superBuffer = Mathf.Max(0,superBuffer - Mathf.Max(0,deltaTime));
            if (!health.IsAlive || health.IsStunned || motor.IsDodging) { if(!health.IsAlive)furyRemaining=0;active = false; chargeWindow = false; return; }
            if (!active) return;
            // A local mouse cast uses the direction captured in Begin. Later clicks can queue movement.
            if(!resolved && currentAttack.shape == AttackShape.Projectile && motor.Commands is IWorldAimCommands aimed &&
                !(motor.Commands is ArenaInput localInput && localInput.Desktop?.EffectiveMouseMode == true))
            {
                Vector3 direction=aimed.AimDirection;direction.y=0;
                if(direction.sqrMagnitude>.0001f){facing=direction.normalized;transform.rotation=Quaternion.LookRotation(facing);}
            }
            elapsed += Mathf.Max(0, deltaTime);
            float windup = heavy ? Mathf.Max(.05f,flow.heavyWindup) : currentAttack.windup / (special ? 1 : AttackSpeed);
            if (!resolved && elapsed >= windup)
            { resolved = true; if (ultimate) ResolveSuper(); else if (special) ResolveSpecial(); else ResolveBasic(); }
            if (!special && !heavy && twinStrike && !secondResolved && elapsed >= windup + .08f / AttackSpeed)
            { secondResolved = true; ResolveBasic(); }
            if (chargeWindow && OriginClear && elapsed <= currentAttack.windup + castingAbility.chargeDuration)
                resolver.Area(origin.position + facing * 0.4f, 1.4f, facing, 180f, currentAttack, health, targets, geometry, false, strikeScale, strikeCritical);
            if (elapsed >= length) { active = false; chargeWindow = false; }
        }
        void ResolveBasic()
        {
            if(!OriginClear)return;
            if (currentAttack.shape == AttackShape.Projectile)
            {
                Vector3 start = ShotFrom(facing);
                if (!Physics.Linecast(origin.position, start, geometry))
                    for (int i = 0; i < Mathf.Clamp(currentAttack.projectileCount, 1, 5); i++)
                    { float angle = (i - (currentAttack.projectileCount - 1) * .5f) * currentAttack.projectileSpread; pool.Shoot(start, ShotDirection(start, Quaternion.Euler(0, angle, 0) * facing), currentAttack, health, targets, geometry, strikeScale, strikeCritical, shotLook); }
            }
            else
            {
                int hits = resolver.Area(origin.position, currentAttack.range * (heavy ? Mathf.Max(1,flow.heavyRangeMultiplier) : 1), facing, heavy ? Mathf.Max(160,currentAttack.arc) : currentAttack.arc, currentAttack, health, targets, geometry, true, strikeScale, strikeCritical);
                if (!heavy && !secondResolved) mecanica?.GolpeBasico(this, hits, Mathf.Max(0, combo - 1) % 3);
            }
            if(heavy&&!currentAttack.returningProjectile&&currentAttack.maximumTargets!=1) pool.PlaceZone(transform.position + facing, 1.5f,.25f,currentAttack,health,targets,geometry,false);
            if (legendaryEcho != null && (mecanica == null || !mecanica.TemPassiva) && !currentAttack.returningProjectile && combo % 3 == 0 && !echoResolved)
            { echoResolved = true; resolver.Area(origin.position, legendaryEcho.range, facing, 360, legendaryEcho, health, targets, geometry, true, strikeScale, strikeCritical); }
        }
        void ResolveSuper()
        {
            if(!OriginClear)return;
            // A weapon with its own Super does its own damage (the protection below is the same for every weapon).
            // 11/12 (multiplayer): the Super's own look is not copied piece by piece; the others replay the whole Super on
            // your body (SuperDoOutro), so here its effects stay on this phone.
            bool own;
            EfeitosDeHabilidade.Local++;
            try { own = mecanica != null && mecanica.Super(this, currentAttack); }
            finally { EfeitosDeHabilidade.Local--; }
            if (own && !fantoche) SuperUsada?.Invoke(this);
            if(!own && currentAttack.shape==AttackShape.Projectile)
            {
                for(int i=0;i<Mathf.Clamp(currentAttack.projectileCount,1,5);i++)
                {float angle=(i-(currentAttack.projectileCount-1)*.5f)*currentAttack.projectileSpread;var from=ShotFrom(facing);pool.Shoot(from,ShotDirection(from,Quaternion.Euler(0,angle,0)*facing),currentAttack,health,targets,geometry, strikeScale, strikeCritical, shotLook);}
            }
            else if(!own) resolver.Area(origin.position, currentAttack.range, facing,360,currentAttack,health,targets,geometry,true, strikeScale, strikeCritical);
            if(flow.superProtection>0)
            {
                health.Protect(flow.superProtection,flow.protectionDuration);
                int count=Physics.OverlapSphereNonAlloc(transform.position,currentAttack.range,nearbyAllies,allies,QueryTriggerInteraction.Ignore);
                for(int i=0;i<count;i++){var ally=nearbyAllies[i].GetComponentInParent<Health>();if(ally!=null&&ally.Faction==health.Faction&&!ally.HostilAosJogadores&&ally.IsAlive&&!Physics.Linecast(origin.position,ally.transform.position+Vector3.up,geometry,QueryTriggerInteraction.Ignore))ally.Protect(flow.superProtection,flow.protectionDuration);}
            }
            if(!own) pool.PlaceZone(transform.position,currentAttack.shape==AttackShape.Projectile?2.5f:currentAttack.range,.45f,currentAttack,health,targets,geometry,false);
        }
        void ResolveSpecial()
        {
            AbilityDefinition ability = castingAbility;
            if(!OriginClear&&ability.effect!=AbilityEffect.ProtectionCharge)return;
            if(ability.effect==AbilityEffect.Scripted){HabilidadesReais.Executar(this,ability);return;}
            if(ability.effect==AbilityEffect.WeaponStrike)
            {
                if(currentAttack.shape==AttackShape.Projectile)
                {for(int i=0;i<Mathf.Clamp(currentAttack.projectileCount,1,5);i++){var from=ShotFrom(facing);pool.Shoot(from,ShotDirection(from,Quaternion.Euler(0,(i-(currentAttack.projectileCount-1)*.5f)*currentAttack.projectileSpread,0)*facing),currentAttack,health,targets,geometry, strikeScale, strikeCritical, shotLook);}}
                else resolver.Area(origin.position,currentAttack.range,facing,currentAttack.arc,currentAttack,health,targets,geometry,true, strikeScale, strikeCritical);
            }
            else if (ability.effect == AbilityEffect.Trap)
            {
                Vector3 point = origin.position + facing * ability.placementDistance;
                if (Physics.Linecast(origin.position, point, geometry, QueryTriggerInteraction.Ignore) || Physics.CheckSphere(point, 0.2f, geometry, QueryTriggerInteraction.Ignore)) return;
                if (pool.PlaceZone(point, ability.radius, ability.trapLifetime, currentAttack, health, targets, geometry, true, strikeScale, strikeCritical))
                    pool.PrismBurst(new Vector3(point.x,.08f,point.z), ability.radius, 4, .8f);
            }
            else if (ability.effect == AbilityEffect.ProtectionCharge)
            {
                health.Protect(ability.protectionReduction, ability.protectionDuration);
                int count = Physics.OverlapSphereNonAlloc(origin.position, ability.radius, nearbyAllies, allies, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    Health ally = nearbyAllies[i].GetComponentInParent<Health>();
                    if (ally != null && ally.Faction == CombatFaction.Player && !ally.HostilAosJogadores && ally.IsAlive && !Physics.Linecast(origin.position, nearbyAllies[i].bounds.center, geometry))
                        ally.Protect(ability.protectionReduction, ability.protectionDuration);
                }
                System.Array.Clear(nearbyAllies, 0, count);
                chargeWindow = motor.StartCharge(facing, ability.chargeDuration, ability.chargeSpeed);
                pool.PrismBurst(transform.position + Vector3.up * .08f, ability.radius, 5, ability.protectionDuration);
            }
            else
            {
                resolver.Area(origin.position, ability.radius, facing, 360f, currentAttack, health, targets, geometry, true, strikeScale, strikeCritical);
                if (currentAttack.prismaticEffect == PrismaticEffect.Pulse || currentAttack.prismaticEffect == PrismaticEffect.Imprison)
                    pool.PrismBurst(transform.position + Vector3.up * .08f, ability.radius, currentAttack.prismaticEffect == PrismaticEffect.Pulse ? 1 : 2);
                else pool.PrismBurst(transform.position + Vector3.up * .08f, ability.radius, 3, .7f);
            }
        }
        public void ResetCombat() {mecanica?.Zerar();abilityCooldowns.Clear();wasHeld=false;heavyBuffer=0; active = special = resolved = chargeWindow = heavy = ultimate = false; combo = 0; superCharge = 0; furyRemaining=0; superBuffer = heldTime = heavyCooldown = elapsed = specialCooldown = 0; resolver.Clear(); if (pool != null) pool.ClearOwned(health); }
    }
}
