using UnityEngine;

namespace ForjaDasMares
{
    // Rules of the Forge (inspired by DDTank; decided with Fabricio on 30/11/2026, see claude/sistema-de-atributos.md).
    // Used by the weapon, head, armour, gloves and boots (Atributos.UsaForja).
    // When there is a server, the roll must happen there; these rules stay the same.
    public static class ForgeRules
    {
        public const int MaxLevel = 12;
        public const int StoneLevels = 5;
        public const int MaxStonesPerTry = 4;
        // 4 stones of one level make 1 of the next.
        public const int FusionCost = 4;
        // From +5 on, a failure drops the item 1 level (unless a protection seal is used), but never below the start of
        // its band (+3, +6, +9): Fabricio, 02/12/2026. Before, falling with no floor made +10 and up practically
        // impossible without seals (~168 000 tries to +12); now a band once reached is never lost.
        public const int DropFromLevel = 5;
        // Lucky charm: a bit more chance on one try.
        public const float LuckBonus = 5f;
        // The last step (+11 → +12): the total chance never passes this, counting stones, charm and stored luck.
        public const float MaxChanceAtTop = 10f;
        // Each failed try at +12 with Nv5 stones stores +1% on the item, up to this.
        public const int MaxStoredLuck = 10;

        // Chance with 4 stones of the right level, for each target level (+1 ... +12).
        static readonly float[] FullChance = { 100f, 95f, 90f, 75f, 65f, 55f, 40f, 30f, 20f, 12f, 7f, 5f };

        // The right stone for each target: Nv1 for +1..+3, Nv2 for +4..+6, Nv3 for +7..+9, Nv4 for +10/+11, Nv5 for +12.
        public static int RightStone(int targetLevel) => targetLevel <= 3 ? 1 : targetLevel <= 6 ? 2 : targetLevel <= 9 ? 3 : targetLevel <= 11 ? 4 : 5;

        // % that ONE stone adds. A higher stone counts as the right one; one level below counts half; lower doesn't work.
        public static float StoneValue(int targetLevel, int stoneLevel)
        {
            if (targetLevel < 1 || targetLevel > MaxLevel || stoneLevel < 1 || stoneLevel > StoneLevels) return 0f;
            float perStone = FullChance[targetLevel - 1] / MaxStonesPerTry;
            int right = RightStone(targetLevel);
            return stoneLevel >= right ? perStone : stoneLevel == right - 1 ? perStone * .5f : 0f;
        }

        public static float Chance(int currentLevel, int stoneLevel, int stoneCount, bool luck, int storedLuck = 0)
        {
            if (currentLevel >= MaxLevel || stoneCount < 1) return 0f;
            int target = currentLevel + 1;
            float value = StoneValue(target, stoneLevel);
            if (value <= 0f) return 0f;
            float chance = value * Mathf.Clamp(stoneCount, 1, MaxStonesPerTry) + (luck ? LuckBonus : 0f);
            if (target < MaxLevel) return Mathf.Min(100f, chance);
            if (StoresLuck(currentLevel, stoneLevel)) chance += Mathf.Clamp(storedLuck, 0, MaxStoredLuck);
            return Mathf.Min(MaxChanceAtTop, chance);
        }

        // Stored luck only grows on the +11 → +12 try, and only with Nv5 stones.
        public static bool StoresLuck(int currentLevel, int stoneLevel) => currentLevel == MaxLevel - 1 && stoneLevel == StoneLevels;

        public static int AfterFailure(int currentLevel) => currentLevel < DropFromLevel ? currentLevel : Mathf.Max(currentLevel / 3 * 3, currentLevel - 1);
        public static bool DropsOnFailure(int currentLevel) => AfterFailure(currentLevel) < currentLevel;
        // The smith's pay for one try (02/12/2026: "tudo custa ouro, como na vida real"): grows with the level being
        // reached and with the item's level (the gold ruler).
        public static int Cost(int currentLevel, int itemLevel) => Atributos.Ouro(4f * (currentLevel + 1), itemLevel);

        // Visual version of a weapon: 1 from +0 to +7, 2 from +8 to +11, 3 (final) only at +12.
        public static int VisualVersion(int level) => level >= 12 ? 3 : level >= 8 ? 2 : 1;

        // The weapon curve (see Atributos.Forja): +12 = ×3.
        public static float DamageMultiplier(int level) => Atributos.Forja(level);
    }
}
