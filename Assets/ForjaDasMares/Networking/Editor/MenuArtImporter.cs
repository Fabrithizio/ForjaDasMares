using UnityEditor;
using UnityEngine;
namespace ForjaDasMares.Networking.Editor
{
    public sealed class MenuArtImporter : AssetPostprocessor
    {
        public override uint GetVersion()=>2; // re-imports the menu pictures with the alpha
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/ForjaDasMares/Resources/MenuArt/"))return;
            var importer=(TextureImporter)assetImporter;importer.textureType=TextureImporterType.Default;importer.sRGBTexture=true;importer.mipmapEnabled=false;importer.isReadable=false;importer.maxTextureSize=2048;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.CompressedHQ;// 08/12/2026: keep the alpha (the Raizheim logo has a transparent background; plain pictures have none anyway)
            importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=true;
        }
    }
}
