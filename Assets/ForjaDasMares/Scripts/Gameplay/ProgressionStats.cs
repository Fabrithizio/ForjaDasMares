using UnityEngine;
namespace ForjaDasMares
{
    public struct StatSnapshot
    {
        public int maximumHealth, level, baseDamage, damage, criticalDamage;
        // The 4 attributes (hero + items) and the final armour (with Defesa). See Atributos.
        public int ataque, defesa, agilidade, sorte, armadura;
        public float criticalMultiplier, defensePoints, attacksPerSecond;
        public float damageMultiplier, defense, speed, criticalChance, attackSpeed, cooldownMultiplier, elementalDamage, recovery, block;
    }
    public static class ProgressionStats
    {
        public static StatSnapshot WithSoloBonus(StatSnapshot value)
        {value.maximumHealth=Mathf.RoundToInt(value.maximumHealth*1.1f);value.damageMultiplier*=1.1f;return value;}
        public static float ModifierLimit(ItemStat stat) => StatModifier.Limit(stat);
        // Combat Power (PC), by the real result (30/11/2026): damage per second (with critical) times how much damage the
        // hero can take (life through the damage reduction). Speed counts a little. Damage and armour naturally weigh more
        // than Sorte or Agilidade, because the glasses already limit those.
        public static int Poder(StatSnapshot s)
        {
            float ofensa = s.damage * Mathf.Max(.1f, s.attacksPerSecond) * (1 + s.criticalChance * (s.criticalMultiplier - 1));
            float vida = s.maximumHealth / Mathf.Max(.25f, 1 - s.defense);
            float movimento = 1 + .25f * Mathf.Max(0, s.speed / 6f - 1);
            // 08/12/2026: every attribute point also counts on its own (+1 PC each), so any piece that changes an
            // attribute changes the PC, even without a weapon (Fabricio: "mesmo que seja por 0,1 deveria mudar o PC").
            float atributos = s.ataque + s.defesa + s.agilidade + s.sorte;
            return Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0, ofensa * vida)) * 10 * movimento + atributos);
        }
        public static int MitigatedDamage(int incoming,float defense,float protection=0)=>incoming<=0?0:Mathf.Max(1,Mathf.RoundToInt(incoming*(1-Mathf.Clamp(defense,0,.75f))*(1-Mathf.Clamp(protection,0,.8f))));
        public static int RequiredExperience(int level) => 60 + 35 * (level - 1);
        public static float StrikeMultiplier(float damageMultiplier,float elementalDamage,bool critical,float criticalMultiplier=1.5f)=>damageMultiplier*(1+elementalDamage)*(critical?Mathf.Clamp(criticalMultiplier,1,3):1);
        public static int Level(int total, int maximum = 20) { int level = 1; while (level < maximum && total >= RequiredExperience(level)) { total -= RequiredExperience(level); level++; } return level; }
        public static int ExperienceInLevel(int total, int maximum = 20) { int level = 1; while (level < maximum && total >= RequiredExperience(level)) { total -= RequiredExperience(level); level++; } return total; }
        // Hero numbers with the attribute system (Atributos; project doc "sistema-de-atributos", 30/11/2026):
        // hero base by level + the 4 attributes and the bonus of every equipped item, through the "glass" formulas.
        // damageMultiplier is what multiplies each blow's own damage (AttackDefinition.damage), so the first blow of the
        // combo hits exactly "damage"; the other blows, the Super and the abilities keep their proportions.
        public static StatSnapshot Calculate(HeroDefinition hero, PlayerProfile profile, ProgressionCatalog catalog, string replaceId = null, EquipmentSlot replaceSlot = EquipmentSlot.MainHand, bool preview = false)
        {
            var set = profile.Loadout(hero.heroId);
            int level = Level(profile.experience, catalog.maximumLevel);
            var attr = new float[Atributos.Quantos];
            for (int i = 0; i < attr.Length; i++) attr[i] = Atributos.Heroi((Atributos.Tipo)i, level);
            float vida = Atributos.VidaDoHeroi(level), armadura = Atributos.ArmaduraDoHeroi(level);
            float danoArma = 0, danoExtra = 0, velocidadeDeAtaque = 0, velocidade = 0, critico = 0;
            EquipmentDefinition weapon = null;
            for (int slot = 0; slot < EquipmentSlots.Count; slot++)
            {
                if (slot == (int)EquipmentSlot.OffHand) continue; // the second hand is locked for now
                string id = preview && slot == (int)replaceSlot ? replaceId : set != null && slot < set.items.Length ? set.items[slot] : null;
                var instance = profile.Item(id); if (instance == null) continue;
                var data = catalog.Find(instance.definitionId); if (data == null) continue;
                for (int i = 0; i < attr.Length; i++) attr[i] += Atributos.DoItem(data, instance, (Atributos.Tipo)i);
                float valor = Atributos.ValorDoBonus(data, instance);
                switch (Atributos.BonusDe(data.slot))
                {
                    case Atributos.Bonus.Dano: if (slot == (int)EquipmentSlot.MainHand) { danoArma = valor; weapon = data; } else danoExtra += valor; break;
                    case Atributos.Bonus.Armadura: armadura += valor; break;
                    case Atributos.Bonus.Vida: vida += valor; break;
                    case Atributos.Bonus.VelocidadeDeAtaque: velocidadeDeAtaque += valor; break;
                    case Atributos.Bonus.VelocidadeDeMovimento: velocidade += valor; break;
                    case Atributos.Bonus.Critico: critico += valor; break;
                }
            }
            // Talents (written for the old scale of life 100 / defense 10: converted to the level ruler; the rest are %).
            float talentoDano = 0, recarga = 0, elemental = 0;
            foreach (var talent in catalog.talents)
            {
                float v = HeroTalents.Rank(profile, hero.heroId, talent.id) * talent.perRank;
                switch (talent.stat)
                {
                    case ItemStat.Health: vida += v * .25f * Atributos.Escala(level); break;
                    case ItemStat.Damage: talentoDano += v; break;
                    case ItemStat.Defense: armadura += v * .5f * Atributos.Escala(level); break;
                    case ItemStat.AttackSpeed: velocidadeDeAtaque += v; break;
                    case ItemStat.CriticalChance: critico += v; break;
                    case ItemStat.CooldownReduction: recarga += v; break;
                    case ItemStat.ElementalDamage: elemental += v; break;
                    case ItemStat.MoveSpeed: velocidade += v; break;
                }
            }
            var first = weapon != null && weapon.attacks != null && weapon.attacks.Length > 0 ? weapon.attacks[0] : hero.attacks[0];
            float dano = (weapon != null ? danoArma : Atributos.DanoSemArma) + danoExtra;
            float multiplicador = 1 + Atributos.Copo(Atributos.TetoDano, attr[(int)Atributos.Tipo.Ataque], level) + talentoDano;
            float golpe = dano * multiplicador;
            float criticoMult = Atributos.DanoCriticoBase;
            float armaduraFinal = armadura * (1 + Atributos.Copo(Atributos.TetoArmadura, attr[(int)Atributos.Tipo.Defesa], level));
            float cadencia = 1 + Atributos.Suave(velocidadeDeAtaque, Atributos.TetoVelocidadeDeAtaque);
            float elementalFinal = Atributos.Suave(elemental, .25f);
            return new StatSnapshot
            {
                level = level,
                ataque = Mathf.RoundToInt(attr[0]), defesa = Mathf.RoundToInt(attr[1]), agilidade = Mathf.RoundToInt(attr[2]), sorte = Mathf.RoundToInt(attr[3]),
                armadura = Mathf.RoundToInt(armaduraFinal),
                maximumHealth = Mathf.RoundToInt(vida),
                baseDamage = Mathf.Max(1, Mathf.RoundToInt(dano)),
                damage = Mathf.RoundToInt(golpe * (1 + elementalFinal)),
                criticalDamage = Mathf.RoundToInt(golpe * (1 + elementalFinal) * criticoMult),
                criticalMultiplier = criticoMult,
                damageMultiplier = golpe / Mathf.Max(1, first.damage),
                defensePoints = armaduraFinal,
                defense = Atributos.Reducao(armaduraFinal, level),
                speed = hero.speed * (1 + Atributos.Copo(Atributos.TetoVelocidade, attr[(int)Atributos.Tipo.Agilidade], level) + velocidade),
                criticalChance = Atributos.Suave(Atributos.CriticoBase + Atributos.Copo(Atributos.TetoCritico, attr[(int)Atributos.Tipo.Sorte], level) + critico, .6f),
                attackSpeed = cadencia,
                attacksPerSecond = cadencia / Mathf.Max(.05f, first.windup + first.recovery),
                cooldownMultiplier = 1 - Atributos.Suave(recarga, .35f),
                elementalDamage = elementalFinal,
                recovery = 0, block = 0
            };
        }
        public static bool CanEquip(PlayerProfile profile, ProgressionCatalog catalog, string heroId, ItemInstance item, EquipmentSlot slot, out string reason)
        {
            reason = ""; if (item == null || profile.Item(item.instanceId) == null) { reason = "Item não está no inventário."; return false; }
            foreach(var set in profile.loadouts)if(set.heroId!=heroId)foreach(var id in set.items)if(id==item.instanceId){reason="Equipado em outro herói. Desequipe primeiro.";return false;}
            var data = catalog.Find(item.definitionId); var hero = catalog.Hero(heroId);
            // No classes in this game: any character can use any weapon or item (no hero affinity check).
            if (data == null || hero == null) { reason = "Item desconhecido."; return false; }
            if (data.rune) { reason = "Esta é uma runa: vai na aba Runas, que chega numa atualização."; return false; }
            if (Level(profile.experience, catalog.maximumLevel) < Atributos.NivelDoItem(item)) { reason = "Requer nível " + Atributos.NivelDoItem(item); return false; }
            var loadout = profile.Loadout(heroId); var main = loadout != null ? profile.Item(loadout.items[0]) : null; var mainData = main != null ? catalog.Find(main.definitionId) : null;
            bool secondary = slot == EquipmentSlot.OffHand && data.slot == EquipmentSlot.MainHand && data.category == WeaponCategory.Daggers && hero.allowSecondaryWeapon;
            if (!EquipmentSlots.Fits(data.slot, slot) && !secondary) { reason = "Slot incompatível."; return false; }
            if (slot == EquipmentSlot.OffHand && (mainData == null || mainData.twoHanded || !mainData.allowsOffHand)) { reason = "A arma principal não permite secundária."; return false; }
            if (loadout != null) for (int i = 0; i < loadout.items.Length; i++) if (i != (int)slot && loadout.items[i] == item.instanceId) { reason = "Este item já ocupa outro slot."; return false; }
            return true;
        }
    }
}
