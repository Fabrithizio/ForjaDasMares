using UnityEngine;

namespace ForjaDasMares
{
    public enum MeleeFootprint { Cone, Line, Circle }
    public enum AttackShape { Arc, Projectile }
    public enum PrismaticEffect { None, Imprison, Shatter, Pulse }
    public enum ControlEffect { None, Slow, Root }
    // How a shot looks in flight. The hero picks it from the weapon in hand (bow = arrow, staff = meteor); enemies use Ball.
    public enum ProjectileLook { Ball, Arrow, Meteor }
    [CreateAssetMenu(menuName = "Forja/Attack")]
    public sealed class AttackDefinition : ScriptableObject
    {
        public AttackShape shape;
        public MeleeFootprint footprint;[Min(.1f)]public float width=.65f;
        [Min(0)] public int maximumTargets; // Zero preserves area attacks; one is a focused starter strike.
        [Min(1)] public int damage = 26;
        [Min(0.1f)] public float range = 2.8f;
        [Range(1, 360)] public float arc = 120f;
        [Min(0)] public float windup = 0.1f;
        [Min(0.05f)] public float recovery = 0.35f;
        [Min(0)] public float knockback = 2f;
        [Min(0.1f)] public float projectileSpeed = 15f;
        [Min(0.02f)] public float projectileRadius = 0.15f;
        [Min(0)] public float splashRadius;
        public ControlEffect control;
        public PrismaticEffect prismaticEffect;
        public bool returningProjectile;
        // Multiplies the size of projectileVisual in flight. 1 = original size.
        [Min(0)] public float projectileVisualScale = 1;
        public Mesh projectileVisual;
        public Material[] projectileMaterials;
        [Min(0)] public float controlDuration;
        [Range(0.05f, 1)] public float slowMultiplier = 0.5f;
        public Color color = Color.yellow;
        [Range(1, 5)] public int projectileCount = 1;
        [Range(0, 60)] public float projectileSpread;
        // Optional heart effects (trail, hearts in the air, burst on contact). Empty = the normal trail.
        public HeartFxStyle heartFx;
        // Turns per second of a flying weapon, in degrees. 0 = the standard fast spin (1040).
        [Min(0)] public float spinSpeed;
    }
}
