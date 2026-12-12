using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ForjaDasMares.Networking
{
    // 11/12/2026 (Fabricio: "quando estou digitando, as teclas de atalho abrem outras coisas").
    // While any text field is being typed in (chat, Correio, Leilão, Social...), the keyboard is switched off for the game:
    // no hotkey (I, K, M, Esc, Q/W/E, space...) and no walking. The text field still gets the letters, because uGUI reads
    // typing from the window's own text events, not from the Input System. It comes back the moment the field is left.
    public sealed class GuardaDoTeclado : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() { var go = new GameObject("GuardaDoTeclado"); DontDestroyOnLoad(go); go.AddComponent<GuardaDoTeclado>(); }

        public static bool Digitando { get; private set; }
        Keyboard desligado;

        void Update()
        {
            var es = EventSystem.current;
            var sel = es != null ? es.currentSelectedGameObject : null;
            var campo = sel != null ? sel.GetComponent<InputField>() : null;
            bool agora = campo != null && campo.isFocused;
            if (agora == Digitando) return;
            Digitando = agora;
            if (agora)
            {
                var k = Keyboard.current;
                if (k != null && k.enabled) { InputSystem.DisableDevice(k); desligado = k; }
            }
            else Religar();
        }
        void Religar()
        {
            if (desligado != null && desligado.added && !desligado.enabled) InputSystem.EnableDevice(desligado);
            desligado = null;
        }
        void OnDisable() => Religar();
        void OnApplicationFocus(bool foco) { if (!foco && Digitando) { Digitando = false; Religar(); } }
    }
}
