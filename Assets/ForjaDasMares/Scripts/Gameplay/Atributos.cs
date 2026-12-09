using UnityEngine;

namespace ForjaDasMares
{
    // The attribute system decided with Fabricio on 30/11/2026 (project doc "sistema-de-atributos").
    // Every number of the hero, the items and the damage comes from here, in one place, so it can be balanced.
    //  - 4 attributes: Ataque, Defesa, Agilidade, Sorte. The hero has a base by level; every item adds its own.
    //  - Each bonus is a "glass": bonus = Ceiling × attribute ÷ (attribute + Cost). Grows fast, then slower, never passes
    //    the ceiling. Percentages only multiply the base and add up between themselves.
    //  - Weapon damage is fixed by rarity (no pay to win); the Forge multiplies it (up to ×3 at +12, 02/12/2026).
    //  - No fixed maximum anywhere (Fabricio, 02/12): every % comes from a glass that never reaches its top, and every new
    //    source of power adds into one of a few pots (base · % of damage · % of life/defence), never as a new multiplier.
    public static class Atributos
    {
        public enum Tipo { Ataque, Defesa, Agilidade, Sorte }
        public const int Quantos = 4;

        // ---- The level ruler: numbers start small (a blow of 2, a common enemy with 6 of life) and every level is worth
        // 12% more than the one before, the same all the way (02/12/2026: it was 20%, which made items old too fast and
        // no Forge could keep up; 12% gives ~27× from level 1 to 30). Everything that is a "size" (damage, life, armour,
        // attributes, the costs of the glass, gold and prices) is its level-1 value × Escala(level). Percentages (speed,
        // critical chance) do not scale. To make the game grow faster or slower, change Crescimento.
        public const float Crescimento = 1.12f;
        public const int NivelMaximo = 30;
        public static float Escala(int nivel) => Mathf.Pow(Crescimento, Mathf.Clamp(nivel, 1, NivelMaximo + 5) - 1);

        // ---- Hero base at level 1 (× Escala) ----
        public const float VidaBase = 27f, ArmaduraBase = 2.75f, DanoSemArma = 1f; // 08/12/2026: bare fists hit, half a Common weapon (was .4 = 0 on screen)
        static readonly float[] AtributoBase = { 18f, 18f, 17f, 17f }; // Ataque, Defesa, Agilidade, Sorte
        public const float CriticoBase = .05f, DanoCriticoBase = 2f; // critical ×2 (Fabricio, 30/11: more impact)
        public static int Heroi(Tipo tipo, int nivel) => Mathf.RoundToInt(AtributoBase[(int)tipo] * Escala(nivel));
        public static int VidaDoHeroi(int nivel) => Mathf.RoundToInt(VidaBase * Escala(nivel));
        public static float ArmaduraDoHeroi(int nivel) => ArmaduraBase * Escala(nivel);

        // ---- The glass (ceiling and cost of each bonus; cost = points that give half of the ceiling, × Escala of the
        // hero's level, so 5 of Ataque at level 1 is worth about what 470 is at level 30) ----
        public const float CustoBase = 167f, MetadeReducaoBase = 25f;
        public const float TetoDano = 2f, TetoArmadura = 2f, TetoVelocidade = .3f, TetoCritico = .25f;
        public const float TetoVelocidadeDeAtaque = .3f;
        // Sorte also makes the drops a little better: at most +20% weight for the rarities above Common.
        public const float TetoSorteDrop = .2f;
        public static float Copo(float teto, float atributo, int nivel) { float custo = CustoBase * Escala(nivel); return atributo <= 0 ? 0 : teto * atributo / (atributo + custo); }
        // Damage reduction by armour: no fixed maximum (02/12/2026, was 75%). It always grows with more armour, each point
        // a little less, and never reaches 100%: twice the "half" gives 67%, four times 80%, eight times 89%.
        public static float Reducao(float armaduraFinal, int nivel) { float metade = MetadeReducaoBase * Escala(nivel); return armaduraFinal <= 0 ? 0 : armaduraFinal / (armaduraFinal + metade); }

        // Soft top for the % that add up from many sources (critical chance, attack speed, cooldown, elemental): almost the
        // plain sum while small, then slower and slower, never reaching the top (02/12/2026: no hard cuts).
        public static float Suave(float soma, float topo) => soma <= 0 ? soma : topo * (1f - Mathf.Exp(-soma / topo));

