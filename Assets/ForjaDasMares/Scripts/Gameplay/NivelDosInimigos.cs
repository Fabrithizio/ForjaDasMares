using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForjaDasMares
{
    // Level of the enemies (decided with Fabricio, 30/11/2026): every area of the world has its own band, higher the
    // further it is from the Refúgio. Each kind of enemy always has the same level in its area (the same on every
    // player's screen); minibosses are 1 above the band, bosses 2 above. Places outside the table (the Catacumbas)
    // follow the hero's level. Life and damage come from the level (Atributos.VidaDoInimigo / EscalaDoDanoDoInimigo).
    public static class NivelDosInimigos
    {
        static readonly (string cena, int de, int ate)[] Faixas =
        {
            ("RefugioUltimoSino", 1, 2),
            ("Area_Nascente", 1, 3),
            ("Area_Bosque", 2, 4),
            ("Area_Vale", 2, 4),
            ("Area_Trilhos", 5, 8),
            ("Area_Campos", 5, 8),
            ("Area_Gruta", 6, 9),
            ("Area_EstacaoAntiga", 8, 11),
            ("Area_Mina", 10, 13),
            ("Area_Foz", 10, 12),
            ("Area_Costa", 12, 15),
            ("Area_Cemiterio", 14, 17),
        };
        public const int Maximo = 32;

        public static bool Faixa(string cena, out int de, out int ate)
        {
            foreach (var f in Faixas) if (f.cena == cena) { de = f.de; ate = f.ate; return true; }
            de = ate = 0; return false;
        }

        // Middle of the area's band (animals taken by the Breu, the Breu that burns): the hero's level outside the table.
        public static int DaArea(int nivelDoHeroi)
        {
            int de, ate;
            return Faixa(SceneManager.GetActiveScene().name, out de, out ate) ? (de + ate) / 2 : Mathf.Max(1, nivelDoHeroi);
        }

        public static int Para(EnemyDefinition inimigo, int nivelDoHeroi)
        {
            if (inimigo == null) return 1;
            int de, ate;
            if (!Faixa(SceneManager.GetActiveScene().name, out de, out ate)) de = ate = Mathf.Max(1, nivelDoHeroi);
            int nivel;
            if (inimigo.kind == EnemyKind.Boss) nivel = ate + 2;
            else if (inimigo.miniboss) nivel = ate + 1;
            else nivel = de + Estavel(inimigo.enemyId) % (ate - de + 1);
            return Mathf.Clamp(nivel, 1, Maximo);
        }

        // The same number for the same name on every machine (string.GetHashCode changes between runs).
        static int Estavel(string texto)
        {
            unchecked
            {
                int h = 17;
                if (texto != null) foreach (char c in texto) h = h * 31 + c;
                return h & 0x7fffffff;
            }
        }
    }
}
