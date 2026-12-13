// Shallow stylised stream. UV.x spans the width, UV.y follows the current in metres.
Shader "Aetherforge/Water"
{
    Properties
    {
        _ShallowColor("Shallow", Color) = (0.35,0.68,0.66,1)
        _DeepColor("Deep", Color) = (0.06,0.24,0.34,1)
        _FoamColor("Foam", Color) = (0.95,0.97,0.94,1)
        [Normal] _NormalMap("Ripples", 2D) = "bump" {}
        [NoScaleOffset] _NoiseMap("Noise", 2D) = "gray" {}
        _Depth("Depth for full colour", Float) = 0.7
        _Flow("Flow speed", Float) = 0.35
        _Ripple("Ripple strength", Range(0,1)) = 0.35
        _Foam("Shore foam width", Float) = 0.14
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _NormalMap_ST;
                half4 _ShallowColor, _DeepColor, _FoamColor;
                float _Depth, _Flow, _Foam;
                half _Ripple;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float2 uv : TEXCOORD1; };
            V Vertex(A i)
            {
                V o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = i.uv;
                return o;
            }
            half4 Fragment(V i) : SV_Target
            {
                float2 flow = i.uv - float2(0, _Time.y * _Flow);
                half3 a = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, flow * float2(0.30, 0.22)));
                half3 b = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, flow.yx * 0.41 + float2(_Time.y * 0.04, 0.3)));
                half2 ripple = (a.xy + b.xy) * _Ripple;
                half3 n = normalize(half3(ripple.x, 1, ripple.y));

                float2 screen = GetNormalizedScreenSpaceUV(i.positionCS);
                float behind = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams) - i.positionCS.w;
                half depth = 1 - exp(-max(behind, 0) / _Depth);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half fresnel = 0.03 + 0.97 * pow(1 - saturate(dot(n, view)), 5);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 light = sun.color * sun.shadowAttenuation * saturate(sun.direction.y) + SampleSH(half3(0, 1, 0));
                half3 color = lerp(_ShallowColor.rgb, _DeepColor.rgb, depth) * light;
                half3 sky = GlossyEnvironmentReflection(reflect(-view, n), 0.08, 1);
                color = lerp(color, sky, fresnel * 0.8);
                half glint = pow(saturate(dot(n, normalize(sun.direction + view))), 420);
                color += sun.color * sun.shadowAttenuation * glint * 1.6;

                half noise = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, flow * float2(0.5, 0.35)).b;
                half streak = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, flow * float2(0.9, 0.12) + 0.4).g;
                half foam = smoothstep(0.45, 0.6, (1 - saturate(behind / _Foam)) * 0.75 + noise * 0.35);
                foam = saturate(foam + smoothstep(0.66, 0.74, streak) * 0.35);
                color = lerp(color, _FoamColor.rgb * light, foam * 0.75);
                half alpha = saturate(max(lerp(0.35, 0.94, depth), max(fresnel, foam))) * saturate(behind * 25);
                return half4(BlendDistanceFog(color, i.positionCS) * GetPreExposureMultiplier(), alpha);
            }
            ENDHLSL
        }
    }
}
