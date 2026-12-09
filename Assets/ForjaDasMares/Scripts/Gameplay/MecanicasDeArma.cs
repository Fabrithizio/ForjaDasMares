using UnityEngine;

namespace ForjaDasMares
{
    // How a special weapon plays (decided with Fabricio, 26/11): every weapon has its family's combo; a special
    // weapon can also have its own passive and its own Super. There is no general rule: each one is written here,
    // one by one. A weapon without a mechanic plays its family's way.
    public abstract class MecanicaDeArma
    {
        public EquipmentDefinition Arma { get; private set; }
        protected MecanicaDeArma(EquipmentDefinition arma) { Arma = arma; }
        // After a basic blow landed (hits = enemies struck), with its place in the combo (0, 1, 2).
        public virtual void GolpeBasico(HeroCombat c, int acertos, int combo) { }
        // The Super at the moment it lands. True = this weapon resolved it (the plain one is skipped).
        public virtual bool Super(HeroCombat c, AttackDefinition golpe) => false;
        public virtual void Passo(HeroCombat c, float dt) { }
        public virtual void Zerar() { }
        // True for a weapon with its own passive (it replaces the legendary echo); the family Supers have none.
        public virtual bool TemPassiva => false;
        // True while the weapon's own effects are hitting (they do not fill the Super bar).
        public virtual bool SemCarga => false;
        // True for a weapon whose Super is written here (no Super asset needed: it starts from the basic blow).
        public virtual bool TemSuper => false;
        // How long the hero stays in the Super pose (seconds; 0 = the blow's own time).
        public virtual float SuperTempo => 0;
        // True while the weapon has left the hand because of the Super.
        public virtual bool ArmaFora => false;
        // Speed of the body's animation during the Super (1 = normal; below 1 = slow motion, only for this hero).
        public virtual float SuperRitmo => 1;
    }

    public static class MecanicasDeArma
    {
        public static MecanicaDeArma Criar(EquipmentDefinition arma)
        {
            if (arma == null || string.IsNullOrEmpty(arma.itemId)) return null;
            if (arma.itemId.StartsWith("netuno")) return new MareCrescente(arma);
            if (arma.itemId.StartsWith("coracao")) return new TempestadeDoCoracao(arma);
            // The family Supers of the common weapons (chosen by Fabricio, 29/11/2026).
            if (arma.category == WeaponCategory.Sword) return new CorteGiratorio(arma);
            if (arma.category == WeaponCategory.Staff) return new RaizesExplosivas(arma);
            if (arma.category == WeaponCategory.Bow) return new SaltoDasFlechas(arma);
            return null;
        }
        // Name of the weapon's Super for the item sheet (same rules as Criar; null = no Super of its own).
        public static string NomeDaSuper(EquipmentDefinition arma)
        {
            if (arma == null || string.IsNullOrEmpty(arma.itemId) || arma.slot != EquipmentSlot.MainHand) return null;
            if (arma.itemId.StartsWith("netuno")) return "Fúria do Touro Ancestral";
            if (arma.itemId.StartsWith("coracao")) return "Tempestade do Coração";
            if (arma.category == WeaponCategory.Sword) return "Corte Giratório";
            if (arma.category == WeaponCategory.Staff) return "Raízes do Galho";
            if (arma.category == WeaponCategory.Bow) return "Cambalhota das Flechas";
            return null;
        }
        // A copy of a blow with other numbers (made once per weapon, never saved).
        public static AttackDefinition Copia(AttackDefinition golpe, string nome, float dano, float empurrao, System.Action<AttackDefinition> mais = null)
        {
            var a = Object.Instantiate(golpe); a.name = golpe.name + "_" + nome;
            a.damage = Mathf.Max(1, Mathf.RoundToInt(golpe.damage * dano)); a.knockback = empurrao; a.maximumTargets = 0;
            mais?.Invoke(a);
            return a;
        }
        public static Vector3 Plano(Vector3 v) { v.y = 0; return v.sqrMagnitude > .0001f ? v.normalized : Vector3.forward; }

        // How far something running along the ground from `inicio` can go before a wall (0 walls = no check).
        public static float Alcance(Vector3 inicio, Vector3 direcao, float maximo, int paredes)
        {
            if (paredes == 0) return maximo;
            return Physics.SphereCast(inicio + Vector3.up * .9f, .4f, direcao, out var hit, maximo, paredes, QueryTriggerInteraction.Ignore) ? Mathf.Max(0, hit.distance - .2f) : maximo;
        }
    }

    // Perdição de Netuno.
    //   Passive "Maré Crescente": each blow that lands fills one drop on the blade (5 drops). With the five full,
    //   the next blow also releases a wave that runs 7.5 m forward along the ground.
    //   Super "Fúria do Touro Abissal": a bull of water charges 10 m forward; every enemy it hits is carried along in
    //   front of it. Where it stops, a whirlpool: the carried ones spin in it, lifted, taking damage (and it pulls in
    //   whoever is near); at the end it bursts — extra damage to everyone around — and they fall.
    // The look of all this is in PerdicaoDeNetuno (same numbers, read from here).
    public sealed class MareCrescente : MecanicaDeArma
    {
        public const int Max = 5;
        public const float OndaDistancia = 7.5f, OndaTempo = .62f, OndaRaio = 1.7f;
        public const float TouroDistancia = 10f, TouroTempo = .55f, TouroRaio = 2.2f;
        public const float RedemoinhoRaio = 5f, RedemoinhoTempo = 3f, RedemoinhoPulso = .4f;

