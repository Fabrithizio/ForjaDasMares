using System.Text;
using UnityEngine;
namespace ForjaDasMares
{
    public static class ItemDescriptions
    {
        static readonly string[] names={"Vida máxima","Dano","Defesa (1 ponto = 1%)","Velocidade","Chance crítica","Velocidade de ataque","Redução de recarga","Dano elemental","Regeneração","Dano crítico"};
        public static string Name(ItemStat stat)=>names[(int)stat];
        public static string Amount(ItemStat stat,float value)=>stat==ItemStat.Health||stat==ItemStat.Defense?value.ToString("0.#"):stat==ItemStat.Recovery?value.ToString("0.##")+" vida/s":(value*100).ToString("0.#")+"%";
        public static float[] Bonuses(ProgressionCatalog catalog,ItemInstance item)
        {
            var values=new float[10];if(item==null)return values;var d=catalog.Find(item.definitionId);if(d==null)return values;
            foreach(var b in d.bonuses)values[(int)b.stat]+=Mathf.Clamp(b.value,0,StatModifier.Limit(b.stat))*catalog.Rarity(item.rarity).power;
            if(item.modifiers!=null)foreach(var b in item.modifiers)values[(int)b.stat]+=Mathf.Clamp(b.value,0,StatModifier.Limit(b.stat));return values;
        }
        public static string Preview(HeroDefinition hero,PlayerProfile profile,ProgressionCatalog catalog,ItemInstance item)
        {
            if(item==null)return "Selecione um item para comparar.";
            if(InventoryRules.EquippedBy(profile,hero.heroId,item.instanceId))return "Item equipado: seus bônus já estão incluídos na ficha.";
            var definition=catalog.Find(item.definitionId);if(definition==null)return "Item não encontrado no catálogo.";
            if(!ProgressionStats.CanEquip(profile,catalog,hero.heroId,item,definition.slot,out string reason))return reason;
            var a=ProgressionStats.Calculate(hero,profile,catalog);
            var b=ProgressionStats.Calculate(hero,profile,catalog,item.instanceId,definition.slot,true);
            var text=new StringBuilder();
            text.AppendLine("Dano base da arma "+a.baseDamage+" → "+b.baseDamage);
            text.AppendLine("Dano normal "+a.damage+" → "+b.damage);
            text.AppendLine("Dano crítico "+a.criticalDamage+" → "+b.criticalDamage);
            text.AppendLine("Bônus crítico +"+((a.criticalMultiplier-1)*100).ToString("0.#")+"% → +"+((b.criticalMultiplier-1)*100).ToString("0.#")+"%");
            text.AppendLine("Vida "+a.maximumHealth+" → "+b.maximumHealth);
            text.AppendLine("Defesa "+(a.defense*100).ToString("0.#")+"% → "+(b.defense*100).ToString("0.#")+"%");
            text.AppendLine("Velocidade de ataque +"+((a.attackSpeed-1)*100).ToString("0.#")+"% → +"+((b.attackSpeed-1)*100).ToString("0.#")+"%");
            text.AppendLine("Chance crítica "+(a.criticalChance*100).ToString("0.#")+"% → "+(b.criticalChance*100).ToString("0.#")+"%");
            text.AppendLine("Movimento "+a.speed.ToString("0.#")+" → "+b.speed.ToString("0.#")+" m/s");
            text.AppendLine("Redução de recarga "+((1-a.cooldownMultiplier)*100).ToString("0.#")+"% → "+((1-b.cooldownMultiplier)*100).ToString("0.#")+"%");
            text.AppendLine("Elemental "+(a.elementalDamage*100).ToString("0.#")+"% → "+(b.elementalDamage*100).ToString("0.#")+"%");
            text.AppendLine("Regeneração "+a.recovery.ToString("0.#")+" → "+b.recovery.ToString("0.#")+" vida/s");
            text.AppendLine("Bloqueio frontal "+(a.block*100).ToString("0.#")+"% → "+(b.block*100).ToString("0.#")+"%");
            text.Append("Cadência "+a.attacksPerSecond.ToString("0.##")+" → "+b.attacksPerSecond.ToString("0.##")+" golpes/s");
            return text.ToString();
        }
        public static string Category(EquipmentDefinition item)
        {
            if(item==null)return "Item indisponível";
            switch(item.category)
            {
                case WeaponCategory.Sword:return "Espada"; case WeaponCategory.Axe:return "Machado";
                case WeaponCategory.Hammer:return "Martelo"; case WeaponCategory.Bow:return "Arco";
                case WeaponCategory.Daggers:return "Adaga"; case WeaponCategory.Staff:return "Cajado";
                case WeaponCategory.Grimoire:return "Grimório"; case WeaponCategory.Shield:return "Escudo";
                case WeaponCategory.MagicWeapon:return "Foco mágico"; default:return RusticHudTheme.SlotName(item.slot);
            }
        }
        public static string RoleSummary(EquipmentDefinition item)
        {
            if(item==null)return "Item indisponível.";
            if(item.attacks!=null&&item.attacks.Length>0)
            {
                var a=item.attacks[0];return a.shape==AttackShape.Projectile?"Ataque à distância. Mire no alvo e mantenha espaço para esquivar.":a.footprint==MeleeFootprint.Line?"Golpe estreito e comprido. Alinhe os inimigos à sua frente.":a.footprint==MeleeFootprint.Circle||a.arc>=359?"Golpe ao redor do herói. Aproximação e tempo de ataque são importantes.":"Golpe em cone à frente. Vire para o alvo antes de atacar.";
            }
            return item.frontalBlock>0?"Proteção frontal enquanto equipado. Não protege de todas as direções.":"Bônus aplicados enquanto equipado. Confira quais atributos mudam abaixo.";
        }
        public static string Pattern(AttackDefinition attack)
        {
            if(attack==null)return "Sem ataque próprio";
            if (attack.returningProjectile) return "Arremesso no inimigo · atravessa e volta pelo lado";
            if(attack.shape==AttackShape.Projectile)
            {
                string shot=attack.projectileCount>1?"Leque de "+Mathf.Clamp(attack.projectileCount,1,5)+" projéteis":"Projétil único";
                return shot+(attack.splashRadius>0?" · explosão de "+attack.splashRadius.ToString("0.#")+" m":" · para no primeiro impacto");
            }
            string shape=attack.footprint==MeleeFootprint.Circle||attack.arc>=359?"Ao redor do personagem":attack.footprint==MeleeFootprint.Line?"Linha estreita":"Cone de "+attack.arc.ToString("0")+"°";
            return shape+(attack.maximumTargets==1?" · um alvo":attack.maximumTargets>1?" · até "+attack.maximumTargets+" alvos":" · vários alvos");
        }
        public static string EquipmentState(PlayerProfile profile,ProgressionCatalog catalog,HeroDefinition hero,ItemInstance item)
        {
            if(item==null)return "Nenhum item selecionado.";
            foreach(var set in profile.loadouts)foreach(var id in set.items)if(id==item.instanceId)
                return set.heroId==hero.heroId?"Equipado neste herói":"Equipado em outro herói: "+(catalog.Hero(set.heroId)!=null?RusticHudTheme.ClassNames(catalog.Hero(set.heroId).affinity):set.heroId);
            var definition=catalog.Find(item.definitionId);
            if(definition==null)return "Item não encontrado no catálogo.";
            return ProgressionStats.CanEquip(profile,catalog,hero.heroId,item,definition.slot,out string reason)?"Disponível para equipar":reason;
        }
        public static string ForgeTag(ItemInstance item)=>item!=null&&item.forgeLevel>0?" +"+item.forgeLevel:"";
        public static string Summary(ProgressionCatalog catalog,ItemInstance item,bool includeHeader=true)
        {
            if(item==null)return "Nenhum item neste slot.";
            var d=catalog.Find(item.definitionId);if(d==null)return "Item não encontrado no catálogo.";
            var text = new StringBuilder();
            if (includeHeader)
            {
                text.AppendLine(d.displayName+ForgeTag(item));
                if(d.slot==EquipmentSlot.MainHand)text.AppendLine("FORJA: +"+item.forgeLevel+" · dano +"+Mathf.RoundToInt((ForgeRules.DamageMultiplier(item.forgeLevel)-1)*100)+"%");
                text.AppendLine(RusticHudTheme.RarityName(item.rarity)+" · "+Category(d));
                text.AppendLine("ONDE EQUIPA: "+RusticHudTheme.SlotName(d.slot));
                text.AppendLine("CLASSE: "+RusticHudTheme.ClassNames(d.compatibleHeroes)+" · nível "+d.minimumLevel);
                text.AppendLine(RoleSummary(d));
            }
            if(d.twoHanded)text.AppendLine("Duas mãos: não permite item na mão secundária.");
            else if(d.allowsOffHand)text.AppendLine("Permite equipamento na mão secundária.");
            if(d.attacks!=null&&d.attacks.Length>0)
            {
                var attack=d.attacks[0];text.AppendLine();text.AppendLine("ATAQUE DA ARMA");
                text.AppendLine(Mathf.RoundToInt(attack.damage*catalog.Rarity(item.rarity).power)+" dano da arma (sem bônus do herói) · alcance "+attack.range.ToString("0.#")+" m");
                text.AppendLine(Pattern(attack));
            }
            var bonuses=Bonuses(catalog,item);int count=0;for(int i=0;i<bonuses.Length;i++)if(bonuses[i]!=0)count++;
            text.AppendLine();text.AppendLine("BÔNUS DO ITEM");int shown=0;
            for(int i=0;i<bonuses.Length&&shown<3;i++)if(bonuses[i]!=0){text.AppendLine("+"+Amount((ItemStat)i,bonuses[i])+" "+Name((ItemStat)i));shown++;}
            if(count==0)text.AppendLine("Sem bônus passivos.");if(count>shown)text.AppendLine("+ "+(count-shown)+" bônus nos detalhes avançados");
            if(d.frontalBlock>0)text.AppendLine("Bloqueio frontal: "+(Mathf.Min(.5f,d.frontalBlock*catalog.Rarity(item.rarity).power)*100).ToString("0")+"%");
            if(d.ability!=null)text.AppendLine("Habilidade especial: "+d.ability.displayName);
            if(d.perk!=WeaponPerk.None)text.AppendLine("Efeito: "+CombatPerkDescriptions.Perk(d.perk));
            if(d.synergy!=BuildSynergy.None)text.AppendLine("Tem sinergia: consulte os detalhes.");
            text.AppendLine();text.Append("Desmontar dá "+InventoryRules.Cristais(catalog,item)+" cristais de refino.");return text.ToString();
        }
        public static string QuickPreview(HeroDefinition hero,PlayerProfile profile,ProgressionCatalog catalog,ItemInstance item)
        {
            if(item==null)return "Selecione um item para comparar.";
            var definition=catalog.Find(item.definitionId);if(definition==null)return "Item não encontrado no catálogo.";
            if(InventoryRules.EquippedBy(profile,hero.heroId,item.instanceId))return "Os bônus deste item já estão na sua ficha.";
            if(!ProgressionStats.CanEquip(profile,catalog,hero.heroId,item,definition.slot,out string reason))return reason;
            var a=ProgressionStats.Calculate(hero,profile,catalog);var b=ProgressionStats.Calculate(hero,profile,catalog,item.instanceId,definition.slot,true);
            var text=new StringBuilder();int changes=0,shown=0;
            AddChange(text,"Dano",a.damage,b.damage,"0",ref changes,ref shown);
            AddChange(text,"Vida máxima",a.maximumHealth,b.maximumHealth,"0",ref changes,ref shown);
            AddChange(text,"Defesa",a.defense*100,b.defense*100,"0.#",ref changes,ref shown,"%");
            AddChange(text,"Dano crítico",a.criticalDamage,b.criticalDamage,"0",ref changes,ref shown);
            AddChange(text,"Chance crítica",a.criticalChance*100,b.criticalChance*100,"0.#",ref changes,ref shown,"%");
            AddChange(text,"Cadência",a.attacksPerSecond,b.attacksPerSecond,"0.##",ref changes,ref shown," golpes/s");
            AddChange(text,"Movimento",a.speed,b.speed,"0.#",ref changes,ref shown," m/s");
            AddChange(text,"Redução de recarga",(1-a.cooldownMultiplier)*100,(1-b.cooldownMultiplier)*100,"0.#",ref changes,ref shown,"%");
            AddChange(text,"Dano elemental",a.elementalDamage*100,b.elementalDamage*100,"0.#",ref changes,ref shown,"%");
            AddChange(text,"Regeneração",a.recovery,b.recovery,"0.#",ref changes,ref shown," vida/s");
            AddChange(text,"Bloqueio frontal",a.block*100,b.block*100,"0.#",ref changes,ref shown,"%");
            if(changes==0)text.AppendLine("Não altera os números da ficha. Confira o padrão de ataque e os efeitos.");
            if(changes>shown)text.AppendLine("+ "+(changes-shown)+" mudanças nos detalhes avançados");
            return text.ToString();
        }
        static void AddChange(StringBuilder text,string label,float before,float after,string format,ref int changes,ref int shown,string unit="")
        {
            if(Mathf.Abs(before-after)<.0001f)return;changes++;if(shown>=4)return;shown++;
            text.AppendLine("<color="+(after>before?"#72D7A0":"#FF998B")+">"+(after>before?"▲ ":"▼ ")+label+": "+before.ToString(format)+unit+" → "+after.ToString(format)+unit+" ("+(after>=before?"+":"−")+Mathf.Abs(after-before).ToString(format)+unit+")</color>");
        }
        public static string CompareBonuses(ProgressionCatalog catalog,ItemInstance selected,ItemInstance reference)
        {
            if(reference==null)return "Nenhum item de referência. Você pode escolher outro item do mesmo slot.";
            var d=catalog.Find(reference.definitionId);if(d==null)return "Referência indisponível.";
            var text=new StringBuilder();text.AppendLine("REFERÊNCIA: "+d.displayName+" · "+RusticHudTheme.RarityName(reference.rarity));
            var a=Bonuses(catalog,selected);var b=Bonuses(catalog,reference);int shown=0;
            for(int i=0;i<a.Length&&shown<3;i++)if(Mathf.Abs(a[i]-b[i])>.0001f){float delta=a[i]-b[i];text.AppendLine(Name((ItemStat)i)+": "+(delta>=0?"+":"−")+Amount((ItemStat)i,Mathf.Abs(delta))+" em relação à referência");shown++;}
            if(shown==0)text.AppendLine("Sem diferença nos bônus passivos. Ataques e efeitos podem ser diferentes.");
            return text.ToString();
        }
        // Item sheet with the attribute system (30/11/2026): name and Forge level, rarity, the piece's main bonus, the 4
        // attributes against their ceilings, the Super, and how it grows. No degrees, cones or "global limits".
        public static string Describe(ProgressionCatalog catalog,ItemInstance item,ItemInstance compare=null)
        {
            if(item==null)return "Nenhum item neste espaço.";var d=catalog.Find(item.definitionId);if(d==null)return "Item não encontrado.";
            var text=new StringBuilder();
            text.Append("<size=17><b>"+d.displayName+"</b></size>");
            if(item.forgeLevel>0)text.Append("  <b><color="+ForgeColor(item.forgeLevel)+">+"+item.forgeLevel+(item.forgeLevel>=ForgeRules.MaxLevel?"  FORJA MÁXIMA":"")+"</color></b>");
            text.AppendLine();
            text.AppendLine("<color="+RarityColor(d,item)+">"+(d.unique?"Única":RusticHudTheme.RarityName(item.rarity))+"</color> · "+PieceName(d)+"  "+BindTag(item));
            text.AppendLine("<color=#f0a35e>Item nível "+Atributos.NivelDoItem(item)+"</color>");
            text.AppendLine();
            if(d.rune){text.AppendLine(!string.IsNullOrEmpty(d.description)?"<color=#e8d9b0>"+d.description+"</color>":"<color=#9fb3b8>Runa: o efeito dela chega numa atualização.</color>");text.AppendLine("<color=#9fb3b8>Encaixe na aba Runas para usar.</color>");text.AppendLine("<color=#7d9095>Desmontar: "+InventoryRules.Cristais(catalog,item)+" cristais de refino</color>");return text.ToString();}
            var other=compare!=null?catalog.Find(compare.definitionId):null;
            float main=Atributos.ValorDoBonus(d,item), mainOther=other!=null?Atributos.ValorDoBonus(other,compare):0;
            var bonus=Atributos.BonusDe(d.slot);
            if(bonus!=Atributos.Bonus.Nenhum)
            {
                text.Append("<b>"+BonusName(bonus)+"  "+BonusValue(bonus,main)+"</b>");
                if(bonus==Atributos.Bonus.Dano&&d.slot==EquipmentSlot.MainHand&&item.forgeLevel>0){float semForja=main/Atributos.Forja(item.forgeLevel);text.Append("  <color=#9fb3b8>("+Mathf.RoundToInt(semForja)+" + "+Mathf.RoundToInt(main-semForja)+" da Forja)</color>");}
                if(other!=null)text.Append(Delta(main-mainOther,bonus==Atributos.Bonus.Dano||bonus==Atributos.Bonus.Armadura||bonus==Atributos.Bonus.Vida?"0":"0.#",bonus==Atributos.Bonus.Dano||bonus==Atributos.Bonus.Armadura||bonus==Atributos.Bonus.Vida?1:100));
                text.AppendLine();
                text.AppendLine();
            }
            text.AppendLine("<color=#9fb3b8>Atributos · qualidade "+Mathf.RoundToInt(Atributos.Qualidade(d,item)*100)+"%</color>");
            for(int i=0;i<Atributos.Quantos;i++)
            {
                var tipo=(Atributos.Tipo)i;int v=Atributos.DoItem(d,item,tipo);
                int teto=Atributos.Teto(d,item,tipo);
                text.Append(AttributeName(tipo)+"  <b>"+v+"</b><color=#7d9095> / "+teto+"</color>");
                if(other!=null)text.Append(Delta(v-Atributos.DoItem(other,compare,tipo),"0",1));
                text.AppendLine();
            }
            string super=MecanicasDeArma.NomeDaSuper(d);
            if(!string.IsNullOrEmpty(super)){text.AppendLine();text.AppendLine("<b><color=#e8b04a>Super · "+super+"</color></b>");}
            text.AppendLine();
            if(d.unique)text.AppendLine("<color=#9fb3b8>Única: os atributos sobem com a Forja, até o máximo no +12.</color>");
            else text.AppendLine("<color=#9fb3b8>Refine no Téo para subir os atributos até +"+Atributos.MaxRefino+".</color>");
            text.AppendLine("<color=#7d9095>Desmontar: "+InventoryRules.Cristais(catalog,item)+" cristais de refino</color>");
            return text.ToString();
        }
        // Negociável = can still be sold to other players; Vinculada = equipped once, stays with you.
        public static string BindTag(ItemInstance item)=>item.vinculada?"<color=#e08a5a>Vinculada</color>":"<color=#72D7A0>Negociável</color>";
        // A piece for sale (Téo's shop): what it will be at the buyer's level, Common. The 4 attributes are rolled at the
        // purchase, so they show as "?" with the range they can fall in.
        public static string ForSale(EquipmentDefinition d, int nivel)
        {
            if (d == null) return "";
            var sample = new ItemInstance { rarity = ItemRarity.Common, nivel = nivel };
            var text = new StringBuilder();
            text.AppendLine("<size=20><b>" + d.displayName + "</b></size>");
            text.AppendLine("<color=#d8d2c4>Comum</color> · " + PieceName(d) + " · <color=#f0a35e>Item nível " + nivel + "</color>");
            text.AppendLine();
            float valor = Atributos.ValorDoBonus(d, sample);
            switch (Atributos.BonusDe(d.slot))
            {
                case Atributos.Bonus.Dano:
                    // weapons roll their damage too (70%..100%): shown like the attributes
                    if (d.slot == EquipmentSlot.MainHand && !d.unique) text.AppendLine("<b>Dano  <color=#e8b04a>?</color></b>   <color=#9fb3b8>(" + Mathf.Max(1, Mathf.RoundToInt(valor * Atributos.SorteioMinimo)) + " a " + Mathf.Max(1, Mathf.RoundToInt(valor)) + " por golpe)</color>");
                    else text.AppendLine("<b>Dano  " + Mathf.Max(1, Mathf.RoundToInt(valor)) + "</b>" + (d.slot == EquipmentSlot.MainHand ? " por golpe" : ""));
                    break;
                case Atributos.Bonus.Armadura: text.AppendLine("<b>Armadura  " + Mathf.Max(1, Mathf.RoundToInt(valor)) + "</b>"); break;
                case Atributos.Bonus.Vida: text.AppendLine("<b>Vida  " + Mathf.Max(1, Mathf.RoundToInt(valor)) + "</b>"); break;
                case Atributos.Bonus.VelocidadeDeAtaque: text.AppendLine("<b>Velocidade de ataque  +" + Mathf.RoundToInt(valor * 100) + "%</b>"); break;
                case Atributos.Bonus.VelocidadeDeMovimento: text.AppendLine("<b>Velocidade  +" + Mathf.RoundToInt(valor * 100) + "%</b>"); break;
                case Atributos.Bonus.Critico: text.AppendLine("<b>Chance de crítico  +" + Mathf.RoundToInt(valor * 100) + "%</b>"); break;
            }
            text.AppendLine();
            for (int i = 0; i < Atributos.Quantos; i++)
            {
                var tipo = (Atributos.Tipo)i;
                int max = Atributos.Teto(d.slot, ItemRarity.Common, tipo, nivel);
                if (max <= 0) continue;
                int min = Mathf.CeilToInt(max * Atributos.SorteioMinimo);
                text.AppendLine(AttributeName(tipo) + "   <b><color=#e8b04a>?</color></b>   <color=#9fb3b8>(" + (min == max ? max.ToString() : min + " a " + max) + ")</color>");
            }
            string super = d.slot == EquipmentSlot.MainHand ? MecanicasDeArma.NomeDaSuper(d) : null;
            if (!string.IsNullOrEmpty(super)) { text.AppendLine(); text.AppendLine("<color=#e8b04a>Super:</color> " + super); }
            text.AppendLine();
            text.Append("<color=#9fb3b8>Os atributos são sorteados na compra.</color>");
            return text.ToString();
        }

