using System;
using System.Collections.Generic;
using UnityEngine;
namespace ForjaDasMares
{
    public sealed class ProfileService
    {
        readonly ProgressionCatalog catalog;
        readonly ProfileStore store;
        public PlayerProfile Profile { get; private set; }
        public string Message { get; private set; }
        public event Action Changed;
        public ProfileService(ProgressionCatalog data, ProfileStore persistence,bool grantStarters=true)
        {
            catalog = data; store = persistence; catalog.Validate();
            Profile = store.Load(catalog, out string notice); Message = notice;
            if (Profile == null)
            {
                // Preserve unreadable originals before making a replacement profile.
                if(System.IO.File.Exists(store.Path))
                {
                    string suffix=".preserved-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");System.IO.File.Copy(store.Path,store.Path+suffix);
                    if(System.IO.File.Exists(store.Path+".bak"))System.IO.File.Copy(store.Path+".bak",store.Path+".bak"+suffix);
                }
                Profile = new PlayerProfile(); var random = new System.Random(607);
                if(grantStarters)foreach (var id in catalog.starterItems) Profile.inventory.Add(LootGenerator.Create(catalog, id, ItemRarity.Common, random, 1));
                store.Save(Profile, catalog);
            }
            Profile.starterGranted??=new System.Collections.Generic.List<string>();
            if(grantStarters)EnsureClassStarters();if(!string.IsNullOrEmpty(notice))Message=notice;
        }
        public void EnsureClassStarters()=>GrantStarters(null);
        public void GrantStarterWeapon(string heroId)=>GrantStarters(heroId);
        void GrantStarters(string heroId)
        {
            if(catalog.classStarters==null||catalog.classStarters.Length==0)return;
            Profile.starterGranted??=new System.Collections.Generic.List<string>();
            bool missing=false;foreach(var rule in catalog.classStarters)if((heroId==null||heroId==rule.heroId)&&!Profile.starterGranted.Contains(rule.heroId))missing=true;
            if(!missing)return;
            Transaction(next=>
            {
                next.starterGranted??=new System.Collections.Generic.List<string>();
                foreach(var rule in catalog.classStarters)
                {
                    if((heroId!=null&&heroId!=rule.heroId)||next.starterGranted.Contains(rule.heroId))continue;
                    if(next.inventory.Count+next.deliveries.Count>=510)continue;
                    var item=LootGenerator.Create(catalog,rule.itemId,ItemRarity.Common,new System.Random(607),1);
                    bool space=InventoryRules.BagCount(next)<catalog.inventoryCapacity||string.IsNullOrEmpty(next.Loadout(rule.heroId)?.items[0]);
                    if(space)next.inventory.Add(item);else next.deliveries.Add(item);
                    var set=next.Loadout(rule.heroId);if(set==null){set=new HeroLoadout{heroId=rule.heroId};next.loadouts.Add(set);}
                    if(space&&string.IsNullOrEmpty(set.items[0]))set.items[0]=item.instanceId;
                    next.starterGranted.Add(rule.heroId);
                }
            },"Armas comuns de iniciação disponíveis no perfil.");
        }
        // ---------- Stackable resources (herbs, leather, meat, potions...) ----------
        public int Recurso(string id)
        {
            if (Profile.recursos == null || string.IsNullOrEmpty(id)) return 0;
            foreach (var r in Profile.recursos) if (r != null && r.id == id) return r.amount;
            return 0;
        }
        static void AddResource(PlayerProfile p, string id, int amount)
        {
            p.recursos ??= new System.Collections.Generic.List<ResourceStack>();
            var stack = p.recursos.Find(r => r != null && r.id == id);
            if (stack == null) { stack = new ResourceStack { id = id }; p.recursos.Add(stack); }
            stack.amount = Mathf.Clamp(stack.amount + amount, 0, 9999);
            if (stack.amount == 0) p.recursos.Remove(stack);
        }
        public bool GanharRecurso(string id, int amount, string message)
        {
            if (string.IsNullOrEmpty(id) || amount <= 0) return false;
            return Transaction(next => AddResource(next, id, amount), message);
        }
        // Spends every cost (all or nothing) and gives what was made.
        public bool Trocar((string id, int amount)[] cost, (string id, int amount)[] gain, string message)
        {
            foreach (var c in cost) if (Recurso(c.id) < c.amount) { Message = "Faltam materiais."; return false; }
            return Transaction(next => { foreach (var c in cost) AddResource(next, c.id, -c.amount); foreach (var g in gain) AddResource(next, g.id, g.amount); }, message);
        }
        public bool GastarRecurso(string id, int amount, string message) => Trocar(new[] { (id, amount) }, new (string, int)[0], message);

