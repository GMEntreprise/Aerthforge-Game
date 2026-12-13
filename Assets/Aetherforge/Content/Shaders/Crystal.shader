// Aether: deep blue body, cyan edges, slow golden inner veins.
Shader "Aetherforge/Crystal"
{
    Properties
    {
        _NearFade ("Fade distance near the camera", Float) = 0
        _DeepColor("Deep", Color) = (0.03,0.12,0.42,1)
        _EdgeColor("Edge", Color) = (0.35,0.85,1,1)
        _VeinColor("Vein", Color) = (1,0.72,0.30,1)
        [NoScaleOffset] _NoiseMap("Noise", 2D) = "gray" {}
        _Glow("Glow", Range(0,6)) = 1.6
        _Pulse("Pulse amount", Range(0,1)) = 0.25
        _PulseSpeed("Pulse speed", Float) = 1.4
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
        CBUFFER_START(UnityPerMaterial)
            float _NearFade;
            half4 _DeepColor, _EdgeColor, _VeinColor;
            half _Glow, _Pulse;
            float _PulseSpeed;
        CBUFFER_END
        float3 DisplaceWS(float3 positionWS, float3 positionOS, float2 uv, half4 color) { return positionWS; }
        void ClipSurface(float2 uv) {}
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex LitVertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ _EXPOSURE
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "AetherforgeLit.hlsl"
            half4 Fragment(Varyings input) : SV_Target
            {
                half3 n = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half edge = pow(1 - saturate(dot(n, view)), 2.2);
                // Parallax-shifted noise suggests material inside the shard.
                float3 inside = input.positionWS - view * 0.08;
                half vein = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, inside.xy * 1.6 + inside.z + _Time.y * 0.012).r;
                half gold = smoothstep(0.035, 0.0, abs(vein - 0.5));
                half pulse = 1 + sin(_Time.y * _PulseSpeed) * _Pulse;
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = _DeepColor.rgb;
                surface.smoothness = 0.88;
                surface.occlusion = 1;
                surface.alpha = 1;
                surface.emission = (lerp(_DeepColor.rgb * 0.9, _EdgeColor.rgb, saturate(edge + saturate(input.heightOS) * 0.35)) * 0.7 + _VeinColor.rgb * gold * 0.55) * _Glow * pulse;
                return ShadeLit(BuildInputData(input, n), surface, input.positionCS);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Back
            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_instancing
            #include "AetherforgeLit.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull Back
            HLSLPROGRAM
            #pragma vertex LitVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_instancing
            #include "AetherforgeLit.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex LitVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #include "AetherforgeLit.hlsl"
            ENDHLSL
        }
    }
}
