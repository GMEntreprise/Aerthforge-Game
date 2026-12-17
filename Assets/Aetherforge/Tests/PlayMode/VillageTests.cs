using System;
using System.Collections;
using System.Linq;
using Aetherforge.Character;
using Aetherforge.Domain.Flow;
using Aetherforge.Domain.World;
using Aetherforge.Interaction;
using Aetherforge.Session;
using Aetherforge.Settings;
using Aetherforge.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Pose = Aetherforge.Domain.World.Pose;

namespace Aetherforge.Tests
{
    /// <summary>Sitting, moving furniture, carrying, drinking, knocking and greeting, played through the controls.</summary>
    public sealed class VillageTests : BrumevalSession
    {
        private const string BenchLeft = "seat.bench.m4p6_2p8.left", BenchRight = "seat.bench.m4p6_2p8.right";

        private PlayerCarrier Carrier => Motor.GetComponent<PlayerCarrier>();
        private Reservations Places => Context.State.Places;
        private WorldObjects Objects => Context.State.Objects;
        private CharacterBody Body => Motor.GetComponentInChildren<CharacterView>().Body;

        private static Seat SeatNamed(string id) => UnityEngine.Object.FindObjectsByType<Seat>(FindObjectsInactive.Exclude).Single(s => s.Id == id);
        private static WorldObject ObjectNamed(string prefix) => UnityEngine.Object.FindObjectsByType<WorldObject>(FindObjectsInactive.Exclude).First(o => o.Id.StartsWith(prefix, StringComparison.Ordinal));
        private static VillageResident Resident(string id) => UnityEngine.Object.FindObjectsByType<VillageResident>(FindObjectsInactive.Exclude).Single(r => r.Id == id);

        /// <summary>Waits for a condition of the game, never for an arbitrary delay; fails with the reason after a bound.</summary>
        private static IEnumerator Until(Func<bool> condition, float seconds, string reason)
        {
            for (float left = seconds; !condition(); left -= Time.deltaTime)
            {
                Assert.That(left, Is.GreaterThan(0f), reason);
                yield return null;
            }
        }

        /// <summary>A saved profile, as after the character creator: saving then reloading reads the disk.</summary>
        private IEnumerator StartProfile()
        {
            Domain.Character.CharacterName.TryParse("Nour", out Domain.Character.CharacterName name);
            Context.StartNew(name, Context.Assets.Characters.Schema.Default);
            yield return SceneManager.LoadSceneAsync("Brumeval");
            yield return Reconnect();
        }

        /// <summary>In front of an object, facing it, so that the camera looks at it.</summary>
        private IEnumerator Face(Vector3 target, Vector3 side, float distance) => StandNear(target, Vector3.ProjectOnPlane(side, Vector3.up), distance);

        // ------------------------------------------------------------ sitting