        public static string AttributeName(Atributos.Tipo tipo)=>tipo==Atributos.Tipo.Ataque?"Ataque":tipo==Atributos.Tipo.Defesa?"Defesa":tipo==Atributos.Tipo.Agilidade?"Agilidade":"Sorte";
        public static string BonusName(Atributos.Bonus b)=>b==Atributos.Bonus.Dano?"Dano":b==Atributos.Bonus.Armadura?"Armadura":b==Atributos.Bonus.Vida?"Vida":b==Atributos.Bonus.VelocidadeDeAtaque?"Velocidade de ataque":b==Atributos.Bonus.VelocidadeDeMovimento?"Velocidade de movimento":"Chance de crítico";
        public static string BonusValue(Atributos.Bonus b,float v)=>b==Atributos.Bonus.Dano||b==Atributos.Bonus.Armadura||b==Atributos.Bonus.Vida?Mathf.RoundToInt(v).ToString():"+"+(v*100).ToString("0.#")+"%";
        static string Delta(float delta,string format,float scale)
        {
            float shown=delta*scale;if(Mathf.Abs(shown)<.05f)return "";
            return "  <color="+(shown>0?"#7be07b":"#ff7a6e")+">("+(shown>0?"+":"−")+Mathf.Abs(shown).ToString(format)+(scale==100?"%":"")+")</color>";
        }
        // Piece names of today's slots (the Cloak slot is the trousers and the Artifact slot the necklace).
        public static string PieceName(EquipmentDefinition d)=>d.slot==EquipmentSlot.MainHand?"Arma · "+Category(d):d.slot==EquipmentSlot.Head?"Cabeça":d.slot==EquipmentSlot.Armor?"Armadura":d.rune?"Runa":d.slot==EquipmentSlot.Cloak?"Manto":d.slot==EquipmentSlot.Legs?"Calças":d.slot==EquipmentSlot.Hands?"Luvas":d.slot==EquipmentSlot.Feet?"Botas":d.slot==EquipmentSlot.Accessory||d.slot==EquipmentSlot.Ring2?"Anel":d.slot==EquipmentSlot.Artifact?"Colar":"Mão secundária";
        // Colour of the Forge level by band: iron, green, blue, purple, gold.
        public static string ForgeColor(int level)=>level>=12?"#ffcc4d":level>=10?"#b58cff":level>=7?"#62b6ff":level>=4?"#7be07b":"#c9c9c9";
        public static string RarityColor(EquipmentDefinition d,ItemInstance item)=>d.unique?"#ff9a3c":item.rarity==ItemRarity.Legendary?"#ffb347":item.rarity==ItemRarity.Epic?"#c58cff":item.rarity==ItemRarity.Rare?"#62b6ff":item.rarity==ItemRarity.Uncommon?"#7be07b":"#e6e6e6";
    }
}
