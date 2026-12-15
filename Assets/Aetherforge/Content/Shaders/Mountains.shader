// Distant ranges: photographed rock on the slopes, forest on the gentle low ground and snow on the high flats,
// projected from three axes so that no texture stretches on the cliffs. The air between the valley and the
// ranges takes the colour of the fog of the hour, so that they recede at noon and sink into the night.
Shader "Aetherforge/Mountains"
{
    Properties
    {
        _BaseMap("Noise", 2D) = "gray" {}
        [NoScaleOffset] _RockMap("Rock albedo", 2D) = "gray" {}
        [NoScaleOffset][Normal] _RockNormal("Rock normal", 2D) = "bump" {}
        _RockScale("Rock tile (m)", Float) = 24
        _RockColor("Rock tint", Color) = (0.82,0.80,0.78,1)
        _ForestColor("Forest", Color) = (0.07,0.11,0.07,1)
        _SnowColor("Snow", Color) = (0.86,0.88,0.92,1)
        _HazeColor("Haze (unused: the fog colour is used)", Color) = (0.55,0.7,0.85,1)
        _HazeStart("Haze start", Float) = 120
        _HazeEnd("Haze end", Float) = 1400
        _HazeMax("Haze maximum", Range(0,1)) = 0.8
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
            TEXTURE2D(_RockMap); SAMPLER(sampler_RockMap);
            TEXTURE2D(_RockNormal); SAMPLER(sampler_RockNormal);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _RockColor, _ForestColor, _SnowColor, _HazeColor;
                float _HazeStart, _HazeEnd, _ValleyMist, _RockScale;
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

            // Three planar projections of the rock scan, blended by the surface normal (normals in world space).
            void Triplanar(float3 p, half3 n, out half3 albedo, out half3 normal)
            {
                half3 w = pow(abs(n), 4);
                w /= dot(w, 1);
                float s = 1.0 / _RockScale;
                half3 ax = SAMPLE_TEXTURE2D(_RockMap, sampler_RockMap, p.zy * s).rgb;
                half3 ay = SAMPLE_TEXTURE2D(_RockMap, sampler_RockMap, p.xz * s).rgb;
                half3 az = SAMPLE_TEXTURE2D(_RockMap, sampler_RockMap, p.xy * s).rgb;
                albedo = ax * w.x + ay * w.y + az * w.z;
                half3 tx = UnpackNormal(SAMPLE_TEXTURE2D(_RockNormal, sampler_RockNormal, p.zy * s));
                half3 ty = UnpackNormal(SAMPLE_TEXTURE2D(_RockNormal, sampler_RockNormal, p.xz * s));
                half3 tz = UnpackNormal(SAMPLE_TEXTURE2D(_RockNormal, sampler_RockNormal, p.xy * s));
                // Whiteout blend of the tangent normals onto each axis.
                half3 nx = half3(tx.xy + n.zy, abs(tx.z) * n.x).zyx;
                half3 ny = half3(ty.xy + n.xz, abs(ty.z) * n.y).xzy;
                half3 nz = half3(tz.xy + n.xy, abs(tz.z) * n.z);
                normal = normalize(nx * w.x + ny * w.y + nz * w.z);
            }

            half4 Fragment(V i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                float3 p = i.positionWS;
                half large = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p.xz * 0.0021).r;
                half fine = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p.xz * 0.019).g;

                half3 rock, bumped;
                Triplanar(p, n, rock, bumped);
                // Strata: bands of slightly different stone that follow the height.
                half strata = sin(p.y * 0.21 + large * 6.0) * 0.5 + 0.5;
                half3 c = rock * _RockColor.rgb * lerp(0.78, 1.08, strata);

                half flat = n.y;
                half forest = smoothstep(0.30, 0.70, i.color.g + (large - 0.5) * 0.7) * smoothstep(0.55, 0.8, flat);
                half3 trees = _ForestColor.rgb * lerp(0.55, 1.35, fine) * lerp(0.8, 1.15, large);
                c = lerp(c, trees, forest);
                half snow = smoothstep(0.30, 0.55, i.color.r + (large - 0.5) * 0.6) * smoothstep(0.45, 0.75, flat + (fine - 0.5) * 0.3);
                c = lerp(c, _SnowColor.rgb, snow);
                half3 shading = normalize(lerp(bumped, n, saturate(forest + snow * 0.6)));

                Light sun = GetMainLight();
                half wrap = saturate(dot(shading, sun.direction));
                half3 ambient = SampleSH(shading) * lerp(0.75, 1.0, flat);
                half3 lit = c * (sun.color * wrap + ambient);

                // Aerial perspective in the colour of the hour's fog; low valleys keep a little mist.
                float dist = distance(p.xz, _WorldSpaceCameraPos.xz);
                half haze = 1 - exp(-max(dist - _HazeStart, 0) / (_HazeEnd - _HazeStart) * 1.6);
                haze = max(haze, 0.6 * saturate(1 - p.y / _ValleyMist)) * _HazeMax;
                return half4(lerp(lit, unity_FogColor.rgb, haze) * GetPreExposureMultiplier(), 1);
            }
            ENDHLSL
        }
    }
}
