namespace Aetherforge.EditorTools
{
    /// <summary>Where the leaves of the Watchers' Gate hang and how far they swing (shared by the builder and its tests).</summary>
    public static class GateFit
    {
        /// <summary>
        /// Each leaf's width, which is also where its hinge stands off the centre line. The towers' plinth faces the
        /// passage at 2.585 m: hinges at 2.62 m swung the open leaves 13 cm into the stone (3.1A, capture of 17:42).
        /// At 2.47 m an open leaf's outer face (2.56 m) stays clear, and an oak heel post closes the gap when shut.
        /// </summary>
        public const float Half = 2.47f;
        /// <summary>The towers' plinth, the stone nearest to the passage (BethelGateBuilder: 4.25 − 1.56 − 0.105).</summary>
        public const float PlinthFace = 2.585f;
        public const float Height = 3.7f;
        public const float Thickness = 0.18f;
        /// <summary>How far north of the gate's centre line the hinges stand.</summary>
        public const float Plane = 0.3f;
        /// <summary>
        /// Open by day, parallel to the towers' inner faces. At 92° the left leaf's free end swung 8.6 cm further,
        /// into the plinth: the leaves rest square against the passage.
        /// </summary>
        public const float OpenAngle = 90f;
    }
}
