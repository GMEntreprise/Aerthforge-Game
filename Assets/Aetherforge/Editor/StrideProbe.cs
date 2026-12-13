using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Aetherforge.EditorTools
{
    /// <summary>Measures how fast an in-place cycle would travel, from the backward speed of the planted foot.</summary>
    internal static class StrideProbe
    {
        public struct Stride
        {
            public AnimationClip Clip;
            /// <summary>Metres per second.</summary>
            public float Speed;
            /// <summary>Normalised time at which the left foot is furthest forward.</summary>
            public float Phase;
        }

        public static Stride Measure(AnimationClip clip)
        {
            GameObject hero = Object.Instantiate(Paths.Require<GameObject>(ModelImport.BroadBody));
            var animator = hero.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            PlayableGraph graph = PlayableGraph.Create("StrideProbe");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            AnimationClipPlayable playable = AnimationClipPlayable.Create(graph, clip);
            AnimationPlayableOutput.Create(graph, "Pose", animator).SetSourcePlayable(playable);
            try
            {
                const int samples = 60;
                float step = clip.length / samples;
                var feet = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }.Select(animator.GetBoneTransform).ToArray();
                var tracks = new[] { new List<Vector3>(), new List<Vector3>() };
                for (int i = 0; i <= samples; i++)
                {
                    playable.SetTime(i * step);
                    graph.Evaluate();
                    for (int f = 0; f < 2; f++) tracks[f].Add(feet[f].position);
                }
                var speeds = new List<float>();
                foreach (List<Vector3> track in tracks)
                {
                    float low = track.Min(p => p.y);
                    for (int i = 0; i < samples; i++)
                    {
                        float speed = Mathf.Abs(track[i].z - track[i + 1].z) / step;
                        if (track[i].y < low + 0.04f && speed > 0.1f) speeds.Add(speed);
                    }
                }
                if (speeds.Count == 0) throw new System.InvalidOperationException("No planted foot found in " + clip.name);
                speeds.Sort();
                // Touch-down and toe-off are slower than the stance itself, so the upper quartile is the stride speed.
                float stride = speeds[speeds.Count * 3 / 4];
                // First harmonic of the left foot's travel: robust against the noise of a single extreme frame.
                float forward = 0f, cosine = 0f, sine = 0f;
                for (int i = 0; i < samples; i++)
                {
                    if (tracks[0][i].y < tracks[0].Min(p => p.y) + 0.03f) forward += tracks[0][i].z - tracks[0][i + 1].z;
                    cosine += tracks[0][i].z * Mathf.Cos(2f * Mathf.PI * i / samples);
                    sine += tracks[0][i].z * Mathf.Sin(2f * Mathf.PI * i / samples);
                }
                float phase = Mathf.Repeat(Mathf.Atan2(sine * Mathf.Sign(forward), cosine * Mathf.Sign(forward)) / (2f * Mathf.PI), 1f);
                Debug.Log("STRIDE " + clip.name + " " + stride.ToString("F2") + " m/s, phase " + phase.ToString("F2"));
                return new Stride { Clip = clip, Speed = stride, Phase = phase };
            }
            finally
            {
                graph.Destroy();
                Object.DestroyImmediate(hero);
            }
        }
    }
}
