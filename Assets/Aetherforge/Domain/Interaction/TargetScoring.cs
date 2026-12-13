namespace Aetherforge.Domain.Interaction
{
    /// <summary>Ranks interaction targets. Higher is better.</summary>
    public static class TargetScoring
    {
        private const float AlignmentWeight = 0.6f;
        private const float CurrentTargetBonus = 0.15f;

        /// <param name="alignment">Dot product between camera forward and target direction.</param>
        public static float Score(float distance, float range, float alignment, bool isCurrentTarget)
        {
            float proximity = 1f - distance / range;
            return proximity + alignment * AlignmentWeight + (isCurrentTarget ? CurrentTargetBonus : 0f);
        }
    }
}
