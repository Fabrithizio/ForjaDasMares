using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace ForjaDasMares.Networking
{
    // First region is a local exploration prototype. No public-session or economy claims.
    [DefaultExecutionOrder(220)]public sealed class RegionalWorld:MonoBehaviour
    {
        [SerializeField] RegionDefinition definition;
        [SerializeField] HeroRoster hero;[SerializeField] EnemyPool enemies;[SerializeField] ArenaCamera follow;
        [SerializeField] SoundscapeLibrary soundscape;
        readonly Dictionary<EnemyActor,int> ownership=new Dictionary<EnemyActor,int>(24);
        float[][] timers;EnemyActor[][] residents;int[] firstKills;bool[] cleared;bool[][] firstDefeated;bool travelling;float poll;
        TownHub town;
        PlayerMotor travelMotor;
        HeroCombat travelCombat;
        GameObject mount;
        Material mountMetal, mountCrystal;
        int mountedAction;
        public bool IsMounted => mount != null && mount.activeSelf;

        // Mount: the blue wolf (Resources/Animais/Lobo). Calling it takes 2 s (light gathers around the hero);
        // then a burst of light and sparks and the hero appears riding. Moving, attacking or being hit cancels.
        public const float TempoMontar = 2f;
        static readonly Color LuzDoLobo = new Color(.45f, .8f, 1f);
        Coroutine chamando; ParticleSystem auraChamando;
        public bool Chamando => chamando != null;
        public float ChamandoProgresso { get; private set; }

        public void ToggleMount()
        {
            if (travelling || !hero.Health.IsAlive || hero.GetComponent<ArenaInput>().CombatBlocked) return;
            if (IsMounted || Chamando) { Dismount(); return; }
            if (IsCatacombInstance || travelCombat.IsBusy || travelMotor.IsDodging || enemies.ThreatNear(hero.transform.position,9)) return;
            chamando = StartCoroutine(Chamar());
        }

        System.Collections.IEnumerator Chamar()
        {
            var start = hero.transform.position; int action = travelCombat.ActionVersion;
            auraChamando = EfeitosDeHabilidade.Aura(hero.transform, LuzDoLobo, true, .8f, 28);
            SonsDoJogo.Tocar("Uivo", .45f); // calling the wolf
            var pose = hero.GetComponentInChildren<HeroModelView>(); if (pose != null) pose.PoseFixa = "Conjurar";
            for (float t = 0; t < TempoMontar; t += Time.deltaTime)
            {
                ChamandoProgresso = t / TempoMontar;
                var moved = hero.transform.position - start; moved.y = 0;
                if (moved.sqrMagnitude > .35f * .35f || travelCombat.ActionVersion != action || travelMotor.IsDodging || !hero.Health.IsAlive) { PararChamado(); yield break; }
                yield return null;
            }
            PararChamado();
            // The burst: light, sparks, a column of light and a small shake.
            var p = hero.transform.position;
            EfeitosDeHabilidade.Explosao(p + Vector3.up, 2.4f, LuzDoLobo, 70);
            EfeitosDeHabilidade.Coluna(p, 1.5f, LuzDoLobo);
            EfeitosDeHabilidade.Tremer(.12f);
            var flash = new GameObject("LuzDaMontaria").AddComponent<Light>(); flash.transform.position = p + Vector3.up * 1.5f;
            flash.type = LightType.Point; flash.color = LuzDoLobo; flash.range = 9; flash.intensity = 6;
            StartCoroutine(Apagar(flash));
            if (mount == null) BuildMount();
            mountedAction = travelCombat.ActionVersion;
            mount.SetActive(true);
            travelMotor.MountSpeed = MontariaLobo.Velocidade;
        }
        static System.Collections.IEnumerator Apagar(Light l)
        {
            for (float t = 0; t < .6f && l != null; t += Time.deltaTime) { l.intensity = Mathf.Lerp(6, 0, t / .6f); yield return null; }
            if (l != null) Destroy(l.gameObject);
        }
        void PararChamado()
        {
            if (chamando != null) StopCoroutine(chamando);
            chamando = null; ChamandoProgresso = 0;
            var pose = hero != null ? hero.GetComponentInChildren<HeroModelView>() : null; if (pose != null && pose.PoseFixa == "Conjurar") pose.PoseFixa = null;
            if (auraChamando != null) { auraChamando.Stop(true, ParticleSystemStopBehavior.StopEmitting); Destroy(auraChamando.gameObject, 1.2f); auraChamando = null; }
        }

        // Riding goes on into the next place. It only ends on DESCER, attacking or dodging, or a hit of more than 2% of the life.
        static bool montadoNaViagem;
        void DanoNaMontaria(Health who, int lost, bool critical)
        {
            if (hero == null || who != hero.Health || !IsMounted) return;
            if (lost > hero.Health.Maximum * .02f) Dismount();
        }
        System.Collections.IEnumerator MontarDireto()
        {
            yield return null; yield return null;
            if (hero == null || !hero.Health.IsAlive || IsCatacombInstance) yield break;
            if (mount == null) BuildMount();
            mountedAction = travelCombat.ActionVersion;
            mount.SetActive(true);
            travelMotor.MountSpeed = MontariaLobo.Velocidade;
        }

        public void Dismount()
        {
            PararChamado();
            if (mount != null && mount.activeSelf)
            {
                EfeitosDeHabilidade.Explosao(hero.transform.position + Vector3.up * .6f, 1.4f, LuzDoLobo, 30);
                mount.SetActive(false);
            }
            if (travelMotor != null) travelMotor.MountSpeed = 0;
        }

        void BuildMount()
        {
            mount = new GameObject("Montaria");
            mount.transform.SetParent(hero.transform,false);
            var prefab = Resources.Load<GameObject>("Animais/Lobo");
            if (prefab != null)
            {
                var wolf = Instantiate(prefab, mount.transform, false);
                wolf.transform.localScale *= 1.8f; // Fabricio: 80% bigger than the first try
                foreach (var c in wolf.GetComponentsInChildren<Collider>()) c.enabled = false;
                mount.AddComponent<MontariaLobo>().Configure(hero, wolf);
                return;
            }
            // No wolf yet (run Forja → Animais → Preparar animais): the old rune board.
            mountMetal = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mountMetal.SetColor("_BaseColor",new Color(.16f,.26f,.31f));
            mountCrystal = new Material(mountMetal);
            mountCrystal.SetColor("_BaseColor",new Color(.15f,.75f,.86f));
            AddMountPiece(PrimitiveType.Sphere,new Vector3(0,.07f,0),new Vector3(.92f,.14f,1.65f),mountMetal,0);
            AddMountPiece(PrimitiveType.Sphere,new Vector3(0,.08f,.64f),new Vector3(.37f,.16f,.59f),mountCrystal,0);
        }

        void AddMountPiece(PrimitiveType shape,Vector3 position,Vector3 scale,Material surface,float yaw)
        {
            var piece = GameObject.CreatePrimitive(shape);
            piece.layer = 2;
            piece.GetComponent<Collider>().enabled = false;
            piece.transform.SetParent(mount.transform,false);
            piece.transform.localPosition = position;
            piece.transform.localRotation = Quaternion.Euler(0,yaw,0);
            piece.transform.localScale = scale;
            piece.GetComponent<Renderer>().sharedMaterial = surface;
        }
        internal RegionalWorldHud Hud { get; set; }
        RegionalInventory regionalInventory;
        const int GoldCapacity = 20;
        readonly WorldClickTarget[] goldPiles = new WorldClickTarget[GoldCapacity];
        readonly int[] goldAmounts = new int[GoldCapacity];
        readonly int[] killsSinceDrop = new int[32];
        int dropSequence, goldCursor;
        Material goldMaterial;
        readonly Vector3[] goldOrigins = new Vector3[GoldCapacity];
        Material altarMaterial;
        public bool IsCatacombInstance => definition.regionId == "catacumbas-previa";
        public const int CatacombCardCount = 32, CatacombPicks = 2;
        public const int RuneCard = -1, StoneCard = -2;
        readonly int[] cardOrder = new int[CatacombCardCount];
        readonly bool[] revealedCards = new bool[CatacombCardCount];
        bool claimingCard, pendingCards;
        public int CardsRevealed { get; private set; }
        public bool IsCardRevealed(int card) => revealedCards[card];
        public bool CardsFinalized { get; private set; }
        public string CardRewardLabel(int card) => CardsFinalized ? RewardLabel(cardOrder[card]) : "";
        public int VisibleCardReward(int card) => CardsFinalized ? cardOrder[card] : 0;
        static string RewardLabel(int reward) => reward == RuneCard ? "Cinto do Aventureiro" :
            reward == StoneCard ? "Pedra de Têmpera" : reward + " ouro";
        RegionDefinition testRoom;
        Material testRoomWallMaterial;
        public string GoldNotice { get; private set; }
        float goldNoticeUntil;
        public string GoldFeedback => Time.unscaledTime < goldNoticeUntil ? GoldNotice : null;
        public RegionDefinition Definition=>definition;public HeroRoster Hero=>hero;public EnemyPool Enemies=>enemies;
        public RegionalJourney Journey {get;private set;}
        public void SetJourney(RegionalJourney value)=>Journey=value;
        public int ClearedCount{get{int n=0;if(cleared!=null)foreach(bool c in cleared)if(c)n++;return n;}}
        public bool PortalReady=>ClearedCount==definition.camps.Length;
        public bool IsCampCleared(int index)=>cleared!=null&&index>=0&&index<cleared.Length&&cleared[index];
        public float RefugeDistance=>Vector3.Distance(hero.transform.position,definition.refuge);
        public event Action Changed;
        public void Configure(RegionDefinition data,HeroRoster player,EnemyPool pool,ArenaCamera camera,SoundscapeLibrary audio){definition=data;hero=player;enemies=pool;follow=camera;soundscape=audio;}
        void Start()
        {
            if(Journey==null)Journey=GetComponent<RegionalJourney>();
            if (IsCatacombInstance) ConfigureCatacombTestRoom();
            town=GetComponent<TownHub>();
            travelMotor = hero.GetComponent<PlayerMotor>();
            travelCombat = hero.GetComponent<HeroCombat>();
            Health.DamageTaken += DanoNaMontaria;
            regionalInventory=GetComponent<RegionalInventory>();
            hero.GetComponent<ArenaInput>().Desktop?.ConfigureAutoAim(enemies);
            var quality=follow.GetComponent<PresentationQuality>()??follow.gameObject.AddComponent<PresentationQuality>();quality.Configure(follow.GetComponent<Camera>()); // 04/12: scenes without it could not change the graphics mode
            follow.UseRpgFraming();
            int heroClass = CampaignHome.CharacterClass;
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            string[] arguments = Environment.GetCommandLineArgs();
            int previewClass = Array.IndexOf(arguments,"-netHero");
            if (Array.IndexOf(arguments,"-netSavePath") >= 0 && previewClass >= 0 && previewClass + 1 < arguments.Length &&
                int.TryParse(arguments[previewClass+1],out int configuredClass)) heroClass = configuredClass;
#endif
            hero.Select(Mathf.Clamp(heroClass,0,hero.Count-1));hero.enabled=false;hero.GetComponent<HeroCombat>().ConfigureFlow(hero.Current.onlineFlow);hero.Changed+=HeroChanged;
            hero.GetComponent<PlayerMotor>().Teleport(definition.refuge,Quaternion.identity);follow.SetFocusBounds(definition.bounds,true);follow.Snap();
            residents=new EnemyActor[definition.camps.Length][];timers=new float[residents.Length][];firstKills=new int[residents.Length];cleared=new bool[residents.Length];firstDefeated=new bool[residents.Length][];
            for(int i=0;i<residents.Length;i++){residents[i]=new EnemyActor[definition.camps[i].enemies.Length];timers[i]=new float[residents[i].Length];firstDefeated[i]=new bool[residents[i].Length];}
            // The old Catacombs (and their altar) left the game: the new places of Chapter 1 replace them.
            if (town != null) { mapStation = BuildMapStation(); BuildProtectorCrystal(); }
            // Gates to the neighbour places (world map passages).
            if (!IsCatacombInstance) PortoesDoMundo.Criar(this);
            // You fell somewhere else: the web pulls you back to the Nó that recorded you.
            if (Historia.RenascerNoNo && mapStation != null) { Historia.RenascerNoNo = false; hero.GetComponent<PlayerMotor>().Teleport(RenascerSpot,Quaternion.Euler(0,180,0)); follow.Snap(); IriaCuidou(); }
            // Arriving by a Raiz-Mãe (travel between cities): in front of the Refúgio's.
            if (RaizesMaes.ChegandoEm == "refugio" && mapStation != null)
            {
                RaizesMaes.ChegandoEm = null;
                var spot = NoSpot; var away = spot - raizBounds.center; away.y = 0;
                hero.GetComponent<PlayerMotor>().Teleport(spot,away.sqrMagnitude > .01f ? Quaternion.LookRotation(away) : Quaternion.Euler(0,180,0));
                follow.Snap();
                RaizesMaes.Chegada(spot);
            }
            if (IsCatacombInstance)
            {
                for (int i = 0; i < cardOrder.Length; i++) cardOrder[i] = 15 + (i % 6) * 5;
                cardOrder[0] = RuneCard;
                cardOrder[1] = cardOrder[2] = StoneCard;
                for (int i = cardOrder.Length - 1; i > 0; i--)
                {
                    int other = UnityEngine.Random.Range(0,i+1);
                    (cardOrder[i],cardOrder[other]) = (cardOrder[other],cardOrder[i]);
                }
            }
            enemies.SetLimit(definition.activeEnemyLimit);enemies.Died+=EnemyDied;
            AudioListener.volume=Mathf.Clamp01(PlayerPrefs.GetFloat("CampaignMasterVolume",.8f));
            // Music chosen by Fabricio (Jogos/Som): each place gets its own track when it exists (Resources/Som/Musicas/
            // <area id>), otherwise the city theme in cities and the exploration theme outside. Old tracks only if none.
            var lugar=AreasDoMundo.PorCena(gameObject.scene.name);
            string faixa=lugar!=null&&Resources.Load<AudioClip>("Som/Musicas/"+lugar.id)!=null?lugar.id:(town!=null||lugar!=null&&lugar.cidade)?"Tema":"Exploracao";
            TrilhaSonora.Tocar(faixa);
            SonsDoJogo.NaCidade=town!=null||lugar!=null&&lugar.cidade; SonsDoJogo.Montado=()=>this!=null&&IsMounted;
            if(soundscape!=null){if(!TrilhaSonora.Tocando)Voice("RegionalMusic",town!=null?soundscape.menu.music:soundscape.biomes[0].music,.26f,Volumes.Musica);}
            // 12/12/2026: the old synthesized "port" ambience (Amb_Porto) had a tick 4 times a second (Fabricio: "tec tec tec
            // sem eu nem me mexer"). Off; the places' own ambiences come back when there are real ones.
            if (montadoNaViagem) { montadoNaViagem = false; StartCoroutine(MontarDireto()); }
            Debug.Log("REGION_READY localPrototype=true camps="+residents.Length+" capacity="+enemies.Capacity);
        }
        void Voice(string label,AudioClip clip,float gain,string key){if(clip==null)return;var go=new GameObject(label);go.transform.SetParent(transform,false);var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.loop=true;source.spatialBlend=0;source.clip=clip;VolumeAoVivo.Ligar(source,key,gain);source.Play();}
        void HeroChanged(){hero.GetComponent<HeroCombat>().ConfigureFlow(hero.Current.onlineFlow);}
        void EnemyDied(EnemyActor actor)
        {
            DropItems(actor);
            if(!ownership.TryGetValue(actor,out int camp))return;ownership.Remove(actor);
            int nivelDoInimigo = actor.Health != null ? actor.Health.Nivel : 1;
            regionalInventory?.Service?.GrantRegionalEnemyExperience(nivelDoInimigo, 1 + MundoCompartilhado.BonusDeXp);   // 11/12: group bonus
            if (!IsCatacombInstance && LootGenerator.SoltaOuro(nivelDoInimigo, NivelDoHeroiNoMundo())) TryDropGold(camp, actor.transform.position, nivelDoInimigo);
            var members=residents[camp];for(int i=0;i<members.Length;i++)if(members[i]==actor){members[i]=null;timers[camp][i]=definition.camps[camp].respawnSeconds;if(!firstDefeated[camp][i]){firstDefeated[camp][i]=true;firstKills[camp]++;}break;}
            if(!cleared[camp]){if(firstKills[camp]>=members.Length){cleared[camp]=true;if(IsCatacombInstance && PortalReady)pendingCards=true;Changed?.Invoke();}}
        }
        // Items and Forge stones from every enemy of the open world (camps, ambushes, bosses), by its level against
        // yours (LootGenerator); the Catacumbas give their cards instead. One random source for the server later.
        static System.Random dropRandom => Autoridade.Sorteio;
        int NivelDoHeroiNoMundo() { var h = hero != null ? hero.GetComponent<Health>() : null; return h != null && h.Nivel > 0 ? h.Nivel : 1; }
        // ---- 10/12/2026: shared creatures (multiplayer, MundoCompartilhado) ----
        // Far from a creature that died (another player killed it, you were away): no loot on the ground for you.
        public bool SemSaque { get; set; }
        public bool EDeAcampamento(EnemyActor actor) => actor != null && ownership.ContainsKey(actor);
        // Another player now owns this area: every creature of this phone goes back to the pool and the camps forget them
        // (they come back from the owner's messages, as replicas).
        public void SoltarTudo()
        {
            if (residents != null) for (int c = 0; c < residents.Length; c++) for (int i = 0; i < residents[c].Length; i++) residents[c][i] = null;
            ownership.Clear();
            if (enemies != null) foreach (var a in enemies.Actors) if (a != null && a.IsSpawned) a.Recycle();
        }
        // The part of the reward that EnemyDied gives only to camp creatures of this phone: XP and gold.
        // perto = you were near when it died (full); far = a quarter of the XP and no gold (decided 10/12, numbers to approve).
        public void RecompensaDeReplica(EnemyActor actor, bool deCampo, bool perto)
        {
            if (actor == null || !deCampo || IsCatacombInstance) return;
            int nivel = actor.Health != null ? actor.Health.Nivel : 1;
            var service = regionalInventory?.Service; if (service == null) return;
            if (perto) service.GrantRegionalEnemyExperience(nivel, 1 + MundoCompartilhado.BonusDeXp);
            else service.GrantRegionalEnemyExperience(nivel, .25f);
            if (perto && LootGenerator.SoltaOuro(nivel, NivelDoHeroiNoMundo())) TryDropGold(0, actor.transform.position, nivel);
        }

        void DropItems(EnemyActor actor)
        {
            if (SemSaque) return;
            if (IsCatacombInstance || actor == null || actor.Profile == null || regionalInventory?.Service == null) return;
            var data = actor.Profile;
            int nivelDoHeroi = NivelDoHeroiNoMundo(), nivelDoInimigo = actor.Health != null ? actor.Health.Nivel : 1;
            int pedra = LootGenerator.PedraDoInimigo(data.kind, data.miniboss, nivelDoInimigo, nivelDoHeroi, dropRandom);
            if (pedra > 0) Saque.SoltarPedra(pedra, actor.transform.position, regionalInventory);
            int quantos = LootGenerator.Quantos(data.kind, data.miniboss, nivelDoInimigo, nivelDoHeroi, dropRandom);
            if (quantos == 0) return;
            var equipment = hero.GetComponent<HeroEquipment>();
            int sorte = equipment != null ? equipment.Stats.sorte : 0;
            for (int i = 0; i < quantos; i++)
            {
                var item = LootGenerator.DropDoInimigo(regionalInventory.Catalog, nivelDoInimigo, nivelDoHeroi, sorte, data.kind == EnemyKind.Boss || data.miniboss, dropRandom);
                if (item != null) Saque.SoltarItem(item, actor.transform.position, regionalInventory);
            }
        }
        void TryDropGold(int camp, Vector3 position, int nivelDoInimigo)
        {
            if (regionalInventory?.Service == null) return;
            // Alternate between two and three kills. The first kill starts a pile.
            int counter = camp % killsSinceDrop.Length;
            if (killsSinceDrop[counter] > 0) { killsSinceDrop[counter]--; return; }
            killsSinceDrop[counter] = 1 + (dropSequence++ & 1);
            // The coins jump out of the enemy and land a little away (Saque: arc + soft yellow glow).
            Vector3 from = position;
            position = Saque.Pouso(position);
            // On the gold ruler: the same pile is worth more from a higher enemy (02/12/2026).
            int amount = Atributos.Ouro(8 + Mathf.Min(4,camp) * 2, nivelDoInimigo);
            for (int offset = 0; offset < GoldCapacity; offset++)
            {
                int slot = (goldCursor + offset) % GoldCapacity;
                if (goldPiles[slot] != null && goldPiles[slot].gameObject.activeSelf) continue;
                if (goldPiles[slot] == null) goldPiles[slot] = CreateGoldPile(slot);
                goldAmounts[slot] = amount;
                var pile = goldPiles[slot];
                pile.Configure("Recolher " + amount + " ouro");
                pile.HoverLabel = amount + " ouro";
                goldOrigins[slot] = position;
                pile.transform.position = position;
                pile.gameObject.SetActive(true);
                Saque.Cair(pile.transform.Find("Visual"), from + Vector3.up * .9f - position);
                goldCursor = (slot + 1) % GoldCapacity;
                return;
            }
            int nearest = 0;
            for (int i = 1; i < GoldCapacity; i++)
                if ((goldPiles[i].transform.position-position).sqrMagnitude < (goldPiles[nearest].transform.position-position).sqrMagnitude) nearest = i;
            goldAmounts[nearest] = Mathf.Min(1000,goldAmounts[nearest] + amount);
            goldPiles[nearest].Configure("Recolher " + goldAmounts[nearest] + " ouro");
            goldPiles[nearest].HoverLabel = goldAmounts[nearest] + " ouro";
        }

        WorldClickTarget CreateGoldPile(int slot)
        {
            var root = new GameObject("Ouro no chão");
            root.transform.SetParent(transform,false);
            var hit = root.AddComponent<BoxCollider>();
            var heroCollider = hero.GetComponent<CharacterController>();
            if (heroCollider != null) Physics.IgnoreCollision(hit,heroCollider);
            hit.center = new Vector3(0,.18f,0);
            hit.size = new Vector3(.88f,.36f,.88f);
            var target = root.AddComponent<WorldClickTarget>();
            target.Interacting += actor => CollectGold(slot,actor);
            if (goldMaterial == null)
            {
                goldMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                goldMaterial.SetColor("_BaseColor",new Color(1f,.65f,.12f));
                goldMaterial.SetFloat("_Metallic",.42f);
                goldMaterial.SetFloat("_Smoothness",.72f);
            }
            var visual = new GameObject("Visual").transform; visual.SetParent(root.transform,false);
            var glow = root.AddComponent<SaqueNoChao>(); glow.Vida = float.MaxValue; glow.Brilho(visual,Saque.Ouro);
            for (int i = 0; i < 4; i++)
            {
                var coin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                coin.transform.SetParent(visual,false);
                coin.transform.localPosition = new Vector3((i%2-.5f)*.30f,.08f+i*.027f,(i/2-.5f)*.28f);
                coin.transform.localScale = new Vector3(.29f,.04f,.29f);
                coin.GetComponent<Collider>().enabled = false;
                var renderer = coin.GetComponent<Renderer>();
                renderer.sharedMaterial = goldMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return target;
        }

        void CollectGold(int slot, Transform actor)
        {
            if (actor != hero.transform || !hero.Health.IsAlive || goldAmounts[slot] <= 0) return;
            int amount = goldAmounts[slot];
            goldAmounts[slot] = 0;
            if (!regionalInventory.Service.CollectRegionalGold(amount))
            {
                goldAmounts[slot] = amount;
                return;
            }
            goldPiles[slot].gameObject.SetActive(false);
            SonsDoJogo.Tocar("Moedas", .5f);
            GoldNotice = "+" + amount + " OURO";
            goldNoticeUntil = Time.unscaledTime + 1.6f;
        }

        WorldClickTarget NearbyGold()
        {
            WorldClickTarget nearest = null;
            float best = float.MaxValue;
            foreach (var pile in goldPiles)
            {
                if (pile == null || !pile.isActiveAndEnabled || !pile.InRange(hero.transform)) continue;
                float distance = (pile.transform.position-hero.transform.position).sqrMagnitude;
                if (distance < best) { nearest = pile; best = distance; }
            }
            return nearest;
        }

        public bool TryTouchGold(Vector2 screenPosition)
        {
            var camera = follow.GetComponent<Camera>();
            if (!Physics.Raycast(camera.ScreenPointToRay(screenPosition),out var hit,150,
                (1<<0)|(1<<8)|(1<<9),QueryTriggerInteraction.Ignore)) return false;
            if (mapStation != null && (hit.point - mapStation.transform.position).sqrMagnitude < 36) return mapStation.TryUse(hero.transform);
            // A building that stands for a target (the Raízes-Mães), or a click close to a big target (exit arrows).
            if (WorldClickTarget.Alias.TryGetValue(hit.collider,out var standIn) && standIn != null) return standIn.TryUse(hero.transform);
            var around = WorldClickTarget.PertoDoClique(hit.point);
            if (around != null) return around.TryUse(hero.transform);
            var target = hit.collider.GetComponentInParent<WorldClickTarget>();
            if (target == null || (target != catacombAltar && Array.IndexOf(goldPiles,target) < 0)) return false;
            return target.TryUse(hero.transform);
        }

        void Update()
        {
            if(residents==null||travelling)return;
            if (IsMounted && (travelCombat.ActionVersion != mountedAction || travelMotor.IsDodging || !hero.Health.IsAlive)) Dismount();
            var commands=(IHeroCommands)hero.GetComponent<PlayerMotor>().Commands;
            commands.TakeReset();
            commands.TakeHeroSlot();
            commands.TakeNextHero();
            if(!hero.Health.IsAlive)return;
            if(hero.transform.position.y< -5)Respawn();
            if (pendingCards && Hud?.OpenCatacombCards() == true) pendingCards = false;
            UpdateCollectionRune();
            poll-=Time.deltaTime;if(poll>0)return;float elapsed=.25f-poll;poll=.25f;
            for(int c=0;c<residents.Length;c++)for(int i=0;i<residents[c].Length;i++)
            {
                timers[c][i]=Mathf.Max(0,timers[c][i]-elapsed);
                // 04/12/2026: the open areas are big now (the Nascente is ~250 × 290 m). A creature left far behind (over
                // 100 m) and not hurt goes back to the pool, so the camps near the player always have creatures to use;
                // it comes back when the player returns.
                if(residents[c][i]!=null&&!IsCatacombInstance&&residents[c][i].IsAlive&&residents[c][i].Health.Current>=residents[c][i].Health.Maximum&&DistanciaAoJogador(residents[c][i].transform.position)>100*100)
                {var longe=residents[c][i];ownership.Remove(longe);residents[c][i]=null;longe.Recycle();continue;}
                if(residents[c][i]!=null||timers[c][i]>0 || (IsCatacombInstance && firstDefeated[c][i]))continue;
                // The boss of the room only arrives after its guards fall.
                if(IsCatacombInstance&&definition.camps[c].enemies[i]!=null&&definition.camps[c].enemies[i].kind==EnemyKind.Boss&&firstKills[c]<GuardsOf(c))continue;
                var data=definition.camps[c];var point=data.spawns[i%data.spawns.Length];float distance=DistanciaAoJogador(point);
                if(distance>75*75||(!IsCatacombInstance&&distance<8*8))continue;
                var actor=enemies.TrySpawn(data.enemies[i],point);if(actor!=null){residents[c][i]=actor;ownership[actor]=c;}
            }
        }
        // Square of the distance to the nearest player of the channel (all the players when there is a party: the same
        // rule works on the server, where creatures only rest when nobody is near them).
        float DistanciaAoJogador(Vector3 p)
        {
            var near=enemies.Party!=null?enemies.Party.Nearest(p):hero.Health;
            var at=near!=null?near.transform.position:hero.transform.position;
            return (at-p).sqrMagnitude;
        }
        public string InteractionHint => IsCatacombInstance && PortalReady ? "F · Abrir cartas" : NearbyGold() is WorldClickTarget pile ? "F · "+pile.Label : mapStation != null && mapStation.InRange(hero.transform) ? "F · Raiz-Mãe do Refúgio (mapa)" : catacombAltar != null && catacombAltar.InRange(hero.transform) ? "F · Altar das Catacumbas" : RefugeDistance<5&&CanRest?"F · Descansar no refúgio":Vector3.Distance(hero.transform.position,definition.portal)<5?(PortalReady?(IsCatacombInstance?"F · Escolher carta":"F · Entrar nos desafios"):"Investigue os três acampamentos para abrir o portal"):"";
        public void Interact()
        {
            if(!hero.Health.IsAlive||travelling)return;
            if (IsCatacombInstance && PortalReady)
            {
                Hud?.OpenCatacombCards();
                return;
            }
            if(NearbyGold()?.TryUse(hero.transform)==true)return;
            if(mapStation!=null&&mapStation.TryUse(hero.transform))return;
            if(town!=null&&town.TryInteractNearest())return;
            // Outside the cities: gates, loot and the like.
            if(town==null&&WorldClickTarget.MaisPerto(hero.transform)?.TryUse(hero.transform)==true)return;
            if(Journey!=null&&Journey.Interact())return;
            if(RefugeDistance<5&&CanRest){hero.Health.Restore();Changed?.Invoke();}
            else if(Journey==null&&PortalReady&&Vector3.Distance(hero.transform.position,definition.portal)<5)
                if (IsCatacombInstance) Hud?.OpenCatacombCards();
        }
        void UpdateCollectionRune()
        {
            var service = regionalInventory?.Service;
            // The belt in a rune socket pulls the gold that dropped near you (Fabricio, 30/11/2026).
            bool active = service != null && service.RunaEncaixada(ProfileService.CintoDeColeta);
            float radius = ProfileService.AlcanceDaColeta;
            for (int i = 0; i < GoldCapacity; i++)
            {
                var pile = goldPiles[i];
                if (pile == null || !pile.isActiveAndEnabled) continue;
                Vector3 destination = hero.transform.position;
                Vector3 delta = destination - goldOrigins[i];
                bool canCollect = active && delta.sqrMagnitude <= radius * radius &&
                    !Physics.Linecast(goldOrigins[i]+Vector3.up*.25f,destination+Vector3.up*.25f,1<<9,QueryTriggerInteraction.Ignore);
                if (!canCollect)
                {
                    pile.transform.position = goldOrigins[i];
                    continue;
                }
                if ((pile.transform.position-destination).sqrMagnitude <= .22f)
                    CollectGold(i,hero.transform);
                else pile.transform.position = Vector3.MoveTowards(pile.transform.position,destination,12f*Time.deltaTime);
            }
        }

        WorldClickTarget BuildPlazaStation(string label, Vector3 offset, Action open)
        {
            var altar = new GameObject(label);
            altar.transform.SetParent(transform,false);
            altar.transform.position = definition.refuge + offset - Vector3.up * definition.refuge.y;
            if (altarMaterial == null)
            {
                altarMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                altarMaterial.SetColor("_BaseColor",new Color(.26f,.47f,.52f));
            }
            for (int i = 0; i < 3; i++)
            {
                var stone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stone.transform.SetParent(altar.transform,false);
                stone.transform.localPosition = Vector3.up * (.16f+i*.32f);
                stone.transform.localScale = new Vector3(1.25f-i*.31f,.16f,1.25f-i*.31f);
                stone.GetComponent<Renderer>().sharedMaterial = altarMaterial;
            }
            var target = altar.AddComponent<WorldClickTarget>();
            target.Configure(label,3);
            target.Interacting += actor =>
            {
                if (actor == hero.transform && hero.Health.IsAlive)
                    open();
            };
            return target;
        }
        WorldClickTarget catacombAltar;

        // The Nó do Refúgio: the root portal (the tree with the cracked core, beside the Expedições hall).
        // Touching it opens the world map and records the player in the root (falling brings you back here).
        // No ring on the ground any more: clicking the Raiz-Mãe itself (the building) uses it.
        // Falling brings you back beside Iria's spring (she heals you), not to the root.
        WorldClickTarget mapStation;
        Bounds raizBounds; bool raizAchada;
        Vector3 RenascerSpot
        {
            get
            {
                // Beside the spring of life (FonteCura), where Iria looks after you.
                foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                    if (t.name.StartsWith("FonteCura"))
                    {
                        var toPlaza = new Vector3(-t.position.x, 0, -t.position.z); toPlaza = toPlaza.sqrMagnitude > .01f ? toPlaza.normalized : Vector3.back;
                        var p = t.position + toPlaza * 2.6f;
                        if (UnityEngine.AI.NavMesh.SamplePosition(p,out var near,3,UnityEngine.AI.NavMesh.AllAreas)) return near.position;
                    }
                // No spring in this scene: beside Iria.
                foreach (var text in FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
                    if (text.text != null && text.text.StartsWith("Iria"))
                    {
                        var who = text.GetComponentInParent<TownResident>(); var p = who != null ? who.transform.position : text.transform.position;
                        p += new Vector3(1.6f, 0, -1.2f);
                        if (UnityEngine.AI.NavMesh.SamplePosition(p,out var hit,3,UnityEngine.AI.NavMesh.AllAreas)) return hit.position;
                    }
                return mapStation != null ? NoSpot : definition.refuge;
            }
        }
        void IriaCuidou() => TextoFlutuante.Mostrar(hero.transform.position + Vector3.up * 2.2f, "A Iria cuidou de você.", new Color(.5f, 1f, .85f));
        public Transform No => mapStation != null ? mapStation.transform : null;
        Vector3 NoSpot
        {
            get
            {
                // Outside the building, on the camera side first (south), so the tree never covers the hero:
                // never inside the trunk (where the hero used to get stuck).
                var p = mapStation.transform.position;
                if (raizAchada)
                {
                    var c = raizBounds.center; float baseReach = Mathf.Max(raizBounds.extents.x,raizBounds.extents.z);
                    var plaza = new Vector3(-c.x,0,-c.z).normalized;
                    var tries = new[] { Vector3.back, plaza, (Vector3.back + plaza).normalized, Vector3.right, Vector3.left, (Vector3.back + Vector3.right).normalized, (Vector3.back + Vector3.left).normalized, Vector3.forward };
                    // 08/12/2026: farther out step by step (the roots spread wide: the hero still arrived half stuck in them).
                    foreach (float extra in new[] { 2.5f, 4f, 6f })
                    foreach (var dir in tries)
                    {
                        if (dir.sqrMagnitude < .01f) continue;
                        var at = new Vector3(c.x,p.y,c.z) + dir * (baseReach + extra);
                        if (!UnityEngine.AI.NavMesh.SamplePosition(at,out var near,1.5f,UnityEngine.AI.NavMesh.AllAreas)) continue;
                        var flat = new Vector2(near.position.x - c.x, near.position.z - c.z);
                        if (Mathf.Abs(flat.x) < raizBounds.extents.x + .4f && Mathf.Abs(flat.y) < raizBounds.extents.z + .4f) continue; // inside the building
                        if (!Livre(near.position)) continue;
                        return near.position;
                    }
                }
                return UnityEngine.AI.NavMesh.SamplePosition(p,out var hit,4,UnityEngine.AI.NavMesh.AllAreas) ? hit.position : p;
            }
        }
        // Room for the hero (and the mount): nothing solid (roots, walls, props) within 1.2 m; the ground itself does not count.
        bool Livre(Vector3 pe)
        {
            var foot = pe + Vector3.up * .45f;
            foreach (var col in Physics.OverlapCapsule(foot, foot + Vector3.up * 1.2f, 1.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (col is TerrainCollider || col.transform.IsChildOf(hero.transform)) continue;
                if (col.gameObject.layer == 8 && col.bounds.max.y < pe.y + .35f) continue; // flat ground pieces
                return false;
            }
            return true;
        }
        WorldClickTarget BuildMapStation()
        {
            // Where the tree is: its sign (the scene still calls it "Estação Antiga"). Without the sign: beside the instance hall.
            Vector3 place = new Vector3(-13.5f,0,23);
            foreach (var text in FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
                if (text.text != null && text.text.ToUpperInvariant().Contains("ESTAÇÃO ANTIGA"))
                { text.text = "RAIZ-MÃE DO REFÚGIO"; place = new Vector3(text.transform.position.x,0,text.transform.position.z); }
            // The old service that stood there (the "santuário") gives way to the Nó.
            foreach (var old in FindObjectsByType<WorldClickTarget>(FindObjectsSortMode.None))
                if (old.Label.IndexOf("santuário",StringComparison.OrdinalIgnoreCase) >= 0) old.enabled = false;
            // The old yellow marker pillar of that service stands in the middle of the ring: away with it.
            foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name == "Marco" && new Vector2(t.position.x - place.x, t.position.z - place.z).magnitude < 3f) t.gameObject.SetActive(false);
            var station = new GameObject("No do Refugio");
            station.transform.SetParent(transform,false);
            // The use point stands on walkable ground in front of the root (never inside the building).
            station.transform.position = UnityEngine.AI.NavMesh.SamplePosition(place,out var front,6,UnityEngine.AI.NavMesh.AllAreas) ? front.position : place;
            var target = station.AddComponent<WorldClickTarget>();
            target.Configure("Raiz-Mãe do Refúgio",4.5f);
            // Clicking the building itself uses it: its own colliders, plus an invisible body inside it (the model may
            // have no collider where the player clicks, like the roots and the crown).
            WorldClickTarget.Alias.Clear();
            foreach (var c in Physics.OverlapSphere(place,4.5f,1<<9,QueryTriggerInteraction.Ignore))
                if (new Vector2(c.bounds.center.x - place.x, c.bounds.center.z - place.z).magnitude < 4f) WorldClickTarget.Alias[c] = target;
            bool found = false; var building = new Bounds(place,Vector3.zero); var pecas = new List<Renderer>();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                var b = r.bounds;
                if (r.GetComponentInParent<TownResident>() != null || r is ParticleSystemRenderer || r.GetComponent<TextMesh>() != null) continue;
                if (new Vector2(b.center.x - place.x, b.center.z - place.z).magnitude > 5f || Mathf.Max(b.size.x,b.size.z) > 22f) continue;
                if (b.max.y > .5f) pecas.Add(r); // its parts (roots, crown...) light up together
                if (b.size.y < 3f) continue;
                if (!found) { building = b; found = true; } else building.Encapsulate(b);
            }
            // Only the building itself is clickable (not the grass and the road around it); the mouse over it lights it up.
            // Every collider of the building's own parts (whatever their layer, but the ground) is the root too:
            // the click hits the outside of the building first, not the click capsule inside it.
            // (only parts standing inside the building's footprint and taller than a step: never the floor around it)
            if (found) pecas.RemoveAll(r => r.bounds.size.y < 1f || Mathf.Abs(r.bounds.center.x - building.center.x) > building.extents.x || Mathf.Abs(r.bounds.center.z - building.center.z) > building.extents.z);
            foreach (var r in pecas)
                foreach (var c in r.GetComponentsInParent<Collider>())
                    if (c.gameObject.layer != 8 && !c.isTrigger && Mathf.Max(c.bounds.size.x, c.bounds.size.z) < 22f && c.GetComponentInParent<TownResident>() == null) WorldClickTarget.Alias[c] = target;
            foreach (var c in Physics.OverlapSphere(found ? building.center : place, found ? Mathf.Max(building.extents.x, building.extents.z) : 4.5f, (1 << 0) | (1 << 9), QueryTriggerInteraction.Ignore))
                if (c.GetComponentInParent<TownResident>() == null && c.GetComponentInParent<CharacterController>() == null && (!found || (Mathf.Abs(c.bounds.center.x - building.center.x) < building.extents.x && Mathf.Abs(c.bounds.center.z - building.center.z) < building.extents.z)))
                    WorldClickTarget.Alias[c] = target;
            // The whole tree (roots on the ground too), for the arrival spot: outside all of it.
            var inteira = building; foreach (var r in pecas) if (found) inteira.Encapsulate(r.bounds);
            raizAchada = found; raizBounds = inteira;
            target.Realce = pecas.ToArray();
            BrilhoAoApontar.Criar(target, found ? building.center : place + Vector3.up * 2);
            if (found)
            {
                var body = new GameObject("CliqueDaRaiz"); body.transform.SetParent(station.transform.parent,false); body.layer = 9;
                body.transform.position = new Vector3(building.center.x,building.min.y,building.center.z);
                var capsule = body.AddComponent<CapsuleCollider>();
                capsule.radius = Mathf.Max(1f,Mathf.Min(building.extents.x,building.extents.z) * .9f);
                capsule.height = Mathf.Max(capsule.radius * 2,building.size.y); capsule.center = Vector3.up * capsule.height * .5f;
                WorldClickTarget.Alias[capsule] = target;
                WorldClickTarget.Atravessavel(capsule); // only for the click: walking is not changed
            }
            target.Interacting += actor =>
            {
                if (actor != hero.transform || !hero.Health.IsAlive || MapaDoMundo.Aberto) return;
                DescobertasDoMapa.Descobrir("refugio");
                // The bell is the Nó's signal: it rings when the root records you.
                bool first = Historia.CenaDoNo != SceneManager.GetActiveScene().name;
                Historia.GravarNo(SceneManager.GetActiveScene().name);
                // The first touch: the root records you and gives you a little of its power.
                Habilidades.Aprender("raizes");
                RaizesMaes.Conectar("refugio");
                MapaDoMundo.Abrir(this,true);
            };
            return target;
        }

        // The protector crystal in the middle of the plaza: pure sap of the web, it keeps the Breu away (that is why
        // the city is safe). It floats over the monument, turning slowly, with its own light.
        void BuildProtectorCrystal()
        {
            float top = 4f;
            var monument = GameObject.Find("Monumento");
            if (monument != null)
            {
                var renderers = monument.GetComponentsInChildren<Renderer>();
                if (renderers.Length > 0) { var b = renderers[0].bounds; foreach (var r in renderers) b.Encapsulate(r.bounds); top = b.max.y; }
            }
            var crystal = new GameObject("Cristal Protetor");
            crystal.transform.SetParent(transform,false);
            crystal.transform.position = new Vector3(0,top + 1.6f,0);
            var mesh = new Mesh { name = "Cristal" };
            const int Sides = 6; const float Up = 2.2f, Down = 1.3f, Width = .75f;
            var vertices = new List<Vector3>(); var triangles = new List<int>();
            for (int i = 0; i < Sides; i++)
            {
                float a0 = i * Mathf.PI * 2 / Sides, a1 = (i + 1) * Mathf.PI * 2 / Sides;
                var p0 = new Vector3(Mathf.Cos(a0) * Width,0,Mathf.Sin(a0) * Width); var p1 = new Vector3(Mathf.Cos(a1) * Width,0,Mathf.Sin(a1) * Width);
                int v = vertices.Count; vertices.Add(Vector3.up * Up); vertices.Add(p1); vertices.Add(p0); triangles.AddRange(new[] { v,v + 1,v + 2 });
                v = vertices.Count; vertices.Add(Vector3.down * Down); vertices.Add(p0); vertices.Add(p1); triangles.AddRange(new[] { v,v + 1,v + 2 });
            }
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            crystal.AddComponent<MeshFilter>().sharedMesh = mesh;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var color = new Color(.45f,1f,.88f);
            material.SetColor("_BaseColor",new Color(color.r,color.g,color.b,1));
            material.SetFloat("_Smoothness",.9f);
            material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor",color * 1.6f);
            var renderer = crystal.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var lamp = new GameObject("Luz do Cristal").AddComponent<Light>();
            lamp.transform.SetParent(crystal.transform,false);
            lamp.type = LightType.Point; lamp.color = color; lamp.range = 14; lamp.intensity = 2.2f; lamp.shadows = LightShadows.None;
            crystal.AddComponent<CristalProtetor>();
        }

        public void EnterCatacombInstance()
        {
            if (travelling || !hero.Health.IsAlive) return; // test phase: always open
            TravelTo("CatacumbasDasMares");
        }

        int GuardsOf(int camp){int count=0;foreach(var e in definition.camps[camp].enemies)if(e!=null&&e.kind!=EnemyKind.Boss)count++;return count;}

        void ConfigureCatacombTestRoom()
        {
            var original = definition;
            testRoom = Instantiate(original);
            definition = testRoom;
            var oldCamp = original.camps[0];
            var center = oldCamp.center;
            definition.refuge = center + new Vector3(0,.06f,-4);
            definition.portal = center + new Vector3(0,.06f,5);
            definition.route = new[] { definition.refuge, center, definition.portal };
            definition.connections = Array.Empty<RegionConnection>();
            definition.landmarks = Array.Empty<RegionLandmark>();
            // With a boss in the camp the room is bigger (room to dodge its charge) and holds the whole camp.
            bool hasBoss = Array.Exists(oldCamp.enemies, e => e != null && e.kind == EnemyKind.Boss);
            float halfX = hasBoss ? 10 : 8, halfZ = hasBoss ? 8.5f : 7.5f;
            definition.bounds = new Bounds(center,new Vector3(halfX*2,10,halfZ*2));
            definition.activeEnemyLimit = hasBoss ? 3 : 2;
            definition.camps = new[]
            {
                new RegionCampDefinition
                {
                    label = oldCamp.label,
                    center = center,
                    spawns = hasBoss ? oldCamp.spawns : new[] { oldCamp.spawns[0],oldCamp.spawns[1] },
                    enemies = hasBoss ? oldCamp.enemies : new[] { oldCamp.enemies[0],oldCamp.enemies[1] }
                }
            };

            testRoomWallMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            testRoomWallMaterial.SetColor("_BaseColor",new Color(.21f,.29f,.32f));
            BuildTestRoomWall(center + Vector3.left * halfX,new Vector3(.45f,2.1f,halfZ*2));
            BuildTestRoomWall(center + Vector3.right * halfX,new Vector3(.45f,2.1f,halfZ*2));
            BuildTestRoomWall(center + Vector3.forward * halfZ,new Vector3(halfX*2,2.1f,.45f));
            BuildTestRoomWall(center + Vector3.back * halfZ,new Vector3(halfX*2,2.1f,.45f));
        }

        void BuildTestRoomWall(Vector3 point, Vector3 size)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Limite da sala de teste";
            wall.layer = 9;
            wall.transform.SetParent(transform,false);
            wall.transform.position = point + Vector3.up * (size.y * .5f);
            wall.transform.localScale = size;
            wall.GetComponent<Renderer>().sharedMaterial = testRoomWallMaterial;
        }

        public bool ClaimCatacombCard(int card)
        {
            if (!IsCatacombInstance || !PortalReady || travelling || CardsFinalized || !hero.Health.IsAlive ||
                CardsRevealed >= CatacombPicks || card < 0 || card >= cardOrder.Length || revealedCards[card])
                return false;
            revealedCards[card] = true;
            CardsRevealed++;
            return true;
        }

        public bool FinalizeCatacombCards()
        {
            if (!IsCatacombInstance || !PortalReady || travelling || CardsFinalized || claimingCard || !hero.Health.IsAlive) return false;
            var service = regionalInventory?.Service;
            if (service == null) return false;
            while (CardsRevealed < CatacombPicks)
            {
                int candidate = UnityEngine.Random.Range(0,cardOrder.Length-CardsRevealed);
                for (int i = 0; i < cardOrder.Length; i++)
                {
                    if (revealedCards[i]) continue;
                    if (candidate-- != 0) continue;
                    ClaimCatacombCard(i);
                    break;
                }
            }

            int first = Array.IndexOf(revealedCards,true);
            int second = Array.IndexOf(revealedCards,true,first+1);
            bool duplicateRune = service.TemCinto;
            claimingCard = true;
            bool saved = service.ClaimCatacombCards(cardOrder[first],cardOrder[second]);
            claimingCard = false;
            if (!saved) return false;
            if (duplicateRune)
            {
                if (cardOrder[first] == RuneCard) cardOrder[first] = 60;
                if (cardOrder[second] == RuneCard) cardOrder[second] = 60;
            }
            CardsFinalized = true;
            return true;
        }

        public void LeaveCatacombInstance()
        {
            if (IsCatacombInstance && CardsFinalized) TravelTo("RefugioUltimoSino");
        }

        public void Respawn()
        {
            Dismount();hero.GetComponent<ArenaInput>().Desktop?.Cancel();hero.ResetHero();
            // The root that recorded you pulls you back to its Nó (instances keep their own start).
            string noScene = Historia.CenaDoNo, here = SceneManager.GetActiveScene().name;
            if (!IsCatacombInstance && !string.IsNullOrEmpty(noScene) && noScene != here && Application.CanStreamedLevelBeLoaded(noScene))
            { Historia.RenascerNoNo = true; AreasDoMundo.VindoDe = null; TravelTo(noScene); return; }
            bool city = mapStation != null && (noScene == here || string.IsNullOrEmpty(noScene));
            // A city with a Raiz-Mãe built while playing (Vila da Foz): you rise again in front of it.
            hero.GetComponent<PlayerMotor>().Teleport(city ? RenascerSpot : RaizesMaes.PontoAqui ?? definition.refuge,Quaternion.identity);
            follow.Snap();Changed?.Invoke();
            if (city) IriaCuidou();
        }
        public void Viajar(string scene) => TravelTo(scene);
        public void ChegarEm(Vector3 position,Quaternion rotation){hero.GetComponent<PlayerMotor>().Teleport(position,rotation);follow.Snap();}
        // In the wild there is no free rest (only in cities).
        bool CanRest => !AreasDoMundo.Selvagem(SceneManager.GetActiveScene().name);
        public void ReturnToStartMenu() => TravelTo("Inicio");
        // A scene that is not in the game (anymore): stay, instead of a red error.
        void TravelTo(string scene){if(travelling||!Application.CanStreamedLevelBeLoaded(scene))return;travelling=true;montadoNaViagem=IsMounted&&hero.Health.IsAlive;hero.GetComponent<ArenaInput>().BlockCommands(true);SceneManager.LoadSceneAsync(scene); }
        void OnDestroy(){Health.DamageTaken-=DanoNaMontaria;if(mountMetal!=null)Destroy(mountMetal);if(mountCrystal!=null)Destroy(mountCrystal);if(testRoom!=null)Destroy(testRoom);if(testRoomWallMaterial!=null)Destroy(testRoomWallMaterial);if(goldMaterial!=null)Destroy(goldMaterial);if(altarMaterial!=null)Destroy(altarMaterial);if(enemies!=null)enemies.Died-=EnemyDied;if(hero!=null)hero.Changed-=HeroChanged;ownership.Clear();}
    }

    // Turns slowly and floats up and down (the protector crystal of the city).
    public sealed class CristalProtetor:MonoBehaviour
    {
        Vector3 start;
        void Start()=>start=transform.position;
        void Update(){transform.Rotate(0,25*Time.deltaTime,0,Space.World);transform.position=start+Vector3.up*Mathf.Sin(Time.time*1.1f)*.25f;}
    }
}
