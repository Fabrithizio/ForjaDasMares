using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // The missions of the game, read from the story steps (Historia), so there is only one saved state.
    // Several can be in progress at once. The player picks up to 3 to follow in the "Acompanhamento" panel.
    public static class Missoes
    {
        public enum Tipo { Principal, Secundaria }
        public sealed class Objetivo { public string texto; public int tem, precisa; public bool feito; }
        public sealed class Missao
        {
            public string id, npc, titulo, quem, descricao, recompensa, recurso; public Tipo tipo;
            // Where it happens (for the count per place in the journal). Secret = found in the world: it only counts once started.
            public string lugar = "refugio"; public bool secreta;
            public Func<bool> aceita, feita; public Func<List<Objetivo>> objetivos; public Func<string> linha;
            // When the person can offer it (null = always). Before that, no "!" over their head.
            public Func<bool> disponivel;
        }

        static Objetivo Junta(string nome, string recurso, int precisa, bool entregue)
        {
            int n = entregue ? precisa : Mathf.Min(precisa, Recursos.Quantos(recurso));
            return new Objetivo { texto = nome, tem = n, precisa = precisa, feito = n >= precisa };
        }
        static Objetivo Passo(string texto, bool feito) => new Objetivo { texto = texto, feito = feito };

        public static readonly List<Missao> Todas = new List<Missao>
        {
            new Missao
            {
                id = "nascente", lugar = "nascente", npc = "Nara", tipo = Tipo.Principal, titulo = "A Nascente do Rio", quem = "Nara · tenda, no Refúgio",
                descricao = "O rio está escurecendo e os bichos perto dele foram tomados pelo Breu. A Nara acha que vem de cima, da Nascente. Vá até lá e só olhe. Volte inteiro.",
                recompensa = "Descobrir o que está escurecendo o rio. Da Liga: um elmo e 80 de ouro.",
                aceita = () => Historia.Feito("m4_aceita"), feita = () => Habilidades.Aprendeu("rajada"),
                objetivos = () => new List<Objetivo> { Passo("Chegue à Nascente do Rio (saída sul, rio acima)", Historia.Feito("m4_chegou")), Passo("Descubra o que está escurecendo o rio", Historia.Feito("m4_fonte")), Passo("Conte à Nara", Habilidades.Aprendeu("rajada")) },
                linha = () => Historia.Feito("m4_fonte") ? "Volte ao Refúgio e conte à Nara." : Historia.Feito("m4_chegou") ? "Descubra o que escurece o rio (Poço da Nascente)." : "Vá até a Nascente do Rio (saída sul)."
            },
            new Missao
            {
                id = "ervas", npc = "Iria", recurso = Recursos.ErvaLuz, tipo = Tipo.Secundaria, titulo = "Erva para a Iria", quem = "Iria · fonte do Refúgio",
                descricao = "Acabou a erva-luz da Iria, e sem ela não tem poção pra quem sai ferido. São plantinhas que brilham no campo, logo fora da muralha.",
                recompensa = "2 Poções de cura e a receita de poção.",
                aceita = () => Historia.Feito("m1_aceita"), feita = () => Historia.Feito("m1_feita"),
                objetivos = () => { bool f = Historia.Feito("m1_feita"); var o = Junta("Colha Erva-luz", Recursos.ErvaLuz, Historia.ErvasPedidas, f); return new List<Objetivo> { o, Passo("Entregue as ervas à Iria", f) }; },
                linha = () => { int n = Recursos.Quantos(Recursos.ErvaLuz); return n < Historia.ErvasPedidas ? "Erva-luz (fora da muralha): " + n + "/" + Historia.ErvasPedidas : "Leve as ervas à Iria (fonte)."; }
            },
            new Missao
            {
                id = "carne", npc = "Brás", recurso = Recursos.Carne, tipo = Tipo.Secundaria, titulo = "Carne para o Brás", quem = "Brás · feira do Refúgio",
                descricao = "Ninguém mais caça perto do rio: os bichos de lá ficaram de olho roxo e atacam quem passa. A cidade está sem carne.",
                recompensa = "60 de ouro.",
                aceita = () => Historia.Feito("m2_aceita"), feita = () => Historia.Feito("m2_feita"),
                objetivos = () => { bool f = Historia.Feito("m2_feita"); return new List<Objetivo> { Junta("Cace bichos tomados perto do rio (sul)", Recursos.Carne, Historia.CarnesPedidas, f), Passo("Entregue a carne ao Brás", f) }; },
                linha = () => { int n = Recursos.Quantos(Recursos.Carne); return n < Historia.CarnesPedidas ? "Carne (bichos do rio): " + n + "/" + Historia.CarnesPedidas : "Leve a carne ao Brás (feira)."; }
            },
            new Missao
            {
                id = "couro", npc = "Téo", recurso = Recursos.Couro, tipo = Tipo.Secundaria, titulo = "Couro para o Téo", quem = "Téo · forja do Refúgio",
                descricao = "O couro dos bichos tomados pelo Breu fica duro feito casca. O Téo quer três para fazer uma peça para você.",
                recompensa = "Um manto de couro (já vestido).",
                aceita = () => Historia.Feito("m3_aceita"), feita = () => Historia.Feito("m3_feita"),
                objetivos = () => { bool f = Historia.Feito("m3_feita"); return new List<Objetivo> { Junta("Junte couro dos bichos tomados", Recursos.Couro, Historia.CourosPedidos, f), Passo("Leve o couro ao Téo", f) }; },
                linha = () => { int n = Recursos.Quantos(Recursos.Couro); return n < Historia.CourosPedidos ? "Couro (bichos do rio): " + n + "/" + Historia.CourosPedidos : "Leve o couro ao Téo (forja)."; }
            },
            new Missao
            {
                // Found in the world (a note at the abandoned Liga camp in the Nascente), not given by anyone.
                id = "liga", lugar = "nascente", secreta = true, npc = "", tipo = Tipo.Secundaria, titulo = "Estandartes da Liga", quem = "Bilhete · acampamento da Liga, Nascente do Rio",
                descricao = "Um bilhete velho no acampamento abandonado da Liga: uma patrulha marcou o caminho com três estandartes antes de sumir. Achar os três pode contar o que aconteceu com ela.",
                recompensa = "60 de ouro e o que a patrulha deixou.",
                aceita = () => Historia.Feito("m5_aceita"), feita = () => Historia.Feito("m5_feita"),
                objetivos = () => { int n = NascenteDoRio.EstandartesAchados; return new List<Objetivo> { new Objetivo { texto = "Ache os estandartes da patrulha", tem = n, precisa = 3, feito = n >= 3 } }; },
                linha = () => "Estandartes da Liga (Nascente): " + NascenteDoRio.EstandartesAchados + "/3"
            },
            // ---- The six side missions of the Nascente do Rio (approved 03–04/12/2026) ----
            new Missao
            {
                id = "peixes", lugar = "nascente", npc = "Iria", tipo = Tipo.Secundaria, titulo = "Sementes de Luz", quem = "Iria · fonte do Refúgio",
                descricao = "A Iria ouviu que nos vaus da Nascente ainda brotam sementes que brilham. Uma pitada delas deixa a poção mais forte. Ela quer quatro, e jura que a planta dá outras.",
                recompensa = "3 Poções de cura e 40 de ouro.",
                disponivel = () => Historia.Feito("m4_aceita"),
                aceita = () => Historia.Feito("n1_aceita"), feita = () => Historia.Feito("n1_feita"),
                objetivos = () => { bool f = Historia.Feito("n1_feita"); int n = f ? NascenteDoRio.EscamasPedidas : Mathf.Min(NascenteDoRio.EscamasPedidas, NascenteDoRio.EscamasAchadas); return new List<Objetivo> { new Objetivo { texto = "Colha sementes de luz (vaus da Nascente)", tem = n, precisa = NascenteDoRio.EscamasPedidas, feito = n >= NascenteDoRio.EscamasPedidas }, Passo("Leve as escamas à Iria", f) }; },
                linha = () => NascenteDoRio.EscamasAchadas < NascenteDoRio.EscamasPedidas ? "Sementes de luz (vaus da Nascente): " + NascenteDoRio.EscamasAchadas + "/" + NascenteDoRio.EscamasPedidas : "Leve as sementes à Iria (fonte)."
            },
            new Missao
            {
                id = "javali", lugar = "nascente", npc = "Brás", tipo = Tipo.Secundaria, titulo = "O Javali-Rei", quem = "Brás · feira do Refúgio",
                descricao = "Um javali do tamanho de uma carroça manda nos bichos tomados do noroeste da Nascente. Os outros andam em bando atrás dele. O Brás quer o ninho limpo para os caçadores voltarem.",
                recompensa = "Uma veste nova (incomum) e 60 de ouro.",
                disponivel = () => Historia.Feito("m4_aceita") && Historia.Feito("m2_feita"),
                aceita = () => Historia.Feito("n2_aceita"), feita = () => Historia.Feito("n2_feita"),
                objetivos = () => new List<Objetivo> { Passo("Derrote o Javali-Rei (Ninho, noroeste da Nascente)", Historia.Feito("n2_rei")), Passo("Conte ao Brás", Historia.Feito("n2_feita")) },
                linha = () => Historia.Feito("n2_rei") ? "Conte ao Brás (feira)." : "Javali-Rei (Ninho, noroeste da Nascente)."
            },
            new Missao
            {
                id = "carroca", lugar = "nascente", npc = "Téo", tipo = Tipo.Secundaria, titulo = "A Carroça Tombada", quem = "Téo · forja do Refúgio",
                descricao = "A carroça que trazia as ferramentas boas do Téo tombou perto das Pedras Partidas, e um bando tomou conta do lugar. Sem martelo, tenaz e lima, ele não faz peça boa.",
                recompensa = "Um par de botas feito pelo Téo (incomum).",
                disponivel = () => Historia.Feito("m4_aceita") && Historia.Feito("m3_feita"),
                aceita = () => Historia.Feito("n3_aceita"), feita = () => Historia.Feito("n3_feita"),
                objetivos = () => { bool f = Historia.Feito("n3_feita"); int n = f ? 3 : NascenteDoRio.FerramentasAchadas; return new List<Objetivo> { new Objetivo { texto = "Recupere as ferramentas (Pedras Partidas, leste)", tem = n, precisa = 3, feito = n >= 3 }, Passo("Leve as ferramentas ao Téo", f) }; },
                linha = () => NascenteDoRio.FerramentasAchadas < 3 ? "Ferramentas do Téo (Pedras Partidas): " + NascenteDoRio.FerramentasAchadas + "/3" : "Leve as ferramentas ao Téo (forja)."
            },
            new Missao
            {
                // Found in the world: the notes of Dito, the ferryman.
                id = "vozes", lugar = "nascente", secreta = true, npc = "", tipo = Tipo.Secundaria, titulo = "Vozes nos Juncos", quem = "Bilhetes · Trilha dos Juncos, Nascente do Rio",
                descricao = "Bilhetes molhados de um barqueiro chamado Dito, espalhados pelo caminho. Ele ouvia vozes nos juncos. Ler todos pode contar para onde ele foi.",
                recompensa = "50 de ouro e o que o Dito descobriu.",
                aceita = () => Historia.Feito("n4_aceita"), feita = () => Historia.Feito("n4_feita"),
                objetivos = () => { int n = NascenteDoRio.BilhetesAchados; return new List<Objetivo> { new Objetivo { texto = "Ache os bilhetes do Dito", tem = n, precisa = 3, feito = n >= 3 } }; },
                linha = () => "Bilhetes do Dito (Nascente): " + NascenteDoRio.BilhetesAchados + "/3"
            },
            new Missao
            {
                id = "amostra", lugar = "nascente", npc = "Nara", tipo = Tipo.Secundaria, titulo = "Amostra do Breu", quem = "Nara · tenda, no Refúgio",
                descricao = "A Nara está tentando entender o Breu, e quem sabe um dia fazer algo contra ele. Ela precisa de um pouco dele: raspe da parede de Breu da Fenda, a nordeste da Nascente. Sem entrar.",
                recompensa = "80 de ouro da Liga. E o começo de alguma coisa.",
                aceita = () => Historia.Feito("n5_aceita"), feita = () => Historia.Feito("n5_feita"),
                objetivos = () => new List<Objetivo> { Passo("Raspe uma amostra da parede de Breu (Fenda, nordeste da Nascente)", Historia.Feito("n5_amostra")), Passo("Leve a amostra à Nara", Historia.Feito("n5_feita")) },
                linha = () => Historia.Feito("n5_amostra") ? "Leve a amostra do Breu à Nara." : "Amostra do Breu (Fenda, nordeste da Nascente)."
            },
            new Missao
            {
                // Found in the world: Dito's note at the broken crossing.
                id = "vau", lugar = "nascente", secreta = true, npc = "", tipo = Tipo.Secundaria, titulo = "Pedras do Vau", quem = "Recado · travessia caída, Nascente do Rio",
                descricao = "As pedras da travessia do Vau das Pedras foram levadas pelo rio. Com elas de volta, o caminho para o leste fica muito mais curto.",
                recompensa = "40 de ouro e a travessia aberta.",
                aceita = () => Historia.Feito("n6_aceita"), feita = () => Historia.Feito("n6_feita"),
                objetivos = () => { int n = NascenteDoRio.PedrasAchadas, t = NascenteDoRio.PedrasDoVau.Length; return new List<Objetivo> { new Objetivo { texto = "Ache as pedras lisas (margem oeste, rio acima)", tem = n, precisa = t, feito = n >= t }, Passo("Recoloque as pedras na travessia", Historia.Feito("n6_feita")) }; },
                linha = () => NascenteDoRio.PedrasAchadas < NascenteDoRio.PedrasDoVau.Length ? "Pedras lisas (Nascente, margem oeste): " + NascenteDoRio.PedrasAchadas + "/" + NascenteDoRio.PedrasDoVau.Length : "Recoloque as pedras na travessia caída."
            },
            // ---- People out in the Nascente (04/12/2026) ----
            new Missao
            {
                id = "zeca", lugar = "nascente", npc = "Zeca", tipo = Tipo.Secundaria, titulo = "Chifres para o Zeca", quem = "Zeca · caçador, perto do Ninho (Nascente)",
                descricao = "O Zeca espera o Javali-Rei sair do ninho há três dias. Ele só sai com berrante, e berrante bom se faz com chifre dos cervos mansos em volta do Refúgio.",
                recompensa = "50 de ouro e o truque para fugir da investida do Javali-Rei.",
                aceita = () => Historia.Feito("n7_aceita"), feita = () => Historia.Feito("n7_feita"),
                objetivos = () => { bool f = Historia.Feito("n7_feita"); return new List<Objetivo> { Junta("Chifres de cervo (campos do Refúgio)", Recursos.Chifre, NascenteDoRio.ChifresDoZeca, f), Passo("Leve os chifres ao Zeca (Nascente)", f) }; },
                linha = () => Recursos.Quantos(Recursos.Chifre) < NascenteDoRio.ChifresDoZeca ? "Chifres para o Zeca (cervos do Refúgio): " + Recursos.Quantos(Recursos.Chifre) + "/" + NascenteDoRio.ChifresDoZeca : "Leve os chifres ao Zeca (Nascente, perto do Ninho)."
            },
            new Missao
            {
                id = "olavo", lugar = "nascente", npc = "Olavo", tipo = Tipo.Secundaria, titulo = "Os Espiões da Liga", quem = "Olavo · casebre a leste da Nascente",
                descricao = "O Olavo jura que a Liga está fincando bandeiras na Nascente para tomar a terra. Ele quer saber o que está escrito nelas.",
                recompensa = "Um amuleto feito pelo Olavo e 30 de ouro.",
                aceita = () => Historia.Feito("n8_aceita"), feita = () => Historia.Feito("n8_feita"),
                objetivos = () => new List<Objetivo> { new Objetivo { texto = "Leia as bandeiras da Liga", tem = NascenteDoRio.EstandartesAchados, precisa = 3, feito = Historia.Feito("m5_feita") }, Passo("Conte ao Olavo", Historia.Feito("n8_feita")) },
                linha = () => Historia.Feito("m5_feita") ? "Conte ao Olavo o que leu (casebre, leste da Nascente)." : "Bandeiras da Liga (Nascente): " + NascenteDoRio.EstandartesAchados + "/3"
            },
            new Missao
            {
                id = "trilhos", lugar = "trilhos", npc = "Nara", tipo = Tipo.Principal, titulo = "Os Trilhos Velhos", quem = "Nara · tenda, no Refúgio",
                descricao = "Uma patrulha da Liga foi pelos Trilhos Velhos há dez dias e não voltou. Os trilhos levam à Estação Antiga, onde há uma Raiz-Mãe que talvez saiba de onde vêm os Chegados. Siga a linha de ferro e ache a patrulha.",
                recompensa = "100 de ouro da Liga e o caminho para a Estação Antiga.",
                aceita = () => Historia.Feito("m6_aceita"), feita = () => Historia.Feito("m6_feita"),
                objetivos = () => new List<Objetivo> { Passo("Chegue aos Trilhos Velhos (Nascente, saída sudoeste)", Historia.Feito("m6_chegou")), Passo("Descubra o que parou a patrulha (Pátio de Manobras)", Historia.Feito("m6_custodio")), Passo("Conte à Nara", Historia.Feito("m6_feita")) },
                linha = () => Historia.Feito("m6_custodio") ? "Volte ao Refúgio e conte à Nara." : Historia.Feito("m6_chegou") ? "Siga os trilhos até o Pátio de Manobras." : "Vá aos Trilhos Velhos (Nascente, saída sudoeste)."
            },
            new Missao
            {
                id = "pedra", lugar = "trilhos", npc = "Téo", tipo = Tipo.Secundaria, titulo = "A Pedra Gravada", quem = "Téo · forja do Refúgio",
                descricao = "O Téo falou de uma pedra gravada nos Trilhos Velhos, a oeste, depois dos vagões tombados, escondida no mato. Ele a achou vinte anos atrás e quer saber o que você vê nela.",
                recompensa = "Uma peça feita pelo Téo.",
                disponivel = () => Historia.Feito("m4_fonte"),
                aceita = () => Historia.Feito("m7_aceita") || Historia.Feito("m7_pedra"), feita = () => Historia.Feito("m7_feita"),
                objetivos = () => new List<Objetivo> { Passo("Ache a pedra gravada (Trilhos Velhos, oeste)", Historia.Feito("m7_pedra")), Passo("Conte ao Téo o que viu", Historia.Feito("m7_feita")) },
                linha = () => Historia.Feito("m7_pedra") ? "Conte ao Téo o que viu na pedra." : "Pedra gravada (Trilhos Velhos, oeste)."
            },
            new Missao
            {
                // Found in the world (a note on the door of the line keeper's house), not given by anyone.
                id = "diario", lugar = "trilhos", secreta = true, npc = "", tipo = Tipo.Secundaria, titulo = "A Última Viagem", quem = "Bilhete · Casa do Guarda-Linha, Trilhos Velhos",
                descricao = "O guarda-linha foi embora com pressa e perdeu o diário pelo caminho, folha por folha. As páginas podem contar por que o sino da Estação ficou mudo.",
                recompensa = "70 de ouro e o que o guarda-linha deixou.",
                aceita = () => Historia.Feito("m8_aceita"), feita = () => Historia.Feito("m8_feita"),
                objetivos = () =>
                {
                    int n = TrilhosVelhos.PaginasAchadas; var list = new List<Objetivo> { new Objetivo { texto = "Ache as páginas do diário", tem = n, precisa = 3, feito = n >= 3 } };
                    if (n >= 1 && n < 3) list.Add(new Objetivo { texto = "Pista: " + TrilhosVelhos.Pista() + ". Procure a coluna de luz.", tem = 0, precisa = 0, feito = false });
                    return list;
                },
                linha = () => "Páginas do diário (Trilhos): " + TrilhosVelhos.PaginasAchadas + "/3" + (TrilhosVelhos.PaginasAchadas >= 2 && TrilhosVelhos.PaginasAchadas < 3 ? " · " + TrilhosVelhos.Pista() : "")
            },
        };

        // The side missions of the Trilhos Velhos (approved 04/12/2026), added after the list.
        static Missoes() { Todas.AddRange(DosTrilhos()); Todas.AddRange(DoAto1()); }
        // The rest of the main story of Act 1 (approved 05/12/2026, claude/ato1-roteiro-proposta.md).
        static IEnumerable<Missao> DoAto1() => new[]
        {
            new Missao
            {
                id = "estacao", lugar = "estacao1", npc = "Nara", tipo = Tipo.Principal, titulo = "A Estação Muda", quem = "Nara · tenda, no Refúgio",
                descricao = "A patrulha da Liga foi para a Estação Antiga, onde há uma Raiz-Mãe e um sino que ninguém ouve há cem anos. O chefe da patrulha, Duarte, não voltou. Ache a patrulha e descubra o que a segura lá.",
                recompensa = "120 de ouro da Liga.",
                aceita = () => Historia.Feito("m9_aceita"), feita = () => Historia.Feito("m9_feita"),
                objetivos = () => new List<Objetivo> {
                    Passo("Chegue à Estação Antiga (Trilhos, saída noroeste)", Historia.Feito("m9_chegou")),
                    Passo("Fale com o Duarte na plataforma", Historia.Feito("m9_patrulha")),
                    Passo("Derrote o Vigia da Estação (Pátio da Raiz)", Historia.Feito("m9_vigia")),
                    Passo("Toque a Raiz-Mãe da Estação", Historia.Feito("m9_nucleo")),
                    Passo("Fale com a Nara na plataforma", Historia.Feito("m9_feita")) },
                linha = () => Historia.Feito("m9_nucleo") ? "Fale com a Nara na plataforma da Estação." : Historia.Feito("m9_vigia") ? "Toque a Raiz-Mãe da Estação." :
                    Historia.Feito("m9_patrulha") ? "Derrote o Vigia no Pátio da Raiz (Estação)." : Historia.Feito("m9_chegou") ? "Ache o Duarte na plataforma da Estação." : "Vá à Estação Antiga (Trilhos, saída noroeste)."
            },
            new Missao
            {
                id = "cristal", lugar = "mina", npc = "Nara", tipo = Tipo.Principal, titulo = "Coração de Cristal", quem = "Nara · plataforma da Estação Antiga",
                descricao = "A Raiz-Mãe da Estação está rachada de fome. Um cristal puro a mantém viva, e só há cristal puro no fundo da Mina, a noroeste da Estação, onde o Breu talvez ainda não tenha chegado.",
                recompensa = "150 de ouro e a Raiz-Mãe da Estação acesa.",
                aceita = () => Historia.Feito("m10_aceita"), feita = () => Historia.Feito("m10_feita"),
                objetivos = () => new List<Objetivo> {
                    Passo("Vá à Mina de Cristal (Estação, saída noroeste)", Historia.Feito("m10_chegou")),
                    Passo("Derrote o Colosso de Cristal (Fundo da Mina)", Historia.Feito("m10_colosso")),
                    Passo("Tire um pedaço do veio puro", Historia.Feito("m10_cristal")),
                    Passo("Ponha o cristal na Raiz-Mãe da Estação", Historia.Feito("m10_acesa")),
                    Passo("Fale com a Nara na plataforma", Historia.Feito("m10_feita")) },
                linha = () => Historia.Feito("m10_acesa") ? "Fale com a Nara na plataforma da Estação." : Historia.Feito("m10_cristal") ? "Ponha o cristal na Raiz-Mãe da Estação." :
                    Historia.Feito("m10_colosso") ? "Tire um pedaço do veio puro (Mina)." : Historia.Feito("m10_chegou") ? "Derrote o Colosso de Cristal no fundo da Mina." : "Vá à Mina de Cristal (Estação, saída noroeste)."
            },
            new Missao
            {
                id = "sino", lugar = "foz", npc = "Nara", tipo = Tipo.Principal, titulo = "Quem Levou o Sino", quem = "Nara · plataforma da Estação Antiga",
                descricao = "A Raiz-Mãe da Estação acordou, mas sem o sino ela não chama ninguém. Alguém arrastou o sino pela linha, para sudeste: para a Vila do Mangue.",
                recompensa = "A Liga paga quando o sino voltar.",
                aceita = () => Historia.Feito("m11_aceita"), feita = () => Historia.Feito("m11_feita"),
                objetivos = () => new List<Objetivo> { Passo("Vá à Vila do Mangue (Trilhos, saída sudeste)", Historia.Feito("m11_chegou")), Passo("Pergunte aos coletores sobre o sino", Historia.Feito("m11_feita")) },
                linha = () => Historia.Feito("m11_chegou") ? "Pergunte aos coletores do Mangue sobre o sino." : "Vá à Vila do Mangue (Trilhos, saída sudeste)."
            },
            new Missao
            {
                id = "mare", lugar = "costa", npc = "Ivo", tipo = Tipo.Principal, titulo = "Os Enraizados do Charco", quem = "Ivo · pontes da Vila do Mangue",
                descricao = "Um gigante de casca levou o sino para a Raiz Oca, no meio do Emaranhado. O caminho de raízes só se abre quando o Breu recua, e o Breu não recua: o Capataz Enraizado o segura, no tronco caído do Charco.",
                recompensa = "100 de ouro e o caminho aberto.",
                aceita = () => Historia.Feito("m12_aceita"), feita = () => Historia.Feito("m12_feita"),
                objetivos = () => new List<Objetivo> { Passo("Vá ao Charco das Raízes Afogadas (Mangue, saída sudoeste)", Historia.Feito("m12_chegou")), Passo("Derrote o Capataz Enraizado (Tronco Caído)", Historia.Feito("m12_capitao")) },
                linha = () => Historia.Feito("m12_chegou") ? "Derrote o Capataz Enraizado no Tronco Caído (Charco)." : "Vá ao Charco das Raízes Afogadas (Mangue, saída sudoeste)."
            },
            new Missao
            {
                id = "faroleiro", lugar = "cemiterio", npc = "", tipo = Tipo.Principal, titulo = "A Raiz Oca", quem = "Ivo · pontes da Vila do Mangue",
                descricao = "O Breu recuou. O caminho de raízes até a Raiz Oca se abriu no Emaranhado, a leste do Mangue. Lá dentro está quem tocou o sino.",
                recompensa = "O sino da Estação.",
                aceita = () => Historia.Feito("m13_aceita"), feita = () => Historia.Feito("m13_feita"),
                objetivos = () => new List<Objetivo> {
                    Passo("Vá ao Emaranhado (Mangue, saída leste)", Historia.Feito("m13_chegou")),
                    Passo("Atravesse o caminho de raízes até a Raiz Oca", Historia.Feito("m13_ilha")),
                    Passo("Derrote Bento, o Enraizado", Historia.Feito("m13_faroleiro")),
                    Passo("Leve o sino à Raiz-Mãe da Estação", Historia.Feito("m13_feita")) },
                linha = () => Historia.Feito("m13_faroleiro") ? "Leve o sino à Raiz-Mãe da Estação." : Historia.Feito("m13_ilha") ? "Derrote Bento, o Enraizado." :
                    Historia.Feito("m13_chegou") ? "Atravesse o caminho de raízes até a Raiz Oca." : "Vá ao Emaranhado (Mangue, saída leste)."
            },
            // Side missions of the Estação (approved 06/12/2026).
            new Missao
            {
                id = "fogo", lugar = "estacao1", npc = "Duarte", tipo = Tipo.Secundaria, titulo = "Fogo para a Patrulha", quem = "Duarte · plataforma da Estação Antiga",
                descricao = "A patrulha come frio e dorme tremendo. Há carvão nos vagões do Cemitério de Locomotivas, mas o velho foguista da estação, levantado pelo Breu, ainda guarda as fornalhas.",
                recompensa = "70 de ouro e um elmo.",
                aceita = () => Historia.Feito("e1_aceita"), feita = () => Historia.Feito("e1_feita"),
                objetivos = () => new List<Objetivo> {
                    Passo("Derrote o Foguista Tomado (Cemitério de Locomotivas)", Historia.Feito("e1_foguista")),
                    Passo("Pegue o carvão no vagão", Historia.Feito("e1_carvao")),
                    Passo("Leve o carvão ao Duarte", Historia.Feito("e1_feita")) },
                linha = () => !Historia.Feito("e1_foguista") ? "Derrote o Foguista Tomado (Cemitério de Locomotivas)." : !Historia.Feito("e1_carvao") ? "Pegue o carvão no vagão." : "Leve o carvão ao Duarte."
            },
            new Missao
            {
                id = "passageiros", lugar = "estacao1", secreta = true, npc = "", tipo = Tipo.Secundaria, titulo = "Os Passageiros do Último Trem", quem = "Livro de passagens · Bilheteria (Estação)",
                descricao = "Doze passageiros no último trem, nenhum bilhete pago. Os bilhetes ficaram espalhados pela estação.",
                recompensa = "60 de ouro.",
                aceita = () => Historia.Feito("e2_aceita"), feita = () => Historia.Feito("e2_feita"),
                objetivos = () => { int n = 0; for (int j = 0; j < 3; j++) if (Historia.Feito("e2_b" + j)) n++; return new List<Objetivo> { new Objetivo { texto = "Ache os bilhetes do último trem", tem = n, precisa = 3, feito = n >= 3 } }; },
                linha = () => { int n = 0; for (int j = 0; j < 3; j++) if (Historia.Feito("e2_b" + j)) n++; return "Bilhetes do último trem: " + n + "/3"; }
            },
            new Missao
            {
                id = "cancao", lugar = "estacao1", npc = "Dona Cida", tipo = Tipo.Secundaria, titulo = "A Música do Sino", quem = "Dona Cida · Fonte Seca (Estação)",
                descricao = "Dona Cida é bisneta do último sineiro da Estação. A caixinha de música dele, que toca a música do sino, ficou no Armazém Desabado.",
                recompensa = "50 de ouro e a música do sino.",
                aceita = () => Historia.Feito("e3_aceita"), feita = () => Historia.Feito("e3_feita"),
                objetivos = () => new List<Objetivo> { Passo("Ache a caixinha de música (Armazém Desabado)", Historia.Feito("e3_caixa")), Passo("Leve a caixinha à Dona Cida", Historia.Feito("e3_feita")) },
                linha = () => !Historia.Feito("e3_caixa") ? "Ache a caixinha de música (Armazém Desabado)." : "Leve a caixinha à Dona Cida (Fonte Seca)."
            },
        };
        static IEnumerable<Missao> DosTrilhos() => new[]
        {
            new Missao
            {
                id = "lia", lugar = "trilhos", npc = "Lia", tipo = Tipo.Secundaria, titulo = "A Patrulha Ferida", quem = "Cabo Lia · Casa do Guarda-Linha (Trilhos)",
                descricao = "Uma batedora da patrulha da Liga ficou para trás, ferida na perna, escondida na Casa do Guarda-Linha. Com duas poções de cura ela volta sozinha ao Refúgio.",
                recompensa = "60 de ouro da Liga e o que a Lia viu.",
                aceita = () => Historia.Feito("n9_aceita"), feita = () => Historia.Feito("n9_feita"),
                objetivos = () => { bool f = Historia.Feito("n9_feita"); return new List<Objetivo> { Junta("Poções de cura (Iria ou feitas por você)", Recursos.PocaoCura, 2, f), Passo("Leve as poções à Lia", f) }; },
                linha = () => Recursos.Quantos(Recursos.PocaoCura) < 2 ? "Poções para a Lia: " + Recursos.Quantos(Recursos.PocaoCura) + "/2" : "Leve as poções à Lia (Casa do Guarda-Linha)."
            },
            new Missao
            {
                id = "carga", lugar = "trilhos", npc = "Brás", tipo = Tipo.Secundaria, titulo = "Carga Perdida", quem = "Brás · feira do Refúgio",
                descricao = "A mercadoria do Brás vinha no último trem: três caixas marcadas com um B. O trem tombou nos Vagões Tombados, e um capataz enferrujado manda no lugar.",
                recompensa = "90 de ouro (e a amizade do Brás).",
                disponivel = () => Historia.Feito("m6_aceita") && Historia.Feito("m2_feita"),
                aceita = () => Historia.Feito("n10_aceita"), feita = () => Historia.Feito("n10_feita"),
                objetivos = () => { bool f = Historia.Feito("n10_feita"); int n = f ? 3 : TrilhosVelhos.CaixasAchadas; return new List<Objetivo> { new Objetivo { texto = "Ache as caixas do Brás (Vagões Tombados)", tem = n, precisa = 3, feito = n >= 3 }, Passo("Leve as caixas ao Brás", f) }; },
                linha = () => TrilhosVelhos.CaixasAchadas < 3 ? "Caixas do Brás (Vagões Tombados): " + TrilhosVelhos.CaixasAchadas + "/3" : "Leve as caixas ao Brás (feira)."
            },
            new Missao
            {
                id = "tobias", lugar = "trilhos", npc = "Tobias", tipo = Tipo.Secundaria, titulo = "Os Núcleos do Tobias", quem = "Tobias · vagão perto do desvio (Trilhos)",
                descricao = "O Tobias, maquinista aposentado que mora num vagão, quer acordar uma sentinela mansa para vigiar a casa dele. Precisa de três núcleos das sentinelas quebradas do Bosque de Ferro.",
                recompensa = "40 de ouro e uma engrenagem velha.",
                aceita = () => Historia.Feito("n11_aceita"), feita = () => Historia.Feito("n11_feita"),
                objetivos = () => { bool f = Historia.Feito("n11_feita"); int n = f ? 3 : TrilhosVelhos.NucleosAchados; return new List<Objetivo> { new Objetivo { texto = "Núcleos de sentinela (Bosque de Ferro)", tem = n, precisa = 3, feito = n >= 3 }, Passo("Leve os núcleos ao Tobias", f) }; },
                linha = () => TrilhosVelhos.NucleosAchados < 3 ? "Núcleos para o Tobias (Bosque de Ferro): " + TrilhosVelhos.NucleosAchados + "/3" : "Leve os núcleos ao Tobias (vagão do desvio)."
            },
            new Missao
            {
                id = "lanternas", lugar = "trilhos", secreta = true, npc = "", tipo = Tipo.Secundaria, titulo = "Lanternas da Linha", quem = "Recado · Casa do Guarda-Linha (Trilhos)",
                descricao = "As lanternas ao longo da linha apagaram, e sem elas o trole não anda. Acesas, o trole leva do Desvio ao Lago do Mangue num instante.",
                recompensa = "40 de ouro e o trole funcionando.",
                aceita = () => Historia.Feito("n12_aceita"), feita = () => Historia.Feito("n12_feita"),
                objetivos = () => { int n = TrilhosVelhos.LanternasAcesas, t = TrilhosVelhos.Lanternas.Length; return new List<Objetivo> { new Objetivo { texto = "Acenda as lanternas ao longo da linha", tem = n, precisa = t, feito = n >= t } }; },
                linha = () => "Lanternas da linha (Trilhos): " + TrilhosVelhos.LanternasAcesas + "/" + TrilhosVelhos.Lanternas.Length
            },
        };

        // The sign over a person's head (and on the minimap), like in Drakensang:
        // "!" = has a mission for you, "?" = you have what was asked (bright) or still missing something (grey).
        // Gold = main story, copper = side mission. Empty = nothing.
        public static readonly Color Cinza = new Color(.62f, .66f, .7f);
        public static (string simbolo, Color cor) Marcador(string quem)
        {
            if (string.IsNullOrEmpty(quem) || !Historia.Feito("chegada")) return ("", default);
            if (quem == "Nara" && !Historia.Feito("nara")) return ("!", Saque.Principal);
            if (quem == "Téo" && Historia.Feito("nara") && !Historia.Feito("teo")) return ("!", Saque.Principal);
            if (!Historia.Feito("teo")) return ("", default);
            if (quem == "Nara" && Historia.Feito("m2_feita") && !Historia.Feito("m4_aceita")) return ("!", Saque.Principal);
            if (quem == "Nara" && Historia.Feito("m4_fonte") && !Habilidades.Aprendeu("rajada")) return ("?", Saque.Principal);
            if (quem == "Nara" && Habilidades.Aprendeu("rajada") && !Historia.Feito("m6_aceita")) return ("!", Saque.Principal);
            if (quem == "Nara" && Historia.Feito("m6_custodio") && !Historia.Feito("m6_feita")) return ("?", Saque.Principal);
            if (quem == "Nara" && Historia.Feito("m6_feita") && !Historia.Feito("m9_aceita")) return ("!", Saque.Principal);
            foreach (var m in Todas)
            {
                if (m.npc != quem || m.tipo != Tipo.Secundaria || m.feita()) continue;
                if (m.disponivel != null && !m.disponivel() && !m.aceita()) continue;
                if (!m.aceita()) return ("!", Saque.Secundaria);
                return ("?", m.objetivos()[0].feito ? Saque.Secundaria : Cinza);
            }
            return ("", default);
        }

        // The mission in progress that still asks for this resource (its drops glow in the mission colour).
        public static Missao QuemPrecisa(string recurso) => EmAndamento.FirstOrDefault(m => m.recurso == recurso);
        public static IEnumerable<Missao> EmAndamento => Ordem(Todas.Where(m => m.aceita() && !m.feita()));
        // "Refúgio 3/4 · Nascente 1/2 · Trilhos 0/1": missions done per place. A secret one counts only after it starts.
        // "2/5" for one place (secret ones only after they started), or null when the place has none.
        public static string ContaDe(string lugar)
        {
            var conta = Todas.Where(m => m.lugar == lugar && (!m.secreta || m.aceita() || m.feita())).ToList();
            return conta.Count == 0 ? null : conta.Count(m => m.feita()) + "/" + conta.Count;
        }
        public static string PorLugar()
        {
            var parts = new List<string>();
            foreach (var lugar in Todas.Select(m => m.lugar).Distinct())
            {
                var conta = Todas.Where(m => m.lugar == lugar && (!m.secreta || m.aceita() || m.feita())).ToList();
                if (conta.Count == 0) continue;
                int feitas = conta.Count(m => m.feita());
                parts.Add(AreasDoMundo.Nome(lugar) + " " + feitas + "/" + conta.Count);
            }
            return string.Join("  ·  ", parts);
        }
        public static IEnumerable<Missao> Concluidas => Ordem(Todas.Where(m => m.feita()));
        static IEnumerable<Missao> Ordem(IEnumerable<Missao> list) => list.OrderBy(m => m.tipo == Tipo.Principal ? 0 : 1);

        // ---- Following (up to 3) ----
        public const int MaxSeguindo = 3;
        static string Key(string what) => "ForjaMissoes_" + Historia.Who + "_" + what;
        static List<string> Lista(string what) { var s = PlayerPrefs.GetString(Key(what), ""); return s.Length == 0 ? new List<string>() : s.Split(',').ToList(); }
        static void Guardar(string what, List<string> list) { PlayerPrefs.SetString(Key(what), string.Join(",", list)); PlayerPrefs.Save(); }
        public static bool Segue(Missao m) => Lista("seguir").Contains(m.id);
        // Returns false when 3 are already followed.
        public static bool Alternar(Missao m)
        {
            var list = Lista("seguir");
            if (list.Remove(m.id)) { Guardar("seguir", list); return true; }
            list.RemoveAll(id => !EmAndamento.Any(x => x.id == id));
            if (list.Count >= MaxSeguindo) return false;
            list.Add(m.id); Guardar("seguir", list); return true;
        }
        // A newly accepted mission is followed by itself while there is room.
        static void NovasSeguidas()
        {
            var vistas = Lista("vistas"); bool changed = false;
            foreach (var m in EmAndamento)
            {
                if (vistas.Contains(m.id)) continue;
                vistas.Add(m.id); changed = true;
                var seguir = Lista("seguir"); seguir.RemoveAll(id => !EmAndamento.Any(x => x.id == id));
                if (seguir.Count < MaxSeguindo) { seguir.Add(m.id); Guardar("seguir", seguir); }
            }
            if (changed) Guardar("vistas", vistas);
        }

        // What the "Acompanhamento" panel shows: one short line per followed mission, plus who has a request for you.
        public static string Acompanhamento
        {
            get
            {
                NovasSeguidas();
                var lines = new List<string>();
                foreach (var m in EmAndamento) if (Segue(m)) lines.Add((m.tipo == Tipo.Principal ? "<color=#E8BD6E>" : "") + "» " + m.linha() + (m.tipo == Tipo.Principal ? "</color>" : ""));
                if (lines.Count < MaxSeguindo) foreach (var p in Pedidos) { if (lines.Count >= MaxSeguindo) break; lines.Add("<color=#A9C3CC>! " + p + "</color>"); }
                return lines.Count > 0 ? string.Join("\n", lines) : null;
            }
        }
        // Requests waiting to be accepted.
        static IEnumerable<string> Pedidos
        {
            get
            {
                if (!Historia.Feito("teo")) yield break;
                if (Historia.Feito("m2_feita") && !Historia.Feito("m4_aceita")) yield return "A Nara quer falar com você.";
                if (Habilidades.Aprendeu("rajada") && !Historia.Feito("m6_aceita")) yield return "A Nara quer falar com você.";
                if (Historia.Feito("m4_fonte") && Historia.Feito("m3_feita") && !Historia.Feito("m7_aceita") && !Historia.Feito("m7_pedra")) yield return "O Téo, na forja, quer falar com você.";
                if (!Historia.Feito("m1_aceita")) yield return "A Iria, na fonte, tem um pedido.";
                if (!Historia.Feito("m2_aceita")) yield return "O Brás, na feira, está chamando você.";
                if (!Historia.Feito("m3_aceita")) yield return "O Téo, na forja, quer falar com você.";
            }
        }

        public static void Limpar()
        {
            foreach (var w in new[] { "seguir", "vistas" }) PlayerPrefs.DeleteKey(Key(w));
            Descobertas.Limpar();
        }
    }

    // Things the player saw for the first time. The townsfolk who would care comment on them in the next talk
    // (1 or 2 lines before the usual talk), each person once per thing.
    public static class Descobertas
    {
        public const string BreuVisto = "breu_visto", TomadoAbatido = "tomado_abatido", Nascente = "nascente", PocaoBebida = "pocao_bebida", Trilhos = "trilhos";
        static readonly string[] Todas = { BreuVisto, TomadoAbatido, Nascente, PocaoBebida, Trilhos };
        static readonly string[] Pessoas = { "Iria", "Brás", "Téo", "Nara" };
        static string Key(string what) => "ForjaDescoberta_" + Historia.Who + "_" + what;
        public static bool Viu(string what) => PlayerPrefs.GetInt(Key(what), 0) == 1;
        public static void Marcar(string what) { if (Viu(what)) return; PlayerPrefs.SetInt(Key(what), 1); PlayerPrefs.Save(); }

        // Who says what about each thing. Order = which comment comes first.
        static readonly (string quem, string coisa, string[] falas)[] Comentarios =
        {
            ("Brás", BreuVisto, new[] { "Viu os bichos de olho roxo, né? Eu te falei! Arrepia só de lembrar." }),
            ("Iria", BreuVisto, new[] { "Você tá pálido. Viu os bichos do rio, foi?", "Bebe uma água da fonte, bebe. Ajuda. Acho." }),
            ("Téo", BreuVisto, new[] { "Viu os bichos tomados. Não chega perto sem uma arma boa." }),
            ("Nara", BreuVisto, new[] { "Olhos roxos, perto do rio. Anotei. Está descendo mais rápido do que eu pensava." }),
            ("Brás", TomadoAbatido, new[] { "Derrubou um daqueles? Inteiro? Respeito, amigo. Respeito." }),
            ("Téo", TomadoAbatido, new[] { "Derrubou um tomado. Hm. Bom. O couro deles serve pra peça boa." }),
            ("Iria", PocaoBebida, new[] { "Usou a poção! Funcionou? Claro que funcionou. Eu que fiz!" }),
            ("Nara", Nascente, new[] { "Você chegou à Nascente. Eu vi na sua cara.", "Depois me conta tudo. Com calma. Cada detalhe." }),
            ("Iria", Nascente, new[] { "Você foi até a Nascente?! Sozinho? Ai, ai, ai..." }),
            ("Brás", Trilhos, new[] { "Os Trilhos Velhos! Meu avô dizia que o trem passava cantando.", "Hoje só passa vento. E bicho de ferrugem." }),
            ("Iria", Trilhos, new[] { "Trilhos? Aquilo lá é ferrugem e bicho ruim! Levou poção? Leva poção!" }),
            ("Téo", Trilhos, new[] { "Foi nos Trilhos. Hm. Cuidado com o que range." }),
        };
        static string Visto(string quem, string coisa) => "ForjaComentario_" + Historia.Who + "_" + quem + "_" + coisa;

        // The next comment this person has for you, or null. Marks it as said.
        public static string[] Proximo(string quem)
        {
            foreach (var c in Comentarios)
            {
                if (c.quem != quem || !Viu(c.coisa) || PlayerPrefs.GetInt(Visto(quem, c.coisa), 0) == 1) continue;
                PlayerPrefs.SetInt(Visto(quem, c.coisa), 1); PlayerPrefs.Save();
                return c.falas;
            }
            return null;
        }
        public static void Limpar()
        {
            foreach (var t in Todas) { PlayerPrefs.DeleteKey(Key(t)); foreach (var p in Pessoas) PlayerPrefs.DeleteKey(Visto(p, t)); }
        }
    }

    // The mission journal (icon next to the backpack): In progress / Completed, details and "follow".
    // Notes, pages and carvings the player found (like the files of Resident Evil): read once on the screen, then kept in
    // the journal (tab ACHADOS) to read again. Each one is "found" when its story step is done, so nothing extra is saved.
    public static class Achados
    {
        public sealed class Achado { public string id, titulo, lugar, texto; public Func<bool> tem; }
        public static readonly List<Achado> Todos = new List<Achado>
        {
            new Achado { id = "liga_bilhete", lugar = "nascente", titulo = "Bilhete da Liga", tem = () => Historia.Feito("m5_aceita"),
                texto = "\"Patrulha da Liga. Marcamos o caminho com três estandartes. Se não voltarmos, sigam as marcas.\"" },
            new Achado { id = "liga_e0", lugar = "nascente", titulo = "Estandarte · dia 3", tem = () => Historia.Feito("m5_e0"), texto = NascenteDoRio.Registros[0] },
            new Achado { id = "liga_e1", lugar = "nascente", titulo = "Estandarte · dia 4", tem = () => Historia.Feito("m5_e1"), texto = NascenteDoRio.Registros[1] },
            new Achado { id = "liga_e2", lugar = "nascente", titulo = "Estandarte · dia 5", tem = () => Historia.Feito("m5_e2"), texto = NascenteDoRio.Registros[2] },
            new Achado { id = "dito_0", lugar = "nascente", titulo = "Bilhete do Dito · 1", tem = () => Historia.Feito("n4_b0"), texto = NascenteDoRio.Vozes[0] },
            new Achado { id = "dito_1", lugar = "nascente", titulo = "Bilhete do Dito · 2", tem = () => Historia.Feito("n4_b1"), texto = NascenteDoRio.Vozes[1] },
            new Achado { id = "dito_2", lugar = "nascente", titulo = "Bilhete do Dito · 3", tem = () => Historia.Feito("n4_b2"), texto = NascenteDoRio.Vozes[2] },
            new Achado { id = "dito_vau", lugar = "nascente", titulo = "Recado na travessia", tem = () => Historia.Feito("n6_aceita"), texto = NascenteDoRio.RecadoDoDito },
            // Rabiscos: clues the hero noticed (Pensamentos). The drawing in words for now (art: assets-pendentes.md).
            new Achado { id = "rab_sino_nascente", lugar = "nascente", titulo = "Rabisco · sino na pedra", tem = () => Pensamentos.Teve("nas_sino"),
                texto = "(desenho: um sino com três riscos embaixo; ao lado, uma semente riscada)\n\"Esse desenho... parece um sino. Alguém gravou isso com cuidado. E essa semente do lado... por quê uma semente?\"\nMirante da Queda, Nascente do Rio." },
            new Achado { id = "lanternas", lugar = "trilhos", titulo = "Recado das lanternas", tem = () => Historia.Feito("n12_aceita"), texto = TrilhosVelhos.RecadoDoGuarda },
            new Achado { id = "rab_sino_trilhos", lugar = "trilhos", titulo = "Rabisco · sino no vagão", tem = () => Pensamentos.Teve("tri_sino"),
                texto = "(desenho: o mesmo sino, agora com uma engrenagem ao lado)\n\"Outro sino. Igual ao da pedra perto da queda... Mas aqui tem uma engrenagem do lado, não uma semente.\"\nVagão do Tobias, Trilhos Velhos." },
            new Achado { id = "est_livro", lugar = "estacao1", titulo = "Livro de passagens", tem = () => Historia.Feito("e2_aceita"), texto = EstacaoAntiga.TextoDoLivro },
            new Achado { id = "est_b0", lugar = "estacao1", titulo = "Bilhete · Amaro", tem = () => Historia.Feito("e2_b0"), texto = EstacaoAntiga.TextosDosBilhetes[0] },
            new Achado { id = "est_b1", lugar = "estacao1", titulo = "Bilhete · Irene", tem = () => Historia.Feito("e2_b1"), texto = EstacaoAntiga.TextosDosBilhetes[1] },
            new Achado { id = "est_b2", lugar = "estacao1", titulo = "Bilhete rasgado", tem = () => Historia.Feito("e2_b2"), texto = EstacaoAntiga.TextosDosBilhetes[2] },
            new Achado { id = "est_cancao", lugar = "estacao1", titulo = "A música do sino", tem = () => Historia.Feito("e3_feita"), texto = EstacaoAntiga.Cancao },
            new Achado { id = "rab_mural", lugar = "estacao1", titulo = "Rabisco · cinco sinos", tem = () => Pensamentos.Teve("est_mural"),
                texto = "(desenho: cinco sinos do menor ao maior; embaixo de cada um, um sinal: casca, semente, cristal, floco, engrenagem)\n\"Cinco sinos na parede do pátio. A semente eu já vi. A engrenagem também.\"\nPátio da Raiz, Estação Antiga." },
            new Achado { id = "rab_sino_estacao", lugar = "estacao1", titulo = "Rabisco · sino na bilheteria", tem = () => Pensamentos.Teve("est_sino"),
                texto = "(desenho: o sino de novo, com um cristal ao lado)\n\"Semente na Nascente, engrenagem nos Trilhos, cristal aqui. Alguém marcou esses lugares.\"\nBilheteria, Estação Antiga." },
            new Achado { id = "rab_sino_costa", lugar = "costa", titulo = "Rabisco · sino na pedra do charco", tem = () => Pensamentos.Teve("cos_sino"),
                texto = "(desenho: o sino, agora com um pedaço de casca ao lado)\n\"Semente, engrenagem, cristal, casca... Falta um.\"\nPedra da Casca, Charco das Raízes Afogadas." },
            new Achado { id = "guarda_bilhete", lugar = "trilhos", titulo = "Bilhete do guarda-linha", tem = () => Historia.Feito("m8_aceita"),
                texto = "\"Fui embora com pressa. Perdi o diário pelo caminho, folha por folha. Quem achar, leia.\"" },
            new Achado { id = "guarda_p0", lugar = "trilhos", titulo = "Diário · página 1", tem = () => Historia.Feito("m8_p0"), texto = TrilhosVelhos.Diario[0] },
            new Achado { id = "guarda_p1", lugar = "trilhos", titulo = "Diário · página 2", tem = () => Historia.Feito("m8_p1"), texto = TrilhosVelhos.Diario[1] },
            new Achado { id = "guarda_p2", lugar = "trilhos", titulo = "Diário · página 3", tem = () => Historia.Feito("m8_p2"), texto = TrilhosVelhos.Diario[2] },
            new Achado { id = "vagao", lugar = "trilhos", titulo = "Riscado num vagão", tem = () => Historia.Feito("m6_custodio"),
                texto = "\"Liga. Custódio tomado. Fomos para a Estação Antiga. Estamos vivos.\"" },
            new Achado { id = "pedra", lugar = "trilhos", titulo = "A Pedra Gravada", tem = () => Historia.Feito("m7_pedra"),
                texto = "Um mapa gravado na pedra. Rios, montanhas... e uma curva de rio que eu conheço. É o caminho da minha vila. O mesmo rio. A mesma serra. Mas eu nunca estive aqui." },
        };
    }

    public sealed class DiarioDeMissoes : MonoBehaviour
    {
        RectTransform list, detail; ScrollRect rolagem; Button tabOpen, tabDone, tabFound; bool showDone, showFound; string selected; Text notice, porLugar;

        public void Montar(RectTransform panel, UnityEngine.Events.UnityAction fechar)
        {
            var top = new Vector2(0, 1);
            RusticHudTheme.Label(panel, "Titulo", top, new Vector2(30, -18), new Vector2(520, 48), "DIÁRIO DE MISSÕES", 28).color = RusticHudTheme.Gold;
            tabOpen = RusticHudTheme.Button(panel, "EmAndamento", top, new Vector2(30, -76), new Vector2(220, 44), "EM ANDAMENTO", () => { showDone = showFound = false; selected = null; Abrir(); });
            tabDone = RusticHudTheme.Button(panel, "Concluidas", top, new Vector2(262, -76), new Vector2(200, 44), "CONCLUÍDAS", () => { showDone = true; showFound = false; selected = null; Abrir(); });
            // Notes, pages and carvings found in the world: kept here to read again.
            tabFound = RusticHudTheme.Button(panel, "Achados", top, new Vector2(474, -76), new Vector2(200, 44), "ACHADOS", () => { showFound = true; showDone = false; selected = null; Abrir(); });
            porLugar = RusticHudTheme.Label(panel, "PorLugar", new Vector2(1, 1), new Vector2(-30, -26), new Vector2(430, 40), "", 16, TextAnchor.MiddleRight);
            porLugar.color = RusticHudTheme.Muted; porLugar.horizontalOverflow = HorizontalWrapMode.Wrap;
            var listBox = RusticHudTheme.Rect(panel, "Lista", top, new Vector2(30, -134), new Vector2(330, 420));
            RusticHudTheme.Panel(listBox, new Color(0, 0, 0, .25f), 12);
            // 09/12/2026: the list scrolls (with many side missions it went past the bottom of the screen)
            var vista = RusticHudTheme.Rect(listBox, "Vista", top, new Vector2(8, -8), new Vector2(304, 404));
            vista.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0); vista.gameObject.AddComponent<RectMask2D>();
            list = RusticHudTheme.Rect(vista, "Itens", top, Vector2.zero, new Vector2(296, 404));
            rolagem = listBox.gameObject.AddComponent<ScrollRect>(); rolagem.viewport = vista; rolagem.content = list; rolagem.horizontal = false;
            rolagem.movementType = ScrollRect.MovementType.Clamped; rolagem.scrollSensitivity = 32; rolagem.inertia = true;
            var trilho = RusticHudTheme.Rect(listBox, "Barra", new Vector2(1, 1), new Vector2(-6, -10), new Vector2(6, 400));
            trilho.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .35f);
            var puxador = RusticHudTheme.Rect(trilho, "Puxador", Vector2.zero, Vector2.zero, Vector2.zero); puxador.anchorMax = Vector2.one; puxador.offsetMin = puxador.offsetMax = Vector2.zero;
            var pi = puxador.gameObject.AddComponent<Image>(); pi.color = RusticHudTheme.Gold;
            var sb = trilho.gameObject.AddComponent<Scrollbar>(); sb.handleRect = puxador; sb.targetGraphic = pi; sb.direction = Scrollbar.Direction.BottomToTop;
            rolagem.verticalScrollbar = sb; rolagem.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHideAndExpandViewport;
            var detailBox = RusticHudTheme.Rect(panel, "Detalhe", top, new Vector2(376, -134), new Vector2(574, 420));
            RusticHudTheme.Panel(detailBox, new Color(0, 0, 0, .25f), 12);
            detail = RusticHudTheme.Rect(detailBox, "Conteudo", top, new Vector2(18, -14), new Vector2(538, 392));
            notice = RusticHudTheme.Label(panel, "Aviso", new Vector2(0, 0), new Vector2(30, 22), new Vector2(640, 40), "", 17);
            notice.color = RusticHudTheme.Muted;
            RusticHudTheme.Button(panel, "Voltar", new Vector2(1, 0), new Vector2(-30, 20), new Vector2(220, 48), "VOLTAR", fechar);
        }

        static void Limpar(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject); }

        public void Abrir()
        {
            if (list == null) return;
            if (selected == null) list.anchoredPosition = Vector2.zero;
            Limpar(list); Limpar(detail); notice.text = "";
            var open = Missoes.EmAndamento.ToList(); var done = Missoes.Concluidas.ToList();
            tabOpen.GetComponentInChildren<Text>().text = "EM ANDAMENTO (" + open.Count + ")";
            tabDone.GetComponentInChildren<Text>().text = "CONCLUÍDAS (" + done.Count + ")";
            var achados = Achados.Todos.Where(a => a.tem()).ToList();
            tabFound.GetComponentInChildren<Text>().text = "ACHADOS (" + achados.Count + ")";
            tabOpen.GetComponentInChildren<Text>().color = showDone || showFound ? RusticHudTheme.Muted : RusticHudTheme.Gold;
            tabDone.GetComponentInChildren<Text>().color = showDone && !showFound ? RusticHudTheme.Gold : RusticHudTheme.Muted;
            tabFound.GetComponentInChildren<Text>().color = showFound ? RusticHudTheme.Gold : RusticHudTheme.Muted;
            // Only the place where you are and the total (with many places, a list would not fit): each place's count
            // is on the world map, when you pick it.
            var aqui = AreasDoMundo.PorCena(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            var contaAqui = aqui != null ? Missoes.ContaDe(aqui.id) : null;
            var todas = Missoes.Todas.Where(m => !m.secreta || m.aceita() || m.feita()).ToList();
            porLugar.text = (contaAqui != null ? "Aqui (" + AreasDoMundo.Nome(aqui.id) + "): " + contaAqui + "   ·   " : "") + "Todas: " + todas.Count(m => m.feita()) + "/" + todas.Count;
            var top = new Vector2(0, 1);
            if (showFound)
            {
                if (achados.Count == 0) { RusticHudTheme.Label(list, "Vazio", top, Vector2.zero, new Vector2(296, 80), "Nada guardado ainda.\nBilhetes e páginas que você achar ficam aqui.", 17).color = RusticHudTheme.Muted; return; }
                if (selected == null || !achados.Any(a => a.id == selected)) selected = achados[0].id;
                float ya = 0; string lugar = null;
                foreach (var a in achados)
                {
                    if (a.lugar != lugar) { lugar = a.lugar; RusticHudTheme.Label(list, "Grupo", top, new Vector2(4, -ya), new Vector2(300, 26), AreasDoMundo.Nome(lugar).ToUpperInvariant(), 15).color = RusticHudTheme.Muted; ya += 28; }
                    var item = a;
                    var b = RusticHudTheme.Button(list, "Achado_" + a.id, top, new Vector2(0, -ya), new Vector2(296, 42), "   " + a.titulo, () => { selected = item.id; Abrir(); });
                    var t = b.GetComponentInChildren<Text>(); t.alignment = TextAnchor.MiddleLeft; t.fontSize = 17;
                    t.color = a.id == selected ? Color.white : RusticHudTheme.Parchment;
                    ya += 46;
                }
                list.sizeDelta = new Vector2(296, Mathf.Max(404, ya));
                Achado(achados.First(a => a.id == selected));
                return;
            }
            var shown = showDone ? done : open;
            if (shown.Count == 0)
            {
                RusticHudTheme.Label(list, "Vazio", top, Vector2.zero, new Vector2(296, 80), showDone ? "Nenhuma missão concluída ainda." : "Nenhuma missão aceita.\nConverse com o pessoal do Refúgio.", 17).color = RusticHudTheme.Muted;
                return;
            }
            if (selected == null || !shown.Any(m => m.id == selected)) selected = shown[0].id;
            float y = 0; string grupo = null;
            foreach (var m in shown)
            {
                string g = m.tipo == Missoes.Tipo.Principal ? "PRINCIPAL" : "SECUNDÁRIAS";
                if (g != grupo) { grupo = g; RusticHudTheme.Label(list, "Grupo", top, new Vector2(4, -y), new Vector2(300, 26), g, 15).color = RusticHudTheme.Muted; y += 28; }
                var mission = m;
                string mark = !showDone && Missoes.Segue(m) ? "» " : "   ";
                var b = RusticHudTheme.Button(list, "Missao_" + m.id, top, new Vector2(0, -y), new Vector2(296, 46), mark + m.titulo, () => { selected = mission.id; Abrir(); });
                var t = b.GetComponentInChildren<Text>(); t.alignment = TextAnchor.MiddleLeft; t.fontSize = 18;
                t.color = m.id == selected ? Color.white : m.tipo == Missoes.Tipo.Principal ? RusticHudTheme.Gold : RusticHudTheme.Parchment;
                y += 52;
            }
            list.sizeDelta = new Vector2(296, Mathf.Max(404, y));
            Detalhe(shown.First(m => m.id == selected));
        }

        void Achado(Achados.Achado a)
        {
            var top = new Vector2(0, 1); float y = 0;
            Text Linha(string text, int size, Color color, float height)
            {
                var l = RusticHudTheme.Label(detail, "Linha", top, new Vector2(0, -y), new Vector2(538, height), text, size, TextAnchor.UpperLeft);
                l.color = color; l.supportRichText = true; l.horizontalOverflow = HorizontalWrapMode.Wrap; l.verticalOverflow = VerticalWrapMode.Overflow; y += height; return l;
            }
            Linha(a.titulo.ToUpperInvariant(), 24, RusticHudTheme.Parchment, 34);
            Linha(AreasDoMundo.Nome(a.lugar), 16, RusticHudTheme.Muted, 32);
            Linha(a.texto, 20, RusticHudTheme.Parchment, 300).fontStyle = FontStyle.Italic;
        }

        void Detalhe(Missoes.Missao m)
        {
            var top = new Vector2(0, 1); float y = 0;
            Text Linha(string text, int size, Color color, float height)
            {
                var l = RusticHudTheme.Label(detail, "Linha", top, new Vector2(0, -y), new Vector2(538, height), text, size, TextAnchor.UpperLeft);
                l.color = color; l.supportRichText = true; l.horizontalOverflow = HorizontalWrapMode.Wrap; y += height; return l;
            }
            bool done = m.feita();
            Linha(m.titulo.ToUpperInvariant(), 24, m.tipo == Missoes.Tipo.Principal ? RusticHudTheme.Gold : RusticHudTheme.Parchment, 34);
            Linha((m.tipo == Missoes.Tipo.Principal ? "Principal" : "Secundária") + " · " + m.quem + " · " + AreasDoMundo.Nome(m.lugar) + (done ? " · <color=#8FD18F>concluída</color>" : ""), 16, RusticHudTheme.Muted, 30);
            Linha(m.descricao, 17, RusticHudTheme.Parchment, 70);
            Linha("OBJETIVOS", 16, RusticHudTheme.Gold, 26);
            foreach (var o in m.objetivos())
            {
                string count = o.precisa > 0 ? "  " + o.tem + "/" + o.precisa : "";
                Linha(o.feito || done ? "<color=#8FD18F>•  " + o.texto + count + "  (feito)</color>" : "•  " + o.texto + count, 17, RusticHudTheme.Parchment, 28);
            }
            y += 10;
            Linha("RECOMPENSA", 16, RusticHudTheme.Gold, 26);
            Linha(m.recompensa, 17, RusticHudTheme.Parchment, 30);
            if (done) return;
            bool following = Missoes.Segue(m);
            var mission = m;
            RusticHudTheme.Button(detail, "Seguir", new Vector2(0, 0), new Vector2(0, 0), new Vector2(300, 46), following ? "PARAR DE ACOMPANHAR" : "ACOMPANHAR", () =>
            {
                if (!Missoes.Alternar(mission)) { notice.text = "Você já acompanha " + Missoes.MaxSeguindo + " missões. Pare de acompanhar uma antes."; return; }
                Abrir();
            });
        }
    }
}

