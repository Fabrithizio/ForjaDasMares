using UnityEngine;
using UnityEngine.AI;

namespace ForjaDasMares.Networking
{
    // 09/12/2026 (Fabricio: "tem alguns lugares que parece que dá pra cair do mundo"): a safety net in every area.
    // It remembers the last spot where the hero stood on walkable ground (the navigation mesh). If the hero falls well
    // below it, or stays off any walkable ground for a while (squeezed through a gap, pushed by a blow), he is put back
    // there. Jumps and dashes that cross water are short, so they never trigger it.
    public sealed class RedeDeSeguranca : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar()
        {
            var go = new GameObject("RedeDeSeguranca"); go.hideFlags = HideFlags.HideInHierarchy; DontDestroyOnLoad(go);
            go.AddComponent<RedeDeSeguranca>();
        }

        const float Queda = 6f, ForaMaximo = 2.5f;
        RegionalWorld world; PlayerMotor motor;
        Vector3 seguro; bool temSeguro; float foraDesde = -1, proximo;

        void Update()
        {
            if (Time.unscaledTime < proximo) return;
            proximo = Time.unscaledTime + .25f;
            if (world == null) { world = FindFirstObjectByType<RegionalWorld>(); motor = null; temSeguro = false; if (world == null) return; }
            if (motor == null) { if (world.Hero == null) return; motor = world.Hero.GetComponent<PlayerMotor>(); if (motor == null) return; }
            var hero = world.Hero.Health; if (hero == null || !hero.IsAlive) { foraDesde = -1; return; }
            var p = motor.transform.position;
            bool noChao = NavMesh.SamplePosition(p, out var hit, 1.2f, NavMesh.AllAreas) && Mathf.Abs(hit.position.y - p.y) < 1.6f;
            if (noChao) { seguro = hit.position; temSeguro = true; foraDesde = -1; return; }
            if (!temSeguro) return;
            if (foraDesde < 0) foraDesde = Time.unscaledTime;
            bool caiu = p.y < seguro.y - Queda || p.y < -60;
            bool perdido = Time.unscaledTime - foraDesde > ForaMaximo && !NavMesh.SamplePosition(p, out _, 3f, NavMesh.AllAreas);
            if (!caiu && !perdido) return;
            motor.Teleport(seguro + Vector3.up * .15f, motor.transform.rotation);
            foraDesde = -1;
            AvisoNaTela.Mostrar("Você escorregou para fora do caminho e voltou para onde estava.", 2.5f);
            Debug.Log("REDE_DE_SEGURANCA voltou de " + p + " para " + seguro);
        }
    }
}
