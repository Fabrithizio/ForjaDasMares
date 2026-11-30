using UnityEngine;

namespace ForjaDasMares
{
    // The attribute system decided with Fabricio on 30/11/2026 (project doc "sistema-de-atributos").
    // Every number of the hero, the items and the damage comes from here, in one place, so it can be balanced.
    //  - 4 attributes: Ataque, Defesa, Agilidade, Sorte. The hero has a base by level; every item adds its own.
    //  - Each bonus is a "glass": bonus = Ceiling × attribute ÷ (attribute + Cost). Grows fast, then slower, never passes
    //    the ceiling. Percentages only multiply the base and add up between themselves.
    //  - Weapon damage is fixed by rarity (no pay to win); the Forge adds 4% of it per level.
    public static class Atributos
    {
        public enum Tipo { Ataque, Defesa, Agilidade, Sorte }
        public const int Quantos = 4;

        // ---- Hero base: value = base + per level (round at 10, 20 and 30) ----
        public const int VidaBase = 500, VidaPorNivel = 50;
        public const int AtributoBase = 100;
        static readonly int[] PorNivel = { 10, 10, 5, 5 }; // Ataque, Defesa, Agilidade, Sorte
        public const int ArmaduraBase = 50, ArmaduraPorNivel = 5;
        public const int DanoSemArma = 20;
        public const float CriticoBase = .05f, DanoCriticoBase = 1.5f;
        public static int Heroi(Tipo tipo, int nivel) => AtributoBase + PorNivel[(int)tipo] * Mathf.Max(1, nivel);
        public static int VidaDoHeroi(int nivel) => VidaBase + VidaPorNivel * Mathf.Max(1, nivel);
        public static int ArmaduraDoHeroi(int nivel) => ArmaduraBase + ArmaduraPorNivel * Mathf.Max(1, nivel);

        // ---- The glass (ceiling and cost of each bonus; cost = points that give half of the ceiling) ----
        public const float Custo = 1000f;
        public const float TetoDano = 2f, TetoArmadura = 2f, TetoVelocidade = .3f, TetoCritico = .25f;
        public const float TetoReducao = .75f, MetadeReducao = 500f;
        public const float TetoVelocidadeDeAtaque = .3f;
        public static float Copo(float teto, float atributo, float custo = Custo) => atributo <= 0 ? 0 : teto * atributo / (atributo + custo);
        public static float Reducao(float armaduraFinal) => Mathf.Min(TetoReducao, armaduraFinal <= 0 ? 0 : armaduraFinal / (armaduraFinal + MetadeReducao));

        // ---- Rarity: one ruler for everything (weapon damage 100 · 130 · 170 · 210 · 250) ----
        static readonly float[] Regua = { 1f, 1.3f, 1.7f, 2.1f, 2.5f };
        public static float Raridade(ItemRarity r) => Regua[Mathf.Clamp((int)r, 0, Regua.Length - 1)];
        public const int DanoComum = 100, DanoUnica = 300;
        public const float ForjaPorNivel = .04f;
        public static float Forja(int nivel) => 1 + ForjaPorNivel * Mathf.Clamp(nivel, 0, ForgeRules.MaxLevel);

        // ---- What each piece gives (Common values; × the rarity ruler) ----
        public enum Bonus { Nenhum, Dano, Armadura, Vida, VelocidadeDeAtaque, VelocidadeDeMovimento, Critico }
        // Slots of today (EquipmentSlot): Cloak = mantle (manto), Legs = trousers (calças), Artifact = necklace (colar),
        // Accessory and Ring2 = rings. Mantle values are provisional (30/11).
        public static Bonus BonusDe(EquipmentSlot slot)
        {
            switch (slot)
            {
                case EquipmentSlot.MainHand: return Bonus.Dano;
                case EquipmentSlot.Head: return Bonus.Armadura;
                case EquipmentSlot.Armor: return Bonus.Armadura;
                case EquipmentSlot.Cloak: return Bonus.Armadura;
                case EquipmentSlot.Legs: return Bonus.Vida;
                case EquipmentSlot.Hands: return Bonus.VelocidadeDeAtaque;
                case EquipmentSlot.Feet: return Bonus.VelocidadeDeMovimento;
                case EquipmentSlot.Accessory: return Bonus.Dano;
                case EquipmentSlot.Artifact: return Bonus.Critico;
                default: return Bonus.Nenhum;
            }
        }
        static float BonusComum(EquipmentSlot slot)
        {
            switch (slot)
            {
                case EquipmentSlot.MainHand: return DanoComum;
                case EquipmentSlot.Head: return 20;
                case EquipmentSlot.Armor: return 40;
                case EquipmentSlot.Cloak: return 30;
                case EquipmentSlot.Legs: return 50;
                case EquipmentSlot.Hands: return .02f;
                case EquipmentSlot.Feet: return .02f;
                case EquipmentSlot.Accessory: return 10;
                case EquipmentSlot.Artifact: return .01f;
                default: return 0;
            }
        }
        // Pieces that use the Forge: weapon, head, armour, gloves, boots.
        public static bool UsaForja(EquipmentSlot slot) => slot == EquipmentSlot.MainHand || slot == EquipmentSlot.Head || slot == EquipmentSlot.Armor || slot == EquipmentSlot.Hands || slot == EquipmentSlot.Feet;
        public static float ValorDoBonus(EquipmentDefinition item, ItemInstance instance)
        {
            if (item == null || instance == null) return 0;
            if (item.unique && item.slot == EquipmentSlot.MainHand) return DanoUnica * Forja(instance.forgeLevel);
            float valor = BonusComum(item.slot) * Raridade(instance.rarity);
            return UsaForja(item.slot) ? valor * Forja(instance.forgeLevel) : valor;
        }

