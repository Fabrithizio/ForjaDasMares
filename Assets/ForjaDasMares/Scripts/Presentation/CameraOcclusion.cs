using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForjaDasMares
{
    // Local presentation only. Colliders, original materials and visibility flags stay unchanged.
    internal sealed class CameraOcclusion
    {
        sealed class Piece
        {
            public Renderer renderer;
            public Material[] original, translucent;
            public float lastSeen;
            public bool applied;
        }
        readonly List<Piece> pieces = new List<Piece>(32);
        readonly Dictionary<Renderer, Piece> lookup = new Dictionary<Renderer, Piece>();
        readonly Dictionary<Collider,Renderer[]> groups=new Dictionary<Collider,Renderer[]>();
        readonly Dictionary<Material, Material> materials = new Dictionary<Material, Material>();
        readonly RaycastHit[] hits = new RaycastHit[128];
        Material template;
        float opacity = -1f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        public void Update(Vector3 camera, Vector3 player, int mask, float radius, float delay, float now, float alpha)
        {
            alpha = Mathf.Clamp(alpha, .15f, .75f);
            if (!Mathf.Approximately(alpha, opacity))
            {
                opacity = alpha;
                foreach (var pair in materials) SetOpacity(pair.Key, pair.Value);
            }
            Trace(camera, player + Vector3.up * .45f, mask, radius, now);
            Trace(camera, player + Vector3.up * 1.5f, mask, radius, now);
            Copas(camera, player + Vector3.up * 1f, radius * 2.5f, now);
            Copas(camera, player + Vector3.up * 2.2f, radius * 2.5f, now);
            // Trees that stopped hiding the hero come back (after the same short delay).
            if (escondidas.Count > 0)
            {
                voltar.Clear();
                foreach (var pair in escondidas) if (pair.Key == null || now - pair.Value.visto > delay) voltar.Add(pair.Key);
                foreach (var r in voltar) { if (r != null) r.shadowCastingMode = escondidas[r].sombra; escondidas.Remove(r); }
            }
            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                var piece = pieces[i];
                if (piece.renderer == null) { lookup.Remove(piece.renderer); pieces.RemoveAt(i); continue; }
                if (piece.applied && now - piece.lastSeen > delay)
                { piece.renderer.sharedMaterials = piece.original; piece.applied = false; }
            }
        }
        void Trace(Vector3 camera, Vector3 focus, int mask, float radius, float now)
        {
            Vector3 ray = focus - camera; float length = ray.magnitude;
            if (length < .01f) return;
            int count = Physics.SphereCastNonAlloc(camera, radius, ray / length, hits, length, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var collider = hits[i].collider; hits[i] = default;
                if(!groups.TryGetValue(collider,out var renderers))
                {renderers=collider.GetComponentsInChildren<Renderer>();if(renderers.Length==0){var parent=collider.GetComponentInParent<Renderer>();renderers=parent!=null?new[]{parent}:System.Array.Empty<Renderer>();}groups.Add(collider,renderers);}
                foreach(var renderer in renderers)Fade(renderer,now);
            }
        }
        // Tree crowns (04/12/2026): trees only block with their trunk, so their crowns carry a trigger on the
        // TransparentFX layer (1) that nothing collides with; it is only seen here, to fade the whole tree.
        const int CamadaDaCopa = 1;
        void Copas(Vector3 camera, Vector3 focus, float radius, float now)
        {
            Vector3 ray = focus - camera; float length = ray.magnitude;
            if (length < .01f) return;
            int count = Physics.SphereCastNonAlloc(camera, radius, ray / length, hits, length, 1 << CamadaDaCopa, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                var collider = hits[i].collider; hits[i] = default;
                if (collider == null) continue;
                if (!groups.TryGetValue(collider, out var renderers))
                {
                    var arvore = collider.transform.parent != null ? collider.transform.parent : collider.transform;
                    renderers = arvore.GetComponentsInChildren<Renderer>(); groups.Add(collider, renderers);
                }
                foreach (var renderer in renderers) Esconder(renderer, now);
            }
        }
        // A tree in front of the hero disappears (only its shadow stays on the ground) instead of turning see-through:
        // a see-through crown still covered the view (Fabricio, 04/12/2026), and it costs less on the phone.
        readonly Dictionary<Renderer, (ShadowCastingMode sombra, float visto)> escondidas = new Dictionary<Renderer, (ShadowCastingMode, float)>();
        readonly List<Renderer> voltar = new List<Renderer>();
        void Esconder(Renderer renderer, float now)
        {
            if (renderer == null) return;
            if (escondidas.TryGetValue(renderer, out var e)) { escondidas[renderer] = (e.sombra, now); return; }
            if (!renderer.enabled || renderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly) return;
            escondidas[renderer] = (renderer.shadowCastingMode, now);
            renderer.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
        void Fade(Renderer renderer,float now)
        {
                if (renderer == null || renderer.forceRenderingOff || !renderer.enabled) return;
                if (!lookup.TryGetValue(renderer, out var piece))
                {
                    var original = renderer.sharedMaterials;
                    var faded = new Material[original.Length];
                    for (int j = 0; j < original.Length; j++) faded[j] = Transparent(original[j]);
                    piece = new Piece { renderer = renderer, original = original, translucent = faded };
                    lookup.Add(renderer, piece); pieces.Add(piece);
                }
                piece.lastSeen = now;
                if (!piece.applied) { renderer.sharedMaterials = piece.translucent; piece.applied = true; }
        }
        Material Transparent(Material source)
        {
            if (source == null) return null;
            if (materials.TryGetValue(source, out var cached)) return cached;
            if (template == null) template = Resources.Load<Material>("CameraOcclusionTransparent");
            if (template == null) { Debug.LogError("Missing Resources/CameraOcclusionTransparent material."); return source; }
            // The referenced URP/Lit template retains transparent shader variants in builds.
            var result = new Material(template) { name = source.name + "_CameraTranslucent", hideFlags = HideFlags.HideAndDontSave };
            if (source.shader == template.shader) result.CopyPropertiesFromMaterial(source);
            else
            {
                // 04/12/2026: other shaders (the nature kit uses Simple Lit) keep their picture, so a faded tree is
                // still a tree and not a white ghost; leaves keep both faces.
                if (source.HasProperty("_BaseMap")) { result.SetTexture("_BaseMap", source.GetTexture("_BaseMap")); result.SetTextureScale("_BaseMap", source.GetTextureScale("_BaseMap")); result.SetTextureOffset("_BaseMap", source.GetTextureOffset("_BaseMap")); }
                else if (source.HasProperty("_MainTex")) result.SetTexture("_BaseMap", source.GetTexture("_MainTex"));
                if (source.HasProperty("_Cull")) result.SetFloat("_Cull", source.GetFloat("_Cull"));
            }
            result.shaderKeywords = template.shaderKeywords;
            result.SetFloat("_Surface", 1); result.SetFloat("_Blend", 0);
            result.SetFloat("_AlphaClip", 0); result.SetFloat("_BlendModePreserveSpecular", 0);
            result.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            result.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            result.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            result.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            result.SetFloat("_ZWrite", 0); result.SetOverrideTag("RenderType", "Transparent");
            result.renderQueue = (int)RenderQueue.Transparent;
            result.SetShaderPassEnabled("ShadowCaster", false); result.SetShaderPassEnabled("DepthOnly", false);
            result.SetShaderPassEnabled("DepthNormals", false); result.SetShaderPassEnabled("DepthNormalsOnly", false);
            SetOpacity(source, result); materials.Add(source, result); return result;
        }
        void SetOpacity(Material source, Material result)
        {
            Color color = source.HasProperty(BaseColor) ? source.GetColor(BaseColor) : source.HasProperty("_Color") ? source.color : Color.white;
            color.a = opacity; result.SetColor(BaseColor, color);
        }
        public void Restore()
        {
            foreach (var piece in pieces) if (piece.renderer != null && piece.applied) piece.renderer.sharedMaterials = piece.original;
            pieces.Clear(); lookup.Clear();groups.Clear();
            foreach (var pair in escondidas) if (pair.Key != null) pair.Key.shadowCastingMode = pair.Value.sombra;
            escondidas.Clear();
            foreach (var pair in materials) if (pair.Value != null) Object.Destroy(pair.Value);
            materials.Clear(); opacity = -1f;
        }
    }
}
