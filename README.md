# Aetherforge — Phase 02 : le personnage

Tranche jouable d'un RPG d'artisanat à la troisième personne : créer son personnage, entrer dans le village de Brumeval, ouvrir l'atelier, aider Elwen, la gardienne du pont, à retrouver un Éclat d'Aether près de l'arche, croiser le Lumelin et porter l'écharpe reçue en récompense. Sauvegarde locale, entièrement hors ligne.

- **Unity 6000.7.0f1 (6.7 LTS)**, URP 17.7, Input System, Cinemachine, UI Toolkit
- Git LFS requis (`git lfs install` avant de cloner)

## Jouer

**Jeu compilé (Mac Apple Silicon)** : ouvrir `Builds/macOS/Aetherforge.app`. Le dossier `Builds/` n'est pas versionné ; pour le recréer : menu *Aetherforge > Build > macOS Release*.

**Dans Unity** : ouvrir le projet avec 6000.7.0f1, ouvrir `Assets/Aetherforge/Scenes/Title/Title.unity`, appuyer sur Play. Lancer directement `Scenes/World/Brumeval.unity` joue sans profil et n'enregistre rien.

| Action | Clavier / souris (par défaut) | Manette |
|---|---|---|
| Se déplacer | WASD (ZQSD en AZERTY) ou flèches | Stick gauche |
| Caméra / zoom | Souris / molette | Stick droit / croix haut-bas |
| Sprinter | Maj | L3 |
| S'accroupir | Ctrl gauche | B |
| Marche lente / marche automatique | Verr. Maj / X | R3 / LB |
| Sauter | Espace | A |
| Interagir | E | X |
| Inventaire, personnage, journal | I, P, J | Y, croix droite, croix gauche |
| Pause, fermer | Échap | Start |

Toutes les commandes se réaffectent dans *Paramètres > Commandes*, sauf Échap, Start et la navigation des menus.

Pour la quête : Elwen se tient près du pont, au nord de la place. L'éclat est derrière l'arche, au-delà du pont.

## Reconstruire et vérifier

| But | Menu Unity | Ligne de commande |
|---|---|---|
| Configuration et contenu | Aetherforge > Setup > Create Initial Configuration | `Tools/unity.sh method Aetherforge.EditorTools.SetupMenu.CreateConfiguration` |
| Scène complète | … > Create First Playable Scene | `Tools/unity.sh method Aetherforge.EditorTools.SetupMenu.CreateScene` |
| Contrôles | … > Validate Project / Validate Scene References / Run Content Validation | |
| Tests | Window > General > Test Runner | `Tools/unity.sh test EditMode`, `Tools/unity.sh test PlayMode` |
| Captures et films de contrôle | | `Tools/capture.sh` |
| Tout régénérer (deux scènes et validation) | | `Tools/unity.sh method Aetherforge.EditorTools.SetupMenu.CreateAll` |
| Mesure de performance | | `open -W -n Builds/macOS-Dev/Aetherforge.app --args -benchmark <dossier>` (fenêtre visible) |
| Tout reconstruire et tester | | `Tools/check.sh` |

Fermer l'éditeur avant d'utiliser la ligne de commande. **La génération remplace les scènes** : une retouche faite à la main dans Brumeval.unity ou Title.unity serait perdue ; modifier plutôt `ValleyLayout`, `WorldBuilder`, `GameplayBuilder`, `InhabitantsBuilder` ou `TitleBuilder`.

Documentation : [architecture](Documentation/ARCHITECTURE.md) · [direction artistique](Documentation/ART_DIRECTION.md) · [assets et licences](Documentation/ASSET_REGISTER.md) · [tests](Documentation/TEST_REPORT.md) · [performances](Documentation/PERFORMANCE.md) · [audit](Documentation/PHASE_02_AUDIT.md) · [rapport de phase 02](Documentation/PHASE_02_REPORT.md) · [rapport de phase 01](Documentation/PHASE_01_REPORT.md)
