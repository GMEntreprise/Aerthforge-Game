using Aetherforge.Domain.World;
using Aetherforge.Session;
using UnityEngine;

namespace Aetherforge.World
{
    /// <summary>
    /// The sky of the valley, read from the world clock and the weather: sun and moon, sky colours, ambient light, mist,
    /// lanterns and rain. It owns no time of its own and never changes the game state.
    /// </summary>
    public sealed class WorldAtmosphere : MonoBehaviour
    {
        [SerializeField] private Light _sun;
        [SerializeField] private Light _moon;
        [SerializeField] private Material _sky;
        /// <summary>Street and window lights, lit from dusk to dawn.</summary>
        [SerializeField] private Light[] _lanterns;
        /// <summary>Lights inside the houses: dimmer by day, when the windows let daylight in.</summary>
        [SerializeField] private Light[] _interior;
        [SerializeField] private ParticleSystem _rain;
        [SerializeField] private AudioSource _rainSound;
        [SerializeField] private Transform _camera;
        [SerializeField] private LayerMask _roofs = 1;

        private static readonly int Zenith = Shader.PropertyToID("_ZenithColor"), Middle = Shader.PropertyToID("_MidColor"), Horizon = Shader.PropertyToID("_HorizonColor"),
            CloudLight = Shader.PropertyToID("_CloudLight"), CloudShade = Shader.PropertyToID("_CloudShade"), Coverage = Shader.PropertyToID("_Coverage"), Exposure = Shader.PropertyToID("_Exposure"),
            NightGlobal = Shader.PropertyToID("_AetherNight"), SunDirection = Shader.PropertyToID("_AetherSunDirection"), MoonDirection = Shader.PropertyToID("_AetherMoonDirection");

        private Material _skyInstance;
        private float[] _lanternPower, _interiorPower;
        private float _nextRoofCheck, _sheltered;
        private Color _baseFog;
        private float _baseFogDensity;

        // Colours by period: night, dawn, day, dusk.
        private static readonly Color[] SunColour = { new Color(0.55f, 0.62f, 0.85f), new Color(1f, 0.72f, 0.48f), new Color(1f, 0.87f, 0.68f), new Color(1f, 0.6f, 0.36f) };
        private static readonly Color[] ZenithColour = { new Color(0.03f, 0.06f, 0.14f), new Color(0.2f, 0.32f, 0.55f), new Color(0.16f, 0.38f, 0.7f), new Color(0.17f, 0.22f, 0.45f) };
        private static readonly Color[] MiddleColour = { new Color(0.06f, 0.1f, 0.2f), new Color(0.55f, 0.6f, 0.75f), new Color(0.42f, 0.68f, 0.88f), new Color(0.48f, 0.45f, 0.6f) };
        private static readonly Color[] HorizonColour = { new Color(0.1f, 0.13f, 0.22f), new Color(1f, 0.72f, 0.5f), new Color(0.98f, 0.86f, 0.68f), new Color(1f, 0.55f, 0.32f) };
        private static readonly Color[] AmbientSky = { new Color(0.14f, 0.18f, 0.3f), new Color(0.6f, 0.62f, 0.72f), new Color(0.75f, 0.85f, 1f), new Color(0.6f, 0.5f, 0.55f) };
        private static readonly Color[] FogColour = { new Color(0.08f, 0.11f, 0.18f), new Color(0.85f, 0.75f, 0.68f), new Color(0.71f, 0.8f, 0.87f), new Color(0.78f, 0.6f, 0.5f) };

        public float Night { get; private set; }

        /// <summary>Brings the physical sky radiance into the scene's light range (sun intensity about 2).</summary>
        private const float SkyExposure = 0.9f;

        private static GameContext Game => GameContext.Current;

        private void Awake()
        {
            // A copy: the shared sky asset is never changed by playing.
            _skyInstance = new Material(_sky);
            RenderSettings.skybox = _skyInstance;
            _lanternPower = System.Array.ConvertAll(_lanterns, l => l.intensity);
            _interiorPower = System.Array.ConvertAll(_interior, l => l.intensity);
            _baseFog = RenderSettings.fogColor;
            _baseFogDensity = RenderSettings.fogDensity;
        }

