using System;
using UnityEngine;

namespace Aetherforge.Character
{
    /// <summary>
    /// The weapons one may start with (Personnaliser, 17/12), from the user's Tripo models (Documentation/Assets/ARMES.csv).
    /// The look's "start.weapon" names one; the preview holds it in the right hand, in a guard.
    /// </summary>
    [CreateAssetMenu(menuName = "Aetherforge/Starting Weapons")]
    public sealed class StartingWeapons : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string Id;
            public string Kind;
            public GameObject Prefab;
            /// <summary>Where the hand closes, from the weapon's base, as a share of its length.</summary>
            public float Grip = 0.18f;
        }

        public Entry[] Weapons = Array.Empty<Entry>();

        public Entry Find(string id) => Array.Find(Weapons, w => w.Id == id);
    }
}
