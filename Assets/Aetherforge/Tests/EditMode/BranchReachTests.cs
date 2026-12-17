using Aetherforge.EditorTools;
using Aetherforge.Interaction;
using NUnit.Framework;
using UnityEngine;

namespace Aetherforge.Tests
{
    /// <summary>3.1: a branch is taken by stooping over it, not from 2 m away or from the top of a bank.</summary>
    public sealed class BranchReachTests
    {
        private GameObject _branch;
        private BranchPickup _pickup;

        [SetUp]
        public void Make()
        {
            _branch = new GameObject("Branch");
            var focus = new GameObject("Focus").transform;
            focus.SetParent(_branch.transform, false);
            focus.localPosition = new Vector3(0f, 0.1f, 0f);
            _pickup = _branch.AddComponent<BranchPickup>();
            Wiring.Wire(_pickup, ("_focus", focus));
        }

        [TearDown]
        public void Clean() => Object.DestroyImmediate(_branch);

        [Test]
        public void StandingBesideItIsInReach() => Assert.That(_pickup.InReach(new Vector3(0.9f, 0f, 0.4f)), Is.True);

        [Test]
        public void TwoMetresAwayIsNot() => Assert.That(_pickup.InReach(new Vector3(1.9f, 0f, 0f)), Is.False);

        [Test]
        public void FromTheTopOfABankIsNot() => Assert.That(_pickup.InReach(new Vector3(0.5f, 1.4f, 0f)), Is.False);
    }
}
