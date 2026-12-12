using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ForjaDasMares
{
    // The real abilities (approved by Fabricio). Each has two forms: near with a melee weapon (sword...), far with a
    // ranged weapon (staff...). They help the weapon, which stays the main damage, but give at least ~30% of the damage
    // of a fight (03/12/2026): their damage is counted in "golpes" — one golpe = one basic blow of the weapon in hand.
    // 03/12/2026: 5 new ones (Quebra-Couraça, Investida, Corrente, Pulo de Ataque, Arma Encantada) and the talent tree:
    // every ability reads its talents (Talentos.Tem) while it runs — 3 upgrades and 2 big choices each
    // (ArvoreDeTalentos has the names and texts).
    public static class HabilidadesReais
    {
        static AbilityDefinition[] todas;
        public static AbilityDefinition[] Todas => todas ??= Criar();
        static bool T(string id) => Talentos.Tem(id);

        static AbilityDefinition[] Criar()
        {
            var list = new[]
            {
                Nova("raizes", "Raízes", Elemento.Seiva, Subtipo.Controle, 25, 10, 1f, ControlEffect.Root, 1.5f,
                    "Golpe no chão: raízes prendem quem está em volta.", "Semente lançada que brota raízes onde cai."),
                Nova("marca", "Marca do Raio", Elemento.Raio, Subtipo.Preparo, 20, 8, 1.2f, ControlEffect.None, 0,
                    "Golpe que marca: o próximo ataque da arma nele dá uma descarga extra.", "Faísca que marca de longe."),
                Nova("brasa", "Brasa", Elemento.Fogo, Subtipo.Enfraquecer, 25, 10, 1.5f, ControlEffect.None, 0,
                    "Corte em chamas: quem queima recebe +20% de dano por 5 s.", "Bola de fogo que queima uma área pequena."),
                Nova("bolha", "Bolha d'Água", Elemento.Agua, Subtipo.Protecao, 30, 14, .1f, ControlEffect.None, 0,
                    "Bloqueia o próximo golpe e devolve metade do dano.", "Bolha em você e nos aliados perto que segura parte do dano."),
                Nova("brotar", "Seiva Viva", Elemento.Seiva, Subtipo.Cura, 35, 18, .1f, ControlEffect.None, 0,
                    "Por 5 s, cada golpe da arma te cura.", "Círculo no chão que cura você e os aliados."),
                Nova("gelo", "Pele de Gelo", Elemento.Gelo, Subtipo.Fortalecer, 30, 16, .1f, ControlEffect.None, 0,
                    "Por 6 s você fica mais resistente e seus golpes deixam lento.", "O mesmo, para você e os aliados perto."),
                // New (03/12/2026)
                Nova("couraca", "Quebra-Couraça", Elemento.Nenhum, Subtipo.Enfraquecer, 30, 25, 1.5f, ControlEffect.None, 0,
                    "Racha o chão em volta (4 m). Quem for pego fica com −75% de armadura por 5 s.",
                    "Um cristal cai longe (até 15 m) e explode (3 m): −75% de armadura por 5 s."),
                Nova("investida", "Impulso", Elemento.Vento, Subtipo.Movimento, 25, 9, 1.5f, ControlEffect.None, 0,
                    "Avança 8 m e derruba quem acertar por 1 s.", "Pula para trás e solta uma explosão de vento onde estava."),
                Nova("corrente", "Corrente", Elemento.Raio, Subtipo.Controle, 25, 12, 1f, ControlEffect.Root, 2f,
                    "Prende o inimigo mais perto a você por 4 s: ele não se afasta mais de 5 m.", "Tiro que prende o inimigo no chão por 2 s."),
                Nova("salto", "Salto", Elemento.Nenhum, Subtipo.Movimento, 30, 11, 2f, ControlEffect.None, 0,
                    "Salta até 10 m e cai com impacto em área (3 m).", "Some e reaparece 8 m à frente; uma cópia de gelo fica no lugar, explode e prende."),
                Nova("encantar", "Arma Encantada", Elemento.Raio, Subtipo.Fortalecer, 30, 20, .1f, ControlEffect.None, 0,
                    "Por 8 s, cada golpe da arma solta uma onda que corta em linha (6 m).", "Por 8 s, cada tiro da arma ricocheteia em até 4 inimigos perto."),
                // Wind (03/12/2026, in place of the Rajada)
                Nova("parede", "Parede de Vento", Elemento.Vento, Subtipo.Protecao, 30, 16, .3f, ControlEffect.None, 0,
                    "Uma parede curva na sua frente, que anda com você por 3 s. Destrói os tiros inimigos e empurra quem tenta passar.",
                    "Uma parede reta onde você mira (até 12 m) por 4 s. Destrói tiros e empurra; aliados que passam ficam mais rápidos."),
                Nova("redemoinho", "Redemoinho", Elemento.Vento, Subtipo.Controle, 25, 13, .25f, ControlEffect.None, 0,
                    "Você gira 1,2 s puxando todos em 6 m para perto de você.",
                    "Um redemoinho onde você mira (até 10 m) suga todos em 5 m por 2,5 s."),
                Nova("sopro", "Sopro", Elemento.Vento, Subtipo.Enfraquecer, 25, 12, .8f, ControlEffect.None, 0,
                    "Um cone de 5 m que joga os inimigos longe e apaga os buffs deles (escudo, rapidez...).",
                    "Uma linha de 12 m que atravessa todos, apaga os buffs e deixa lento."),
                // Secret (03/12/2026): very strong, each with a price. Only one at a time is the idea (to decide).
                Nova("pacto", "Pacto de Sangue", Elemento.Fogo, Subtipo.Fortalecer, 0, 90, .1f, ControlEffect.None, 0,
                    "Por 10 s, as habilidades custam vida em vez de Fôlego e dão +60% de dano. Poção não funciona enquanto durar.",
                    "Igual com qualquer arma."),
                Nova("breu", "Avatar do Breu", Elemento.Nenhum, Subtipo.Fortalecer, 0, 100, .1f, ControlEffect.None, 0,
                    "Por 8 s você vira sombra: seus golpes acertam em área e nada te prende. No fim: sem Fôlego e lento por 4 s.",
                    "Igual com qualquer arma."),
                Nova("eco", "Eco", Elemento.Nenhum, Subtipo.Fortalecer, 0, 90, .1f, ControlEffect.None, 0,
                    "Por 10 s, um eco seu repete suas habilidades de ataque com metade do dano. Você toma +30% de dano; um golpe forte quebra o eco e te atordoa.",
                    "Igual com qualquer arma."),
                Nova("pedra", "Coração de Pedra", Elemento.Nenhum, Subtipo.Protecao, 0, 90, .1f, ControlEffect.None, 0,
                    "Por 4 s nada te machuca. Quando acaba, você toma de uma vez metade de todo o dano que segurou.",
                    "Igual com qualquer arma."),
            };
            // What each hit does to whoever it touches (talents read when it lands).
            System.Action<Health, Health> marcar = (target, source) =>
                EstadosDeCombate.Of(target).Marcar(source, T("marca.g2") ? .4f : T("marca.m1") ? 1f : .6f, 6, T("marca.m2") ? 2 : 1);
            EstadosDeCombate.AoAcertar[Hit("marca")] = marcar;
            EstadosDeCombate.AoAcertar[Shot("marca")] = marcar;
            System.Action<Health, Health> burn = (target, source) =>
            {
                EstadosDeCombate.Of(target).Enfraquecer(T("brasa.m1") ? .3f : .2f, T("brasa.m2") ? 8 : 5);
                var ailments = target.GetComponent<CombatAilments>() ?? target.gameObject.AddComponent<CombatAilments>();
                // 3% of a blow of the caster's level per tick (level ruler, Atributos).
                ailments.ApplyBurn(source, Mathf.Max(1, Mathf.RoundToInt(.03f * Atributos.GolpeEsperado(source != null ? source.Nivel : 1))));
                if (T("brasa.g2")) EstadosDeCombate.Of(target).StartCoroutine(Combustao(target, source));
            };
            EstadosDeCombate.AoAcertar[Hit("brasa")] = burn;
            EstadosDeCombate.AoAcertar[Shot("brasa")] = burn;
            System.Action<Health, Health> rachar = (target, source) =>
            {
                bool sentenca = T("couraca.g2");
                float s = sentenca ? 10 : T("couraca.m1") ? 7 : 5;
                // 04/12/2026 (Fabricio): on bosses and mini-bosses the armour still drops 75%, but for 30% less time.
                var chefe = target.GetComponent<EnemyActor>()?.Profile;
                if (chefe != null && (chefe.kind == EnemyKind.Boss || chefe.boss != null || chefe.miniboss)) s *= .7f;
                var e = EstadosDeCombate.Of(target);
                e.QuebrarCouraca(source, s, .75f, T("couraca.g1"));
                if (sentenca) e.Sentenciar(s);
                if (T("couraca.m3")) target.ApplyControl(ControlEffect.Slow, s, .6f);
                EfeitosDeHabilidade.Explosao(target.transform.position + Vector3.up, .8f, new Color(1f, .7f, .35f), 18);
            };
            EstadosDeCombate.AoAcertar[Hit("couraca")] = rachar;
            EstadosDeCombate.AoAcertar[Shot("couraca")] = rachar;
            EstadosDeCombate.AoAcertar[Hit("investida")] = (target, source) => { if (!T("investida.g2")) target.Stun(T("investida.m2") ? 1.6f : 1f); };
            System.Action<Health, Health> prender = (target, source) =>
            {
                if (T("corrente.m2") || T("corrente.g2") || T("corrente.g1")) EstadosDeCombate.Of(target).StartCoroutine(Presa(target, source, T("corrente.m1") ? 4f : 2f));
            };
            EstadosDeCombate.AoAcertar[Shot("corrente")] = prender;
            System.Action<Health, Health> atordoar = (target, source) => { if (T("salto.m2")) target.Stun(.8f); };
            EstadosDeCombate.AoAcertar[Hit("salto")] = atordoar;
            // Extra hits (thorns of the roots, storm, splinters, combustion, ricochets, waves...): their own definitions.
            Extra("espinhos", Elemento.Seiva, .5f); Extra("tempestade", Elemento.Raio, 1.5f); Extra("estilhaco", Elemento.Nenhum, .3f);
            Extra("combustao", Elemento.Fogo, 1.5f); Extra("cometa", Elemento.Vento, 1.5f); Extra("choque", Elemento.Raio, .5f);
            Extra("gelido", Elemento.Gelo, .8f); Extra("copia", Elemento.Gelo, 1.5f); Extra("ricochete", Elemento.Raio, .6f); Extra("onda", Elemento.Raio, .6f);
            Extra("abraco", Elemento.Seiva, .3f); Extra("puxao", Elemento.Raio, .5f); Extra("furacao", Elemento.Vento, .2f);
            Extra("segundo", Elemento.Raio, .6f);
            Extra("vento", Elemento.Vento, .3f); Extra("giro", Elemento.Vento, .25f); Extra("breu", Elemento.Nenhum, .5f); Extra("explosaoVento", Elemento.Vento, .5f);
            var segundo = extras["segundo"]; segundo.shape = AttackShape.Projectile; segundo.projectileSpeed = 22; segundo.projectileRadius = .25f; segundo.range = 14; segundo.maximumTargets = 1;
            extras["gelido"].control = ControlEffect.Root; extras["gelido"].controlDuration = 1.5f;
            extras["copia"].control = ControlEffect.Root; extras["copia"].controlDuration = 1.5f;
            Health.GolpeAplicado += AoGolpe;
            Health.DamageTaken += EcoApanhou;
            EstadosDeCombate.BreuAcabou += BreuAcabou;
            EstadosDeCombate.PedraAcabou += PedraAcabou;
            EstadosDeCombate.MarcaEstourou += MarcaEstourou;
            EstadosDeCombate.EscudoQuebrou += EscudoQuebrou;
            return list;
        }

        static readonly Dictionary<string, AttackDefinition> hits = new Dictionary<string, AttackDefinition>();
        static readonly Dictionary<string, AttackDefinition> shots = new Dictionary<string, AttackDefinition>();
        static readonly Dictionary<string, AttackDefinition> extras = new Dictionary<string, AttackDefinition>();
        static readonly Dictionary<string, float> golpes = new Dictionary<string, float>();
        // Every definition made here (so the enchanted weapon knows an ability's hit from a weapon's blow).
        static readonly HashSet<AttackDefinition> nossas = new HashSet<AttackDefinition>();
        static AttackDefinition Hit(string id) => hits[id];
        static AttackDefinition Shot(string id) => shots[id];

        static AbilityDefinition Nova(string id, string nome, Elemento e, Subtipo s, float custo, float espera, float dano, ControlEffect control, float controlTime, string perto, string longe)
        {
            var a = ScriptableObject.CreateInstance<AbilityDefinition>();
            a.name = nome; a.displayName = nome; a.scriptId = id; a.effect = AbilityEffect.Scripted;
            a.elemento = e; a.subtipo = s; a.energyCost = custo; a.cooldown = espera;
            a.descricaoEspada = perto; a.descricaoCajado = longe;
            var color = Cor(id, e);
            var hit = ScriptableObject.CreateInstance<AttackDefinition>();
            hit.shape = AttackShape.Arc; hit.footprint = MeleeFootprint.Circle; hit.damage = 10;
            hit.range = 3; hit.arc = 360; hit.windup = .2f; hit.recovery = .3f; hit.knockback = 0; hit.color = color;
            hit.control = control; hit.controlDuration = controlTime;
            a.hit = hit; hits[id] = hit; nossas.Add(hit);
            var shot = Object.Instantiate(hit);
            shot.shape = AttackShape.Projectile; shot.range = 14; shot.projectileSpeed = 20; shot.projectileRadius = .3f; shot.maximumTargets = 1;
            shots[id] = shot; nossas.Add(shot);
            golpes[id] = dano;
            return a;
        }
        static void Extra(string id, Elemento e, float dano)
        {
            var x = ScriptableObject.CreateInstance<AttackDefinition>();
            x.shape = AttackShape.Arc; x.footprint = MeleeFootprint.Circle; x.range = 3; x.arc = 360; x.knockback = 0; x.color = EfeitosDeHabilidade.Cor(e);
            x.damage = 10; extras[id] = x; nossas.Add(x); golpes["x_" + id] = dano;
        }
        // Colour of an ability (the new ones have their own, not an element's).
        public static Color Cor(string id, Elemento e) =>
            id == "couraca" ? new Color(1f, .62f, .25f) : id == "salto" ? new Color(.95f, .85f, .6f) : id == "encantar" ? new Color(.7f, .55f, 1f) : EfeitosDeHabilidade.Cor(e);

        // Damage in golpes: one golpe = one basic blow of the weapon in hand.
        static AttackDefinition Golpes(HeroCombat c, AttackDefinition a, float quantos)
        {
            int baseDamage = c != null && c.BasicAttack != null ? c.BasicAttack.damage : 10;
            var e = c != null ? c.GetComponent<EstadosDeCombate>() : null;
            quantos *= escalaEco * (e != null && e.Pacto ? 1.6f : 1f);
            a.damage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * Mathf.Max(0, quantos)));
            return a;
        }
        static AttackDefinition X(HeroCombat c, string id, float mult = 1) => Golpes(c, extras[id], golpes["x_" + id] * mult);
        public static AttackDefinition AtaqueExtra(HeroCombat c, string id) => X(c, id);

        // ---------- Cost and wait (talents) ----------
        public static float Custo(AbilityDefinition a)
        {
            if (a == null) return 0;
            return a.energyCost;
        }
        public static float Espera(AbilityDefinition a)
        {
            if (a == null) return 0;
            if (a.scriptId == "bolha" && T("bolha.m3")) return a.cooldown * .7f;
            return a.cooldown;
        }

        // Second use within 3 s without waiting (Duas Rajadas, Pulo Duplo).
        static readonly Dictionary<string, float> segunda = new Dictionary<string, float>();
        static void SegundoUso(HeroCombat c, AbilityDefinition a)
        {
            segunda.TryGetValue(a.scriptId, out float ate);
            if (Time.time < ate) { segunda[a.scriptId] = 0; return; }   // this was the second: the normal wait stays
            segunda[a.scriptId] = Time.time + 3f;
            c.DefinirEspera(a, .35f);
        }

        // ---------- Each ability, near and far ----------
        public static void Executar(HeroCombat c, AbilityDefinition a)
        {
            bool longe = c.RangedWeapon;
            var me = c.Owner; var feet = c.transform.position; var f = c.Facing; var o = c.StrikePoint != null ? c.StrikePoint.position : feet + Vector3.up;
            var cor = Cor(a.scriptId, a.elemento);
            var hit = Golpes(c, Hit(a.scriptId), golpes[a.scriptId]);
            var shotDef = Golpes(c, Shot(a.scriptId), golpes[a.scriptId]);
            switch (a.scriptId)
            {
                case "raizes":
                {
                    hit.controlDuration = T("raizes.m1") ? 2.5f : 1.5f;
                    float r = (longe ? 2.8f : 3.4f) * (T("raizes.m3") ? 1.4f : 1f);
                    var center = longe ? Mira(c, 9) : feet;
                    if (longe) EfeitosDeHabilidade.Rastro(o, center + Vector3.up * .3f, cor);
                    if (T("raizes.g2")) { var pull = X(c, "abraco"); pull.knockback = 6; c.Resolver.Area(center + Vector3.up * .5f, r + 1.5f, f, 360, pull, me, c.TargetMask, c.WallMask, true, c.StrikeScale, false, -1); }
                    c.Resolver.Area(center + Vector3.up * .5f, r, f, 360, hit, me, c.TargetMask, c.WallMask, true, c.StrikeScale, c.Critical);
                    var presos = Atingidos(c.Resolver);
                    EfeitosDeHabilidade.Explosao(center, r, cor, 50);
                    EfeitosDeHabilidade.Extra("raizes", center, cor);
                    if (T("raizes.m2")) c.StartCoroutine(Espinhos(c, presos, hit.controlDuration));
                    if (T("raizes.g1")) ZonaDeHabilidade.Criar(c, center, r, 4, .5f, cor, true, h => { h.ApplyControl(ControlEffect.Root, 1f); if (T("raizes.m2")) h.ApplyHit(X(c, "espinhos", .5f), Vector3.zero, me, c.StrikeScale); });
                    break;
                }
                case "marca":
                case "brasa":
                    if (!longe)
                    {
                        bool todos = a.scriptId == "marca" && T("marca.g2");
                        float arc = todos ? 360 : a.scriptId == "marca" ? 90 : 120;
                        float range = (todos ? 4f : 3.4f) * (a.scriptId == "brasa" && T("brasa.m3") ? 1.5f : 1f);
                        c.Resolver.Area(o, range, f, arc, hit, me, c.TargetMask, c.WallMask, true, c.StrikeScale, c.Critical);
                        EfeitosDeHabilidade.Explosao(feet + f * 1.6f, todos ? 4 : 1.8f, cor, 40);
                        EfeitosDeHabilidade.Extra(a.scriptId + "_perto", o + f * 1.2f, Quaternion.LookRotation(f), 1);
                        if (a.scriptId == "brasa" && T("brasa.g1")) ZonaDeHabilidade.Criar(c, feet + f * 2f, 2.5f, 4, .5f, cor, true, h => burnHook(h, me));
                    }
                    else
                    {
                        if (a.scriptId == "brasa") shotDef.splashRadius = 2.2f * (T("brasa.m3") ? 1.5f : 1f);
                        if (a.scriptId == "marca") shotDef.splashRadius = T("marca.g2") ? 3f : 0;
                        c.Pool.Shoot(o + f * .3f, f, shotDef, me, c.TargetMask, c.WallMask, c.StrikeScale, c.Critical);
                        EfeitosDeHabilidade.Explosao(o + f * .6f, .8f, cor, 20);
                        EfeitosDeHabilidade.Extra(a.scriptId + "_longe", o + f * .6f, cor);
                        if (a.scriptId == "brasa" && T("brasa.g1")) ZonaDeHabilidade.Criar(c, Mira(c, 9), 2.5f, 4, .5f, cor, true, h => burnHook(h, me));
                    }
                    break;
                case "bolha":
                {
                    if (T("bolha.g1"))
                    {
                        var alvo = MaisPerto(c, Mira(c, 8), 3, null) ?? MaisPerto(c, feet, 8, null);
                        if (alvo != null)
                        {
                            alvo.Stun(2); alvo.ApplyControl(ControlEffect.Root, 2);
                            EfeitosDeHabilidade.Coluna(alvo.transform.position, 1.2f, cor);
                            EfeitosDeHabilidade.Extra("bolha", alvo.transform.position + Vector3.up, cor);
                        }
                        break;
                    }
                    float mais = T("bolha.m1") ? 1.5f : 1f;
                    if (!longe)
                        foreach (var ally in T("bolha.g2") ? Aliados(c, 6) : new List<Health> { me })
                            EstadosDeCombate.Of(ally).BloquearProximo(4 * mais, T("bolha.m2") ? 1f : .5f);
                    else
                        foreach (var ally in Aliados(c, T("bolha.g2") ? 10 : 6))
                            EstadosDeCombate.Of(ally).Escudo(Mathf.Max(1, Mathf.RoundToInt(ally.Maximum * .15f * mais)), 5, T("bolha.m2"));
                    ultimoCaster = c;
                    EfeitosDeHabilidade.Coluna(feet, 1.2f, cor);
                    EfeitosDeHabilidade.Extra("bolha", feet + Vector3.up, cor);
                    break;
                }
                case "brotar":
                {
                    float mais = T("brotar.m1") ? 1.5f : 1f, dura = T("brotar.m2") ? 8 : 5;
                    if (T("brotar.m3")) me.Soltar();
                    if (T("brotar.g2")) { EstadosDeCombate.Of(me).RoubarPorDano(.15f * mais, 6 + (dura - 5)); EfeitosDeHabilidade.Coluna(feet, 1f, cor); }
                    else if (T("brotar.g1"))
                    {
                        var at = feet;
                        ZonaDeHabilidade.Criar(c, at, 4f, 8 + (dura - 5), 1f, cor, false, h => h.Heal(Atributos.Cura(h, 4 * mais)));
                        Arvorezinha(at, 8 + (dura - 5));
                    }
                    else if (!longe) { EstadosDeCombate.Of(me).RouboDeVida(Mathf.Max(1, Mathf.RoundToInt(me.Maximum * .015f * mais)), dura); EfeitosDeHabilidade.Coluna(feet, 1f, cor); }
                    else
                    {
                        var circle = new GameObject("Brotar").AddComponent<CirculoDeCura>();
                        circle.Configurar(c, feet, 3.2f, 5 * mais, dura, cor);
                    }
                    EfeitosDeHabilidade.Extra("brotar", feet, cor);
                    break;
                }
                case "gelo":
                {
                    float dura = T("gelo.m3") ? 9 : 6;
                    foreach (var ally in longe ? Aliados(c, 6) : new List<Health> { me })
                    {
                        ally.Protect(T("gelo.m1") ? .45f : .3f, dura);
                        EstadosDeCombate.Of(ally).GeloNosGolpes(dura, T("gelo.m2") ? .7f : .5f);
                        if (T("gelo.g1")) EstadosDeCombate.Of(ally).Espinhos(dura);
                        EfeitosDeHabilidade.Coluna(ally.transform.position, 1f, cor);
                    }
                    EfeitosDeHabilidade.Extra("gelo", feet + Vector3.up, cor);
                    if (T("gelo.g2")) c.StartCoroutine(Depois(dura, () =>
                    {
                        if (c == null || !me.IsAlive) return;
                        var p = c.transform.position;
                        c.Resolver.Area(p + Vector3.up * .5f, 4, c.Facing, 360, X(c, "gelido"), me, c.TargetMask, c.WallMask, true, c.StrikeScale);
                        EfeitosDeHabilidade.Explosao(p, 4, cor, 60);
                    }));
                    break;
                }
                case "couraca":
                {
                    bool sentenca = T("couraca.g2");
                    float r = (longe ? 3 : 4) * (T("couraca.m2") ? 1.3f : 1f);
                    if (!longe)
                    {
                        if (sentenca)
                        {
                            var alvo = MaisPerto(c, feet, 4.5f, null);
                            if (alvo != null) { hit.maximumTargets = 1; c.Resolver.Area(alvo.transform.position + Vector3.up * .5f, 1.2f, f, 360, hit, me, c.TargetMask, c.WallMask, true, c.StrikeScale, c.Critical); hit.maximumTargets = 0; }
                            EfeitosDeHabilidade.Explosao(alvo != null ? alvo.transform.position : feet + f * 1.5f, 1.4f, cor, 40);
                        }
                        else
                        {
                            c.Resolver.Area(feet + Vector3.up * .5f, r, f, 360, hit, me, c.TargetMask, c.WallMask, true, c.StrikeScale, c.Critical);
                            EfeitosDeHabilidade.Explosao(feet, r, cor, 70);
                        }
                        EfeitosDeHabilidade.Tremer(.12f);
                    }
                    else
                    {
                        if (sentenca) { shotDef.splashRadius = 0; c.Pool.Shoot(o + f * .3f, f, shotDef, me, c.TargetMask, c.WallMask, c.StrikeScale, c.Critical); break; }
                        var ponto = Mira(c, 15);
                        EfeitosDeHabilidade.Rastro(o + Vector3.up * 2.5f, ponto + Vector3.up * .3f, cor);
                        c.StartCoroutine(Depois(.25f, () =>
                        {
                            if (c == null) return;
                            c.Resolver.Area(ponto + Vector3.up * .5f, r, f, 360, Golpes(c, Hit("couraca"), golpes["couraca"]), me, c.TargetMask, c.WallMask, true, c.StrikeScale, c.Critical);
                            EfeitosDeHabilidade.Explosao(ponto, r, cor, 60); EfeitosDeHabilidade.Tremer(.08f);
                        }));
                    }
                    break;
                }
                case "investida":
                    if (!longe) c.StartCoroutine(InvestidaPerto(c, a, cor));
                    else
                    {
                        var wind = hit; wind.knockback = 5;
                        wind.control = T("investida.m2") ? ControlEffect.Slow : ControlEffect.None; wind.controlDuration = 2; wind.slowMultiplier = .5f;
                        var golpeVento = new DamageResolver();
                        int acertos = golpeVento.Area(feet + Vector3.up * .5f, 3.2f, f, 360, wind, me, c.TargetMask, c.WallMask, true, c.StrikeScale, c.Critical);
                        EfeitosDeHabilidade.Explosao(feet, 3.2f, cor, 45);
                        var dir = T("investida.g2") ? f : -f;
                        float dura = .25f * (T("investida.m1") ? 1.5f : 1f);
                        c.Motor.StartCharge(dir, dura, 28);
                        EfeitosDeHabilidade.Rastro(feet + Vector3.up * .6f, feet + dir * 28 * dura + Vector3.up * .6f, cor);
                        if (T("investida.g1")) c.StartCoroutine(Depois(dura + .05f, () => Cometa(c, cor)));
                        if (T("investida.m3") && acertos > 0) c.DefinirEspera(a, c.EsperaDe(a) * .5f);
                    }
                    break;
                case "corrente":
                    hit.control = ControlEffect.None;
                    shotDef.control = ControlEffect.Root; shotDef.controlDuration = T("corrente.m1") ? 4 : 2;
                    if (!longe)
                    {
                        int quantos = T("corrente.m3") ? 3 : 1;
                        var ja = new List<Health>();
                        for (int i = 0; i < quantos; i++)
                        {
                            var alvo = MaisPerto(c, feet, 6, ja);
                            if (alvo == null) break;
                            ja.Add(alvo);
                            alvo.ApplyHit(hit, (alvo.transform.position - feet).normalized, me, c.StrikeScale, c.Critical);
                            CorrenteViva.Prender(c, alvo, T("corrente.m1") ? 6 : 4, cor);
                        }
                        if (ja.Count == 0) EfeitosDeHabilidade.Explosao(feet + f, 1, cor, 15);
                    }
                    else
                    {
                        int quantos = T("corrente.m3") ? 3 : 1;
                        for (int i = 0; i < quantos; i++)
                        {
                            var dir = Quaternion.Euler(0, (i - (quantos - 1) * .5f) * 15, 0) * f;
                            c.Pool.Shoot(o + dir * .3f, dir, shotDef, me, c.TargetMask, c.WallMask, c.StrikeScale, c.Critical);
                        }
                        EfeitosDeHabilidade.Explosao(o + f * .6f, .8f, cor, 20);
                    }
                    break;
                case "salto":
                    c.StartCoroutine(longe ? SaltoLonge(c, cor) : SaltoPerto(c, cor));
                    if (T("salto.m3")) SegundoUso(c, a);
                    break;
                case "parede":
                {
                    float dura = (longe ? 4 : 3) + (T("parede.m1") ? 2 : 0);
                    float largura = (longe ? 6 : 4.5f) * (T("parede.m2") ? 1.5f : 1f);
                    bool anel = T("parede.g1");
                    var at = anel || !longe ? feet : Mira(c, 12);
                    var dir = at - feet; dir.y = 0; if (dir.sqrMagnitude < .01f) dir = f;
                    ParedeDeVento.Criar(c, at, dir.normalized, largura, dura, !longe || anel, anel, longe, cor);
                    break;
                }
                case "redemoinho":
                {
                    float raio = (longe ? 5 : 6) * (T("redemoinho.m1") ? 1.5f : 1f), dura = longe ? 2.5f : 1.2f;
                    var at = longe ? Mira(c, 10) : feet;
                    var giro = X(c, "giro", T("redemoinho.m2") ? 2 : 1);
                    var presos = new HashSet<Health>();
                    var z = ZonaDeHabilidade.Criar(c, at, raio, dura, .2f, cor, true, h =>
                    {
                        presos.Add(h);
                        var centro = longe ? at : c.transform.position;
                        var to = centro - h.transform.position; to.y = 0;
                        if (to.magnitude > 1.1f) h.Carry(h.transform.position + Vector3.ClampMagnitude(to, 1.1f), .22f);
                        h.ApplyHit(giro, Vector3.zero, me, c.StrikeScale);
                    });
                    if (!longe) z.seguir = c.transform;
                    EfeitosDeHabilidade.Explosao(at, raio * .6f, cor, 40);
                    c.StartCoroutine(Depois(dura, () =>
                    {
                        if (c == null) return;
                        var centro = longe ? at : c.transform.position;
                        foreach (var h in presos)
                        {
                            if (h == null || !h.IsAlive) continue;
                            if (T("redemoinho.m3")) h.ApplyControl(ControlEffect.Slow, 2, .6f);
                            if (T("redemoinho.g2")) { h.Carry(centro, .2f); h.ApplyControl(ControlEffect.Root, 1.5f); }
                        }
                        if (T("redemoinho.g1"))
                        {
                            var boom = X(c, "explosaoVento"); boom.knockback = 7;
                            new DamageResolver().Area(centro + Vector3.up * .5f, raio, c.Facing, 360, boom, me, c.TargetMask, c.WallMask, true, c.StrikeScale);
                            EfeitosDeHabilidade.Explosao(centro, raio, cor, 60); EfeitosDeHabilidade.Tremer(.1f);
                        }
                    }));
                    break;
                }
                case "sopro":
                {
                    float maior = T("sopro.m1") ? 1.4f : 1f;
                    hit.knockback = (longe ? 3 : 7) * (T("sopro.g1") ? 2 : 1);
                    hit.control = longe ? ControlEffect.Slow : ControlEffect.None; hit.controlDuration = 2; hit.slowMultiplier = .7f;
                    var resolver = new DamageResolver();
                    if (!longe)
                    {
                        resolver.Area(o, 5 * maior, f, 70 * maior, hit, me, c.TargetMask, c.WallMask, true, c.StrikeScale, c.Critical);
                        EfeitosDeHabilidade.Explosao(feet + f * 2.5f, 2.5f * maior, cor, 50);
                    }
                    else
                    {
                        hit.footprint = MeleeFootprint.Line; hit.width = 2.2f * maior;
                        resolver.Area(o, 12 * maior, f, 30, hit, me, c.TargetMask, c.WallMask, true, c.StrikeScale, c.Critical);
                        hit.footprint = MeleeFootprint.Circle;
                        EfeitosDeHabilidade.Rastro(o, o + f * 12 * maior, cor);
                    }
                    int apagados = 0;
                    foreach (var h in Atingidos(resolver))
                    {
                        if (h == null) continue;
                        var e = EstadosDeCombate.Of(h);
                        apagados += e.LimparBons();
                        if (T("sopro.m2")) e.Expor(4);
                        if (T("sopro.g1"))
                        {
                            var away = h.transform.position - feet; away.y = 0;
                            if (away.sqrMagnitude > .01f && Physics.Raycast(h.transform.position + Vector3.up, away.normalized, 3f, c.WallMask, QueryTriggerInteraction.Ignore)) h.Stun(1);
                        }
                    }
                    if (T("sopro.m3") && apagados > 0) EnergiaInterior.Of(c).Ganhar(10 * apagados);
                    if (T("sopro.g2")) foreach (var ally in Aliados(c, 6)) EstadosDeCombate.Of(ally).LimparRuins();
                    break;
                }
                case "pacto":
                    EstadosDeCombate.Of(me).Pactuar(10);
                    EfeitosDeHabilidade.Coluna(feet, 1.2f, new Color(.8f, .05f, .1f)); EfeitosDeHabilidade.Explosao(feet, 2, new Color(.8f, .05f, .1f), 50);
                    break;
                case "breu":
                    EstadosDeCombate.Of(me).VirarBreu(8);
                    me.Soltar();
                    EfeitosDeHabilidade.Coluna(feet, 1.4f, new Color(.25f, .05f, .4f)); EfeitosDeHabilidade.Explosao(feet, 3, new Color(.4f, .1f, .6f), 70); EfeitosDeHabilidade.Tremer(.12f);
                    break;
                case "eco":
                {
                    EstadosDeCombate.Of(me).Ecoar(10);
                    var sombra = Copia(c, feet, new Color(.6f, .65f, 1f));
                    sombra.transform.SetParent(c.transform, true); sombra.transform.localPosition = new Vector3(-.9f, 1, -.7f);
                    c.StartCoroutine(SumirEco(me, sombra));
                    break;
                }
                case "pedra":
                    EstadosDeCombate.Of(me).Petrificar(4);
                    EfeitosDeHabilidade.Coluna(feet, 1.2f, new Color(.6f, .55f, .5f)); EfeitosDeHabilidade.Tremer(.08f);
                    break;
                case "encantar":
                {
                    float dura = T("encantar.m1") ? 12 : 8;
                    EstadosDeCombate.Of(me).Encantar(dura);
                    EfeitosDeHabilidade.Coluna(feet, 1.1f, cor);
                    EfeitosDeHabilidade.Explosao(o, 1, cor, 30);
                    break;
                }
            }
            // Eco: the attack abilities are repeated 0,6 s later with half the damage.
            var eu = me.GetComponent<EstadosDeCombate>();
            if (eu != null && eu.Eco && !repetindo && Ecoa(a.scriptId))
                c.StartCoroutine(Depois(.6f, () =>
                {
                    if (c == null || !me.IsAlive) return;
                    repetindo = true; escalaEco = .5f;
                    try { Executar(c, a); } finally { repetindo = false; escalaEco = 1; }
                }));
        }
        static bool repetindo; static float escalaEco = 1;
        static bool Ecoa(string id) => id == "raizes" || id == "marca" || id == "brasa" || id == "couraca" || id == "corrente" || id == "redemoinho" || id == "sopro";

        // Where an ability lands: the aimed point (mouse / auto-aimed enemy) up to its range; outside, the farthest
        // point in that direction; never through a wall (Fabricio, 03/12/2026).
        static Vector3 Mira(HeroCombat c, float max)
        {
            var feet = c.transform.position;
            Vector3 alvo;
            if (c.PontoMirado.HasValue) { var d = c.PontoMirado.Value - feet; d.y = 0; if (d.magnitude > max) d = d.normalized * max; alvo = feet + d; }
            else alvo = feet + c.Facing * max;
            var dir = alvo - feet; dir.y = 0; float dist = dir.magnitude;
            if (dist < .2f) return feet;
            return Livre(c, Ponto(c, feet + Vector3.up, dir / dist, dist));
        }
        // A landing spot where the hero fits (not inside the dummy, an enemy, a wall or a rock): walks back toward the
        // hero until there is room (Fabricio, 03/12: the jumps left him stuck on top of the dummy).
        public static Vector3 Livre(HeroCombat c, Vector3 p)
        {
            var feet = c.transform.position;
            // + the deep water (layer "Water", 04/12/2026): jumps may cross a river, never land in it.
            int mask = c.WallMask | c.TargetMask | (1 << 4);
            var volta = feet - p; volta.y = 0; float total = volta.magnitude;
            var passo = total > .01f ? volta / total : Vector3.zero;
            for (float andado = 0; andado <= total + .01f; andado += .4f)
            {
                var q = p + passo * andado;
                if (!Physics.CheckCapsule(q + Vector3.up * .55f, q + Vector3.up * 1.5f, .45f, mask, QueryTriggerInteraction.Ignore)) return q;
            }
            return feet;
        }
        // Name of each form (the ability's name stays the same; the form shows on the card).
        public static string NomeDaForma(string id, bool longe)
        {
            switch (id)
            {
                case "couraca": return longe ? "Prego de Cristal" : "Golpe Rachador";
                case "investida": return longe ? "Recuo" : "Investida";
                case "salto": return longe ? "Passo Fantasma" : "Salto Esmagador";
                case "parede": return longe ? "Corredor" : "Muralha";
                case "redemoinho": return longe ? "Olho da Tempestade" : "Giro";
                case "sopro": return longe ? "Corrente de Ar" : "Sopro";
            }
            return "";
        }

        // ---------- Pieces of the abilities ----------
        static System.Action<Health, Health> burnHook => EstadosDeCombate.AoAcertar[Hit("brasa")];
        static HeroCombat ultimoCaster;

        static IEnumerator Depois(float s, System.Action fazer) { yield return new WaitForSeconds(s); fazer(); }

        static List<Health> Atingidos(DamageResolver r)
        { var l = new List<Health>(); for (int i = 0; i < r.Struck; i++) if (r.StruckAt(i) != null) l.Add(r.StruckAt(i)); return l; }

        // Espinhos (Raízes): half a blow per second to whoever is still held.
        static IEnumerator Espinhos(HeroCombat c, List<Health> presos, float dura)
        {
            for (float t = 0; t < dura; t += 1)
            {
                yield return new WaitForSeconds(1);
                if (c == null) yield break;
                foreach (var h in presos) if (h != null && h.IsAlive && h.ControlMultiplier < 1) h.ApplyHit(X(c, "espinhos"), Vector3.zero, c.Owner, c.StrikeScale);
            }
        }
        // Combustão (Brasa): 3 s later the ember explodes on whoever it caught.
        static IEnumerator Combustao(Health target, Health source)
        {
            yield return new WaitForSeconds(3);
            if (target == null || !target.IsAlive || source == null) yield break;
            var c = source.GetComponent<HeroCombat>(); if (c == null) yield break;
            var at = target.transform.position;
            new DamageResolver().Area(at + Vector3.up * .5f, 2.5f, c.Facing, 360, X(c, "combustao"), source, c.TargetMask, c.WallMask, true, c.StrikeScale);
            EfeitosDeHabilidade.Explosao(at, 2.5f, EfeitosDeHabilidade.Cor(Elemento.Fogo), 60);
        }
        // Corrente far: while the target is held, shock / life link / final pull.
        static IEnumerator Presa(Health target, Health source, float dura)
        {
            var c = source != null ? source.GetComponent<HeroCombat>() : null;
            if (c == null) yield break;
            CorrenteViva.Elos.Add(target);
            for (float t = 0; t < dura; t += 1)
            {
                yield return new WaitForSeconds(1);
                if (target == null || !target.IsAlive || c == null) break;
                if (T("corrente.m2")) target.ApplyHit(X(c, "choque"), Vector3.zero, source, c.StrikeScale);
            }
            CorrenteViva.Elos.Remove(target);
            if (T("corrente.g1") && target != null && target.IsAlive && c != null) CorrenteViva.PuxaoFinal(c, target);
        }
        // Furacão (Rajada): a whirlwind that pulls the enemies around for 2 s.
        static void Furacao(HeroCombat c, Vector3 at, Color cor)
        {
            if (c == null) return;
            ZonaDeHabilidade.Criar(c, at, 4f, 2, .2f, cor, true, h => { var to = at - h.transform.position; to.y = 0; h.Carry(h.transform.position + Vector3.ClampMagnitude(to, 1.2f), .25f); h.ApplyHit(X(c, "furacao"), Vector3.zero, c.Owner, c.StrikeScale); });
            EfeitosDeHabilidade.Explosao(at, 4, cor, 50);
        }
        static void Cometa(HeroCombat c, Color cor)
        {
            if (c == null) return;
            var p = c.transform.position;
            new DamageResolver().Area(p + Vector3.up * .5f, 3, c.Facing, 360, X(c, "cometa"), c.Owner, c.TargetMask, c.WallMask, true, c.StrikeScale, c.Critical);
            EfeitosDeHabilidade.Explosao(p, 3, cor, 60); EfeitosDeHabilidade.Tremer(.1f);
        }
        // Investida near: runs 8 m hitting whoever is in the way (knocked down 1 s by the hit's hook).
        static IEnumerator InvestidaPerto(HeroCombat c, AbilityDefinition a, Color cor)
        {
            var me = c.Owner; var f = c.Facing; var start = c.transform.position;
            // Up to 8 m (12 with "Mais Longe"); stops at the aimed point when it is closer.
            float max = 8 * (T("investida.m1") ? 1.5f : 1f), dist = max;
            if (c.PontoMirado.HasValue) { var d = c.PontoMirado.Value - start; d.y = 0; dist = Mathf.Clamp(d.magnitude, 2, max); }
            float dura = dist / 26f;
            var hit = Golpes(c, Hit("investida"), T("investida.g2") ? 1f : golpes["investida"]);
            hit.knockback = T("investida.g2") ? 0 : 3; hit.control = ControlEffect.None;
            if (!c.Motor.StartCharge(f, dura, 26)) yield break;
            var resolver = new DamageResolver(); resolver.Clear();
            for (float t = 0; t < dura + .05f; t += Time.deltaTime)
            {
                if (c == null) yield break;
                resolver.Area(c.transform.position + Vector3.up * .5f, 1.7f, f, 360, hit, me, c.TargetMask, c.WallMask, false, c.StrikeScale, c.Critical, 1);
                yield return null;
            }
            EfeitosDeHabilidade.Rastro(start + Vector3.up * .6f, c.transform.position + Vector3.up * .6f, cor);
            if (resolver.Struck > 0) EfeitosDeHabilidade.Tremer(.08f);
            if (T("investida.g1")) Cometa(c, cor);
            if (T("investida.m3") && resolver.Struck > 0) c.DefinirEspera(a, c.EsperaDe(a) * .5f);
        }
        // Pulo de Ataque near: a jump of up to 10 m and a landing that hits around.
        static IEnumerator SaltoPerto(HeroCombat c, Color cor)
        {
            var me = c.Owner; var start = c.transform.position; var f = c.Facing;
            var to = Mira(c, 10);
            const float dura = .45f;
            for (float t = 0; t < dura; t += Time.deltaTime)
            {
                if (c == null) yield break;
                float k = t / dura;
                c.Motor.Blink(Vector3.Lerp(start, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2.5f);
                yield return null;
            }
            if (c == null) yield break;
            c.Motor.Blink(to);
            Impacto(c, to, cor);
            if (T("salto.g2")) c.StartCoroutine(Depois(3, () => { if (c != null && me.IsAlive) { EfeitosDeHabilidade.Coluna(c.transform.position, 1, cor); c.Motor.Blink(start); EfeitosDeHabilidade.Coluna(start, 1, cor); } }));
        }
        // Pulo de Ataque far: vanish and reappear 8 m ahead; an ice copy stays behind and explodes.
        static IEnumerator SaltoLonge(HeroCombat c, Color cor)
        {
            var me = c.Owner; var start = c.transform.position; var f = c.Facing;
            var to = Mira(c, 8);
            var gelo = EfeitosDeHabilidade.Cor(Elemento.Gelo);
            EfeitosDeHabilidade.Coluna(start, 1, gelo);
            var copia = Copia(c, start, gelo);
            c.Motor.Blink(to);
            EfeitosDeHabilidade.Coluna(to, 1, cor);
            yield return new WaitForSeconds(1);
            if (copia != null) Object.Destroy(copia);
            if (c == null) yield break;
            var x = X(c, "copia", T("salto.m1") ? 1.5f : 1f);
            new DamageResolver().Area(start + Vector3.up * .5f, 3, f, 360, x, me, c.TargetMask, c.WallMask, true, c.StrikeScale, c.Critical);
            foreach (var h in Perto(c, start, 3)) if (T("salto.m2")) h.Stun(.8f);
            EfeitosDeHabilidade.Explosao(start, 3, gelo, 60); EfeitosDeHabilidade.Tremer(.08f);
            if (T("salto.g1")) ZonaDeHabilidade.Criar(c, start, 3, 4, .5f, gelo, true, h => h.ApplyControl(ControlEffect.Slow, .7f, .5f));
            if (T("salto.g2")) c.StartCoroutine(Depois(2, () => { if (c != null && me.IsAlive) { c.Motor.Blink(start); EfeitosDeHabilidade.Coluna(start, 1, cor); } }));
        }
        static void Impacto(HeroCombat c, Vector3 at, Color cor)
        {
            var hit = Golpes(c, Hit("salto"), golpes["salto"] * (T("salto.m1") ? 1.5f : 1f));
            hit.knockback = 3;
            c.Resolver.Area(at + Vector3.up * .5f, 3, c.Facing, 360, hit, c.Owner, c.TargetMask, c.WallMask, true, c.StrikeScale, c.Critical);
            EfeitosDeHabilidade.Explosao(at, 3, cor, 70); EfeitosDeHabilidade.Tremer(.15f);
            if (T("salto.g1")) ZonaDeHabilidade.Criar(c, at, 3, 4, .5f, cor, true, h => h.ApplyControl(ControlEffect.Slow, .7f, .5f));
        }
        // A see-through ice figure where the hero was (a copy of his shape, made of a capsule and glow).
        static GameObject Copia(HeroCombat c, Vector3 at, Color cor)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Object.Destroy(go.GetComponent<Collider>());
            go.name = "CopiaDeGelo"; go.transform.position = at + Vector3.up; go.transform.localScale = new Vector3(.7f, .95f, .7f);
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = EfeitosDeHabilidade.Brilho; r.material.color = new Color(cor.r, cor.g, cor.b, .5f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            EfeitosDeHabilidade.Aura(go.transform, cor, true, .5f, 25);
            return go;
        }
        static void Arvorezinha(Vector3 at, float dura)
        {
            var root = new GameObject("ArvoreDaVida"); root.transform.position = at;
            var tronco = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.Destroy(tronco.GetComponent<Collider>());
            tronco.transform.SetParent(root.transform, false); tronco.transform.localPosition = Vector3.up * .5f; tronco.transform.localScale = new Vector3(.18f, .5f, .18f);
            tronco.GetComponent<Renderer>().material.color = new Color(.4f, .27f, .15f);
            var copa = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.Destroy(copa.GetComponent<Collider>());
            copa.transform.SetParent(root.transform, false); copa.transform.localPosition = Vector3.up * 1.2f; copa.transform.localScale = Vector3.one * .9f;
            var verde = EfeitosDeHabilidade.Cor(Elemento.Seiva);
            copa.GetComponent<Renderer>().material.color = verde;
            EfeitosDeHabilidade.Aura(copa.transform, verde, true, .5f, 20);
            Object.Destroy(root, dura);
        }

        // ---------- Secret abilities ----------
        static IEnumerator SumirEco(Health me, GameObject sombra)
        {
            var e = EstadosDeCombate.Of(me);
            yield return null;
            while (me != null && me.IsAlive && e.Eco) yield return null;
            if (sombra != null) { EfeitosDeHabilidade.Explosao(sombra.transform.position, 1, new Color(.6f, .65f, 1f), 25); Object.Destroy(sombra); }
        }
        // A strong blow (15% of the life or more) breaks the echo and stuns for 1,2 s.
        static void EcoApanhou(Health vitima, int dano, bool critico)
        {
            if (vitima == null || vitima.Faction != CombatFaction.Player || dano < vitima.Maximum * .15f) return;
            var e = vitima.GetComponent<EstadosDeCombate>();
            if (e == null || !e.Eco) return;
            e.QuebrarEco(); vitima.Stun(1.2f);
            EfeitosDeHabilidade.Explosao(vitima.transform.position + Vector3.up, 1.2f, new Color(.6f, .65f, 1f), 40);
        }
        // The end of the Avatar do Breu: no Fôlego and slow for 4 s.
        static void BreuAcabou(Health h)
        {
            if (h == null) return;
            EnergiaInterior.Of(h).Esvaziar(4);
            h.ApplyControl(ControlEffect.Slow, 4, .5f);
            EfeitosDeHabilidade.Explosao(h.transform.position, 1.5f, new Color(.25f, .05f, .4f), 30);
        }
        // The end of the Coração de Pedra: half of all the damage held, at once (it can kill).
        static void PedraAcabou(Health h)
        {
            if (h == null) return;
            var e = h.GetComponent<EstadosDeCombate>(); if (e == null) return;
            int metade = e.PedraGuardada / 2;
            EfeitosDeHabilidade.Explosao(h.transform.position + Vector3.up, 1.4f, new Color(.6f, .55f, .5f), 40); EfeitosDeHabilidade.Tremer(.1f);
            if (metade > 0) h.PerderVida(metade, true);
        }

        // ---------- Rarity and the numbers of the ability card ----------
        // 0 Comum · 1 Incomum · 2 Rara · 3 Épica · 4 Lendária · 5 Secreta. Every one is good somewhere: a Comum can beat a
        // Lendária in the right moment; the rarity says how special it is, not that it always wins.
        public static int Raridade(string id) =>
            id == "pacto" || id == "breu" || id == "eco" || id == "pedra" ? 5 :
            id == "encantar" ? 4 :
            id == "couraca" || id == "salto" || id == "parede" ? 3 :
            id == "corrente" || id == "sopro" || id == "redemoinho" ? 2 :
            id == "marca" || id == "bolha" || id == "gelo" || id == "investida" ? 1 : 0;
        // Style of each ability (04/12/2026): how the backpack groups them so the player can build the kit.
        // 0 Dano · 1 Controle · 2 Movimento · 3 Defesa · 4 Apoio (cura e enfraquecer) · 5 Secreta.
        public static int Estilo(string id) =>
            Raridade(id) == 5 ? 5 :
            id == "brasa" || id == "marca" || id == "encantar" ? 0 :
            id == "raizes" || id == "corrente" || id == "redemoinho" || id == "sopro" ? 1 :
            id == "investida" || id == "salto" ? 2 :
            id == "bolha" || id == "gelo" || id == "parede" ? 3 : 4;
        public static readonly string[] NomesDeEstilo = { "Dano", "Controle", "Movimento", "Defesa", "Apoio", "Secreta" };
        public static bool Secreta(string id) => Raridade(id) == 5;
        public static readonly string[] NomesDeRaridade = { "Comum", "Incomum", "Rara", "Épica", "Lendária", "Secreta" };
        public static readonly Color[] CoresDeRaridade =
        {
            new Color(.78f, .78f, .76f), new Color(.35f, .85f, .4f), new Color(.3f, .6f, 1f),
            new Color(.72f, .42f, 1f), new Color(1f, .76f, .25f), new Color(1f, .22f, .32f)
        };
        public static Color CorDaRaridade(string id) => CoresDeRaridade[Raridade(id)];
        // Damage of one use, in golpes of the weapon (0 = none).
        public static float GolpesDe(string id) => golpes.TryGetValue(id, out var g) && g >= .2f ? g : 0;
        // Reach and duration of each form, short (for the card).
        public static string Alcance(string id, bool longe)
        {
            switch (id)
            {
                case "raizes": return longe ? "até 9 m · área 2,8 m · prende 1,5 s" : "4 m em volta · prende 1,5 s";
                case "marca": return longe ? "tiro 14 m · marca 6 s" : "à frente 3,4 m · marca 6 s";
                case "brasa": return longe ? "tiro 14 m · área 2,2 m · 5 s" : "à frente 3,4 m · 5 s";
                case "bolha": return longe ? "aliados em 6 m · 5 s" : "você · bloqueia 4 s";
                case "brotar": return longe ? "círculo 3,2 m · 5 s" : "você · 5 s";
                case "gelo": return longe ? "aliados em 6 m · 6 s" : "você · 6 s";
                case "couraca": return longe ? "até 15 m · área 3 m · 5 s" : "4 m em volta · 5 s";
                case "investida": return longe ? "pulo de 7 m para trás" : "avança até 8 m · derruba 1 s";
                case "corrente": return longe ? "tiro 14 m · prende 2 s" : "inimigo em 6 m · 4 s";
                case "salto": return longe ? "até 8 m · cópia explode em 1 s" : "até 10 m · impacto 3 m";
                case "encantar": return longe ? "8 s · 4 ricochetes" : "8 s · ondas de 6 m";
                case "parede": return longe ? "até 12 m · 6 m de largura · 4 s" : "na sua frente · 3 s";
                case "redemoinho": return longe ? "até 10 m · puxa 5 m · 2,5 s" : "puxa 6 m · 1,2 s";
                case "sopro": return longe ? "linha de 12 m" : "cone de 5 m";
                case "pacto": return "10 s";
                case "breu": return "8 s";
                case "eco": return "10 s";
                case "pedra": return "4 s";
            }
            return "";
        }

        // ---------- Talents that listen to the hits ----------
        static float ultimaOnda;
        static void AoGolpe(Health target, Health source, AttackDefinition attack, int dano)
        {
            if (source == null || attack == null || nossas.Contains(attack) || source.Faction != CombatFaction.Player) return;
            var c = source.GetComponent<HeroCombat>(); if (c == null) return;
            var e = source.GetComponent<EstadosDeCombate>();
            // Arma Encantada: the weapon's own blows ricochet (far) or send a cutting wave (near).
            if (e != null && e.Encantado)
            {
                float forca = T("encantar.m3") ? 1.5f : 1f; // 0,6 → 0,9 of a blow
                if (T("encantar.g2")) Dobrar(c, target, attack, forca);
                else if (attack.shape == AttackShape.Projectile) c.StartCoroutine(Ricochete(c, target, T("encantar.m2") ? 6 : 4, forca));
                else if (Time.time - ultimaOnda > .2f) { ultimaOnda = Time.time; Onda(c, c.Facing, forca); }
            }
            // Avatar do Breu: the weapon's blows hit in an area around whoever they reach.
            if (e != null && e.Breu)
            {
                new DamageResolver().Area(target.transform.position + Vector3.up * .5f, 2.5f, c.Facing, 360, X(c, "breu"), source, c.TargetMask, c.WallMask, true, c.StrikeScale);
                EfeitosDeHabilidade.Explosao(target.transform.position, 1.2f, new Color(.4f, .1f, .6f), 12);
            }
            // Estilhaços (Quebra-Couraça): a blow on a cracked enemy throws splinters at 2 neighbours.
            var alvo = target.GetComponent<EstadosDeCombate>();
            if (alvo != null && alvo.Estilhacos && alvo.QuemQuebrou == source)
            {
                var ja = new List<Health> { target };
                for (int i = 0; i < 2; i++)
                {
                    var v = MaisPerto(c, target.transform.position, 4, ja); if (v == null) break; ja.Add(v);
                    EfeitosDeHabilidade.Rastro(target.transform.position + Vector3.up, v.transform.position + Vector3.up, Cor("couraca", Elemento.Nenhum));
                    v.ApplyHit(X(c, "estilhaco"), (v.transform.position - target.transform.position).normalized, source, c.StrikeScale);
                }
            }
            // Elo de Vida (Corrente): heal 10% of the damage done to a chained enemy.
            if (T("corrente.g2") && CorrenteViva.Elos.Contains(target)) source.Heal(Mathf.Max(1, Mathf.RoundToInt(dano * .1f)));
        }
        static IEnumerator Ricochete(HeroCombat c, Health primeiro, int saltos, float forca)
        {
            var ja = new List<Health> { primeiro }; var de = primeiro;
            var x = X(c, "ricochete", forca);
            if (T("encantar.g1")) { x.control = ControlEffect.Root; x.controlDuration = .5f; } else x.control = ControlEffect.None;
            var cor = Cor("encantar", Elemento.Raio);
            for (int i = 0; i < saltos; i++)
            {
                yield return new WaitForSeconds(.08f);
                if (c == null || de == null) yield break;
                var para = MaisPerto(c, de.transform.position, 7, ja); if (para == null) yield break;
                ja.Add(para);
                EfeitosDeHabilidade.Rastro(de.transform.position + Vector3.up, para.transform.position + Vector3.up, cor);
                para.ApplyHit(x, (para.transform.position - de.transform.position).normalized, c.Owner, c.StrikeScale);
                de = para;
            }
        }
        static void Onda(HeroCombat c, Vector3 dir, float forca)
        {
            var x = X(c, "onda", forca);
            if (T("encantar.g1")) { x.control = ControlEffect.Root; x.controlDuration = .5f; } else x.control = ControlEffect.None;
            x.footprint = MeleeFootprint.Line; x.width = 1.6f; x.knockback = 1;
            float alcance = T("encantar.m2") ? 9 : 6;
            var o = c.transform.position + Vector3.up * .6f;
            new DamageResolver().Area(o, alcance, dir, 30, x, c.Owner, c.TargetMask, c.WallMask, true, c.StrikeScale);
            EfeitosDeHabilidade.Rastro(o + dir * .8f, o + dir * alcance, Cor("encantar", Elemento.Raio));
        }
        // Golpe Duplo: each blow that lands sends a second one (a shot at another enemy, or two waves in a V).
        static void Dobrar(HeroCombat c, Health target, AttackDefinition attack, float forca)
        {
            if (attack.shape == AttackShape.Projectile)
            {
                var outro = MaisPerto(c, c.transform.position, 14, new List<Health> { target }) ?? target;
                var de = c.StrikePoint != null ? c.StrikePoint.position : c.transform.position + Vector3.up;
                var dir = outro.transform.position + Vector3.up - de; dir.y = 0;
                c.Pool.Shoot(de, dir.sqrMagnitude > .01f ? dir.normalized : c.Facing, X(c, "segundo", forca), c.Owner, c.TargetMask, c.WallMask, c.StrikeScale);
            }
            else if (Time.time - ultimaOnda > .2f)
            {
                ultimaOnda = Time.time;
                Onda(c, Quaternion.Euler(0, -20, 0) * c.Facing, forca); Onda(c, Quaternion.Euler(0, 20, 0) * c.Facing, forca);
            }
        }
        static void MarcaEstourou(Health target, Health source)
        {
            if (source == null || source.Faction != CombatFaction.Player || target == null) return;
            var c = source.GetComponent<HeroCombat>(); if (c == null) return;
            var cor = EfeitosDeHabilidade.Cor(Elemento.Raio);
            if (T("marca.g1"))
            {
                new DamageResolver().Area(target.transform.position + Vector3.up * .5f, 3, c.Facing, 360, X(c, "tempestade"), source, c.TargetMask, c.WallMask, true, c.StrikeScale);
                EfeitosDeHabilidade.Rastro(target.transform.position + Vector3.up * 7, target.transform.position, cor);
                EfeitosDeHabilidade.Explosao(target.transform.position, 3, cor, 50);
            }
            if (T("marca.m3"))
            {
                var v = MaisPerto(c, target.transform.position, 6, new List<Health> { target });
                if (v != null)
                {
                    EfeitosDeHabilidade.Rastro(target.transform.position + Vector3.up, v.transform.position + Vector3.up, cor);
                    EstadosDeCombate.Of(v).Marcar(source, T("marca.m1") ? 1f : .6f, 6, 1);
                }
            }
        }
        // Devolução (Bolha far): the bubble bursts when it breaks, pushing the enemies around.
        static void EscudoQuebrou(Health dono)
        {
            var c = ultimoCaster; if (c == null || dono == null) return;
            var push = X(c, "abraco", .3f); push.knockback = 6;
            new DamageResolver().Area(dono.transform.position + Vector3.up * .5f, 3.5f, c.Facing, 360, push, c.Owner, c.TargetMask, c.WallMask, true, c.StrikeScale);
            EfeitosDeHabilidade.Explosao(dono.transform.position, 3.5f, EfeitosDeHabilidade.Cor(Elemento.Agua), 40);
        }

        // ---------- Helpers ----------
        // Where a thrown thing lands: in front, or just before a wall.
        static Vector3 Ponto(HeroCombat c, Vector3 from, Vector3 f, float distance)
        {
            var to = from + f * distance;
            if (Physics.Linecast(from, to, out var hit, c.WallMask, QueryTriggerInteraction.Ignore)) to = hit.point - f * .5f;
            if (Physics.Raycast(to + Vector3.up * 2, Vector3.down, out var ground, 6, ~(1 << 4), QueryTriggerInteraction.Ignore)) to.y = ground.point.y; // not on top of the invisible deep-water blocks else to.y = c.transform.position.y;
            return to;
        }
        static readonly Collider[] perto = new Collider[48];
        // Living enemies of the hero within a radius.
        public static List<Health> Perto(HeroCombat c, Vector3 at, float radius)
        {
            var list = new List<Health>();
            int count = Physics.OverlapSphereNonAlloc(at, radius, perto, c.TargetMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var h = perto[i].GetComponentInParent<Health>();
                if (h != null && h.CanReceiveFrom(c.Owner) && !list.Contains(h)) list.Add(h);
            }
            System.Array.Clear(perto, 0, count);
            return list;
        }
        static Health MaisPerto(HeroCombat c, Vector3 at, float radius, List<Health> menos)
        {
            Health best = null; float bestD = float.MaxValue;
            foreach (var h in Perto(c, at, radius))
            {
                if (menos != null && menos.Contains(h)) continue;
                float d = (h.transform.position - at).sqrMagnitude;
                if (d < bestD) { bestD = d; best = h; }
            }
            return best;
        }

        // You and the allies near you.
        static readonly Collider[] near = new Collider[24];
        public static List<Health> Aliados(HeroCombat c, float radius)
        {
            var list = new List<Health> { c.Owner };
            int count = Physics.OverlapSphereNonAlloc(c.transform.position, radius, near, c.AllyMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var h = near[i].GetComponentInParent<Health>();
                if (h != null && h.IsAlive && h.Faction == CombatFaction.Player && !h.HostilAosJogadores && !list.Contains(h)) list.Add(h);
            }
            System.Array.Clear(near, 0, count);
            return list;
        }
    }

    // Healing circle on the ground (Brotar with a ranged weapon).
    public sealed class CirculoDeCura : MonoBehaviour
    {
        HeroCombat owner; float radius, perSecond, until, next; Color color;
        public void Configurar(HeroCombat c, Vector3 at, float r, float heal, float seconds, Color cor)
        {
            owner = c; radius = r; perSecond = heal; until = Time.time + seconds; color = cor;
            transform.position = at;
            EfeitosDeHabilidade.Coluna(at, r * .8f, cor);
            EfeitosDeHabilidade.Aura(transform, cor, true, r * .9f, 30);
        }
        void Update()
        {
            if (owner == null || Time.time > until) { Destroy(gameObject); return; }
            if (Time.time < next) return;
            next = Time.time + 1;
            foreach (var h in HabilidadesReais.Aliados(owner, 30))
                if ((h.transform.position - transform.position).sqrMagnitude <= radius * radius) h.Heal(Atributos.Cura(h, perSecond)); // written for the old 200 of life
        }
    }

    // A patch of ground that does something to whoever is inside, every "tick" seconds (Jardim Vivo, Pira, Cratera,
    // Furacão: enemies; Árvore da Vida: allies).
    public sealed class ZonaDeHabilidade : MonoBehaviour
    {
        HeroCombat owner; float radius, until, tick, next; bool inimigos; System.Action<Health> fazer;
        // When set, the patch moves with this (the Redemoinho near turns with the hero).
        public Transform seguir;
        public static ZonaDeHabilidade Criar(HeroCombat c, Vector3 at, float r, float seconds, float everySeconds, Color cor, bool contraInimigos, System.Action<Health> acao)
        {
            var z = new GameObject("Zona").AddComponent<ZonaDeHabilidade>();
            z.owner = c; z.radius = r; z.until = Time.time + seconds; z.tick = everySeconds; z.inimigos = contraInimigos; z.fazer = acao;
            z.transform.position = at;
            EfeitosDeHabilidade.Aura(z.transform, cor, true, r * .9f, 30);
            return z;
        }
        void Update()
        {
            if (owner == null || Time.time > until) { Destroy(gameObject); return; }
            if (seguir != null) transform.position = seguir.position;
            if (Time.time < next) return;
            next = Time.time + tick;
            var lista = inimigos ? HabilidadesReais.Perto(owner, transform.position, radius) : HabilidadesReais.Aliados(owner, 40);
            foreach (var h in lista)
            {
                if (h == null || !h.IsAlive) continue;
                var d = h.transform.position - transform.position; d.y = 0;
                if (d.sqrMagnitude <= radius * radius) fazer(h);
            }
        }
    }

    // Corrente near: a chain of light between the hero and the enemy; the enemy can't go farther than 5 m.
    public sealed class CorrenteViva : MonoBehaviour
    {
        public static readonly HashSet<Health> Elos = new HashSet<Health>();
        // 11/12/2026 (multiplayer): told to the network so the other players see the chain (MundoCompartilhado).
        public static event System.Action<HeroCombat, Health, float, Color> Prendeu;
        HeroCombat owner; Health alvo; float until, nextShock; LineRenderer linha; bool quebrou;
        public static void Prender(HeroCombat c, Health target, float seconds, Color cor)
        {
            var go = new GameObject("Corrente"); var k = go.AddComponent<CorrenteViva>();
            k.owner = c; k.alvo = target; k.until = Time.time + seconds; k.nextShock = Time.time + 1;
            k.linha = go.AddComponent<LineRenderer>(); k.linha.sharedMaterial = EfeitosDeHabilidade.Brilho; k.linha.positionCount = 2;
            k.linha.widthMultiplier = .12f; k.linha.startColor = cor; k.linha.endColor = Color.Lerp(cor, Color.white, .5f);
            k.linha.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Elos.Add(target);
            EfeitosDeHabilidade.Explosao(target.transform.position + Vector3.up, .9f, cor, 20);
            Prendeu?.Invoke(c, target, seconds, cor);
        }
        public static void PuxaoFinal(HeroCombat c, Health target)
        {
            var to = c.transform.position + (target.transform.position - c.transform.position).normalized * 1.4f;
            target.Carry(to, .35f);
            target.Stun(1f);
            target.ApplyHit(HabilidadesReais.AtaqueExtra(c, "puxao"), Vector3.zero, c.Owner, c.StrikeScale);
            EfeitosDeHabilidade.Rastro(target.transform.position + Vector3.up, c.transform.position + Vector3.up, EfeitosDeHabilidade.Cor(Elemento.Raio));
        }
        void Update()
        {
            if (owner == null || alvo == null || !alvo.IsAlive || Time.time > until)
            {
                if (alvo != null) Elos.Remove(alvo);
                if (!quebrou && Talentos.Tem("corrente.g1") && owner != null && alvo != null && alvo.IsAlive) PuxaoFinal(owner, alvo);
                Destroy(gameObject); return;
            }
            Vector3 a = owner.transform.position, b = alvo.transform.position, d = b - a; d.y = 0;
            linha.SetPosition(0, a + Vector3.up * 1.1f); linha.SetPosition(1, b + Vector3.up * 1.1f);
            // A jump or dash that tears it (more than 7 m) breaks the chain, with a shock and a short stun: escaping costs.
            if (d.magnitude > 7f)
            {
                alvo.ApplyHit(HabilidadesReais.AtaqueExtra(owner, "choque"), Vector3.zero, owner.Owner, owner.StrikeScale);
                alvo.Stun(.5f);
                EfeitosDeHabilidade.Explosao(b + Vector3.up, 1, EfeitosDeHabilidade.Cor(Elemento.Raio), 25);
                until = 0; quebrou = true; return;
            }
            if (d.magnitude > 5f) alvo.Carry(a + d.normalized * 4.6f, .1f);
            if (Talentos.Tem("corrente.m2") && Time.time >= nextShock) { nextShock = Time.time + 1; alvo.ApplyHit(HabilidadesReais.AtaqueExtra(owner, "choque"), Vector3.zero, owner.Owner, owner.StrikeScale); }
        }
        void OnDestroy() { if (alvo != null) Elos.Remove(alvo); }
    }

    // Parede de Vento: a wall of wind that destroys the enemies' shots and pushes whoever tries to cross it.
    // Near: curved, in front of the hero, moving with him. Far: straight, where he aimed; allies crossing it get faster.
    // "Ciclone Preso": a ring around the hero.
    public sealed class ParedeDeVento : MonoBehaviour
    {
        HeroCombat owner; float largura, until, nextPush; bool segue, anel, corredor; Color cor;
        Vector3 normal;
        readonly List<Transform> pontos = new List<Transform>();
        readonly HashSet<Health> jaAcelerados = new HashSet<Health>();
        const float Raio = 3.5f, Espessura = .9f;
        public static void Criar(HeroCombat c, Vector3 at, Vector3 dir, float largura, float dura, bool segue, bool anel, bool corredor, Color cor)
        {
            var w = new GameObject("ParedeDeVento").AddComponent<ParedeDeVento>();
            w.owner = c; w.largura = largura; w.until = Time.time + dura; w.segue = segue; w.anel = anel; w.corredor = corredor && !anel; w.cor = cor;
            w.normal = dir; w.transform.position = at; w.transform.rotation = Quaternion.LookRotation(dir);
            int n = anel ? 12 : Mathf.Max(4, Mathf.RoundToInt(largura / 1.1f));
            for (int i = 0; i < n; i++)
            {
                var p = new GameObject("Vento").transform; p.SetParent(w.transform, false);
                if (anel) { float a = i * Mathf.PI * 2 / n; p.localPosition = new Vector3(Mathf.Sin(a) * Raio, 0, Mathf.Cos(a) * Raio); }
                else { float x = (i / (float)(n - 1) - .5f) * largura; p.localPosition = new Vector3(x, 0, segue ? 1.6f - x * x * .06f : 0); }
                EfeitosDeHabilidade.Aura(p, cor, true, .55f, 28);
                w.pontos.Add(p);
            }
            EfeitosDeHabilidade.Explosao(at + dir * (segue && !anel ? 1.6f : 0), anel ? Raio : largura * .5f, cor, 40);
        }
        void Update()
        {
            if (owner == null || Time.time > until) { Destroy(gameObject); return; }
            if (segue) { transform.position = owner.transform.position; if (!anel) transform.rotation = Quaternion.LookRotation(owner.Facing); }
            // Enemy shots that touch the wall are gone.
            foreach (var shot in FindObjectsByType<CombatProjectile>(FindObjectsSortMode.None))
            {
                var dono = shot.Dono;
                if (dono == null || dono.Faction == CombatFaction.Player || !Dentro(shot.transform.position)) continue;
                EfeitosDeHabilidade.Explosao(shot.transform.position, .6f, cor, 12);
                var de = shot.transform.position;
                shot.gameObject.SetActive(false);
                if (Talentos.Tem("parede.m3")) Devolver(de, dono);
            }
            if (Time.time < nextPush) return;
            nextPush = Time.time + .25f;
            // Enemies inside the wall are pushed out to the side they came from; allies crossing the corridor speed up.
            foreach (var h in HabilidadesReais.Perto(owner, transform.position, (anel ? Raio : largura * .5f) + 2))
            {
                if (!Dentro(h.transform.position)) continue;
                var x = HabilidadesReais.AtaqueExtra(owner, "vento"); x.knockback = 4;
                h.ApplyHit(x, Fora(h.transform.position), owner.Owner, owner.StrikeScale);
            }
            if (corredor || Talentos.Tem("parede.g2"))
                foreach (var ally in HabilidadesReais.Aliados(owner, 30))
                    if (Dentro(ally.transform.position) && jaAcelerados.Add(ally))
                    {
                        var e = EstadosDeCombate.Of(ally);
                        bool forte = Talentos.Tem("parede.g2");
                        e.Acelerar(forte ? 1.4f : 1.2f, forte ? 3 : 2);
                        if (forte) ally.Protect(.3f, 3);
                    }
        }
        bool Dentro(Vector3 p)
        {
            var local = transform.InverseTransformPoint(p); local.y = 0;
            if (anel) return Mathf.Abs(local.magnitude - Raio) < Espessura;
            float z = segue ? 1.6f - local.x * local.x * .06f : 0;
            return Mathf.Abs(local.x) <= largura * .5f && Mathf.Abs(local.z - z) < Espessura;
        }
        Vector3 Fora(Vector3 p)
        {
            var local = transform.InverseTransformPoint(p); local.y = 0;
            if (anel) return transform.TransformDirection(local.sqrMagnitude > .01f ? local.normalized : Vector3.forward);
            float z = segue ? 1.6f - local.x * local.x * .06f : 0;
            return transform.TransformDirection(local.z >= z ? Vector3.forward : Vector3.back);
        }
        // "Rajada de Volta": a destroyed shot comes back as a wind shot at the nearest enemy.
        void Devolver(Vector3 de, Health quemAtirou)
        {
            var alvo = quemAtirou != null && quemAtirou.IsAlive ? quemAtirou : null;
            var dir = alvo != null ? alvo.transform.position - de : -normal; dir.y = 0;
            if (dir.sqrMagnitude < .01f) return;
            owner.Pool.Shoot(de, dir.normalized, HabilidadesReais.AtaqueExtra(owner, "segundo"), owner.Owner, owner.TargetMask, owner.WallMask, owner.StrikeScale);
        }
    }
}