        bool Transaction(Action<PlayerProfile> mutate, string message)
        {
            var next = ProfileSerialization.Clone(Profile);
            try { mutate(next); AcompanharUnicas(next); store.Save(next, catalog); }
            catch (Exception error) { Message = "Não foi possível salvar: " + error.Message; return false; }
            Profile = next; Message = message; Changed?.Invoke(); return true;
        }
        // Únicas follow the hero's level, always (02/12/2026): they never get old; a lucky early one stays the best.
        void AcompanharUnicas(PlayerProfile p)
        {
            int nivel = ProgressionStats.Level(p.experience, catalog.maximumLevel);
            foreach (var item in p.inventory) { var d = item != null ? catalog.Find(item.definitionId) : null; if (d != null && d.unique) item.nivel = nivel; }
        }
        public bool MarkCampaignClear(int level)
        {if(level<0||level>23)return false;uint bit=1u<<level;if((Profile.campaignCleared&bit)!=0)return true;return Transaction(next=>next.campaignCleared|=bit,"Fase concluída na campanha.");}
        public bool Equip(string heroId, string itemId, EquipmentSlot slot)
        {
            var item = Profile.Item(itemId); if (!ProgressionStats.CanEquip(Profile, catalog, heroId, item, slot, out string reason)) { Message = reason; return false; }
            bool binds = !item.vinculada;
            return Transaction(next =>
            {
                var bound = next.Item(itemId); if (bound != null) bound.vinculada = true;
                var set = next.Loadout(heroId); if (set == null) { set = new HeroLoadout { heroId = heroId }; next.loadouts.Add(set); }
                if (set.items == null || set.items.Length < EquipmentSlots.Count) { var grown = set.items ?? new string[0]; Array.Resize(ref grown, EquipmentSlots.Count); set.items = grown; }
                set.items[(int)slot] = itemId;
                if (slot == EquipmentSlot.MainHand)
                {
                    var secondary = next.Item(set.items[1]); if (secondary != null && !ProgressionStats.CanEquip(next, catalog, heroId, secondary, EquipmentSlot.OffHand, out _)) set.items[1] = null;
                }
            }, binds ? "Item equipado. Agora ele está vinculado a você." : "Item equipado.");
        }
        public bool Unequip(string heroId, EquipmentSlot slot)
        {
            if (!Enum.IsDefined(typeof(EquipmentSlot),slot)||Profile.Loadout(heroId) == null) return false;
            var current=Profile.Loadout(heroId);
            if(string.IsNullOrEmpty(current.items[(int)slot])){Message="Este slot já está vazio.";return false;}
            int released=0;for(int i=0;i<EquipmentSlots.Count;i++)if(i==(int)slot||slot==EquipmentSlot.MainHand&&i==1)
                if(!string.IsNullOrEmpty(current.items[i])&&Profile.inventory.Exists(x=>x.instanceId==current.items[i]))released++;
            bool overflow=InventoryRules.BagCount(Profile)+released>catalog.inventoryCapacity;
            return Transaction(next =>
            {
                var set=next.Loadout(heroId);
                // Remove loadout references first; capacity counts only loose items.
                var primary=next.Item(set.items[(int)slot]);
                var secondary=slot==EquipmentSlot.MainHand?next.Item(set.items[1]):null;
                set.items[(int)slot]=null;if(slot==EquipmentSlot.MainHand)set.items[1]=null;
                // Move existing instances, never clone them or turn temporary loot into
                // permanent rewards. Expedition items keep their original lifecycle.
                foreach(var item in new[]{primary,secondary})
                    if(item!=null&&!InventoryRules.Equipped(next,item.instanceId)
                        &&InventoryRules.BagCount(next)>catalog.inventoryCapacity
                        &&next.inventory.Remove(item))next.deliveries.Add(item);
            }, overflow?"Item desequipado. Mochila cheia: a peça excedente foi guardada em ENTREGAS.":"Item desequipado. Consulte a mochila ou o saque atual.");
        }
        public bool Discard(string itemId, bool confirmed)
        {
            // Recycling = dismantling (02/12/2026): any item becomes refine crystals (Atributos.CristaisDoItem).
            if (!confirmed) { Message = "Confirme o descarte."; return false; }
            if (Profile.Item(itemId) == null) return false;
            // 08/12/2026 (Fabricio): you always keep at least one piece of each kind you already have. The last weapon,
            // the last armour, the last ring... can't be recycled until you get another one of that kind.
            var esta = catalog.Find(Profile.Item(itemId).definitionId);
            if (esta != null)
            {
                int mesmoTipo = 0;
                foreach (var outro in Profile.inventory)
                {
                    var d = catalog.Find(outro.definitionId);
                    if (d != null && d.slot == esta.slot) mesmoTipo++;
                }
                if (mesmoTipo <= 1) { Message = "É a sua única peça desse tipo: consiga outra antes de reciclar esta."; return false; }
            }
            foreach (var set in Profile.loadouts) foreach (var id in set.items) if (id == itemId) { Message = "Desequipe de todos os heróis antes de descartar."; return false; }
            return Transaction(next => {next.inventory.RemoveAll(item => item.instanceId == itemId);next.expedition?.items.RemoveAll(item=>item.instanceId==itemId);next.cristais=Mathf.Min(99999999,next.cristais+Atributos.CristaisDoItem(catalog.Find(Profile.Item(itemId).definitionId),Profile.Item(itemId)));}, "Peça desmontada: +"+Atributos.CristaisDoItem(catalog.Find(Profile.Item(itemId).definitionId),Profile.Item(itemId))+" cristais de refino.");
        }
        public bool BuyCommonEquipment(string definitionId,int price)
        {
            var definition=catalog.Find(definitionId);
            if(definition==null||price<=0)return false;
            if(Profile.expedition!=null){Message="Finalize a expedição antes de comprar.";return false;}
            if(Profile.coins<price){Message="Ouro insuficiente.";return false;}
            if(InventoryRules.BagCount(Profile)>=catalog.inventoryCapacity){Message="Mochila cheia.";return false;}
            return Transaction(next=>
            {
                next.inventory.Add(LootGenerator.Create(catalog,definitionId,ItemRarity.Common,new System.Random(),NivelDoHeroi));
                next.coins-=price;
            },definition.displayName+" foi para a mochila.");
        }
        // Entrega gratuita de um item para testes manuais (usada só em builds de desenvolvimento/Editor).
        // Não entrega uma segunda cópia se o perfil já tiver o item.
        public bool GrantTestEquipment(string definitionId,ItemRarity rarity)
        {
            var definition=catalog.Find(definitionId);
            if(definition==null){Message="Item de teste não encontrado no catálogo.";return false;}
            if(Profile.inventory.Exists(item=>item.definitionId==definitionId)){Message="Você já tem "+definition.displayName+". Abra a mochila (I) para equipar.";return false;}
            if(Profile.expedition!=null){Message="Finalize a expedição antes de pegar o item.";return false;}
            if(InventoryRules.BagCount(Profile)>=catalog.inventoryCapacity){Message="Mochila cheia.";return false;}
            return Transaction(next=>next.inventory.Add(LootGenerator.Create(catalog,definitionId,rarity,new System.Random(),NivelDoHeroi)),
                definition.displayName+" foi para a mochila. Abra com I para equipar.");
        }
        // ---- Forja (melhoria de armas). Quando houver servidor, o sorteio passa a ser feito lá (Autoridade). ----
        public float LastForgeRoll { get; private set; } = -1f;
        public float LastForgeChance { get; private set; }
        public int ForgeStoneCount(int level) =>
            level >= 1 && level <= ForgeRules.StoneLevels && Profile.forgeStones != null && Profile.forgeStones.Length >= level ? Profile.forgeStones[level - 1] : 0;
        public bool Forge(string instanceId, int stoneLevel, int stoneCount, bool useLuck, bool useSeal, out bool success)
        {
            success = false;
            if (Profile.expedition != null) { Message = "Finalize a expedição antes de usar a Forja."; return false; }
            var item = Profile.inventory.Find(x => x.instanceId == instanceId);
            var definition = item != null ? catalog.Find(item.definitionId) : null;
            if (definition == null || !Atributos.UsaForja(definition.slot)) { Message = "Escolha uma arma, cabeça, armadura, luvas ou botas para forjar."; return false; }
            int level = item.forgeLevel;
            if (level >= ForgeRules.MaxLevel) { Message = definition.displayName + " já está no nível máximo (+12)."; return false; }
            stoneCount = Mathf.Clamp(stoneCount, 1, ForgeRules.MaxStonesPerTry);
            if (ForgeStoneCount(stoneLevel) < stoneCount) { Message = "Você não tem pedras Nv" + stoneLevel + " suficientes."; return false; }
            if (useLuck && Profile.luckCharms <= 0) { Message = "Você não tem Amuleto da Sorte."; return false; }
            float chance = ForgeRules.Chance(level, stoneLevel, stoneCount, useLuck, item.sorteDaForja);
            bool stores = ForgeRules.StoresLuck(level, stoneLevel);
            if (chance <= 0f) { Message = "Pedras Nv" + stoneLevel + " são fracas demais para chegar ao +" + (level + 1) + "."; return false; }
            int pay = ForgeRules.Cost(level, Atributos.NivelDoItem(item));
            if (Profile.coins < pay) { Message = "Falta ouro: o Téo cobra " + pay + " por esta tentativa."; return false; }
            // Pure luck: one random number from 0 to 100, compared with the chance shown on screen. Nothing forces a result.
            float roll = Autoridade.Rolar100();
            LastForgeRoll = roll; LastForgeChance = chance;
            bool won = roll < chance;
            bool drops = !won && ForgeRules.DropsOnFailure(level);
            bool sealUsed = drops && useSeal && Profile.protectionSeals > 0;
            string name = definition.displayName;
            var evolved = won && definition.evolvesInto != null && definition.evolveAtForge > 0 && level + 1 >= definition.evolveAtForge && catalog.Find(definition.evolvesInto.itemId) != null ? definition.evolvesInto : null;
            string message = evolved != null ? "SUCESSO! +" + (level + 1) + " · A ARMA EVOLUIU: " + evolved.displayName + "!"
                : won ? "SUCESSO! " + name + " agora está +" + (level + 1) + "."
                : drops && !sealUsed ? "Falhou. " + name + " caiu para +" + ForgeRules.AfterFailure(level) + "."
                : sealUsed ? "Falhou, mas o Selo protegeu: " + name + " continua +" + level + "."
                : "Falhou. " + name + " continua +" + level + ". As pedras foram gastas.";
            if (!won && stores && item.sorteDaForja < ForgeRules.MaxStoredLuck) message += " Sorte acumulada: +" + (item.sorteDaForja + 1) + "%.";
            int count = stoneCount;
            bool saved = Transaction(next =>
            {
                next.forgeStones[stoneLevel - 1] -= count;
                next.coins -= pay;
                if (useLuck) next.luckCharms--;
                if (sealUsed) next.protectionSeals--;
                var target = next.inventory.Find(x => x.instanceId == instanceId);
                if (won) { target.forgeLevel = level + 1; target.sorteDaForja = 0; }
                else if (stores) target.sorteDaForja = Mathf.Min(ForgeRules.MaxStoredLuck, target.sorteDaForja + 1);
                if (evolved != null) target.definitionId = evolved.itemId;
                else if (drops && !sealUsed) { target.forgeLevel = ForgeRules.AfterFailure(level); target.definitionId = VersaoDoNivel(target.definitionId, target.forgeLevel); } // 09/12: falling below +8 brings back the first look
            }, message);
            success = saved && won;
            return saved;
        }
        // The hero's level (items bought or granted get it as their item level).
        public int NivelDoHeroi => ProgressionStats.Level(Profile.experience, catalog.maximumLevel);

