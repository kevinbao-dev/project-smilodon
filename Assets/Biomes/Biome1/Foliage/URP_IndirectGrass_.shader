Shader "ProjectSmilodon/URP_IndirectGrass_V2"
{
    Properties
    {
        _BaseMap ("Grass Texture", 2D) = "white" {}
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.35
        _WindStrength ("Wind Strength", Float) = 0.12
        _WindSpeed ("Wind Speed", Float) = 1.8
        _NormalBending ("Normal Bending (Up vs Terrain)", Range(0, 1)) = 0.8
        _OcclusionStrength ("Root Occlusion Strength", Range(0, 1)) = 0.6

        // Set to 1 temporarily to debug shadow receiving.
        _DebugShadow ("Debug Shadow Attenuation", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
            "RenderPipeline" = "UniversalPipeline"
        }

        Cull Off
        ZWrite On

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma target 4.5

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct FoliageInstanceData
            {
                float4x4 objectToWorld;
                float4 color;
            };

            StructuredBuffer<FoliageInstanceData> _FoliageInstanceData;

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                uint instanceID   : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
                float3 normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float4 screenPos  : TEXCOORD3;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Cutoff;
                float _WindStrength;
                float _WindSpeed;
                float _NormalBending;
                float _OcclusionStrength;
                float _DebugShadow;
            CBUFFER_END

            float3 _PlayerPosition;
            float _FadeStartDistance;
            float _FadeEndDistance;

            float4 GetGrassShadowCoord(float3 positionWS, float4 screenPos)
            {
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    return screenPos;
                #else
                    return TransformWorldToShadowCoord(positionWS);
                #endif
            }

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;

                FoliageInstanceData data = _FoliageInstanceData[input.instanceID];

                float3 localPos = input.positionOS;
                float heightMask = saturate(localPos.y);

                // Wind
                float worldX = data.objectToWorld._m03;
                float worldZ = data.objectToWorld._m23;

                float macroWave =
                    sin(_Time.y * _WindSpeed + worldX * 0.15 + worldZ * 0.1);

                float microFlutter =
                    sin(_Time.y * (_WindSpeed * 3.5) + localPos.x * 10.0) * 0.2;

                localPos.x += (macroWave + microFlutter) * _WindStrength * heightMask;

                // Position
                float3 worldPos = mul(data.objectToWorld, float4(localPos, 1.0)).xyz;

                output.positionWS = worldPos;
                output.positionCS = TransformWorldToHClip(worldPos);
                output.screenPos = ComputeScreenPos(output.positionCS);

                output.uv = input.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;

                // Root occlusion
                float occlusion = lerp(1.0 - _OcclusionStrength, 1.0, heightMask);
                output.color = data.color * occlusion;

                // Normal bending
                float3 terrainNormal = normalize(float3(
                    data.objectToWorld._m01,
                    data.objectToWorld._m11,
                    data.objectToWorld._m21
                ));

                float3 upNormal = float3(0.0, 1.0, 0.0);
                output.normalWS = normalize(lerp(terrainNormal, upNormal, _NormalBending));

                // Distance fade
                float dist = distance(worldPos, _PlayerPosition);
                output.color.a = 1.0 - smoothstep(_FadeStartDistance, _FadeEndDistance, dist);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);

                clip(texColor.a * input.color.a - _Cutoff);

                Light mainLight;

                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE) || defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord = GetGrassShadowCoord(input.positionWS, input.screenPos);
                    mainLight = GetMainLight(shadowCoord);
                #else
                    mainLight = GetMainLight();
                #endif

                half shadow = mainLight.shadowAttenuation;

                // Debug mode:
                // 1 = white in lit areas, black/dark in shadowed areas.
                if (_DebugShadow > 0.5)
                {
                    return half4(shadow.xxx, 1.0);
                }

                half3 normalWS = normalize(input.normalWS);

                half NdotL = saturate(dot(normalWS, mainLight.direction));

                // Soft stylized wrap lighting.
                NdotL = lerp(0.3, 1.0, NdotL);

                half3 directLight =
                    mainLight.color *
                    mainLight.distanceAttenuation *
                    shadow *
                    NdotL;

                half3 ambient = SampleSH(normalWS);

                // Important:
                // Ambient is normally unshadowed, which can make grass look like
                // it does not receive shadows. This lets shadows dim ambient too.
                ambient *= lerp(0.35, 1.0, shadow);

                half3 lighting = directLight + ambient;

                half4 finalColor = texColor * input.color;
                finalColor.rgb *= lighting;
                finalColor.a = 1.0;

                return finalColor;
            }

            ENDHLSL
        }
    }
}