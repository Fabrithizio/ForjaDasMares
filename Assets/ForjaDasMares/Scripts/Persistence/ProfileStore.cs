using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using UnityEngine;
namespace ForjaDasMares
{
    // This local checksum detects corruption; it does not authenticate an online economy.
    public sealed class ProfileStore
    {
        [Serializable] sealed class Envelope { public int version = 2; public bool hasExpedition, hasLastResult; public string payload, checksum; }
        public string Path { get; }
        public ProfileStore(string path) { Path = System.IO.Path.GetFullPath(path); }
        static string Hash(string value) { using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", ""); }
        static string EnvelopeHash(Envelope value) => Hash(value.version == 1 ? value.payload : "2|" + value.hasExpedition + "|" + value.hasLastResult + "|" + value.payload);
        public PlayerProfile Load(ProgressionCatalog catalog, out string notice)
        {
            notice = ""; if (!File.Exists(Path) && !File.Exists(Path + ".bak")) return null;
            Exception first = null;
            foreach (string path in new[] { Path, Path + ".bak" })
            {
                if (!File.Exists(path)) continue;
                try
                {
                    var envelope = JsonUtility.FromJson<Envelope>(File.ReadAllText(path, Encoding.UTF8));
                    if (envelope == null || envelope.version < 1 || envelope.version > 2 || envelope.payload == null || EnvelopeHash(envelope) != envelope.checksum) throw new InvalidDataException("Checksum inválido.");
                    var profile = JsonUtility.FromJson<PlayerProfile>(envelope.payload);
                    if (profile == null || profile.version < 1 || profile.version > 2) throw new InvalidDataException("Versão de salvamento não suportada.");
                    if (envelope.version == 1) ProfileSerialization.NormalizeLegacyNulls(profile);
                    else { if (!envelope.hasExpedition) profile.expedition = null; if (!envelope.hasLastResult) profile.lastResult = null; }
                    if (profile.version == 1) { profile.version = 2; profile.deliveries ??= new List<ItemInstance>(); profile.completedRuns ??= new List<string>(); profile.options ??= new LocalOptions(); }
                    foreach(var set in profile.loadouts??new List<HeroLoadout>())if(set!=null&&set.items!=null&&set.items.Length<EquipmentSlots.Count){var grown=set.items;Array.Resize(ref grown,EquipmentSlots.Count);set.items=grown;}
                    int retired = RemoveRetired(profile, catalog);
                    RollAttributes(profile, catalog);
                    // Rune sockets: only runes that are still in the bag, at most the number of sockets.
                    profile.runas ??= new List<string>();
                    profile.runas.RemoveAll(id => { var item = profile.Item(id); var d = item != null ? catalog.Find(item.definitionId) : null; return d == null || !d.rune; });
                    if (profile.runas.Count > ProfileService.EncaixesDeRuna) profile.runas.RemoveRange(ProfileService.EncaixesDeRuna, profile.runas.Count - ProfileService.EncaixesDeRuna);
                    // Old saves: whatever is already equipped or socketed counts as used, so it's Vinculada.
                    foreach (var id in profile.runas) { var item = profile.Item(id); if (item != null) item.vinculada = true; }
                    foreach (var set in profile.loadouts ?? new List<HeroLoadout>()) if (set?.items != null) foreach (var id in set.items) { var item = profile.Item(id); if (item != null) item.vinculada = true; }
                    if (retired > 0) notice = retired + (retired == 1 ? " item antigo saiu do jogo e foi retirado da mochila." : " itens antigos saíram do jogo e foram retirados da mochila.");
                    if(catalog.normalizeLegacyLoadouts&&NormalizeLoadouts(profile,catalog))notice="Equipamento antigo incompatível foi desequipado; os itens continuam na mochila.";
                    Validate(profile, catalog);
                    if (path != Path) notice = "Salvamento recuperado do backup.";
                    return profile;
                }
                catch (Exception error) { first ??= error; }
            }
            // Preserve damaged files for manual recovery instead of silently overwriting them.
            throw new InvalidDataException("Não foi possível carregar o perfil ou backup. Arquivos preservados em " + Path, first);
        }
        public void Save(PlayerProfile profile, ProgressionCatalog catalog)
        {
            Validate(profile, catalog); string payload = JsonUtility.ToJson(profile);
            var envelope = new Envelope { payload = payload, hasExpedition = profile.expedition != null, hasLastResult = profile.lastResult != null }; envelope.checksum = EnvelopeHash(envelope);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)); string temporary = Path + ".tmp";
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(envelope, true));
            using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None)) { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
            if (File.Exists(Path)) File.Replace(temporary, Path, Path + ".bak"); else File.Move(temporary, Path);
            try { Salvou?.Invoke(Path, Encoding.UTF8.GetString(bytes)); } catch (Exception e) { Debug.LogWarning("SAVE: aviso de salvamento falhou: " + e.Message); }
        }
        // 11/12/2026: every save that reached the disk (path, the file's text): a copy goes to the server (MochilaNaNuvem).
        public static event Action<string, string> Salvou;
        // Items whose definition left the game (old placeholder items removed with Fabricio, 29/11/2026) are taken out
        // of the bag, the deliveries, the expedition and the equipped slots, so an old save still loads.
        // Removed items that became another one: the save keeps the item (same instance, new definition).
        static readonly Dictionary<string, string> Substitutos = new Dictionary<string, string> { { "initiation-rune-knight", "initiation-warrior" } };
        static int RemoveRetired(PlayerProfile profile, ProgressionCatalog catalog)
        {
            void Swap(List<ItemInstance> list)
            {
                if (list == null) return;
                foreach (var item in list)
                    if (item != null && catalog.Find(item.definitionId) == null && Substitutos.TryGetValue(item.definitionId ?? "", out var other) && catalog.Find(other) != null) item.definitionId = other;
            }
            Swap(profile.inventory); Swap(profile.deliveries);
            if (profile.expedition != null) Swap(profile.expedition.items);
            if (profile.lastResult != null) Swap(profile.lastResult.items);
            bool Gone(ItemInstance item) => item != null && catalog.Find(item.definitionId) == null;
            int count = 0;
            var gone = new HashSet<string>();
            void Clean(List<ItemInstance> list)
            {
                if (list == null) return;
                foreach (var item in list) if (Gone(item) && !string.IsNullOrEmpty(item.instanceId)) gone.Add(item.instanceId);
                count += list.RemoveAll(Gone);
            }
            Clean(profile.inventory); Clean(profile.deliveries);
            if (profile.expedition != null) Clean(profile.expedition.items);
            if (profile.lastResult != null) Clean(profile.lastResult.items);
            if (profile.loadouts != null)
                foreach (var set in profile.loadouts)
                    if (set?.items != null)
                        for (int i = 0; i < set.items.Length; i++)
                            if (!string.IsNullOrEmpty(set.items[i]) && gone.Contains(set.items[i])) set.items[i] = null;
            return count;
        }
        // Items from before the attribute system (30/11/2026) get their 4 attributes once. The roll is seeded by the
        // item's own id, so the same item always gets the same values even before the profile is saved again.
        static void RollAttributes(PlayerProfile profile, ProgressionCatalog catalog)
        {
            void Roll(List<ItemInstance> list)
            {
                if (list == null) return;
                int nivelDoHeroi = ProgressionStats.Level(profile.experience, catalog.maximumLevel);
                foreach (var item in list)
                {
                    if (item == null) continue;
                    var data = catalog.Find(item.definitionId);
                    // Saves from before the level ruler: the item gets the hero's level and new attributes on the new scale.
                    if (item.nivel <= 0) { item.nivel = nivelDoHeroi; item.atributos = false; }
                    // 02/12/2026: Únicas follow the hero's level; common items come in bands (an old level-7 item is a
                    // band-5 item now; its attributes come down to the new ceilings below).
                    if (data != null) item.nivel = data.unique ? nivelDoHeroi : Atributos.Faixa(item.nivel);
                    if (!item.atributos)
                    {
                        int seed = 17; foreach (char c in item.instanceId ?? "") seed = unchecked(seed * 31 + c);
                        Atributos.Sortear(item, data, new System.Random(seed));
                    }
                    // 02/12/2026: refine per attribute (+0..+10) and, for common weapons, the rolled damage.
                    if (item.refino == null || item.refino.Length != Atributos.Quantos) item.refino = new int[Atributos.Quantos];
                    if (item.refinoBarra == null || item.refinoBarra.Length != Atributos.Quantos) item.refinoBarra = new int[Atributos.Quantos];
                    for (int i = 0; i < Atributos.Quantos; i++) { item.refino[i] = Mathf.Clamp(item.refino[i], 0, Atributos.MaxRefino); item.refinoBarra[i] = Mathf.Clamp(item.refinoBarra[i], 0, Atributos.CristaisParaRefinar(item.refino[i]) - 1); }
                    if (data != null && !data.unique && data.slot == EquipmentSlot.MainHand && item.danoSorteado <= 0)
                    {
                        int seed = 29; foreach (char c in item.instanceId ?? "") seed = unchecked(seed * 31 + c);
                        item.danoSorteado = Atributos.SortearDano(new System.Random(seed));
                    }
                    // The old random affixes were replaced by the attributes; a ceiling lowered in a balance never
                    // makes a save invalid (the value comes down to it).
                    item.modifiers?.Clear();
                    if (data != null)
                        for (int i = 0; i < Atributos.Quantos; i++)
                            Atributos.Definir(item, (Atributos.Tipo)i, Mathf.Clamp(Atributos.Valor(item, (Atributos.Tipo)i), 0, Atributos.Teto(data, item, (Atributos.Tipo)i)));
                }
            }
            Roll(profile.inventory); Roll(profile.deliveries);
            if (profile.expedition != null) Roll(profile.expedition.items);
            if (profile.lastResult != null) Roll(profile.lastResult.items);
        }
        static bool NormalizeLoadouts(PlayerProfile profile,ProgressionCatalog catalog)
        {
            if(profile.inventory==null||profile.loadouts==null)return false;bool changed=false;
            foreach(var set in profile.loadouts)
            {
                if(set==null||set.items==null||catalog.Hero(set.heroId)==null)continue;
                // Saves from before the new slots (head, cloak, hands, feet) have 5: they get the new empty ones.
                if(set.items.Length<EquipmentSlots.Count){var grown=set.items;Array.Resize(ref grown,EquipmentSlots.Count);set.items=grown;changed=true;}
                if(set.items.Length!=EquipmentSlots.Count)continue;
                for(int slot=0;slot<EquipmentSlots.Count;slot++)
                {
                    var item=profile.Item(set.items[slot]);if(item==null||catalog.Find(item.definitionId)==null)continue;
                    if(!ProgressionStats.CanEquip(profile,catalog,set.heroId,item,(EquipmentSlot)slot,out _)){set.items[slot]=null;changed=true;}
                }
            }
            return changed;
        }
        static void Validate(PlayerProfile profile, ProgressionCatalog catalog)
        {
            if (profile.version != 2 || profile.experience < 0 || profile.experience > 1000000 || profile.coins < 0 || profile.coins > 100000000 || profile.inventory == null || profile.deliveries == null || profile.loadouts == null || profile.completedRuns == null || profile.options == null) throw new InvalidDataException("Perfil inválido.");
            if (InventoryRules.BagCount(profile) > catalog.inventoryCapacity || profile.inventory.Count + profile.deliveries.Count > 512 || profile.completedRuns.Count > 256 || profile.loadouts.Count > catalog.heroes.Length) throw new InvalidDataException("Limites de perfil excedidos.");
            NormalizeForge(profile);
            if (float.IsNaN(profile.options.volume) || profile.options.volume < 0 || profile.options.volume > 1) throw new InvalidDataException("Opções inválidas.");
            profile.talents??=new List<HeroTalentAllocation>();var talentHeroes=new HashSet<string>();
            foreach(var set in profile.talents){if(set==null||!talentHeroes.Add(set.heroId)||catalog.Hero(set.heroId)==null||set.ranks==null||set.ranks.Length!=6)throw new InvalidDataException("Talentos inválidos.");int spent=0;for(int i=0;i<6;i++){if(set.ranks[i]<0||set.ranks[i]>catalog.talents[i].maximumRank)throw new InvalidDataException("Talento fora dos limites.");spent+=set.ranks[i];}if(spent>ProgressionStats.Level(profile.experience,catalog.maximumLevel)-1)throw new InvalidDataException("Pontos de talento excedidos.");}
            var ids = new HashSet<string>();
            foreach (var item in profile.inventory) Item(item, catalog, ids);
            foreach (var item in profile.deliveries) Item(item, catalog, ids);
            var heroIds = new HashSet<string>();
            foreach (var set in profile.loadouts)
            {
                if (set == null || !heroIds.Add(set.heroId) || catalog.Hero(set.heroId) == null || set.items == null || set.items.Length != EquipmentSlots.Count) throw new InvalidDataException("Equipamentos inválidos.");
                for (int slot = 0; slot < EquipmentSlots.Count; slot++) if (!string.IsNullOrEmpty(set.items[slot]) && !ProgressionStats.CanEquip(profile, catalog, set.heroId, profile.Item(set.items[slot]), (EquipmentSlot)slot, out _)) throw new InvalidDataException("Equipamento incompatível no salvamento.");
            }
            if (profile.expedition != null)
            {
                var run = profile.expedition;
                if (string.IsNullOrWhiteSpace(run.runId) || catalog.Hero(run.heroId) == null || run.items == null || run.events == null || run.items.Count > catalog.expeditionCapacity || run.events.Count > 2048 || run.experience < 0 || run.experience > 100000 || run.coins < 0 || run.coins > 1000000||run.bankedExperience<0||run.bankedExperience>run.experience||run.bankedCoins<0||run.bankedCoins>run.coins) throw new InvalidDataException("Expedição inválida.");
                foreach (var item in run.items) Item(item, catalog, ids);
                var events = new HashSet<string>(); foreach (var id in run.events) if (string.IsNullOrWhiteSpace(id) || id.Length > 128 || !events.Add(id)) throw new InvalidDataException("Evento duplicado ou inválido.");
            }
            if (profile.lastResult != null && (profile.lastResult.items == null || profile.lastResult.items.Count > catalog.expeditionCapacity)) throw new InvalidDataException("Resultado inválido.");
        }
        static void NormalizeForge(PlayerProfile profile)
        {
            if (profile.forgeStones == null || profile.forgeStones.Length != ForgeRules.StoneLevels)
            {
                var stones = new int[ForgeRules.StoneLevels];
                if (profile.forgeStones != null) for (int i = 0; i < Math.Min(stones.Length, profile.forgeStones.Length); i++) stones[i] = profile.forgeStones[i];
                profile.forgeStones = stones;
            }
            if (profile.strengtheningStones > 0) { profile.forgeStones[0] += profile.strengtheningStones; profile.strengtheningStones = 0; }
            for (int i = 0; i < profile.forgeStones.Length; i++) if (profile.forgeStones[i] < 0 || profile.forgeStones[i] > 999999) throw new InvalidDataException("Pedras da Forja inválidas.");
            if (profile.luckCharms < 0 || profile.luckCharms > 99999 || profile.protectionSeals < 0 || profile.protectionSeals > 99999) throw new InvalidDataException("Itens da Forja inválidos.");
        }
        static void Item(ItemInstance item, ProgressionCatalog catalog, HashSet<string> ids)
        {
            if (item != null && (item.forgeLevel < 0 || item.forgeLevel > ForgeRules.MaxLevel)) throw new InvalidDataException("Nível de Forja inválido.");
            if (item != null && (item.sorteDaForja < 0 || item.sorteDaForja > ForgeRules.MaxStoredLuck)) throw new InvalidDataException("Sorte da Forja inválida.");
            if (item != null && (item.nivel < 1 || item.nivel > Atributos.NivelMaximo + 5)) throw new InvalidDataException("Nível do item inválido.");
            if (item == null || string.IsNullOrWhiteSpace(item.instanceId) || item.instanceId.Length > 64 || !ids.Add(item.instanceId) || catalog.Find(item.definitionId) == null || !Enum.IsDefined(typeof(ItemRarity), item.rarity) || item.modifiers == null || item.modifiers.Count != 0) throw new InvalidDataException("Item inválido ou duplicado.");
            // The 4 attributes (30/11/2026): never above the piece's ceiling for its rarity.
            var data = catalog.Find(item.definitionId);
            for (int i = 0; i < Atributos.Quantos; i++)
            {
                int value = Atributos.Valor(item, (Atributos.Tipo)i);
                if (value < 0 || value > Atributos.Teto(data, item, (Atributos.Tipo)i)) throw new InvalidDataException("Atributo fora dos limites.");
            }
        }
    }
}
