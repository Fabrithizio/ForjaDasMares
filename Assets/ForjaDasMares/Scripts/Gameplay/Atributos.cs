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

        // ---- The level ruler (Fabricio, 30/11/2026): numbers start small (a blow of 2, a common enemy with 6 of life)
        // and every level is worth 20% more than the one before, the same all the way. Everything that is a "size"
        // (damage, life, armour, attributes, the costs of the glass) is its level-1 value × Escala(level).
        // Percentages (speed, critical chance) do not scale. To make the game grow faster or slower, change Crescimento.
        public const float Crescimento = 1.2f;
        public const int NivelMaximo = 30;
        public static float Escala(int nivel) => Mathf.Pow(Crescimento, Mathf.Clamp(nivel, 1, NivelMaximo + 5) - 1);

        // ---- Hero base at level 1 (× Escala) ----
        public const float VidaBase = 27f, ArmaduraBase = 2.75f, DanoSemArma = .4f;
        static readonly float[] AtributoBase = { 18f, 18f, 17f, 17f }; // Ataque, Defesa, Agilidade, Sorte
        public const float CriticoBase = .05f, DanoCriticoBase = 2f; // critical ×2 (Fabricio, 30/11: more impact)
        public static int Heroi(Tipo tipo, int nivel) => Mathf.RoundToInt(AtributoBase[(int)tipo] * Escala(nivel));
        public static int VidaDoHeroi(int nivel) => Mathf.RoundToInt(VidaBase * Escala(nivel));
        public static float ArmaduraDoHeroi(int nivel) => ArmaduraBase * Escala(nivel);

        // ---- The glass (ceiling and cost of each bonus; cost = points that give half of the ceiling, × Escala of the
        // hero's level, so 5 of Ataque at level 1 is worth about what 470 is at level 30) ----
        public const float CustoBase = 167f, MetadeReducaoBase = 25f;
        public const float TetoDano = 2f, TetoArmadura = 2f, TetoVelocidade = .3f, TetoCritico = .25f;
        public const float TetoReducao = .75f;
        public const float TetoVelocidadeDeAtaque = .3f;
        // Sorte also makes the drops a little better: at most +20% weight for the rarities above Common.
        public const float TetoSorteDrop = .2f;
        public static float Copo(float teto, float atributo, int nivel) { float custo = CustoBase * Escala(nivel); return atributo <= 0 ? 0 : teto * atributo / (atributo + custo); }
        public static float Reducao(float armaduraFinal, int nivel) { float metade = MetadeReducaoBase * Escala(nivel); return Mathf.Min(TetoReducao, armaduraFinal <= 0 ? 0 : armaduraFinal / (armaduraFinal + metade)); }

        // ---- Rarity: one ruler for everything (×1 · 1,3 · 1,7 · 2,1 · 2,5) ----
        static readonly float[] Regua = { 1f, 1.3f, 1.7f, 2.1f, 2.5f };
        public static float Raridade(ItemRarity r) => Regua[Mathf.Clamp((int)r, 0, Regua.Length - 1)];
        // Weapon damage per blow at item level 1 (Common 2, Unique 6) × Escala(item level) × rarity × Forge.
        public const float DanoComum = 2f, DanoUnica = 6f;
        public const float ForjaPorNivel = .04f;
        public static float Forja(int nivel) => 1 + ForjaPorNivel * Mathf.Clamp(nivel, 0, ForgeRules.MaxLevel);
        // Level of an item (the level of the enemy it came from, or of the hero who got it). Old saves: 1.
        public static int NivelDoItem(ItemInstance instance) => instance != null ? Mathf.Max(1, instance.nivel) : 1;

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
        // Common values at item level 1. Sizes (damage, armour, life) × Escala(item level); % bonuses do not scale.
        static float BonusComum(EquipmentSlot slot)
        {
            switch (slot)
            {
                case EquipmentSlot.MainHand: return DanoComum;
                case EquipmentSlot.Head: return 1f;
                case EquipmentSlot.Armor: return 2f;
                case EquipmentSlot.Cloak: return 1.5f;
                case EquipmentSlot.Legs: return 2.5f;
                case EquipmentSlot.Hands: return .02f;
                case EquipmentSlot.Feet: return .02f;
                case EquipmentSlot.Accessory: return .2f;
                case EquipmentSlot.Artifact: return .01f;
                default: return 0;
            }
        }
        static bool Porcentagem(EquipmentSlot slot) => slot == EquipmentSlot.Hands || slot == EquipmentSlot.Feet || slot == EquipmentSlot.Artifact;
        // Pieces that use the Forge: weapon, head, armour, gloves, boots.
        public static bool UsaForja(EquipmentSlot slot) => slot == EquipmentSlot.MainHand || slot == EquipmentSlot.Head || slot == EquipmentSlot.Armor || slot == EquipmentSlot.Hands || slot == EquipmentSlot.Feet;
        public static float ValorDoBonus(EquipmentDefinition item, ItemInstance instance)
        {
            if (item == null || instance == null) return 0;
            float escala = Porcentagem(item.slot) ? 1 : Escala(NivelDoItem(instance));
            if (item.unique && item.slot == EquipmentSlot.MainHand) return DanoUnica * escala * Forja(instance.forgeLevel);
            float valor = BonusComum(item.slot) * Raridade(instance.rarity) * escala;
            return UsaForja(item.slot) ? valor * Forja(instance.forgeLevel) : valor;
        }

        // ---- Ceilings of the 4 attributes by piece (Common, item level 1; × rarity × Escala(item level)). The piece's
        // focus is higher (Fabricio's example: a level-1 armour gives up to 5, a level-2 one up to 6). ----
        static readonly float[,] TetosComum =
        {
            // Ataque, Defesa, Agilidade, Sorte
            { 13.3f, 10f, 11.7f, 11.7f }, // MainHand  (arma)
            {  0,  0,  0,  0 },           // OffHand   (bloqueada)
            { 1.7f, 5f, 2.5f, 3.3f },     // Armor     (armadura)
            { 5f, 2.5f, 3.3f, 1.7f },     // Accessory (anel)
            { 2.5f, 2.5f, 2.5f, 5f },     // Artifact  (colar)
            { 2.5f, 5f, 3.3f, 1.7f },     // Head      (cabeça)
            { 2.5f, 4.2f, 2.5f, 4.2f },   // Cloak     (manto)
            { 4.2f, 1.7f, 4.2f, 2.5f },   // Hands     (luvas)
            { 1.7f, 2.5f, 5f, 3.3f },     // Feet      (botas)
            { 5f, 2.5f, 3.3f, 1.7f },     // Ring2     (segundo anel)
            { 2.5f, 3.3f, 5f, 1.7f },     // Legs      (calças)
        };
        public static int Teto(EquipmentSlot slot, ItemRarity rarity, Tipo tipo, int nivelDoItem)
        {
            int s = Mathf.Clamp((int)slot, 0, TetosComum.GetLength(0) - 1);
            return Mathf.Max(TetosComum[s, (int)tipo] > 0 ? 1 : 0, Mathf.RoundToInt(TetosComum[s, (int)tipo] * Raridade(rarity) * Escala(nivelDoItem)));
        }
        public static int Teto(EquipmentDefinition item, ItemInstance instance, Tipo tipo) =>
            item == null || instance == null ? 0 : item.unique ? Unica(item, new ItemInstance { forgeLevel = ForgeRules.MaxLevel, nivel = instance.nivel }, tipo) : Teto(item.slot, instance.rarity, tipo, NivelDoItem(instance));
        // Each attribute of a dropped item falls between 70% and 100% of its ceiling (never zero).
        public const float SorteioMinimo = .7f;
        public static void Sortear(ItemInstance instance, EquipmentDefinition item, System.Random random)
        {
            if (instance == null || item == null) return;
            // Unique weapons have fixed attributes (Unica): nothing to roll.
            if (item.unique) { for (int i = 0; i < Quantos; i++) Definir(instance, (Tipo)i, 0); instance.atributos = true; return; }
            for (int i = 0; i < Quantos; i++)
            {
                int teto = Teto(item.slot, instance.rarity, (Tipo)i, NivelDoItem(instance));
                int minimo = Mathf.CeilToInt(teto * SorteioMinimo);
                Definir(instance, (Tipo)i, teto <= 0 ? 0 : random.Next(minimo, teto + 1));
            }
            instance.atributos = true;
        }

        // ---- Unique weapons: fixed attributes; half at +0, growing evenly to the full value at +12 ----
        public static int Unica(EquipmentDefinition item, ItemInstance instance, Tipo tipo)
        {
            if (item == null || item.uniqueAttributes == null || item.uniqueAttributes.Length < Quantos) return 0;
            // uniqueAttributes are written on the old scale (200 = a full attribute): ÷ 6 × Escala(item level).
            float maximo = item.uniqueAttributes[(int)tipo] / 6f * Escala(NivelDoItem(instance));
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
            Mathf.Min(Teto(item, mine, tipo), Valor(mine, tipo) + Mathf.Max(1, Mathf.RoundToInt(Valor(other, tipo) * Fusao)));

        // Quality of an item: how close its attributes are to the ceilings (0..1).
        public static float Qualidade(EquipmentDefinition item, ItemInstance instance)
        {
            if (item == null || instance == null) return 0;
            float soma = 0, teto = 0;
            for (int i = 0; i < Quantos; i++)
            {
                int max = Teto(item, instance, (Tipo)i);
                soma += DoItem(item, instance, (Tipo)i); teto += max;
            }
            return teto > 0 ? soma / teto : 0;
        }

        // ---- Enemies by level (30/11/2026, see NivelDosInimigos) ----
        // Measured against the hero the story expects at that level (common gear of that level, some Forge): a common
        // enemy of your level falls in about 3 blows at the start (a blow of 2, 6 of life) up to 7 at level 30, and each of
        // its blows takes about 8% of your life. Being better geared than that makes it fall faster, naturally.
        public static float GolpesParaMatar(int nivel) => Mathf.Lerp(2.5f, 7f, Meio(nivel));
        public const float ParteDaVidaPorGolpe = .08f;
        // The numbers written in each enemy file are kept as proportions: 40 of life and 10 of damage = a common enemy.
        public const float VidaDeReferencia = 40f, DanoDeReferencia = 10f;
        static float Meio(int nivel) => (Mathf.Clamp(nivel, 1, NivelMaximo) - 1) / (float)(NivelMaximo - 1);
        // Expected gear: a Common weapon of the hero's level, Forge +level/3, and items adding Ataque/Defesa from 15%
        // of the hero's own at level 1 up to 110% at level 30.
        static float ExtraDosItens(Tipo tipo, int nivel) => Heroi(tipo, nivel) * Mathf.Lerp(.15f, 1.1f, Meio(nivel));
        public static float GolpeEsperado(int nivel) => DanoComum * Escala(nivel) * Forja(nivel / 3) * (1 + Copo(TetoDano, Heroi(Tipo.Ataque, nivel) + ExtraDosItens(Tipo.Ataque, nivel), nivel));
        static float VidaEsperada(int nivel) => VidaDoHeroi(nivel) + 2.5f * Escala(nivel);
        static float ReducaoEsperada(int nivel)
        {
            float armadura = ArmaduraDoHeroi(nivel) + 3f * Escala(nivel) * Forja(nivel / 3);
            return Reducao(armadura * (1 + Copo(TetoArmadura, Heroi(Tipo.Defesa, nivel) + ExtraDosItens(Tipo.Defesa, nivel), nivel)), nivel);
        }
        public static int VidaDoInimigo(int nivel, int vidaNoArquivo) =>
            Mathf.Max(1, Mathf.RoundToInt(GolpesParaMatar(nivel) * GolpeEsperado(nivel) * Mathf.Max(1, vidaNoArquivo) / VidaDeReferencia));
        // Multiplies every blow of the enemy (its file numbers): a common blow of 10 takes ParteDaVidaPorGolpe of the
        // expected life, after the expected armour.
        public static float EscalaDoDanoDoInimigo(int nivel) =>
            ParteDaVidaPorGolpe * VidaEsperada(nivel) / Mathf.Max(.25f, 1 - ReducaoEsperada(nivel)) / DanoDeReferencia;
        // Hitting an enemy above your level: −10% of damage for each level of difference, at most −50%.
        public static float PenalidadeDeNivel(int nivelDoInimigo, int nivelDoHeroi) => 1 - Mathf.Clamp(nivelDoInimigo - nivelDoHeroi, 0, 5) * .1f;
        // Heals written for the old scale (around 200 of life): converted to the hero's life of today.
        public const float VidaAntiga = 200f;
        public static int Cura(Health alvo, float pontosAntigos) => alvo == null ? 0 : Mathf.Max(1, Mathf.RoundToInt(pontosAntigos / VidaAntiga * alvo.Maximum));
    }
}
