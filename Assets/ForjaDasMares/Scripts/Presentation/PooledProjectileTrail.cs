using UnityEngine;
using UnityEngine.Rendering;
namespace ForjaDasMares
{
    // Bounded visual attached once to pooled shots and remote shot proxies.
    public sealed class PooledProjectileTrail : MonoBehaviour
    {
        TrailRenderer trail;
        public void Configure(Material material,Color color,float radius,bool restart=false,bool rose=false)
        {
            Configure(material, rose ? new Color(1f,.65f,.85f,.94f) : new Color(color.r,color.g,color.b,.7f), new Color(color.r,color.g,color.b,0),
                Mathf.Clamp(radius*1.9f,.035f,.28f), rose ? .43f : .20f, restart);
        }
        // Any streak: its colours at the shot and at the end, width at the shot and how long it lasts (seconds).
        public void Configure(Material material,Color start,Color end,float width,float time,bool restart)
        {
            if(trail==null)
            {
                trail=gameObject.AddComponent<TrailRenderer>();trail.sharedMaterial=material;
                trail.time=.20f;trail.minVertexDistance=.055f;trail.numCapVertices=3;
                trail.shadowCastingMode=ShadowCastingMode.Off;trail.receiveShadows=false;
                trail.autodestruct=false;
            }
            trail.time=time;
            trail.startWidth=width;trail.endWidth=0;
            trail.startColor=start;trail.endColor=end;
            trail.emitting=true;if(restart)trail.Clear();
        }
        public void Stop(){if(trail!=null){trail.emitting=false;trail.Clear();}}
        void OnEnable(){if(trail!=null)trail.Clear();}
        void OnDisable(){if(trail!=null){trail.emitting=false;trail.Clear();}}
    }
}