        // ---- Forge transfer (Fabricio, 30/11: "não tenho pedras para upar todas as armas") ----
        // Moves the Forge level of one piece to another of the same kind (weapon to weapon, boots to boots...): the
        // new one gets the level (and the stored luck), the old one goes back to +0. Costs gold, never fails.
        // Únicas too (Fabricio, 30/11): only the level moves; a weapon whose look changes with the level (Bumerangue
        // Nv 1/2/3) takes the look of its new level, and the one that goes back to +0 its first look. A bound piece binds
        // the one that receives.
        public static int CustoDaTransferencia(ItemInstance from) => from == null ? 0 : Atributos.Ouro(30f * from.forgeLevel * from.forgeLevel, Atributos.NivelDoItem(from));
        public string MotivoSemTransferencia(string fromId, string toId)
        {
            if (Profile.expedition != null) return "Finalize a expedição antes de usar a Forja.";
            var a = Profile.inventory.Find(x => x.instanceId == fromId); var b = Profile.inventory.Find(x => x.instanceId == toId);
            if (a == null) return "Coloque à esquerda a peça forjada que vai passar o nível.";
            var da = catalog.Find(a.definitionId);
            if (da == null || !Atributos.UsaForja(da.slot)) return "Essa peça não usa a Forja.";
            bool refinada = false; for (int i = 0; i < Atributos.Quantos; i++) if (Atributos.Refino(a, (Atributos.Tipo)i) > 0 || Atributos.BarraDoRefino(a, (Atributos.Tipo)i) > 0) refinada = true;
            if (a.forgeLevel <= 0 && !refinada) return da.displayName + " não tem Forja nem refino para passar.";
            if (b == null) return "Agora coloque à direita a peça que vai receber o +" + a.forgeLevel + ".";
            var db = catalog.Find(b.definitionId);
            if (a == b) return "Escolha duas peças diferentes.";
            if (db == null || db.slot != da.slot) return "Só passa para uma peça do mesmo tipo (" + ItemDescriptionsTipo(da) + ").";
            if (Profile.coins < CustoDaTransferencia(a)) return "Falta ouro: custa " + CustoDaTransferencia(a) + ".";
            return null;
        }
        // The look of a weapon for a Forge level: back to its first version, then forward one step at +8 and at +12.
        string VersaoDoNivel(string definitionId, int nivelDaForja)
        {
            var atual = catalog.Find(definitionId);
            if (atual == null) return definitionId;
            for (int guarda = 0; guarda < 4; guarda++)
            {
                var antes = System.Array.Find(catalog.equipment, x => x != null && x.evolvesInto == atual);
                if (antes == null) break;
                atual = antes;
            }
            for (int passo = 1; passo < ForgeRules.VisualVersion(nivelDaForja) && atual.evolvesInto != null; passo++) atual = atual.evolvesInto;
            return atual.itemId;
        }
        static string ItemDescriptionsTipo(EquipmentDefinition d) => d.slot == EquipmentSlot.MainHand ? "arma" : d.slot == EquipmentSlot.Head ? "cabeça" : d.slot == EquipmentSlot.Armor ? "armadura" : d.slot == EquipmentSlot.Hands ? "luvas" : "botas";
        public bool TransferirForja(string fromId, string toId)
        {
            string motivo = MotivoSemTransferencia(fromId, toId);
            if (motivo != null) { Message = motivo; return false; }
            var a = Profile.inventory.Find(x => x.instanceId == fromId); var db = catalog.Find(Profile.inventory.Find(x => x.instanceId == toId).definitionId);
            int nivel = a.forgeLevel, custo = CustoDaTransferencia(a);
            return Transaction(next =>
            {
                var from = next.inventory.Find(x => x.instanceId == fromId); var to = next.inventory.Find(x => x.instanceId == toId);
                // A swap: nothing is ever lost (Fabricio, 02/12/2026). Forge, its stored luck and the refine change places.
                int nivelDoOutro = to.forgeLevel, sorteDoOutro = to.sorteDaForja;
                to.forgeLevel = nivel; to.sorteDaForja = from.sorteDaForja;
                from.forgeLevel = nivelDoOutro; from.sorteDaForja = sorteDoOutro;
                var refino = to.refino; to.refino = from.refino; from.refino = refino;
                var barra = to.refinoBarra; to.refinoBarra = from.refinoBarra; from.refinoBarra = barra;
                to.definitionId = VersaoDoNivel(to.definitionId, nivel);
                from.definitionId = VersaoDoNivel(from.definitionId, nivelDoOutro);
                if (from.vinculada) to.vinculada = true;
                next.coins -= custo;
            }, "Forja transferida! " + db.displayName + " agora está +" + nivel + ".");
        }

