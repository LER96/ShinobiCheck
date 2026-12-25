// The look of a fight: depth blur around the two fighters, and a glow around the chosen enemy.
// Both use the same Dual Kawase blur: a chain of cheap half-size steps down, then back up.
// Driven by FightFocusFeature.
Shader "Hidden/Shinobi/FightFocus"
{
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

    TEXTURE2D_X_FLOAT(_FocusDepth);
    TEXTURE2D_X(_FocusBlurred);
    TEXTURE2D_X(_FocusMask);

    float4 _FocusRange;      // near edge, far edge, near fade, far fade: all in units from the camera
    float  _FocusBlur;       // 0..1
    float  _KeepSharp;       // 1 while somebody glows: he stays sharp wherever he stands
    float4 _GlowColor;       // HDR
    float4 _GlowShape;       // strength outside, strength on his edge, falloff

    float SceneDepth(float2 uv)
    {
        return LinearEyeDepth(SAMPLE_TEXTURE2D_X_LOD(_FocusDepth, sampler_PointClamp, uv, 0).r, _ZBufferParams);
    }

    // 0 = sharp, 1 = fully out of focus.
    float OutOfFocus(float2 uv)
    {
        float depth = SceneDepth(uv);
        float amount = max(saturate((_FocusRange.x - depth) / _FocusRange.z), saturate((depth - _FocusRange.y) / _FocusRange.w));
        return amount * (1 - _KeepSharp * SAMPLE_TEXTURE2D_X_LOD(_FocusMask, sampler_LinearClamp, uv, 0).r);
    }

    float4 Tap(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0); }

    // Only what is out of focus goes into the blur, so the sharp fighters don't smear into the background.
    float4 FragPrefilter(Varyings input) : SV_Target
    {
        float2 step = _BlitTexture_TexelSize.xy;
        float4 sum = 0;
        for (int i = 0; i < 4; i++)
        {
            float2 uv = input.texcoord + step * float2((i & 1) ? 1 : -1, (i & 2) ? 1 : -1);
            float  w  = OutOfFocus(uv);
            sum += float4(min(Tap(uv).rgb, 20) * w, w);
        }
        return sum * 0.25;
    }

    float4 FragDown(Varyings input) : SV_Target
    {
        float2 uv = input.texcoord, h = _BlitTexture_TexelSize.xy;
        float4 sum = Tap(uv) * 4;
        sum += Tap(uv + float2(-h.x, -h.y)) + Tap(uv + float2(h.x, -h.y));
        sum += Tap(uv + float2(-h.x,  h.y)) + Tap(uv + float2(h.x,  h.y));
        return sum / 8;
    }

    float4 FragUp(Varyings input) : SV_Target
    {
        float2 uv = input.texcoord, h = _BlitTexture_TexelSize.xy * 0.5;
        float4 sum = Tap(uv + float2(-2 * h.x, 0)) + Tap(uv + float2(2 * h.x, 0));
        sum += Tap(uv + float2(0, -2 * h.y)) + Tap(uv + float2(0, 2 * h.y));
        sum += (Tap(uv + float2(-h.x, -h.y)) + Tap(uv + float2(h.x, -h.y))) * 2;
        sum += (Tap(uv + float2(-h.x,  h.y)) + Tap(uv + float2(h.x,  h.y))) * 2;
        return sum / 12;
    }

    float4 FragDepthBlur(Varyings input) : SV_Target
    {
        float4 sharp   = Tap(input.texcoord);
        float4 blurred = SAMPLE_TEXTURE2D_X_LOD(_FocusBlurred, sampler_LinearClamp, input.texcoord, 0);
        // Reaches full blur early: half sharp, half blurred looks like a ghost rather than a lens.
        float  amount  = smoothstep(0, 0.5, OutOfFocus(input.texcoord)) * _FocusBlur * saturate(blurred.a * 20);
        return float4(lerp(sharp.rgb, blurred.rgb / max(blurred.a, 1e-4), amount), sharp.a);
    }

    struct SilhouetteInput  { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
    struct SilhouetteOutput { float4 positionCS : SV_POSITION; };

    SilhouetteOutput VertSilhouette(SilhouetteInput input)
    {
        UNITY_SETUP_INSTANCE_ID(input);
        SilhouetteOutput output;
        output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
        return output;
    }

    // Coverage, and how far away he is so the glow stays behind whoever stands in front of him.
    float4 FragSilhouette(SilhouetteOutput input) : SV_Target { return float4(1, input.positionCS.w, 0, 0); }

    float4 FragGlow(Varyings input) : SV_Target
    {
        float  body    = SAMPLE_TEXTURE2D_X_LOD(_FocusMask, sampler_LinearClamp, input.texcoord, 0).r;
        float2 blurred = Tap(input.texcoord).rg;
        float  spread  = saturate(blurred.r);
        float  away    = blurred.g / max(blurred.r, 1e-4);

        float behind = smoothstep(away - 2, away - 0.6, SceneDepth(input.texcoord));
        float halo   = pow(spread * 2, _GlowShape.z) * (1 - body) * _GlowShape.x;      // spread is about a half at his edge
        float edge   = pow(1 - spread, 1.5) * body * _GlowShape.y;
        return float4(_GlowColor.rgb * (halo + edge) * behind, 0);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        Pass { Name "Prefilter"  HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragPrefilter
            ENDHLSL }
        Pass { Name "Down"       HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDown
            ENDHLSL }
        Pass { Name "Up"         HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragUp
            ENDHLSL }
        Pass { Name "Depth Blur" HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepthBlur
            ENDHLSL }
        Pass { Name "Silhouette" HLSLPROGRAM
            #pragma vertex VertSilhouette
            #pragma fragment FragSilhouette
            #pragma multi_compile_instancing
            ENDHLSL }
        Pass { Name "Glow"       Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragGlow
            ENDHLSL }
    }
}
