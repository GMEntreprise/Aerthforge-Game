namespace Aetherforge.EditorTools
{
    /// <summary>Every authored line of the interface, the quest and the dialogue, in French and English.</summary>
    internal static class GameTexts
    {
        public static readonly (string key, string fr, string en)[] All =
        {
            ("hud.region", "Brumeval", "Brumeval"),
            ("hud.hints", "{Move}  se déplacer  ·  {Sprint}  sprinter  ·  {Crouch}  s'accroupir  ·  {Jump}  sauter\n{Inventory}  inventaire  ·  {QuestJournal}  journal  ·  {Pause}  pause",
                "{Move}  move  ·  {Sprint}  sprint  ·  {Crouch}  crouch  ·  {Jump}  jump\n{Inventory}  inventory  ·  {QuestJournal}  journal  ·  {Pause}  pause"),

            ("key.none", "—", "—"), ("key.Space", "Espace", "Space"), ("key.Left Shift", "Maj", "Shift"), ("key.Shift", "Maj", "Shift"), ("key.Right Shift", "Maj droite", "Right Shift"),
            ("key.Left Control", "Ctrl", "Ctrl"), ("key.Left Ctrl", "Ctrl", "Ctrl"), ("key.Control", "Ctrl", "Ctrl"), ("key.Right Control", "Ctrl droite", "Right Ctrl"), ("key.Escape", "Échap", "Esc"),
            ("key.Caps Lock", "Verr. maj.", "Caps Lock"), ("key.Enter", "Entrée", "Enter"), ("key.Tab", "Tab", "Tab"), ("key.Backspace", "Retour arrière", "Backspace"),
            ("key.Left Alt", "Alt", "Alt"), ("key.Right Alt", "Alt droite", "Right Alt"), ("key.Left Button", "Clic gauche", "Left click"), ("key.Right Button", "Clic droit", "Right click"), ("key.Middle Button", "Clic molette", "Middle click"),
            ("key.LMB", "Clic gauche", "Left click"), ("key.RMB", "Clic droit", "Right click"), ("key.MMB", "Clic molette", "Middle click"),
            ("key.Up Arrow", "Flèche haut", "Up arrow"), ("key.Down Arrow", "Flèche bas", "Down arrow"), ("key.Left Arrow", "Flèche gauche", "Left arrow"), ("key.Right Arrow", "Flèche droite", "Right arrow"),
            ("key.W/A/S/D", "WASD", "WASD"), ("key.Z/Q/S/D", "ZQSD", "ZQSD"), ("key.LS", "Stick gauche", "Left stick"),
            ("key.Left Stick Press", "L3", "L3"), ("key.Right Stick Press", "R3", "R3"), ("key.D-Pad/Left", "Croix gauche", "D-pad left"), ("key.D-Pad/Right", "Croix droite", "D-pad right"),
            ("key.D-Pad Left", "Croix gauche", "D-pad left"), ("key.D-Pad Right", "Croix droite", "D-pad right"), ("key.D-Pad/Up", "Croix haut", "D-pad up"), ("key.D-Pad/Down", "Croix bas", "D-pad down"),

            ("interaction.gather_aether_shard", "Ramasser l'Éclat d'Aether", "Gather the Aether Shard"), ("interaction.failed", "Impossible de ramasser cet objet", "Unable to gather this"),
            ("interaction.open_door", "Ouvrir", "Open"), ("interaction.close_door", "Fermer", "Close"), ("interaction.door_locked", "Porte verrouillée", "Locked door"),
            ("interaction.open_chest", "Ouvrir un coffre", "Open the chest"), ("interaction.talk_elwen", "Parler à Elwen", "Talk to Elwen"),

            ("item.aether_shard.name", "Éclat d'Aether", "Aether Shard"),
            ("item.aether_shard.description", "Un fragment lumineux retrouvé près des anciennes pierres de la vallée.", "A luminous fragment found near the valley's ancient stones."),
            ("item.aether_shard.lore", "Il pulse lentement, comme une respiration. Tenu près de l'oreille, on croirait entendre quelqu'un murmurer très loin.", "It pulses slowly, like breathing. Held to the ear, it sounds as if someone were whispering far away."),
            ("item.equip", "Équiper", "Equip"), ("item.unequip", "Retirer", "Remove"), ("item.examine", "Examiner", "Examine"), ("item.compare", "Comparer", "Compare"),
            ("item.comparing", "Aperçu : {0}, à la place de : {1}", "Preview: {0}, instead of: {1}"),
            ("rarity.Common", "Commun", "Common"), ("rarity.Uncommon", "Peu commun", "Uncommon"), ("rarity.Rare", "Rare", "Rare"),

            ("inventory.full", "Inventaire plein", "Inventory full"), ("inventory.empty_slot", "Emplacement vide", "Empty slot"), ("inventory.quantity", "Quantité :", "Quantity:"),
            ("equipment.full", "Inventaire plein : libérez un emplacement avant de retirer cette pièce", "Inventory full: free a slot before removing this piece"),
            ("equipment.required", "Cette pièce peut être remplacée, mais pas retirée", "This piece can be replaced, but not removed"), ("equipment.nothing", "Rien", "Nothing"),
            ("slot.Head", "Tête", "Head"), ("slot.Torso", "Torse", "Torso"), ("slot.Legs", "Jambes", "Legs"), ("slot.Feet", "Pieds", "Feet"), ("slot.Hands", "Mains", "Hands"), ("slot.Scarf", "Écharpe", "Scarf"), ("slot.Back", "Sac", "Bag"),

            ("book.Inventory", "Inventaire", "Inventory"), ("book.Character", "Personnage", "Character"), ("book.Journal", "Journal", "Journal"), ("book.settings", "Paramètres", "Settings"), ("book.close", "Fermer", "Close"),
            ("book.worn", "Tenue portée", "Worn outfit"), ("book.customize", "Personnaliser mon apparence", "Customise my appearance"),
            ("journal.active", "Quêtes en cours", "Active quests"), ("journal.completed", "Quêtes terminées", "Completed quests"), ("journal.active_none", "Aucune quête en cours. Quelqu'un au pont aurait peut-être besoin d'aide.", "No active quest. Someone at the bridge may need help."),
            ("journal.completed_none", "Aucune quête terminée pour l'instant.", "No completed quest yet."), ("journal.objective", "Objectif", "Objective"), ("journal.reward", "Récompense", "Reward"),
            ("quest.updated", "Journal mis à jour :", "Journal updated:"), ("quest.completed", "Quête terminée :", "Quest completed:"),

            ("pause.title", "Pause", "Paused"), ("pause.resume", "Reprendre", "Resume"), ("pause.settings", "Paramètres", "Settings"), ("pause.menu", "Menu principal", "Main menu"), ("pause.quit", "Quitter", "Quit"),
            ("pause.confirm_quit", "Quitter le jeu ? Votre progression est enregistrée.", "Quit the game? Your progress is saved."),
            ("dialog.cancel", "Annuler", "Cancel"), ("dialog.ok", "Compris", "Understood"),

            ("title.subtitle", "La vallée de Brumeval", "The valley of Brumeval"), ("title.continue", "Continuer", "Continue"), ("title.new_game", "Nouvelle partie", "New game"), ("title.customize", "Personnaliser", "Customise"),
            ("title.settings", "Paramètres", "Settings"), ("title.quit", "Quitter", "Quit"),
            ("title.confirm_new", "Commencer une nouvelle partie ? Le personnage actuel sera remplacé ; une copie de sa sauvegarde est archivée.", "Start a new game? The current character will be replaced; a copy of its save is archived."),
            ("title.damaged", "La sauvegarde est illisible. Elle est conservée sur le disque et sera archivée si vous commencez une nouvelle partie.", "The save cannot be read. It stays on disk and will be archived if you start a new game."),
            ("title.too_recent", "Cette sauvegarde vient d'une version plus récente du jeu. Elle n'a pas été modifiée.", "This save comes from a newer version of the game. It was not modified."),
            ("title.recovered", "La dernière sauvegarde était abîmée : la précédente a été restaurée.", "The last save was damaged: the previous one was restored."),

            ("creator.title", "Créer mon personnage", "Create my character"), ("creator.title_edit", "Personnaliser", "Customise"),
            ("creator.category.Identity", "Identité", "Identity"), ("creator.category.Skin", "Apparence", "Appearance"), ("creator.category.Face", "Visage", "Face"), ("creator.category.Hair", "Cheveux", "Hair"),
            ("creator.category.Eyes", "Yeux", "Eyes"), ("creator.category.Silhouette", "Silhouette", "Figure"), ("creator.category.Outfit", "Tenue", "Outfit"), ("creator.category.Accessories", "Accessoires", "Accessories"),
            ("creator.name", "Nom du personnage", "Character name"), ("creator.presets", "Apparences de départ", "Starting looks"),
            ("creator.name_error.Empty", "Choisissez un nom.", "Choose a name."), ("creator.name_error.TooLong", "Ce nom est trop long (24 caractères au plus).", "This name is too long (24 characters at most)."),
            ("creator.name_error.UnsupportedCharacter", "Ce nom contient un caractère non pris en charge.", "This name contains an unsupported character."),
            ("creator.randomize", "Aléatoire", "Randomise"), ("creator.undo", "Annuler", "Undo"), ("creator.redo", "Rétablir", "Redo"), ("creator.reset_all", "Tout réinitialiser", "Reset all"), ("creator.reset", "Réinitialiser", "Reset"),
            ("creator.lock", "Verrouiller au tirage", "Keep when randomising"), ("creator.back", "Retour", "Back"), ("creator.start", "Commencer l'aventure", "Begin the adventure"), ("creator.save", "Enregistrer les modifications", "Save changes"),
            ("creator.abandon", "Abandonner les modifications ?", "Discard the changes?"), ("creator.abandon_yes", "Abandonner", "Discard"), ("creator.abandon_no", "Continuer à modifier", "Keep editing"),
            ("option.none", "Aucun", "None"),
            ("preview.face", "Visage", "Face"), ("preview.upper", "Buste", "Bust"), ("preview.full", "En pied", "Full"), ("preview.back", "Dos", "Back"), ("preview.reset", "Recentrer", "Reset"),
            ("preview.idle", "Repos", "Idle"), ("preview.walk", "Marche", "Walk"), ("preview.run", "Course", "Run"), ("preview.neutral", "Lumière neutre", "Neutral light"), ("preview.outdoor", "Extérieur", "Outdoors"),

            ("settings.title", "Paramètres", "Settings"), ("settings.apply", "Appliquer", "Apply"), ("settings.cancel", "Annuler", "Cancel"), ("settings.defaults", "Restaurer les valeurs par défaut", "Restore defaults"),
            ("settings.unsaved", "Des réglages n'ont pas été enregistrés.", "Some settings have not been saved."), ("settings.discard", "Ne pas enregistrer", "Discard"),
            ("settings.keep", "Conserver", "Keep"), ("settings.revert", "Revenir", "Revert"), ("settings.confirm_display", "Conserver cet affichage ? Retour à l'affichage précédent dans {0} s.", "Keep this display? Reverting to the previous one in {0} s."),
            ("settings.native", "Native", "Native"), ("settings.restore_controls", "Restaurer toutes les commandes de cet appareil ?", "Restore every control of this device?"),
            ("settings.keyboard", "Clavier et souris", "Keyboard and mouse"), ("settings.gamepad", "Manette", "Gamepad"), ("settings.waiting", "Appuyez sur une commande…", "Press a control…"), ("settings.default", "Par défaut", "Default"),
            ("settings.fixed_keyboard", "Échap annule la saisie. La souris, la molette, Échap et les flèches restent toujours disponibles.", "Esc cancels. The mouse, the wheel, Esc and the arrow keys always remain available."),
            ("settings.fixed_gamepad", "Échap annule la saisie. Les sticks, la croix haut et bas, et le bouton Menu restent toujours disponibles.", "Esc cancels. The sticks, d-pad up and down, and the Menu button always remain available."),
            ("settings.reserved", "« {0} » est réservé à une commande essentielle.", "“{0}” is reserved for an essential control."), ("settings.conflict", "« {0} » est déjà utilisé par : {1}. Échanger les deux commandes ?", "“{0}” is already used by: {1}. Swap the two controls?"), ("settings.swap", "Échanger", "Swap"),
            ("settings.tab.General", "Général", "General"), ("settings.tab.Controls", "Commandes", "Controls"), ("settings.tab.Character", "Personnage", "Character"), ("settings.tab.Camera", "Caméra", "Camera"), ("settings.tab.Gamepad", "Manette", "Gamepad"),
            ("settings.tab.Graphics", "Graphismes", "Graphics"), ("settings.tab.Display", "Affichage", "Display"), ("settings.tab.Audio", "Audio", "Audio"), ("settings.tab.Accessibility", "Accessibilité", "Accessibility"), ("settings.tab.Interface", "Interface", "Interface"),
            ("settings.English", "Langue", "Language"), ("settings.Hints", "Aide des commandes", "Control hints"), ("settings.QuestTracker", "Suivi de l'objectif", "Objective tracker"), ("settings.ConfirmQuit", "Confirmer avant de quitter", "Confirm before quitting"),
            ("settings.SprintToggle", "Sprint", "Sprint"), ("settings.CrouchToggle", "Accroupissement", "Crouch"), ("settings.WalkByDefault", "Allure par défaut", "Default pace"),
            ("settings.MouseX", "Sensibilité horizontale", "Horizontal sensitivity"), ("settings.MouseY", "Sensibilité verticale", "Vertical sensitivity"), ("settings.InvertX", "Inverser l'axe horizontal", "Invert horizontal axis"), ("settings.InvertY", "Inverser l'axe vertical", "Invert vertical axis"),
            ("settings.CameraDistance", "Distance", "Distance"), ("settings.FieldOfView", "Champ de vision", "Field of view"), ("settings.CameraSmoothing", "Lissage du suivi", "Follow smoothing"), ("settings.Recentre", "Recentrage automatique", "Automatic recentring"),
            ("settings.PadSensitivity", "Sensibilité du stick", "Stick sensitivity"), ("settings.DeadZone", "Zone morte", "Dead zone"), ("settings.Vibration", "Vibrations", "Vibration"),
            ("settings.Quality", "Qualité générale", "Overall quality"), ("settings.Shadows", "Ombres", "Shadows"), ("settings.Vegetation", "Densité de l'herbe", "Grass density"), ("settings.Textures", "Textures", "Textures"), ("settings.AntiAliasing", "Anticrénelage", "Anti-aliasing"),
            ("settings.AmbientOcclusion", "Occlusion ambiante", "Ambient occlusion"), ("settings.RenderScale", "Échelle de rendu", "Render scale"),
            ("settings.Resolution", "Résolution", "Resolution"), ("settings.Fullscreen", "Plein écran", "Fullscreen"), ("settings.VSync", "Synchronisation verticale", "VSync"), ("settings.FrameLimit", "Limite d'images par seconde", "Frame rate limit"),
            ("settings.MasterVolume", "Volume général", "Master volume"), ("settings.MusicVolume", "Musique", "Music"), ("settings.AmbienceVolume", "Ambiance", "Ambience"), ("settings.EffectsVolume", "Effets", "Effects"), ("settings.InterfaceVolume", "Interface", "Interface"),
            ("settings.InterfaceScale", "Taille de l'interface", "Interface scale"), ("settings.TextSize", "Taille du texte", "Text size"), ("settings.ReducedMotion", "Mouvements réduits", "Reduced motion"),
            ("language.fr", "Français", "Français"), ("language.en", "English", "English"), ("choice.yes", "Oui", "Yes"), ("choice.no", "Non", "No"), ("choice.hold", "Maintenir", "Hold"), ("choice.toggle", "Basculer", "Toggle"), ("choice.run", "Course", "Run"), ("choice.walk", "Marche", "Walk"),
            ("choice.off", "Sans", "Off"), ("choice.hard", "Nettes", "Hard"), ("choice.soft", "Douces", "Soft"), ("choice.fxaa", "FXAA", "FXAA"), ("choice.smaa", "SMAA", "SMAA"), ("choice.unlimited", "Sans limite", "Unlimited"), ("choice.30", "30", "30"), ("choice.60", "60", "60"), ("choice.120", "120", "120"),
            ("choice.small", "Petit", "Small"), ("choice.normal", "Normal", "Normal"), ("choice.large", "Grand", "Large"), ("choice.very_large", "Très grand", "Very large"),
            ("quality.low", "Basse", "Low"), ("quality.medium", "Moyenne", "Medium"), ("quality.high", "Élevée", "High"),

            ("action.Move.up", "Avancer", "Forward"), ("action.Move.down", "Reculer", "Backward"), ("action.Move.left", "Aller à gauche", "Left"), ("action.Move.right", "Aller à droite", "Right"), ("action.Jump", "Sauter", "Jump"), ("action.Sprint", "Sprinter", "Sprint"),
            ("action.ToggleWalk", "Marche lente", "Slow walk"), ("action.AutoWalk", "Marche automatique", "Auto-walk"), ("action.Crouch", "S'accroupir", "Crouch"), ("action.Interact", "Interagir", "Interact"), ("action.Inventory", "Inventaire", "Inventory"),
            ("action.Character", "Personnage", "Character"), ("action.QuestJournal", "Journal", "Journal"), ("action.Pause", "Pause", "Pause"), ("action.Zoom", "Zoom", "Zoom"),

            ("npc.elwen.name", "Elwen", "Elwen"), ("npc.elwen.role", "Gardienne du pont", "Keeper of the bridge"),
            ("quest.whispers_of_the_arch.title", "Les murmures de l'arche", "Whispers of the arch"),
            ("quest.whispers_of_the_arch.summary", "Elwen a remarqué d'étranges fragments près de la vieille arche, au nord du pont. Elle aimerait en voir un de ses propres yeux.", "Elwen has noticed strange fragments near the old arch, north of the bridge. She would like to see one with her own eyes."),
            ("quest.whispers_of_the_arch.step.Explore", "Explorer la vieille arche, au nord du pont", "Explore the old arch, north of the bridge"), ("quest.whispers_of_the_arch.step.Collect", "Trouver un Éclat d'Aether près de l'arche", "Find an Aether Shard near the arch"),
            ("quest.whispers_of_the_arch.step.Return", "Apporter l'Éclat d'Aether à Elwen", "Bring the Aether Shard to Elwen"),

            ("elwen.intro", "Tu es nouveau dans la vallée, n'est-ce pas ?\nDepuis quelques jours, d'étranges fragments apparaissent près de la vieille arche. Personne ne sait vraiment d'où ils viennent.", "You are new to the valley, aren't you?\nFor a few days now, strange fragments have been appearing near the old arch. Nobody really knows where they come from."),
            ("elwen.choice.go", "Je peux aller voir.", "I can go and look."), ("elwen.choice.about", "Que sais-tu de ces fragments ?", "What do you know about these fragments?"), ("elwen.choice.later", "Je reviendrai plus tard.", "I'll come back later."),
            ("elwen.accepted", "Merci. Traverse le pont et suis le sentier jusqu'aux pierres. Si tu trouves un fragment, rapporte-le-moi : je te le garderai précieusement, et tu ne repartiras pas les mains vides.", "Thank you. Cross the bridge and follow the path to the stones. If you find a fragment, bring it to me: I will look after it, and you won't leave empty-handed."),
            ("elwen.choice.have", "J'en ai justement un sur moi.", "I happen to have one with me."), ("elwen.choice.leave", "À bientôt, Elwen.", "See you soon, Elwen."),
            ("elwen.about", "Ils luisent à la tombée du jour, et les pierres bourdonnent quand on les approche. Ma grand-mère disait que l'arche se souvient de ceux qui passent dessous. Je n'y ai jamais cru… jusqu'à la semaine dernière.", "They glow at dusk, and the stones hum when you come near. My grandmother used to say the arch remembers those who pass beneath it. I never believed it… until last week."),
            ("elwen.later", "Prends ton temps. Le pont ne bougera pas, et moi non plus.", "Take your time. The bridge isn't going anywhere, and neither am I."),
            ("elwen.active", "As-tu trouvé quelque chose du côté de l'arche ? Le sentier commence juste de l'autre côté du pont.", "Have you found anything by the arch? The path begins just across the bridge."), ("elwen.choice.searching", "Pas encore, je continue à chercher.", "Not yet, I'm still looking."),
            ("elwen.ready", "Cette lueur dans ta main… Tu en as trouvé un. Puis-je le garder pour l'étudier ?", "That glow in your hand… You found one. May I keep it to study?"), ("elwen.choice.give", "Tiens, il est à toi. (Donner un Éclat d'Aether)", "Here, it's yours. (Give one Aether Shard)"), ("elwen.choice.keep", "J'aimerais le garder encore un peu.", "I'd like to keep it a little longer."),
            ("elwen.thanks", "Il est tiède… comme s'il respirait. Prends cette écharpe : je l'ai tissée avec le motif des runes. Elle te reconnaîtra quand tu repasseras sous l'arche.", "It is warm… as if it were breathing. Take this scarf: I wove it with the pattern of the runes. It will know you when you pass beneath the arch again."), ("elwen.choice.thanks", "Merci, Elwen.", "Thank you, Elwen."),
            ("elwen.after", "Le fragment murmure toujours, la nuit. Je note tout ce que j'entends. Reviens me voir, la vallée n'a pas fini de parler.", "The fragment still whispers at night. I write down everything I hear. Come and see me again, the valley has more to say.")
        };
    }
}
