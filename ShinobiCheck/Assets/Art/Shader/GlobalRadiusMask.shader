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

            float3 _GlobalMaskCenter;
            float _GlobalMaskRadius;
            float _GlobalMaskSoftness;

            float _WobbleStrength;
            float _WobbleSpeed;
            float _WobbleScale;

            float hash(float3 p) 
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float noise(float3 x) 
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash(i + float3(0, 0, 0)), hash(i + float3(1, 0, 0)), f.x),
                                 lerp(hash(i + float3(0, 1, 0)), hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(hash(i + float3(0, 0, 1)), hash(i + float3(1, 0, 1)), f.x),
                                 lerp(hash(i + float3(0, 1, 1)), hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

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
                half4 col = tex2D(_MainTex, input.uv) * _BaseColor;

                float3 noisePos = input.positionWS * _WobbleScale + (float3)_Time.y * _WobbleSpeed;
                float wobble = noise(noisePos) * _WobbleStrength;

                float dist = distance(input.positionWS, _GlobalMaskCenter);
                
                float animatedDist = dist + wobble;

                float edge1 = _GlobalMaskRadius;
                float edge0 = _GlobalMaskRadius - _GlobalMaskSoftness;
                
                float mask = 1.0 - smoothstep(edge0, edge1, animatedDist);

                // Nobody is lighting the level, e.g. while editing the scene: show all of it.
                if (_GlobalMaskRadius <= 0) mask = 1;

                col.a *= mask;

                return col;
            }
            ENDHLSL
        }
    }
}