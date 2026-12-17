// Old window glass (phase 2.8): dark panes that reflect the sky of the hour at grazing angles, with the slight
// waviness of blown glass, and the warm light of the room behind them once night falls (_AetherNight, written by
// WorldAtmosphere from the clock).
// 3.1D: the room is no longer a flat orange fill. Each pane shows a room in perspective (interior mapping): back
// wall, side walls, floor and ceiling, lit by a lamp that falls off with distance, dark by day, only some rooms lit.
Shader "Aetherforge/Window"
{
    Properties
    {
        _GlassColor("Glass", Color) = (0.035,0.04,0.042,1)
        _RoomColor("Room light at night", Color) = (1.0,0.62,0.30,1)
        _RoomIntensity("Room light intensity", Float) = 1.6
        _RoomDepth("Room depth (m)", Float) = 3.2
        _RoomWidth("Room width (m)", Float) = 3.0
        _StoreyHeight("Storey height (m)", Float) = 2.9
        _LitShare("Share of lit rooms at night", Range(0,1)) = 0.6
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
                half _RoomIntensity, _RoomDepth, _RoomWidth, _StoreyHeight, _LitShare;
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

            // The room behind a pane, in the pane's own frame: x along the facade, y up, z out of the house.
            half3 Room(float3 positionWS, float3 originWS, half3 normalWS, half3 view)
            {
                half3 n = dot(normalWS, view) < 0 ? -normalWS : normalWS;
                float3 t = normalize(cross(float3(0, 1, 0), n));
                float3 rel = positionWS - originWS;
                // The window's pivot stands on its storey's floor (pane 1.02 to 2.74 m above it): one room per
                // window, centred on it, so no floor or wall line ever crosses a pane.
                float3 p = float3(dot(rel, t) + _RoomWidth * 0.5, rel.y, 0);
                float3 d = -view;
                d = float3(dot(d, t), d.y, dot(d, n));
                d.z = min(d.z, -1e-3);
                float3 cell = float3(0, 0, 0);
                float tx = ((d.x > 0 ? cell.x + _RoomWidth : cell.x) - p.x) / (abs(d.x) < 1e-4 ? 1e-4 : d.x);
                float ty = ((d.y > 0 ? cell.y + _StoreyHeight : cell.y) - p.y) / (abs(d.y) < 1e-4 ? 1e-4 : d.y);
                float tz = -_RoomDepth / d.z;
                tx = tx > 0 ? tx : 1e4; ty = ty > 0 ? ty : 1e4;
                float tHit = min(tx, min(ty, tz));
                float3 hit = p + d * tHit;
                float2 uv = float2((hit.x - cell.x) / _RoomWidth, (hit.y - cell.y) / _StoreyHeight);
                float depth = saturate(-hit.z / _RoomDepth);

                // Surfaces: limewashed walls, a dark plank floor, a beamed ceiling.
                half3 wall = half3(0.62, 0.55, 0.46);
                half3 surface = wall * 0.85;
                if (tHit == ty) surface = d.y < 0 ? half3(0.22, 0.15, 0.10) * (0.85 + 0.15 * step(0.5, frac(hit.x * 3.0))) : half3(0.30, 0.24, 0.18) * (0.7 + 0.3 * step(0.18, frac(-hit.z * 1.4)));
                else if (tHit == tz) surface = wall * (0.92 + 0.08 * step(0.55, uv.y)) * (uv.y < 0.08 ? 0.45 : 1.0);
                else surface = wall * 0.72;

                // One lamp near the back of the room; light falls off with distance, corners stay dark.
                half seed = SAMPLE_TEXTURE2D(_NoiseMap, sampler_NoiseMap, originWS.xz * 0.37 + cell.xy * 0.11).b;
                float3 lampPos = float3(cell.x + _RoomWidth * lerp(0.3, 0.7, seed), cell.y + _StoreyHeight * 0.55, -_RoomDepth * 0.65);
                float dist = distance(hit, lampPos);
                // Peaks below 1 so the room keeps its shapes instead of saturating into one orange fill (18:25).
                half falloff = 1.0 / (1.0 + dist * dist * 1.8);
                half lit = _AetherNight * step(seed, _LitShare) * lerp(0.7, 1.1, frac(seed * 7.3));
                half3 lamp = _RoomColor.rgb * _RoomIntensity * 0.75 * falloff * lit;
                // By day, only what the sky lets in through the window: the front of the room reads, the back is dim.
                half3 daylight = SampleSH(half3(0, 1, 0)) * 0.22 * (1 - depth * 0.7);
                return surface * (lamp + daylight) * lerp(1.0, 0.75, depth);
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
                color += Room(i.positionWS, i.originWS, normalize(i.normalWS), view) * (1 - fresnel);
                return half4(MixFog(color, i.fog) * GetPreExposureMultiplier(), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