        // ---- Gold and prices follow the same ruler (02/12/2026): a value written for level 1 × Escala(level). ----
        public static int Ouro(float valorNoNivel1, int nivel) => Mathf.Max(1, Mathf.RoundToInt(valorNoNivel1 * Escala(nivel)));

        // ---- Item bands (02/12/2026): common items come in 6 bands of level (1, 5, 10, 15, 20, 25), not one per level,
        // so gear is changed about 6 times in the game; between bands the hero grows by Forge, Fusion and rarity. ----
        public static int Faixa(int nivel) => nivel < 5 ? 1 : Mathf.Min(25, nivel / 5 * 5);

        // ---- Rarity: one ruler for everything (02/12/2026: ×1 · 1,15 · 1,3 · 1,5 · 1,75). Inside a band, rarity is the
        // hunt: a Legendary is worth almost one band more. ----
        static readonly float[] Regua = { 1f, 1.15f, 1.3f, 1.5f, 1.75f };
        public static float Raridade(ItemRarity r) => Regua[Mathf.Clamp((int)r, 0, Regua.Length - 1)];
        // Weapon damage per blow at item level 1 (Common 2, Unique 6) × Escala(item level) × rarity × Forge.
        public const float DanoComum = 2f, DanoUnica = 6f;
        // The Forge is the biggest multiplier of the game (02/12/2026): a curve that speeds up at the top, so the last
        // levels (hard, 5–12% chance) give the most. Weapon damage: +5 ×1,31 · +9 ×1,83 · +12 ×3.
        static readonly float[] ForjaDaArma = { 1f, 1.05f, 1.10f, 1.16f, 1.23f, 1.31f, 1.40f, 1.52f, 1.66f, 1.83f, 2.05f, 2.4f, 3f };
        public static float Forja(int nivel) => ForjaDaArma[Mathf.Clamp(nivel, 0, ForgeRules.MaxLevel)];
        // Worn pieces (head, armour, gloves, boots): the Forge raises only the piece's own bonus (armour, attack speed,
        // movement speed), never its 4 attributes, and softer than the weapon (+12 = ×1,8) so the hero does not become
        // unkillable.
        public static float ForjaDaRoupa(int nivel) => 1 + (Forja(nivel) - 1) * .4f;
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
                case EquipmentSlot.Accessory: return .6f; // 08/12/2026: rings showed "0 dano" (.2 rounded down); now 1 at Common, more with rarity and level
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
            if (item.slot == EquipmentSlot.MainHand) valor *= DanoSorteado(instance);
            if (!UsaForja(item.slot)) return valor;
            return valor * (item.slot == EquipmentSlot.MainHand ? Forja(instance.forgeLevel) : ForjaDaRoupa(instance.forgeLevel));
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
            item == null || instance == null ? 0 : item.unique ? Unica(item, new ItemInstance { forgeLevel = ForgeRules.MaxLevel, nivel = instance.nivel }, tipo) : Teto(item, instance.rarity, tipo, NivelDoItem(instance));

