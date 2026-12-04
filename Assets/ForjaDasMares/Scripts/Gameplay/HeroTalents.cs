using System;
using System.Collections.Generic;
using UnityEngine;
namespace ForjaDasMares
{
    // Old attribute talents (kept only so old saves and the catalog still load; they give nothing since 03/12/2026).
    public enum TalentId { Vitality, Might, Guard, Haste, Precision, Focus }
    [Serializable] public sealed class TalentRule
    {public TalentId id;public string displayName;public ItemStat stat;public float perRank;public int maximumRank=5;public Sprite icon;[TextArea]public string description;}
    // What a hero bought in the talent tree. "escolhas" = ids of the tree (ArvoreDeTalentos); "ranks" is the old system.
    [Serializable] public sealed class HeroTalentAllocation
    {public string heroId;public int[] ranks=new int[6];public List<string> escolhas=new List<string>();}

    // One talent of the tree: it changes how one ability works.
    public sealed class Talento
    {
        public string id, habilidade, nome, texto;
        public bool grande;
        public int Custo => grande ? ArvoreDeTalentos.CustoGrande : 1;
    }

    // The talent tree (Fabricio, 03/12/2026): the level points no longer give fixed attributes (those come from items,
    // Forge and Refine). They change how the abilities behave, so two players with the same ability play differently.
    // Every ability has 3 upgrades (1 point each, any of them) and 2 big choices (3 points, only ONE of the two, and only
    // after 2 upgrades of that ability). The points never reach everything: choosing is the game.
    public static class ArvoreDeTalentos
    {
        public const int CustoGrande = 3, MelhoriasParaGrande = 2;
        static Talento M(string hab, int n, string nome, string texto) => new Talento { id = hab + ".m" + n, habilidade = hab, nome = nome, texto = texto };
        static Talento G(string hab, int n, string nome, string texto) => new Talento { id = hab + ".g" + n, habilidade = hab, nome = nome, texto = texto, grande = true };

