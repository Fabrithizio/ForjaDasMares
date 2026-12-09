using UnityEditor;
using UnityEngine;
namespace ForjaDasMares.Networking.Editor
{
    // The painted HUD pieces (Resources/HUD/Madeira, 08/12/2026): smooth when small — mipmaps with a sharp filter,
    // trilinear, no lossy compression (the default compression made them look pixelated), alpha kept.
    public sealed class HudArteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/ForjaDasMares/Resources/HUD/Madeira/")) return;
            var i = (TextureImporter)assetImporter;
            i.textureType = TextureImporterType.Default; i.sRGBTexture = true; i.alphaSource = TextureImporterAlphaSource.FromInput; i.alphaIsTransparency = true;
            i.mipmapEnabled = true; i.mipmapFilter = TextureImporterMipFilter.KaiserFilter; i.isReadable = false;
            i.wrapMode = TextureWrapMode.Clamp; i.filterMode = FilterMode.Trilinear; i.anisoLevel = 1;
            i.maxTextureSize = 1024; i.textureCompression = TextureImporterCompression.Uncompressed; i.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
