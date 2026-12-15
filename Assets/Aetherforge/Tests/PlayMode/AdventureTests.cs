using System.Collections;
using System.Linq;
using Aetherforge.Audio;
using Aetherforge.Character;
using Aetherforge.Domain.Creatures;
using Aetherforge.Domain.Flow;
using Aetherforge.Domain.Inventory;
using Aetherforge.Domain.Quests;
using Aetherforge.Domain.World;
using Aetherforge.Domain.Interaction;
using Aetherforge.Interaction;
using Aetherforge.Session;
using Aetherforge.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>Door, chest, Elwen, quest, clothes and creature, played through the controls.</summary>
    public sealed class AdventureTests : BrumevalSession
    {
        // These tests watch the modular garments and hair of the creator on the player: they run on the modular body,
        // which stays the player's option until the realistic Aubin learns modular clothing (phase 2.8.3D).
        protected override void Prepare() => Store.SetNumber(Aetherforge.Flow.GameInstaller.LegacyBody, 1f);

        private const string Quest = "quest.whispers_of_the_arch";
        private static readonly ItemId Reward = new ItemId("equipment.scarf.brumeval");

        private Door Door => GameObject.Find("Life/WorkshopDoor").GetComponent<Door>();
        private Chest Chest => Object.FindAnyObjectByType<Chest>();
        private BridgeGuardian Elwen => Object.FindAnyObjectByType<BridgeGuardian>();
        private QuestLog Quests => Context.State.Quests;
        private CharacterBody Body => Motor.GetComponentInChildren<CharacterView>().Body;

        private IEnumerator TalkToElwen()
        {
            // Twice: she may have taken a step while the player was landing.
            yield return StandNear(Elwen.transform.position, new Vector3(-1f, 0f, -0.6f), 1.6f);
            yield return StandNear(Elwen.transform.position, new Vector3(-1f, 0f, -0.6f), 1.5f);
            Assert.That(Hud.PromptText, Does.EndWith("Parler à Elwen"));
            yield return Tap(Keys.eKey);
            yield return null;
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Dialogue));
        }

        // ------------------------------------------------------------ door and building

        [UnityTest]
        public IEnumerator SouthGateLeavesTheMainRoadOpen()
        {
            GameObject gate = GameObject.Find("PorteDesVeilleurs");
            Assert.That(gate, Is.Not.Null);
            yield return StandAt(-0.75f, -23.5f, 0f);
            yield return Hold(2f, Keys.wKey);
            Assert.That(Position.z, Is.GreaterThan(-15f));
            Assert.That(Motor.IsGrounded);
        }

        [UnityTest]
        public IEnumerator WorkshopMirrorEditsTheCurrentCharacterAndReturnsToTheSamePlace()
        {
            GameObject mirror = GameObject.Find("WorkshopMirror");
            Assert.That(mirror, Is.Not.Null);
            yield return StandNear(mirror.transform.position, mirror.transform.forward, 1.2f);
            Assert.That(Hud.PromptText, Does.EndWith("mon apparence"));
            Vector3 start = Position;
            var state = Context.State;
            string id = Context.Profile.Id;
            yield return Tap(Keys.eKey);
            yield return AwaitScene("Title");
            var title = Object.FindAnyObjectByType<Aetherforge.Title.TitleScreen>();
            Assert.That(title.Creator.IsOpen);
            title.Creator.ShowCategory(Aetherforge.Domain.Character.AppearanceCategory.Hair);
            Choose(title.Kit, "hair.style=long");
            Choose(title.Kit, "creator-confirm");
            yield return AwaitScene("Brumeval");
            yield return Reconnect();
            Assert.That(Context.Profile.Id, Is.EqualTo(id));
            Assert.That(Context.State, Is.SameAs(state));
            Assert.That(Body.IsShown("Hair_Long"));
            Assert.That(Vector3.Distance(Position, start), Is.LessThan(0.25f));
        }

        private static IEnumerator AwaitScene(string name)
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().name != name)
            {
                Assert.That(Time.realtimeSinceStartup, Is.LessThan(deadline), name);
                yield return null;
            }
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator EveryHouseCanBeEnteredAndLeftThroughItsOwnDoor()
        {
            foreach (string houseName in new[] { "Inn", "ArtisanWorkshop", "WeaverHouse", "MillerHouse", "GateHouse" })
            {
                Transform house = GameObject.Find(houseName).transform;
                Transform doorway = house.Find("Doorway");
                Assert.That(doorway, Is.Not.Null, houseName);
                Assert.That(house.Find("Interior"), Is.Not.Null, houseName);
                yield return StandNear(doorway.position, doorway.forward, 1.4f);
                Assert.That(Interactor.Target, Is.InstanceOf<Door>(), houseName);
                yield return Tap(Keys.eKey);
                yield return Seconds(1.6f);
                yield return Hold(0.8f, Keys.wKey);
                Assert.That(Vector3.Dot(Position - doorway.position, doorway.forward), Is.LessThan(-0.5f), houseName);
                yield return Hold(1.2f, Keys.sKey);
                Assert.That(Vector3.Dot(Position - doorway.position, doorway.forward), Is.GreaterThan(0.5f), houseName);
            }
        }

        [UnityTest]
        public IEnumerator TheDoorLetsThePlayerInAndOut()
        {
            yield return StandNear(Door.transform.position, Door.transform.forward, 1.4f);
            Assert.That(Hud.PromptText, Is.EqualTo("E Ouvrir"));
            Vector3 outside = Position;
            yield return Hold(0.8f, Keys.wKey);
            Assert.That(Vector3.Dot(Position - Door.transform.position, Door.transform.forward), Is.GreaterThan(0.2f), "A closed door is solid");
            yield return StandNear(Door.transform.position, Door.transform.forward, 1.4f);
            yield return Tap(Keys.eKey);
            yield return Tap(Keys.eKey);
            yield return Seconds(1.6f);
            Assert.That(Door.Phase, Is.EqualTo(DoorPhase.Open), "A second press during the movement is ignored");
            Assert.That(Hud.PromptText, Is.EqualTo("E Fermer"));
            yield return Hold(0.8f, Keys.wKey);
            Assert.That(Vector3.Dot(Position - Door.transform.position, Door.transform.forward), Is.LessThan(-0.8f), "Inside");
            Assert.That(Motor.IsGrounded);
            Assert.That(Motor.GetComponent<FootstepAudio>().LastSurface, Is.EqualTo(GroundSurface.Wood));
            yield return Hold(1.2f, Keys.sKey);
            Assert.That(Vector3.Distance(Position, outside), Is.LessThan(2.5f), "Outside again");
        }

        [UnityTest]
        public IEnumerator ClosingTheDoorOnThePlayerOpensItAgain()
        {
            yield return StandNear(Door.transform.position, Door.transform.forward, 1.4f);
            yield return Tap(Keys.eKey);
            yield return Seconds(1.6f);
            // In the doorway, in the path of the leaf.
            Vector3 inWay = Door.transform.position - Door.transform.forward * 0.45f;
            yield return StandAt(inWay.x, inWay.z, Door.transform.eulerAngles.y);
            if (Hud.IsPromptVisible) yield return Tap(Keys.eKey);
            yield return Seconds(2.5f);
            Assert.That(Door.Phase, Is.EqualTo(DoorPhase.Open));
            yield return Hold(1f, Keys.wKey);
            Assert.That(Vector3.Dot(Position - Door.transform.position, Door.transform.forward), Is.GreaterThan(0.5f), "Never trapped");
        }

        [UnityTest]
        public IEnumerator TheChestGivesItsContentOnce()
        {
            Vector3 side = Vector3.ProjectOnPlane(Door.transform.right, Vector3.up) * 1f;
            Vector3 chest = Chest.transform.position;
            if (Vector3.Dot(side, Door.transform.position - chest) < 0f) side = -side;
            yield return StandNear(chest, side, 1.25f);
            Assert.That(Hud.PromptText, Does.EndWith("Ouvrir un coffre"));
            yield return Tap(Keys.eKey);
            yield return Seconds(1.8f);
            Assert.That(Context.State.Inventory.QuantityOf(new ItemId("equipment.back.satchel")), Is.EqualTo(1));
            Assert.That(Context.State.Inventory.QuantityOf(new ItemId("equipment.hands.artisan")), Is.EqualTo(1));
            Assert.That(Hud.PromptText, Does.Not.EndWith("Ouvrir un coffre"), "An opened chest is no longer offered");
            yield return Tap(Keys.eKey);
            yield return Seconds(1.2f);
            Assert.That(Context.State.Inventory.Slots.Count(s => !s.IsEmpty), Is.EqualTo(2));
        }

        // ------------------------------------------------------------ Elwen and the quest

        [UnityTest]
        public IEnumerator TheDialogueHoldsThePlayerAndGivesElwenBackToHerRoutine()
        {
            yield return TalkToElwen();
            Assert.That(Hud.Dialogue.Text, Does.StartWith("Tu es nouveau dans la vallée"));
            Assert.That(Elwen.Phase, Is.EqualTo(GuardianPhase.Dialogue));
            Vector3 start = Position;
            yield return Hold(0.4f, Keys.wKey);
            Assert.That(Vector3.Distance(Position, start), Is.LessThan(0.02f));
            yield return Tap(Keys.escapeKey);
            yield return null;
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring));
            Assert.That(Hud.Dialogue.IsOpen, Is.False);
            Assert.That(Elwen.Phase, Is.Not.EqualTo(GuardianPhase.Dialogue));
            Assert.That(Quests.StatusOf(Quest), Is.EqualTo(QuestStatus.Available), "Leaving is not accepting");
            yield return StandAt(0f, -20f, 180f);
            yield return Seconds(3f);
            Assert.That(Elwen.Phase, Is.EqualTo(GuardianPhase.WalkToPoint).Or.EqualTo(GuardianPhase.ObserveEnvironment).Or.EqualTo(GuardianPhase.Idle));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator TheQuestIsPlayableFromTheFirstWordToTheNewScarf()
        {
            yield return TalkToElwen();
            yield return Answer(0);
            yield return Answer(0);
            Assert.That(Quests.StatusOf(Quest), Is.EqualTo(QuestStatus.Active));
            Assert.That(Quests.StepOf(Quest), Is.EqualTo(QuestStep.Explore));
            Assert.That(Flow.Mode, Is.EqualTo(GameMode.Exploring));
            yield return StandAtShard();
            Assert.That(Quests.StepOf(Quest), Is.EqualTo(QuestStep.Collect));
            yield return Tap(Keys.eKey);
            yield return Seconds(1.4f);
            Assert.That(Shards, Is.EqualTo(1));
            Assert.That(Quests.StatusOf(Quest), Is.EqualTo(QuestStatus.ReadyToTurnIn));
            yield return TalkToElwen();
            yield return Answer(0);
            Assert.That(Quests.StatusOf(Quest), Is.EqualTo(QuestStatus.Completed));
            Assert.That(Shards, Is.Zero);
            Assert.That(Context.State.Inventory.QuantityOf(Reward), Is.EqualTo(1));
            yield return Answer(0);

            yield return TalkToElwen();
            Assert.That(Hud.Dialogue.Text, Does.StartWith("Le fragment murmure toujours"));
            yield return Answer(0);
            Assert.That(Context.State.Inventory.QuantityOf(Reward), Is.EqualTo(1), "The reward is given once");

            yield return Tap(Keys.iKey);
            Choose(Hud.Kit, "cell-0");
            yield return null;
            Assert.That(Context.State.Equipment[EquipmentSlot.Scarf].Item, Is.EqualTo(Reward));
            Assert.That(Body.IsShown("Scarf_Brumeval"));
            Assert.That(Body.IsShown("Scarf_Traveler"), Is.False);
            Assert.That(Context.State.Inventory.QuantityOf(new ItemId("equipment.scarf.traveler")), Is.EqualTo(1), "The previous scarf goes back to the bag");
        }

        [UnityTest]
        public IEnumerator AFragmentFoundBeforeMeetingElwenCounts()
        {
            yield return StandAtShard();
            yield return Tap(Keys.eKey);
            yield return Seconds(1.4f);
            yield return TalkToElwen();
            yield return Answer(0);
            Assert.That(Quests.StatusOf(Quest), Is.EqualTo(QuestStatus.ReadyToTurnIn));
            yield return Answer(0);
            yield return Answer(0);
            Assert.That(Quests.StatusOf(Quest), Is.EqualTo(QuestStatus.Completed));
        }

        [UnityTest]
        public IEnumerator AFullBagRefusesTheRewardWithoutTakingTheFragment()
        {
            yield return StandAtShard();
            yield return Tap(Keys.eKey);
            yield return Seconds(1.4f);
            int capacity = Context.State.Inventory.Slots.Count * 99;
            Context.State.Inventory.Add(Shard, capacity - 1);
            yield return TalkToElwen();
            yield return Answer(0);
            yield return Answer(0);
            yield return Answer(0);
            Assert.That(Quests.StatusOf(Quest), Is.EqualTo(QuestStatus.ReadyToTurnIn));
            Assert.That(Shards, Is.EqualTo(capacity));
            Assert.That(Context.State.Inventory.QuantityOf(Reward), Is.Zero);
            yield return Seconds(0.3f);
            Assert.That(Hud.ToastText, Is.Not.Empty);
        }

        // ------------------------------------------------------------ clothes

        [UnityTest]
        public IEnumerator EquipmentMovesBetweenTheBagAndTheBody()
        {
            yield return Tap(Keys.iKey);
            Assert.That(Hud.Book.IsOpen);
            Choose(Hud.Kit, "slot-Scarf");
            yield return null;
            Assert.That(Body.IsShown("Scarf_Traveler"), Is.False);
            Assert.That(Context.State.Inventory.QuantityOf(new ItemId("equipment.scarf.traveler")), Is.EqualTo(1));
            Choose(Hud.Kit, "slot-Torso");
            yield return null;
            Assert.That(Body.IsShown("Apprentice_Torso"), "Never undressed");
            Choose(Hud.Kit, "cell-0");
            yield return null;
            Assert.That(Body.IsShown("Scarf_Traveler"));
            Assert.That(Context.State.Inventory.Slots.All(s => s.IsEmpty));
        }

        [UnityTest]
        public IEnumerator TheMirrorCameraOnlyWorksWhileItIsVisible()
        {
            Camera mirror = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Single(c => c.targetTexture != null);
            Assert.That(mirror.enabled, Is.False);
            yield return Tap(Keys.iKey);
            Assert.That(mirror.enabled);
            yield return Tap(Keys.jKey);
            Assert.That(mirror.enabled, Is.False, "The journal does not show the character");
            yield return Tap(Keys.pKey);
            Assert.That(mirror.enabled);
            yield return Tap(Keys.escapeKey);
            Assert.That(mirror.enabled, Is.False);
        }

        // ------------------------------------------------------------ creature

        [UnityTest]
        public IEnumerator TheLumelinFleesARunnerAndStaysInItsClearing()
        {
            Lumelin lumelin = Object.FindAnyObjectByType<Lumelin>();
            yield return StandNear(lumelin.transform.position, new Vector3(0.3f, 0f, -1f), 6f);
            Press(Keys.wKey);
            bool fled = false;
            for (int i = 0; i < 100 && !fled; i++)
            {
                yield return null;
                fled = lumelin.Phase == LumelinPhase.MoveAway;
            }
            Release(Keys.wKey);
            Assert.That(fled);
            for (int i = 0; i < 600; i++)
            {
                yield return null;
                Vector3 offset = lumelin.transform.position - lumelin.Home;
                Assert.That(new Vector2(offset.x, offset.z).magnitude, Is.LessThan(lumelin.Territory * 1.2f + 3.5f));
            }
        }

        // ------------------------------------------------------------ persistence

        [UnityTest, Timeout(120000)]
        public IEnumerator ProgressSurvivesARestart()
        {
            Domain.Character.CharacterName.TryParse("Nour", out Domain.Character.CharacterName name);
            Context.StartNew(name, Context.Assets.Characters.Schema.Default);
            yield return SceneManager.LoadSceneAsync("Brumeval");
            yield return Reconnect();
            yield return TalkToElwen();
            yield return Answer(0);
            yield return Answer(0);
            yield return StandAtShard();
            yield return Tap(Keys.eKey);
            yield return Seconds(1.6f);
            Vector3 place = Position;
            Game.Save();

            GameAssets assets = Context.Assets;
            yield return Quit();
            Assert.That(GameContext.Ensure(assets).Continue(), Is.EqualTo(ContinueResult.Ready));
            yield return SceneManager.LoadSceneAsync("Brumeval");
            yield return Reconnect();
            Assert.That(Vector3.Distance(Position, place), Is.LessThan(0.3f));
            Assert.That(Shards, Is.EqualTo(1));
            Assert.That(Pickup.IsAvailable, Is.False, "A gathered crystal does not come back");
            Assert.That(Quests.StatusOf(Quest), Is.EqualTo(QuestStatus.ReadyToTurnIn));
        }
    }
}
