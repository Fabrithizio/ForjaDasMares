using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace ForjaDasMares
{
    // The four graphics modes of the settings (MÍNIMO / ECONÔMICO / EQUILIBRADO / NÍTIDO), on the phone and on the PC.
    // MÍNIMO (02/12/2026) is for weak phones: no shadows, a quarter of the texture size, lower resolution, a shorter view
    // and lighter effects (the backpack studio drops its sparkles and swirl).
    // Owns a runtime copy of the render pipeline, so the imported settings asset is never changed.
    // What each mode changes (29/11/2026): picture resolution, shadows (distance and quality), edge smoothing,
    // post effects (bloom, colour), how soon far models switch to their simple version (LOD), texture size,
    // how many small lights light a model at once, how far the camera draws, and the frame rate on the phone.
    public sealed class PresentationQuality : MonoBehaviour
    {
        public const string Preference="CampaignGraphics-v2", OldPreference="CampaignGraphics-v1";
        UniversalRenderPipelineAsset original,copy;Camera sceneCamera;bool mobile;float originalFar;
        public const int Modes=4;
        // First time on a phone: ECONÔMICO; on the PC: EQUILIBRADO. A choice saved with the old 3 modes moves one up.
        public static int Selected=>Mathf.Clamp(PlayerPrefs.GetInt(Preference,PlayerPrefs.HasKey(OldPreference)?PlayerPrefs.GetInt(OldPreference)+1:UnityEngine.Device.Application.isMobilePlatform?1:2),0,Modes-1);
        public static bool Minimo=>Selected==0;
        public static string ModeName(int index)=>index==0?"MÍNIMO":index==1?"ECONÔMICO":index==2?"EQUILIBRADO":"NÍTIDO";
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
        public void Cycle(){PlayerPrefs.SetInt(Preference,(Selected+1)%Modes);PlayerPrefs.Save();Apply();}

        // One entry per mode: 0 = MÍNIMO, 1 = ECONÔMICO, 2 = EQUILIBRADO, 3 = NÍTIDO.
        static readonly float[] PhoneScale={.55f,.7f,.85f,1f}, PcScale={.7f,.85f,1f,1f};
        static readonly float[] PhoneShadow={0,10,20,32}, PcShadow={0,24,40,60};     // 0 = no shadows
        static readonly int[] PhoneCascades={1,1,1,2}, PcCascades={1,1,2,4};
        static readonly int[] PhoneMsaa={1,1,2,4};
        static readonly float[] PhoneLod={.35f,.5f,.8f,1.2f}, PcLod={.5f,.7f,1f,1.5f};
        static readonly int[] PhoneTextures={2,1,0,0};   // 1 = half-size textures (a quarter of the memory), 2 = a quarter
        static readonly int[] PhoneLights={0,0,2,4}, PcLights={0,2,4,8};
        static readonly float[] PhoneFar={55,70,100,0};    // 0 = the scene's own distance
        static readonly int[] PhoneFps={30,30,30,60};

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
                copy.renderScale=mobile?PhoneScale[m]:(m==1&&!Screen.fullScreen?.8f:PcScale[m]);
                copy.msaaSampleCount=mobile?PhoneMsaa[m]:1;
                if(mobile)copy.supportsHDR=false;
                // One draw-setup for many objects with the same shader (02/12/2026: it was off; the city has hundreds of draws).
                copy.useSRPBatcher=true;
            }
            if(sceneCamera==null)return;
            float far=mobile?PhoneFar[m]:0;
            if(originalFar>0)sceneCamera.farClipPlane=far>0?Mathf.Min(originalFar,far):originalFar;
            sceneCamera.allowMSAA=mobile;
            if (!mobile) sceneCamera.allowDynamicResolution=false;
            var data=sceneCamera.GetUniversalAdditionalCameraData();data.renderPostProcessing=true; // 08/12/2026: the place colour (AtmosferaDoLugar) in every mode; the glow only from EQUILIBRADO
            // PC uses Deferred: use SMAA, not an ignored MSAA checkbox. Mobile is Forward.
            data.antialiasing=mobile||m==0?AntialiasingMode.None:m==1?AntialiasingMode.FastApproximateAntialiasing:AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality=m==3||(!mobile&&Screen.fullScreen&&m>1)?AntialiasingQuality.High:AntialiasingQuality.Medium;
        }
        void OnDestroy()
        {
            if(copy!=null){if(QualitySettings.renderPipeline==copy)QualitySettings.renderPipeline=original;Destroy(copy);}
            QualitySettings.lodBias=1;QualitySettings.globalTextureMipmapLimit=0;
        }
    }
}
