// Old window glass (phase 2.8): dark panes that reflect the sky of the hour at grazing angles, with the slight
// waviness of blown glass, and the warm light of the room behind them once night falls (_AetherNight, written by
// WorldAtmosphere from the clock).
Shader "Aetherforge/Window"
{
    Properties
    {
        _GlassColor("Glass", Color) = (0.035,0.04,0.042,1)
        _RoomColor("Room light at night", Color) = (1.0,0.62,0.30,1)
        _RoomIntensity("Room light intensity", Float) = 1.6
        [NoScaleOffset] _NoiseMap("Noise", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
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
                half4 _GlassColor, _RoomColor;
                half _RoomIntensity;
            CBUFFER_END
            half _AetherNight;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 originWS : TEXCOORD2; float fog : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };

            V Vertex(A i)
            {
                UNITY_SETUP_INSTANCE_ID(i);
                V o;
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.originWS = TransformObjectToWorld(float3(0, 0, 0));
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 Fragment(V i) : SV_Target
            {
                // Per-instance data (ambient light probes) must be set up here too, or the panes read another's.
                UNITY_SETUP_INSTANCE_ID(i);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 n = normalize(i.normalWS);
                // Some window meshes face into the house: the pane is seen from whichever side the camera is on.
                n = dot(n, view) < 0 ? -n : n;
                // Blown glass is never flat: the reflection wobbles a little across each pane.
                half2 wobble = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, i.positionWS.xy * 1.7 + i.positionWS.zy * 1.3).rg - 0.5;
                n = normalize(n + half3(wobble.x, wobble.y, -wobble.x) * 0.12);
                half fresnel = 0.04 + 0.96 * pow(1 - saturate(dot(n, view)), 5);
                half3 sky = SampleSH(reflect(-view, n));
                Light sun = GetMainLight();
                half glint = pow(saturate(dot(n, normalize(sun.direction + view))), 300) * 3;
                half3 color = _GlassColor.rgb * (SampleSH(n) + sun.color * 0.1) + sky * fresnel * 0.9 + sun.color * glint;
                // Each window gets its own lamp: some rooms brighter, a few dark.
                half lamp = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, i.originWS.xz * 0.37).b;
                half room = _AetherNight * smoothstep(0.2, 0.35, lamp) * lerp(0.7, 1.2, lamp);
                color += _RoomColor.rgb * _RoomIntensity * room * (1 - fresnel);
                return half4(MixFog(color, i.fog) * GetPreExposureMultiplier(), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