        public int Gotas { get; private set; }
        public int Ondas { get; private set; } // counts the waves released (the look watches it)
        public Vector3 OndaInicio { get; private set; }
        public Vector3 OndaDirecao { get; private set; }
        public float OndaAlcance { get; private set; }

        readonly DamageResolver ondaAcertos = new DamageResolver(), touroAcertos = new DamageResolver(), redemoinhoAcertos = new DamageResolver();
        AttackDefinition redemoinho, explosao;
        // The enemies the bull took: their side offset while charging, then their angle in the whirlpool.
        readonly System.Collections.Generic.List<Health> presos = new System.Collections.Generic.List<Health>();
        readonly System.Collections.Generic.List<float> lado = new System.Collections.Generic.List<float>();
        float onda = -1, touro = -1, giro = -1, pulso, escala = 1, touroAlcance; bool critico;
        Vector3 touroInicio, touroDirecao, centro;

        public MareCrescente(EquipmentDefinition arma) : base(arma) { }
        public override bool TemPassiva => true;
        public override bool SemCarga => touro >= 0 || giro >= 0;
        public void Encher() => Gotas = Max; // Editor test

        public override void GolpeBasico(HeroCombat c, int acertos, int combo)
        {
            if (Gotas >= Max && Arma.passiveAttack != null)
            {
                Gotas = 0; escala = c.StrikeScale; critico = c.Critical;
                OndaDirecao = Plano(c.Facing); OndaInicio = c.transform.position + OndaDirecao * .6f;
                OndaAlcance = MecanicasDeArma.Alcance(OndaInicio, OndaDirecao, OndaDistancia, c.WallMask);
                onda = 0; ondaAcertos.Clear(); Ondas++;
            }
            else if (acertos > 0) Gotas = Mathf.Min(Max, Gotas + 1);
        }

        public override bool Super(HeroCombat c, AttackDefinition golpe)
        {
            if (golpe == null) return false;
            escala = c.StrikeScale; critico = c.Critical;
            touroDirecao = Plano(c.Facing); touroInicio = c.transform.position + touroDirecao;
            touroAlcance = MecanicasDeArma.Alcance(touroInicio, touroDirecao, TouroDistancia, c.WallMask);
            touro = 0; giro = -1; touroAcertos.Clear(); presos.Clear(); lado.Clear();
            if (redemoinho == null)
            {
                // The whirlpool's pulses: small hits that pull inward and slow.
                redemoinho = Object.Instantiate(golpe); redemoinho.name = golpe.name + "_Redemoinho";
                redemoinho.damage = Mathf.Max(1, Mathf.RoundToInt(golpe.damage * .12f)); redemoinho.knockback = 1.4f;
                redemoinho.control = ControlEffect.Slow; redemoinho.slowMultiplier = .45f; redemoinho.controlDuration = .6f;
                // The burst at the end, as they fall.
                explosao = Object.Instantiate(golpe); explosao.name = golpe.name + "_Explosao";
                explosao.damage = Mathf.Max(1, Mathf.RoundToInt(golpe.damage * .9f)); explosao.knockback = 5f; explosao.control = ControlEffect.None;
            }
            return true;
        }

