using System.Collections.Generic;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// Spanish for every line of <see cref="GameTexts"/>, the character options and the items. Kept apart because the
    /// French and English pairs predate it; the content validator reports any key missing here.
    /// </summary>
    internal static class SpanishTexts
    {
        public static readonly Dictionary<string, string> All = new Dictionary<string, string>
        {
            ["interaction.sit"] = "Sentarse", ["interaction.stand"] = "Levantarse",
            ["hud.region"] = "Betel",
            ["hud.hints"] = "{Move}  moverse  ·  {Sprint}  esprintar  ·  {Crouch}  agacharse  ·  {Jump}  saltar\n{Inventory}  inventario  ·  {QuestJournal}  diario  ·  {Pause}  pausa",

            ["key.none"] = "—", ["key.Space"] = "Espacio", ["key.Left Shift"] = "Mayús", ["key.Shift"] = "Mayús", ["key.Right Shift"] = "Mayús dcha.",
            ["key.Left Control"] = "Ctrl", ["key.Left Ctrl"] = "Ctrl", ["key.Control"] = "Ctrl", ["key.Right Control"] = "Ctrl dcha.", ["key.Escape"] = "Esc",
            ["key.Caps Lock"] = "Bloq Mayús", ["key.Enter"] = "Intro", ["key.Tab"] = "Tab", ["key.Backspace"] = "Retroceso",
            ["key.Left Alt"] = "Alt", ["key.Right Alt"] = "Alt dcha.", ["key.Left Button"] = "Clic izquierdo", ["key.Right Button"] = "Clic derecho", ["key.Middle Button"] = "Clic central",
            ["key.LMB"] = "Clic izquierdo", ["key.RMB"] = "Clic derecho", ["key.MMB"] = "Clic central",
            ["key.Up Arrow"] = "Flecha arriba", ["key.Down Arrow"] = "Flecha abajo", ["key.Left Arrow"] = "Flecha izquierda", ["key.Right Arrow"] = "Flecha derecha",
            ["key.W/A/S/D"] = "WASD", ["key.Z/Q/S/D"] = "ZQSD", ["key.LS"] = "Stick izquierdo",
            ["key.Left Stick Press"] = "L3", ["key.Right Stick Press"] = "R3", ["key.D-Pad/Left"] = "Cruceta izquierda", ["key.D-Pad/Right"] = "Cruceta derecha",
            ["key.D-Pad Left"] = "Cruceta izquierda", ["key.D-Pad Right"] = "Cruceta derecha", ["key.D-Pad/Up"] = "Cruceta arriba", ["key.D-Pad/Down"] = "Cruceta abajo",

            ["interaction.gather_aether_shard"] = "Recoger la Esquirla de Éter", ["interaction.failed"] = "No se puede recoger",
            ["interaction.open_door"] = "Abrir", ["interaction.close_door"] = "Cerrar", ["interaction.door_locked"] = "Puerta cerrada con llave",
            ["interaction.open_chest"] = "Abrir el cofre", ["interaction.talk_elwen"] = "Hablar con Elwen",

            ["item.aether_shard.name"] = "Esquirla de Éter",
            ["item.aether_shard.description"] = "Un fragmento luminoso hallado cerca de las piedras antiguas del valle.",
            ["item.aether_shard.lore"] = "Late despacio, como una respiración. Si te lo acercas al oído, parece que alguien susurra muy lejos.",
            ["item.equip"] = "Equipar", ["item.unequip"] = "Quitar", ["item.examine"] = "Examinar", ["item.compare"] = "Comparar",
            ["item.comparing"] = "Vista previa: {0}, en lugar de: {1}",
            ["rarity.Common"] = "Común", ["rarity.Uncommon"] = "Poco común", ["rarity.Rare"] = "Raro",
            ["inventory.full"] = "Inventario lleno", ["inventory.empty_slot"] = "Hueco vacío", ["inventory.quantity"] = "Cantidad:",
            ["equipment.full"] = "Inventario lleno: libera un hueco antes de quitarte esta prenda",
            ["equipment.required"] = "Esta prenda se puede cambiar, pero no quitar", ["equipment.nothing"] = "Nada",
            ["slot.Head"] = "Cabeza", ["slot.Torso"] = "Torso", ["slot.Legs"] = "Piernas", ["slot.Feet"] = "Pies", ["slot.Hands"] = "Manos", ["slot.Scarf"] = "Bufanda", ["slot.Back"] = "Bolsa",
            ["book.Inventory"] = "Inventario", ["book.Character"] = "Personaje", ["book.Journal"] = "Diario", ["book.settings"] = "Ajustes", ["book.close"] = "Cerrar",
            ["book.worn"] = "Ropa puesta", ["book.customize"] = "Personalizar mi aspecto",
            ["journal.active"] = "Misiones activas", ["journal.completed"] = "Misiones completadas",
            ["journal.active_none"] = "Ninguna misión activa. Quizá alguien junto al puente necesite ayuda.", ["journal.completed_none"] = "Aún no has completado ninguna misión.",
            ["journal.objective"] = "Objetivo", ["journal.reward"] = "Recompensa",
            ["quest.updated"] = "Diario actualizado:", ["quest.completed"] = "Misión completada:",
            ["pause.title"] = "Pausa", ["pause.resume"] = "Continuar", ["pause.settings"] = "Ajustes", ["pause.menu"] = "Menú principal", ["pause.quit"] = "Salir",
            ["pause.confirm_quit"] = "¿Salir del juego? Tu progreso está guardado.",
            ["dialog.cancel"] = "Cancelar", ["dialog.ok"] = "Entendido",

            ["title.subtitle"] = "Betel, valle de la Promesa", ["title.continue"] = "Continuar", ["title.new_game"] = "Nueva partida", ["title.customize"] = "Personalizar",
            ["title.settings"] = "Ajustes", ["title.quit"] = "Salir",
            ["title.confirm_new"] = "¿Empezar una nueva partida? El personaje actual se sustituirá; se archiva una copia de su partida.",
            ["title.damaged"] = "No se puede leer la partida. Se queda en el disco y se archivará si empiezas una nueva.",
            ["title.too_recent"] = "Esta partida viene de una versión más reciente del juego. No se ha modificado.",
            ["title.recovered"] = "La última partida estaba dañada: se ha restaurado la anterior.",

            ["creator.title"] = "Crear mi personaje", ["creator.title_edit"] = "Personalizar",
            ["creator.category.Identity"] = "Identidad", ["creator.category.Skin"] = "Aspecto", ["creator.category.Face"] = "Rostro", ["creator.category.Hair"] = "Pelo",
            ["creator.category.Eyes"] = "Ojos", ["creator.category.Silhouette"] = "Figura", ["creator.category.Outfit"] = "Ropa", ["creator.category.Accessories"] = "Accesorios",
            ["creator.name"] = "Nombre del personaje", ["creator.presets"] = "Aspectos iniciales",
            ["creator.name_error.Empty"] = "Elige un nombre.", ["creator.name_error.TooLong"] = "Este nombre es demasiado largo (24 caracteres como máximo).",
            ["creator.name_error.UnsupportedCharacter"] = "Este nombre contiene un carácter no admitido.",
            ["creator.randomize"] = "Aleatorio", ["creator.undo"] = "Deshacer", ["creator.redo"] = "Rehacer", ["creator.reset_all"] = "Restablecer todo", ["creator.reset"] = "Restablecer",
            ["creator.lock"] = "Conservar al aleatorizar", ["creator.realistic_note"] = "El nuevo Aubin es de una sola pieza: esta opción volverá cuando su ropa, su pelo y su rostro estén separados.", ["creator.back"] = "Volver", ["creator.start"] = "Comenzar la aventura", ["creator.save"] = "Guardar los cambios",
            ["creator.abandon"] = "¿Descartar los cambios?", ["creator.abandon_yes"] = "Descartar", ["creator.abandon_no"] = "Seguir editando",
            ["option.none"] = "Ninguno",
            ["preview.face"] = "Rostro", ["preview.upper"] = "Busto", ["preview.full"] = "Entero", ["preview.back"] = "Espalda", ["preview.reset"] = "Recentrar",
            ["preview.idle"] = "Reposo", ["preview.walk"] = "Caminar", ["preview.run"] = "Correr", ["preview.neutral"] = "Luz neutra", ["preview.outdoor"] = "Exterior",

            ["settings.title"] = "Ajustes", ["settings.apply"] = "Aplicar", ["settings.cancel"] = "Cancelar", ["settings.defaults"] = "Restablecer valores",
            ["settings.unsaved"] = "Hay ajustes sin guardar.", ["settings.discard"] = "Descartar", ["settings.keep"] = "Conservar", ["settings.revert"] = "Revertir",
            ["settings.confirm_display"] = "¿Conservar esta pantalla? Se volverá a la anterior en {0} s.", ["settings.native"] = "Nativa",
            ["settings.restore_controls"] = "¿Restablecer todos los controles de este dispositivo?",
            ["settings.keyboard"] = "Teclado y ratón", ["settings.gamepad"] = "Mando", ["settings.waiting"] = "Pulsa un control…", ["settings.default"] = "Predeterminado",
            ["settings.fixed_keyboard"] = "Esc cancela. El ratón, la rueda, Esc y las flechas siempre están disponibles.",
            ["settings.fixed_gamepad"] = "Esc cancela. Los sticks, la cruceta arriba y abajo y el botón Menú siempre están disponibles.",
            ["settings.reserved"] = "«{0}» está reservado para un control esencial.",
            ["settings.conflict"] = "«{0}» ya lo usa: {1}. ¿Intercambiar los dos controles?", ["settings.swap"] = "Intercambiar",
            ["settings.tab.General"] = "General", ["settings.tab.Controls"] = "Controles", ["settings.tab.Character"] = "Personaje", ["settings.tab.Camera"] = "Cámara",
            ["settings.tab.Gamepad"] = "Mando", ["settings.tab.Graphics"] = "Gráficos", ["settings.tab.Display"] = "Pantalla", ["settings.tab.Audio"] = "Sonido",
            ["settings.tab.Accessibility"] = "Accesibilidad", ["settings.tab.Interface"] = "Interfaz",
            ["settings.Language"] = "Idioma", ["settings.Hints"] = "Ayuda de controles", ["settings.QuestTracker"] = "Seguimiento de objetivos", ["settings.ConfirmQuit"] = "Confirmar al salir",
            ["settings.SprintToggle"] = "Esprintar", ["settings.CrouchToggle"] = "Agacharse", ["settings.WalkByDefault"] = "Ritmo predeterminado",
            ["settings.MouseX"] = "Sensibilidad horizontal", ["settings.MouseY"] = "Sensibilidad vertical", ["settings.InvertX"] = "Invertir eje horizontal", ["settings.InvertY"] = "Invertir eje vertical",
            ["settings.CameraDistance"] = "Distancia", ["settings.FieldOfView"] = "Campo de visión", ["settings.CameraSmoothing"] = "Suavizado del seguimiento", ["settings.Recentre"] = "Recentrado automático",
            ["settings.PadSensitivity"] = "Sensibilidad del stick", ["settings.DeadZone"] = "Zona muerta", ["settings.Vibration"] = "Vibración",
            ["settings.Quality"] = "Calidad general", ["settings.Shadows"] = "Sombras", ["settings.Vegetation"] = "Densidad de la hierba", ["settings.Textures"] = "Texturas",
            ["settings.AntiAliasing"] = "Antialiasing", ["settings.AmbientOcclusion"] = "Oclusión ambiental", ["settings.RenderScale"] = "Escala de renderizado",
            ["settings.Resolution"] = "Resolución", ["settings.Fullscreen"] = "Pantalla completa", ["settings.VSync"] = "Sincronización vertical", ["settings.FrameLimit"] = "Límite de fotogramas",
            ["settings.MasterVolume"] = "Volumen general", ["settings.MusicVolume"] = "Música", ["settings.AmbienceVolume"] = "Ambiente", ["settings.EffectsVolume"] = "Efectos",
            ["settings.InterfaceVolume"] = "Interfaz", ["settings.InterfaceScale"] = "Escala de la interfaz", ["settings.TextSize"] = "Tamaño del texto", ["settings.ReducedMotion"] = "Movimiento reducido",
            ["language.fr"] = "Français", ["language.en"] = "English", ["language.es"] = "Español",
            ["choice.yes"] = "Sí", ["choice.no"] = "No", ["choice.hold"] = "Mantener", ["choice.toggle"] = "Alternar", ["choice.run"] = "Correr", ["choice.walk"] = "Caminar",
            ["choice.off"] = "Desactivado", ["choice.hard"] = "Duras", ["choice.soft"] = "Suaves", ["choice.fxaa"] = "FXAA", ["choice.smaa"] = "SMAA", ["choice.unlimited"] = "Sin límite",
            ["choice.30"] = "30", ["choice.60"] = "60", ["choice.120"] = "120",
            ["choice.small"] = "Pequeño", ["choice.normal"] = "Normal", ["choice.large"] = "Grande", ["choice.very_large"] = "Muy grande",
            ["quality.low"] = "Baja", ["quality.medium"] = "Media", ["quality.high"] = "Alta",
            ["action.Move.up"] = "Adelante", ["action.Move.down"] = "Atrás", ["action.Move.left"] = "Izquierda", ["action.Move.right"] = "Derecha",
            ["action.Jump"] = "Saltar", ["action.Sprint"] = "Esprintar", ["action.ToggleWalk"] = "Caminar despacio", ["action.AutoWalk"] = "Avance automático",
            ["action.Crouch"] = "Agacharse", ["action.Interact"] = "Interactuar", ["action.Inventory"] = "Inventario", ["action.Character"] = "Personaje",
            ["action.QuestJournal"] = "Diario", ["action.Pause"] = "Pausa", ["action.Zoom"] = "Zoom",

            ["npc.elwen.name"] = "Elwen", ["npc.elwen.role"] = "Guardiana del puente",
            ["quest.whispers_of_the_arch.title"] = "Susurros del arco",
            ["quest.whispers_of_the_arch.summary"] = "Elwen ha visto fragmentos extraños cerca del viejo arco, al norte del puente. Le gustaría ver uno con sus propios ojos.",
            ["quest.whispers_of_the_arch.step.Explore"] = "Explora el viejo arco, al norte del puente",
            ["quest.whispers_of_the_arch.step.Collect"] = "Encuentra una Esquirla de Éter cerca del arco",
            ["quest.whispers_of_the_arch.step.Return"] = "Lleva la Esquirla de Éter a Elwen",
            ["elwen.intro"] = "Eres nuevo en el valle, ¿verdad? Desde hace unos días aparecen fragmentos extraños cerca del viejo arco. Nadie sabe bien de dónde vienen.",
            ["elwen.choice.go"] = "Puedo ir a mirar.", ["elwen.choice.about"] = "¿Qué sabes de esos fragmentos?", ["elwen.choice.later"] = "Volveré más tarde.",
            ["elwen.accepted"] = "Gracias. Cruza el puente y sigue el camino hasta las piedras. Si encuentras un fragmento, tráemelo: lo cuidaré, y no te irás con las manos vacías.",
            ["elwen.choice.have"] = "Precisamente llevo uno encima.", ["elwen.choice.leave"] = "Hasta pronto, Elwen.",
            ["elwen.about"] = "Brillan al anochecer, y las piedras zumban cuando te acercas. Mi abuela decía que el arco recuerda a quienes pasan bajo él. Nunca lo creí… hasta la semana pasada.",
            ["elwen.later"] = "Tómate tu tiempo. El puente no se va a ir a ninguna parte, y yo tampoco.",
            ["elwen.active"] = "¿Has encontrado algo junto al arco? El camino empieza justo al otro lado del puente.",
            ["elwen.choice.searching"] = "Todavía no, sigo buscando.",
            ["elwen.ready"] = "Ese brillo en tu mano… Has encontrado uno. ¿Puedo quedármelo para estudiarlo?",
            ["elwen.choice.give"] = "Toma, es tuyo. (Dar una Esquirla de Éter)", ["elwen.choice.keep"] = "Prefiero guardarlo un poco más.",
            ["elwen.thanks"] = "Está tibio… como si respirara. Toma esta bufanda: la tejí con el dibujo de las runas. Te reconocerá cuando vuelvas a pasar bajo el arco.",
            ["elwen.choice.thanks"] = "Gracias, Elwen.",
            ["elwen.after"] = "El fragmento sigue susurrando por la noche. Apunto todo lo que oigo. Vuelve a verme, el valle tiene más que contar.",

            ["skin.tone"] = "Tono de piel", ["skin.tone.porcelain"] = "Porcelana", ["skin.tone.ivory"] = "Marfil", ["skin.tone.rose"] = "Rosado", ["skin.tone.sand"] = "Arena",
            ["skin.tone.wheat"] = "Trigo", ["skin.tone.honey"] = "Miel", ["skin.tone.olive"] = "Oliva", ["skin.tone.amber"] = "Ámbar", ["skin.tone.copper"] = "Cobre",
            ["skin.tone.chestnut"] = "Castaño", ["skin.tone.cocoa"] = "Cacao", ["skin.tone.umber"] = "Sombra", ["skin.tone.ebony"] = "Ébano", ["skin.tone.night"] = "Noche",
            ["skin.marks"] = "Marcas", ["skin.marks.none"] = "Ninguna", ["skin.marks.freckles"] = "Pecas", ["skin.marks.scar"] = "Cicatriz", ["skin.marks.star"] = "Estrella", ["skin.marks.stripes"] = "Líneas de éter",
            ["face.shape"] = "Forma del rostro", ["face.shape.natural"] = "Natural", ["face.shape.soft"] = "Suave", ["face.shape.angular"] = "Anguloso", ["face.shape.slender"] = "Fino",
            ["face.shape.broad"] = "Ancho", ["face.shape.marked"] = "Marcado",
            ["face.brows"] = "Cejas", ["face.brows.natural"] = "Naturales", ["face.brows.thick"] = "Pobladas", ["face.brows.thin"] = "Finas",
            ["face.beard"] = "Barba", ["face.beard.none"] = "Ninguna", ["face.beard.full"] = "Corta",
            ["face.beard.goatee"] = "Perilla", ["face.beard.moustache"] = "Bigote", ["face.beard.stubble"] = "Barba incipiente",
            ["face.brows.arched"] = "Arqueadas", ["face.brows.straight"] = "Rectas",
            ["face.jaw"] = "Anchura de la mandíbula", ["face.chin"] = "Mentón", ["face.cheeks"] = "Pómulos", ["face.nose_width"] = "Anchura de la nariz",
            ["face.nose_length"] = "Longitud de la nariz", ["face.lips"] = "Labios",
            ["equipment.hands.mitts"] = "Mitones de cuero", ["equipment.hands.mitts.description"] = "Mitones flexibles que dejan libres las muñecas.",
            ["equipment.hands.mitts.lore"] = "Cortados de los retales de los guantes del taller.",
            ["equipment.hands.bracers"] = "Brazales de viaje", ["equipment.hands.bracers.description"] = "Brazales atados que protegen los antebrazos.",
            ["equipment.hands.bracers.lore"] = "Los guías del paso los llevan para apartar las zarzas.",
            ["hair.style"] = "Peinado", ["hair.style.short"] = "Corto", ["hair.style.medium"] = "Media melena", ["hair.style.wavy"] = "Ondulado", ["hair.style.curly"] = "Rizado",
            ["hair.style.long"] = "Largo", ["hair.style.ponytail"] = "Coleta", ["hair.style.buns"] = "Moños", ["hair.style.shaved"] = "Rapado", ["hair.style.bald"] = "Sin pelo",
            ["hair.colour"] = "Color", ["hair.colour.ink"] = "Tinta", ["hair.colour.brown"] = "Castaño oscuro", ["hair.colour.chestnut"] = "Castaño", ["hair.colour.hazel"] = "Avellana",
            ["hair.colour.auburn"] = "Caoba", ["hair.colour.copper"] = "Cobrizo", ["hair.colour.honey"] = "Miel", ["hair.colour.wheat"] = "Trigo", ["hair.colour.ash"] = "Ceniza",
            ["hair.colour.silver"] = "Plateado", ["hair.colour.mist"] = "Bruma azul", ["hair.colour.moss"] = "Musgo",
            ["eyes.colour"] = "Iris", ["eyes.colour.brown"] = "Marrón", ["eyes.colour.hazel"] = "Avellana", ["eyes.colour.amber"] = "Ámbar", ["eyes.colour.green"] = "Verde",
            ["eyes.colour.sage"] = "Salvia", ["eyes.colour.blue"] = "Azul", ["eyes.colour.ice"] = "Glaciar", ["eyes.colour.grey"] = "Gris", ["eyes.colour.violet"] = "Violeta", ["eyes.colour.aether"] = "Éter",
            ["body.type"] = "Cuerpo", ["body.type.broad"] = "Complexión ancha", ["body.type.slight"] = "Complexión fina",
            ["shape.height"] = "Estatura", ["shape.build"] = "Corpulencia",
            ["outfit.torso"] = "Parte de arriba", ["dye.torso"] = "Tinte de arriba", ["outfit.legs"] = "Parte de abajo", ["dye.legs"] = "Tinte de abajo",
            ["outfit.feet"] = "Botas", ["dye.feet"] = "Color del cuero", ["outfit.scarf"] = "Bufanda", ["dye.scarf"] = "Tinte de la bufanda",
            ["outfit.hands"] = "Guantes", ["outfit.head"] = "Tocado", ["outfit.back"] = "Bolsa",
            ["dye.feet.original"] = "Original", ["dye.feet.tan"] = "Cuero claro", ["dye.feet.chestnut"] = "Castaño", ["dye.feet.dark"] = "Marrón oscuro", ["dye.feet.black"] = "Negro",
            ["dye.feet.grey"] = "Gris", ["dye.feet.red"] = "Cereza", ["dye.feet.green"] = "Cardenillo",
            ["preset.brumeval"] = "Aprendiz de Betel", ["preset.workshop"] = "Manos de taller", ["preset.autumn"] = "Sendero de otoño", ["preset.watch"] = "Guardia nocturna", ["preset.herbs"] = "Recolectora de hierbas",

            ["equipment.torso.apprentice"] = "Túnica del aprendiz", ["equipment.torso.apprentice.description"] = "Una túnica azul, resistente y bien cortada.",
            ["equipment.torso.apprentice.lore"] = "El azul de Betel se saca de una flor que solo crece junto al arroyo. Se regala a quienes empiezan su aprendizaje.",
            ["equipment.torso.artisan"] = "Camisa del artesano", ["equipment.torso.artisan.description"] = "Una camisa ligera de lino, con las mangas remangadas.",
            ["equipment.torso.artisan.lore"] = "En los talleres del pueblo, una buena camisa se reconoce por sus zurcidos.",
            ["equipment.legs.apprentice"] = "Pantalón del aprendiz", ["equipment.legs.apprentice.description"] = "Un pantalón flexible, hecho para las largas caminatas.",
            ["equipment.legs.apprentice.lore"] = "Las rodillas están reforzadas: los aprendices pasan mucho tiempo observando el suelo.",
            ["equipment.legs.artisan"] = "Pantalón de lona", ["equipment.legs.artisan.description"] = "Una lona amplia y cómoda.",
            ["equipment.legs.artisan.lore"] = "Tejido por la casa junto al puente, con un bolsillo interior para las herramientas pequeñas.",
            ["equipment.feet.apprentice"] = "Botas del aprendiz", ["equipment.feet.apprentice.description"] = "Buenas botas de cuero con vuelta.",
            ["equipment.feet.apprentice.lore"] = "El cuero guarda la huella de cada camino. Estas aún esperan muchos.",
            ["equipment.feet.artisan"] = "Botines de taller", ["equipment.feet.artisan.description"] = "Unos botines bajos, fáciles de calzar.",
            ["equipment.feet.artisan.lore"] = "La suela no resbala en las piedras mojadas de la fuente.",
            ["equipment.hands.artisan"] = "Guantes del artesano", ["equipment.hands.artisan.description"] = "Guantes de cuero con hebillas, gastados lo justo.",
            ["equipment.hands.artisan.lore"] = "Hay una inicial grabada en el interior de la muñeca izquierda. Ya no se puede leer.",
            ["equipment.head.hood"] = "Capucha de viaje", ["equipment.head.hood.description"] = "Protege del viento y de la bruma de la mañana.",
            ["equipment.head.hood.lore"] = "Los ancianos dicen que la bruma del valle habla a quienes llevan la cabeza cubierta.",
            ["equipment.scarf.traveler"] = "Bufanda del viajero", ["equipment.scarf.traveler.description"] = "Una larga bufanda de lana rojiza.",
            ["equipment.scarf.traveler.lore"] = "Ha cruzado más puertos de montaña que su dueño.",
            ["equipment.scarf.brumeval"] = "Bufanda de Betel", ["equipment.scarf.brumeval.description"] = "Una bufanda azul ribeteada con hilo de oro, regalo de Elwen.",
            ["equipment.scarf.brumeval.lore"] = "El dibujo sigue las runas del viejo arco. Cerca de las piedras, el hilo parece calentarse.",
            ["equipment.back.satchel"] = "Morral de viaje", ["equipment.back.satchel.description"] = "Una bolsa de cuero que se lleva a la cadera.",
            ["equipment.back.satchel.lore"] = "En el fondo hay un mapa doblado en ocho, demasiado gastado para leerse."
        };

        /// <summary>The fabric dyes share their names, whatever the garment.</summary>
        public static readonly Dictionary<string, string> Dyes = new Dictionary<string, string>
        {
            ["original"] = "Original", ["midnight"] = "Medianoche", ["teal"] = "Verde azulado", ["forest"] = "Bosque", ["moss"] = "Musgo", ["ochre"] = "Ocre",
            ["rust"] = "Óxido", ["burgundy"] = "Burdeos", ["plum"] = "Ciruela", ["slate"] = "Pizarra", ["ivory"] = "Marfil"
        };

        public static string Of(string key)
        {
            if (All.TryGetValue(key, out string text)) return text;
            if (WorldContent.SpanishOf(key) is string world) return world;
            foreach (string garment in new[] { "dye.torso.", "dye.legs.", "dye.scarf." })
                if (key.StartsWith(garment) && Dyes.TryGetValue(key.Substring(garment.Length), out text)) return text;
            return null;
        }
    }
}
