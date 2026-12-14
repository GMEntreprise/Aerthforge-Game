using UnityEngine;

namespace Aetherforge.World
{
    /// <summary>Someone the player can hold a conversation with: named, framed by the camera, freed at the end.</summary>
    public interface ISpeaker
    {
        string NameKey { get; }
        Transform transform { get; }
        void EndDialogue();
    }
}
