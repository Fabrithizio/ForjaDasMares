using System;
using UnityEngine;
using UnityEngine.Serialization;
namespace ForjaDasMares
{
    // The order is saved in the profile (HeroLoadout.items): new slots go at the end only.
    // Today's pieces (30/11/2026): Accessory = ring, Ring2 = the second ring (takes the same rings), Artifact = necklace,
    // Cloak = mantle/cape (it took the place of the second hand), Legs = trousers. OffHand is not used for now.
    public enum EquipmentSlot { MainHand, OffHand, Armor, Accessory, Artifact, Head, Cloak, Hands, Feet, Ring2, Legs }
    public static class EquipmentSlots
    {
        public const int Count = 11;
        // An item goes in its own slot; a ring also goes in the second ring slot.
        public static bool Fits(EquipmentSlot itemSlot, EquipmentSlot slot) => itemSlot == slot || itemSlot == EquipmentSlot.Accessory && slot == EquipmentSlot.Ring2;
    }
    public enum WeaponCategory { Sword, Axe, Hammer, Bow, Daggers, Staff, Grimoire, Shield, MagicWeapon, None }
    public enum ItemRarity { Common, Uncommon, Rare, Epic, Legendary }
    public enum ItemStat { Health, Damage, Defense, MoveSpeed, CriticalChance, AttackSpeed, CooldownReduction, ElementalDamage, Recovery, CriticalDamage }
    [Flags] public enum HeroAffinity { Warrior = 1, Ranger = 2, Arcanist = 4, RuneKnight = 8, All = 15 }
    [Serializable] public struct StatModifier
    {
        public ItemStat stat; public float value;
        public StatModifier(ItemStat type, float amount) { stat = type; value = amount; }
        public static float Limit(ItemStat stat) => stat == ItemStat.CriticalDamage ? .5f : stat == ItemStat.Health ? 80 : stat == ItemStat.Defense ? 40 : stat == ItemStat.Recovery ? 2 : .3f;
    }
    [CreateAssetMenu(menuName = "Forja/Progression/Equipment")]
    public sealed class EquipmentDefinition : ScriptableObject
    {
        public string itemId, displayName;
        public Sprite icon;
        public bool customGrip;public Vector3 socketPosition;public Vector3 socketEuler;
        public Mesh visualMesh;public Material[] visualMaterials;public Vector3 authoredScale=Vector3.one;
        // Largest size (metres) of the weapon held in the hand. 0 = use the category default.
        [Min(0)] public float heldLength;
        // Grip of a weapon held in the new bodies (ExpedicionarioCorpo): length as a fraction of the character's
        // height and where the hand holds it (0 = handle end, 1 = other end). Zero = the default of its category.
        [Min(0)] public float gripLength; [Range(0, 1)] public float gripHold;
        // Which end of the weapon's long axis is the handle, measured on its model in the editor (FormaDasArmas), because
        // the game cannot read the model's shape on the phone: 0 = not measured, 1 = low end, 2 = high end.
        // gripGuard = where a sword's guard starts, from the handle end (0..1).
        [HideInInspector] public int gripHandleEnd; [HideInInspector] public float gripGuard;
        // The part of the icon inside the frame painted in the picture (0..1; empty = the whole picture), measured in the
        // editor (RecorteDosIcones): the bag shows only that, with its own frame.
        [HideInInspector] public Rect iconCrop;
        // Unique parts of a special weapon (optional; decided with Fabricio 26/11: combo, passive and Super, no charged blow):
        // the blow its passive releases and its own Super. What the passive does is code, one per weapon (MecanicasDeArma).
        [FormerlySerializedAs("heavyAttack")] public AttackDefinition passiveAttack;
        public AttackDefinition superAttack;
        [TextArea] public string description;
        public EquipmentSlot slot;
        public WeaponCategory category = WeaponCategory.None;
        public HeroAffinity compatibleHeroes = HeroAffinity.All;
        [Min(1)] public int minimumLevel = 1;
        public ItemRarity minimumDropRarity;
        public bool starter;public WeaponPerk perk;public BuildSynergy synergy;
        public bool twoHanded, allowsOffHand, twinStrike;
        public AttackDefinition[] attacks;
        public AbilityDefinition ability; // Optional class-compatible replacement for the skill, not the ultimate.
        public StatModifier[] bonuses = Array.Empty<StatModifier>();
        [Range(0, .5f)] public float frontalBlock;
        public Color color = Color.white;
        public Vector3 visualScale = new Vector3(.15f, 1, .2f);
        // Unique weapon (above Legendary: Perdição de Netuno, Bumerangue do Coração): damage 300, own passive and Super,
        // and fixed attributes (Ataque, Defesa, Agilidade, Sorte at +12; half of them at +0). All uniques have the same
        // total; each one is weak in one attribute. Set by AtributosInstaller.
        public bool unique;
        // Relics and charms that will be runes (Runas tab, effects to be decided): kept in the bag, not worn.
        public bool rune;
        public int[] uniqueAttributes = Array.Empty<int>();
        // Evolution in the Forge: reaching this forge level turns the weapon into "evolvesInto" (keeps the level). Permanent.
        public EquipmentDefinition evolvesInto;
        [Min(0)] public int evolveAtForge;
        // Optional aura while the weapon is held (hearts and sparkles around it).
        public HeartFxStyle heldFx;
    }
}