        [UnityTest, Timeout(90000)]
        public IEnumerator ThePlayerSitsBesideAResidentAndStandsUpWithEscape()
        {
            yield return Until(() => Places.OwnerOf(BenchLeft) == "alba" && Resident("alba").IsSeated, 30f, "Alba sits on her bench");
            Seat taken = SeatNamed(BenchLeft), free = SeatNamed(BenchRight);
            yield return Face(taken.FocusPoint, taken.transform.forward, 1.1f);
            Assert.That(Hud.PromptText, Is.Not.EqualTo("E S'asseoir"), "Alba's place is never offered: " + Hud.PromptText);
            Assert.That(taken.IsRefused && taken.PromptKey == "interaction.seat_taken");
            Assert.That(taken.TryReserve(PlayerCarrier.Actor), Is.False);

            yield return Face(free.FocusPoint, free.transform.forward, 1.1f);
            Assert.That(Hud.PromptText, Is.EqualTo("E S'asseoir"));
            yield return Tap(Keys.eKey);
            yield return Until(() => Body.Animator.GetCurrentAnimatorStateInfo(0).IsName("Seated"), 4f, "Seated");
            Assert.That(Places.OwnerOf(BenchRight), Is.EqualTo(PlayerCarrier.Actor));
            Vector3 thigh = Body.Animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;
            Assert.That(thigh.y - free.Surface.y, Is.InRange(0f, 0.22f), "The pelvis rests on the bench");
            Vector3 seated = Position;
            yield return Hold(0.5f, Keys.wKey);
            Assert.That(Vector3.Distance(Position, seated), Is.LessThan(0.05f), "No walking away while seated");
            yield return Tap(Keys.escapeKey);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring), "Escape stands up instead of pausing");
            yield return Until(() => !Interactor.IsSeated, 3f, "Stood up");
            Assert.That(Places.IsFree(BenchRight));
            Assert.That(Motor.MovementLocked, Is.False);
            yield return Hold(0.6f, Keys.sKey);
            Assert.That(Vector3.Distance(Position, seated), Is.GreaterThan(0.4f));
        }

        [UnityTest]
        public IEnumerator WalkingIntoFurnitureNeitherClimbsItNorSits()
        {
            foreach (Seat seat in new[] { SeatNamed(BenchRight), SeatNamed("seat.fountain.2") })
            {
                yield return Face(seat.FocusPoint, seat.transform.forward, 1.6f);
                float ground = Position.y;
                yield return Hold(1.5f, Keys.wKey);
                Assert.That(Position.y - ground, Is.LessThan(0.2f), seat.Id + ": the seat is not a step");
                Assert.That(Interactor.IsSeated, Is.False, "Sitting needs the action, never a collision");
                Assert.That(Motor.IsGrounded);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ThePlayerSitsOnABenchByTheFountain()
        {
            Seat rim = SeatNamed("seat.fountain.2");
            yield return Face(rim.FocusPoint, rim.transform.forward, 1.2f);
            Assert.That(Interactor.Target, Is.SameAs(rim), "Target " + Interactor.Target + ", obstacle " + rim.ApproachObstacle() + ", owner " + rim.Occupant);
            yield return Tap(Keys.eKey);
            yield return Until(() => Body.Animator.GetCurrentAnimatorStateInfo(0).IsName("Seated"), 4f, "Seated by the fountain, at " + Position + ", approach " + rim.Approach);
            Vector3 thigh = Body.Animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position;
            Assert.That(thigh.y - rim.Surface.y, Is.InRange(0f, 0.22f));
        }

        // ------------------------------------------------------------ chairs

        [UnityTest, Timeout(120000)]
        public IEnumerator AChairIsMovedTurnedSatOnAndRemembered()
        {
            yield return StartProfile();
            WorldObject chair = UnityEngine.Object.FindObjectsByType<WorldObject>(FindObjectsInactive.Exclude)
                .Where(o => o.Kind == ObjectKind.Movable && o.transform.position.y > -1f).OrderBy(o => (o.transform.position - new Vector3(-9.2f, 0f, 5.2f)).sqrMagnitude).First();
            Seat seat = chair.GetComponentInChildren<Seat>();
            string id = chair.Id;
            Pose authored = Objects[id].Pose;
            yield return Face(seat.FocusPoint, seat.transform.forward, 1.1f);
            Assert.That(Hud.Offer.Secondary, Is.EqualTo("interaction.move_chair"));
            yield return Tap(Keys.fKey);
            Assert.That(Carrier.Held, Is.SameAs(chair));
            Assert.That(Objects[id].Holder, Is.EqualTo(PlayerCarrier.Actor));
            yield return Tap(Keys.rKey);
            // Carried to the open square, away from the table.
            yield return StandAt(-6.5f, 8f, 0f);
            yield return Until(() => Carrier.Candidate.Valid, 2f, "A free place to set the chair down: " + Carrier.Candidate);
            yield return Tap(Keys.eKey);
            Assert.That(Carrier.IsCarrying, Is.False);
            Pose moved = Objects[id].Pose;
            Assert.That(moved, Is.Not.EqualTo(authored));
            Assert.That(Vector3.Distance(chair.transform.position, new Vector3(moved.X, moved.Y, moved.Z)), Is.LessThan(0.01f));

            // The seat followed the chair.
            yield return Face(seat.FocusPoint, seat.transform.forward, 1.1f);
            Assert.That(Hud.PromptText, Is.EqualTo("E S'asseoir"), "In front of the moved chair: " + seat.ApproachObstacle());
            yield return Tap(Keys.eKey);
            yield return Until(() => Body.Animator.GetCurrentAnimatorStateInfo(0).IsName("Seated"), 4f, "Seated on the moved chair");
            yield return Tap(Keys.spaceKey);
            yield return Until(() => !Interactor.IsSeated, 3f, "Stood up");

            Game.Save();
            yield return Quit();
            Assert.That(GameContext.Ensure(Resources.FindObjectsOfTypeAll<GameAssets>().First()).Continue(), Is.EqualTo(ContinueResult.Ready));
            yield return SceneManager.LoadSceneAsync("Brumeval");
            yield return Reconnect();
            WorldObject[] copies = UnityEngine.Object.FindObjectsByType<WorldObject>(FindObjectsInactive.Include).Where(o => o.Id == id).ToArray();
            Assert.That(copies, Has.Length.EqualTo(1), "Never duplicated");
            Assert.That(Vector3.Distance(copies[0].transform.position, new Vector3(moved.X, moved.Y, moved.Z)), Is.LessThan(0.01f), "Remembered after a restart");
        }

        [UnityTest]
        public IEnumerator AnOccupiedChairCannotBeMoved()
        {
            Seat seat = SeatNamed(BenchLeft);
            Places.TryReserve(seat.Id, "alba");
            Assert.That(seat.SecondaryPromptKey, Is.Null, "A bench never moves");
            WorldObject chair = UnityEngine.Object.FindObjectsByType<WorldObject>(FindObjectsInactive.Exclude).First(o => o.Kind == ObjectKind.Movable);
            Seat chairSeat = chair.GetComponentInChildren<Seat>();
            Places.TryReserve(chairSeat.Id, "mira");
            Assert.That(chairSeat.SecondaryPromptKey, Is.Null);
            Assert.That(Carrier.TryTake(chair), Is.False);
            yield break;
        }

        // ------------------------------------------------------------ carrying

        [UnityTest, Timeout(120000)]
        public IEnumerator AJarIsCarriedToATableAndExistsOnceAfterReloading()
        {
            yield return StartProfile();
            WorldObject jar = UnityEngine.Object.FindObjectsByType<WorldObject>(FindObjectsInactive.Exclude)
                .Where(o => o.Id.StartsWith("object.jar.", StringComparison.Ordinal)).OrderBy(o => (o.transform.position - new Vector3(-6.6f, 0f, -3.6f)).sqrMagnitude).First();
            PlacementSurface table = UnityEngine.Object.FindObjectsByType<PlacementSurface>(FindObjectsInactive.Exclude)
                .OrderBy(t => (t.transform.position - new Vector3(-9.4f, 0f, 3.6f)).sqrMagnitude).First();
            yield return Face(jar.FocusPoint, Vector3.back, 1.2f);
            Assert.That(Hud.PromptText, Is.EqualTo("E Ramasser la jarre"));
            yield return Tap(Keys.eKey);
            Assert.That(Carrier.Held, Is.SameAs(jar));
            Assert.That(Objects.TryTake(jar.Id, "mira"), Is.EqualTo(TakeResult.AlreadyCarried), "One owner at a time");
            Assert.That(Hud.Offer.Rotate, Is.EqualTo("interaction.rotate"));
            Assert.That(Hud.Offer.Cancel, Is.EqualTo("interaction.put_back"));
            Assert.That(Motor.JumpLocked, "Hands full: no jumping");

            Vector3 top = table.Box.bounds.center;
            yield return StandNear(top, Vector3.ProjectOnPlane(table.transform.position - new Vector3(-12f, 0f, 3.6f), Vector3.up), 1.25f);
            yield return Until(() => Carrier.Candidate.Valid && Carrier.Candidate.Surface == table.Id, 2f, "The table top is offered: " + Carrier.Candidate);
            yield return Tap(Keys.eKey);
            Assert.That(Carrier.IsCarrying, Is.False);
            Assert.That(Objects[jar.Id].Surface, Is.EqualTo(table.Id));
            Assert.That(jar.transform.position.y, Is.EqualTo(table.Top).Within(0.02f), "Standing on the top, neither floating nor sunk");

            Game.Save();
            string id = jar.Id;
            yield return Quit();
            Assert.That(GameContext.Ensure(Resources.FindObjectsOfTypeAll<GameAssets>().First()).Continue(), Is.EqualTo(ContinueResult.Ready));
            yield return SceneManager.LoadSceneAsync("Brumeval");
            yield return Reconnect();
            WorldObject[] copies = UnityEngine.Object.FindObjectsByType<WorldObject>(FindObjectsInactive.Include).Where(o => o.Id == id).ToArray();
            Assert.That(copies, Has.Length.EqualTo(1));
            Assert.That(Context.State.Objects[id].Surface, Is.EqualTo(table.Id));
            Assert.That(Context.State.Objects.CarriedBy(PlayerCarrier.Actor), Is.Null);
        }

        [UnityTest]
        public IEnumerator RefusedPlacesKeepTheObjectAndEscapePutsItBack()
        {
            WorldObject jar = ObjectNamed("object.jar.");
            Vector3 start = jar.transform.position;
            Assert.That(Carrier.TryTake(jar));
            Door door = UnityEngine.Object.FindAnyObjectByType<Door>();
            yield return Face(door.FocusPoint, door.transform.forward, 1.3f);
            yield return Until(() => Carrier.Candidate.RefusalKey != null, 2f, "Refused in the doorway");
            Assert.That(Carrier.Candidate.RefusalKey, Is.EqualTo("interaction.refused.doorway").Or.EqualTo("interaction.refused.blocked"), Carrier.Candidate.ToString());
            yield return Tap(Keys.eKey);
            Assert.That(Carrier.Held, Is.SameAs(jar), "Still in hand");
            Assert.That(Hud.PromptText, Does.Not.StartWith("E "), "A refusal is shown without a control");

            yield return Tap(Keys.escapeKey);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring), "Escape puts the object back before opening the pause menu");
            Assert.That(Carrier.IsCarrying, Is.False);
            yield return null;
            Assert.That(Vector3.Distance(jar.transform.position, start), Is.LessThan(0.01f));
        }

        // ------------------------------------------------------------ water

        [UnityTest, Timeout(60000)]
        public IEnumerator ThePlayerDrinksAtTheStreamAndAtTheFountain()
        {
            foreach (string prefix in new[] { "water.stream.", "water.fountain." })
            {
                WaterSpot spot = UnityEngine.Object.FindObjectsByType<WaterSpot>(FindObjectsInactive.Exclude).First(s => s.Id.StartsWith(prefix, StringComparison.Ordinal));
                yield return Face(spot.Stand, -spot.transform.forward, 1.3f);
                Assert.That(Hud.PromptText, Is.EqualTo("E Boire"), prefix + " target " + Interactor.Target + " offer " + Hud.Offer.Primary + "/" + Hud.Offer.Secondary);
                yield return Tap(Keys.eKey);
                yield return Until(() => Interactor.IsGathering, 3f, prefix + ": walks to the water and starts drinking (busy " + Interactor.IsBusy + ", at " + Position + ", stand " + spot.Stand + ")");
                Assert.That(Motor.MovementLocked);
                Assert.That(Places.OwnerOf(spot.Id), Is.EqualTo(PlayerCarrier.Actor));
                Assert.That(Vector3.Distance(Position, spot.Stand), Is.LessThan(0.2f), "Drinks from the bank, not from the water");
                yield return Until(() => spot.GetComponentInChildren<ParticleSystem>().isPlaying, 3f, "The water ripples");
                yield return Until(() => !Interactor.IsBusy, 4f, "Finished");
                Assert.That(Motor.MovementLocked, Is.False);
                Assert.That(Places.IsFree(spot.Id));
            }
        }

        [UnityTest]
        public IEnumerator NobodyDrinksWithFullHands()
        {
            Assert.That(Carrier.TryTake(ObjectNamed("object.mug.")));
            WaterSpot spot = UnityEngine.Object.FindObjectsByType<WaterSpot>(FindObjectsInactive.Exclude).First();
            yield return Face(spot.Stand, -spot.transform.forward, 1.3f);
            Assert.That(Interactor.Target, Is.Null);
            Assert.That(Hud.Offer.Primary, Does.StartWith("interaction.put_down").Or.StartWith("interaction.refused"));
        }

        // ------------------------------------------------------------ residents

        [UnityTest, Timeout(90000)]
        public IEnumerator ResidentsGreetInTheChosenLanguageWithoutStoppingThePlayer()
        {
            // At noon: the words of the morning and the evening are tested in the domain.
            Context.State.Clock.MinuteOfDay = 12f * 60f;
            (string resident, int language, string words)[] cases = { ("orin", 0, "Bonjour !"), ("mael", 1, "Hello!"), ("tobias", 2, "¡Hola!") };
            foreach ((string id, int language, string words) in cases)
            {
                Context.Settings.Set(SettingId.Language, language);
                VillageResident resident = Resident(id);
                yield return Until(() => resident.Routine?.Phase == ResidentPhase.Performing, 30f, id + " is at work");
                yield return Face(resident.FocusPoint, Vector3.zero - resident.transform.position, 3f);
                string name = Context.Texts.Get(resident.NameKey);
                yield return Until(() => Hud.SubtitleText.StartsWith(name) && Hud.SubtitleText.Contains(words), 8f, id + " says " + words);
                Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring), "A greeting never opens a dialogue");
                Assert.That(Motor.MovementLocked, Is.False);
                Assert.That(Context.State.Greetings.HasMet(id));
                yield return StandAt(-1.5f, -47f, 0f);
                yield return Seconds(7f);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TalkingToAResidentAsksTheirQuestionsAndGivesTheCameraBack()
        {
            Context.State.Clock.MinuteOfDay = 12f * 60f;
            VillageResident orin = Resident("orin");
            yield return Until(() => orin.Routine?.Phase == ResidentPhase.Performing, 30f, "Orin is at work");
            yield return Face(orin.FocusPoint, Vector3.zero - orin.transform.position, 1.6f);
            yield return Until(() => Interactor.Target == (IInteractable)orin, 3f, "Orin is the target");
            yield return Tap(Keys.eKey);
            yield return Seconds(0.3f);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Dialogue));
            Assert.That(Hud.Dialogue.Text, Is.EqualTo(Context.Texts.Get("resident.orin.reply")));
            Assert.That(orin.IsTalking, "Orin stays to talk");
            yield return RealSeconds(0.8f);
            Choose(Hud.Kit, "choice-1");
            Assert.That(Hud.Dialogue.Text, Does.StartWith("Au remous sous le pont"));
            yield return RealSeconds(0.8f);
            Choose(Hud.Kit, "choice-1");
            yield return Seconds(0.3f);
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring), "Goodbye ends it");
            Assert.That(Hud.Dialogue.IsOpen, Is.False);
            yield return Seconds(2f);
            Assert.That(orin.IsTalking, Is.False, "Orin goes back to work");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AResidentGreetsOnceThenAnswersTheWaveAsAnAcquaintance()
        {
            // At noon: the words of the morning and the evening are tested in the domain.
            Context.State.Clock.MinuteOfDay = 12f * 60f;
            VillageResident lina = Resident("lina");
            yield return Until(() => lina.Routine?.Phase == ResidentPhase.Performing, 30f, "Lina is at work");
            yield return Face(lina.FocusPoint, lina.transform.forward, 2.5f);
            yield return Until(() => Hud.SubtitleText == "Lina Bonjour !", 6f, "Lina greets the newcomer");
            // Subtitles follow real time, so that they also fade during a pause.
            yield return RealSeconds(4f);
            Assert.That(Hud.SubtitleText, Is.Empty);
            yield return Seconds(7f);
            Assert.That(Hud.SubtitleText, Is.Empty, "Not repeated while the player stays");
            yield return Tap(Keys.gKey);
            yield return Until(() => Hud.SubtitleText == "Lina Heureux de te revoir !", 3f, "Lina answers the wave");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator KnockingBringsTheResidentWhoIsHome()
        {
            Door inn = UnityEngine.Object.FindObjectsByType<Door>(FindObjectsInactive.Exclude).Single(d => d.Id == "brumeval.inn.door");
            yield return Face(inn.FocusPoint, inn.transform.forward, 1.4f);
            Assert.That(Hud.Offer.Secondary, Is.EqualTo("interaction.knock"));
            yield return Tap(Keys.fKey);
            yield return Until(() => Hud.SubtitleText.Contains("Personne ne répond."), 2f, "Nobody lives at the inn");

            VillageResident mira = Resident("mira");
            yield return Until(() => mira.Routine?.Phase == ResidentPhase.Performing && mira.Routine.Activity == ResidentActivity.Inside, 40f, "Mira is home");
            Door home = UnityEngine.Object.FindObjectsByType<Door>(FindObjectsInactive.Exclude).Single(d => d.Id == mira.HomeDoor);
            yield return Face(home.FocusPoint, home.transform.forward, 1.6f);
            yield return Tap(Keys.fKey);
            yield return Until(() => Hud.SubtitleText.Contains("J'arrive !"), 2f, "Mira answers");
            yield return Until(() => home.Phase == Domain.Interaction.DoorPhase.Open, 3f, "And opens");
        }
    
        /// <summary>Not a check: prints what every resident does for forty seconds.</summary>
        [UnityTest, Explicit, Timeout(120000)]
        public IEnumerator TraceResidents()
        {
            var log = new System.Text.StringBuilder();
            for (int second = 0; second < 40; second++)
            {
                foreach (VillageResident r in UnityEngine.Object.FindObjectsByType<VillageResident>(FindObjectsInactive.Exclude))
                    log.AppendLine($"{second,2}s {r.Id,-7} {r.Routine?.Phase,-10} {r.Routine?.Activity,-8} {r.Routine?.Destination,-28} at {r.transform.position} seated {r.IsSeated} hidden {r.IsHidden} gaveUp {r.Routine?.GivenUp}");
                yield return Seconds(1f);
            }
            System.IO.File.WriteAllText("Logs/residents.txt", log.ToString());
        }
    }
}
