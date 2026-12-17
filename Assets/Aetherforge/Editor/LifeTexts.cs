namespace Aetherforge.EditorTools
{
    /// <summary>Lines of the town's everyday life (phases 1.4 to 1.7 in Unity), in French, English and Spanish.</summary>
    internal static class LifeTexts
    {
        public static readonly (string key, string fr, string en, string es)[] Texts =
        {
            ("life.inn.cook.name", "Caleb", "Caleb", "Caleb"),
            ("life.inn.waitress.name", "Ruth", "Ruth", "Ruth"),
            ("life.inn.patron.0.name", "Ezra", "Ezra", "Ezra"),
            ("life.inn.patron.1.name", "Noémi", "Noemi", "Noemí"),
            ("life.inn.patron.2.name", "Asaph", "Asaph", "Asaf"),
            ("inn.cook.ready", "Ça part ! Un plat pour la salle.", "Order up! A dish for the room.", "¡Marchando! Un plato para la sala."),
            ("inn.waiter.what", "Qu'est-ce qui vous ferait plaisir ?", "What would you like?", "¿Qué le apetece?"),
            ("inn.waiter.out_of_stock", "Il n'y en a plus, je vous propose autre chose.", "We have run out; may I suggest something else?", "Se ha acabado, le propongo otra cosa."),
            ("inn.waiter.to_kitchen", "Caleb, une commande !", "Caleb, an order!", "¡Caleb, un pedido!"),
            ("inn.waiter.enjoy", "Bon appétit.", "Enjoy your meal.", "Buen provecho."),
            ("inn.client.stew", "Le ragoût, s'il vous plaît.", "The stew, please.", "El estofado, por favor."),
            ("inn.client.bread", "Juste du pain, merci.", "Just some bread, thank you.", "Solo pan, gracias."),
            ("inn.client.fish", "Le poisson du jour.", "The fish of the day.", "El pescado del día."),
            ("inn.client.thanks", "C'était très bon. Voici pour le repas.", "That was very good. Here is for the meal.", "Estaba muy bueno. Aquí tiene por la comida."),
            ("npc.knock.moment", "Un instant !", "Just a moment!", "¡Un momento!"),
            ("npc.privacy.surprised", "Oh ! Je ne vous avais pas entendu entrer.", "Oh! I didn't hear you come in.", "¡Oh! No le había oído entrar."),
            ("npc.privacy.welcome", "Entre donc, installe-toi.", "Come in, make yourself at home.", "Pasa, ponte cómodo.")
        };
    }
}