        public static readonly Talento[] Todos =
        {
            // Raízes
            M("raizes",1,"Raízes Fundas","Prendem 1 s a mais."),
            M("raizes",2,"Espinhos","Quem está preso toma meio golpe por segundo."),
            M("raizes",3,"Raízes Largas","A área fica 40% maior."),
            G("raizes",1,"Jardim Vivo","As raízes ficam no chão por 4 s e prendem quem entrar."),
            G("raizes",2,"Abraço da Terra","Antes de prender, as raízes puxam todos para o centro."),
            // Marca do Raio
            M("marca",1,"Carga Alta","O golpe marcado dá +100% em vez de +60%."),
            M("marca",2,"Marca Dupla","A marca aguenta 2 golpes antes de sumir."),
            M("marca",3,"Faísca Saltitante","Quando a marca estoura, ela pula para um inimigo perto."),
            G("marca",1,"Tempestade","Quando a marca estoura, cai um raio em área (3 m)."),
            G("marca",2,"Para-raios","Marca todos em volta de uma vez, mas o bônus cai para +40%."),
            // Brasa
            M("brasa",1,"Chama Forte","Quem queima recebe +30% de dano (em vez de +20%)."),
            M("brasa",2,"Fogo Lento","Dura 8 s em vez de 5."),
            M("brasa",3,"Labareda","A área fica 50% maior."),
            G("brasa",1,"Pira","Deixa fogo no chão por 4 s: queima quem passar."),
            G("brasa",2,"Combustão","3 s depois, a brasa explode em quem ela pegou (área de 2,5 m)."),
            // Bolha d'Água
            M("bolha",1,"Bolha Grossa","Segura 50% a mais (perto: o bloqueio dura mais)."),
            M("bolha",2,"Devolução","Perto: devolve todo o golpe bloqueado. Longe: a bolha estoura empurrando quando quebra."),
            M("bolha",3,"Água Rápida","Espera 30% menor."),
            G("bolha",1,"Prisão de Água","Prende o inimigo mais perto numa bolha: fica parado 2 s."),
            G("bolha",2,"Maré Protetora","Perto: o bloqueio vale para todos os aliados em 6 m. Longe: a bolha alcança aliados até 10 m."),
            // Brotar
            M("brotar",1,"Seiva Forte","Cura 50% a mais."),
            M("brotar",2,"Seiva Longa","Dura 3 s a mais."),
            M("brotar",3,"Raiz Amiga","Também solta você de quem te prende ou deixa lento."),
            G("brotar",1,"Árvore da Vida","Planta uma arvorezinha que cura todos em volta por 8 s."),
            G("brotar",2,"Seiva Roubada","Por 6 s, cada golpe que você dá cura 15% do dano causado."),
            // Pele de Gelo
            M("gelo",1,"Gelo Duro","Protege 45% em vez de 30%."),
            M("gelo",2,"Frio Cortante","Seus golpes deixam 70% mais lento (em vez de 50%)."),
            M("gelo",3,"Inverno Longo","Dura 3 s a mais."),
            G("gelo",1,"Armadura de Espinhos","Quem te bate fica lento e toma um pouco de dano de volta."),
            G("gelo",2,"Explosão Gélida","Quando acaba, explode e prende os inimigos em 4 m por 1,5 s."),
            // Quebra-Couraça
            M("couraca",1,"Rachadura Longa","Dura 2 s a mais."),
            M("couraca",2,"Rachadura Larga","A área fica 30% maior."),
            M("couraca",3,"Pernas Pesadas","Também deixa 40% mais lento."),
            G("couraca",1,"Estilhaços","Cada golpe da arma num inimigo rachado solta estilhaços em 2 vizinhos."),
            G("couraca",2,"Sentença","Pega só um inimigo, mas dura 10 s e ele toma +25% de todo dano."),
            // Investida
            M("investida",1,"Mais Longe","Vai 50% mais longe."),
            M("investida",2,"Derrubada Pesada","Perto: derruba 1,6 s. Longe: o vento deixa lento."),
            M("investida",3,"Embalo","Se acertar alguém, a espera cai pela metade."),
            G("investida",1,"Cometa","No fim, uma explosão em área (3 m)."),
            G("investida",2,"Atravessar","Perto: atravessa todos no caminho dando um golpe em cada (sem derrubar). Longe: pula para a frente, não para trás."),
            // Corrente
            M("corrente",1,"Corrente Longa","Dura 2 s a mais."),
            M("corrente",2,"Choque","Quem está preso toma meio golpe por segundo."),
            M("corrente",3,"Três Elos","Pega até 3 inimigos."),
            G("corrente",1,"Puxão Final","Quando acaba, puxa todos para você e atordoa 1 s."),
            G("corrente",2,"Elo de Vida","Você se cura com 10% do dano que causa em quem está preso."),
            // Pulo de Ataque
            M("salto",1,"Pouso Pesado","O impacto dá 50% a mais."),
            M("salto",2,"Atordoar","O impacto atordoa 0,8 s."),
            M("salto",3,"Pulo Duplo","Dá para pular de novo em até 3 s."),
            G("salto",1,"Cratera","Onde cai, o chão deixa os inimigos 50% mais lentos por 4 s."),
            G("salto",2,"Volta Segura","3 s depois, você volta para onde estava antes do pulo."),
            // Parede de Vento
            M("parede",1,"Vento Forte","A parede dura 2 s a mais."),
            M("parede",2,"Parede Larga","A parede fica 50% mais larga."),
            M("parede",3,"Rajada de Volta","Cada tiro que a parede destrói volta como um tiro de vento contra o inimigo mais perto."),
            G("parede",1,"Ciclone Preso","A parede vira um anel em volta de você: nada atravessa de nenhum lado."),
            G("parede",2,"Corredor","Aliados que atravessam a parede ficam 40% mais rápidos e protegidos por 3 s."),
            // Redemoinho
            M("redemoinho",1,"Olho do Furacão","Puxa de 50% mais longe."),
            M("redemoinho",2,"Moedor","Dá o dobro de dano enquanto puxa."),
            M("redemoinho",3,"Tontura","Quem sai do redemoinho fica lento por 2 s."),
            G("redemoinho",1,"Explosão Final","No fim, explode jogando todos para longe."),
            G("redemoinho",2,"Prisão de Vento","No fim, prende todos no centro por 1,5 s."),
            // Sopro
            M("sopro",1,"Sopro Largo","O cone (ou a linha) fica 40% maior."),
            M("sopro",2,"Exposto","Quem perde os buffs não pode ganhar outros por 4 s."),
            M("sopro",3,"Fôlego Roubado","Cada buff apagado te devolve 10 de Fôlego."),
            G("sopro",1,"Furacão de Frente","Joga o dobro de longe e quem bater numa parede fica atordoado 1 s."),
            G("sopro",2,"Ar Puro","Também apaga os estados ruins seus e dos aliados perto."),
            // Arma Encantada
            M("encantar",1,"Encanto Longo","Dura 4 s a mais."),
            M("encantar",2,"Mais Alcance","Longe: +2 ricochetes. Perto: a onda vai 3 m mais longe."),
            M("encantar",3,"Força do Encanto","Ricochetes e ondas dão 90% do golpe (em vez de 60%)."),
            G("encantar",1,"Corte Que Prende","Ricochetes e ondas prendem por 0,5 s."),
            G("encantar",2,"Golpe Duplo","Cada golpe que acerta solta um segundo ataque (um tiro em outro inimigo, ou 2 ondas em V), sem ricochete."),
        };