        // ---- Ceilings of the 4 attributes by piece (Common; × the rarity ruler). The piece's focus is higher. ----
        static readonly int[,] TetosComum =
        {
            // Ataque, Defesa, Agilidade, Sorte
            { 80, 60, 70, 70 }, // MainHand  (arma)
            {  0,  0,  0,  0 }, // OffHand   (bloqueada)
            { 10, 30, 15, 20 }, // Armor     (armadura)
            { 30, 15, 20, 10 }, // Accessory (anel)
            { 15, 15, 15, 30 }, // Artifact  (colar)
            { 15, 30, 20, 10 }, // Head      (cabeça)
            { 15, 25, 15, 25 }, // Cloak     (manto)
            { 25, 10, 25, 15 }, // Hands     (luvas)
            { 10, 15, 30, 20 }, // Feet      (botas)
            { 30, 15, 20, 10 }, // Ring2     (segundo anel)
            { 15, 20, 30, 10 }, // Legs      (calças)
        };
        public static int Teto(EquipmentSlot slot, ItemRarity rarity, Tipo tipo)
        {
            int s = Mathf.Clamp((int)slot, 0, TetosComum.GetLength(0) - 1);
            return Mathf.RoundToInt(TetosComum[s, (int)tipo] * Raridade(rarity));
        }
        // Each attribute of a dropped item falls between 70% and 100% of its ceiling (never zero).
        public const float SorteioMinimo = .7f;
        public static void Sortear(ItemInstance instance, EquipmentDefinition item, System.Random random)
        {
            if (instance == null || item == null) return;
            for (int i = 0; i < Quantos; i++)
            {
                int teto = Teto(item.slot, instance.rarity, (Tipo)i);
                int minimo = Mathf.CeilToInt(teto * SorteioMinimo);
                Definir(instance, (Tipo)i, teto <= 0 ? 0 : random.Next(minimo, teto + 1));
            }
            instance.atributos = true;
        }

        // ---- Unique weapons: fixed attributes; half at +0, growing evenly to the full value at +12 ----
        public static int Unica(EquipmentDefinition item, ItemInstance instance, Tipo tipo)
        {
            if (item == null || item.uniqueAttributes == null || item.uniqueAttributes.Length < Quantos) return 0;
            int maximo = item.uniqueAttributes[(int)tipo];
            float k = Mathf.Clamp(instance != null ? instance.forgeLevel : 0, 0, ForgeRules.MaxLevel) / (float)ForgeRules.MaxLevel;
            return Mathf.RoundToInt(Mathf.Lerp(maximo * .5f, maximo, k));
        }

        // Value of one attribute of an item as the hero gets it.
        public static int DoItem(EquipmentDefinition item, ItemInstance instance, Tipo tipo)
        {
            if (item == null || instance == null) return 0;
            if (item.unique) return Unica(item, instance, tipo);
            return Valor(instance, tipo);
        }
        public static int Valor(ItemInstance instance, Tipo tipo)
        {
            switch (tipo)
            {
                case Tipo.Ataque: return instance.ataque;
                case Tipo.Defesa: return instance.defesa;
                case Tipo.Agilidade: return instance.agilidade;
                default: return instance.sorte;
            }
        }
        public static void Definir(ItemInstance instance, Tipo tipo, int valor)
        {
            switch (tipo)
            {
                case Tipo.Ataque: instance.ataque = valor; break;
                case Tipo.Defesa: instance.defesa = valor; break;
                case Tipo.Agilidade: instance.agilidade = valor; break;
                default: instance.sorte = valor; break;
            }
        }
        // ---- Fusion (way C, 30/11/2026): fuse an equal item of the same rarity into yours; yours gains 20% of each of
        // its attributes, never above the ceiling. Costs only gold, never fails. Not for uniques or runes. ----
        public const float Fusao = .2f;
        static readonly int[] OuroDaFusao = { 100, 200, 400, 800, 1600 }; // by rarity (provisional)
        public static int CustoDaFusao(ItemRarity r) => OuroDaFusao[Mathf.Clamp((int)r, 0, OuroDaFusao.Length - 1)];
        public static bool Fundivel(EquipmentDefinition item) => item != null && !item.unique && !item.rune;
        public static int Fundido(EquipmentDefinition item, ItemInstance mine, ItemInstance other, Tipo tipo) =>
            Mathf.Min(Teto(item.slot, mine.rarity, tipo), Valor(mine, tipo) + Mathf.RoundToInt(Valor(other, tipo) * Fusao));

        // Quality of an item: how close its attributes are to the ceilings (0..1).
        public static float Qualidade(EquipmentDefinition item, ItemInstance instance)
        {
            if (item == null || instance == null) return 0;
            float soma = 0, teto = 0;
            for (int i = 0; i < Quantos; i++)
            {
                int max = item.unique && item.uniqueAttributes != null && item.uniqueAttributes.Length >= Quantos ? item.uniqueAttributes[i] : Teto(item.slot, instance.rarity, (Tipo)i);
                soma += DoItem(item, instance, (Tipo)i); teto += max;
            }
            return teto > 0 ? soma / teto : 0;
        }

        // ---- Enemies: until they get levels and their own numbers on this scale, their old values are converted here
        // (old hero hits were ~10× smaller and old hero life ~5× smaller). Provisional, to be replaced. ----
        public const float VidaDosInimigos = 10f, DanoDosInimigos = 5f;
        // Heals written for the old scale (around 200 of life): converted to the hero's life of today.
        public const float VidaAntiga = 200f;
        public static int Cura(Health alvo, float pontosAntigos) => alvo == null ? 0 : Mathf.Max(1, Mathf.RoundToInt(pontosAntigos / VidaAntiga * alvo.Maximum));
    }
}
