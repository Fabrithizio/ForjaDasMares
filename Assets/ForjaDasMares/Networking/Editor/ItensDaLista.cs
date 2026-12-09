using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ForjaDasMares.Networking.Editor
{
    // The equipment of Fabricio's item list (sheet "Itens — Equipamento e Poções", art made in Gemini, 26/11):
    // armours, head, cloak, hands, feet, accessories, artefacts and off-hand items, with the icon and the
    // attributes of the sheet. They join the catalog, so they can drop from enemies (by level) like the others.
    // The "special effect" of each item is not made yet: its description says "Em breve".
    // Runs by itself once (or after a change here). Icons: Art/Itens/Icones/<id>.png (the +1 versions are kept
    // for the future item levels). Report: Logs/itens.txt.
    [InitializeOnLoad]
    static class ItensDaLista
    {
        const int Version = 2; // 2: again, for the 11 icons that were still importing the first time
        const string Icons = "Assets/ForjaDasMares/Art/Itens/Icones/";
        const string Folder = "Assets/ForjaDasMares/Data/Campaign/Forge/Itens/";
        const string CatalogPath = "Assets/ForjaDasMares/Data/Campaign/Forge/Catalog.asset";

        sealed class Linha
        {
            public string id, nome, efeito; public EquipmentSlot slot; public ItemRarity raridade; public int nivel; public WeaponCategory tipo; public float bloqueio; public StatModifier[] atributos;
            public Linha(string id, string nome, EquipmentSlot slot, ItemRarity raridade, int nivel, WeaponCategory tipo, float bloqueio, string efeito, params StatModifier[] atributos)
            { this.id = id; this.nome = nome; this.slot = slot; this.raridade = raridade; this.nivel = nivel; this.tipo = tipo; this.bloqueio = bloqueio; this.efeito = efeito; this.atributos = atributos; }
        }

        // Levels above 20 (the level cap today) became 20. The 11 items that never got a picture left the game
        // on 29/11/2026 (LimpezaDosItens).
        static readonly Linha[] Lista =
        {
            new Linha("item-tunica-do-aprendiz", "Túnica do Aprendiz", EquipmentSlot.Armor, ItemRarity.Common, 1, WeaponCategory.None, 0f, "", new StatModifier(ItemStat.Health,10f), new StatModifier(ItemStat.Defense,3f)),
            new Linha("item-gibao-do-explorador", "Gibão do Explorador", EquipmentSlot.Armor, ItemRarity.Uncommon, 5, WeaponCategory.None, 0f, "Pé na trilha: +10% de velocidade fora de combate.", new StatModifier(ItemStat.Health,18f), new StatModifier(ItemStat.MoveSpeed,0.04f)),
            new Linha("item-manto-arcano-das-mares", "Manto Arcano da Seiva", EquipmentSlot.Armor, ItemRarity.Rare, 10, WeaponCategory.None, 0f, "Seiva Alta: ao usar habilidade, ganha um escudo de casca de 8% da vida por 3 s (1 vez a cada 8 s).", new StatModifier(ItemStat.Health,20f), new StatModifier(ItemStat.CooldownReduction,0.06f), new StatModifier(ItemStat.ElementalDamage,0.06f)),
            new Linha("item-couraca-do-guardiao-do-sino", "Couraça do Guardião do Sino", EquipmentSlot.Armor, ItemRarity.Rare, 12, WeaponCategory.None, 0f, "Badalada: ao levar golpe forte, solta uma onda que empurra inimigos perto (a cada 10 s).", new StatModifier(ItemStat.Health,35f), new StatModifier(ItemStat.Defense,14f)),
            new Linha("item-armadura-das-cinzas-vivas", "Armadura das Cinzas Vivas", EquipmentSlot.Armor, ItemRarity.Epic, 18, WeaponCategory.None, 0f, "Brasa Interior: com menos de 30% de vida, seus golpes queimam por 3 s.", new StatModifier(ItemStat.Health,45f), new StatModifier(ItemStat.Defense,18f), new StatModifier(ItemStat.Damage,0.06f)),
            new Linha("item-anel-de-cobre-simples", "Anel de Cobre Simples", EquipmentSlot.Accessory, ItemRarity.Common, 1, WeaponCategory.None, 0f, "", new StatModifier(ItemStat.Damage,0.03f)),
            new Linha("item-selo-de-cinzas", "Selo de Cinzas", EquipmentSlot.Accessory, ItemRarity.Uncommon, 6, WeaponCategory.None, 0f, "Selo de Cinzas: cada acerto tem 10% de chance de reduzir a recarga das habilidades em 1 s.", new StatModifier(ItemStat.CooldownReduction,0.05f)),
            new Linha("item-amuleto-do-fluxo", "Amuleto do Fluxo", EquipmentSlot.Artifact, ItemRarity.Uncommon, 8, WeaponCategory.None, 0f, "Fluxo: poções curam 20% a mais.", new StatModifier(ItemStat.Health,12f), new StatModifier(ItemStat.Recovery,0.5f)),
            new Linha("item-anel-da-corrente", "Anel da Corrente", EquipmentSlot.Accessory, ItemRarity.Rare, 12, WeaponCategory.None, 0f, "Redemoinho: um crítico cria um redemoinho pequeno que puxa inimigos (a cada 6 s).", new StatModifier(ItemStat.CriticalChance,0.08f), new StatModifier(ItemStat.CriticalDamage,0.15f)),
            new Linha("item-amuleto-da-natureza-profunda", "Amuleto da Natureza Profunda", EquipmentSlot.Artifact, ItemRarity.Epic, 20, WeaponCategory.None, 0f, "Brotar: a cada 5 acertos, raízes prendem o inimigo atingido por 1 s.", new StatModifier(ItemStat.Health,25f), new StatModifier(ItemStat.ElementalDamage,0.12f)),
            new Linha("item-anel-do-ultimo-sino", "Anel do Último Sino", EquipmentSlot.Accessory, ItemRarity.Legendary, 20, WeaponCategory.None, 0f, "Toque Final: golpes em inimigos com menos de 20% de vida dão +40% de dano, com badalada dourada.", new StatModifier(ItemStat.Damage,0.12f), new StatModifier(ItemStat.CriticalChance,0.06f), new StatModifier(ItemStat.AttackSpeed,0.08f)),
            new Linha("item-bussola-das-mares", "Bússola das Raízes", EquipmentSlot.Artifact, ItemRarity.Rare, 10, WeaponCategory.None, 0f, "Rumo: mostra baús e segredos num raio de 30 m no minimapa.", new StatModifier(ItemStat.MoveSpeed,0.06f)),
            new Linha("item-orbe-ancestral", "Orbe Ancestral", EquipmentSlot.Artifact, ItemRarity.Rare, 13, WeaponCategory.None, 0f, "Sentinela: a cada 8 s o orbe dispara sozinho no inimigo mais perto.", new StatModifier(ItemStat.ElementalDamage,0.1f)),
            new Linha("item-reliquia-antiga-do-breu", "Relíquia Antiga do Breu", EquipmentSlot.Artifact, ItemRarity.Epic, 20, WeaponCategory.None, 0f, "Cerco: +1% de dano por inimigo vivo perto de você (até +10%).", new StatModifier(ItemStat.Damage,0.1f)),
            new Linha("item-nucleo-elemental", "Núcleo Elemental", EquipmentSlot.Artifact, ItemRarity.Epic, 20, WeaponCategory.None, 0f, "Ciclo: o seu Super troca de elemento a cada uso (fogo, gelo, raio).", new StatModifier(ItemStat.ElementalDamage,0.15f)),
            new Linha("item-prisma-coroado", "Prisma Coroado", EquipmentSlot.Artifact, ItemRarity.Legendary, 20, WeaponCategory.None, 0f, "Arco-íris: cada crítico encanta o próximo golpe com fogo, gelo ou raio.", new StatModifier(ItemStat.CriticalChance,0.1f), new StatModifier(ItemStat.CriticalDamage,0.3f)),
            new Linha("item-coracao-do-colosso", "Coração do Colosso", EquipmentSlot.Artifact, ItemRarity.Legendary, 20, WeaponCategory.None, 0f, "Pilares de Raiz: o seu Super ergue 3 pilares de raiz que acertam a área.", new StatModifier(ItemStat.Health,60f), new StatModifier(ItemStat.Defense,20f)),
            new Linha("item-elmo-de-cavaleiro", "Elmo de Cavaleiro", EquipmentSlot.Head, ItemRarity.Rare, 12, WeaponCategory.None, 0f, "Disciplina: depois de levar um golpe, +10% de defesa por 3 s.", new StatModifier(ItemStat.Health,15f), new StatModifier(ItemStat.Defense,12f)),
            new Linha("item-elmo-do-templo", "Elmo do Templo", EquipmentSlot.Head, ItemRarity.Uncommon, 7, WeaponCategory.None, 0f, "", new StatModifier(ItemStat.Health,8f), new StatModifier(ItemStat.Defense,7f)),
            new Linha("item-peitoral-de-escamas", "Peitoral de Escamas", EquipmentSlot.Armor, ItemRarity.Epic, 16, WeaponCategory.None, 0f, "Escamas: projéteis causam 10% menos dano.", new StatModifier(ItemStat.Health,40f), new StatModifier(ItemStat.Defense,16f)),
            new Linha("item-veste-de-navegador", "Veste de Raizeiro", EquipmentSlot.Armor, ItemRarity.Uncommon, 6, WeaponCategory.None, 0f, "", new StatModifier(ItemStat.Health,16f), new StatModifier(ItemStat.MoveSpeed,0.03f)),
            new Linha("item-armadura-de-sentinela", "Armadura de Sentinela", EquipmentSlot.Armor, ItemRarity.Rare, 14, WeaponCategory.None, 0f, "", new StatModifier(ItemStat.Health,32f), new StatModifier(ItemStat.Defense,15f)),
            new Linha("item-couraca-do-abismo", "Couraça do Abismo", EquipmentSlot.Armor, ItemRarity.Epic, 20, WeaponCategory.None, 0f, "Abismo: abaixo de 40% de vida, recebe 15% menos dano.", new StatModifier(ItemStat.Health,50f), new StatModifier(ItemStat.Defense,20f)),
            new Linha("item-capa-azul-marinho-da-expedicao", "Capa Azul-Marinho da Expedição", EquipmentSlot.Cloak, ItemRarity.Rare, 10, WeaponCategory.None, 0f, "Identidade da Liga: +5% de ouro e materiais saqueados.", new StatModifier(ItemStat.Defense,6f), new StatModifier(ItemStat.MoveSpeed,0.05f)),
            new Linha("item-manto-da-bruma", "Manto da Bruma", EquipmentSlot.Cloak, ItemRarity.Rare, 15, WeaponCategory.None, 0f, "Bruma: depois de esquivar, fica meio invisível por 1 s.", new StatModifier(ItemStat.Defense,8f)),
            new Linha("item-botas-reforcadas", "Botas Reforçadas", EquipmentSlot.Feet, ItemRarity.Uncommon, 6, WeaponCategory.None, 0f, "Passo firme: a água rasa te deixa 50% menos lento.", new StatModifier(ItemStat.Defense,4f), new StatModifier(ItemStat.MoveSpeed,0.06f)),
            new Linha("item-luvas-runicas", "Luvas Rúnicas", EquipmentSlot.Hands, ItemRarity.Rare, 12, WeaponCategory.None, 0f, "Runa viva: a cada 4 habilidades, a próxima custa metade do fôlego.", new StatModifier(ItemStat.CooldownReduction,0.08f), new StatModifier(ItemStat.ElementalDamage,0.06f)),
            new Linha("item-anel-da-vitalidade", "Anel da Vitalidade", EquipmentSlot.Accessory, ItemRarity.Uncommon, 5, WeaponCategory.None, 0f, "", new StatModifier(ItemStat.Health,15f)),
            new Linha("item-anel-de-precisao", "Anel de Precisão", EquipmentSlot.Accessory, ItemRarity.Rare, 10, WeaponCategory.None, 0f, "", new StatModifier(ItemStat.CriticalChance,0.07f)),
            new Linha("item-amuleto-das-mares", "Amuleto do Cerne", EquipmentSlot.Artifact, ItemRarity.Rare, 12, WeaponCategory.None, 0f, "Raiz Firme: não pode ser empurrado enquanto bebe poção.", new StatModifier(ItemStat.Health,15f), new StatModifier(ItemStat.Recovery,0.8f)),
            new Linha("item-cinto-do-aventureiro", "Cinto do Aventureiro", EquipmentSlot.Accessory, ItemRarity.Common, 3, WeaponCategory.None, 0f, AtributosInstaller.CintoTexto, new StatModifier(ItemStat.Defense,2f)),
            new Linha("item-brinco-oceanico", "Brinco Oceânico", EquipmentSlot.Artifact, ItemRarity.Rare, 13, WeaponCategory.None, 0f, "", new StatModifier(ItemStat.ElementalDamage,0.05f), new StatModifier(ItemStat.Recovery,1f)),
            new Linha("item-reliquia-das-tres-mares", "Relíquia das Três Raízes", EquipmentSlot.Artifact, ItemRarity.Legendary, 20, WeaponCategory.None, 0f, "Três Raízes: a cada 3 habilidades, uma onda de raízes acerta tudo em volta.", new StatModifier(ItemStat.Health,40f), new StatModifier(ItemStat.CooldownReduction,0.1f), new StatModifier(ItemStat.Damage,0.1f)),
        };
        // A few to try each new space (Forja/Teste/Ganhar itens novos).
        public static readonly string[] Teste = { "item-elmo-do-templo", "item-capa-azul-marinho-da-expedicao", "item-luvas-runicas", "item-botas-reforcadas", "item-cinto-do-aventureiro", "item-bussola-das-mares", "item-veste-de-navegador" };

        static ItensDaLista() { EditorApplication.update += Tentar; }
        static void Tentar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= Tentar;
            if (!Directory.Exists(Icons) || EditorPrefs.GetInt("Forja.ItensDaLista.Versao", 0) >= Version) return;
            try { Instalar(); }
            catch (Exception e) { File.WriteAllText("Logs/itens.txt", DateTime.Now + "\nERRO " + e); Debug.LogException(e); }
        }

        [MenuItem("Forja/Arsenal/Itens da lista (equipamentos)")]
        public static void Instalar()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ProgressionCatalog>(CatalogPath);
            if (catalog == null) { Debug.LogError("ITENS: catálogo não encontrado"); return; }
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            // Icons as sprites, small and sharp.
            foreach (var file in Directory.GetFiles(Icons, "*.png"))
                if (AssetImporter.GetAtPath(file.Replace('\\', '/')) is TextureImporter t && (t.textureType != TextureImporterType.Sprite || t.maxTextureSize != 256))
                {
                    t.textureType = TextureImporterType.Sprite; t.spriteImportMode = SpriteImportMode.Single; t.mipmapEnabled = false;
                    t.maxTextureSize = 256; t.alphaIsTransparency = true; t.textureCompression = TextureImporterCompression.CompressedHQ; t.SaveAndReimport();
                }
            var report = new System.Text.StringBuilder(DateTime.Now + "\n"); int feitos = 0, semIcone = 0;
            var list = new System.Collections.Generic.List<EquipmentDefinition>(catalog.equipment);
            foreach (var l in Lista)
            {
                string path = Folder + l.id + ".asset";
                var item = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(path);
                bool novo = item == null;
                if (novo) item = ScriptableObject.CreateInstance<EquipmentDefinition>();
                item.itemId = l.id; item.displayName = l.nome; item.slot = l.slot; item.category = l.tipo;
                item.minimumLevel = Mathf.Max(1, l.nivel); item.minimumDropRarity = l.raridade; item.bonuses = l.atributos;
                item.frontalBlock = l.bloqueio; item.compatibleHeroes = HeroAffinity.All; item.starter = false;
                item.description = l.id == ProfileService.CintoDeColeta ? l.efeito : string.IsNullOrEmpty(l.efeito) ? "" : "Em breve: " + l.efeito;
                item.icon = AssetDatabase.LoadAssetAtPath<Sprite>(Icons + l.id + ".png");
                if (item.icon == null) { semIcone++; report.AppendLine("sem ícone: " + l.id); }
                if (novo) AssetDatabase.CreateAsset(item, path); else EditorUtility.SetDirty(item);
                if (!list.Contains(item)) { list.RemoveAll(x => x != null && x != item && x.itemId == l.id); list.Add(item); }
                feitos++;
            }
            catalog.equipment = list.ToArray();
            EditorUtility.SetDirty(catalog);
            catalog.Validate();
            AssetDatabase.SaveAssets();
            RecorteDosIcones.Medir(report); // the frame painted in each picture stays out of the bag
            EditorPrefs.SetInt("Forja.ItensDaLista.Versao", Version);
            string done = "ITENS_PRONTOS · " + feitos + " equipamentos · " + semIcone + " sem ícone · catálogo com " + catalog.equipment.Length;
            report.AppendLine(done); Debug.Log(done);
            File.WriteAllText("Logs/itens.txt", report.ToString());
        }
    }
}
