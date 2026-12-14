namespace Aetherforge.Domain.Dialogue
{
    /// <summary>
    /// The everyday conversation with a resident (level 2): their own line, then the questions anyone may ask —
    /// about Béthel, where to fish, whether they need help — answered, and back to the questions until goodbye.
    /// </summary>
    public static class ResidentDialogue
    {
        public const string Opening = "hello";

        public static DialogueGraph Build(string resident)
        {
            DialogueChoice[] Questions() => new[]
            {
                new DialogueChoice("resident.about_bethel", "bethel"),
                new DialogueChoice("resident.where_fish", "fish"),
                new DialogueChoice("resident.need_help", "help"),
                new DialogueChoice("resident.goodbye", null)
            };
            DialogueChoice[] Answered() => new[] { new DialogueChoice("resident.ask_more", "more"), new DialogueChoice("resident.goodbye", null) };
            return new DialogueGraph(new[]
            {
                new DialogueNode(Opening, "resident." + resident + ".reply", Questions()),
                new DialogueNode("more", "resident.greeting", Questions()),
                new DialogueNode("bethel", "resident.bethel_answer", Answered()),
                new DialogueNode("fish", "resident.fish_answer", Answered()),
                new DialogueNode("help", "resident.help_answer", Answered())
            });
        }
    }
}