        // 08/12/2026 (Fabricio: "itens diferentes têm que ter diferenças"): pieces of the same kind, level and rarity share
        // the same ceilings, but each piece puts its strongest one on its own attribute. Example (armour, level 1): the
        // Túnica do Aprendiz is Defesa 5 · Sorte 3; the Gibão do Explorador could be Sorte 5 · Defesa 3. The total power
        // is the same, only where it is highest changes. Which attribute leads comes from the piece's id (always the same).
        public static Tipo Foco(EquipmentDefinition item)
        {
            if (item == null) return Tipo.Ataque;
            int s = Mathf.Clamp((int)item.slot, 0, TetosComum.GetLength(0) - 1);
            int nativo = 0; for (int i = 1; i < Quantos; i++) if (TetosComum[s, i] > TetosComum[s, nativo]) nativo = i;
            if (item.starter || item.slot == EquipmentSlot.MainHand || string.IsNullOrEmpty(item.itemId)) return (Tipo)nativo;
            uint h = 2166136261; foreach (char c in item.itemId) h = (h ^ c) * 16777619;
            return (Tipo)(h % (uint)Quantos);
        }
        public static int Teto(EquipmentDefinition item, ItemRarity rarity, Tipo tipo, int nivelDoItem)
        {
            if (item == null) return 0;
            int s = Mathf.Clamp((int)item.slot, 0, TetosComum.GetLength(0) - 1);
            int nativo = 0; for (int i = 1; i < Quantos; i++) if (TetosComum[s, i] > TetosComum[s, nativo]) nativo = i;
            int foco = (int)Foco(item), t = (int)tipo;
            // swap the slot's strongest attribute with the piece's focus
            int de = t == foco ? nativo : t == nativo ? foco : t;
            float baseValor = TetosComum[s, de];
            return Mathf.Max(baseValor > 0 ? 1 : 0, Mathf.RoundToInt(baseValor * Raridade(rarity) * Escala(nivelDoItem)));
        }
        // Each attribute of a dropped item falls between 70% and 100% of its ceiling (never zero).
        public const float SorteioMinimo = .7f;
        // Common weapons roll their damage too (02/12/2026: "caçar a arma perfeita"): 70%..100% of the rarity's value.
        public static float DanoSorteado(ItemInstance instance) => instance == null || instance.danoSorteado <= 0 ? 1f : Mathf.Clamp(instance.danoSorteado, SorteioMinimo, 1f);
        public static float SortearDano(System.Random random) => Mathf.Round((SorteioMinimo + (float)random.NextDouble() * (1f - SorteioMinimo)) * 100f) / 100f;
        public static void Sortear(ItemInstance instance, EquipmentDefinition item, System.Random random)
        {
            if (instance == null || item == null) return;
            // Unique weapons have fixed attributes (Unica): nothing to roll.
            if (item.unique) { for (int i = 0; i < Quantos; i++) Definir(instance, (Tipo)i, 0); instance.atributos = true; return; }
            if (item.slot == EquipmentSlot.MainHand) instance.danoSorteado = SortearDano(random);
            for (int i = 0; i < Quantos; i++)
            {
                int teto = Teto(item, instance.rarity, (Tipo)i, NivelDoItem(instance));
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
            int refinado = RefinoBonus(item, instance, tipo);
            if (item.unique) return Unica(item, instance, tipo) + refinado;
            return Valor(instance, tipo) + refinado;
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
        // ---- Refine (02/12/2026, replaces the Fusion): dismantle any item into refine crystals (more for rarer, more for
        // forged), then pour them into one attribute's bar; a full bar gives +1 (5% of that attribute's ceiling), up to
        // +10 (+50%). Each + needs a bigger bar (3, 4 ... 12 crystals) and pays the smith. A whole weapon (4 × +10) is
        // ~300 crystals, about 6 hours of hunting (Fabricio: "é para demorar mesmo"). Transfer swaps it with the Forge. ----
        public const int MaxRefino = 10;
        public const float RefinoPorNivel = .05f;
        static readonly int[] CristaisPorRaridade = { 1, 2, 5, 12, 30 };
        public static int Refino(ItemInstance instance, Tipo tipo) => instance?.refino != null && instance.refino.Length > (int)tipo ? Mathf.Clamp(instance.refino[(int)tipo], 0, MaxRefino) : 0;
        public static int BarraDoRefino(ItemInstance instance, Tipo tipo) => instance?.refinoBarra != null && instance.refinoBarra.Length > (int)tipo ? Mathf.Max(0, instance.refinoBarra[(int)tipo]) : 0;
        public static int CristaisParaRefinar(int nivelAtual) => 3 + Mathf.Clamp(nivelAtual, 0, MaxRefino);
        public static int OuroDoRefino(int nivelAtual, ItemInstance instance) => Ouro(10f * (nivelAtual + 1), NivelDoItem(instance));
        public static int RefinoBonus(EquipmentDefinition item, ItemInstance instance, Tipo tipo)
        {
            int n = Refino(instance, tipo);
            return n <= 0 ? 0 : Mathf.Max(n, Mathf.RoundToInt(Teto(item, instance, tipo) * RefinoPorNivel * n));
        }
        public static int CristaisDoItem(EquipmentDefinition item, ItemInstance instance)
        {
            if (item == null || instance == null) return 0;
            int r = item.unique ? CristaisPorRaridade.Length - 1 : Mathf.Clamp((int)instance.rarity, 0, CristaisPorRaridade.Length - 1);
            return Mathf.Max(1, Mathf.RoundToInt(CristaisPorRaridade[r] * (1 + .1f * instance.forgeLevel)));
        }

        // Quality of a dropped item: how close its rolls (the 4 attributes, and a common weapon's damage) are to the
        // best possible (0..1), without the refine. Labels (02/12/2026): Boa 85%, Excelente 95%, PERFEITA 100%.
        public static float Qualidade(EquipmentDefinition item, ItemInstance instance)
        {
            if (item == null || instance == null) return 0;
            if (item.unique) return 1f;
            float soma = 0, teto = 0;
            for (int i = 0; i < Quantos; i++)
            {
                int max = Teto(item, instance, (Tipo)i);
                soma += Mathf.Min(max, Valor(instance, (Tipo)i)); teto += max;
            }
            float q = teto > 0 ? soma / teto : 1f;
            if (item.slot == EquipmentSlot.MainHand) q = (q * 4 + DanoSorteado(instance)) / 5f;
            return Mathf.Clamp01(q);
        }
        public static string RotuloDaQualidade(float q) => q >= .995f ? "PERFEITA" : q >= .95f ? "Excelente" : q >= .85f ? "Boa" : null;

        // ---- Enemies by level (30/11/2026, see NivelDosInimigos) ----
        // Measured against the hero the story expects at that level: a common enemy of your level falls in about 3 blows
        // at the start (a blow of 2, 6 of life) up to 7 at level 30, and each of its blows takes about 8% of your life.
        // The expected hero (02/12/2026): Common gear from the middle of his band (band + 2 levels, never above him) and a
        // LOW Forge (level ÷ 5: +6 at level 30). At the start of a band the new gear makes you strong; at its end you
        // need Forge to keep up; above the expected Forge you are strong for real (Fabricio: "dar liberdade para upar,
        // as pedras é que são difíceis").
        public static float GolpesParaMatar(int nivel) => Mathf.Lerp(2.5f, 7f, Meio(nivel));
        public const float ParteDaVidaPorGolpe = .08f;
        // The numbers written in each enemy file are kept as proportions: 40 of life and 10 of damage = a common enemy.
        public const float VidaDeReferencia = 40f, DanoDeReferencia = 10f;
        static float Meio(int nivel) => (Mathf.Clamp(nivel, 1, NivelMaximo) - 1) / (float)(NivelMaximo - 1);
        // Items adding Ataque/Defesa from 15% of the hero's own at level 1 up to 110% at level 30.
        static float ExtraDosItens(Tipo tipo, int nivel) => Heroi(tipo, nivel) * Mathf.Lerp(.15f, 1.1f, Meio(nivel));
        public static int ForjaEsperada(int nivel) => Mathf.Clamp(nivel, 1, NivelMaximo) / 5;
        static int NivelDoItemEsperado(int nivel) => Mathf.Min(nivel, Faixa(nivel) + 2);
        public static float GolpeEsperado(int nivel) => DanoComum * Escala(NivelDoItemEsperado(nivel)) * Forja(ForjaEsperada(nivel)) * (1 + Copo(TetoDano, Heroi(Tipo.Ataque, nivel) + ExtraDosItens(Tipo.Ataque, nivel), nivel));
        static float VidaEsperada(int nivel) => VidaDoHeroi(nivel) + 2.5f * Escala(NivelDoItemEsperado(nivel));
        static float ReducaoEsperada(int nivel)
        {
            float armadura = ArmaduraDoHeroi(nivel) + 3f * Escala(NivelDoItemEsperado(nivel)) * ForjaDaRoupa(ForjaEsperada(nivel));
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
        // XP of an enemy below your level (02/12/2026, together with the drops): −20% for each level below, nothing when
        // it is more than 5 levels below. Same level or above: all of it.
        public static float FatorDeXp(int nivelDoInimigo, int nivelDoHeroi) { int abaixo = nivelDoHeroi - nivelDoInimigo; return abaixo <= 0 ? 1f : abaixo > 5 ? 0f : 1f - .2f * abaixo; }
        // Heals written for the old scale (around 200 of life): converted to the hero's life of today.
        public const float VidaAntiga = 200f;
        public static int Cura(Health alvo, float pontosAntigos) => alvo == null ? 0 : Mathf.Max(1, Mathf.RoundToInt(pontosAntigos / VidaAntiga * alvo.Maximum));
    }
}
