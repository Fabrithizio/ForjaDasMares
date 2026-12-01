using System;
using System.Collections.Generic;
namespace ForjaDasMares
{
    public static class LootGenerator
    {
        public static ItemInstance Create(ProgressionCatalog catalog, string definitionId, ItemRarity rarity, Random random, int nivel)
        {
            if (catalog.Find(definitionId) == null || catalog.Rarity(rarity) == null) throw new ArgumentException("Unknown loot definition.");
            var result = new ItemInstance { instanceId = Guid.NewGuid().ToString("N"), definitionId = definitionId, rarity = rarity, nivel = Math.Max(1, nivel) };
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
        // ---- Drops of the enemies (30/11/2026) ----
        // Common enemies drop an item sometimes, elites always 1, bosses 2. The higher the enemy is above you, the
        // better the rarity; Legendaries only from enemies 5 or more levels above you. Sorte helps a little.
        public const float ChanceDoComum = .15f;
        static readonly int[][] PesosPorDiferenca =
        {
            //          Comum Incomum Rara Épica Lendária
            new[] { 80, 18, 2, 0, 0 },   // 2 or more levels below you
            new[] { 65, 27, 7, 1, 0 },   // your level or 1 below
            new[] { 50, 32, 14, 4, 0 },  // 1 or 2 above
            new[] { 36, 36, 20, 8, 0 },  // 3 or 4 above
            new[] { 25, 33, 24, 13, 5 }, // 5 or more above
        };
        public static int Quantos(EnemyKind kind, bool elite, Random random) =>
            kind == EnemyKind.Boss ? 2 : elite ? 1 : random.NextDouble() < ChanceDoComum ? 1 : 0;
        public static ItemRarity RaridadeDoDrop(int nivelDoInimigo, int nivelDoHeroi, int sorte, bool chefe, Random random)
        {
            int diferenca = nivelDoInimigo - nivelDoHeroi;
            int linha = diferenca <= -2 ? 0 : diferenca <= 0 ? 1 : diferenca <= 2 ? 2 : diferenca <= 4 ? 3 : 4;
            if (chefe && linha < 3) linha++; // a boss is always a bit more generous (still no Legendary below +5)
            var pesos = PesosPorDiferenca[linha];
            float sorteExtra = 1 + Atributos.Copo(Atributos.TetoSorteDrop, sorte, nivelDoHeroi);
            float total = 0; var w = new float[pesos.Length];
            for (int i = 0; i < pesos.Length; i++) { w[i] = pesos[i] * (i == 0 ? 1 : sorteExtra); total += w[i]; }
            double valor = random.NextDouble() * total;
            for (int i = 0; i < w.Length; i++) { valor -= w[i]; if (valor < 0) return (ItemRarity)i; }
            return ItemRarity.Common;
        }
        // Pieces that can drop: worn gear and weapons. The item has the enemy's level, but never above yours, so you can
        // always wear what drops. Any piece can come in any rarity; the piece's suggested level only keeps the fanciest
        // ones (suggested 6+ levels above) for later areas. Not the starter weapons, the higher levels of a weapon, the
        // Únicas or the runes (those come from special places).
        public static ItemInstance DropDoInimigo(ProgressionCatalog catalog, int nivelDoInimigo, int nivelDoHeroi, int sorte, bool chefe, Random random)
        {
            var rarity = RaridadeDoDrop(nivelDoInimigo, nivelDoHeroi, sorte, chefe, random);
            int nivel = Math.Max(1, Math.Min(nivelDoInimigo, nivelDoHeroi));
            var candidates = new List<EquipmentDefinition>();
            foreach (var item in catalog.equipment)
                if (item != null && !item.starter && !item.unique && !item.rune && !IsHigherLevel(catalog, item) && item.minimumLevel <= nivel + 5) candidates.Add(item);
            if (candidates.Count == 0) return null;
            return Create(catalog, candidates[random.Next(candidates.Count)].itemId, rarity, random, nivel);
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
                result.Add(Create(catalog, definition.itemId, rarity, random, 1));
            }
            return result;
        }
    }
}
