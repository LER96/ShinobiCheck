using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Draws FightFocus: a depth blur outside the fight, and a glow around the chosen enemy.
/// Runs before post processing, so Bloom picks the glow up. Costs nothing while neither is on.
/// </summary>
public class FightFocusFeature : ScriptableRendererFeature
{
    [SerializeField] private Shader _shader;

    [Header("Depth Blur")]
    [Tooltip("Dual Kawase steps. Each one roughly doubles how soft it gets.")]
    [Range(1, 5)] [SerializeField] private int _blurSteps = 3;
    [Tooltip("Units over which the foreground goes from sharp to blurred.")]
    [SerializeField] private float _nearFade = 2f;
    [Tooltip("Units over which the background goes from sharp to blurred.")]
    [SerializeField] private float _farFade = 4f;

    [Header("Glow")]
    [Tooltip("Dual Kawase steps. More = a wider glow.")]
    [Range(1, 5)] [SerializeField] private int _glowSteps = 3;
    [Tooltip("How strong the light around him is.")]
    [SerializeField] private float _halo = 0.5f;
    [Tooltip("Higher = the light hugs him more closely.")]
    [SerializeField] private float _falloff = 2.2f;
    [Tooltip("How strong the light on his own edge is.")]
    [SerializeField] private float _edge = 0.3f;

    private Material  _material;
    private FocusPass _pass;

    public override void Create()
    {
        if (!_shader) return;
        CoreUtils.Destroy(_material);
        _material = CoreUtils.CreateEngineMaterial(_shader);
        _pass = new FocusPass(this)
        {
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing,
            requiresIntermediateTexture = true
        };
    }

