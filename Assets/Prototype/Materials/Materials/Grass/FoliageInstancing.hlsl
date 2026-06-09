#ifndef FOLIAGE_INSTANCING_INCLUDED
#define FOLIAGE_INSTANCING_INCLUDED

StructuredBuffer<float4x4> _FoliageTransforms;

void GetInstancedTransform_float(float3 objectSpacePos, float3 objectSpaceNormal, uint instanceID, out float3 outLocalPos, out float3 outLocalNormal, out float3 outAbsoluteWorldPos)
{
    #ifndef SHADERGRAPH_PREVIEW
        // 1. Grab the raw matrix from our C# Compute Buffer
        float4x4 transformMatrix = _FoliageTransforms[instanceID];

        // 2. Calculate the TRUE, absolute world position of the grass blade.
        // We output this directly so you can use it for your Splatmap UV math!
        outAbsoluteWorldPos = mul(transformMatrix, float4(objectSpacePos, 1.0)).xyz;
        
        // Calculate world normal
        float3 absoluteWorldNormal = normalize(mul((float3x3)transformMatrix, objectSpaceNormal));

        // 3. URP Camera-Relative Safety Check. 
        // This permanently prevents the "jumping around when looking" bug.
        #if defined(SHADEROPTIONS_CAMERA_RELATIVE_RENDERING)
            float3 renderPos = outAbsoluteWorldPos - _WorldSpaceCameraPos.xyz;
        #else
            float3 renderPos = outAbsoluteWorldPos;
        #endif

        // 4. Convert safely back to Object Space for the Master Stack.
        // This prevents the "flying into the sky" transposition trap.
        outLocalPos = mul(GetWorldToObjectMatrix(), float4(renderPos, 1.0)).xyz;
        outLocalNormal = mul((float3x3)GetWorldToObjectMatrix(), absoluteWorldNormal);
    #else
        // Editor preview fallback so the Material Inspector doesn't crash D3D12
        outLocalPos = objectSpacePos;
        outLocalNormal = objectSpaceNormal;
        outAbsoluteWorldPos = mul(UNITY_MATRIX_M, float4(objectSpacePos, 1.0)).xyz;
    #endif
}

#endif