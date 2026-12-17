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
            ("interaction.take_branch", "Ramasser la branche", "Pick up the branch", "Recoger la rama"),
            ("interaction.took_branch", "Branche ramassée", "Branch picked up", "Rama recogida"),
            ("interaction.arms_full", "Tu as déjà les bras chargés", "Your arms are already full", "Ya tienes los brazos llenos"),
            ("interaction.deliver_wood", "Livrer le bois à la cuisine", "Deliver the wood to the kitchen", "Entregar la leña a la cocina"),
            ("interaction.delivered_wood", "Fagot livré. Caleb te remercie.", "Bundle delivered. Caleb thanks you.", "Haz de leña entregado. Caleb te da las gracias."),
            ("gate.open", "Ouvrir le portail", "Open the gate", "Abrir el portón"),
            ("gate.close", "Fermer le portail", "Close the gate", "Cerrar el portón"),
            ("gate.wait", "Le portail est bloqué", "The gate is held", "El portón está bloqueado"),
            ("gate.locked", "Portail verrouillé", "Gate locked", "Portón cerrado con llave"),
            ("gate.step_back", "Recule pour fermer", "Step back to close", "Retrocede para cerrar"),
            ("settings.BellVolume", "Volume des cloches", "Bell volume", "Volumen de las campanas"),
            ("life.inn.musician.name", "Joël", "Joel", "Joel"),
            ("life.talk.weather.ask", "Tu crois qu'il va pleuvoir ?", "Do you think it will rain?", "¿Crees que va a llover?"),
            ("life.talk.weather.answer", "Le vent tourne, on verra ce soir.", "The wind is turning; we'll see tonight.", "El viento está cambiando, ya veremos esta noche."),
            ("life.talk.bread.ask", "Il reste du pain de ce matin ?", "Is there any of this morning's bread left?", "¿Queda pan de esta mañana?"),
            ("life.talk.bread.answer", "Deux miches, je te les garde.", "Two loaves; I'll keep them for you.", "Dos hogazas, te las guardo."),
            ("life.talk.bridge.ask", "Le pont a tenu avec la crue ?", "Did the bridge hold in the flood?", "¿Aguantó el puente con la crecida?"),
            ("life.talk.bridge.answer", "Il a tenu. Deux planches à changer, pas plus.", "It held. Two planks to change, no more.", "Aguantó. Dos tablas que cambiar, nada más."),
            ("life.talk.fishing.ask", "Ça mord, au gué ?", "Are they biting at the ford?", "¿Pican en el vado?"),
            ("life.talk.fishing.answer", "Le matin seulement, quand l'eau est fraîche.", "Only in the morning, while the water is cool.", "Solo por la mañana, con el agua fresca."),
            ("life.talk.convoy_lanterns.ask", "Tu as vu les lanternes près du gué ?", "Did you see the lanterns by the ford?", "¿Viste los faroles junto al vado?"),
            ("life.talk.convoy_lanterns.answer", "Oui, le convoi est arrivé avant la pluie.", "Yes, the convoy arrived before the rain.", "Sí, el convoy llegó antes de la lluvia."),
            ("life.talk.horse_brushed.ask", "Tu l'as bien brossé ?", "Did you brush him well?", "¿Lo cepillaste bien?"),
            ("life.talk.horse_brushed.answer", "Oui, il reste à lui donner de l'eau.", "Yes; he still needs water.", "Sí, aún hay que darle agua."),
            ("life.talk.nod", "(signe de tête)", "(nods)", "(asiente)"),
            ("npc.knock.moment", "Un instant !", "Just a moment!", "¡Un momento!"),
            ("npc.privacy.surprised", "Oh ! Je ne vous avais pas entendu entrer.", "Oh! I didn't hear you come in.", "¡Oh! No le había oído entrar."),
            ("npc.privacy.welcome", "Entre donc, installe-toi.", "Come in, make yourself at home.", "Pasa, ponte cómodo.")
        };
    }
}
