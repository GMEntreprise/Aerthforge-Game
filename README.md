# Aetherforge — Phase 01 : Brumeval

Tranche jouable d'un RPG d'artisanat à la troisième personne : explorer le village de Brumeval, franchir le pont, trouver l'arche ancienne et récolter un Éclat d'Aether. Entièrement hors ligne.

- **Unity 6000.7.0f1 (6.7 LTS)**, URP 17.7, Input System, Cinemachine, UI Toolkit
- Git LFS requis (`git lfs install` avant de cloner)

## Jouer

**Jeu compilé (Mac Apple Silicon)** : ouvrir `Builds/macOS/Aetherforge.app`. Le dossier `Builds/` n'est pas versionné ; pour le recréer : menu *Aetherforge > Build > macOS Release*.

**Dans Unity** : ouvrir le projet avec 6000.7.0f1, ouvrir `Assets/Aetherforge/Scenes/World/Brumeval.unity`, appuyer sur Play.

| Action | Clavier / souris | Manette |
|---|---|---|
| Se déplacer | WASD (ZQSD en AZERTY) ou flèches | Stick gauche |
| Caméra / zoom | Souris / molette | Stick droit |
| Sprinter | Maj | L3 |
| Sauter | Espace | A |
| Ramasser | E | voir l'invite à l'écran |
| Inventaire | I | Y |
| Pause, fermer | Échap | Start |

Pour trouver l'éclat : suivre le chemin jusqu'à la fontaine, continuer tout droit, passer le pont, franchir l'arche.

## Reconstruire et vérifier

| But | Menu Unity | Ligne de commande |
|---|---|---|
| Configuration et contenu | Aetherforge > Setup > Create Initial Configuration | `Tools/unity.sh method Aetherforge.EditorTools.SetupMenu.CreateConfiguration` |
| Scène complète | … > Create First Playable Scene | `Tools/unity.sh method Aetherforge.EditorTools.SetupMenu.CreateScene` |
| Contrôles | … > Validate Project / Validate Scene References / Run Content Validation | |
| Tests | Window > General > Test Runner | `Tools/unity.sh test EditMode`, `Tools/unity.sh test PlayMode` |
| Captures de contrôle | | `Tools/capture.sh` |
| Tout reconstruire et tester | | `Tools/check.sh` |

Fermer l'éditeur avant d'utiliser la ligne de commande. **« Create First Playable Scene » remplace la scène** : une retouche faite à la main dans Brumeval.unity serait perdue ; modifier plutôt `ValleyLayout`, `WorldBuilder` ou `GameplayBuilder`.

Documentation : [architecture](Documentation/ARCHITECTURE.md) · [direction artistique](Documentation/ART_DIRECTION.md) · [assets et licences](Documentation/ASSET_REGISTER.md) · [tests](Documentation/TEST_REPORT.md) · [performances](Documentation/PERFORMANCE.md) · [rapport de phase](Documentation/PHASE_01_REPORT.md)