namespace ForjaDasMares.Networking
{
    // "!" / "?" floating over a person's head (see Missoes.Marcador). Faces the camera and bobs gently.
    public sealed class MarcadorDeMissao : MonoBehaviour
    {
        string quem; TextMesh sign, shadow; float next, baseY;
        public static void Colocar(Transform person, string who)
        {
            if (person == null || person.GetComponentInChildren<MarcadorDeMissao>() != null) return;
            float y = 2.7f;
            foreach (var t in person.GetComponentsInChildren<TextMesh>(true)) y = Mathf.Max(y, t.transform.position.y - person.position.y + .6f);
            var go = new GameObject("MarcadorDeMissao"); go.transform.SetParent(person, false); go.transform.position = person.position + Vector3.up * y;
            var m = go.AddComponent<MarcadorDeMissao>(); m.quem = who; m.baseY = go.transform.localPosition.y;
            // 08/12/2026 (Fabricio: "muito pequeno e discreto"): twice the size, a dark outline all around, it pulses
            // and keeps the same size on the screen when the camera is far.
            m.contorno = new TextMesh[4]; var lados = new[] { new Vector3(.03f, 0, .02f), new Vector3(-.03f, 0, .02f), new Vector3(0, .03f, .02f), new Vector3(0, -.03f, .02f) };
            for (int i = 0; i < 4; i++) m.contorno[i] = m.Texto("Contorno", new Color(.2f, .1f, .03f, 1f), lados[i]);
            m.shadow = m.Texto("Sombra", new Color(0, 0, 0, .7f), new Vector3(.045f, -.05f, .03f));
            m.sign = m.Texto("Sinal", Color.white, Vector3.zero);
        }
        TextMesh[] contorno;
        static Color Forte(Color c)
        {
            if (c == Saque.Principal) return new Color(1f, .63f, .06f);   // deep honey gold
            if (c == Saque.Secundaria) return new Color(.85f, .42f, .12f); // warm wood orange
            if (c == Missoes.Cinza) return new Color(.6f, .38f, .18f);    // still missing something: plain wood brown
            return c;
        }
        TextMesh Texto(string name, Color c, Vector3 offset)
        {
            var t = new GameObject(name).AddComponent<TextMesh>(); t.transform.SetParent(transform, false); t.transform.localPosition = offset;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.font = font; t.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            t.fontSize = 96; t.characterSize = .055f; t.fontStyle = FontStyle.Bold; t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Center; t.color = c;
            return t;
        }
        void LateUpdate()
        {
            if (Time.unscaledTime >= next)
            {
                next = Time.unscaledTime + .3f;
                var (s, c) = Missoes.Marcador(quem);
                // 08/12/2026 (Fabricio: "cor pastel muito apagada... uma cor mais madeira"): strong, warm colours
                sign.text = shadow.text = s; sign.color = Forte(c);
                if (contorno != null) foreach (var o in contorno) o.text = s;
            }
            if (string.IsNullOrEmpty(sign.text)) return;
            var cam = Camera.main; if (cam != null) transform.rotation = cam.transform.rotation;
            var p = transform.localPosition; p.y = baseY + .25f + Mathf.Sin(Time.time * 2.4f) * .12f; transform.localPosition = p;
            float longe = cam != null ? Mathf.Clamp(Vector3.Distance(cam.transform.position, transform.position) / 20f, 1f, 1.5f) : 1f;
            float pulso = 1f + Mathf.Max(0, Mathf.Sin(Time.time * 3.2f)) * .06f;
            transform.localScale = Vector3.one * longe * pulso;
        }
    }
}
