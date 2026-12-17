using System.Collections.Generic;
using System.Linq;
using Aetherforge.Interaction;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// The fountain of the square (phase 1.4B), from the user's Tripo model "stone water fountain". It keeps the old
    /// fountain's name, place and identifiers (seat.fountain.N, water.fountain.N), so routines and saves still find them.
    /// The model is dry: the builder adds the water surface, the falls from the spouts, the drinking places and, because
    /// its rim stands at leaning height (about 1 m), two benches facing the basin in place of seats on the rim.
    /// Every height comes from the measures of the converted model (Fountain.json), never from guesses.
    /// </summary>
    internal static class FountainBuilder
    {
        public const string Name = "Fountain";
        private static readonly Vector2 Centre = Vector2.zero;
        private const float Yaw = 12f, Sink = 0.03f;
        /// <summary>Water a hand below the rim.</summary>
        private const float WaterBelowRim = 0.12f;

        public static GameObject Build(Transform village)
        {
            Vector3 ground = WorldBuilder.OnGround(Centre) - Vector3.up * Sink;
            GameObject fountain = TripoProps.Place("Fountain", village, ground, Quaternion.Euler(0f, Yaw, 0f), Name);
            foreach (MeshFilter filter in fountain.GetComponentsInChildren<MeshFilter>())
            {
                var shape = filter.gameObject.AddComponent<MeshCollider>();
                shape.sharedMesh = filter.sharedMesh;
                filter.gameObject.layer = ProjectSetup.PropsLayer;
                filter.gameObject.AddComponent<Audio.SurfaceMarker>();
            }
            TripoProps.Measures m = TripoProps.MeasuresOf("Fountain");
            Water(fountain.transform, m);
            return fountain;
        }

        private static void Water(Transform fountain, TripoProps.Measures m)
        {
            // World placement first: the imported model's root may carry an axis conversion or a unit scale.
            var water = new GameObject("Water");
            water.transform.SetPositionAndRotation(fountain.position + Vector3.up * (m.rimTop - WaterBelowRim), Quaternion.identity);
            water.transform.SetParent(fountain, true);
            water.layer = 4;
            // A disc reaching into the thickness of the rim: its edge hides inside the stone.
            Mesh disc = Paths.LoadOrCreate(Paths.Generated + "/FountainWater.asset", () => Disc(m.rimInnerRadius + 0.25f * (m.outerRadius - m.rimInnerRadius), 40));
            water.AddComponent<MeshFilter>().sharedMesh = disc;
            var renderer = water.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MaterialLibrary.Get("MI_FountainWater");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Detection only (water surface for traces, wetness and queries); nothing stands on it.
            var surface = water.AddComponent<BoxCollider>();
            surface.isTrigger = true;
            surface.size = new Vector3(disc.bounds.size.x, 0.04f, disc.bounds.size.z);
            surface.center = Vector3.down * 0.02f;
        }

        private static Mesh Disc(float radius, int sides)
        {
            var vertices = new List<Vector3> { Vector3.zero };
            var uv = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var triangles = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = 2f * Mathf.PI * i / sides;
                vertices.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius);
                uv.Add(new Vector2(0.5f + 0.5f * Mathf.Cos(a), 0.5f + 0.5f * Mathf.Sin(a)));
                if (i > 0) triangles.AddRange(new[] { 0, i + 1, i });
            }
            var mesh = new Mesh { name = "FountainWater" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Benches, drinking places, the falls of water and the sound, under the Interactions group.</summary>
        public static void Interactions(Transform root, Transform world, Audio.SoundBank bank, System.Action<Transform, string, string, Vector3, Vector3, bool> spot)
        {
            Transform fountain = world.GetComponentsInChildren<Transform>().First(t => t.name == Name && t.GetComponent<World.SourceAsset>() != null);
            Vector3 centre = fountain.position;
            TripoProps.Measures m = TripoProps.MeasuresOf("Fountain");
            float waterY = fountain.Find("Water").position.y;
            Transform group = WorldBuilder.Group(root, Name);

            // Two benches facing the basin, east and west, clear of the north-south path through the square.
            // Seats keep the identifiers of the old rim seats: 0 and 1 on the east bench, 2 and 3 on the west one.
            for (int b = 0; b < 2; b++)
            {
                Vector3 outward = Quaternion.Euler(0f, 90f + 180f * b, 0f) * Vector3.forward;
                Vector3 place = WorldBuilder.OnGround(new Vector2(centre.x + outward.x * 3.1f, centre.z + outward.z * 3.1f));
                GameObject bench = TripoProps.Place("Bench", group, place, Quaternion.identity, "Bench");
                MeshFilter filter = bench.GetComponentInChildren<MeshFilter>();
                // The long side of the bench runs along the rim (tangent): turned about the vertical only, measured in the world.
                Vector3 tangent = Vector3.Cross(Vector3.up, outward);
                var box = filter.gameObject.AddComponent<BoxCollider>();
                box.center = filter.sharedMesh.bounds.center;
                box.size = filter.sharedMesh.bounds.size;
                filter.gameObject.layer = ProjectSetup.PropsLayer;
                Physics.SyncTransforms();
                Vector3 extent = box.bounds.size;
                Vector3 along = extent.x >= extent.z ? Vector3.right : Vector3.forward;
                bench.transform.rotation = Quaternion.Euler(0f, Vector3.SignedAngle(along, tangent, Vector3.up), 0f) * bench.transform.rotation;
                Physics.SyncTransforms();
                float top = box.bounds.max.y;
                for (int s = 0; s < 2; s++)
                {
                    Transform seat = WorldBuilder.Group(bench.transform, "Seat" + s);
                    Vector3 position = new Vector3(place.x, top, place.z) + tangent * (s == 0 ? -0.5f : 0.5f);
                    seat.SetPositionAndRotation(position, Quaternion.LookRotation(-outward));
                    seat.gameObject.layer = ProjectSetup.InteractableLayer;
                    var zone = seat.gameObject.AddComponent<SphereCollider>();
                    zone.isTrigger = true;
                    zone.radius = 0.32f;
                    Wiring.Wire(seat.gameObject.AddComponent<Seat>(), ("_id", "seat.fountain." + (2 * b + s)), ("_approachDistance", 0.77f),
                        ("_solid", (1 << 0) | (1 << ProjectSetup.PropsLayer) | (1 << ProjectSetup.InteractableLayer)));
                }
            }

            // Two places to drink, leaning over the rim between the benches: feet just clear of its outer face.
            for (int i = 0; i < 2; i++)
            {
                Vector3 outward = Quaternion.Euler(0f, 15f + 180f * i, 0f) * Vector3.forward;
                Vector3 stand = centre + outward * (m.outerRadius + 0.4f);
                stand.y = WorldBuilder.OnGround(new Vector2(stand.x, stand.z)).y;
                Vector3 water = centre + outward * (m.rimInnerRadius - 0.1f);
                water.y = waterY;
                spot(group, "FountainDrink" + i, "water.fountain." + i, stand, water, false);
            }

            // Where the water of each spout meets the basin.
            foreach (float angle in Spouts(fountain, m))
            {
                Vector3 landing = centre + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * (m.pillarRadius + 0.08f);
                landing.y = waterY + 0.02f;
                EffectsBuilder.Splash(group, landing);
            }

            var loop = new GameObject("FountainSound").AddComponent<AudioSource>();
            loop.transform.SetParent(group);
            loop.transform.position = centre + Vector3.up * 1f;
            loop.clip = AudioSetup.Clip("Fountain_Loop");
            loop.loop = true;
            loop.playOnAwake = true;
            loop.spatialBlend = 1f;
            loop.rolloffMode = AudioRolloffMode.Linear;
            loop.minDistance = 2f;
            loop.maxDistance = 16f;
            loop.volume = 0.55f;
            loop.outputAudioMixerGroup = bank.Ambience;
        }

        /// <summary>World headings of the spouts: clusters of the model's vertices that reach out of the pillar above the rim.</summary>
        internal static List<float> Spouts(Transform fountain, TripoProps.Measures m)
        {
            Mesh mesh = fountain.GetComponentInChildren<MeshFilter>().sharedMesh;
            Transform frame = fountain.GetComponentInChildren<MeshFilter>().transform;
            var bins = new int[36];
            foreach (Vector3 local in mesh.vertices)
            {
                Vector3 p = frame.TransformPoint(local) - fountain.position;
                float r = new Vector2(p.x, p.z).magnitude;
                if (p.y < m.rimTop + 0.4f || r < m.pillarRadius - 0.25f) continue;
                int bin = Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, 360f) / 10f) % 36;
                bins[bin]++;
            }
            int threshold = Mathf.Max(8, bins.Max() / 4);
            var angles = new List<float>();
            for (int i = 0; i < 36; i++)
            {
                // A cluster starts where a busy bin follows a quiet one, and runs over the busy bins after it.
                if (bins[i] < threshold || bins[(i + 35) % 36] >= threshold) continue;
                float weighted = 0f, total = 0f;
                for (int j = i; j < i + 36 && bins[j % 36] >= threshold; j++)
                {
                    weighted += (j + 0.5f) * 10f * bins[j % 36];
                    total += bins[j % 36];
                }
                angles.Add(Mathf.Repeat(weighted / total, 360f));
            }
            return angles;
        }
    }
}
