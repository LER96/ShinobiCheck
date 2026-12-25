// Flat marks on the floor (enemy sight, next steps, the ring under an attacker).
// Colour comes from the mesh. Drawn after the floor through the renderer's sorting order.
Shader "Shinobi/Floor Mark"
{
    Properties
    {
        [HideInInspector] _Fade ("Fade", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Fade;
            CBUFFER_END

            struct Input  { float4 positionOS : POSITION; half4 color : COLOR; };
            struct Output { float4 positionCS : SV_POSITION; half4 color : COLOR; };

            Output Vert(Input input)
            {
                Output output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color = input.color;
                output.color.a *= _Fade;
                return output;
            }

            half4 Frag(Output input) : SV_Target { return input.color; }
            ENDHLSL
        }
    }
}
