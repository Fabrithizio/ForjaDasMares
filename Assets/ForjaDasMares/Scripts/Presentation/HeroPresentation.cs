using UnityEngine;
namespace ForjaDasMares
{
    public enum HeroState { Idle, Walk, Attack, Skill, Dodge, Hit, Dead, Victory }
    [DefaultExecutionOrder(50)]
    public sealed class HeroPresentation : MonoBehaviour
    {
        [SerializeField] Transform[] models;
        [SerializeField] PlayerMotor motor;
        [SerializeField] HeroCombat combat;
        [SerializeField] Health health;
        // Caster look (spell bursts instead of blade trails) comes from the weapon in hand, not from the body.
        public bool HasCastingView=>EquippedWeapon!=null&&(EquippedWeapon.category==WeaponCategory.Staff||EquippedWeapon.category==WeaponCategory.Grimoire||EquippedWeapon.category==WeaponCategory.MagicWeapon);
        Transform visible;
        HeroModelView visibleView;
        float hitTime, victoryTime;
        Vector3 previousPosition;
        bool hasPosition;
        public EquipmentDefinition EquippedWeapon {get;private set;}
        // The weapon's own mechanic (passive...) of the hero played here; none for other players' copies.
        // Another player's body (ReplicaMode): his weapon's look follows the copy that replays his Super (JogadorRemoto).
        public HeroCombat FantocheDaSuper { get; set; }
        public MecanicaDeArma Mecanica=>ReplicaMode?(FantocheDaSuper!=null?FantocheDaSuper.Mecanica:null):combat==null?null:combat.Mecanica;
        public int WallMask=>combat!=null?combat.WallMask:0;
        public float ActionProgress=>ReplicaMode?replicaAnimation:State==HeroState.Dodge?(motor.IsDodging?motor.DodgeProgress:1):State==HeroState.Hit?Mathf.Clamp01(1-hitTime/.2f):combat.NormalizedTime;
        void Start(){if(ReplicaMode)return; // another player's copy has no roster/combat (09/12 fix)
            var feedback=GetComponent<ActorImpactFeedback>()??gameObject.AddComponent<ActorImpactFeedback>();feedback.Configure(health,GetComponent<HeroRoster>().Current.feedback,this);var reach=GetComponent<HeroAttackArea>()??gameObject.AddComponent<HeroAttackArea>();reach.Configure(this,combat,GetComponent<HeroRoster>());}
        public int ActionVariant=>ReplicaMode?replicaVariant:combat.AnimationVariant;
        public int ActionVersion=>ReplicaMode?replicaVersion:combat.ActionVersion;
        public float ActionImpact=>ReplicaMode?replicaImpact:combat.ImpactTime;
        float replicaFury;
        public float FuryRemaining=>ReplicaMode?replicaFury:combat.FuryRemaining;
        public void ApplyReplicaFury(float duration){replicaFury=Mathf.Clamp(duration,0,12);}
        // No weapon in hand = no weapon stance (the body stands and walks normally).
        WeaponCategory DefaultWeaponCategory=>WeaponCategory.None;
        public void SetWeapon(EquipmentDefinition value){EquippedWeapon=value;if(visibleView!=null)visibleView.SetWeaponCategory(value!=null?value.category:DefaultWeaponCategory);}
        public HeroState State { get; private set; }
        public Transform Visible => visible;
        public bool ReplicaMode { get; set; }
        // Another player's copy (RedeDoJogo, 09/12/2026): his body (0 Expedicionário, 1 Expedicionária) and the slot to show.
        public int ReplicaGender { get; set; }
        public void MostrarComoReplica(int slot)
        {
            ReplicaMode = true;
            if (models == null || models.Length == 0) return;
            for (int i = 0; i < models.Length; i++) if (models[i] != null) models[i].gameObject.SetActive(i == slot);
            visible = models[Mathf.Clamp(slot, 0, models.Length - 1)]; visibleView = visible != null ? visible.GetComponentInChildren<HeroModelView>(true) : null;
            ResetPose(); hasPosition = false;
        }
        public float ChargeProgress=>ReplicaMode?replicaCharge:combat.ChargeProgress;
        float replicaCharge;
        float replicaAnimation,replicaImpact=.25f;int replicaVariant,replicaVersion;
        public void ApplyReplica(HeroState value, float time,int variant=0,int version=0,float impact=.25f,float charge=0) { replicaCharge=Mathf.Clamp01(charge);State = value; replicaAnimation = Mathf.Clamp01(time);replicaVariant=variant;replicaVersion=version;replicaImpact=impact; }
        public void Configure(Transform[] roots, PlayerMotor movement, HeroCombat attacks, Health hp)
        { models = roots; motor = movement; combat = attacks; health = hp; }
        void OnEnable() { if (health != null) health.Damaged += Hit; }
        void EnsureEnergy(){var energy=GetComponent<HeroWeaponEffects>();if(energy==null){energy=gameObject.AddComponent<HeroWeaponEffects>();energy.Configure(this,GetComponent<HeroRoster>(),combat);}if(GetComponent<WeaponSweepRibbon>()==null)gameObject.AddComponent<WeaponSweepRibbon>().Configure(this,combat);if(GetComponent<CortesDaEspada>()==null)gameObject.AddComponent<CortesDaEspada>().Configure(this);}
        void OnDisable() { if (health != null) health.Damaged -= Hit; }
        void Hit() { hitTime = 0.2f; victoryTime = 0; }
        public void Show(int slot)
        {
            var feedback=GetComponent<ActorImpactFeedback>();if(feedback!=null){feedback.ResetVisual();feedback.Configure(health,GetComponent<HeroRoster>().Current.feedback,this);}
            for (int i = 0; i < models.Length; i++) models[i].gameObject.SetActive(i == slot);
            // Each hero slot holds one "Corpo" (HeroModelView); ExpedicionarioCorpo puts the chosen body inside it.
            visible = models[Mathf.Clamp(slot, 0, models.Length - 1)]; visibleView = visible.GetComponentInChildren<HeroModelView>(true); ResetPose();hasPosition=false;
            if(visibleView==null)Debug.LogError("Herói sem Corpo (HeroModelView) em "+visible.name+": rode Forja/Personagem/Limpar bonecos antigos.");
            EnsureEnergy();
        }
        public void ShowVictory() { if (health.IsAlive) victoryTime = 2; }
        public void ResetPose() { hitTime = victoryTime = 0; if (visible != null) { visible.localPosition = Vector3.zero; visible.localRotation = Quaternion.identity; } }
        // Animator parameters must be set before Unity evaluates animation.
        void Update()
        {
            if(ReplicaMode)replicaFury=Mathf.Max(0,replicaFury-Time.deltaTime);
            if (visible == null || visibleView == null) return;
            Vector3 delta=transform.position-previousPosition;delta.y=0;
            float actualSpeed=hasPosition&&Time.deltaTime>0&&delta.sqrMagnitude<4?delta.magnitude/Time.deltaTime:0;
            previousPosition=transform.position;hasPosition=true;
            hitTime = Mathf.Max(0, hitTime - Time.deltaTime); victoryTime = Mathf.Max(0, victoryTime - Time.deltaTime);
            if (!ReplicaMode) State = !health.IsAlive ? HeroState.Dead : hitTime > 0 ? HeroState.Hit : motor.IsDodging ? HeroState.Dodge : combat.IsUsingSpecial ? HeroState.Skill : combat.IsAttacking ? HeroState.Attack : victoryTime > 0 ? HeroState.Victory : motor.PlanarVelocity.sqrMagnitude > 0.1f ? HeroState.Walk : HeroState.Idle;
            visibleView.SetWeaponCategory(EquippedWeapon!=null?EquippedWeapon.category:DefaultWeaponCategory);
            visible.localPosition = Vector3.zero; visible.localRotation = Quaternion.identity;
            visibleView.Animate(State, ActionProgress, actualSpeed, health.IsAlive, ReplicaMode?replicaVariant:combat.AnimationVariant, ReplicaMode?replicaVersion:combat.ActionVersion, ReplicaMode?replicaImpact:combat.ImpactTime);
        }
    }
}
