using UnityEngine;

namespace ForjaDasMares
{
    // 09/12/2026 (Fabricio): there are no classes, so the weapon in hand decides the style, and each style has an
    // advantage of its own that the player feels at once (shown on the first choice and on the weapon sheet):
    //  · close combat (sword, axe, hammer, daggers…): "Pele Dura" — takes 15% less damage (it has to get hit to hit);
    //  · distance (staff, bow, grimoire…): "Passo Leve" — walks 10% faster (to keep the danger away).
    // Changing weapons changes the advantage at once.
    public static class JeitoDaArma
    {
        public const float PertoMenosDano = .15f, LongeMaisPasso = .10f;
        public const string PertoNome = "Pele Dura", PertoTexto = "Recebe 15% menos dano.";
        public const string LongeNome = "Passo Leve", LongeTexto = "Anda 10% mais rápido.";
        // Walking speed factor of this mover (only heroes; mounts keep their own speed).
        public static float Passo(PlayerMotor motor)
        {
            if (motor == null || motor.MountSpeed > 0) return 1f;
            var c = motor.GetComponent<HeroCombat>();
            return c != null && c.RangedWeapon ? 1f + LongeMaisPasso : 1f;
        }
    }
}
