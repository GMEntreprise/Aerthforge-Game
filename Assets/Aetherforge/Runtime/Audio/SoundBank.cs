using System;
using UnityEngine;
using UnityEngine.Audio;

namespace Aetherforge.Audio
{
    public enum GroundSurface { Grass, Dirt, Stone, Wood }

    [CreateAssetMenu(menuName = "Aetherforge/Sound Bank")]
    public sealed class SoundBank : ScriptableObject
    {
        [Serializable]
        public struct FootstepSet
        {
            public GroundSurface Surface;
            public AudioClip[] Clips;
        }

        public AudioMixer Mixer;
        public AudioMixerGroup Effects;
        public AudioMixerGroup Interface;
        public AudioMixerGroup Ambience;
        public AudioMixerGroup Voices;
        public FootstepSet[] Footsteps = Array.Empty<FootstepSet>();
        public AudioClip Discover;
        public AudioClip Gather;
        public AudioClip Collect;
        public AudioClip Open;
        public AudioClip Close;
        public AudioClip Confirm;
        public AudioClip Denied;
        public AudioClip Equip;
        public AudioClip Unequip;
        public AudioClip QuestUpdated;
        public AudioClip QuestCompleted;
        public AudioClip Talk;

        public AudioClip[] StepsFor(GroundSurface surface)
        {
            foreach (FootstepSet set in Footsteps)
                if (set.Surface == surface) return set.Clips;
            throw new InvalidOperationException("No footsteps for " + surface + " in " + name);
        }
    }
}
