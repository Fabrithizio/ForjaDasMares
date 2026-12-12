using Unity.Netcode;
using UnityEngine;

namespace ForjaDasMares.Networking
{
    // The city's training dummy, the same for the whole group (11/12/2026, Fabricio: the other player did not see the
    // Corrente pulling it). Whoever is hitting it "holds" it for 10 s after his last hit or pull and sends where it is,
    // how it is turned, what holds it and the damage it took (10 a second); the others' dummies follow that and show
    // the numbers. When two hit it at once, each keeps his own (both see their own numbers); it is only a dummy.
    public sealed class BonecoCompartilhado : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Iniciar() { var go = new GameObject("BonecoCompartilhado"); DontDestroyOnLoad(go); go.AddComponent<BonecoCompartilhado>(); }

        const byte TBoneco = 40;
        RedeDoJogo rede; BonecoDeTreino boneco; Health vida; float procurar, meuAte, proximo, remotoAte; int danoJuntado;
        Vector3 posRemota; Quaternion giroRemoto;

        void OnEnable() { Health.DamageTaken += Tomou; }
        void OnDisable() { Health.DamageTaken -= Tomou; if (rede != null) rede.MensagemDoMundo -= Chegou; }

        void Tomou(Health quem, int perdido, bool critico)
        {
            if (vida == null || quem != vida || perdido <= 0) return;
            meuAte = Time.unscaledTime + 10; danoJuntado += perdido;
        }

        void Update()
        {
            if (rede == null) { rede = RedeDoJogo.Atual; if (rede == null) return; rede.MensagemDoMundo += Chegou; }
            if (boneco == null)
            {
                vida = null;
                if (Time.unscaledTime < procurar) return;
                procurar = Time.unscaledTime + 1;
                boneco = FindFirstObjectByType<BonecoDeTreino>(); if (boneco == null) return;
                vida = boneco.GetComponent<Health>();
            }
            if (!rede.NaSala || vida == null) return;
            if (vida.Carried) meuAte = Time.unscaledTime + 10;   // your Corrente / pull on it
            if (Time.unscaledTime >= meuAte || Time.unscaledTime < proximo || !OutrosAqui()) return;
            proximo = Time.unscaledTime + .1f;
            string cena = boneco.gameObject.scene.name; var t = boneco.transform;
            Vector3 pos = t.position; Quaternion giro = t.rotation; float st = vida.StunRemaining, ct = vida.ControlRemaining; bool raiz = vida.IsRooted;
            int dano = danoJuntado; danoJuntado = 0;
            rede.EnviarMundo(TBoneco, RedeDoJogo.Todos, (ref FastBufferWriter w) =>
            {
                w.WriteValueSafe(cena); w.WriteValueSafe(pos); w.WriteValueSafe(giro); w.WriteValueSafe(st); w.WriteValueSafe(ct); w.WriteValueSafe(raiz); w.WriteValueSafe(dano);
            });
        }

        bool OutrosAqui()
        {
            string cena = boneco.gameObject.scene.name;
            foreach (var j in rede.Remotos) if (j != null && j.Recente && j.Ultimo.cena == cena) return true;
            return false;
        }

        // after the dummy's own movement: follow the one who is hitting it
        void LateUpdate()
        {
            if (boneco == null || Time.unscaledTime >= remotoAte || Time.unscaledTime < meuAte) return;
            var t = boneco.transform;
            if ((t.position - posRemota).sqrMagnitude > 25) t.position = posRemota;
            t.SetPositionAndRotation(Vector3.Lerp(t.position, posRemota, 1 - Mathf.Exp(-14 * Time.deltaTime)),
                                     Quaternion.Slerp(t.rotation, giroRemoto, 1 - Mathf.Exp(-12 * Time.deltaTime)));
        }

        void Chegou(ulong de, byte tipo, FastBufferReader r)
        {
            if (tipo != TBoneco) return;
            r.ReadValueSafe(out string cena); r.ReadValueSafe(out Vector3 pos); r.ReadValueSafe(out Quaternion giro);
            r.ReadValueSafe(out float st); r.ReadValueSafe(out float ct); r.ReadValueSafe(out bool raiz); r.ReadValueSafe(out int dano);
            if (boneco == null || vida == null || boneco.gameObject.scene.name != cena) return;
            if (dano > 0) TextoFlutuante.Mostrar(pos + Vector3.up * 2.2f, dano.ToString(), new Color(.65f, .85f, 1f));
            if (Time.unscaledTime < meuAte) return;   // you are hitting it too: yours wins on your phone
            // never far from where it lives (a wrong number cannot throw it across the city)
            if ((pos - boneco.transform.position).sqrMagnitude > 30 * 30) return;
            posRemota = pos; giroRemoto = giro; remotoAte = Time.unscaledTime + .6f;
            if (st > 0 && vida.StunRemaining < st) vida.Stun(Mathf.Min(st, 4));
            if (ct > 0 && vida.ControlRemaining < ct) vida.ApplyControl(raiz ? ControlEffect.Root : ControlEffect.Slow, Mathf.Min(ct, 6));
        }
    }
}