        private void OnDestroy()
        {
            if (_skyInstance != null) Destroy(_skyInstance);
        }

        /// <summary>The directional light currently casting the scene's main shadows.</summary>
        public MainLightSource MainSource { get; private set; } = MainLightSource.Sun;

        private void LateUpdate()
        {
            if (Game?.State == null) return;
            WorldClock clock = Game.State.Clock;
            WeatherState weather = Game.State.Weather;
            float hour = clock.HourOfDay;

            // Blend between the four periods, by hour.
            (int a, int b, float t) = Phase(hour);
            Color Pick(Color[] set) => Color.Lerp(set[a], set[b], t);

            float elevation = clock.SunElevation;
            float day = Mathf.Clamp01((elevation + 6f) / 18f);
            Night = 1f - day;
            float cloud = Cloudiness(weather);
            float fog = Mist(weather);

            // The sky shader scatters the true sun and moon, also below the horizon (dawn glow, blue hour).
            Vector3 towardsSun = Quaternion.Euler(elevation, clock.SunAzimuth, 0f) * Vector3.back;
            Shader.SetGlobalVector(SunDirection, new Vector4(towardsSun.x, towardsSun.y, towardsSun.z, Mathf.Lerp(1f, 0.35f, cloud)));
            Shader.SetGlobalVector(MoonDirection, new Vector4(-towardsSun.x, Mathf.Max(-towardsSun.y, 0.35f), -towardsSun.z, 0.025f * Mathf.Lerp(1f, 0.4f, cloud)));

            _sun.transform.rotation = Quaternion.Euler(Mathf.Max(elevation, -10f), clock.SunAzimuth, 0f);
            _sun.color = Pick(SunColour);
            _sun.intensity = Mathf.Lerp(0f, 2.1f, day) * Mathf.Lerp(1f, 0.45f, cloud);
            _sun.shadowStrength = Mathf.Lerp(0.3f, 0.86f, day) * Mathf.Lerp(1f, 0.5f, cloud);
            // The moon keeps the night readable: silhouettes and paths stay visible.
            _moon.transform.rotation = Quaternion.Euler(Mathf.Max(-elevation, 20f), clock.SunAzimuth + 180f, 0f);
            _moon.intensity = 0.32f * Night * Mathf.Lerp(1f, 0.55f, cloud);
            // One main directional light at a time (phase 1.6G): two competing ones make URP's main light and its
            // shadows jump between them at dusk. Handed over with a margin, never back and forth.
            MainSource = MainLight.Choose(elevation, MainSource);
            bool sunLeads = MainSource == MainLightSource.Sun;
            _sun.enabled = sunLeads;
            _moon.enabled = !sunLeads;
            RenderSettings.sun = sunLeads ? _sun : _moon;

            Color grey = new Color(0.55f, 0.58f, 0.62f);
            _skyInstance.SetColor(Zenith, Color.Lerp(Pick(ZenithColour), grey * Mathf.Lerp(0.2f, 0.75f, day), cloud * 0.7f));
            _skyInstance.SetColor(Middle, Color.Lerp(Pick(MiddleColour), grey * Mathf.Lerp(0.25f, 0.9f, day), cloud * 0.7f));
            _skyInstance.SetColor(Horizon, Color.Lerp(Pick(HorizonColour), grey * Mathf.Lerp(0.3f, 0.95f, day), cloud * 0.6f));
            _skyInstance.SetColor(CloudLight, Color.Lerp(new Color(0.25f, 0.28f, 0.38f), new Color(1f, 0.95f, 0.86f), day));
            _skyInstance.SetColor(CloudShade, Color.Lerp(new Color(0.08f, 0.1f, 0.16f), new Color(0.6f, 0.66f, 0.8f), day));
            _skyInstance.SetFloat(Coverage, Mathf.Lerp(0.45f, 0.92f, cloud));
            _skyInstance.SetFloat(Exposure, SkyExposure);

            Color ambient = Pick(AmbientSky) * Mathf.Lerp(1f, 0.75f, cloud);
            RenderSettings.ambientSkyColor = ambient;
            RenderSettings.ambientEquatorColor = ambient * 0.85f;
            RenderSettings.ambientGroundColor = ambient * 0.55f;
            RenderSettings.fogColor = Color.Lerp(Pick(FogColour), _baseFog * 0.8f, cloud * 0.5f);
            RenderSettings.fogDensity = _baseFogDensity * Mathf.Lerp(1f, 4.5f, fog) * Mathf.Lerp(1f, 1.6f, cloud);

            float lit = Mathf.Clamp01((Night - 0.25f) / 0.4f);
            Shader.SetGlobalFloat(NightGlobal, lit);
            for (int i = 0; i < _lanterns.Length; i++)
            {
                _lanterns[i].intensity = _lanternPower[i] * lit;
                _lanterns[i].enabled = lit > 0.01f;
            }
            for (int i = 0; i < _interior.Length; i++) _interior[i].intensity = _interiorPower[i] * Mathf.Lerp(0.6f, 1.15f, Night);

            Rain(weather);
        }

