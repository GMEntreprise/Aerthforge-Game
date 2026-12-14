namespace Aetherforge.Interaction
{
    /// <summary>A second action on the same object, such as moving a chair one can also sit on.</summary>
    public interface ISecondaryInteractable
    {
        /// <summary>Null when there is no second action right now.</summary>
        string SecondaryPromptKey { get; }
        void Secondary(PlayerInteractor player);
    }

    /// <summary>
    /// The actions the player can take at this moment, as text keys, one per control. The HUD shows exactly
    /// these and nothing else, so an impossible action is never presented as available.
    /// </summary>
    public readonly struct InteractionOffer : System.IEquatable<InteractionOffer>
    {
        public static readonly InteractionOffer None = default;

        public readonly string Primary, Secondary, Rotate, Cancel;
        /// <summary>The primary line describes a refusal (occupied place, blocked passage): shown without a control.</summary>
        public readonly bool PrimaryRefused;

        public InteractionOffer(string primary, string secondary = null, string rotate = null, string cancel = null, bool primaryRefused = false)
        {
            Primary = primary;
            Secondary = secondary;
            Rotate = rotate;
            Cancel = cancel;
            PrimaryRefused = primaryRefused;
        }

        public bool IsEmpty => Primary == null && Secondary == null && Rotate == null && Cancel == null;

        public bool Equals(InteractionOffer other) => Primary == other.Primary && Secondary == other.Secondary && Rotate == other.Rotate &&
                                                      Cancel == other.Cancel && PrimaryRefused == other.PrimaryRefused;
        public override bool Equals(object obj) => obj is InteractionOffer other && Equals(other);
        public override int GetHashCode() => (Primary, Secondary, Rotate, Cancel, PrimaryRefused).GetHashCode();
    }
}

namespace Aetherforge.Interaction
{
    /// <summary>The object is there but refuses right now (occupied, blocked): its prompt explains why.</summary>
    public interface IRefusable
    {
        bool IsRefused { get; }
    }
}
