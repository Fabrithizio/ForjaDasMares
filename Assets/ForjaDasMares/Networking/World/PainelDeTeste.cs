using UnityEngine;
using UnityEngine.InputSystem;

namespace ForjaDasMares.Networking
{
    // Test panel (decided with Fabricio, 28/11/2026): gives resources to try things quickly.
    // Opens with F1 on the PC, or the small "TESTE" button on the left edge (phone).
    // Exists only in the Editor and in test builds (Development Build): the final game does not have it.
    // 03/12/2026: everything straight to where we want it, no luck: the hero to any level, the items to any Forge and
    // rarity, perfect rolls and full refine, free talent points, and abilities without waiting or Fôlego.
    // 04/12/2026 (Fabricio: "remove as ajudas, deixa só no lugar de desenvolvedor"): every test help lives here now.
    // The forge "ganhar pedras" button, the free unique weapons at Téo's shop, the "revelar tudo" of the world map,
    // the forge roll numbers and the automatic FPS test were taken out of the game screens and moved into this panel.
    // The TESTE tab on the left edge stays (PC and phone): Fabricio uses it. F1 also opens the panel.
    public sealed class PainelDeTeste : MonoBehaviour
    {
        // Read by the Forge (outside the test builds it is always false).
        public static bool MostrarSorteio;
#if UNITY_EDITOR || DEVELOPMENT_BUILD || FORJA_TESTE
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (FindFirstObjectByType<PainelDeTeste>() != null) return;
            var go = new GameObject("PainelDeTeste");
            DontDestroyOnLoad(go);
            go.AddComponent<PainelDeTeste>();
        }

