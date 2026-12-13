#ifndef AETHERFORGE_LIT_INCLUDED
#define AETHERFORGE_LIT_INCLUDED
// Shared vertex, shadow and depth stages. A shader defines, before including this file:
//   float3 DisplaceWS(float3 positionWS, float3 positionOS, float2 uv, half4 color)
//   void   ClipSurface(float2 uv)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 tangentOS  : TANGENT;
    float2 uv         : TEXCOORD0;
    half4  color      : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float2 uv         : TEXCOORD0;
    float3 positionWS : TEXCOORD1;
    float3 normalWS   : TEXCOORD2;
    half4  tangentWS  : TEXCOORD3;
    half4  color      : TEXCOORD4;
    float  heightOS   : TEXCOORD5;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

Varyings LitVertex(Attributes input)
{
    Varyings output = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_TRANSFER_INSTANCE_ID(input, output);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    VertexNormalInputs normals = GetVertexNormalInputs(input.normalOS, input.tangentOS);
    float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
    output.positionWS = DisplaceWS(positionWS, input.positionOS.xyz, input.uv, input.color);
    output.positionCS = TransformWorldToHClip(output.positionWS);
    output.normalWS = normals.normalWS;
    output.tangentWS = half4(normals.tangentWS, input.tangentOS.w * GetOddNegativeScale());
    output.uv = input.uv;
    output.color = input.color;
    output.heightOS = input.positionOS.y;
    return output;
}

InputData BuildInputData(Varyings input, half3 normalWS)
{
    InputData data = (InputData)0;
    data.positionWS = input.positionWS;
    data.positionCS = input.positionCS;
    data.normalWS = normalize(normalWS);
    data.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    data.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
    data.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
    data.bakedGI = SampleSH(data.normalWS);
    data.shadowMask = half4(1, 1, 1, 1);
    data.preExposureMultiplier = GetPreExposureMultiplier();
    return data;
}

half3 NormalFromMap(Varyings input, half3 normalTS)
{
    float3 bitangent = input.tangentWS.w * cross(input.normalWS, input.tangentWS.xyz);
    return TransformTangentToWorld(normalTS, half3x3(input.tangentWS.xyz, bitangent, input.normalWS));
}

half4 ShadeLit(InputData data, SurfaceData surface, float4 positionCS)
{
    half4 color = UniversalFragmentPBR(data, surface);
    color.rgb = BlendDistanceFog(color.rgb, positionCS);
    return half4(color.rgb * data.preExposureMultiplier, surface.alpha);
}

float3 _LightDirection;

Varyings ShadowVertex(Attributes input)
{
    Varyings output = LitVertex(input);
    output.positionCS = TransformWorldToHClip(ApplyShadowBias(output.positionWS, output.normalWS, _LightDirection));
    output.positionCS = ApplyShadowClamping(output.positionCS);
    return output;
}

half4 ShadowFragment(Varyings input) : SV_Target
{
    ClipSurface(input.uv);
    return 0;
}

/// Dissolves surfaces that come between the lens and the player. Never applied to shadows.
void FadeNearCamera(float4 positionCS)
{
    if (_NearFade <= 0) return;
    clip(saturate(positionCS.w / _NearFade * 2 - 1) - InterleavedGradientNoise(positionCS.xy, 0) - 0.001);
}

half4 DepthOnlyFragment(Varyings input) : SV_Target
{
    ClipSurface(input.uv);
    FadeNearCamera(input.positionCS);
    return input.positionCS.z;
}

half4 DepthNormalsFragment(Varyings input, bool front : SV_IsFrontFace) : SV_Target
{
    ClipSurface(input.uv);
    FadeNearCamera(input.positionCS);
    float3 normal = normalize(input.normalWS) * (front ? 1 : -1);
    return half4(PackNormalWSToTexture(normal), 0);
}
#endif
