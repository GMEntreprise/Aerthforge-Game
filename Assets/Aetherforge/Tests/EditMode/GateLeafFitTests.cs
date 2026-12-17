using System.Collections.Generic;
using System.Linq;
using Aetherforge.EditorTools;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aetherforge.Tests
{
    /// <summary>
    /// 3.1A, capture of 17:42: a stone-coloured rectangle showed in the open left leaf of the Watchers' Gate.
    /// Every stone of the gate must stay outside the wood, the leaves open (as by day) or closed.
    /// </summary>
    public sealed class GateLeafFitTests
    {
        private Transform _gate;

        [OneTimeSetUp]
        public void Open()
        {
            EditorSceneManager.OpenScene(Paths.Scene, OpenSceneMode.Single);
            _gate = GameObject.Find("World/Village/PorteDesVeilleurs").transform;
        }

        private IEnumerable<Vector3> Stones() => _gate.GetComponentsInChildren<MeshFilter>()
            .Where(f => f.transform.parent == _gate && (f.name == "Wall" || f.name == "Dressed stone"))
            .SelectMany(f => f.sharedMesh.vertices.Select(f.transform.TransformPoint));

        private string Intruders(string hinge, float angle)
        {
            Transform leafHinge = _gate.Find(hinge);
            Quaternion saved = leafHinge.localRotation;
            leafHinge.localRotation = Quaternion.Euler(0f, angle, 0f);
            BoxCollider box = leafHinge.Find("Leaf").GetComponent<BoxCollider>();
            // 5 mm inside the wood: what a player can see through.
            Vector3 half = box.size / 2f - Vector3.one * 0.005f;
            var inside = Stones().Select(p => box.transform.InverseTransformPoint(p) - box.center)
                .Where(l => Mathf.Abs(l.x) < half.x && Mathf.Abs(l.y) < half.y && Mathf.Abs(l.z) < half.z).ToList();
            leafHinge.localRotation = saved;
            return inside.Count == 0 ? null : inside.Count + " stone vertices inside " + hinge + ", e.g. " + inside[0].ToString("F3");
        }

        [Test]
        public void NoStoneGoesThroughAnOpenLeaf()
        {
            Assert.That(Intruders("GateLeftHinge", -GateFit.OpenAngle), Is.Null);
            Assert.That(Intruders("GateRightHinge", GateFit.OpenAngle), Is.Null);
        }

        [Test]
        public void NoStoneGoesThroughAClosedLeaf()
        {
            Assert.That(Intruders("GateLeftHinge", 0f), Is.Null);
            Assert.That(Intruders("GateRightHinge", 0f), Is.Null);
        }

        [Test]
        public void TheScenesLeavesStandAtTheRuntimeOpenAngle()
        {
            Assert.That(Mathf.DeltaAngle(_gate.Find("GateRightHinge").localEulerAngles.y, GateFit.OpenAngle), Is.EqualTo(0f).Within(0.01f));
        }
    }
}
