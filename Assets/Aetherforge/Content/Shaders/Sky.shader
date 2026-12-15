// Physically based sky of the valley.
// Single scattering of sunlight and moonlight through a Rayleigh and Mie atmosphere (the method published by
// Nishita et al. 1993, written for this project), a layer of fractal clouds lit by the same light, the sun and
// moon discs and the stars. Dawn, noon, dusk and night colours come from the light's direction, not from a palette.
Shader "Aetherforge/Sky"
{
    Properties
    {
        [NoScaleOffset] _NoiseMap("Noise", 2D) = "gray" {}
        _Coverage("Cloud coverage", Range(0,1)) = 0.45
        _Wind("Cloud speed", Float) = 0.004
        _Exposure("Exposure", Range(0,4)) = 1
        _Turbidity("Haze", Range(0.5,4)) = 2.4
        // Kept for older callers; the sky colours are computed.
        _ZenithColor("Zenith (unused)", Color) = (0,0,0,1)
        _MidColor("Middle (unused)", Color) = (0,0,0,1)
        _HorizonColor("Horizon (unused)", Color) = (0,0,0,1)
        _CloudLight("Cloud light (unused)", Color) = (1,1,1,1)
        _CloudShade("Cloud shade (unused)", Color) = (1,1,1,1)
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

            TEXTURE2D(_NoiseMap); SAMPLER(sampler_NoiseMap);
            CBUFFER_START(UnityPerMaterial)
                half _Coverage, _Exposure, _Turbidity;
                float _Wind;
                half4 _ZenithColor, _MidColor, _HorizonColor, _CloudLight, _CloudShade;
            CBUFFER_END
            // Written by WorldAtmosphere from the world clock: true directions, also below the horizon.
            float4 _AetherSunDirection;   // xyz direction towards the sun, w intensity
            float4 _AetherMoonDirection;  // xyz direction towards the moon, w intensity

            static const float PlanetRadius = 6360e3;
            static const float AtmosphereRadius = 6420e3;
            static const float3 RayleighBeta = float3(5.8e-6, 13.5e-6, 33.1e-6);
            static const float MieBeta = 21e-6;
            static const float RayleighHeight = 7994;
            static const float MieHeight = 1200;
            static const float MieG = 0.76;
            // Ozone absorbs orange light: it keeps the twilight sky blue overhead. Follows the air's density here.
            static const float3 OzoneBeta = float3(1.9e-6, 5.4e-6, 0.25e-6);

            struct V { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };

            V Vertex(float4 positionOS : POSITION)
            {
                V o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.direction = positionOS.xyz;
                return o;
            }

            // Distance along the ray to the edge of the atmosphere, from a point inside it.
            float ExitDistance(float3 origin, float3 direction)
            {
                float b = dot(origin, direction);
                float c = dot(origin, origin) - AtmosphereRadius * AtmosphereRadius;
                return -b + sqrt(max(b * b - c, 0));
            }

            float2 Density(float3 p)
            {
                float height = max(length(p) - PlanetRadius, 0);
                return float2(exp(-height / RayleighHeight), exp(-height / MieHeight));
            }

            // Optical depth (Rayleigh, Mie) from a point to the light, or very large when the planet is in the way.
            float2 LightDepth(float3 p, float3 light)
            {
                float b = dot(p, light);
                float c = dot(p, p) - PlanetRadius * PlanetRadius;
                if (b < 0 && b * b - c > 0) return float2(1e9, 1e9);
                float span = ExitDistance(p, light) / 4;
                float2 depth = 0;
                for (int i = 0; i < 4; i++) depth += Density(p + light * span * (i + 0.5)) * span;
                return depth;
            }

            float3 Extinction(float2 depth) { return exp(-((RayleighBeta + OzoneBeta) * depth.x + MieBeta * _Turbidity * 1.1 * depth.y)); }

            // Light scattered towards the eye along the view ray, for one light source.
            float3 Scatter(float3 view, float3 light, float intensity, out float3 transmittance)
            {
                float3 origin = float3(0, PlanetRadius + 200, 0);
                // Below the horizon the ray is bent up a little: the valley floor hides the rest.
                float3 d = normalize(float3(view.x, max(view.y, 0.0) + 0.002, view.z));
                float span = ExitDistance(origin, d) / 12;
                float2 viewDepth = 0;
                float3 rayleigh = 0, mie = 0;
                for (int i = 0; i < 12; i++)
                {
                    float3 p = origin + d * span * (i + 0.5);
                    float2 density = Density(p) * span;
                    viewDepth += density;
                    float3 attenuation = Extinction(viewDepth + LightDepth(p, light));
                    rayleigh += density.x * attenuation;
                    mie += density.y * attenuation;
                }
                transmittance = Extinction(viewDepth);
                float mu = dot(d, light);
                float phaseR = 3.0 / (16.0 * PI) * (1 + mu * mu);
                float g2 = MieG * MieG;
                float phaseM = 3.0 / (8.0 * PI) * ((1 - g2) * (1 + mu * mu)) / ((2 + g2) * pow(abs(1 + g2 - 2 * MieG * mu), 1.5));
                return intensity * (rayleigh * RayleighBeta * phaseR + mie * MieBeta * _Turbidity * phaseM);
            }

            // Colour of direct light reaching the ground from a source: reddened near the horizon.
            float3 Sunlight(float3 light)
            {
                float3 origin = float3(0, PlanetRadius + 200, 0);
                return Extinction(LightDepth(origin, normalize(float3(light.x, max(light.y, 0.01), light.z))));
            }

            float Fbm(float2 p)
            {
                float v = 0, a = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    v += SAMPLE_TEXTURE2D_LOD(_NoiseMap, sampler_NoiseMap, p, 0).r * a;
                    p = p * 2.03 + float2(0.37, 0.11);
                    a *= 0.5;
                }
                return v;
            }

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            half4 Fragment(V i) : SV_Target
            {
                float3 view = normalize(i.direction);
                // Twilight: single scattering alone goes black as soon as the sun sets, while the real sky keeps
                // glowing for half an hour. The light is held just above the horizon and fades with depression.
                float depression = saturate(-_AetherSunDirection.y);
                float3 sun = normalize(float3(_AetherSunDirection.x, max(_AetherSunDirection.y, 0.015), _AetherSunDirection.z));
                float sunPower = _AetherSunDirection.w * exp(-depression * depression / 0.04);
                float3 moon = normalize(_AetherMoonDirection.xyz + float3(0, 1e-4, 0));
                float3 tSun, tMoon;
                float3 sky = Scatter(view, sun, 22.0 * sunPower, tSun);
                sky += Scatter(view, moon, 22.0 * _AetherMoonDirection.w, tMoon) * float3(0.55, 0.7, 1.0);

                // Sun and moon discs, seen through the air.
                float toSun = dot(view, sun), toMoon = dot(view, moon);
                sky += tSun * smoothstep(0.99996, 0.99999, dot(view, normalize(_AetherSunDirection.xyz))) * 900.0 * _AetherSunDirection.w * step(0, _AetherSunDirection.y);
                sky += tMoon * smoothstep(0.99990, 0.99994, toMoon) * float3(0.9, 0.93, 1.0) * 6.0 * saturate(_AetherMoonDirection.w * 20);

                // Stars fade in as the sky darkens.
                float dark = saturate(1 - dot(sky, float3(0.3, 0.6, 0.1)) * 40);
                if (view.y > 0)
                {
                    float3 cell = floor(view * 420);
                    float star = step(0.9965, Hash(cell)) * Hash(cell + 7.1);
                    sky += star * dark * (1 - _Coverage) * 1.4 * saturate(view.y * 6);
                }

                // A high layer of clouds, lit by what reaches it: white at noon, gold at dusk, grey-blue at night.
                if (view.y > 0.01)
                {
                    float2 p = view.xz / (view.y + 0.12) * 0.07 + _Time.y * _Wind * float2(1, 0.4);
                    float density = Fbm(p);
                    float cover = lerp(0.44, 0.20, _Coverage);
                    float mask = smoothstep(cover, cover + 0.22, density) * smoothstep(0.01, 0.18, view.y);
                    float thickness = saturate((density - cover) * 3.0);
                    float3 lightDir = sunPower > _AetherMoonDirection.w ? sun : moon;
                    float lightPower = max(sunPower, _AetherMoonDirection.w);
                    float3 direct = Sunlight(lightDir) * lightPower * saturate(lightDir.y * 4 + 0.35);
                    float forward = pow(saturate(dot(view, lightDir)), 8);
                    float3 ambient = Scatter(float3(0, 1, 0), sun, 22.0 * sunPower, tSun) * 2.2 + Scatter(float3(0, 1, 0), moon, 22.0 * _AetherMoonDirection.w, tMoon) * 2.2;
                    float3 lit = direct * (0.55 * exp(-thickness * 1.6) + forward * 0.9 * (1 - thickness)) + ambient * (1 - thickness * 0.45);
                    sky = lerp(sky, lit * 0.95, mask * 0.92);
                }

                return half4(sky * _Exposure * GetPreExposureMultiplier(), 1);
            }
            ENDHLSL
        }
    }
}
