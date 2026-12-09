using UnityEngine;

namespace ForjaDasMares.Networking
{
    // Thoughts of the hero (04/12/2026, Fabricio: "como se estivesse escutando os pensamentos do personagem", like in
    // The Last of Us). A short line in italics at the top of the screen when the hero sees something that matters: a
    // clue, a strange place. Never an order, never the answer. Each one only once per character, and rare.
    // The clue ones are kept as "Rabiscos" in the journal (tab ACHADOS): the drawing, the place and the thought.
    public static class Pensamentos
    {
        static string Key(string id) => "ForjaPensou_" + Historia.Who + "_" + id;
        public static bool Teve(string id) => PlayerPrefs.GetInt(Key(id), 0) == 1;
        public static void Pensar(string id, string texto, float segundos = 5)
        {
            if (Teve(id)) return;
            PlayerPrefs.SetInt(Key(id), 1); PlayerPrefs.Save();
            AvisoNaTela.Mostrar(texto, segundos);
        }
        // Every thought id (to forget them when the story starts over).
        public static readonly string[] Todos = { "nas_sino", "nas_fenda", "nas_queda", "nas_poco", "nas_ilha", "nas_charco", "tri_sino", "tri_patio", "tri_ponte", "tri_torre", "tri_canion",
            "est_chegada", "est_torre", "est_mural", "est_sino", "est_arrasto", "est_canion", "est_locomotivas",
            "min_chegada", "min_galpao", "min_galeria", "min_fundo", "min_veio", "min_mirante",
            "foz_chegada", "foz_cais", "foz_farol", "foz_linha",
            "cos_chegada", "cos_barcos", "cos_ossos", "cos_sino", "cos_navio",
            "cem_chegada", "cem_cascos", "cem_caminho", "cem_ilha" };
        public static void Limpar() { foreach (var id in Todos) PlayerPrefs.DeleteKey(Key(id)); }
    }
}
