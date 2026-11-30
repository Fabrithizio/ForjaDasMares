using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace ForjaDasMares
{
    // The three graphics modes of the settings (ECONÔMICO / EQUILIBRADO / NÍTIDO), on the phone and on the PC.
    // Owns a runtime copy of the render pipeline, so the imported settings asset is never changed.
    // What each mode changes (29/11/2026): picture resolution, shadows (distance and quality), edge smoothing,
    // post effects (bloom, colour), how soon far models switch to their simple version (LOD), texture size,
    // how many small lights light a model at once, how far the camera draws, and the frame rate on the phone.
    public sealed class PresentationQuality : MonoBehaviour
    {
        public const string Preference="CampaignGraphics-v1";
        UniversalRenderPipelineAsset original,copy;Camera sceneCamera;bool mobile;float originalFar;
        // First time on a phone: ECONÔMICO (the lightest); on the PC: EQUILIBRADO.
        public static int Selected=>Mathf.Clamp(PlayerPrefs.GetInt(Preference,UnityEngine.Device.Application.isMobilePlatform?0:1),0,2);
        public static string ModeName(int index)=>index==0?"ECONÔMICO":index==1?"EQUILIBRADO":"NÍTIDO";
        bool lastFullscreen;
        public float RenderScale=>copy!=null?copy.renderScale:1;
        public void Configure(Camera camera)
        {
            if(camera!=null&&camera!=sceneCamera)originalFar=camera.farClipPlane; // the scene's own distance, before any mode
            sceneCamera=camera;mobile=UnityEngine.Device.Application.isMobilePlatform;
            if(copy==null){original=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;if(original!=null){copy=Instantiate(original);copy.name=original.name+" (runtime quality)";QualitySettings.renderPipeline=copy;}}
            lastFullscreen=Screen.fullScreen;
            Apply();
        }
        void Update()
        {
            if (mobile || lastFullscreen == Screen.fullScreen) return;
            lastFullscreen = Screen.fullScreen;
            Apply();
        }
        public void Cycle(){PlayerPrefs.SetInt(Preference,(Selected+1)%3);PlayerPrefs.Save();Apply();}

        // One entry per mode: 0 = ECONÔMICO, 1 = EQUILIBRADO, 2 = NÍTIDO.
        static readonly float[] PhoneScale={.7f,.85f,1f}, PcScale={.85f,1f,1f};
        static readonly float[] PhoneShadow={10,20,32}, PcShadow={24,40,60};
        static readonly int[] PhoneCascades={1,1,2}, PcCascades={1,2,4};
        static readonly int[] PhoneMsaa={1,2,4};
        static readonly float[] PhoneLod={.5f,.8f,1.2f}, PcLod={.7f,1f,1.5f};
        static readonly int[] PhoneTextures={1,0,0};   // 1 = half-size textures (a quarter of the memory)
        static readonly int[] PhoneLights={0,2,4}, PcLights={2,4,8};
        static readonly float[] PhoneFar={70,100,0};    // 0 = the scene's own distance
        static readonly int[] PhoneFps={30,30,60};

        public void Apply()
        {
            int m=Selected;
            if(mobile)Application.targetFrameRate=PhoneFps[m];
            QualitySettings.lodBias=mobile?PhoneLod[m]:PcLod[m];
            QualitySettings.globalTextureMipmapLimit=mobile?PhoneTextures[m]:0;
            if(copy!=null)
            {
                copy.shadowDistance=Mathf.Min(original.shadowDistance,mobile?PhoneShadow[m]:PcShadow[m]);
                copy.shadowCascadeCount=Mathf.Min(original.shadowCascadeCount,mobile?PhoneCascades[m]:PcCascades[m]);
                copy.maxAdditionalLightsCount=Mathf.Min(original.maxAdditionalLightsCount,mobile?PhoneLights[m]:PcLights[m]);
                copy.renderScale=mobile?PhoneScale[m]:(m==0&&!Screen.fullScreen?.8f:PcScale[m]);
                copy.msaaSampleCount=mobile?PhoneMsaa[m]:1;
                if(mobile)copy.supportsHDR=false;
            }
            if(sceneCamera==null)return;
            float far=mobile?PhoneFar[m]:0;
            if(originalFar>0)sceneCamera.farClipPlane=far>0?Mathf.Min(originalFar,far):originalFar;
            sceneCamera.allowMSAA=mobile;
            if (!mobile) sceneCamera.allowDynamicResolution=false;
            var data=sceneCamera.GetUniversalAdditionalCameraData();data.renderPostProcessing=m!=0;
            // PC uses Deferred: use SMAA, not an ignored MSAA checkbox. Mobile is Forward.
            data.antialiasing=mobile?AntialiasingMode.None:m==0?AntialiasingMode.FastApproximateAntialiasing:AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality=m==2||(!mobile&&Screen.fullScreen&&m>0)?AntialiasingQuality.High:AntialiasingQuality.Medium;
        }
        void OnDestroy()
        {
            if(copy!=null){if(QualitySettings.renderPipeline==copy)QualitySettings.renderPipeline=original;Destroy(copy);}
            QualitySettings.lodBias=1;QualitySettings.globalTextureMipmapLimit=0;
        }
    }
}
