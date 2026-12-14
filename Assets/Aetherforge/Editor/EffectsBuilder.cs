using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>Small, cheap particle systems: smoke, motes, leaves and the crystal.</summary>
    internal static class EffectsBuilder
    {
        public static Material Sprite(string name, string texture, Color tint, bool additive) =>
            Paths.LoadOrCreate(Paths.Materials + "/" + name + ".mat", () =>
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                m.SetTexture("_BaseMap", MaterialLibrary.Texture(Paths.Content + "/VFX/" + texture));
                m.SetColor("_BaseColor", tint);
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", additive ? 2f : 0f);
                m.SetFloat("_Cull", 0f);
                UnityEditor.BaseShaderGUI.SetupMaterialBlendMode(m);
                m.renderQueue = 3000;
                return m;
            });

        public static ParticleSystem Smoke(Transform parent, Vector3 position)
        {
            ParticleSystem system = Create("Smoke", parent, position, Sprite("MI_Smoke", "T_SoftDot", Color.white, false), 40);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.45f, 0.8f);
            main.startColor = new Color(0.80f, 0.82f, 0.86f, 0.26f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            Emit(system, 3.2f);
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = 0.1f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Grow(system, 1f, 4f);
            Fade(system, 0.15f);
            Drift(system, new Vector3(0.55f, 0.1f, 0.25f), 0.25f);
            return system;
        }

        public static ParticleSystem Motes(Transform parent, Vector3 position, Vector3 box, int count, Color colour, Vector2 size)
        {
            ParticleSystem system = Create("Motes", parent, position, Sprite("MI_Mote", "T_SoftDot", Color.white, true), count);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startColor = colour;
            Emit(system, count / 8.5f);
            Box(system, box);
            Fade(system, 0.25f);
            Drift(system, new Vector3(0.12f, 0.06f, 0.05f), 0.35f);
            return system;
        }

        public static ParticleSystem Leaves(Transform parent, Vector3 position, Vector3 box)
        {
            ParticleSystem system = Create("Leaves", parent, position, Sprite("MI_FallingLeaf", "T_Leaf", Color.white, false), 60);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 11f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.13f);
            main.startColor = new ParticleSystem.MinMaxGradient(MaterialLibrary.Hex("#B9A23C"), MaterialLibrary.Hex("#7E9C43"));
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            Emit(system, 4f);
            Box(system, box);
            Fade(system, 0.05f);
            Drift(system, new Vector3(0.6f, -0.65f, 0.25f), 0.6f);
            var spin = system.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = spin.y = spin.z = new ParticleSystem.MinMaxCurve(-1.6f, 1.6f);
            system.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.World;
            return system;
        }

        public static ParticleSystem Burst(Transform parent, Vector3 position)
        {
            ParticleSystem system = Create("CollectBurst", parent, position, Sprite("MI_Mote", "T_SoftDot", Color.white, true), 70);
            var main = system.main;
            main.loop = false;
            main.prewarm = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.5f, 0.9f, 1f), new Color(1f, 0.85f, 0.55f));
            main.gravityModifier = -0.12f;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;
            Fade(system, 0f);
            Grow(system, 1f, 0.2f);
            var limit = system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.dampen = 0.08f;
            limit.limit = 0.4f;
            return system;
        }

        /// <summary>A few flat rings spreading on the water where the hands touch it.</summary>
        public static ParticleSystem Ripple(Transform parent, Vector3 position)
        {
            ParticleSystem system = Create("Ripple", parent, position, Sprite("MI_Ripple", "T_SoftDot", new Color(0.85f, 0.95f, 1f, 0.55f), true), 8);
            var main = system.main;
            main.loop = false;
            main.prewarm = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.3f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.14f);
            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 2), new ParticleSystem.Burst(0.25f, 2) });
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.08f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            system.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            Fade(system, 0f);
            Grow(system, 1f, 7f);
            return system;
        }

        /// <summary>Fine spray where a fountain spout meets the basin.</summary>
        public static ParticleSystem Splash(Transform parent, Vector3 position)
        {
            ParticleSystem system = Create("Splash", parent, position, Sprite("MI_Spray", "T_SoftDot", new Color(0.9f, 0.97f, 1f, 0.5f), true), 30);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.gravityModifier = 0.9f;
            var emission = system.emission;
            emission.rateOverTime = 22f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.06f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Fade(system, 0f);
            return system;
        }

        /// <summary>Light rain in a box around the camera; the atmosphere moves it and sets how much falls.</summary>
        public static ParticleSystem Rain(Transform parent)
        {
            ParticleSystem system = Create("Rain", parent, Vector3.zero, Sprite("MI_Rain", "T_SoftDot", new Color(0.75f, 0.82f, 0.9f, 0.35f), false), 3000);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.9f;
            main.startSpeed = 0f;
            main.startSize3D = true;
            main.startSizeX = 0.012f;
            main.startSizeY = 0.32f;
            main.startSizeZ = 0.012f;
            main.gravityModifier = 1.4f;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(22f, 1f, 22f);
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.04f;
            renderer.lengthScale = 1f;
            return system;
        }

        private static ParticleSystem Create(string name, Transform parent, Vector3 position, Material material, int max)
        {
            var system = new GameObject(name, typeof(ParticleSystem)).GetComponent<ParticleSystem>();
            system.transform.SetParent(parent);
            system.transform.position = position;
            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.prewarm = true;
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return system;
        }

        private static void Emit(ParticleSystem system, float rate)
        {
            var emission = system.emission;
            emission.rateOverTime = rate;
        }

        private static void Box(ParticleSystem system, Vector3 size)
        {
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
        }

        private static void Grow(ParticleSystem system, float from, float to)
        {
            var size = system.sizeOverLifetime;
            size.enabled = true;
            float peak = Mathf.Max(from, to);
            size.size = new ParticleSystem.MinMaxCurve(peak, AnimationCurve.EaseInOut(0f, from / peak, 1f, to / peak));
        }

        private static void Fade(ParticleSystem system, float fadeIn)
        {
            var colour = system.colorOverLifetime;
            colour.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) }, new[]
            {
                new GradientAlphaKey(fadeIn > 0f ? 0f : 1f, 0f), new GradientAlphaKey(1f, Mathf.Max(fadeIn, 0.01f)), new GradientAlphaKey(0.7f, 0.6f), new GradientAlphaKey(0f, 1f)
            });
            colour.color = gradient;
        }

        private static void Drift(ParticleSystem system, Vector3 wind, float turbulence)
        {
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = wind.x;
            velocity.y = wind.y;
            velocity.z = wind.z;
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = turbulence;
            noise.frequency = 0.25f;
            noise.quality = ParticleSystemNoiseQuality.Low;
        }
    }
}