        /// <summary>Night 0, dawn 1, day 2, dusk 3, with the blend between two neighbours.</summary>
        private static (int, int, float) Phase(float hour)
        {
            if (hour < 4.5f) return (0, 0, 0f);
            if (hour < 6.5f) return (0, 1, Mathf.InverseLerp(4.5f, 6.5f, hour));
            if (hour < 9f) return (1, 2, Mathf.InverseLerp(6.5f, 9f, hour));
            if (hour < 17.5f) return (2, 2, 0f);
            if (hour < 19.5f) return (2, 3, Mathf.InverseLerp(17.5f, 19.5f, hour));
            if (hour < 21.5f) return (3, 0, Mathf.InverseLerp(19.5f, 21.5f, hour));
            return (0, 0, 0f);
        }

        private static float Amount(WeatherState weather, Weather kind)
        {
            float now = weather.Current == kind ? 1f : 0f, next = weather.Next == kind ? 1f : 0f;
            return Mathf.Lerp(now, next, weather.Blend);
        }

        private static float Cloudiness(WeatherState weather) => Mathf.Clamp01(Amount(weather, Weather.Cloudy) * 0.7f + Amount(weather, Weather.LightRain) + Amount(weather, Weather.LightFog) * 0.4f);
        private static float Mist(WeatherState weather) => Mathf.Clamp01(Amount(weather, Weather.LightFog) + Amount(weather, Weather.LightRain) * 0.35f);

        /// <summary>Rain falls around the camera only, and stops under a roof.</summary>
        private void Rain(WeatherState weather)
        {
            if (_rain == null || _camera == null) return;
            if (Time.unscaledTime >= _nextRoofCheck)
            {
                _nextRoofCheck = Time.unscaledTime + 0.3f;
                _sheltered = Physics.Raycast(_camera.position, Vector3.up, 30f, _roofs, QueryTriggerInteraction.Ignore) ? 1f : 0f;
            }
            float amount = Amount(weather, Weather.LightRain) * (1f - _sheltered);
            _rain.transform.position = _camera.position + Vector3.up * 6f;
            ParticleSystem.EmissionModule emission = _rain.emission;
            emission.rateOverTime = 900f * amount;
            if (amount > 0.01f && !_rain.isPlaying) _rain.Play();
            if (_rainSound != null)
            {
                _rainSound.volume = Mathf.MoveTowards(_rainSound.volume, Amount(weather, Weather.LightRain) * (_sheltered > 0f ? 0.35f : 0.6f), Time.unscaledDeltaTime * 0.5f);
                if (_rainSound.volume > 0.01f && !_rainSound.isPlaying) _rainSound.Play();
            }
        }
    }
}
