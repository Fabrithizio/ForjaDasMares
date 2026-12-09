using System;
using System.Collections.Generic;
namespace ForjaDasMares
{
    public static class LootGenerator
    {
        public static ItemInstance Create(ProgressionCatalog catalog, string definitionId, ItemRarity rarity, Random random, int nivel)
        {
            if (catalog.Find(definitionId) == null || catalog.Rarity(rarity) == null) throw new ArgumentException("Unknown loot definition.");
            // Common items come in bands (1, 5, 10...); Únicas follow the hero's level, so they keep the level given.
            var definition = catalog.Find(definitionId);
            nivel = definition.unique ? Math.Max(1, nivel) : Atributos.Faixa(Math.Max(1, nivel));
            var result = new ItemInstance { instanceId = Guid.NewGuid().ToString("N"), definitionId = definitionId, rarity = rarity, nivel = nivel };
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
        // ---- Drops of the map's enemies (decided with Fabricio on 01–02/12/2026) ----
        // Everything is measured by the enemy's level against yours (enemy − you), for each player:
        //  - more than 5 levels below you: nothing;
        //  - 1 to 5 below: only gold (no items, no stones);
        //  - your level or above: items and stones, more and rarer the higher the enemy is.
        // Any rarity can come from any enemy (never Únicas: those come from the instances). Elites always drop 1 item and
        // bosses 2, rolling the rarity as if they were 2 levels higher. Sorte helps a little (+20% at most).
        public static bool SoltaItens(int nivelDoInimigo, int nivelDoHeroi) => nivelDoInimigo >= nivelDoHeroi;
        public static bool SoltaOuro(int nivelDoInimigo, int nivelDoHeroi) => nivelDoHeroi - nivelDoInimigo <= 5;
        // Chance of an item from a common enemy: 12% at your level · 15 · 18 · 22 · 26 · 30% from 5 above.
        static readonly float[] ChancePorDiferenca = { .12f, .15f, .18f, .22f, .26f, .30f };
        static float ChanceDeItem(int diferenca) => ChancePorDiferenca[Math.Max(0, Math.Min(5, diferenca))];
        //                                   Comum Incomum Rara Épica Lendária   (% of the items that drop)
        // 08/12/2026 (Fabricio: "o jogador tem que ficar full comum e sofrer um pouco para conseguir itens melhores"):
        // Common is the rule now; Incomum about 1 in 8 items at your level, Rara 1 in 40.
        static readonly float[] NoNivel  = { 85f, 12f, 2.5f, .45f, .05f };
        static readonly float[] DoisAcima = { 72f, 20f, 6f, 1.7f, .3f };
        static readonly float[] CincoAcima = { 55f, 27f, 12f, 4.5f, 1.5f };
        static float[] Pesos(int diferenca)
        {
            var w = new float[5];
            int d = Math.Max(0, Math.Min(5, diferenca));
            for (int i = 0; i < 5; i++)
                w[i] = d <= 2 ? NoNivel[i] + (DoisAcima[i] - NoNivel[i]) * d / 2f : DoisAcima[i] + (CincoAcima[i] - DoisAcima[i]) * (d - 2) / 3f;
            return w;
        }
        public static int Quantos(EnemyKind kind, bool elite, int nivelDoInimigo, int nivelDoHeroi, Random random)
        {
            if (!SoltaItens(nivelDoInimigo, nivelDoHeroi)) return 0;
            return kind == EnemyKind.Boss ? 2 : elite ? 1 : random.NextDouble() < ChanceDeItem(nivelDoInimigo - nivelDoHeroi) ? 1 : 0;
        }
        public static ItemRarity RaridadeDoDrop(int nivelDoInimigo, int nivelDoHeroi, int sorte, bool forte, Random random)
        {
            var w = Pesos(nivelDoInimigo - nivelDoHeroi + (forte ? 2 : 0));
            float sorteExtra = 1 + Atributos.Copo(Atributos.TetoSorteDrop, sorte, nivelDoHeroi);
            float total = 0;
            for (int i = 0; i < w.Length; i++) { if (i > 0) w[i] *= sorteExtra; total += w[i]; }
            double valor = random.NextDouble() * total;
            for (int i = 0; i < w.Length; i++) { valor -= w[i]; if (valor < 0) return (ItemRarity)i; }
            return ItemRarity.Common;
        }

        // ---- Forge stones from the map's enemies (02/12/2026) ----
        // About 1 stone every 8 enemies of your level or above (an elite 1 in 2, a boss always). The stone's level comes
        // from the enemy's level (Nv1 up to level 6, Nv2 up to 12, Nv3 up to 18, Nv4 up to 24, Nv5 from 25), and the high
        // ones are rare even there: most come as lower stones, to be joined 4 → 1 in the Forge. Enemies 3+ levels above
        // you give higher stones more often. Aim (Fabricio): all gear +12 in about 3 to 4 months of serious play, with
        // the instances' cards adding their own stones. Tune here.
        public const float ChanceDePedra = .125f, ChanceDePedraElite = .5f;
        static readonly float[][] PesosDaPedra =
        {
            new[] { 100f },
            new[] { 70f, 30f },
            new[] { 55f, 30f, 15f },
            new[] { 45f, 30f, 17f, 8f },
            new[] { 40f, 30f, 20f, 9f, 1f },
        };
        // Returns the stone level (1..5) or 0 when no stone drops.
        public static int PedraDoInimigo(EnemyKind kind, bool elite, int nivelDoInimigo, int nivelDoHeroi, Random random)
        {
            if (!SoltaItens(nivelDoInimigo, nivelDoHeroi)) return 0;
            float chance = kind == EnemyKind.Boss ? 1f : elite ? ChanceDePedraElite : ChanceDePedra;
            if (random.NextDouble() >= chance) return 0;
            int faixa = Math.Max(1, Math.Min(ForgeRules.StoneLevels, 1 + (nivelDoInimigo - 1) / 6));
            var pesos = (float[])PesosDaPedra[faixa - 1].Clone();
            bool forte = kind == EnemyKind.Boss || nivelDoInimigo - nivelDoHeroi >= 3;
            float total = 0;
            for (int i = 0; i < pesos.Length; i++) { if (forte && i > 0) pesos[i] *= 1.5f; total += pesos[i]; }
            double valor = random.NextDouble() * total;
            for (int i = 0; i < pesos.Length; i++) { valor -= pesos[i]; if (valor < 0) return i + 1; }
            return 1;
        }
        // Pieces that can drop: worn gear and weapons. The item has the band of your level (never above you), so you can
        // always wear what drops. Any piece can come in any rarity; the piece's suggested level only keeps the fanciest
        // ones (suggested 6+ levels above) for later areas. Not the starter weapons, the higher levels of a weapon, the
        // Únicas or the runes (those come from special places).
        public static ItemInstance DropDoInimigo(ProgressionCatalog catalog, int nivelDoInimigo, int nivelDoHeroi, int sorte, bool forte, Random random)
        {
            var rarity = RaridadeDoDrop(nivelDoInimigo, nivelDoHeroi, sorte, forte, random);
            int nivel = Atributos.Faixa(Math.Max(1, nivelDoHeroi));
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
