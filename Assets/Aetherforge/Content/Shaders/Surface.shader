// Opaque surfaces: architecture, props, rocks and characters.
Shader "Aetherforge/Surface"
{
    Properties
    {
        _NearFade ("Fade distance near the camera", Float) = 0
        [MainTexture] _BaseMap("Base", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [Normal] _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Range(0,2)) = 1
        [NoScaleOffset] _OrmMap("Occlusion Roughness Metallic", 2D) = "white" {}
        _Roughness("Roughness scale", Range(0,1)) = 0.9
        _Metallic("Metallic scale", Range(0,1)) = 0
        _Occlusion("Occlusion strength", Range(0,1)) = 1
        _VertexTint("Vertex colour", Range(0,1)) = 0
        [NoScaleOffset] _NoiseMap("World noise", 2D) = "gray" {}
        _Variation("World variation", Range(0,0.5)) = 0.12
        _MossColor("Moss", Color) = (0.2,0.3,0.1,1)
        _Moss("Moss amount", Range(0,1)) = 0
        _Rim("Character rim light", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_OrmMap); SAMPLER(sampler_OrmMap);
        TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
        CBUFFER_START(UnityPerMaterial)
            float _NearFade;
            float4 _BaseMap_ST;
            half4 _BaseColor, _MossColor;
            half _BumpScale, _Roughness, _Metallic, _Occlusion, _VertexTint, _Variation, _Moss, _Rim;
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
                UNITY_SETUP_INSTANCE_ID(input);
                FadeNearCamera(input.positionCS);
                float2 uv = TRANSFORM_TEX(input.uv, _BaseMap);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb;
                albedo *= lerp(half3(1, 1, 1), input.color.rgb, _VertexTint);
                half3 orm = SAMPLE_TEXTURE2D(_OrmMap, sampler_OrmMap, uv).rgb;
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
                half3 normalWS = NormalFromMap(input, normalTS);

                // Large world-space variation hides repeated modules and tiles.
                float3 p = input.positionWS * 0.11;
                half3 broad = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, p.xz + p.y * 0.7).rgb;
                albedo *= 1 + (broad.r - 0.5) * 2 * _Variation;
                half moss = smoothstep(0.45, 0.75, normalWS.y * 0.5 + broad.g * 0.75) * _Moss;
                albedo = lerp(albedo, _MossColor.rgb * (0.7 + broad.b * 0.6), moss);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = orm.b * _Metallic * (1 - moss);
                surface.smoothness = 1 - saturate(lerp(orm.g * _Roughness, 0.95, moss));
                surface.occlusion = lerp(1, orm.r, _Occlusion);
                surface.normalTS = normalTS;
                surface.alpha = 1;
                InputData data = BuildInputData(input, normalWS);
                half rim = pow(1 - saturate(dot(data.normalWS, data.viewDirectionWS)), 3) * _Rim;
                surface.emission = rim * albedo * (SampleSH(data.normalWS) + 0.25);
                return ShadeLit(data, surface, input.positionCS);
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
            #pragma fragment DepthOnlyFragment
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
