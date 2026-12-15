using System.Collections.Generic;
using System.IO;
using Aetherforge.Domain.Activities;
using Aetherforge.Domain.World;
using Aetherforge.Inventory;
using Aetherforge.Session;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// Places, fish, the fishing rod and the texts of the living world (phase 2.6). Identifiers never change; the names
    /// shown are texts, in three languages. The village keeps its technical name "brumeval"; it is displayed as Béthel.
    /// </summary>
    internal static class WorldContent
    {
        public const string Rod = "tool.fishing_rod";

        public static readonly PlaceEntry[] Places =
        {
            Place("region.promise", "region.promise", 0f, 0f, 110f, PlaceKind.Region),
            Place("place.bethel", "region.promise", 0f, 0f, 24f, PlaceKind.Settlement),
            Place("place.ancient_arch", "region.promise", 6f, 46f, 9f, PlaceKind.Landmark),
            Place("place.jabbok_bridge", "region.promise", 4f, 26f, 7f, PlaceKind.Landmark),
            Place("place.watchers_path", "region.promise", -6f, 40f, 14f, PlaceKind.Landmark),
            Place("place.heights", "region.promise", -40f, -20f, 9f, PlaceKind.Viewpoint),
            Place("place.inn", "region.promise", -16.5f, 3f, 6.5f, PlaceKind.Building),
            Place("place.workshop", "region.promise", 16.5f, 1.5f, 5.5f, PlaceKind.Building),
            Place("place.weaver", "region.promise", -13.5f, 18f, 5.5f, PlaceKind.Building),
            Place("place.miller", "region.promise", 17f, 17f, 5f, PlaceKind.Building),
            Place("place.gatehouse", "region.promise", 16f, -17f, 5.5f, PlaceKind.Building),
            Place("place.fishing.bridge", "region.promise", 11f, 23.5f, 4f, PlaceKind.Fishing, true),
            Place("place.fishing.rapids", "region.promise", -11f, 24f, 4f, PlaceKind.Fishing, true),
            Place("place.fishing.spring", "region.promise", -30f, 26f, 4f, PlaceKind.Fishing, true)
        };

        private static PlaceEntry Place(string id, string region, float x, float z, float radius, PlaceKind kind, bool hidden = false) =>
            new PlaceEntry { Id = id, Region = region, X = x, Z = z, Radius = radius, Kind = kind, Hidden = hidden };

        /// <summary>Which water each fishing place has.</summary>
        public static readonly Dictionary<string, Waters> FishingWaters = new Dictionary<string, Waters>
        {
            ["place.fishing.bridge"] = Waters.Calm, ["place.fishing.rapids"] = Waters.Running, ["place.fishing.spring"] = Waters.Spring
        };

        private static readonly (string id, FishRarity rarity, Waters waters, int from, int to, float strength, string hex, string fr, string en, string es, string frText, string enText, string esText)[] FishList =
        {
            ("fish.roach", FishRarity.Common, Waters.Calm | Waters.Running, -1, -1, 0.3f, "#9AA6A0", "Gardon", "Roach", "Rutilo",
                "Un petit poisson argenté, commun dans les eaux calmes.", "A small silvery fish, common in calm water.", "Un pez pequeño y plateado, común en aguas tranquilas."),
            ("fish.perch", FishRarity.Common, Waters.Running, -1, -1, 0.45f, "#8E9A4C", "Perche", "Perch", "Perca",
                "Rayée de vert, elle aime le courant.", "Striped with green, it likes the current.", "Rayada de verde, le gusta la corriente."),
            ("fish.carp", FishRarity.Uncommon, Waters.Calm, -1, -1, 0.7f, "#B08A46", "Carpe", "Carp", "Carpa",
                "Lourde et patiente, elle tire fort.", "Heavy and patient, it pulls hard.", "Pesada y paciente, tira con fuerza."),
            ("fish.trout", FishRarity.Uncommon, Waters.Running, -1, -1, 0.6f, "#A07E86", "Truite", "Trout", "Trucha",
                "Tachetée, vive, elle remonte le Jabbok.", "Speckled and lively, it swims up the Jabbok.", "Moteada y viva, remonta el Jaboc."),
            ("fish.pike", FishRarity.Rare, Waters.Calm, 17, 22, 0.85f, "#5E7A4A", "Brochet", "Pike", "Lucio",
                "Il chasse au crépuscule, près des herbes.", "It hunts at dusk, near the weeds.", "Caza al anochecer, cerca de las hierbas."),
            ("fish.golden_trout", FishRarity.Rare, Waters.Spring, 5, 10, 0.65f, "#E0B24A", "Truite dorée", "Golden trout", "Trucha dorada",
                "On ne la voit qu'aux sources, au lever du jour.", "Seen only at the springs, at daybreak.", "Solo se ve en los manantiales, al amanecer."),
            ("fish.silverfish", FishRarity.VeryRare, Waters.Spring, 21, 4, 0.5f, "#D6E4F0", "Poisson d'argent", "Silverfish", "Pez de plata",
                "Il luit faiblement, comme l'Éclat d'Aether.", "It glows faintly, like the Aether Shard.", "Brilla débilmente, como la Esquirla de Éter.")
        };

        /// <summary>Spanish of the fish and the rod, read by <see cref="SpanishTexts.Of"/>.</summary>
        public static string SpanishOf(string key)
        {
            foreach (var f in FishList)
            {
                if (key == f.id) return f.es;
                if (key == f.id + ".description") return f.esText;
            }
            if (key == Rod) return "Caña de pescar";
            if (key == Rod + ".description") return "Una caña de avellano y un sedal de lino, para la orilla.";
            foreach (var line in Texts)
                if (line.key == key) return line.es;
            return null;
        }

        public static FishEntry[] Fish()
        {
            var list = new List<FishEntry>();
            foreach (var f in FishList)
                list.Add(new FishEntry { Item = f.id, Rarity = f.rarity, Waters = f.waters, FromHour = f.from, ToHour = f.to, Strength = f.strength });
            return list.ToArray();
        }

        /// <summary>The fish and the rod as items of the catalogue, with their texts.</summary>
        public static IEnumerable<ItemEntry> Items(List<(string key, string fr, string en)> texts, Dictionary<string, string> spanish)
        {
            foreach (var f in FishList)
            {
                texts.Add((f.id, f.fr, f.en));
                texts.Add((f.id + ".description", f.frText, f.enText));
                spanish[f.id] = f.es;
                spanish[f.id + ".description"] = f.esText;
                yield return new ItemEntry
                {
                    Id = f.id, NameKey = f.id, DescriptionKey = f.id + ".description", LoreKey = f.id + ".description", MaxStack = 20, Icon = Icon("Icon_" + f.id.Replace('.', '_'), MaterialLibrary.Hex(f.hex), true),
                    Rarity = f.rarity == FishRarity.Common ? Rarity.Common : f.rarity == FishRarity.Uncommon ? Rarity.Uncommon : Rarity.Rare
                };
            }
            texts.Add((Rod, "Canne à pêche", "Fishing rod"));
            texts.Add((Rod + ".description", "Une canne de noisetier et une ligne de lin. Elle sert au bord de l'eau.", "A hazel rod and a linen line, for the water's edge."));
            spanish[Rod] = "Caña de pescar";
            spanish[Rod + ".description"] = "Una caña de avellano y un sedal de lino, para la orilla.";
            yield return new ItemEntry { Id = Rod, NameKey = Rod, DescriptionKey = Rod + ".description", LoreKey = Rod + ".description", MaxStack = 1, Icon = Icon("Icon_FishingRod", MaterialLibrary.Hex("#8A5A33"), false), Rarity = Rarity.Common };
        }

        /// <summary>A small original icon: a fish of the given colour, or a rod with its line.</summary>
        private static Texture2D Icon(string name, Color colour, bool fish)
        {
            string path = Paths.Content + "/Icons/" + name + ".png";
            const int size = 128;
            var image = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                    float alpha;
                    Color c = colour;
                    if (fish)
                    {
                        // Body: an ellipse; tail: a triangle; one eye; a lighter belly.
                        float body = 1f - Mathf.Sqrt((u + 0.08f) * (u + 0.08f) / 0.42f + v * v / 0.12f);
                        float tail = u > 0.48f && u < 0.92f && Mathf.Abs(v) < (u - 0.48f) * 0.95f ? 1f : 0f;
                        alpha = Mathf.Clamp01(body * 12f) + tail;
                        if (v < -0.05f) c = Color.Lerp(colour, Color.white, 0.35f);
                        if ((u + 0.52f) * (u + 0.52f) + (v - 0.08f) * (v - 0.08f) < 0.004f) c = new Color(0.08f, 0.08f, 0.1f);
                        if (Mathf.Abs(u + 0.25f) < 0.015f && Mathf.Abs(v) < 0.2f) c *= 0.8f;
                    }
                    else
                    {
                        float rod = Mathf.Abs(u + v) / 1.414f, line = Mathf.Abs(u - 0.55f);
                        alpha = (rod < 0.035f + (1f - u) * 0.015f && u > -0.85f && u < 0.75f ? 1f : 0f) + (line < 0.008f && v > -0.6f && v < 0.75f ? 0.8f : 0f);
                        if (line < 0.008f && rod >= 0.04f) c = new Color(0.9f, 0.88f, 0.8f);
                    }
                    c.a = Mathf.Clamp01(alpha);
                    pixels[y * size + x] = c;
                }
            image.SetPixels(pixels);
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Lines of the world, the map, the tutorials, fishing and the residents' conversations.</summary>
        public static readonly (string key, string fr, string en, string es)[] Texts =
        {
            ("region.promise.name", "Vallée de la Promesse", "Valley of the Promise", "Valle de la Promesa"),
            ("place.bethel.name", "Béthel", "Bethel", "Betel"),
            ("place.ancient_arch.name", "Guilgal, l'arche ancienne", "Gilgal, the ancient arch", "Guilgal, el arco antiguo"),
            ("place.jabbok_bridge.name", "Pont du Jabbok", "Jabbok Bridge", "Puente del Jaboc"),
            ("place.watchers_path.name", "Sentier des Veilleurs", "Path of the Watchers", "Sendero de los Vigías"),
            ("place.heights.name", "Hauts de la Lumière", "Heights of Light", "Alturas de la Luz"),
            ("place.inn.name", "Auberge", "Inn", "Posada"),
            ("place.workshop.name", "Atelier de l'artisan", "Artisan's workshop", "Taller del artesano"),
            ("place.weaver.name", "Maison du tisserand", "Weaver's house", "Casa del tejedor"),
            ("place.miller.name", "Maison du meunier", "Miller's house", "Casa del molinero"),
            ("place.gatehouse.name", "Maison de garde", "Gatehouse", "Casa de guardia"),
            ("place.fishing.bridge.name", "Remous du pont", "Bridge pool", "Remanso del puente"),
            ("place.fishing.rapids.name", "Rapides du Jabbok", "Jabbok rapids", "Rápidos del Jaboc"),
            ("place.fishing.spring.name", "Sources de Vie", "Springs of Life", "Fuentes de Vida"),
            ("place.discovered", "Lieu découvert", "Place discovered", "Lugar descubierto"),
            ("river.jabbok", "Rivière du Jabbok", "Jabbok River", "Río Jaboc"),

            ("hud.day", "Jour {0} · {1}", "Day {0} · {1}", "Día {0} · {1}"),
            ("journal.track", "Suivre l'objectif", "Track objective", "Seguir el objetivo"),
            ("journal.tracked", "Objectif suivi", "Objective tracked", "Objetivo seguido"),
            ("hud.discovered", "Lieu découvert", "Place discovered", "Lugar descubierto"),
            ("gesture.title", "Gestes", "Gestures", "Gestos"),
            ("action.GestureWheel", "Roue des gestes (maintenir)", "Gesture wheel (hold)", "Rueda de gestos (mantener)"),
            ("welcome.title", "Bienvenue à Béthel", "Welcome to Bethel", "Bienvenido a Betel"),
            ("welcome.text", "Chaque chemin mène à une découverte. Explore la cité, rencontre ses habitants et découvre les gestes qui donneront vie à ton aventure.",
                "Every road leads to a discovery. Explore the city, meet its people and learn the gestures that will bring your adventure to life.",
                "Cada camino lleva a un descubrimiento. Explora la ciudad, conoce a sus habitantes y descubre los gestos que darán vida a tu aventura."),
            ("welcome.move", "Se déplacer", "Move", "Moverse"),
            ("welcome.look", "Regarder autour de soi", "Look around", "Mirar alrededor"),
            ("welcome.interact", "Interagir", "Interact", "Interactuar"),
            ("welcome.greet", "Saluer", "Greet", "Saludar"),
            ("welcome.gestures", "Maintenir pour la roue des gestes", "Hold for the gesture wheel", "Mantener para la rueda de gestos"),
            ("welcome.map", "Ouvrir la carte", "Open the map", "Abrir el mapa"),
            ("welcome.start", "Commencer l'aventure", "Begin the adventure", "Comenzar la aventura"),
            ("welcome.controls", "Voir les commandes", "See the controls", "Ver los controles"),
            ("welcome.skip", "Passer", "Skip", "Omitir"),
            ("gesture.Wave", "Saluer", "Wave", "Saludar"),
            ("gesture.Thank", "Remercier", "Thank", "Agradecer"),
            ("gesture.Nod", "Acquiescer", "Nod", "Asentir"),
            ("gesture.Refuse", "Refuser", "Refuse", "Negar"),
            ("gesture.Point", "Montrer", "Point", "Señalar"),
            ("gesture.Clap", "Applaudir", "Applaud", "Aplaudir"),
            ("gesture.Stretch", "S'étirer", "Stretch", "Estirarse"),
            ("gesture.Kneel", "S'agenouiller", "Kneel", "Arrodillarse"),
            ("gesture.Pray", "Prier", "Pray", "Rezar"),
            ("gesture.Contemplate", "Contempler", "Look around", "Contemplar"),
            ("gesture.Call", "Appeler", "Call out", "Llamar"),
            ("gesture.unavailable", "Pas maintenant", "Not now", "Ahora no"),
            ("weather.Clear", "Temps dégagé", "Clear sky", "Cielo despejado"),
            ("weather.Cloudy", "Ciel couvert", "Overcast", "Nublado"),
            ("weather.LightFog", "Brume légère", "Light mist", "Bruma ligera"),
            ("weather.LightRain", "Pluie fine", "Light rain", "Lluvia fina"),
            ("hud.objective", "Objectif · {0} m", "Objective · {0} m", "Objetivo · {0} m"),
            ("hud.waypoint", "Repère · {0} m", "Waypoint · {0} m", "Marca · {0} m"),

            ("map.title", "Carte", "Map", "Mapa"),
            ("map.centre", "Centrer sur moi", "Centre on me", "Centrar en mí"),
            ("map.waypoint_set", "Poser un repère", "Set waypoint", "Poner marca"),
            ("map.waypoint_clear", "Retirer le repère", "Remove waypoint", "Quitar marca"),
            ("map.track", "Suivre l'objectif", "Track objective", "Seguir el objetivo"),
            ("map.filter.places", "Lieux", "Places", "Lugares"),
            ("map.filter.people", "Habitants", "Residents", "Habitantes"),
            ("map.filter.fishing", "Pêche", "Fishing", "Pesca"),
            ("map.legend.player", "Vous", "You", "Tú"),
            ("map.legend.quest", "Quête", "Quest", "Misión"),
            ("map.legend.waypoint", "Repère", "Waypoint", "Marca"),
            ("map.unexplored", "Territoire inexploré", "Unexplored land", "Tierra inexplorada"),
            ("action.Map", "Carte", "Map", "Mapa"),
            ("book.Map", "Carte", "Map", "Mapa"),

            ("tutorial.move.title", "Premiers pas", "First steps", "Primeros pasos"),
            ("tutorial.move.text", "{Move}  se déplacer", "{Move}  move", "{Move}  moverse"),
            ("tutorial.camera.title", "Regarder autour", "Look around", "Mirar alrededor"),
            ("tutorial.camera.text", "{Look}  orienter la caméra", "{Look}  turn the camera", "{Look}  girar la cámara"),
            ("tutorial.zoom.title", "Distance", "Distance", "Distancia"),
            ("tutorial.zoom.text", "{Zoom}  rapprocher ou éloigner la caméra", "{Zoom}  bring the camera closer or further", "{Zoom}  acercar o alejar la cámara"),
            ("tutorial.interact.title", "Agir", "Act", "Actuar"),
            ("tutorial.interact.text", "{Interact}  près d'un objet ou d'une personne", "{Interact}  near an object or a person", "{Interact}  cerca de un objeto o una persona"),
            ("tutorial.map.title", "La carte", "The map", "El mapa"),
            ("tutorial.map.text", "{Map}  ouvrir la carte de la vallée", "{Map}  open the map of the valley", "{Map}  abrir el mapa del valle"),
            ("tutorial.greet.title", "Saluer", "Greeting", "Saludar"),
            ("tutorial.greet.text", "{Greet}  saluer un habitant", "{Greet}  wave to a resident", "{Greet}  saludar a un habitante"),
            ("tutorial.sit.title", "Se reposer", "Resting", "Descansar"),
            ("tutorial.sit.text", "{Interact}  s'asseoir sur un banc", "{Interact}  sit on a bench", "{Interact}  sentarse en un banco"),
            ("tutorial.carry.title", "Porter", "Carrying", "Llevar"),
            ("tutorial.carry.text", "{Interact}  ramasser une jarre, {Interact}  la poser", "{Interact}  pick up a jar, {Interact}  put it down", "{Interact}  coger una vasija, {Interact}  dejarla"),
            ("tutorial.journal.title", "Le journal", "The journal", "El diario"),
            ("tutorial.journal.text", "{QuestJournal}  ouvrir le journal", "{QuestJournal}  open the journal", "{QuestJournal}  abrir el diario"),
            ("tutorial.fish.title", "La pêche", "Fishing", "La pesca"),
            ("tutorial.fish.text", "{Interact}  lancer, attendre que le bouchon plonge, {Interact}  ferrer, puis maintenir pour remonter sans trop tendre la ligne",
                "{Interact}  cast, wait for the float to dip, {Interact}  strike, then hold to reel without pulling the line too tight",
                "{Interact}  lanzar, esperar a que el corcho se hunda, {Interact}  clavar, y mantener para recoger sin tensar demasiado el sedal"),
            ("tutorial.skip", "Passer", "Skip", "Omitir"),
            ("key.mouse", "Souris", "Mouse", "Ratón"), ("key.wheel", "Molette", "Wheel", "Rueda"),
            ("key.RS", "Stick droit", "Right stick", "Stick derecho"), ("key.dpad_vertical", "Croix haut/bas", "D-pad up/down", "Cruceta arriba/abajo"),
            ("settings.Tutorials", "Tutoriels", "Tutorials", "Tutoriales"),
            ("settings.ReplayTutorials", "Revoir les tutoriels", "Replay tutorials", "Volver a ver los tutoriales"),
            ("settings.HudMode", "Interface en jeu", "In-game interface", "Interfaz en juego"),
            ("settings.MinimapRotation", "Mini-carte tournante", "Rotating minimap", "Minimapa giratorio"),
            ("settings.SubtitleBackground", "Fond des sous-titres", "Subtitle background", "Fondo de los subtítulos"),
            ("settings.FishingAssist", "Pêche assistée", "Assisted fishing", "Pesca asistida"),
            ("choice.full", "Complète", "Full", "Completa"),
            ("choice.minimal", "Minimale", "Minimal", "Mínima"),
            ("choice.hidden", "Masquée", "Hidden", "Oculta"),

            ("interaction.fish", "Pêcher", "Fish", "Pescar"),
            ("interaction.take_rod", "Prendre la canne à pêche", "Take the fishing rod", "Coger la caña de pescar"),
            ("interaction.need_rod", "Il faut une canne à pêche", "A fishing rod is needed", "Hace falta una caña"),
            ("fishing.cast", "Lancer", "Cast", "Lanzar"),
            ("fishing.strike", "Ferrer", "Strike", "Clavar"),
            ("fishing.collect", "Ranger le poisson", "Stow the fish", "Guardar el pez"),
            ("fishing.waiting", "Attendre la touche…", "Waiting for a bite…", "Esperando que piquen…"),
            ("fishing.bite", "Ça mord ! Ferrer", "A bite! Strike", "¡Pican! Clavar"),
            ("fishing.reel", "Maintenir pour remonter", "Hold to reel in", "Mantener para recoger"),
            ("fishing.tension", "Tension de la ligne", "Line tension", "Tensión del sedal"),
            ("fishing.tension.low", "faible", "low", "baja"),
            ("fishing.tension.good", "bonne", "good", "buena"),
            ("fishing.tension.high", "trop forte !", "too high!", "¡demasiado alta!"),
            ("fishing.caught", "Pris : {0}", "Caught: {0}", "Capturado: {0}"),
            ("fishing.escaped", "Le poisson s'est échappé.", "The fish got away.", "El pez se escapó."),
            ("fishing.snapped", "La ligne a cassé.", "The line snapped.", "El sedal se rompió."),
            ("fishing.nothing", "Rien ne vit ici à cette heure.", "Nothing lives here at this hour.", "Aquí no vive nada a esta hora."),
            ("fishing.full", "Sac plein : le poisson reste au bout de la ligne.", "Bag full: the fish stays on the line.", "Bolsa llena: el pez sigue en el sedal."),
            ("fishing.stop", "Ranger la canne", "Put the rod away", "Guardar la caña"),

            ("resident.about_bethel", "Parle-moi de Béthel.", "Tell me about Bethel.", "Háblame de Betel."),
            ("resident.where_fish", "Où puis-je pêcher ?", "Where can I fish?", "¿Dónde puedo pescar?"),
            ("resident.need_help", "As-tu besoin d'aide ?", "Do you need any help?", "¿Necesitas ayuda?"),
            ("resident.goodbye", "À bientôt.", "See you soon.", "Hasta pronto."),
            ("resident.ask_more", "J'ai une autre question.", "I have another question.", "Tengo otra pregunta."),
            ("resident.greeting", "Que puis-je faire pour toi ?", "What can I do for you?", "¿Qué puedo hacer por ti?"),
            ("resident.bethel_answer", "Béthel, la maison de Dieu, disaient les anciens. On y arrive fatigué, on en repart le cœur léger.",
                "Bethel, the house of God, the elders used to say. You arrive tired and leave with a light heart.",
                "Betel, la casa de Dios, decían los ancianos. Se llega cansado y se parte con el corazón ligero."),
            ("resident.fish_answer", "Au remous sous le pont, l'eau est calme. Les rapides, à l'ouest, sont pour les truites. Une canne attend près du ponton.",
                "In the pool under the bridge the water is calm. The rapids to the west are for trout. A rod waits by the jetty.",
                "En el remanso bajo el puente el agua está tranquila. Los rápidos del oeste son para las truchas. Hay una caña junto al embarcadero."),
            ("resident.help_answer", "Pas pour l'instant, merci. Mais Elwen, au pont, cherche quelqu'un de curieux.",
                "Not for now, thank you. But Elwen, at the bridge, is looking for someone curious.",
                "Por ahora no, gracias. Pero Elwen, en el puente, busca a alguien curioso.")
        };
    }
}
