#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace ForjaDasMares.Networking.Editor
{
    // The studio's idle (Mixamo "Breathing Idle", 30/11/2026): imported as Humanoid and looping, so the backpack
    // studio can play it on the hero (EquipmentPaperDoll.StudioPose). Uncompressed, so it does not shake.
    [InitializeOnLoad]
    static class EstudioInstaller
    {
        const string Caminho = "Assets/ForjaDasMares/Resources/Estudio/Estudio_Parado.fbx";
        const string Marca = "estudio-v2";
        static EstudioInstaller() { EditorApplication.update += Tentar; }
        static void Tentar()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            EditorApplication.update -= Tentar;
            var importer = AssetImporter.GetAtPath(Caminho) as ModelImporter;
            if (importer == null || importer.userData == Marca) return;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            // No keyframe reduction: compressed, the Mixamo idle shook a little (Fabricio, 01/12: "tremendo, como se tivesse Parkinson").
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips) { clip.loopTime = true; clip.lockRootRotation = true; clip.lockRootHeightY = true; clip.lockRootPositionXZ = true; clip.keepOriginalOrientation = true; clip.keepOriginalPositionY = true; clip.keepOriginalPositionXZ = true; }
            importer.clipAnimations = clips;
            importer.userData = Marca;
            importer.SaveAndReimport();
            Debug.Log("ESTUDIO: animação de parado do estúdio importada (Humanoid, em loop).");
        }
    }
}
#endif
