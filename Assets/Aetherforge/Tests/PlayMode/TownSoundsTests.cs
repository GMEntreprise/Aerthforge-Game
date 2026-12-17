using System.Collections;
using System.Linq;
using Aetherforge.World;
using Aetherforge.World.Life;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>Phase 1.4E on the real scene: the belfry, the inn's musician, residents talking to each other.</summary>
    public sealed class TownSoundsTests : BrumevalSession
    {
        private TownSounds Sounds => Object.FindAnyObjectByType<TownSounds>();

        [UnityTest]
        public IEnumerator TheBellRingsOnceAtNoonFromTheBelfry()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 11f * 60f + 58f;
            yield return Seconds(1.2f);
            Assert.That(Sounds.Rings, Is.Zero, "Not before noon");
            Context.State.Clock.MinuteOfDay = 12f * 60f;
            yield return Seconds(1.2f);
            Assert.That(Sounds.Rings, Is.EqualTo(1));
            yield return Seconds(2f);
            Context.State.Clock.MinuteOfDay = 12f * 60f + 0.5f;
            yield return Seconds(1.2f);
            Assert.That(Sounds.Rings, Is.EqualTo(1), "Once for the date and hour");
            AudioSource bell = GameObject.Find("Life/TownSounds/Belfry").GetComponent<AudioSource>();
            Assert.That(bell.transform.position.y, Is.GreaterThan(6f), "From the tower, above the gate");
            Assert.That(bell.spatialBlend, Is.EqualTo(1f), "A sound placed in the world");
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator TheMusicianPlaysInTheEveningAndGoesHomeAtClosing()
        {
            Context.State.Clock.Paused = true;
            Context.State.Clock.MinuteOfDay = 19f * 60f;
            yield return StandAt(4f, -6f, 0f);
            InnService inn = Object.FindAnyObjectByType<InnService>();
            Time.timeScale = 4f;
            try
            {
                float limit = Time.realtimeSinceStartup + 120f;
                while (!inn.MusicianIsPlaying && Time.realtimeSinceStartup < limit) yield return null;
                Assert.That(inn.MusicianIsPlaying, "Seated at his stool");
                yield return RealSeconds(1.2f);
                Assert.That(Sounds.Playing, Is.Not.Null, "A tune or a pause");
                AudioLowPassFilter wall = GameObject.Find("Life/TownSounds/InnMusic").GetComponent<AudioLowPassFilter>();
                Assert.That(wall.cutoffFrequency, Is.LessThan(2000f), "Heard through the walls from the square");
                Context.State.Clock.MinuteOfDay = 23f * 60f + 10f;
                limit = Time.realtimeSinceStartup + 120f;
                while (inn.MusicianIsPlaying && Time.realtimeSinceStartup < limit) yield return null;
                Assert.That(inn.MusicianIsPlaying, Is.False, "Closing time");
                yield return RealSeconds(1.2f);
                Assert.That(Sounds.Playing, Is.Null, "No music once he stopped");
            }
            finally
            {
                Time.timeScale = 1f;
            }
        }

        [UnityTest]
        public IEnumerator TwoResidentsWhoMeetTalkFacingEachOther()
        {
            VillageResident[] residents = Object.FindObjectsByType<VillageResident>(FindObjectsInactive.Exclude);
            VillageResident mael = residents.Single(r => r.Id == "mael"), orin = residents.Single(r => r.Id == "orin");
            yield return StandAt(4f, -2f, 0f);
            Vector3 spot = new Vector3(2f, 0f, -4f);
            spot.y = Terrain.activeTerrain.SampleHeight(spot) + Terrain.activeTerrain.transform.position.y;
            mael.transform.position = spot;
            orin.transform.position = spot + Vector3.right * 1.6f;
            float limit = Time.time + 3f;
            while (!(mael.IsTalking && orin.IsTalking) && Time.time < limit) yield return null;
            Assert.That(mael.IsTalking && orin.IsTalking, "They stop to talk");
            Assert.That(Context.State.Life.Conversations.ChatOf("mael"), Is.SameAs(Context.State.Life.Conversations.ChatOf("orin")), "One conversation for both");
            yield return Seconds(1.2f);
            Vector3 toOrin = orin.transform.position - mael.transform.position;
            toOrin.y = 0f;
            Assert.That(Vector3.Angle(mael.transform.forward, toOrin), Is.LessThan(40f), "Each faces the other");
        }
    }
}
