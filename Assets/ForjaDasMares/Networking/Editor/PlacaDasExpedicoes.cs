using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ForjaDasMares.Networking.Editor
{
    // One time (Fabricio, 02/12/2026): the "EXPEDIÇÕES" sign and its post in front of the purple cathedral leave the
    // Refúgio; the cathedral itself is now the clickable hall of the explorations. Runs when the scene is open and saved.
    [InitializeOnLoad]
    static class PlacaDasExpedicoes
    {
        const string Marca = "Forja.PlacaDasExpedicoes.v1";
        const string Cena = "Assets/ForjaDasMares/Scenes/RefugioUltimoSino.unity";
        static PlacaDasExpedicoes() { if (!EditorPrefs.GetBool(Marca, false)) EditorApplication.delayCall += Tirar; }

        static void Tirar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) { EditorApplication.delayCall += Tirar; return; }
            var cena = SceneManager.GetSceneByPath(Cena);
            bool abriAqui = false;
            if (!cena.IsValid() || !cena.isLoaded) { cena = EditorSceneManager.OpenScene(Cena, OpenSceneMode.Additive); abriAqui = true; }
            else if (cena.isDirty) { Debug.Log("PLACA: salve o Refúgio para eu tirar a placa EXPEDIÇÕES."); return; }
            int tirados = 0;
            foreach (var raiz in cena.GetRootGameObjects())
                foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                {
                    if (t == null) continue;
                    var p = t.position;
                    bool placa = t.name == "Placa EXPEDIÇÕES";
                    bool marco = t.name == "Marco" && Mathf.Abs(p.x - 4.5f) < .4f && Mathf.Abs(p.z - 18.6f) < .4f;
                    if (placa || marco) { Object.DestroyImmediate(t.gameObject); tirados++; }
                }
            if (tirados > 0) { EditorSceneManager.MarkSceneDirty(cena); EditorSceneManager.SaveScene(cena); }
            if (abriAqui) EditorSceneManager.CloseScene(cena, true);
            EditorPrefs.SetBool(Marca, true);
            Debug.Log("PLACA: " + tirados + " objeto(s) da placa EXPEDIÇÕES tirados do Refúgio.");
        }
    }
}
