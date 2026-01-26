Shader "Custom/GlobalRadiusMask"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        LOD 100
        ZWrite on

        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD1;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _BaseColor;

            // These are set globally by your C# script
            float3 _GlobalMaskCenter;
            float _GlobalMaskRadius;
            float _GlobalMaskSoftness;

            Varyings vert (Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }

            half4 frag (Varyings input) : SV_Target
            {
                // 1. Sample the texture color
                half4 col = tex2D(_MainTex, input.uv) * _BaseColor;

                // 2. Calculate distance from this pixel to the mask center
                float dist = distance(input.positionWS, _GlobalMaskCenter);

                // 3. Create the mask alpha using smoothstep
                // This returns 1 inside the radius and 0 outside
                float edge1 = _GlobalMaskRadius;
                float edge0 = _GlobalMaskRadius - _GlobalMaskSoftness;
                float mask = 1.0 - smoothstep(edge0, edge1, dist);

                // 4. Apply mask to the alpha channel
                col.a *= mask;

                // Optional: Use 'clip' to discard pixels entirely (better for performance on Opaque)
                // clip(mask - 0.001);

                return col;
            }
            ENDHLSL
        }
    }
}