    protected override void Dispose(bool disposing) => CoreUtils.Destroy(_material);

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (!_material || renderingData.cameraData.cameraType != CameraType.Game) return;
        if (FightFocus.Blur > 0f || HasGlow) renderer.EnqueuePass(_pass);
    }

    private static bool HasGlow => FightFocus.Glowing.Count > 0 && FightFocus.Glow.maxColorComponent > 0f;

    private class FocusPass : ScriptableRenderPass
    {
        private enum Step { Prefilter, Down, Up, DepthBlur, Silhouette, Glow }

        // Blurring always starts from about this many lines, so it looks the same at every resolution.
        private const int BlurHeight = 540;

        private static readonly int DepthId   = Shader.PropertyToID("_FocusDepth");
        private static readonly int BlurredId = Shader.PropertyToID("_FocusBlurred");
        private static readonly int MaskId    = Shader.PropertyToID("_FocusMask");
        private static readonly int RangeId   = Shader.PropertyToID("_FocusRange");
        private static readonly int BlurId    = Shader.PropertyToID("_FocusBlur");
        private static readonly int ColorId   = Shader.PropertyToID("_GlowColor");
        private static readonly int ShapeId   = Shader.PropertyToID("_GlowShape");
        private static readonly int KeepId    = Shader.PropertyToID("_KeepSharp");

        private readonly FightFocusFeature _settings;

        public FocusPass(FightFocusFeature settings) => _settings = settings;

        private class PassData
        {
            public Material material;
            public Step step;
            public TextureHandle source, depth, mask, blurred;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var resources = frame.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer) return;

            Material material = _settings._material;
            material.SetVector(RangeId, new Vector4(FightFocus.Near, FightFocus.Far,
                                                    Mathf.Max(_settings._nearFade, 0.01f), Mathf.Max(_settings._farFade, 0.01f)));
            material.SetFloat(BlurId, FightFocus.Blur);
            material.SetColor(ColorId, FightFocus.Glow);
            material.SetVector(ShapeId, new Vector4(_settings._halo, _settings._edge, _settings._falloff));
            material.SetFloat(KeepId, HasGlow ? 1f : 0f);

            // The blur goes before the glow, so the glow itself stays crisp.
            TextureHandle mask = HasGlow ? AddSilhouette(graph, resources, material) : TextureHandle.nullHandle;
            if (FightFocus.Blur > 0f) AddDepthBlur(graph, resources, material, mask);
            if (HasGlow)              AddGlow(graph, resources, material, mask);
        }

        private void AddDepthBlur(RenderGraph graph, UniversalResourceData resources, Material material, TextureHandle mask)
        {
            TextureHandle scene = resources.activeColorTexture;
            TextureDesc   full  = graph.GetTextureDesc(scene);

            TextureDesc small = Smaller(full, GraphicsFormat.R16G16B16A16_SFloat, "_FightBlur0");
            TextureHandle first = graph.CreateTexture(small);
            AddFullscreen(graph, material, Step.Prefilter, scene, first, resources.activeDepthTexture, mask);
            TextureHandle blurred = DualKawase(graph, material, first, small, _settings._blurSteps);

            full.name        = "_FightFocusColor";
            full.clearBuffer = false;
            TextureHandle result = graph.CreateTexture(full);
            AddFullscreen(graph, material, Step.DepthBlur, scene, result, resources.activeDepthTexture, mask, blurred);
            resources.cameraColor = result;
        }

        private static TextureHandle AddSilhouette(RenderGraph graph, UniversalResourceData resources, Material material)
        {
            TextureDesc small = Smaller(graph.GetTextureDesc(resources.activeColorTexture), GraphicsFormat.R16G16_SFloat, "_GlowMask");
            small.clearBuffer = true;
            small.clearColor  = Color.clear;
            TextureHandle mask = graph.CreateTexture(small);

            using var builder = graph.AddRasterRenderPass<PassData>("Fight Focus Silhouette", out PassData data);
            data.material = material;
            builder.SetRenderAttachment(mask, 0);
            builder.SetRenderFunc(static (PassData d, RasterGraphContext context) =>
            {
                foreach (Renderer part in FightFocus.Glowing)
                {
                    if (!part) continue;                            // he may have died this frame
                    for (int i = 0; i < part.sharedMaterials.Length; i++)
                        context.cmd.DrawRenderer(part, d.material, i, (int)Step.Silhouette);
                }
            });
            return mask;
        }

        private void AddGlow(RenderGraph graph, UniversalResourceData resources, Material material, TextureHandle mask)
        {
            TextureDesc small = Smaller(graph.GetTextureDesc(resources.activeColorTexture), GraphicsFormat.R16G16_SFloat, "_GlowBlur");
            TextureHandle blurred = DualKawase(graph, material, mask, small, _settings._glowSteps);
            AddFullscreen(graph, material, Step.Glow, blurred, resources.activeColorTexture, resources.activeDepthTexture, mask);
        }

        // Down to ever smaller textures, then back up through the same sizes.
        private static TextureHandle DualKawase(RenderGraph graph, Material material, TextureHandle source, TextureDesc desc, int steps)
        {
            var sizes = new TextureDesc[steps + 1];
            sizes[0] = desc;
            for (int i = 1; i <= steps; i++)
            {
                sizes[i] = sizes[i - 1];
                sizes[i].width  = Mathf.Max(1, sizes[i - 1].width  / 2);
                sizes[i].height = Mathf.Max(1, sizes[i - 1].height / 2);
                source = Next(Step.Down, sizes[i]);
            }
            for (int i = steps - 1; i >= 0; i--) source = Next(Step.Up, sizes[i]);
            return source;

            TextureHandle Next(Step step, TextureDesc size)
            {
                size.name = $"_DualKawase{step}";
                TextureHandle target = graph.CreateTexture(size);
                AddFullscreen(graph, material, step, source, target);
                return target;
            }
        }

        private static TextureDesc Smaller(TextureDesc desc, GraphicsFormat format, string name)
        {
            float scale = Mathf.Min(0.5f, (float)BlurHeight / desc.height);
            desc.width       = Mathf.Max(1, Mathf.RoundToInt(desc.width  * scale));
            desc.height      = Mathf.Max(1, Mathf.RoundToInt(desc.height * scale));
            desc.format      = format;
            desc.msaaSamples = MSAASamples.None;
            desc.filterMode  = FilterMode.Bilinear;
            desc.wrapMode    = TextureWrapMode.Clamp;
            desc.clearBuffer = false;
            desc.name        = name;
            return desc;
        }

        private static void AddFullscreen(RenderGraph graph, Material material, Step step, TextureHandle source, TextureHandle target,
                                          TextureHandle depth = default, TextureHandle mask = default, TextureHandle blurred = default)
        {
            using var builder = graph.AddRasterRenderPass<PassData>($"Fight Focus {step}", out PassData data);
            data.material = material;
            data.step     = step;
            data.source   = source;
            data.depth    = depth;
            data.mask     = mask;
            data.blurred  = blurred;

            builder.UseTexture(source);
            if (depth.IsValid())   builder.UseTexture(depth);
            if (mask.IsValid())    builder.UseTexture(mask);
            if (blurred.IsValid()) builder.UseTexture(blurred);
            builder.SetRenderAttachment(target, 0, step == Step.Glow ? AccessFlags.ReadWrite : AccessFlags.Write);
            builder.SetRenderFunc(static (PassData d, RasterGraphContext context) =>
            {
                if (d.depth.IsValid())   d.material.SetTexture(DepthId, d.depth);
                if (d.mask.IsValid())    d.material.SetTexture(MaskId, d.mask);
                if (d.blurred.IsValid()) d.material.SetTexture(BlurredId, d.blurred);
                Blitter.BlitTexture(context.cmd, d.source, new Vector4(1f, 1f, 0f, 0f), d.material, (int)d.step);
            });
        }
    }
}
