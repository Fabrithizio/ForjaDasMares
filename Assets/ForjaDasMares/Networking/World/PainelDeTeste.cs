using UnityEngine;
using UnityEngine.InputSystem;

namespace ForjaDasMares.Networking
{
    // Test panel (decided with Fabricio, 28/11/2026): gives resources to try things quickly.
    // Opens with F1 on the PC, or the small "TESTE" button on the left edge (phone).
    // Exists only in the Editor and in test builds (Development Build): the final game does not have it.
    public sealed class PainelDeTeste : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar()
        {
            if (FindFirstObjectByType<PainelDeTeste>() != null) return;
            var go = new GameObject("PainelDeTeste");
            DontDestroyOnLoad(go);
            go.AddComponent<PainelDeTeste>();
        }

        bool aberto; Vector2 rolagem; string aviso = "";

        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) aberto = !aberto;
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

            GUILayout.BeginArea(new Rect(10, 70, 300, Mathf.Min(620, h - 90)), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("<b>PAINEL DE TESTE</b>  (F1)", new GUIStyle(GUI.skin.label) { richText = true });
            if (GUILayout.Button("X", GUILayout.Width(28))) aberto = false;
            GUILayout.EndHorizontal();
            if (service == null) { GUILayout.Label("Entre no jogo (mundo) primeiro."); GUILayout.EndArea(); return; }
            rolagem = GUILayout.BeginScrollView(rolagem);

            GUILayout.Label("Recursos");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1.000 ouro")) Fazer(service, service.GrantTestCoins(1000));
            if (GUILayout.Button("+10.000 ouro")) Fazer(service, service.GrantTestCoins(10000));
            GUILayout.EndHorizontal();
            if (GUILayout.Button("Subir 1 nível")) Fazer(service, service.GrantTestLevel());
            if (GUILayout.Button("Materiais da forja (pedras, amuletos, selos)")) Fazer(service, service.GrantTestForgeMaterials());
            if (GUILayout.Button("+10 de cada material e poção"))
            {
                foreach (var id in new[] { Recursos.ErvaLuz, Recursos.Couro, Recursos.Carne, Recursos.Chifre, Recursos.PocaoCura })
                    service.GanharRecurso(id, 10, "");
                aviso = "TESTE: +10 de erva, couro, carne, chifre e poção de cura.";
            }

            GUILayout.Space(6);
            GUILayout.Label("Itens");
            if (GUILayout.Button("Todas as armas")) { service.GrantTestAllEquipment(i => i.slot == EquipmentSlot.MainHand); aviso = service.Message; }
            if (GUILayout.Button("Roupas, escudos e acessórios")) { service.GrantTestAllEquipment(i => i.slot != EquipmentSlot.MainHand); aviso = service.Message; }
            if (GUILayout.Button("Esvaziar mochila (fica o equipado)")) Fazer(service, service.ClearTestBag());

            GUILayout.Space(6);
            GUILayout.Label("Herói");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Curar vida") && hero != null) { hero.Health.Heal(hero.Health.Maximum); aviso = "TESTE: vida cheia."; }
            if (GUILayout.Button("Encher Super") && hero != null) { hero.GetComponent<HeroCombat>()?.AddSuper(100); aviso = "TESTE: Super cheio."; }
            GUILayout.EndHorizontal();

            GUILayout.EndScrollView();
            if (!string.IsNullOrEmpty(aviso)) GUILayout.Label(aviso, new GUIStyle(GUI.skin.label) { wordWrap = true });
            GUILayout.EndArea();
        }

        void Fazer(ProfileService service, bool ok) => aviso = service.Message;
#endif
    }
}
