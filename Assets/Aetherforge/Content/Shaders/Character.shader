// Skin, hair, eyes and clothes. One texture set serves every colour through masked tints.
Shader "Aetherforge/Character"
{
    Properties
    {
        [HideInInspector] _NearFade ("Fade distance near the camera", Float) = 0
        [MainTexture] _BaseMap("Base", 2D) = "white" {}
        [NoScaleOffset] _MaskMap("Tint mask (R primary, G secondary)", 2D) = "black" {}
        [NoScaleOffset] _MarkMap("Skin marks", 2D) = "black" {}
        [Normal][NoScaleOffset] _BumpMap("Normal", 2D) = "bump" {}
        [NoScaleOffset] _OrmMap("Occlusion Roughness Metallic", 2D) = "white" {}
        // Linear multipliers, set as vectors because neutral textures need values above one.
        _Tint("Tint", Vector) = (1,1,1,1)
        _PrimaryTint("Primary tint", Vector) = (1,1,1,1)
        _SecondaryTint("Secondary tint", Vector) = (1,1,1,1)
        _MarkWeights("Mark weights", Vector) = (0,0,0,0)
        _MarkTint("Mark tint", Vector) = (0.3,0.12,0.07,1)
        _BumpScale("Normal strength", Range(0,2)) = 1
        _Roughness("Roughness scale", Range(0,1)) = 0.9
        _Metallic("Metallic scale", Range(0,1)) = 0
        _Occlusion("Occlusion strength", Range(0,1)) = 1
        _Rim("Rim light", Range(0,1)) = 0.5
        _Scatter("Light carried through", Range(0,1)) = 0
        _Sheen("Strand highlight", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_MaskMap); TEXTURE2D(_MarkMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        TEXTURE2D(_OrmMap); SAMPLER(sampler_OrmMap);
        CBUFFER_START(UnityPerMaterial)
            float _NearFade;
            float4 _BaseMap_ST;
            half4 _Tint, _PrimaryTint, _SecondaryTint, _MarkWeights, _MarkTint;
            half _BumpScale, _Roughness, _Metallic, _Occlusion, _Rim, _Scatter, _Sheen;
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
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "AetherforgeLit.hlsl"

            half4 Fragment(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                input.normalWS *= front ? 1 : -1;
                float2 uv = input.uv;
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _Tint.rgb;
                half2 mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_BaseMap, uv).rg;
                albedo *= lerp(half3(1, 1, 1), _PrimaryTint.rgb, mask.r) * lerp(half3(1, 1, 1), _SecondaryTint.rgb, mask.g);
                half mark = saturate(dot(SAMPLE_TEXTURE2D(_MarkMap, sampler_BaseMap, uv), _MarkWeights));
                albedo = saturate(lerp(albedo, _MarkTint.rgb, mark));

                half3 orm = SAMPLE_TEXTURE2D(_OrmMap, sampler_OrmMap, uv).rgb;
                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv), _BumpScale);
                half3 normalWS = NormalFromMap(input, normalTS);

                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.metallic = orm.b * _Metallic;
                surface.smoothness = 1 - saturate(orm.g * _Roughness);
                surface.occlusion = lerp(1, orm.r, _Occlusion);
                surface.normalTS = normalTS;
                surface.alpha = 1;
                InputData data = BuildInputData(input, normalWS);

                half3 ambient = SampleSH(data.normalWS) + 0.25;
                half rim = pow(1 - saturate(dot(data.normalWS, data.viewDirectionWS)), 3) * _Rim;
                Light sun = GetMainLight(data.shadowCoord);
                half facing = dot(data.normalWS, sun.direction);
                // Skin lets a little warm light past the shadow edge; hair catches a soft band along the strands.
                half scatter = saturate(facing * 0.5 + 0.5) * saturate(0.6 - facing) * _Scatter;
                half3 strand = normalize(cross(data.normalWS, half3(0.2, 0, 1)));
                half band = pow(saturate(1 - abs(dot(normalize(sun.direction + data.viewDirectionWS), strand))), 12) * _Sheen * saturate(facing + 0.3);
                half3 light = sun.color * sun.shadowAttenuation;
                surface.emission = rim * albedo * ambient + scatter * albedo * half3(1, 0.42, 0.28) * light * 0.35 + band * (albedo + 0.03) * light * 0.5;
                return ShadeLit(data, surface, input.positionCS);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #include "AetherforgeLit.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex LitVertex
            #pragma fragment DepthOnlyFragment
            #include "AetherforgeLit.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex LitVertex
            #pragma fragment DepthNormalsFragment
            #include "AetherforgeLit.hlsl"
            ENDHLSL
        }
    }
}
