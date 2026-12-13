// Late-afternoon sky with painted drifting clouds.
Shader "Aetherforge/Sky"
{
    Properties
    {
        _ZenithColor("Zenith", Color) = (0.16,0.38,0.70,1)
        _MidColor("Middle", Color) = (0.42,0.68,0.88,1)
        _HorizonColor("Horizon", Color) = (0.98,0.86,0.68,1)
        _CloudLight("Cloud light", Color) = (1,0.95,0.86,1)
        _CloudShade("Cloud shade", Color) = (0.60,0.66,0.80,1)
        [NoScaleOffset] _NoiseMap("Noise", 2D) = "gray" {}
        _Coverage("Cloud coverage", Range(0,1)) = 0.5
        _Wind("Cloud speed", Float) = 0.003
        _Exposure("Exposure", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Background" "Queue" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor, _MidColor, _HorizonColor, _CloudLight, _CloudShade;
                half _Coverage, _Exposure;
                float _Wind;
            CBUFFER_END
            struct V { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };
            V Vertex(float4 positionOS : POSITION)
            {
                V o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.direction = positionOS.xyz;
                return o;
            }
            float Cloud(float2 p)
            {
                float3 a = SAMPLE_TEXTURE2D_LOD(_NoiseMap, sampler_NoiseMap, p, 0).rgb;
                float3 b = SAMPLE_TEXTURE2D_LOD(_NoiseMap, sampler_NoiseMap, p * 2.7 + 0.37, 0).rgb;
                return a.r * 0.62 + b.g * 0.25 + b.b * 0.13;
            }
            half4 Fragment(V i) : SV_Target
            {
                float3 d = normalize(i.direction);
                float3 sun = _MainLightPosition.xyz;
                float h = saturate(d.y);
                half toSun = saturate(dot(d, sun));
                half3 sky = lerp(_MidColor.rgb, _ZenithColor.rgb, smoothstep(0.12, 0.75, h));
                half3 horizon = lerp(_HorizonColor.rgb * half3(0.82, 0.92, 1.08), _HorizonColor.rgb, pow(saturate(dot(normalize(d.xz), normalize(sun.xz)) * 0.5 + 0.5), 2));
                sky = lerp(horizon, sky, smoothstep(-0.02, 0.24, d.y));
                sky += _MainLightColor.rgb * (pow(toSun, 1400) * 4 + pow(toSun, 24) * 0.10);
                if (d.y > 0.015)
                {
                    float2 p = d.xz / (d.y + 0.16) * 0.10 + _Time.y * _Wind;
                    float density = Cloud(p);
                    float cover = lerp(0.68, 0.40, _Coverage);
                    half mask = smoothstep(cover, cover + 0.09, density) * smoothstep(0.015, 0.14, d.y);
                    half shade = saturate((density - Cloud(p + normalize(sun.xz) * 0.016)) * 7 + 0.62);
                    half3 cloud = lerp(_CloudShade.rgb, _CloudLight.rgb, shade) * (1 + pow(toSun, 6) * 0.35);
                    sky = lerp(sky, cloud, mask * 0.88);
                }
                return half4(sky * _Exposure * GetPreExposureMultiplier(), 1);
            }
            ENDHLSL
        }
    }
}