        bool aberto; Vector2 rolagem; string aviso = "";
        string nivelTexto = "10";
        int forja = 12, raridade = 4; bool soEquipados = true;
        // Abilities without waiting and Fôlego always full (to try combos on the dummy).
        static bool semEspera;
        static readonly string[] Raridades = { "Com", "Inc", "Rara", "Épi", "Lend" };

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) aberto = !aberto;
            if (semEspera)
            {
                var c = FindFirstObjectByType<HeroCombat>();
                if (c != null)
                {
                    for (int i = 0; i < 3; i++) { var a = c.RegionalSkill(i); if (a != null && c.EsperaDe(a) > 0) c.DefinirEspera(a, 0); }
                    EnergiaInterior.Of(c).Refill();
                }
            }
        }

        void OnGUI()
        {
            // On the phone everything is drawn about twice as big, so the buttons can be pressed with a finger.
            bool phone = UnityEngine.Device.Application.isMobilePlatform;
            float k = Mathf.Max(1, Screen.height / (phone ? 430f : 900f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
            float h = Screen.height / k;
            if (!aberto)
            {
                if (GUI.Button(new Rect(0, h * .45f, 64, 34), "TESTE")) aberto = true;
                return;
            }
            var inventory = FindFirstObjectByType<RegionalInventory>();
            var service = inventory != null ? inventory.Service : null;
            var hero = inventory != null && inventory.World != null ? inventory.World.Hero : null;
            var titulo = new GUIStyle(GUI.skin.label) { richText = true };

            GUILayout.BeginArea(new Rect(10, 70, 320, Mathf.Min(720, h - 90)), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("<b>PAINEL DE TESTE</b>  (F1)", titulo);
            if (GUILayout.Button("X", GUILayout.Width(28))) aberto = false;
            GUILayout.EndHorizontal();
            if (service == null || hero == null || hero.Current == null) { GUILayout.Label("Entre no jogo (mundo) primeiro."); GUILayout.EndArea(); return; }
            rolagem = GUILayout.BeginScrollView(rolagem);

            // ---- Hero ----
            int nivelAtual = ProgressionStats.Level(service.Profile.experience, inventory.Catalog.maximumLevel);
            GUILayout.Label("<b>Herói</b> · nível " + nivelAtual + " · " + HeroTalents.Available(service.Profile, hero.Current.heroId, inventory.Catalog) + " pontos de talento livres", titulo);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Ir para o nível", GUILayout.Width(92));
            nivelTexto = GUILayout.TextField(nivelTexto, 3, GUILayout.Width(40));
            if (GUILayout.Button("IR") && int.TryParse(nivelTexto, out int escolhido)) Fazer(service, service.TestNivel(escolhido));
            if (GUILayout.Button("Máx")) { nivelTexto = inventory.Catalog.maximumLevel.ToString(); Fazer(service, service.TestNivel(inventory.Catalog.maximumLevel)); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            foreach (int alvo in new[] { 1, 5, 10, 15, 20, 25, 30 })
                if (GUILayout.Button(alvo.ToString())) { nivelTexto = alvo.ToString(); Fazer(service, service.TestNivel(alvo)); }
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Curar vida")) { hero.Health.Heal(hero.Health.Maximum); aviso = "TESTE: vida cheia."; }
            if (GUILayout.Button("Encher Super")) { hero.GetComponent<HeroCombat>()?.AddSuper(100); aviso = "TESTE: Super cheio."; }
            GUILayout.EndHorizontal();

            // ---- Abilities and talents ----
            GUILayout.Space(6);
            GUILayout.Label("<b>Habilidades e talentos</b>", titulo);
            if (GUILayout.Button("Liberar todas as habilidades"))
            {
                int novas = 0;
                foreach (var hab in HabilidadesReais.Todas) if (!Habilidades.Aprendeu(hab.scriptId)) { Habilidades.Aprender(hab.scriptId); novas++; }
                aviso = novas > 0 ? "TESTE: " + novas + " habilidade(s) liberada(s). Monte as barras na mochila, aba Habilidades." : "TESTE: você já tem todas as habilidades.";
            }
            bool antes = semEspera;
            semEspera = GUILayout.Toggle(semEspera, " Sem espera e Fôlego infinito");
            if (antes != semEspera) aviso = semEspera ? "TESTE: habilidades sem espera e Fôlego sempre cheio." : "TESTE: espera e Fôlego normais.";
            if (GUILayout.Button("Devolver pontos de talento (de graça)")) Fazer(service, service.TestDevolverTalentos(hero.Current.heroId));

            // ---- Items ----
            GUILayout.Space(6);
            GUILayout.Label("<b>Itens</b>", titulo);
            soEquipados = GUILayout.Toggle(soEquipados, soEquipados ? " Só os equipados" : " A mochila toda");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Forja +" + forja, GUILayout.Width(70));
            forja = Mathf.RoundToInt(GUILayout.HorizontalSlider(forja, 0, ForgeRules.MaxLevel));
            GUILayout.EndHorizontal();
            raridade = GUILayout.Toolbar(raridade, Raridades);
            if (GUILayout.Button("Aplicar forja +" + forja))
                Fazer(service, service.TestAjustarItens(soEquipados, forja, -1, false, false, false));
            if (GUILayout.Button("Aplicar raridade " + Raridades[raridade] + " (atributos no máximo)"))
                Fazer(service, service.TestAjustarItens(soEquipados, -1, raridade, true, false, false));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Atributos PERFEITOS")) Fazer(service, service.TestAjustarItens(soEquipados, -1, -1, true, false, false));
            if (GUILayout.Button("Refino +10")) Fazer(service, service.TestAjustarItens(soEquipados, -1, -1, false, true, false));
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Nível dos itens = nível do herói")) Fazer(service, service.TestAjustarItens(soEquipados, -1, -1, false, false, true));
            if (GUILayout.Button("TUDO NO MÁXIMO (+12, Lendária, perfeito, refino +10)"))
                Fazer(service, service.TestAjustarItens(soEquipados, ForgeRules.MaxLevel, 4, true, true, true));
            if (GUILayout.Button("Todas as armas")) { service.GrantTestAllEquipment(i => i.slot == EquipmentSlot.MainHand); aviso = service.Message; }
            if (GUILayout.Button("Roupas, escudos e acessórios")) { service.GrantTestAllEquipment(i => i.slot != EquipmentSlot.MainHand); aviso = service.Message; }
            if (GUILayout.Button("Esvaziar mochila (fica o equipado)")) Fazer(service, service.ClearTestBag());

            // ---- Resources ----
            GUILayout.Space(6);
            GUILayout.Label("<b>Recursos</b>", titulo);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+10.000 ouro")) Fazer(service, service.GrantTestCoins(10000));
            if (GUILayout.Button("+1.000.000")) Fazer(service, service.GrantTestCoins(1000000));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+500 cristais")) Fazer(service, service.TestCristais(500));
            if (GUILayout.Button("+1.000 Âmbar (servidor)")) AmbarDeTeste();
            if (GUILayout.Button("Pedras e selos")) Fazer(service, service.GrantTestForgeMaterials());
            GUILayout.EndHorizontal();
            if (GUILayout.Button("+10 de cada material e poção"))
            {
                foreach (var id in new[] { Recursos.ErvaLuz, Recursos.Couro, Recursos.Carne, Recursos.Chifre, Recursos.PocaoCura })
                    service.GanharRecurso(id, 10, "");
                aviso = "TESTE: +10 de erva, couro, carne, chifre e poção de cura.";
            }

            // ---- Developer: helps that used to be spread on the game screens ----
            GUILayout.Space(6);
            GUILayout.Label("<b>Desenvolvedor</b>", titulo);
            if (GUILayout.Button("Armas únicas (Coração e Netuno, lendárias)"))
            {
                int dadas = 0;
                foreach (var id in new[] { "coracao-v1", "netuno-v3" }) if (service.GrantTestEquipment(id, ItemRarity.Legendary)) dadas++;
                aviso = dadas > 0 ? "TESTE: " + dadas + " arma(s) única(s) na mochila." : service.Message;
            }
            bool mapa = GUILayout.Toggle(DescobertasDoMapa.RevelarTudo, " Mapa do mundo todo revelado");
            if (mapa != DescobertasDoMapa.RevelarTudo) { DescobertasDoMapa.RevelarTudo = mapa; aviso = mapa ? "TESTE: mapa revelado (abra o mapa de novo)." : "TESTE: mapa só com o que você descobriu."; }
            MostrarSorteio = GUILayout.Toggle(MostrarSorteio, " Mostrar o sorteio da Forja");
            if (MedidorDeDesempenho.Existe)
            {
                MedidorDeDesempenho.TesteAoEntrar = GUILayout.Toggle(MedidorDeDesempenho.TesteAoEntrar, " Teste de FPS ao entrar em área nova");
                if (GUILayout.Button("Testar FPS aqui agora (fique parado 1 min)")) { MedidorDeDesempenho.TestarAgora(); aviso = "TESTE: medindo. Fique parado por 1 minuto."; }
            }

            GUILayout.EndScrollView();
            if (!string.IsNullOrEmpty(aviso)) GUILayout.Label(aviso, new GUIStyle(GUI.skin.label) { wordWrap = true });
            GUILayout.EndArea();
        }

        void Fazer(ProfileService service, bool ok) => aviso = service.Message;
        // 10/12: Âmbar lives on the server; the script only gives test Âmbar while PERMITIR_AMBAR_DE_TESTE = true.
        async void AmbarDeTeste()
        {
            if (Mercado.Atual == null) return;
            aviso = "Pedindo Âmbar ao servidor...";
            var r = await Mercado.Atual.AmbarDeTeste(1000);
            aviso = r.ok ? "TESTE: +1.000 Âmbar (saldo " + r.ambar.ToString("N0") + ")." : "Âmbar: " + r.erro;
        }
#endif
    }
}