        static Dictionary<string, Talento> porId;
        public static Talento Find(string id)
        {
            if (porId == null) { porId = new Dictionary<string, Talento>(); foreach (var t in Todos) porId[t.id] = t; }
            return id != null && porId.TryGetValue(id, out var x) ? x : null;
        }
        public static List<Talento> DaHabilidade(string habilidade)
        { var list = new List<Talento>(); foreach (var t in Todos) if (t.habilidade == habilidade) list.Add(t); return list; }
        public static int MelhoriasCompradas(IList<string> escolhas, string habilidade)
        { int n = 0; if (escolhas != null) foreach (var id in escolhas) { var t = Find(id); if (t != null && !t.grande && t.habilidade == habilidade) n++; } return n; }
        public static string GrandeEscolhida(IList<string> escolhas, string habilidade)
        { if (escolhas != null) foreach (var id in escolhas) { var t = Find(id); if (t != null && t.grande && t.habilidade == habilidade) return id; } return null; }
        // Why this talent can't be bought now (null = it can).
        public static string MotivoSem(IList<string> escolhas, string id, int pontosLivres)
        {
            var t = Find(id); if (t == null) return "Talento desconhecido.";
            if (escolhas != null && escolhas.Contains(id)) return "Você já tem esse talento.";
            if (pontosLivres < t.Custo) return "Faltam pontos (custa " + t.Custo + ").";
            if (t.grande)
            {
                if (MelhoriasCompradas(escolhas, t.habilidade) < MelhoriasParaGrande) return "Precisa de " + MelhoriasParaGrande + " melhorias desta habilidade antes.";
                if (GrandeEscolhida(escolhas, t.habilidade) != null) return "Só uma grande escolha por habilidade.";
            }
            return null;
        }
    }

    // The talents of the hero playing on this device, for the abilities to read while they run (set by the HUD from
    // the profile, ArvoreDeTalentos/TalentosDoHeroi).
    public static class Talentos
    {
        static readonly HashSet<string> ativos = new HashSet<string>();
        public static bool Tem(string id) => ativos.Contains(id);
        public static void Definir(IEnumerable<string> ids) { ativos.Clear(); if (ids != null) foreach (var id in ids) ativos.Add(id); }
    }

    public static class HeroTalents
    {
        public static TalentRule[] Defaults()=>new[]{
            Rule(TalentId.Vitality,"Vigor",ItemStat.Health,8),Rule(TalentId.Might,"Força",ItemStat.Damage,.025f),
            Rule(TalentId.Guard,"Tenacidade",ItemStat.Defense,4),Rule(TalentId.Haste,"Agilidade",ItemStat.AttackSpeed,.025f),
            Rule(TalentId.Precision,"Precisão",ItemStat.CriticalChance,.015f),Rule(TalentId.Focus,"Disciplina",ItemStat.CooldownReduction,.02f)};
        static TalentRule Rule(TalentId id,string name,ItemStat stat,float value)=>new TalentRule{id=id,displayName=name,stat=stat,perRank=value};
        public static HeroTalentAllocation Allocation(PlayerProfile profile,string hero)
        {if(profile.talents!=null)foreach(var set in profile.talents)if(set.heroId==hero)return set;return null;}
        // The old attribute talents give nothing any more (03/12/2026).
        public static int Rank(PlayerProfile profile,string hero,TalentId id)=>0;
        public static List<string> Escolhas(PlayerProfile profile,string hero)=>Allocation(profile,hero)?.escolhas??new List<string>();
        public static bool Tem(PlayerProfile profile,string hero,string id)=>Escolhas(profile,hero).Contains(id);
        // Points spent = the cost of the talents in the tree (the old ranks are free again).
        public static int Spent(PlayerProfile profile,string hero){int count=0;foreach(var id in Escolhas(profile,hero)){var t=ArvoreDeTalentos.Find(id);if(t!=null)count+=t.Custo;}return count;}
        public static int Available(PlayerProfile profile,string hero,ProgressionCatalog catalog)=>Mathf.Max(0,ProgressionStats.Level(profile.experience,catalog.maximumLevel)-1-Spent(profile,hero));
        public static string Signature(PlayerProfile profile,string hero){var set=Allocation(profile,hero);return set==null?"":string.Join(",",Escolhas(profile,hero));}
        public static int ResetCost(PlayerProfile profile,string hero,ProgressionCatalog catalog)=>Spent(profile,hero)*catalog.talentResetGold;
    }
}
