Shader "Smilodon/Terrain/Splat8"
{
    Properties
    {
        _Control0 ("Control Map 0 - Layers 0-3", 2D) = "white" {}
        _Control1 ("Control Map 1 - Layers 4-7", 2D) = "black" {}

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

        _Glossiness ("Smoothness", Range(0,1)) = 0.2
        _Metallic ("Metallic", Range(0,1)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Opaque"
        }

        LOD 300

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _Control0;
        sampler2D _Control1;

        sampler2D _Layer0;
        sampler2D _Layer1;
        sampler2D _Layer2;
        sampler2D _Layer3;
        sampler2D _Layer4;
        sampler2D _Layer5;
        sampler2D _Layer6;
        sampler2D _Layer7;

        float _Layer0Tiling;
        float _Layer1Tiling;
        float _Layer2Tiling;
        float _Layer3Tiling;
        float _Layer4Tiling;
        float _Layer5Tiling;
        float _Layer6Tiling;
        float _Layer7Tiling;

        half _Glossiness;
        half _Metallic;

        struct Input
        {
            float2 uv_Control0;
            float3 worldPos;
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float4 control0 = tex2D(_Control0, IN.uv_Control0);
            float4 control1 = tex2D(_Control1, IN.uv_Control0);

            float total =
                control0.r + control0.g + control0.b + control0.a +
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

            float2 worldXZ = IN.worldPos.xz;

            fixed4 layer0 = tex2D(_Layer0, worldXZ * _Layer0Tiling);
            fixed4 layer1 = tex2D(_Layer1, worldXZ * _Layer1Tiling);
            fixed4 layer2 = tex2D(_Layer2, worldXZ * _Layer2Tiling);
            fixed4 layer3 = tex2D(_Layer3, worldXZ * _Layer3Tiling);
            fixed4 layer4 = tex2D(_Layer4, worldXZ * _Layer4Tiling);
            fixed4 layer5 = tex2D(_Layer5, worldXZ * _Layer5Tiling);
            fixed4 layer6 = tex2D(_Layer6, worldXZ * _Layer6Tiling);
            fixed4 layer7 = tex2D(_Layer7, worldXZ * _Layer7Tiling);

            fixed4 finalColor =
                layer0 * control0.r +
                layer1 * control0.g +
                layer2 * control0.b +
                layer3 * control0.a +
                layer4 * control1.r +
                layer5 * control1.g +
                layer6 * control1.b +
                layer7 * control1.a;

            o.Albedo = finalColor.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Glossiness;
            o.Alpha = 1;
        }
        ENDCG
    }

    FallBack "Diffuse"
}