        public override void Passo(HeroCombat c, float dt)
        {
            if (c.Owner == null || !c.Owner.IsAlive) { Zerar(); return; }
            if (onda >= 0)
            {
                onda += dt; float k = Mathf.Clamp01(onda / OndaTempo), d = OndaAlcance * (1 - (1 - k) * (1 - k));
                ondaAcertos.Area(OndaInicio + OndaDirecao * d + Vector3.up * .9f, OndaRaio, OndaDirecao, 360, Arma.passiveAttack, c.Owner, c.TargetMask, c.WallMask, false, escala, critico);
                if (k >= 1) onda = -1;
            }
            if (touro >= 0 && Arma.superAttack != null)
            {
                touro += dt; float k = Mathf.Clamp01(touro / TouroTempo), d = touroAlcance * (1 - (1 - k) * (1 - k));
                Vector3 p = touroInicio + touroDirecao * d, right = Vector3.Cross(Vector3.up, touroDirecao);
                touroAcertos.Area(p + Vector3.up * .9f, TouroRaio, touroDirecao, 360, Arma.superAttack, c.Owner, c.TargetMask, c.WallMask, false, escala, critico, 1);
                // Whoever the bull hit goes with it, held in front of its head, each keeping its side.
                for (int i = 0; i < touroAcertos.Struck; i++)
                {
                    var h = touroAcertos.StruckAt(i);
                    if (h == null || presos.Contains(h)) continue;
                    presos.Add(h); lado.Add(Mathf.Clamp(Vector3.Dot(h.transform.position - p, right), -1.4f, 1.4f));
                }
                for (int i = 0; i < presos.Count; i++)
                    if (presos[i] != null) presos[i].Carry(p + touroDirecao * 1.3f + right * lado[i] + Vector3.up * .3f, .25f);
                if (k >= 1)
                {
                    touro = -1; giro = 0; pulso = 0; centro = p;
                    for (int i = 0; i < presos.Count; i++)
                        if (presos[i] != null) { var off = presos[i].transform.position - centro; lado[i] = Mathf.Atan2(off.z, off.x); }
                }
            }
            if (giro >= 0)
            {
                giro += dt; pulso -= dt;
                if (pulso <= 0) { pulso = RedemoinhoPulso; redemoinhoAcertos.Area(centro + Vector3.up * .9f, RedemoinhoRaio, touroDirecao, 360, redemoinho, c.Owner, c.TargetMask, c.WallMask, true, escala, critico, -1); }
                // The carried ones spin in the whirlpool, closer and higher as it goes on.
                float k = Mathf.Clamp01(giro / RedemoinhoTempo), raio = Mathf.Lerp(2.6f, 1.5f, k), alto = Mathf.Lerp(.3f, 1.5f, Mathf.Clamp01(giro / .6f));
                for (int i = 0; i < presos.Count; i++)
                {
                    if (presos[i] == null || !presos[i].IsAlive) continue;
                    lado[i] += dt * Mathf.Lerp(4f, 9f, k);
                    presos[i].Carry(centro + new Vector3(Mathf.Cos(lado[i]), 0, Mathf.Sin(lado[i])) * raio + Vector3.up * alto, .25f);
                }
                if (giro >= RedemoinhoTempo)
                {
                    // The burst: extra damage to everyone around; the carried ones are let go and fall.
                    giro = -1; presos.Clear(); lado.Clear();
                    redemoinhoAcertos.Area(centro + Vector3.up * .9f, RedemoinhoRaio, touroDirecao, 360, explosao, c.Owner, c.TargetMask, c.WallMask, true, escala, critico);
                }
            }
        }

        public override void Zerar() { onda = touro = giro = -1; presos.Clear(); lado.Clear(); }
        static Vector3 Plano(Vector3 v) { v.y = 0; return v.sqrMagnitude > .0001f ? v.normalized : Vector3.forward; }
    }
    // Super damage (Fabricio, 29/11): a Super hits about four times as hard as a normal blow (+300%).
    static class Forca { public const float Super = 4f; }

    // SWORD family Super "Corte Giratório" (redone 29/11 from Fabricio's drawing): the hero does the pirouette of
    // the Super animation and, at the end of the turn, throws a giant crescent slash that flies forward across the
    // ground, cutting through every enemy in its way (each one once), with a trail of after-images behind it.
    public sealed class CorteGiratorio : MecanicaDeArma
    {
        // When the turn of the animation reaches the front (the clip is cut 0.75 s before its fastest moment).
        const float Giro = .75f, Velocidade = 20f, Distancia = 14f, Meia = 2.4f, Vida = Distancia / Velocidade;
        static readonly Color Aco = new Color(.75f, .92f, 1f), Nucleo = new Color(1f, 1f, 1f);
        static Mesh lua;
        readonly DamageResolver acertos = new DamageResolver();
        readonly GameObject[] corte = new GameObject[4]; // the slash and three after-images
        AttackDefinition golpeOnda; float t = -1, atraso, voo = -1, alcance, escala = 1; bool critico; Vector3 inicio, direcao;
        public CorteGiratorio(EquipmentDefinition arma) : base(arma) { }
        public override bool TemSuper => true;
        public override float SuperTempo => 1.1f;
        public override bool SemCarga => t >= 0 || voo >= 0;
        public override bool Super(HeroCombat c, AttackDefinition golpe)
        {
            if (golpe == null) return false;
            golpeOnda ??= MecanicasDeArma.Copia(golpe, "Corte", Forca.Super, 5f);
            Zerar();
            escala = c.StrikeScale; critico = c.Critical; atraso = Mathf.Max(0, Giro - golpe.windup); t = 0;
            return true;
        }
        public override void Passo(HeroCombat c, float dt)
        {
            if (c.Owner == null || !c.Owner.IsAlive) { Zerar(); return; }
            if (t >= 0)
            {
                t += dt;
                if (t < atraso) return;
                t = -1;
                direcao = MecanicasDeArma.Plano(c.Facing);
                inicio = c.transform.position + direcao * .8f;
                alcance = MecanicasDeArma.Alcance(inicio, direcao, Distancia, c.WallMask);
                acertos.Clear(); voo = 0;
                for (int i = 0; i < corte.Length; i++) corte[i] = Lua(i == 0 ? Nucleo : Aco);
                EfeitosDeHabilidade.Explosao(c.transform.position + Vector3.up * .8f, 1.6f, Aco, 20);
                EfeitosDeHabilidade.Tremer(.07f);
            }
            if (voo < 0) return;
            voo += dt;
            float andou = Mathf.Min(voo * Velocidade, alcance);
            Vector3 p = inicio + direcao * andou;
            acertos.Area(p + Vector3.up * .9f, Meia, direcao, 360, golpeOnda, c.Owner, c.TargetMask, c.WallMask, false, escala, critico);
            // Slightly tilted ("transversal"), growing a little as it flies, fading at the end.
            float fim = Mathf.Clamp01((andou - (alcance - 2f)) / 2f), tamanho = Mathf.Lerp(.85f, 1.25f, andou / Distancia);
            var giro = Quaternion.LookRotation(direcao) * Quaternion.Euler(0, 0, 18);
            for (int i = 0; i < corte.Length; i++)
            {
                if (corte[i] == null) continue;
                float atras = i * .9f;
                corte[i].transform.SetPositionAndRotation(inicio + direcao * Mathf.Max(0, andou - atras) + Vector3.up * 1f, giro);
                corte[i].transform.localScale = Vector3.one * tamanho * (1 - i * .08f);
                float alfa = (1 - fim) * (i == 0 ? 1f : .55f - i * .14f) * Mathf.Clamp01(andou / Mathf.Max(.01f, atras));
                Cor(corte[i], i == 0 ? Nucleo : Aco, alfa);
            }
            if (andou >= alcance && fim >= 1) Apagar();
        }
        void Apagar() { for (int i = 0; i < corte.Length; i++) { if (corte[i] != null) Object.Destroy(corte[i]); corte[i] = null; } voo = -1; }
        public override void Zerar() { t = -1; Apagar(); }

