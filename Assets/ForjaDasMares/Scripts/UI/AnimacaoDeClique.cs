using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ForjaDasMares
{
    // 09/12/2026 (Fabricio: "uma animação de clique nos ícones"): a button sinks a little when pressed and springs back
    // with a small bounce when released. Works on top of any size the HUD gave it (it remembers the size it had).
    public sealed class AnimacaoDeClique : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        Vector3 base_; bool temBase, apertado; Coroutine anim;
        Selectable alvo;
        void Awake() { alvo = GetComponent<Selectable>(); }
        public void OnPointerDown(PointerEventData e)
        {
            if (alvo != null && !alvo.IsInteractable()) return;
            if (!temBase || anim == null) { base_ = transform.localScale; temBase = true; }
            apertado = true; Animar(.9f, .07f, false);
        }
        public void OnPointerUp(PointerEventData e) { if (apertado) { apertado = false; Animar(1f, .22f, true); } }
        public void OnPointerExit(PointerEventData e) { if (apertado) { apertado = false; Animar(1f, .15f, false); } }
        void OnDisable() { if (temBase) transform.localScale = base_; anim = null; apertado = false; }
        void Animar(float para, float tempo, bool pulo)
        {
            if (!isActiveAndEnabled) return;
            if (anim != null) StopCoroutine(anim);
            anim = StartCoroutine(Ir(para, tempo, pulo));
        }
        IEnumerator Ir(float para, float tempo, bool pulo)
        {
            float de = transform.localScale.x / Mathf.Max(.0001f, base_.x);
            for (float t = 0; t < tempo; t += Time.unscaledDeltaTime)
            {
                float u = t / tempo, k = Mathf.Lerp(de, para, u);
                if (pulo) k += Mathf.Sin(u * Mathf.PI) * .08f; // a little overshoot on the way back
                transform.localScale = base_ * k; yield return null;
            }
            transform.localScale = base_ * para; anim = null;
        }
    }
}
