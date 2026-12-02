using System;
using System.Collections.Generic;
namespace ForjaDasMares
{
    [Serializable] public sealed class ItemInstance
    {
        public string instanceId, definitionId;
        public ItemRarity rarity;
        public List<StatModifier> modifiers = new List<StatModifier>();
        // Forge level (+0 to +12). See ForgeRules.
        public int forgeLevel;
        // The 4 attributes rolled when the item dropped (Atributos.Sortear; 30/11/2026). "atributos" = already rolled
        // (old saves get theirs when they load). Unique weapons ignore these: theirs are fixed (Atributos.Unica).
        public int ataque, defesa, agilidade, sorte;
        public bool atributos;
        // Item level (30/11/2026): the level of the enemy it came from or of the hero who got it. Its numbers grow
        // 20% per level (Atributos.Escala) and the hero needs this level to wear it. 0 = save from before the ruler.
        public int nivel;
        // Negociável until first equipped; then Vinculada for good (can't be sold to other players). Forging doesn't bind.
        public bool vinculada;
        // Luck stored by failed +11 → +12 tries with Nv5 stones (+1% each, up to 10). Stays on the item, even if sold.
        public int sorteDaForja;
        // Refine (02/12/2026): each of the 4 attributes can get +1..+10 (5% of its ceiling each, Atributos.RefinoBonus),
        // paid with refine crystals into a bar (refinoBarra = crystals already put toward the next +).
        public int[] refino = new int[4], refinoBarra = new int[4];
        // Common weapons: their damage is rolled too, 70%..100% of the rarity's value (0 = old save, rolled on load).
        public float danoSorteado;
    }
    [Serializable] public sealed class HeroLoadout
    { public string heroId; public string[] items = new string[EquipmentSlots.Count]; }
    [Serializable] public sealed class LocalOptions
    { public float volume = .8f; public bool companionEnabled = true, largeText; }
    [Serializable] public sealed class ExpeditionData
    {
        public string runId, heroId, location;
        public int experience, coins, bankedExperience, bankedCoins;
        public List<ItemInstance> items = new List<ItemInstance>();
        public List<string> events = new List<string>();
    }
    [Serializable] public sealed class ExpeditionResult
    {
        public string runId, outcome, location;
        public int experience, coins;
        public List<ItemInstance> items = new List<ItemInstance>();
    }
    // Stackable resources of the world (herbs, leather, meat, potions...), by id. See Recursos.cs.
    [Serializable] public sealed class ResourceStack { public string id; public int amount; }
    [Serializable] public sealed class PlayerProfile
    {
        public int version = 2, experience, coins;
        public uint campaignCleared;
        // Old single stone counter. Moved to forgeStones (level 1) when the profile loads.
        public int strengtheningStones;
        // Forge stones by level: index 0 = Nv1 ... index 4 = Nv5.
        public int[] forgeStones = new int[5];
        public int luckCharms, protectionSeals;
        // Refine crystals: from dismantling any item (Atributos.CristaisDoItem); spent to refine attributes.
        public int cristais;
        public List<string> starterGranted=new List<string>();
        public List<ItemInstance> inventory = new List<ItemInstance>();
        // Rune items set in the rune sockets (Runas tab; ids of bag items, up to ProfileService.EncaixesDeRuna).
        public List<string> runas = new List<string>();
        public List<ItemInstance> deliveries = new List<ItemInstance>();
        public List<HeroLoadout> loadouts = new List<HeroLoadout>();
        public List<HeroTalentAllocation> talents = new List<HeroTalentAllocation>();
        public List<string> completedRuns = new List<string>();
        public List<ResourceStack> recursos = new List<ResourceStack>();
        public ExpeditionData expedition;
        public ExpeditionResult lastResult;
        public LocalOptions options = new LocalOptions();
        public ItemInstance Item(string id) {if(string.IsNullOrEmpty(id))return null; foreach (var item in inventory) if (item.instanceId == id) return item; if(expedition!=null)foreach(var item in expedition.items)if(item.instanceId==id)return item;return null; }
        public HeroLoadout Loadout(string heroId) { foreach (var set in loadouts) if (set.heroId == heroId) return set; return null; }
    }
    internal static class ProfileSerialization
    {
        // JsonUtility materializes null custom objects as empty objects. Preserve presence explicitly.
        public static PlayerProfile Clone(PlayerProfile source)
        {
            var copy = UnityEngine.JsonUtility.FromJson<PlayerProfile>(UnityEngine.JsonUtility.ToJson(source));
            if (source.expedition == null) copy.expedition = null;
            if (source.lastResult == null) copy.lastResult = null;
            return copy;
        }
        public static void NormalizeLegacyNulls(PlayerProfile profile)
        {
            var run = profile.expedition;
            if (run != null && string.IsNullOrEmpty(run.runId) && run.coins == 0 && run.experience == 0 && (run.items == null || run.items.Count == 0) && (run.events == null || run.events.Count == 0)) profile.expedition = null;
            var result = profile.lastResult;
            if (result != null && string.IsNullOrEmpty(result.runId) && result.coins == 0 && result.experience == 0 && (result.items == null || result.items.Count == 0)) profile.lastResult = null;
        }
    }
}
