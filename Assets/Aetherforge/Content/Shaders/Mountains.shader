// Distant ranges: rock, forest and snow blended through vertex colours.
Shader "Aetherforge/Mountains"
{
    Properties
    {
        _BaseMap("Rock", 2D) = "gray" {}
        _RockColor("Rock", Color) = (0.42,0.46,0.55,1)
        _ForestColor("Forest", Color) = (0.12,0.24,0.20,1)
        _SnowColor("Snow", Color) = (0.9,0.93,1,1)
        _HazeColor("Haze", Color) = (0.55,0.7,0.85,1)
        _HazeStart("Haze start", Float) = 150
        _HazeEnd("Haze end", Float) = 1100
        _HazeMax("Haze maximum", Range(0,1)) = 0.85
        _ValleyMist("Valley mist height", Float) = 40
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+50" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _RockColor, _ForestColor, _SnowColor, _HazeColor;
                float _HazeStart, _HazeEnd, _ValleyMist;
                half _HazeMax;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half4 color : TEXCOORD2; };
            V Vertex(A i)
            {
                V o;
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color;
                return o;
            }
            half4 Fragment(V i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half detail = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.positionWS.xz * 0.012 + i.positionWS.y * 0.01).r;
                half grain = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.positionWS.zx * 0.05).g;
                half3 c = _RockColor.rgb * (0.65 + detail * 0.7);
                c = lerp(c, _ForestColor.rgb * (0.6 + grain * 0.9), smoothstep(0.35, 0.65, i.color.g + (detail - 0.5) * 0.6));
                c = lerp(c, _SnowColor.rgb, smoothstep(0.35, 0.6, i.color.r + (detail - 0.5) * 0.7));
                Light sun = GetMainLight();
                half3 lit = c * (sun.color * saturate(dot(n, sun.direction) * 0.85 + 0.15) + SampleSH(n));
                float dist = distance(i.positionWS.xz, _WorldSpaceCameraPos.xz);
                half haze = saturate((dist - _HazeStart) / (_HazeEnd - _HazeStart));
                haze = max(haze, 0.75 * saturate(1 - i.positionWS.y / _ValleyMist)) * _HazeMax;
                return half4(lerp(lit, _HazeColor.rgb, haze) * GetPreExposureMultiplier(), 1);
            }
            ENDHLSL
        }
    }
}
