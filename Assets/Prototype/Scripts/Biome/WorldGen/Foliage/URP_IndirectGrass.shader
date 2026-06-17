Shader "ProjectSmilodon/URP_IndirectGrass"
{
    Properties
    {
        _BaseMap ("Grass Texture", 2D) = "white" {}
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.35
        _WindStrength ("Wind Strength", Float) = 0.12
        _WindSpeed ("Wind Speed", Float) = 1.8
        _NormalBending ("Normal Bending (Up vs Terrain)", Range(0, 1)) = 0.8
        _OcclusionStrength ("Root Occlusion Strength", Range(0, 1)) = 0.6
        _TipColor ("Tip Highlight Color", Color) = (0.8, 1.0, 0.4, 1.0)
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

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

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
                float2 uv : TEXCOORD0;
                uint instanceID : SV_InstanceID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
                float3 normalWS : TEXCOORD1;
                float3 positionWS : TEXCOORD2; // FIXED: Explicitly passing world position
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
                float4 _TipColor;
            CBUFFER_END

            float3 _PlayerPosition;
            float _FadeStartDistance;
            float _FadeEndDistance;

            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                FoliageInstanceData data = _FoliageInstanceData[input.instanceID];

                float3 localPos = input.positionOS;
                float heightMask = saturate(localPos.y);

                // Wind logic
                float worldX = data.objectToWorld._m03;
                float worldZ = data.objectToWorld._m23;
                float macroWave = sin(_Time.y * _WindSpeed + worldX * 0.15 + worldZ * 0.1);
                float microFlutter = sin(_Time.y * (_WindSpeed * 3.5) + localPos.x * 10.0) * 0.2;
                
                localPos.x += (macroWave + microFlutter) * _WindStrength * heightMask;

                // Transform positions
                float3 worldPos = mul(data.objectToWorld, float4(localPos, 1.0)).xyz;
                output.positionWS = worldPos; // FIXED: Save world pos for the frag shader
                output.positionCS = TransformWorldToHClip(worldPos);
                output.uv = input.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;

                // Root Occlusion (Darken the bottom)
                float occlusion = lerp(1.0 - _OcclusionStrength, 1.0, heightMask);
                
                // Tip Highlight (Brighten/tint the top)
                float3 baseColor = data.color.rgb;
                float3 tipTintedColor = lerp(baseColor, _TipColor.rgb, heightMask * 0.6); // 0.6 controls how strong the tip color is

                output.color = float4(tipTintedColor * occlusion, data.color.a);

                // Normal Bending
                float3 terrainNormal = normalize(float3(data.objectToWorld._m01, data.objectToWorld._m11, data.objectToWorld._m21));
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
                
                // 1. Hard Cutout (Standard Valheim)
                clip(texColor.a * input.color.a - _Cutoff);

                #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                    Light mainLight = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                #else
                    Light mainLight = GetMainLight();
                #endif

                half NdotL = saturate(dot(input.normalWS, mainLight.direction));
                NdotL = lerp(0.3, 1.0, NdotL); 

                // 2. Sample ground ambient light (No cyan sky!)
                half3 ambient = SampleSH(float3(0.0, -1.0, 0.0));
                half3 lighting = (mainLight.color * mainLight.distanceAttenuation * mainLight.shadowAttenuation * NdotL) + ambient;
                
                half4 finalColor = texColor * input.color;
                finalColor.rgb *= lighting;
                
                // 3. Force fully opaque (No ghostly grass)
                finalColor.a = 1.0;

                return finalColor;
            }
            ENDHLSL
        }
    }
}