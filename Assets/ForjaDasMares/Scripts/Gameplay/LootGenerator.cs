using System;
using System.Collections.Generic;
namespace ForjaDasMares
{
    public static class LootGenerator
    {
        public static ItemInstance Create(ProgressionCatalog catalog, string definitionId, ItemRarity rarity, Random random)
        {
            if (catalog.Find(definitionId) == null || catalog.Rarity(rarity) == null) throw new ArgumentException("Unknown loot definition.");
            var result = new ItemInstance { instanceId = Guid.NewGuid().ToString("N"), definitionId = definitionId, rarity = rarity };
            // The 4 attributes (70% to 100% of the piece's ceilings for this rarity). The old random affixes are gone.
            Atributos.Sortear(result, catalog.Find(definitionId), random);
            return result;
        }
        public static ItemRarity RollRarity(ProgressionCatalog catalog, Random random, ItemRarity minimum = ItemRarity.Common)
        {
            int weight = 0; foreach (var rule in catalog.rarities) if (rule.rarity >= minimum) weight += rule.weight;
            if (weight == 0) throw new InvalidOperationException("Reward has no rarity weights.");
            int value = random.Next(weight); foreach (var rule in catalog.rarities) if (rule.rarity >= minimum) { value -= rule.weight; if (value < 0) return rule.rarity; }
            throw new InvalidOperationException("Invalid weighted roll.");
        }
        // True for level 2 or 3 of a weapon (the item another one evolves into in the Forge): the same weapon, higher level.
        public static bool IsHigherLevel(ProgressionCatalog catalog, EquipmentDefinition item)
        {
            if (item == null || catalog.equipment == null) return false;
            foreach (var other in catalog.equipment) if (other != null && other.evolvesInto == item) return true;
            return false;
        }
        public static List<ItemInstance> RewardItems(ProgressionCatalog catalog, RewardRule table, Random random,string heroId=null)
        {
            int count = table.guaranteedItems + (random.NextDouble() < table.itemChance ? 1 : 0); var result = new List<ItemInstance>(count);
            var eligible=new List<EquipmentDefinition>();var rule=heroId!=null?catalog.Hero(heroId):null;
            // A weapon's higher levels (evolvesInto of another item) come only by forging it, never as loot.
            foreach(var item in catalog.equipment)if(!item.starter&&!IsHigherLevel(catalog,item)&&(table.maximumRequiredLevel==0||item.minimumLevel<=table.maximumRequiredLevel)&&(!table.weaponsOnly||item.slot==EquipmentSlot.MainHand)&&(rule==null||(item.compatibleHeroes&rule.affinity)!=0))eligible.Add(item);
            if(eligible.Count==0)return result;
            for (int i = 0; i < count; i++)
            {
                var rarity = table.fixedRarity ? table.minimumRarity : RollRarity(catalog, random, table.minimumRarity);
                var candidates = eligible.FindAll(item => item.minimumDropRarity <= rarity);
                if (candidates.Count == 0) continue;
                var definition = candidates[random.Next(candidates.Count)];
                if (!string.IsNullOrEmpty(table.preferredItem) && random.NextDouble() < table.preferredChance)
                    definition = candidates.Find(item => item.itemId == table.preferredItem) ?? definition;
                result.Add(Create(catalog, definition.itemId, rarity, random));
            }
            return result;
        }
    }
}