        static void Cor(GameObject go, Color c, float alfa)
        {
            var r = go.GetComponent<MeshRenderer>(); var props = new MaterialPropertyBlock();
            c.a = Mathf.Clamp01(alfa); props.SetColor("_BaseColor", c); props.SetColor("_Color", c); r.SetPropertyBlock(props);
        }
        static GameObject Lua(Color c)
        {
            var go = new GameObject("CorteGiratorio");
            go.AddComponent<MeshFilter>().sharedMesh = Crescente();
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = EfeitosDeHabilidade.Brilho;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            Cor(go, c, 0);
            return go;
        }
        // A flat crescent (moon shape) 150 degrees wide, its front edge at the origin, thick in the middle.
        static Mesh Crescente()
        {
            if (lua != null) return lua;
            const int n = 24; const float R = Meia, espessura = .75f;
            var v = new Vector3[(n + 1) * 2]; var uv = new Vector2[v.Length]; var tri = new int[n * 12];
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n, a = Mathf.Lerp(-75, 75, k) * Mathf.Deg2Rad, w = espessura * Mathf.Sin(k * Mathf.PI);
                v[i * 2] = new Vector3(Mathf.Sin(a) * R, 0, Mathf.Cos(a) * R - R);
                v[i * 2 + 1] = new Vector3(Mathf.Sin(a) * (R - w), 0, Mathf.Cos(a) * (R - w) - R);
                uv[i * 2] = new Vector2(k, 1); uv[i * 2 + 1] = new Vector2(k, 0);
            }
            for (int i = 0, j = 0; i < n; i++)
            {
                int a0 = i * 2, a1 = a0 + 1, b0 = a0 + 2, b1 = a0 + 3;
                tri[j++] = a0; tri[j++] = b0; tri[j++] = a1; tri[j++] = a1; tri[j++] = b0; tri[j++] = b1; // top
                tri[j++] = a0; tri[j++] = a1; tri[j++] = b0; tri[j++] = a1; tri[j++] = b1; tri[j++] = b0; // bottom
            }
            lua = new Mesh { name = "CorteGiratorio", vertices = v, uv = uv, triangles = tri };
            lua.RecalculateBounds(); lua.RecalculateNormals();
            return lua;
        }
    }

    // STAFF family Super "Raízes do Galho": roots burst out of the ground in a straight strip in front of the hero
    // (4.5 m wide, 10 m long; was 6, too wide), holding the enemies in place; along the strip they leave glowing
    // fruits that blow up one second later, like mines. 29/11: real roots (curved, made of the staff's own wood) and real fruits
    // (red, with a leaf and a pulsing glow), instead of only glows.
    public sealed class RaizesExplosivas : MecanicaDeArma
    {
        public const float Comprimento = 10f, Largura = 4.5f, Avanco = .6f, Pavio = 1f, Presas = 1.6f;
        const int Frutos = 6, PorFileira = 3;
        static readonly Color Seiva = new Color(.45f, 1f, .35f), Fruto = new Color(1f, .45f, .2f), Casca = new Color(.85f, .12f, .1f), Folha = new Color(.25f, .75f, .2f);
        static Mesh raiz;
        readonly DamageResolver raizes = new DamageResolver(), minas = new DamageResolver();
        readonly System.Collections.Generic.List<(Vector3 p, float quando, GameObject visual, GameObject brilho)> frutos = new System.Collections.Generic.List<(Vector3, float, GameObject, GameObject)>();
        readonly System.Collections.Generic.List<(GameObject go, float nasceu, float altura)> galhos = new System.Collections.Generic.List<(GameObject, float, float)>();
        AttackDefinition prende, explode; float t = -1, escala = 1, alcance; bool critico; int passos; Vector3 inicio, direcao;
        public RaizesExplosivas(EquipmentDefinition arma) : base(arma) { }
        public override bool SemCarga => t >= 0 || frutos.Count > 0;
        public override bool TemSuper => true;
        public override float SuperTempo => Avanco + .2f;
        public override bool Super(HeroCombat c, AttackDefinition golpe)
        {
            if (golpe == null) return false;
            prende ??= MecanicasDeArma.Copia(golpe, "Raizes", 1f, .5f, a => { a.control = ControlEffect.Root; a.controlDuration = Presas; });
            explode ??= MecanicasDeArma.Copia(golpe, "Fruto", Forca.Super, 3.5f, a => { a.control = ControlEffect.None; });
            Zerar();
            escala = c.StrikeScale; critico = c.Critical;
            direcao = MecanicasDeArma.Plano(c.Facing); inicio = c.transform.position + direcao * .8f;
            alcance = MecanicasDeArma.Alcance(inicio, direcao, Comprimento, c.WallMask);
            t = 0; passos = 0; raizes.Clear();
            return true;
        }
        public override void Passo(HeroCombat c, float dt)
        {
            if (c.Owner == null || !c.Owner.IsAlive) { Zerar(); return; }
            Vector3 lado = Vector3.Cross(Vector3.up, direcao);
            if (t >= 0)
            {
                t += dt;
                // The roots come out one row after another along the strip (each enemy is held once).
                int total = Mathf.Max(1, Mathf.CeilToInt(alcance / 2f));
                while (passos < total && t >= Avanco * passos / total)
                {
                    Vector3 p = inicio + direcao * (passos * 2f + 1f);
                    raizes.Area(p + Vector3.up * .9f, Largura * .5f, direcao, 360, prende, c.Owner, c.TargetMask, c.WallMask, false, escala, critico);
                    for (int i = 0; i < PorFileira; i++)
                    {
                        float side = Mathf.Lerp(-Largura * .42f, Largura * .42f, (i + Random.Range(.1f, .9f)) / PorFileira);
                        Vector3 onde = p + lado * side + direcao * Random.Range(-.6f, .6f);
                        galhos.Add((Galho(onde, Arma), Time.time, Random.Range(1.3f, 2.2f)));
                        EfeitosDeHabilidade.Explosao(onde + Vector3.up * .15f, .7f, new Color(.55f, .4f, .25f), 6);
                    }
                    EfeitosDeHabilidade.Coluna(p, Largura * .2f, Seiva);
                    passos++;
                }
                if (passos >= total)
                {
                    t = -1;
                    for (int i = 0; i < Frutos; i++)
                    {
                        float along = Random.Range(1f, alcance), side = Random.Range(-Largura * .4f, Largura * .4f);
                        Vector3 p = inicio + direcao * along + lado * side;
                        var (fruto, brilho) = Semente(p);
                        frutos.Add((p, Time.time + Pavio + i * .08f, fruto, brilho));
                    }
                }
            }
            // The roots: shoot up (a small overshoot), sway, and sink back when the hold ends.
            for (int i = galhos.Count - 1; i >= 0; i--)
            {
                var g = galhos[i];
                if (g.go == null) { galhos.RemoveAt(i); continue; }
                float idade = Time.time - g.nasceu, k;
                if (idade < .18f) k = Mathf.Lerp(0, 1.15f, idade / .18f);
                else if (idade < .3f) k = Mathf.Lerp(1.15f, 1f, (idade - .18f) / .12f);
                else if (idade < Presas) k = 1 + .03f * Mathf.Sin(idade * 9 + i);
                else k = 1 - Mathf.Clamp01((idade - Presas) / .35f);
                g.go.transform.localScale = new Vector3(Mathf.Max(.2f, k), Mathf.Max(.001f, k) * g.altura, Mathf.Max(.2f, k));
                if (idade >= Presas + .35f) { Object.Destroy(g.go); galhos.RemoveAt(i); }
            }
            for (int i = frutos.Count - 1; i >= 0; i--)
            {
                var f = frutos[i];
                float k = 1 - Mathf.Clamp01((f.quando - Time.time) / Pavio), pulso = 1 + .18f * Mathf.Sin(Time.time * Mathf.Lerp(8, 40, k));
                if (f.visual != null) f.visual.transform.localScale = Vector3.one * Mathf.Lerp(.15f, .5f, Mathf.Min(1, k * 3)) * pulso;
                if (f.brilho != null)
                {
                    f.brilho.transform.localScale = Vector3.one * Mathf.Lerp(.5f, 1.3f, k) * pulso;
                    var props = new MaterialPropertyBlock(); var cor = Fruto; cor.a = Mathf.Lerp(.3f, .9f, k); props.SetColor("_BaseColor", cor); props.SetColor("_Color", cor);
                    f.brilho.GetComponent<Renderer>().SetPropertyBlock(props);
                }
                if (Time.time < f.quando) continue;
                minas.Area(f.p + Vector3.up * .6f, 2f, direcao, 360, explode, c.Owner, c.TargetMask, c.WallMask, true, escala, critico);
                EfeitosDeHabilidade.Explosao(f.p + Vector3.up * .3f, 2f, Fruto, 40);
                EfeitosDeHabilidade.Explosao(f.p + Vector3.up * .5f, 1.2f, Casca, 16);
                EfeitosDeHabilidade.Tremer(.04f);
                if (f.visual != null) Object.Destroy(f.visual);
                if (f.brilho != null) Object.Destroy(f.brilho);
                frutos.RemoveAt(i);
            }
        }
        // A curved root coming out of the ground, made of the staff's own wood (its first material).
        static GameObject Galho(Vector3 p, EquipmentDefinition arma)
        {
            var go = new GameObject("Raiz");
            go.transform.SetPositionAndRotation(p, Quaternion.Euler(Random.Range(-18f, 18f), Random.Range(0f, 360f), Random.Range(-18f, 18f)));
            go.transform.localScale = new Vector3(.2f, .001f, .2f);
            go.AddComponent<MeshFilter>().sharedMesh = Raiz();
            var r = go.AddComponent<MeshRenderer>();
            var madeira = arma != null && arma.visualMaterials != null && arma.visualMaterials.Length > 0 ? arma.visualMaterials[0] : null;
            r.sharedMaterial = madeira != null ? madeira : EfeitosDeHabilidade.Brilho;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
        // One root: a tapering tube 1 m tall that bends to one side and ends in a point.
        static Mesh Raiz()
        {
            if (raiz != null) return raiz;
            const int aneis = 8, lados = 6;
            var v = new System.Collections.Generic.List<Vector3>(); var uv = new System.Collections.Generic.List<Vector2>(); var tri = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= aneis; i++)
            {
                float s = i / (float)aneis, raio = Mathf.Lerp(.15f, .012f, Mathf.Pow(s, .8f));
                Vector3 centro = new Vector3(.35f * s * s, s, .1f * Mathf.Sin(s * 3f));
                for (int j = 0; j <= lados; j++)
                {
                    float a = j / (float)lados * Mathf.PI * 2;
                    v.Add(centro + new Vector3(Mathf.Cos(a) * raio, 0, Mathf.Sin(a) * raio));
                    uv.Add(new Vector2(j / (float)lados, s));
                }
            }
            for (int i = 0; i < aneis; i++)
                for (int j = 0; j < lados; j++)
                {
                    int a = i * (lados + 1) + j, b = a + lados + 1;
                    tri.Add(a); tri.Add(b); tri.Add(a + 1); tri.Add(a + 1); tri.Add(b); tri.Add(b + 1);
                }
            raiz = new Mesh { name = "Raiz" };
            raiz.SetVertices(v); raiz.SetUVs(0, uv); raiz.SetTriangles(tri, 0);
            raiz.RecalculateNormals(); raiz.RecalculateBounds();
            return raiz;
        }
        // A red fruit with a leaf on top, sitting on the ground in a pulsing orange glow (it beats faster before it pops).
        static (GameObject fruto, GameObject brilho) Semente(Vector3 p)
        {
            var fruto = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(fruto.GetComponent<Collider>());
            fruto.name = "Fruto"; fruto.transform.position = p + Vector3.up * .3f; fruto.transform.localScale = Vector3.one * .15f;
            Pintar(fruto, Casca);
            var folha = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(folha.GetComponent<Collider>());
            folha.name = "Folha"; folha.transform.SetParent(fruto.transform, false);
            folha.transform.localPosition = new Vector3(.15f, .5f, 0); folha.transform.localRotation = Quaternion.Euler(0, 0, -35); folha.transform.localScale = new Vector3(.55f, .12f, .3f);
            Pintar(folha, Folha);
            var brilho = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(brilho.GetComponent<Collider>());
            brilho.name = "BrilhoDoFruto"; brilho.transform.position = p + Vector3.up * .3f; brilho.transform.localScale = Vector3.one * .5f;
            var r = brilho.GetComponent<Renderer>(); r.sharedMaterial = EfeitosDeHabilidade.Brilho; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return (fruto, brilho);
        }
        static void Pintar(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var props = new MaterialPropertyBlock(); props.SetColor("_BaseColor", c); props.SetColor("_Color", c); r.SetPropertyBlock(props);
        }
        public override void Zerar()
        {
            t = -1;
            foreach (var f in frutos) { if (f.visual != null) Object.Destroy(f.visual); if (f.brilho != null) Object.Destroy(f.brilho); }
            frutos.Clear();
            foreach (var g in galhos) if (g.go != null) Object.Destroy(g.go);
            galhos.Clear();
        }
    }

    // BOW family Super "Cambalhota das Flechas" (redone 29/11): the hero flips in the air in slow motion (the
    // animation plays slower) and at three moments of the flips shoots three very strong arrows, each volley from
    // a different place and angle.
    public sealed class SaltoDasFlechas : MecanicaDeArma
    {
        static readonly float[] Quando = { .45f, .95f, 1.45f };
        static readonly float[][] Angulos = { new[] { -16f, 0f, 16f }, new[] { -28f, -10f, 8f }, new[] { -8f, 10f, 28f } };
        static readonly float[] Lado = { 0f, -.6f, .6f }, Altura = { 1.5f, 1.9f, 1.4f };
        AttackDefinition flecha; float t = -1, escala = 1; bool critico; int rajadas; Vector3 direcao;
        public SaltoDasFlechas(EquipmentDefinition arma) : base(arma) { }
        public override bool SemCarga => t >= 0;
        public override bool TemSuper => true;
        public override float SuperTempo => 1.8f;
        public override float SuperRitmo => .6f;
        public override bool Super(HeroCombat c, AttackDefinition golpe)
        {
            if (golpe == null || c.Pool == null) return false;
            flecha ??= MecanicasDeArma.Copia(golpe, "Flecha", Forca.Super, 3f, a =>
            { a.shape = AttackShape.Projectile; a.projectileSpeed = Mathf.Max(golpe.projectileSpeed, 24); a.projectileRadius = .2f; a.range = 15; a.projectileCount = 1; a.splashRadius = 0; a.returningProjectile = false; a.heartFx = null; a.projectileVisual = null; });
            escala = c.StrikeScale; critico = c.Critical; direcao = MecanicasDeArma.Plano(c.Facing); t = 0; rajadas = 0;
            return true;
        }
        public override void Passo(HeroCombat c, float dt)
        {
            if (t < 0) return;
            if (c.Owner == null || !c.Owner.IsAlive) { Zerar(); return; }
            t += dt;
            Vector3 lado = Vector3.Cross(Vector3.up, direcao);
            while (rajadas < Quando.Length && t >= Quando[rajadas])
            {
                Vector3 from = c.transform.position + Vector3.up * Altura[rajadas] + lado * Lado[rajadas] + direcao * .4f;
                foreach (float angle in Angulos[rajadas])
                    c.Pool.Shoot(from, Quaternion.Euler(0, angle, 0) * direcao, flecha, c.Owner, c.TargetMask, c.WallMask, escala, critico, ProjectileLook.Arrow);
                EfeitosDeHabilidade.Explosao(from, .8f, new Color(.55f, 1f, .45f), 10);
                rajadas++;
            }
            if (rajadas >= Quando.Length) t = -1;
        }
        public override void Zerar() => t = -1;
    }

    // Bumerangue do Coração (legendary) — Super "Tempestade do Coração" (29/11/2026):
    //   1. The boomerang leaves the hand, rises and grows to giant size above the hero.
    //   2. For 3 s it circles the hero in a widening ring (1.5 m to 4.5 m), following them; every 0.25 s it strikes
    //      whoever it touches and pulls them in, scattering hearts.
    //   3. Then it leaps high and slams down on the nearest enemy (or 5 m ahead): a heart explosion of 4.5 m,
    //      heavy damage, everyone thrown back, a rune circle on the ground and the screen shakes.
    //   4. It flies back to the hand. The hero can move and fight the whole time.
    public sealed class TempestadeDoCoracao : MecanicaDeArma
    {
        const float Sobe = .35f, Gira = 3f, Salta = .6f, Volta = .5f, Pulso = .25f;
        const float RaioInicio = 1.5f, RaioFim = 4.5f, GiroGraus = 420f, ToqueRaio = 1.8f, QuedaRaio = 4.5f, Busca = 10f;
        static readonly Color Rosa = new Color(1f, .45f, .8f), Ouro = new Color(1f, .85f, .45f);
        readonly DamageResolver toques = new DamageResolver(), queda = new DamageResolver();
        readonly Collider[] perto = new Collider[24];
        AttackDefinition toque, impacto; HeartFxStyle estilo;
        GameObject arma; float t = -1, escala = 1, angulo, proximoPulso, rodar; bool critico, caiu, saltou;
        Vector3 posicao, saltoDe, alvo;
        public TempestadeDoCoracao(EquipmentDefinition arma) : base(arma) { }
        public override bool TemSuper => true;
        public override float SuperTempo => .5f;
        public override bool SemCarga => t >= 0;
        public override bool ArmaFora => t >= 0;
        public override bool Super(HeroCombat c, AttackDefinition golpe)
        {
            if (golpe == null || Arma.visualMesh == null) return false;
            toque ??= MecanicasDeArma.Copia(golpe, "Tempestade", .75f, 1.5f);
            impacto ??= MecanicasDeArma.Copia(golpe, "Queda", Forca.Super, 6f);
            estilo = golpe.heartFx;
            escala = c.StrikeScale; critico = c.Critical;
            Zerar();
            t = 0; angulo = Vector3.SignedAngle(Vector3.forward, MecanicasDeArma.Plano(c.Facing), Vector3.up); proximoPulso = Sobe; caiu = saltou = false;
            posicao = c.transform.position + Vector3.up * 1.3f;
            arma = Modelo(Arma, posicao);
            if (estilo != null) { arma.AddComponent<HeartFx>().Play(estilo); HeartFx.Rune(c.transform.position, estilo, 2.6f, true); }
            return true;
        }
        public override void Passo(HeroCombat c, float dt)
        {
            if (t < 0) return;
            if (c.Owner == null || !c.Owner.IsAlive || arma == null) { Zerar(); return; }
            t += dt; rodar += dt * 900f;
            Vector3 heroi = c.transform.position, mao = heroi + Vector3.up * 1.3f;
            float tamanho;
            if (t < Sobe)
            {
                // Rises above the hero, growing.
                float k = t / Sobe; tamanho = Mathf.Lerp(1f, 2.4f, k);
                posicao = Vector3.Lerp(mao, heroi + Vector3.up * 2.4f, k * (2 - k));
            }
            else if (t < Sobe + Gira)
            {
                // Circles the hero, the ring widening; strikes and pulls in what it touches.
                float k = (t - Sobe) / Gira; tamanho = 2.4f;
                angulo += GiroGraus * dt;
                float raio = Mathf.Lerp(RaioInicio, RaioFim, k);
                Vector3 alvoGiro = heroi + Quaternion.Euler(0, angulo, 0) * Vector3.forward * raio + Vector3.up * Mathf.Lerp(2.4f, 1.1f, Mathf.Clamp01(k * 4));
                posicao = Vector3.Lerp(posicao, alvoGiro, 1 - Mathf.Exp(-14 * dt));
                if (t >= proximoPulso)
                {
                    proximoPulso += Pulso;
                    int hits = toques.Area(posicao, ToqueRaio, c.Facing, 360, toque, c.Owner, c.TargetMask, c.WallMask, true, escala, critico, -1);
                    if (hits > 0 && estilo != null) HeartFx.Impact(posicao, estilo);
                }
            }
            else if (t < Sobe + Gira + Salta)
            {
                // Leaps high and slams down on the target.
                if (!saltou) { saltou = true; saltoDe = posicao; alvo = Alvo(c); }
                float k = (t - Sobe - Gira) / Salta; tamanho = Mathf.Lerp(2.4f, 3.2f, k);
                posicao = Vector3.Lerp(saltoDe, alvo + Vector3.up * .4f, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 4f;
            }
            else
            {
                if (!caiu)
                {
                    if (!saltou) { saltou = true; alvo = Alvo(c); }
                    caiu = true;
                    queda.Area(alvo + Vector3.up * .9f, QuedaRaio, c.Facing, 360, impacto, c.Owner, c.TargetMask, c.WallMask, true, escala, critico);
                    EfeitosDeHabilidade.Explosao(alvo + Vector3.up * .4f, QuedaRaio, Rosa, 80);
                    EfeitosDeHabilidade.Explosao(alvo + Vector3.up * .6f, QuedaRaio * .6f, Ouro, 40);
                    EfeitosDeHabilidade.Tremer(.13f);
                    if (estilo != null)
                    {
                        HeartFx.Rune(alvo, estilo, QuedaRaio, true);
                        HeartFx.Impact(alvo + Vector3.up * .5f, estilo);
                        for (int i = 0; i < 5; i++) HeartFx.Impact(alvo + Quaternion.Euler(0, i * 72, 0) * Vector3.forward * QuedaRaio * .6f + Vector3.up * .4f, estilo);
                    }
                    saltoDe = posicao;
                }
                // Flies back to the hand, shrinking.
                float k = Mathf.Clamp01((t - Sobe - Gira - Salta) / Volta); tamanho = Mathf.Lerp(3.2f, 1f, k);
                posicao = Vector3.Lerp(saltoDe, mao, k * k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.5f;
                if (k >= 1) { Zerar(); return; }
            }
            arma.transform.position = posicao;
            arma.transform.rotation = Quaternion.AngleAxis(rodar, Vector3.up) * Quaternion.Euler(90, 0, 0);
            arma.transform.localScale = Vector3.one * .84f * tamanho;
        }
        // The nearest enemy within reach; with none, a spot 5 m ahead (short of walls).
        Vector3 Alvo(HeroCombat c)
        {
            Vector3 heroi = c.transform.position, melhor = Vector3.zero; float dist = float.MaxValue;
            int n = Physics.OverlapSphereNonAlloc(heroi, Busca, perto, c.TargetMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = perto[i].GetComponentInParent<Health>();
                if (h == null || !h.IsAlive || !h.CanReceiveFrom(c.Owner)) continue;
                Vector3 p = h.transform.position; float d = (p - heroi).sqrMagnitude;
                if (d < dist && !Physics.Linecast(heroi + Vector3.up, p + Vector3.up, c.WallMask, QueryTriggerInteraction.Ignore)) { dist = d; melhor = p; }
            }
            System.Array.Clear(perto, 0, n);
            if (dist < float.MaxValue) return new Vector3(melhor.x, heroi.y, melhor.z);
            Vector3 frente = MecanicasDeArma.Plano(c.Facing);
            return heroi + frente * MecanicasDeArma.Alcance(heroi, frente, 5f, c.WallMask);
        }
        // The weapon's own model, flying on its own (no collider; destroyed when it is back in the hand).
        static GameObject Modelo(EquipmentDefinition item, Vector3 p)
        {
            var go = new GameObject("TempestadeDoCoracao");
            go.transform.position = p;
            go.AddComponent<MeshFilter>().sharedMesh = item.visualMesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = item.visualMaterials;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
        public override void Zerar()
        {
            t = -1;
            if (arma != null) Object.Destroy(arma);
            arma = null;
        }
    }
}
