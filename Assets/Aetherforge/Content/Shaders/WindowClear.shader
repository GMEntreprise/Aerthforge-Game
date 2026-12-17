// 3.1D: the ground-floor windows of the houses look into their real, furnished rooms and their real lamps
// (WorldBuilder.Interior). The fake room of Aetherforge/Window behind them contradicted the lit room seen through the
// open door (capture of 18:25). Here the glass only adds its tint, the sky's reflection at grazing angles and the
// waviness of blown glass; what is behind it is the scene itself.
Shader "Aetherforge/WindowClear"
{
    Properties
    {
        _GlassColor("Glass tint", Color) = (0.55,0.62,0.58,1)
        _Opacity("Opacity facing", Range(0,1)) = 0.12
        [NoScaleOffset] _NoiseMap("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _FOG_ANALYTIC _FOG_VOLUMETRIC
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _GlassColor;
                half _Opacity;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float fog : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };

            V Vertex(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                V o;
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Fragment(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 n = normalize(i.normalWS);
                n = dot(n, view) < 0 ? -n : n;
                half2 wobble = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, i.positionWS.xy * 1.7 + i.positionWS.zy * 1.3).rg - 0.5;
                n = normalize(n + half3(wobble.x, wobble.y, -wobble.x) * 0.12);
                half fresnel = 0.04 + 0.96 * pow(1 - saturate(dot(n, view)), 5);
                half3 sky = SampleSH(reflect(-view, n));
                Light sun = GetMainLight();
                half glint = pow(saturate(dot(n, normalize(sun.direction + view))), 300) * 3;
                half3 color = _GlassColor.rgb * SampleSH(n) * 0.3 + sky + sun.color * glint;
                half alpha = saturate(lerp(_Opacity, 1, fresnel * 0.85) + glint);
                return half4(MixFog(color, i.fog) * GetPreExposureMultiplier(), alpha);
            }
            ENDHLSL
        }
    }
}
