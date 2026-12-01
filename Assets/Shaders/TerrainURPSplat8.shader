Shader "Smilodon/Terrain/Splat8_URP"
{
    Properties
    {
        [NoScaleOffset] _Control0 ("Control Map 0 - Layers 0-3", 2D) = "white" {}
        [NoScaleOffset] _Control1 ("Control Map 1 - Layers 4-7", 2D) = "black" {}

        _Layer0 ("Layer 0 - Sand", 2D) = "white" {}
        _Layer1 ("Layer 1 - Grass", 2D) = "white" {}
        _Layer2 ("Layer 2 - Dark Grass", 2D) = "white" {}
        _Layer3 ("Layer 3 - Snow/Tundra", 2D) = "white" {}
        _Layer4 ("Layer 4 - Rock", 2D) = "white" {}
        _Layer5 ("Layer 5 - Extra", 2D) = "white" {}
        _Layer6 ("Layer 6 - Extra", 2D) = "white" {}
        _Layer7 ("Layer 7 - Extra", 2D) = "white" {}

        _Layer0Tiling ("Layer 0 Tiling", Float) = 0.15
        _Layer1Tiling ("Layer 1 Tiling", Float) = 0.15
        _Layer2Tiling ("Layer 2 Tiling", Float) = 0.15
        _Layer3Tiling ("Layer 3 Tiling", Float) = 0.15
        _Layer4Tiling ("Layer 4 Tiling", Float) = 0.15
        _Layer5Tiling ("Layer 5 Tiling", Float) = 0.15
        _Layer6Tiling ("Layer 6 Tiling", Float) = 0.15
        _Layer7Tiling ("Layer 7 Tiling", Float) = 0.15

        _BaseColor ("Base Tint", Color) = (1, 1, 1, 1)
        _Smoothness ("Smoothness", Range(0, 1)) = 0.2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags
            {
                "LightMode" = "UniversalForward"
            }

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                float fogCoord : TEXCOORD3;
                // REMOVED: shadowCoord from struct to handle per-pixel
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Layer0Tiling;
                float _Layer1Tiling;
                float _Layer2Tiling;
                float _Layer3Tiling;
                float _Layer4Tiling;
                float _Layer5Tiling;
                float _Layer6Tiling;
                float _Layer7Tiling;
                float _Smoothness;
            CBUFFER_END

            TEXTURE2D(_Control0);
            SAMPLER(sampler_Control0);

            TEXTURE2D(_Control1);
            SAMPLER(sampler_Control1);

            TEXTURE2D(_Layer0);
            SAMPLER(sampler_Layer0);

            TEXTURE2D(_Layer1);
            SAMPLER(sampler_Layer1);

            TEXTURE2D(_Layer2);
            SAMPLER(sampler_Layer2);

            TEXTURE2D(_Layer3);
            SAMPLER(sampler_Layer3);

            TEXTURE2D(_Layer4);
            SAMPLER(sampler_Layer4);

            TEXTURE2D(_Layer5);
            SAMPLER(sampler_Layer5);

            TEXTURE2D(_Layer6);
            SAMPLER(sampler_Layer6);

            TEXTURE2D(_Layer7);
            SAMPLER(sampler_Layer7);

            Varyings vert(Attributes input)
            {
                Varyings output;

                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = positionInputs.positionCS;
                output.positionWS = positionInputs.positionWS;
                output.normalWS = normalize(normalInputs.normalWS);
                output.uv = input.uv;
                output.fogCoord = ComputeFogFactor(output.positionCS.z);

                return output;
            }

            half4 SampleTerrainLayer(
                TEXTURE2D_PARAM(layerTex, layerSampler),
                float2 worldXZ,
                float tiling
            )
            {
                return SAMPLE_TEXTURE2D(
                    layerTex,
                    layerSampler,
                    worldXZ * tiling
                );
            }

            half4 frag(Varyings input) : SV_Target
            {
                float4 control0 = SAMPLE_TEXTURE2D(_Control0, sampler_Control0, input.uv);
                float4 control1 = SAMPLE_TEXTURE2D(_Control1, sampler_Control1, input.uv);

                float total = control0.r + control0.g + control0.b + control0.a +
                              control1.r + control1.g + control1.b + control1.a;

                if (total <= 0.0001)
                {
                    control0 = float4(0, 1, 0, 0);
                    control1 = float4(0, 0, 0, 0);
                }
                else
                {
                    control0 /= total;
                    control1 /= total;
                }

                float2 worldXZ = input.positionWS.xz;

                half4 layer0 = SampleTerrainLayer(TEXTURE2D_ARGS(_Layer0, sampler_Layer0), worldXZ, _Layer0Tiling);
                half4 layer1 = SampleTerrainLayer(TEXTURE2D_ARGS(_Layer1, sampler_Layer1), worldXZ, _Layer1Tiling);
                half4 layer2 = SampleTerrainLayer(TEXTURE2D_ARGS(_Layer2, sampler_Layer2), worldXZ, _Layer2Tiling);
                half4 layer3 = SampleTerrainLayer(TEXTURE2D_ARGS(_Layer3, sampler_Layer3), worldXZ, _Layer3Tiling);
                half4 layer4 = SampleTerrainLayer(TEXTURE2D_ARGS(_Layer4, sampler_Layer4), worldXZ, _Layer4Tiling);
                half4 layer5 = SampleTerrainLayer(TEXTURE2D_ARGS(_Layer5, sampler_Layer5), worldXZ, _Layer5Tiling);
                half4 layer6 = SampleTerrainLayer(TEXTURE2D_ARGS(_Layer6, sampler_Layer6), worldXZ, _Layer6Tiling);
                half4 layer7 = SampleTerrainLayer(TEXTURE2D_ARGS(_Layer7, sampler_Layer7), worldXZ, _Layer7Tiling);

                half4 terrainColor =
                    layer0 * control0.r +
                    layer1 * control0.g +
                    layer2 * control0.b +
                    layer3 * control0.a +
                    layer4 * control1.r +
                    layer5 * control1.g +
                    layer6 * control1.b +
                    layer7 * control1.a;

                terrainColor *= _BaseColor;

                float3 normalWS = normalize(input.normalWS);

                // --- SHADOW FIX START ---
                // Calculate shadow coordinates per-pixel instead of per-vertex
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                // --- SHADOW FIX END ---

                float NdotL = saturate(dot(normalWS, mainLight.direction));
                NdotL = lerp(0.3, 1.0, NdotL); // Keep the stylized wrap

                float shadow = mainLight.shadowAttenuation;

                float3 ambient = SampleSH(normalWS);
                // Relaxed the ambient shadow crushing from 0.35 to 0.6. 
                // (If the rocks are STILL too dark, push this to 0.7 or 0.8)
                ambient *= lerp(0.6, 1.0, shadow); 

                // REMOVED mainLight.distanceAttenuation to fix the pitch-black distance
                float3 directLight = mainLight.color * shadow * NdotL; 

                float3 litColor = terrainColor.rgb * (ambient + directLight);

                litColor = MixFog(litColor, input.fogCoord);

                return half4(litColor, 1);
            }

            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags
            {
                "LightMode" = "ShadowCaster"
            }

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs positionInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = positionInputs.positionCS;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return 0;
            }

            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}