using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>Civil posture selected by persistent identity, independently of wardrobe and activity.</summary>
    internal readonly struct IdentityPosture
    {
        public readonly string Name;
        public readonly float Gaze;
        public readonly float TurnSpeed;

        private IdentityPosture(string name, float gaze, float turnSpeed)
        {
            Name = name;
            Gaze = gaze;
            TurnSpeed = turnSpeed;
        }

        public static IdentityPosture For(string model, string resident)
        {
            if (!string.IsNullOrEmpty(resident))
            {
                return resident switch
                {
                    "aldric" or "bastien" or "elwen" => new IdentityPosture("Garde", 0.75f, 140f),
                    "orin" => new IdentityPosture("Marchand", 0.8f, 125f),
                    "mael" or "tobias" => new IdentityPosture("Forgeron", 0.65f, 120f),
                    "mira" => new IdentityPosture("Aubergiste", 0.8f, 130f),
                    "elian" => new IdentityPosture("Ombre", 0.62f, 115f),
                    _ => new IdentityPosture("Passant", 0.68f, 135f)
                };
            }

            return model switch
            {
                "hooded_adventurer" or "assassin" => new IdentityPosture("Ombre", 0.65f, 120f),
                BlacksmithWardrobe.Model => new IdentityPosture("Forgeron", 0.65f, 120f),
                "elderly_man" or "elderly_man2" => new IdentityPosture("Ancien", 0.65f, 95f),
                _ => new IdentityPosture("Aubin", 0.76f, 140f)
            };
        }

        public AnimationClip Rest => string.IsNullOrEmpty(Name) || Name == "Aubin" ? null : Resources.Load<AnimationClip>("Postures/" + Name);

        public AnimationClip Run => LoadRunVariant("Course_");
        public AnimationClip Sprint => LoadRunVariant("Sprint_");

        private AnimationClip LoadRunVariant(string prefix) => Name is "Ombre" or "Forgeron"
            ? Resources.Load<AnimationClip>("Postures/" + prefix + Name) : null;

        // Independent of String.GetHashCode and of the order in which the village was loaded.
        public static float Phase(string identity)
        {
            uint hash = 2166136261;
            foreach (char character in identity) hash = unchecked((hash ^ character) * 16777619);
            return (hash & 0xFFFF) / 65536f;
        }
    }
}
