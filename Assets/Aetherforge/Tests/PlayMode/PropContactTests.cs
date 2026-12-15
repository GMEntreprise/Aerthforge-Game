using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// Standing on furniture (reported 15/12): the player rested on the wagon's bounding box, 1.5 m up, above its
    /// sides, instead of on its planks. Solid props now collide with their own shape.
    /// </summary>
    public sealed class PropContactTests : BrumevalSession
    {
        [UnityTest, Timeout(60000)]
        public IEnumerator StandingInTheWagonRestsOnItsPlanks()
        {
            Transform wagon = null;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name.StartsWith("Prop_Wagon")) wagon = t;
            Assert.That(wagon, Is.Not.Null);
            Renderer body = wagon.GetComponentInChildren<Renderer>();
            Vector3 centre = body.bounds.center;
            Motor.Teleport(new Vector3(centre.x, body.bounds.max.y + 1.5f, centre.z));
            yield return Seconds(1.5f);
            float ground = Terrain.activeTerrain.SampleHeight(Position) + Terrain.activeTerrain.transform.position.y;
            float height = Position.y - ground;
            Assert.That(Motor.IsGrounded, "The player lands on something");
            Assert.That(height, Is.LessThan(body.bounds.size.y - 0.25f), "Below the top of the sides: in the wagon, not floating over it (" + height.ToString("F2") + " m)");
            Assert.That(height, Is.GreaterThan(0.25f), "On the planks, not through them to the ground");
        }
    }
}
