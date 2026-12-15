using System.Collections;
using System.Linq;
using Aetherforge.Interaction;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// The camera stays with the player's choice through sitting and standing (reported: it moved strangely when
    /// sitting). Without camera input, the view must not turn, zoom or jump from one frame to the next.
    /// </summary>
    public sealed class CameraStabilityTests : BrumevalSession
    {
        [UnityTest, Timeout(90000)]
        public IEnumerator SittingAndStandingKeepTheViewTheyFound()
        {
            Seat seat = Object.FindObjectsByType<Seat>(FindObjectsInactive.Exclude).Where(s => s.Id.EndsWith(".right") && s.Id.StartsWith("seat.bench.")).First();
            Vector3 at = seat.FocusPoint + Vector3.ProjectOnPlane(seat.transform.forward, Vector3.up).normalized * 1.1f;
            yield return StandAt(at.x, at.z, Quaternion.LookRotation(-seat.transform.forward).eulerAngles.y);
            yield return Seconds(1f);
            float yaw = Orbit.HorizontalAxis.Value, pitch = Orbit.VerticalAxis.Value, distance = Orbit.Radius, fov = View.fieldOfView;
            Vector3 last = View.transform.position;
            float worstStep = 0f, worstYaw = 0f, worstPitch = 0f, worstFov = 0f;
            bool sat = false;
            yield return Tap(Keys.eKey);
            for (float t = 0f; t < 6f; t += 1f / 60f)
            {
                if (Mathf.Abs(t - 3.5f) < 0.01f) yield return Tap(Keys.spaceKey);
                yield return null;
                worstStep = Mathf.Max(worstStep, Vector3.Distance(last, View.transform.position));
                last = View.transform.position;
                sat |= Interactor.IsSeated;
                worstYaw = Mathf.Max(worstYaw, Mathf.Abs(Mathf.DeltaAngle(yaw, Orbit.HorizontalAxis.Value)));
                worstPitch = Mathf.Max(worstPitch, Mathf.Abs(pitch - Orbit.VerticalAxis.Value));
                worstFov = Mathf.Max(worstFov, Mathf.Abs(fov - View.fieldOfView));
            }
            Debug.Log("CAMERA step " + worstStep + " yaw " + worstYaw + " pitch " + worstPitch + " fov " + worstFov + " radius " + distance + "->" + Orbit.Radius);
            Assert.That(sat, "The player really sat down during the measure");
            Assert.That(Interactor.IsSeated, Is.False, "Stood up again");
            Assert.That(worstYaw, Is.LessThan(2f), "The camera keeps its heading (" + worstYaw.ToString("F1") + "°)");
            Assert.That(worstPitch, Is.LessThan(2f), "The camera keeps its height angle (" + worstPitch.ToString("F1") + "°)");
            Assert.That(worstFov, Is.LessThan(0.1f), "No zoom");
            Assert.That(worstStep, Is.LessThan(0.08f), "No jump from one frame to the next (" + worstStep.ToString("F3") + " m)");
        }
    }
}