        // Refine (Atributos.Refino, 02/12/2026): pour crystals into one attribute's bar; when it fills, the attribute
        // gets +1 (and the smith is paid). Partial bars stay on the item. Never fails, never goes back.
        public string MotivoSemRefino(string itemId, Atributos.Tipo tipo)
        {
            if (Profile.expedition != null) return "Finalize a expedição antes de refinar.";
            var a = Profile.inventory.Find(x => x.instanceId == itemId);
            var d = a != null ? catalog.Find(a.definitionId) : null;
            if (d == null) return "Escolha uma peça na mochila.";
            if (d.rune) return "Runas não são refinadas.";
            if (Atributos.Teto(d, a, tipo) <= 0) return "Esta peça não tem esse atributo.";
            int n = Atributos.Refino(a, tipo);
            if (n >= Atributos.MaxRefino) return ItemDescriptions.AttributeName(tipo) + " já está no máximo (+" + Atributos.MaxRefino + ").";
            if (Profile.cristais <= 0) return "Sem cristais: desmonte peças para conseguir.";
            int falta = Atributos.CristaisParaRefinar(n) - Atributos.BarraDoRefino(a, tipo);
            if (Profile.cristais >= falta && Profile.coins < Atributos.OuroDoRefino(n, a)) return "Falta ouro: o Téo cobra " + Atributos.OuroDoRefino(n, a) + " para firmar o +" + (n + 1) + ".";
            return null;
        }
        // Returns true when the attribute went up a +.
        public bool Refinar(string itemId, Atributos.Tipo tipo, out bool subiu)
        {
            subiu = false;
            string motivo = MotivoSemRefino(itemId, tipo);
            if (motivo != null) { Message = motivo; return false; }
            var a = Profile.inventory.Find(x => x.instanceId == itemId);
            int i = (int)tipo, n = Atributos.Refino(a, tipo);
            int falta = Atributos.CristaisParaRefinar(n) - Atributos.BarraDoRefino(a, tipo);
            int usa = Mathf.Min(falta, Profile.cristais);
            bool completa = usa >= falta;
            int ouro = completa ? Atributos.OuroDoRefino(n, a) : 0;
            bool ok = Transaction(next =>
            {
                var item = next.inventory.Find(x => x.instanceId == itemId);
                if (item.refino == null || item.refino.Length != Atributos.Quantos) item.refino = new int[Atributos.Quantos];
                if (item.refinoBarra == null || item.refinoBarra.Length != Atributos.Quantos) item.refinoBarra = new int[Atributos.Quantos];
                next.cristais -= usa;
                if (completa) { item.refino[i] = n + 1; item.refinoBarra[i] = 0; next.coins -= ouro; }
                else item.refinoBarra[i] += usa;
            }, completa ? ItemDescriptions.AttributeName(tipo) + " refinado para +" + (n + 1) + "!" : "Cristais colocados: " + (Atributos.BarraDoRefino(a, tipo) + usa) + " / " + Atributos.CristaisParaRefinar(n) + ".");
            subiu = ok && completa;
            return ok;
        }
        // Fusion: 4 stones of one level become 1 stone of the next level.
        public bool FuseStones(int level)
        {
            if (level < 1 || level >= ForgeRules.StoneLevels) { Message = "Pedras Nv" + ForgeRules.StoneLevels + " já são as mais fortes."; return false; }
            if (ForgeStoneCount(level) < ForgeRules.FusionCost) { Message = "Precisa de " + ForgeRules.FusionCost + " pedras Nv" + level + " para a fusão."; return false; }
            return Transaction(next => { next.forgeStones[level - 1] -= ForgeRules.FusionCost; next.forgeStones[level]++; },
                ForgeRules.FusionCost + " pedras Nv" + level + " viraram 1 pedra Nv" + (level + 1) + ".");
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD || FORJA_TESTE // 09/12: the APK "com TESTE" uses these too
        // ---- Test panel (PainelDeTeste): only in the Editor and in test builds, never in the final game. ----
        public bool GrantTestCoins(int amount) => Transaction(next => next.coins = Mathf.Min(100000000, next.coins + Mathf.Max(0, amount)), "TESTE: +" + amount + " ouro.");
        public bool GrantTestLevel()
        {
            int level = ProgressionStats.Level(Profile.experience, catalog.maximumLevel);
            if (level >= catalog.maximumLevel) { Message = "TESTE: já está no nível máximo."; return false; }
            int missing = ProgressionStats.RequiredExperience(level) - ProgressionStats.ExperienceInLevel(Profile.experience, catalog.maximumLevel);
            return Transaction(next => next.experience += missing, "TESTE: subiu para o nível " + (level + 1) + ".");
        }
        // Every equipment of the catalog that is not in the bag yet, while there is room.
        public int GrantTestAllEquipment(Func<EquipmentDefinition, bool> which)
        {
            int count = 0;
            foreach (var item in catalog.equipment)
                if (item != null && which(item) && !LootGenerator.IsHigherLevel(catalog, item) && !Profile.inventory.Exists(i => i.definitionId == item.itemId) && InventoryRules.BagCount(Profile) < catalog.inventoryCapacity)
                    if (Transaction(next => next.inventory.Add(LootGenerator.Create(catalog, item.itemId, item.minimumDropRarity, new System.Random(), NivelDoHeroi)), "")) count++;
            Message = "TESTE: " + count + " itens na mochila" + (InventoryRules.BagCount(Profile) >= catalog.inventoryCapacity ? " (mochila cheia)." : ".");
            return count;
        }
        // Removes from the bag everything that is not equipped (to make room for more tests).
        public bool ClearTestBag() => Transaction(next =>
        {
            var worn = new System.Collections.Generic.HashSet<string>();
            foreach (var set in next.loadouts) if (set?.items != null) foreach (var id in set.items) if (!string.IsNullOrEmpty(id)) worn.Add(id);
            next.inventory.RemoveAll(i => !worn.Contains(i.instanceId));
        }, "TESTE: mochila esvaziada (os equipados ficaram).");
        public bool GrantTestForgeMaterials() => Transaction(next =>
        {
            for (int i = 0; i < next.forgeStones.Length; i++) next.forgeStones[i] += 12;
            next.luckCharms += 3; next.protectionSeals += 3;
        }, "TESTE: +12 pedras de cada nível, 3 Amuletos da Sorte e 3 Selos.");
        // ---- Test panel (03/12/2026): put things straight where we want them, no luck involved ----
        // The hero straight to a level (1..maximum).
        public bool TestNivel(int nivel)
        {
            nivel = Mathf.Clamp(nivel, 1, catalog.maximumLevel);
            int xp = 0; for (int l = 1; l < nivel; l++) xp += ProgressionStats.RequiredExperience(l);
            return Transaction(next => next.experience = xp, "TESTE: nível " + nivel + ".");
        }
        // Changes the items (only the worn ones, or the whole bag): Forge (-1 = keep), rarity (-1 = keep), perfect rolls,
        // refine at +10 everywhere, item level = the hero's level.
        public bool TestAjustarItens(bool soEquipados, int forja, int raridade, bool perfeito, bool refinoMaximo, bool nivelDoHeroi)
        {
            int mexidos = 0;
            bool ok = Transaction(next =>
            {
                int nivel = ProgressionStats.Level(next.experience, catalog.maximumLevel);
                var worn = new System.Collections.Generic.HashSet<string>();
                foreach (var set in next.loadouts) if (set?.items != null) foreach (var id in set.items) if (!string.IsNullOrEmpty(id)) worn.Add(id);
                foreach (var it in next.inventory)
                {
                    if (soEquipados && !worn.Contains(it.instanceId)) continue;
                    var def = catalog.Find(it.definitionId); if (def == null) continue;
                    mexidos++;
                    // 09/12/2026: a weapon with versions (Bumerangue do Coração Nv 1/2/3) takes the version of its new level, like in the Forge
                    if (forja >= 0) { it.forgeLevel = Mathf.Clamp(forja, 0, ForgeRules.MaxLevel); it.definitionId = VersaoDoNivel(it.definitionId, it.forgeLevel); }
                    if (raridade >= 0 && !def.unique) it.rarity = (ItemRarity)Mathf.Clamp(raridade, 0, 4);
                    if (nivelDoHeroi) it.nivel = nivel;
                    if (perfeito && !def.unique)
                    {
                        for (int i = 0; i < 4; i++) Atributos.Definir(it, (Atributos.Tipo)i, Atributos.Teto(def, it.rarity, (Atributos.Tipo)i, Atributos.NivelDoItem(it)));
                        if (def.slot == EquipmentSlot.MainHand) it.danoSorteado = 1;
                        it.atributos = true;
                    }
                    if (refinoMaximo) { it.refino = new[] { Atributos.MaxRefino, Atributos.MaxRefino, Atributos.MaxRefino, Atributos.MaxRefino }; it.refinoBarra = new int[4]; }
                }
            }, "");
            Message = ok ? "TESTE: " + mexidos + (soEquipados ? " itens equipados" : " itens") + " ajustados." : Message;
            return ok;
        }
        public bool TestCristais(int quantos) => Transaction(next => next.cristais += Mathf.Max(0, quantos), "TESTE: +" + quantos + " cristais de refino.");
        public bool TestDevolverTalentos(string heroId) => Transaction(next => next.talents?.RemoveAll(x => x.heroId == heroId), "TESTE: pontos de talento devolvidos (de graça).");
#endif
        public bool ClaimDelivery(string id)
        {
            if (InventoryRules.BagCount(Profile) >= catalog.inventoryCapacity) { Message = "Inventário cheio. Libere um espaço."; return false; }
            if (!Profile.deliveries.Exists(item => item.instanceId == id)) return false;
            return Transaction(next => { var item = next.deliveries.Find(value => value.instanceId == id); next.deliveries.Remove(item); next.inventory.Add(item); }, "Entrega recebida.");
        }
        public bool ClaimAllDeliveries()
        {
            int count=Mathf.Min(Mathf.Max(0,catalog.inventoryCapacity-InventoryRules.BagCount(Profile)),Profile.deliveries.Count);
            if(Profile.deliveries.Count==0){Message="Nenhuma entrega para receber.";return false;}
            if(count==0){Message="Mochila cheia. Libere espaço para receber as entregas.";return false;}
            int remaining=Profile.deliveries.Count-count;
            return Transaction(next=>
            {
                var received=next.deliveries.GetRange(0,count);
                next.deliveries.RemoveRange(0,count);next.inventory.AddRange(received);
            },(count==1?"Recebido 1 item na mochila. ":"Recebidos "+count+" itens na mochila. ")+(remaining==0?"Todas as entregas foram recebidas.":remaining==1?"1 entrega continua guardada por falta de espaço.":remaining+" entregas continuam guardadas por falta de espaço."));
        }
        // The old attribute talents are closed (03/12/2026): the points go to the talent tree (EscolherTalento).
        public bool SpendTalent(string heroId,TalentId id){Message="Os talentos agora mudam as habilidades: escolha na árvore.";return false;}
        // Buys one talent of the tree (ArvoreDeTalentos): points from the level, rules of the tree checked here.
        public bool EscolherTalento(string heroId,string talentoId)
        {
            if(catalog.Hero(heroId)==null)return false;
            var t=ArvoreDeTalentos.Find(talentoId);
            string motivo=ArvoreDeTalentos.MotivoSem(HeroTalents.Escolhas(Profile,heroId),talentoId,HeroTalents.Available(Profile,heroId,catalog));
            if(motivo!=null){Message=motivo;return false;}
            return Transaction(next=>{next.talents??=new System.Collections.Generic.List<HeroTalentAllocation>();var set=HeroTalents.Allocation(next,heroId);if(set==null){set=new HeroTalentAllocation{heroId=heroId};next.talents.Add(set);}set.escolhas??=new System.Collections.Generic.List<string>();set.escolhas.Add(talentoId);},"Talento aprendido: "+t.nome);
        }
        public bool ResetTalents(string heroId,bool confirmed)
        {
            if(catalog.Hero(heroId)==null)return false;int cost=HeroTalents.ResetCost(Profile,heroId,catalog);if(!confirmed||cost<=0||Profile.coins<cost){Message="Confirme a redistribuição e tenha "+cost+" ouro.";return false;}
            return Transaction(next=>{next.coins-=cost;next.talents.RemoveAll(x=>x.heroId==heroId);},"Pontos devolvidos. Custo: "+cost+" ouro.");
        }
        // Rune items (relics, charms and the belt, 30/11/2026): set in the 4 sockets of the Runas tab, they work at once.
        public const int EncaixesDeRuna = 4;
        // The belt is the collection rune: gold that drops near you flies to you.
        public const string CintoDeColeta = "item-cinto-do-aventureiro";
        public const float AlcanceDaColeta = 4.5f;
        public bool RunaEncaixada(string definitionId)
        {
            if (Profile.runas == null) return false;
            foreach (var id in Profile.runas) { var item = Profile.Item(id); if (item != null && item.definitionId == definitionId) return true; }
            return false;
        }
        public bool TemCinto => Profile.inventory.Exists(x => x.definitionId == CintoDeColeta);
        public bool EquiparRuna(string id)
        {
            var item = Profile.Item(id); var d = item != null ? catalog.Find(item.definitionId) : null;
            if (d == null || !d.rune) { Message = "Isto não é uma runa."; return false; }
            if (Profile.runas != null && Profile.runas.Contains(id)) return TirarRuna(id);
            if (Profile.runas != null && Profile.runas.Count >= EncaixesDeRuna) { Message = "Os encaixes de runa estão cheios. Tire uma antes."; return false; }
            return Transaction(next => { next.runas ??= new List<string>(); next.runas.Add(id); var bound = next.Item(id); if (bound != null) bound.vinculada = true; }, d.displayName + " encaixada.");
        }
        public bool TirarRuna(string id) => Transaction(next => next.runas?.Remove(id), "Runa guardada na coleção.");

        public bool ClaimCatacombCards(int first, int second)
        {
            if (!ValidCatacombReward(first) || !ValidCatacombReward(second)) return false;
            return Transaction(next => { AddCatacombReward(next,first); AddCatacombReward(next,second); }, "Prêmios das Catacumbas recebidos.");
        }

        static bool ValidCatacombReward(int reward) => reward == -1 || reward == -2 || (reward > 0 && reward <= 1000);
        // Card -1 = the belt (collection rune), once; a second one becomes 60 gold. Card -2 = a Nv1 forge stone.
        void AddCatacombReward(PlayerProfile profile,int reward)
        {
            bool belt = reward == -1 && !profile.inventory.Exists(x => x.definitionId == CintoDeColeta) && catalog.Find(CintoDeColeta) != null && InventoryRules.BagCount(profile) < catalog.inventoryCapacity;
            if (belt) profile.inventory.Add(LootGenerator.Create(catalog, CintoDeColeta, ItemRarity.Common, new System.Random(), 1));
            else if (reward == -2) profile.forgeStones[0] = Mathf.Clamp(profile.forgeStones[0],0,999998) + 1;
            else profile.coins = Mathf.Min(100000000,profile.coins+(reward == -1 ? 60 : reward));
        }

        public bool ClaimCatacombCard(int reward)
        {
            if (reward == -1)
            {
                if (TemCinto || catalog.Find(CintoDeColeta) == null || InventoryRules.BagCount(Profile) >= catalog.inventoryCapacity) return CollectRegionalGold(60);
                return Transaction(next => AddCatacombReward(next, -1), "Cinto do Aventureiro recebido: é a runa de coleta. Encaixe na aba Runas.");
            }
            if (reward == -2)
                return Transaction(next => next.forgeStones[0] = Mathf.Clamp(next.forgeStones[0],0,999998) + 1,
                    "Pedra da Forja Nv1 recebida. Use na Forja do Téo.");
            return CollectRegionalGold(reward);
        }

        // XP of a map enemy: all of it at your level or above, −20% per level below, nothing more than 5 below
        // (Atributos.FatorDeXp). When there is a server, every player who hurt the enemy gets his own (02/12/2026).
        // fator: 10/12/2026 (multiplayer) a group member far from the kill gets a part of it; 11/12: the group bonus
        // (+33% per ally near, up to 2x) comes in here too.
        public bool GrantRegionalEnemyExperience(int nivelDoInimigo, float fator = 1)
        {
            int amount = Mathf.RoundToInt(catalog.enemy.experience * Atributos.FatorDeXp(nivelDoInimigo, NivelDoHeroi) * Mathf.Clamp(fator, 0, 3));
            if (amount <= 0 || Profile.experience >= 1000000) return false;
            return Transaction(next => next.experience = Mathf.Min(1000000, next.experience + amount),
                "+" + amount + " XP por inimigo derrotado.");
        }

        // A Forge stone picked up from the ground (enemy drop).
        public bool GanharPedra(int nivel)
        {
            if (nivel < 1 || nivel > ForgeRules.StoneLevels) return false;
            return Transaction(next => next.forgeStones[nivel - 1] = Mathf.Clamp(next.forgeStones[nivel - 1], 0, 999998) + 1,
                "Pedra da Forja Nv" + nivel + " recebida.");
        }
        // ---- Correio and Leilão (10/12/2026): items that leave for / arrive from the server ----
        public bool CabeNaMochila => InventoryRules.BagCount(Profile) < catalog.inventoryCapacity;
        // Why this item can't go to another player (null = it can).
        public string MotivoSemNegociar(string itemId)
        {
            var it = Profile.Item(itemId);
            if (it == null || !Profile.inventory.Contains(it)) return "Item não encontrado na mochila.";
            if (it.vinculada) return "Item vinculado: depois de equipado ele não pode mais ser negociado.";
            foreach (var set in Profile.loadouts) foreach (var id in set.items) if (id == itemId) return "Desequipe antes de enviar.";
            if (Profile.runas != null && Profile.runas.Contains(itemId)) return "Tire das runas antes de enviar.";
            return null;
        }
        public bool EntregarAoServidor(string itemId)
        {
            var motivo = MotivoSemNegociar(itemId); if (motivo != null) { Message = motivo; return false; }
            var d = catalog.Find(Profile.Item(itemId).definitionId);
            return Transaction(next => next.inventory.RemoveAll(x => x.instanceId == itemId), (d != null ? d.displayName : "Item") + " saiu da mochila.");
        }
        public bool ReceberDoServidor(ItemInstance item)
        {
            var d = item != null ? catalog.Find(item.definitionId) : null;
            if (d == null || Profile.Item(item.instanceId) != null) { Message = "Item desconhecido."; return false; }
            return Transaction(next => next.inventory.Add(item), d.displayName + " chegou na mochila.");
        }

        // An item picked up from the ground (enemy drop).
        public bool GanharItem(ItemInstance item)
        {
            var d = item != null ? catalog.Find(item.definitionId) : null;
            if (d == null || Profile.Item(item.instanceId) != null) return false;
            if (InventoryRules.BagCount(Profile) >= catalog.inventoryCapacity) { Message = "Mochila cheia. Libere espaço para pegar " + d.displayName + "."; return false; }
            return Transaction(next => next.inventory.Add(item), d.displayName + " (" + RusticHudTheme.RarityName(item.rarity) + ") foi para a mochila.");
        }

        public bool CollectRegionalGold(int amount)
        {
            if (amount <= 0 || amount > 1000) return false;
            return Transaction(next => next.coins = Mathf.Min(100000000, next.coins + amount), "+" + amount + " ouro coletado.");
        }

        public bool SetOptions(float volume, bool companion, bool largeText) => Transaction(next => next.options = new LocalOptions { volume = Mathf.Clamp01(volume), companionEnabled = companion, largeText = largeText }, "Opções salvas.");
        public bool BeginExpedition(string heroId, string location)
        {
            if (catalog.Hero(heroId) == null || string.IsNullOrWhiteSpace(location)) return false;
            if (Profile.expedition != null && !FinishExpedition(Profile.expedition.runId, false, "Abandono")) return false;
            if (Profile.inventory.Count + Profile.deliveries.Count > 512 - catalog.expeditionCapacity) { Message = "Estoque de entregas cheio. Receba e libere itens antes de partir."; return false; }
            return Transaction(next => next.expedition = new ExpeditionData { runId = Guid.NewGuid().ToString("N"), heroId = heroId, location = location }, "Expedição iniciada.");
        }
        public bool Grant(string runId, string eventId, RewardRule rule, int seed)
        {
            if (!catalog.IsRewardRule(rule)) return false;
            var run = Profile.expedition;
            if (run == null || run.runId != runId || run.events.Contains(eventId) || string.IsNullOrWhiteSpace(eventId) || eventId.Length > 128 || run.events.Count >= 2048) return false;
            string discovery="discovery:"+run.heroId;
            if(rule==catalog.firstVictory&&Profile.starterGranted.Contains(discovery))return Transaction(next=>next.expedition.events.Add(eventId),"Encontro concluído.");
            var loot = LootGenerator.RewardItems(catalog, rule, new System.Random(seed),Profile.expedition.heroId);
            int capacity = rule == catalog.boss || rule == catalog.completion ? catalog.expeditionCapacity : rule==catalog.exploration?catalog.expeditionCapacity-1:catalog.expeditionCapacity - 3;
            if ((rule == catalog.enemy||rule==catalog.veteranEnemy||rule==catalog.challengeEnemy||rule==catalog.summonedEnemy||rule==catalog.supplies||rule==catalog.miniboss) && loot.Count + run.items.Count > capacity) loot.Clear();
            if (loot.Count>0&&loot.Count + run.items.Count > capacity || Profile.inventory.Count + Profile.deliveries.Count + run.items.Count + loot.Count > 512) { Message = "Espaço de saque cheio; libere espaço antes de abrir outro baú."; return false; }
            return Transaction(next => { var current = next.expedition; current.events.Add(eventId); current.coins += rule.coins; current.experience += rule.experience;if(rule.instantCurrency){next.experience=Mathf.Min(1000000,next.experience+rule.experience);next.coins=Mathf.Min(100000000,next.coins+rule.coins);current.bankedExperience+=rule.experience;current.bankedCoins+=rule.coins;} current.items.AddRange(loot);if(rule==catalog.firstVictory)next.starterGranted.Add(discovery); }, rule==catalog.firstVictory?"Primeira arma encontrada. Consulte SAQUE ATUAL no personagem.":"Recompensas recebidas.");
        }
        public bool FinishExpedition(string runId, bool victory, string outcome)
        {
            if (Profile.expedition == null || Profile.expedition.runId != runId || Profile.completedRuns.Contains(runId)) return false;
            return Transaction(next =>
            {
                var run = next.expedition; int xp=run.bankedExperience+(victory?run.experience-run.bankedExperience:(run.experience-run.bankedExperience)/2),coins=run.bankedCoins+(victory?run.coins-run.bankedCoins:(run.coins-run.bankedCoins)/2);
                next.experience = Mathf.Min(1000000, next.experience + xp-run.bankedExperience); next.coins = Mathf.Min(100000000, next.coins + coins-run.bankedCoins);
                foreach (var item in run.items)
                {
                    if(InventoryRules.Equipped(next,item.instanceId)||InventoryRules.BagCount(next)<catalog.inventoryCapacity)next.inventory.Add(item);
                    else next.deliveries.Add(item);
                }
                if (xp > 0 || coins > 0 || run.items.Count > 0 || outcome != "Abandono" && outcome != "Aplicação interrompida")
                    next.lastResult = new ExpeditionResult { runId = run.runId, location = run.location, outcome = outcome, experience = xp, coins = coins, items = run.items };
                next.completedRuns.Add(run.runId); if (next.completedRuns.Count > 256) next.completedRuns.RemoveAt(0); next.expedition = null;
            }, victory ? "Vitória! Recompensas salvas." : "Expedição encerrada. Consulte os valores guardados no resultado.");
        }
        static bool Equipped(PlayerProfile profile,string id)
        {foreach(var set in profile.loadouts)foreach(var equipped in set.items)if(equipped==id)return true;return false;}
    }
}
