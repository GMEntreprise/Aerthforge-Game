using System.Linq;
using Aetherforge.Domain.Dialogue;
using NUnit.Framework;

namespace Aetherforge.Tests
{
    public sealed class ResidentDialogueTests
    {
        private static DialogueRunner Runner(out bool[] ended)
        {
            var flag = new bool[1];
            var runner = new DialogueRunner(ResidentDialogue.Build("lina"), _ => true, _ => true);
            runner.Ended += () => flag[0] = true;
            ended = flag;
            return runner;
        }

        [Test]
        public void AResidentAnswersInTheirOwnWordsThenOffersTheQuestions()
        {
            DialogueRunner runner = Runner(out _);
            runner.Start(ResidentDialogue.Opening);
            Assert.That(runner.Node.TextKey, Is.EqualTo("resident.lina.reply"));
            Assert.That(runner.Choices.Select(c => c.TextKey), Is.EqualTo(new[] { "resident.about_bethel", "resident.where_fish", "resident.need_help", "resident.goodbye" }));
        }

        [Test]
        public void EveryAnswerLeadsBackToTheQuestionsOrToGoodbye()
        {
            DialogueRunner runner = Runner(out bool[] ended);
            runner.Start(ResidentDialogue.Opening);
            runner.Choose(1);
            Assert.That(runner.Node.TextKey, Is.EqualTo("resident.fish_answer"));
            runner.Choose(0);
            Assert.That(runner.Node.TextKey, Is.EqualTo("resident.greeting"));
            runner.Choose(0);
            Assert.That(runner.Node.TextKey, Is.EqualTo("resident.bethel_answer"));
            runner.Choose(1);
            Assert.That(ended[0], "Goodbye ends the conversation");
        }
    }
}
