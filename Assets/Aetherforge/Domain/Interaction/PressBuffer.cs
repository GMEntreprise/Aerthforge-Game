namespace Aetherforge.Domain.Interaction
{
    /// <summary>
    /// 3.1: "il faut parfois appuyer plusieurs fois sur E". A press arriving while the action cannot start yet
    /// (a frame off the ground on uneven cobbles, a gesture finishing, the target settling) used to be dropped.
    /// The press is kept for a short window and retried until it is used once or expires.
    /// </summary>
    public sealed class PressBuffer
    {
        public const float Window = 0.35f;
        private float _expires = float.NegativeInfinity;

        public bool IsPending(float now) => now <= _expires;

        public void Press(float now) => _expires = now + Window;

        /// <summary>Tries the pending press; once used it is gone, so one press never acts twice.</summary>
        public bool TryUse(float now, System.Func<bool> attempt)
        {
            if (!IsPending(now)) return false;
            if (!attempt()) return false;
            _expires = float.NegativeInfinity;
            return true;
        }

        public void Clear() => _expires = float.NegativeInfinity;
    }
}
