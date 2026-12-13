// Alpha-tested vegetation and cloth. All motion happens on the GPU.
Shader "Aetherforge/Foliage"
{
    Properties
    {
        _NearFade ("Fade distance near the camera", Float) = 0
        [MainTexture] _BaseMap("Base", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _TipColor("Tip tint", Color) = (1,1,1,1)
        _TipHeight("Tip height (object)", Float) = 1
        _Cutoff("Alpha cutoff", Range(0,1)) = 0.4
        _Translucency("Translucency", Range(0,1)) = 0.5
        _UpNormal("Bend normals up", Range(0,1)) = 0.5
        _Sway("Sway distance", Range(0,1)) = 0.1
        _SwaySpeed("Sway speed", Range(0,5)) = 1.3
        _Flutter("Flutter distance", Range(0,0.2)) = 0.02
        _SwayHeight("Height for full sway (object)", Float) = 1
        _HangsDown("Hangs from the top", Range(0,1)) = 0
        _Variation("World variation", Range(0,0.6)) = 0.2
        [NoScaleOffset] _NoiseMap("World noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
        CBUFFER_START(UnityPerMaterial)
            float _NearFade;
            float4 _BaseMap_ST;
            half4 _BaseColor, _TipColor;
            float _TipHeight, _SwayHeight;
            half _Cutoff, _Translucency, _UpNormal, _Sway, _SwaySpeed, _Flutter, _HangsDown, _Variation;
        CBUFFER_END

        float3 DisplaceWS(float3 positionWS, float3 positionOS, float2 uv, half4 color)
        {
            float h = saturate((_HangsDown > 0.5 ? -positionOS.y : positionOS.y) / max(_SwayHeight, 0.01));
            float bend = h * h;
            float3 origin = TransformObjectToWorld(float3(0, 0, 0));
            float t = _Time.y * _SwaySpeed;
            // Gusts travel across the valley along the wind direction.
            float gust = sin(dot(origin.xz, float2(0.16, 0.11)) - t * 0.9) * 0.5 + 0.5;
            float wave = sin(t * 1.7 + origin.x * 0.7 + origin.z * 0.9) * 0.45 + gust;
            float ripple = sin(t * 5.3 + dot(positionWS, float3(2.1, 1.7, 2.6)));
            positionWS.xz += float2(0.83, 0.55) * wave * _Sway * bend;
            positionWS += float3(ripple, ripple * 0.6, -ripple) * _Flutter * h;
            positionWS.y -= wave * _Sway * bend * 0.25;
            return positionWS;
        }

        half4 SampleFoliage(float2 uv)
        {
            return SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, TRANSFORM_TEX(uv, _BaseMap));
        }
        void ClipSurface(float2 uv) { clip(SampleFoliage(uv).a - _Cutoff); }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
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

            half4 Fragment(Varyings input, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half4 base = SampleFoliage(input.uv);
                clip(base.a - _Cutoff);
                FadeNearCamera(input.positionCS);
                half tip = saturate(abs(input.heightOS) / max(_TipHeight, 0.01));
                half3 albedo = base.rgb * lerp(_BaseColor.rgb, _TipColor.rgb, tip);
                half3 broad = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, input.positionWS.xz * 0.035).rgb;
                albedo *= 1 + (broad - 0.5) * 2 * _Variation * half3(1.2, 0.9, 0.6);

                half3 normal = normalize(input.normalWS) * (front ? 1 : -1);
                normal = normalize(lerp(normal, half3(0, 1, 0), _UpNormal));
                InputData data = BuildInputData(input, normal);
                SurfaceData surface = (SurfaceData)0;
                surface.albedo = albedo;
                surface.smoothness = 0.08;
                surface.occlusion = lerp(0.55, 1, tip);
                surface.alpha = 1;

                Light sun = GetMainLight(data.shadowCoord);
                half through = saturate(dot(-sun.direction, data.viewDirectionWS) * 0.5 + 0.5);
                surface.emission = albedo * sun.color * sun.shadowAttenuation * _Translucency * (0.12 + 0.5 * through * through * through);
                return ShadeLit(data, surface, input.positionCS);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            Cull Off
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
            Cull Off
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
            Cull Off
            HLSLPROGRAM
            #pragma vertex LitVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #include "AetherforgeLit.hlsl"
            ENDHLSL
        }
    }
}
