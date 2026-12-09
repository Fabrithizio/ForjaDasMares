using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.Animations;
namespace ForjaDasMares
{
    // An isolated render layer previews only the visual; no second gameplay actor.
    public sealed class EquipmentPaperDoll : MonoBehaviour, IDragHandler
    {
        RawImage image;GameObject world,model;Camera preview;RenderTexture texture;string signature;bool portrait,studio;int dirty;static int sequence;float yaw=-12;PlayableGraph pose;Transform spin;bool medir,temPe;Vector3 pe;
        public void Configure(RawImage target,bool headOnly=false)
        {
            portrait=headOnly;image=target;if(SystemInfo.graphicsDeviceType==GraphicsDeviceType.Null)return;texture=new RenderTexture(portrait?192:384,portrait?192:512,16,RenderTextureFormat.ARGB32);texture.filterMode=FilterMode.Bilinear;texture.antiAliasing=portrait?1:4;texture.Create();image.texture=texture;
            world=new GameObject("EquipmentPreviewWorld");world.transform.position=new Vector3(-20000+(++sequence)*20,-20000,-20000);
            var cameraObject=new GameObject("PreviewCamera");cameraObject.transform.SetParent(world.transform,false);preview=cameraObject.AddComponent<Camera>();
            preview.targetTexture=texture;preview.cullingMask=1<<31;preview.clearFlags=CameraClearFlags.SolidColor;preview.backgroundColor=new Color(.07f,.09f,.075f,1);preview.orthographic=true;preview.orthographicSize=portrait ? .45f : 1.15f;preview.nearClipPlane=.1f;preview.farClipPlane=10;preview.allowHDR=false;preview.allowMSAA=true;
            var aa=preview.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();aa.renderPostProcessing=true;aa.antialiasing=UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            cameraObject.transform.localPosition=new Vector3(0,portrait?1.65f:1.15f,4);cameraObject.transform.rotation=Quaternion.LookRotation(world.transform.position+Vector3.up*(portrait?1.65f:1)-cameraObject.transform.position);
            var lamp=new GameObject("PreviewLight");lamp.transform.SetParent(world.transform,false);lamp.transform.localPosition=new Vector3(-1,2,3);var light=lamp.AddComponent<Light>();light.type=LightType.Point;light.range=8;light.intensity=12;light.cullingMask=1<<31;light.shadows=LightShadows.None;
            if(Camera.main!=null)Camera.main.cullingMask&=~(1<<31);
        }
        // The backpack studio (Fabricio, 30/11/2026): the hero standing on a round stone stage with a gold rim, a dark
        // backdrop with a soft light behind him, a warm key light, a cool rim light, and the Forge glow (AuraDaForja).
        // It is a live copy: skin, weapon and clothes change at once. Drag on it to turn the hero.
        public void Studio(int width,int height)
        {
            if(preview==null||portrait)return;studio=true;
            texture.Release();Destroy(texture);texture=new RenderTexture(width,height,16,RenderTextureFormat.ARGB32);texture.filterMode=FilterMode.Bilinear;texture.antiAliasing=4;texture.Create();image.texture=texture;preview.targetTexture=texture;
            image.raycastTarget=true;
            // The painted hall (Resources/Estudio/Fundo_Estudio) goes behind, as a picture: the camera then draws only the
            // hero and his wings over it, standing on the painted stage. Without the picture, a stage made here.
            var art=Resources.Load<Texture2D>("Estudio/Fundo_Estudio");
            preview.backgroundColor=new Color(.015f,.03f,.035f,1);
            // The painting is drawn by the studio camera itself, on a plane that fills its view (so the wings, embers and
            // shadow, which are light added on top, show over it; on a see-through picture they would vanish).
            if(art!=null)
            {
                var plane=GameObject.CreatePrimitive(PrimitiveType.Quad);Destroy(plane.GetComponent<Collider>());plane.name="FundoEstudio";plane.layer=31;
                plane.transform.SetParent(preview.transform,false);plane.transform.localPosition=new Vector3(0,0,9);
                float view=2.4f,aspect=(float)width/height,artAspect=(float)art.width/art.height,w=Mathf.Min(1,aspect/artAspect);
                plane.transform.localScale=new Vector3(view*aspect,view,1);
                var pm=new Material(Shader.Find("Universal Render Pipeline/Unlit"));pm.SetTexture("_BaseMap",art);pm.SetColor("_BaseColor",Color.white);pm.SetTextureScale("_BaseMap",new Vector2(w,1));pm.SetTextureOffset("_BaseMap",new Vector2((1-w)*.5f,0));
                var pr=plane.GetComponent<Renderer>();pr.sharedMaterial=pm;pr.shadowCastingMode=ShadowCastingMode.Off;pr.receiveShadows=false;
                preview.farClipPlane=Mathf.Max(preview.farClipPlane,20);
            }
            var data=preview.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();data.renderPostProcessing=false;
            // Camera a little above, looking down at the stage, so its top reads as a floor.
            // With the painting the feet stand where its stage is (about a quarter up from the bottom).
            float look=art!=null?.68f:.95f;
            preview.orthographicSize=1.2f;preview.transform.localPosition=new Vector3(0,look+.6f,4.2f);preview.transform.rotation=Quaternion.LookRotation(world.transform.position+Vector3.up*look-preview.transform.position);
            if(art!=null){PaintedHall();return;}
            Lamp(new Vector3(-1.6f,2.4f,2.6f),new Color(1f,.9f,.78f),10,7);Lamp(new Vector3(1.4f,2.2f,-1.6f),new Color(.45f,.7f,1f),9,5);Lamp(new Vector3(0,.2f,1.4f),new Color(1f,.7f,.4f),3,2.5f);
            var stone=Lit(new Color(.16f,.15f,.14f),0);var gold=Lit(new Color(.85f,.62f,.25f),.6f);
            Piece(PrimitiveType.Cylinder,new Vector3(0,-.07f,0),new Vector3(1.7f,.07f,1.7f),stone);
            Piece(PrimitiveType.Cylinder,new Vector3(0,-.16f,0),new Vector3(1.86f,.04f,1.86f),gold);
            Piece(PrimitiveType.Cylinder,new Vector3(0,-.3f,0),new Vector3(2.02f,.1f,2.02f),stone);
            // Backdrop: a big quad with a soft glow in the middle, fading to black at the edges.
            var back=GameObject.CreatePrimitive(PrimitiveType.Quad);Destroy(back.GetComponent<Collider>());back.name="Fundo";back.layer=31;back.transform.SetParent(world.transform,false);back.transform.localPosition=new Vector3(0,1.2f,-2.5f);back.transform.localScale=new Vector3(9,7,1);
            var backMat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));backMat.SetTexture("_BaseMap",Halo());backMat.SetColor("_BaseColor",Color.white);back.GetComponent<Renderer>().sharedMaterial=backMat;
        }
        // Over the painted hall the hero must look like he stands IN it: the light falls from the opening above (warm,
        // strong on the head and shoulders), a cool teal rim from the hall's sides, a soft shadow under the feet, and
        // embers drifting slowly through the air in front.
        void PaintedHall()
        {
            Lamp(new Vector3(0,3.4f,.9f),new Color(1f,.86f,.62f),14,5.5f);
            Lamp(new Vector3(-1.8f,1.6f,-1.2f),new Color(.35f,.75f,.8f),6,4);Lamp(new Vector3(1.8f,1.6f,-1.2f),new Color(.35f,.75f,.8f),6,4);
            Lamp(new Vector3(0,.6f,2.2f),new Color(.9f,.6f,.35f),2.2f,3.5f);
            // Shadow: a dark soft disc on the floor (transparent, so it darkens the painting under the feet).
            var shadow=GameObject.CreatePrimitive(PrimitiveType.Quad);Destroy(shadow.GetComponent<Collider>());shadow.name="Sombra";shadow.layer=31;shadow.transform.SetParent(world.transform,false);
            shadow.transform.localPosition=new Vector3(0,.01f,0);shadow.transform.localRotation=Quaternion.Euler(90,0,0);shadow.transform.localScale=new Vector3(1.1f,.75f,1);
            // Sprites/Default blends by alpha on every platform (the URP Unlit switched to transparent from code stayed
            // opaque and drew a black bar under the feet).
            var mat=new Material(Shader.Find("Sprites/Default"));mat.mainTexture=SoftDisc();mat.color=new Color(0,0,0,.5f);
            var r=shadow.GetComponent<Renderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;
            // Embers.
            var go=new GameObject("Brasas");go.layer=31;go.transform.SetParent(world.transform,false);go.transform.localPosition=new Vector3(0,-.2f,.8f);
            var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var pr=go.GetComponent<ParticleSystemRenderer>();pr.sharedMaterial=EfeitosDeHabilidade.Brilho;pr.shadowCastingMode=ShadowCastingMode.Off;
            var main=ps.main;main.loop=true;main.useUnscaledTime=true;main.simulationSpace=ParticleSystemSimulationSpace.Local;main.startLifetime=new ParticleSystem.MinMaxCurve(4,7);main.startSpeed=.02f;
            main.startSize=new ParticleSystem.MinMaxCurve(.012f,.03f);main.startColor=new ParticleSystem.MinMaxGradient(new Color(1f,.55f,.2f),new Color(1f,.82f,.45f));main.maxParticles=60;main.prewarm=true;
            var em=ps.emission;em.rateOverTime=9;
            var sh=ps.shape;sh.shapeType=ParticleSystemShapeType.Box;sh.scale=new Vector3(2.8f,.1f,1.2f);
            var v=ps.velocityOverLifetime;v.enabled=true;v.space=ParticleSystemSimulationSpace.Local;v.x=new ParticleSystem.MinMaxCurve(-.08f,.08f);v.y=new ParticleSystem.MinMaxCurve(.12f,.3f);v.z=new ParticleSystem.MinMaxCurve(0,0);
            var c=ps.colorOverLifetime;c.enabled=true;var g=new Gradient();g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.9f,.2f),new GradientAlphaKey(.7f,.7f),new GradientAlphaKey(0,1)});c.color=g;
            ps.Play();
        }
        static Texture2D SoftDisc()
        {
            const int n=64;var t=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){float dx=(x-n*.5f)/(n*.5f),dy=(y-n*.5f)/(n*.5f);float d=Mathf.Clamp01(Mathf.Sqrt(dx*dx+dy*dy));float a=Mathf.Pow(1-d,1.6f);t.SetPixel(x,y,new Color(1,1,1,a));}
            t.Apply();return t;
        }
        Material Lit(Color c,float glow){var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",.35f);if(glow>0){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",c*glow);}return m;}
        void Piece(PrimitiveType type,Vector3 at,Vector3 scale,Material m){var go=GameObject.CreatePrimitive(type);Destroy(go.GetComponent<Collider>());go.layer=31;go.transform.SetParent(world.transform,false);go.transform.localPosition=at;go.transform.localScale=scale;var r=go.GetComponent<Renderer>();r.sharedMaterial=m;r.shadowCastingMode=ShadowCastingMode.Off;}
        void Lamp(Vector3 at,Color c,float intensity,float range){var go=new GameObject("Luz");go.transform.SetParent(world.transform,false);go.transform.localPosition=at;var l=go.AddComponent<Light>();l.type=LightType.Point;l.color=c;l.intensity=intensity;l.range=range;l.cullingMask=1<<31;l.shadows=LightShadows.None;}
        static Texture2D Halo()
        {
            const int n=128;var t=new Texture2D(n,n,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var top=new Color(.05f,.11f,.13f);var mid=new Color(.16f,.24f,.25f);var edge=new Color(.01f,.015f,.02f);
            for(int y=0;y<n;y++)for(int x=0;x<n;x++){float dx=(x-n*.5f)/(n*.5f),dy=(y-n*.55f)/(n*.5f);float d=Mathf.Clamp01(Mathf.Sqrt(dx*dx*1.4f+dy*dy));var c=Color.Lerp(Color.Lerp(mid,top,y/(float)n),edge,d*d);t.SetPixel(x,y,c);}
            t.Apply();return t;
        }
        public void OnDrag(PointerEventData e){if(!studio||spin==null)return;yaw-=e.delta.x*.45f;spin.localRotation=Quaternion.Euler(0,yaw,0);}

        public void SetBackdrop(Color color)
        {
            if(preview==null)return;preview.backgroundColor=color;
            if(color.a<1){var data=preview.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();data.renderPostProcessing=false;data.antialiasing=UnityEngine.Rendering.Universal.AntialiasingMode.None;
                }
        }
        public void SetVisible(bool visible){if(image!=null)image.gameObject.SetActive(visible);if(world!=null)world.SetActive(visible&&(!portrait||dirty>0));if(preview!=null)preview.enabled=visible&&(!portrait||dirty>0);}
        public void Refresh(HeroPresentation actor,PlayerProfile profile,string hero)
        {
            if(preview==null||actor==null||actor.Visible==null||!image.gameObject.activeInHierarchy)return;
            string next=hero+"#"+ExpedicionarioCorpo.Version;var set=profile.Loadout(hero);if(set!=null&&!portrait)foreach(string item in set.items){var owned=profile.Item(item);next+=":"+item+(owned!=null?"+"+owned.forgeLevel:"");} // 08/12/2026: the HUD portrait only changes with the skin, not with every piece of gear
            if(next==signature&&model!=null)return;signature=next;dirty=2;world.SetActive(true);preview.enabled=true;
            if(model!=null){model.SetActive(false);Destroy(model);}model=Instantiate(actor.Visible.gameObject,world.transform);model.SetActive(true);model.transform.localPosition=Vector3.zero;model.transform.localRotation=studio?Quaternion.identity:Quaternion.Euler(0,yaw,0);
            foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
            foreach(var collider in model.GetComponentsInChildren<Collider>(true))collider.enabled=false;
            foreach(var behavior in model.GetComponentsInChildren<MonoBehaviour>(true))if(behavior!=null)behavior.enabled=false;
            foreach(var line in model.GetComponentsInChildren<LineRenderer>(true))line.enabled=false;
            foreach(var effect in model.GetComponentsInChildren<TrailRenderer>(true)){effect.emitting=false;effect.Clear();effect.enabled=false;}
            foreach(var renderer in model.GetComponentsInChildren<Renderer>(true)){renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;}
            // Show only the body and the weapons (no trails, auras or other effects that travel with the hero).
            var body=FindChild(model.transform,"Expedicionario");
            if(body!=null)foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))if(!renderer.transform.IsChildOf(body)&&renderer.GetComponentInParent<EquipmentMeshView>()==null)renderer.enabled=false;
            var animator=model.GetComponentInChildren<Animator>();
            if(body!=null){animator=body.GetComponentInChildren<Animator>(true);if(animator!=null)animator.enabled=true;}
            if(animator!=null){animator.Rebind();animator.Play("Base Layer.Idle");animator.Update(0);}
            // Copied while riding (or in the middle of a jump), the body is lifted: put its feet back on the floor of the preview.
            if(body!=null)body.localPosition=Vector3.zero;
            if(studio)foreach(var view in model.GetComponentsInChildren<EquipmentMeshView>(true))foreach(var r in view.GetComponentsInChildren<Renderer>(true))r.enabled=false; // no weapons in the studio pose
            var all=model.GetComponentsInChildren<Renderer>();Bounds bounds=new Bounds();bool first=true;
            foreach(var renderer in all){if(!renderer.enabled||renderer is ParticleSystemRenderer||renderer is LineRenderer||renderer is TrailRenderer)continue;if(first){bounds=renderer.bounds;first=false;}else bounds.Encapsulate(renderer.bounds);}
            if(!first&&!studio){var floor=world.transform.position;model.transform.position+=new Vector3(floor.x-bounds.center.x,floor.y-bounds.min.y,floor.z-bounds.center.z);bounds.center+=new Vector3(floor.x-bounds.center.x,floor.y-bounds.min.y,floor.z-bounds.center.z);}
            // Studio: the hero turns around the middle of his own body (a turning base under him), not around his origin.
            if(studio){if(spin==null){spin=new GameObject("Giro").transform;spin.SetParent(world.transform,false);}spin.localPosition=Vector3.zero;spin.localRotation=Quaternion.identity;model.transform.SetParent(spin,true);spin.localRotation=Quaternion.Euler(0,yaw,0);StudioPose(model,animator,profile,set);}
            // 08/12/2026: the portrait is framed on the head bone with a fixed size (before, on the whole body's bounds, which
            // change with the pose and the gear: the picture kept moving).
            if(portrait&&!first)
            {
                var head=animator!=null&&animator.isHuman?animator.GetBoneTransform(HumanBodyBones.Head):null;
                var focus=head!=null?head.position+Vector3.up*.06f:bounds.center+Vector3.up*bounds.size.y*.28f;
                preview.orthographicSize=head!=null?.3f:Mathf.Max(.12f,bounds.size.y*.25f);
                preview.transform.position=focus+Vector3.forward*4;preview.transform.rotation=Quaternion.LookRotation(focus-preview.transform.position);
            }
        }
        // The studio look (Fabricio, 30/11): a pose without weapons in hand (like DDTank), the breathing idle of the
        // studio (Resources/Estudio/Estudio_Parado) and the power seal behind, in the colour of the gear's Forge band.
        void StudioPose(GameObject copy,Animator animator,PlayerProfile profile,HeroLoadout set)
        {
            foreach(var view in copy.GetComponentsInChildren<EquipmentMeshView>(true))foreach(var r in view.GetComponentsInChildren<Renderer>(true))r.enabled=false;
            if(pose.IsValid())pose.Destroy();
            AnimationClip clip=null;foreach(var c in Resources.LoadAll<AnimationClip>("Estudio/Estudio_Parado"))if(!c.name.StartsWith("__preview__")){clip=c;break;}
            // Only the studio clip drives the copy: with the game's controller still on, the two poses fought every frame
            // and the hero shook.
            if(clip!=null&&animator!=null){animator.applyRootMotion=false;animator.runtimeAnimatorController=null;AnimationPlayableUtilities.PlayClip(animator,clip,out pose);pose.SetTimeUpdateMode(DirectorUpdateMode.UnscaledGameTime);pose.Evaluate(0);}
            // Feet on the floor and hips over the middle of the turning base, measured ONCE on the studio pose itself (a
            // frame after it starts, in LateUpdate) and then reused: the same clip always gives the same place, so changing
            // gear moves nothing. While measuring, the picture keeps the last frame.
            if(temPe)copy.transform.localPosition=pe;else{medir=true;preview.enabled=false;}
            // The power of the gear (AuraDaForja): the weapon gives the wings, the other pieces the mist at the feet.
            int Forja(EquipmentSlot s){int i=(int)s;var owned=set!=null&&i<set.items.Length?profile.Item(set.items[i]):null;return owned!=null?owned.forgeLevel:0;}
            AuraDaForja.Montar(copy.transform,world.transform,preview.transform,animator,Forja(EquipmentSlot.MainHand),Forja(EquipmentSlot.Head),Forja(EquipmentSlot.Armor),Forja(EquipmentSlot.Hands),Forja(EquipmentSlot.Feet),31);
        }
        void Medir()
        {
            medir=false;if(preview!=null)preview.enabled=true;
            var body=model!=null?FindChild(model.transform,"Expedicionario"):null;var animator=body!=null?body.GetComponentInChildren<Animator>(true):model!=null?model.GetComponentInChildren<Animator>():null;
            var hips=animator!=null&&animator.isHuman?animator.GetBoneTransform(HumanBodyBones.Hips):null;if(hips==null||spin==null)return;
            float low=float.MaxValue;foreach(var b in new[]{HumanBodyBones.LeftToes,HumanBodyBones.RightToes,HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot}){var t=animator.GetBoneTransform(b);if(t!=null)low=Mathf.Min(low,t.position.y);}
            var floor=world.transform.position;var delta=new Vector3(floor.x-hips.position.x,low<float.MaxValue?floor.y-(low-.02f):0,floor.z-hips.position.z);
            var copy=model.transform;pe=copy.localPosition+spin.InverseTransformVector(delta);temPe=true;copy.localPosition=pe;
        }
        static Transform FindChild(Transform root,string name){if(root.name==name)return root;foreach(Transform child in root){var found=FindChild(child,name);if(found!=null)return found;}return null;}
        void LateUpdate(){if(studio&&medir)Medir();if(portrait&&preview!=null&&preview.enabled&&--dirty<=0){preview.enabled=false;world.SetActive(false);}}
        // Back from another tab: hidden, the copy stopped (camera off, world asleep, its pose lost); the next Refresh builds
        // it again instead of leaving a frozen picture.
        void OnEnable(){signature=null;}
        void OnDisable(){if(preview!=null)preview.enabled=false;if(world!=null)world.SetActive(false);}
        void OnDestroy(){if(pose.IsValid())pose.Destroy();if(world!=null)Destroy(world);if(texture!=null){texture.Release();Destroy(texture);}}
    }
}
