// A roof that opens over the area the brother in control lights up, and stays solid elsewhere.
// It uses the same circle as GlobalRadiusMask (set by MaskPositionUpdater), seen from the camera:
// a piece of roof disappears when the floor behind it is inside that circle.
Shader "Shinobi/Roof Cutaway"
{
    Properties
    {
        _Main_Tex ("Texture", 2D) = "white" {}
        [Normal] _NormalMap ("Normal Map", 2D) = "bump" {}
        _Smoothness ("Smoothness", Range(0, 1)) = 0.3
        _EdgeWidth ("Edge Width", Float) = 3
        _HeadRoom ("Head Room", Float) = 2.5
    }
    SubShader
    {
        // After the room, which is transparent too, so the opening shows it.
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        TEXTURE2D(_Main_Tex);  SAMPLER(sampler_Main_Tex);
        TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);

        CBUFFER_START(UnityPerMaterial)
            float4 _Main_Tex_ST;
            float  _Smoothness;
            float  _EdgeWidth;
            float  _HeadRoom;
        CBUFFER_END

        float3 _GlobalMaskCenter;
        float  _GlobalMaskRadius;

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS   : NORMAL;
            float4 tangentOS  : TANGENT;
            float2 uv         : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv         : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            float3 normalWS   : TEXCOORD2;
            float4 tangentWS  : TEXCOORD3;
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            UNITY_SETUP_INSTANCE_ID(input);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
            output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
            output.positionCS = TransformWorldToHClip(output.positionWS);
            output.normalWS   = TransformObjectToWorldNormal(input.normalOS);
            output.tangentWS  = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w * GetOddNegativeScale());
            output.uv         = TRANSFORM_TEX(input.uv, _Main_Tex);
            return output;
        }

        // How far from the brother the view through this point reaches the given height.
        float DistanceBehind(float3 positionWS, float height)
        {
            float3 view = positionWS - GetCameraPositionWS();
            if (view.y > -0.001 || positionWS.y < height) return 1e6;      // looking up, or already below it
            float3 seen = positionWS + view * ((height - positionWS.y) / view.y);
            return distance(seen.xz, _GlobalMaskCenter.xz);
        }

        // 0 = open, 1 = solid.
        float Solid(float3 positionWS)
        {
            if (_GlobalMaskRadius <= 0) return 1;
            float d = min(DistanceBehind(positionWS, _GlobalMaskCenter.y), DistanceBehind(positionWS, _GlobalMaskCenter.y + _HeadRoom));
            return smoothstep(_GlobalMaskRadius - _EdgeWidth, _GlobalMaskRadius, d);
        }
        ENDHLSL

        // Depth first, so only the top layer of the roof shows in the soft edge.
        Pass
        {
            Name "Depth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            half4 Frag(Varyings input) : SV_Target
            {
                clip(Solid(input.positionWS) - 0.01);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            half4 Frag(Varyings input) : SV_Target
            {
                float solid = Solid(input.positionWS);
                clip(solid - 0.01);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo     = SAMPLE_TEXTURE2D(_Main_Tex, sampler_Main_Tex, input.uv).rgb;
                surface.normalTS   = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv));
                surface.smoothness = _Smoothness;
                surface.occlusion  = 1;
                surface.alpha      = 1;

                float3 bitangent = input.tangentWS.w * cross(input.normalWS, input.tangentWS.xyz);

                InputData data = (InputData)0;
                data.positionWS      = input.positionWS;
                data.positionCS      = input.positionCS;
                data.normalWS        = normalize(TransformTangentToWorld(surface.normalTS, float3x3(input.tangentWS.xyz, bitangent, input.normalWS)));
                data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                data.shadowCoord     = TransformWorldToShadowCoord(input.positionWS);
                data.bakedGI         = SampleSH(data.normalWS);
                data.shadowMask      = 1;
                data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

                return half4(UniversalFragmentPBR(data, surface).rgb, solid);
            }
            ENDHLSL
        }
    }
}
