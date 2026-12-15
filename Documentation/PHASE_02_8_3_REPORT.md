# AETHERFORGE — phase 2.8.3, état au 15/12/2026

Commits : `c7e7fdc`, `1fe3baf` et `1e4388c`, sur la base `a0bcd67` (phase 2.8).

| Critère | Statut | Preuve |
|---|---|---|
| Salut : bras et poignet naturels | PASS | `GREETING_ANIMATION_FIX.md`. Cassure du poignet de 118° avant, 71° après, pour 65° dans le clip capturé. 3 tests. Captures de face, de profil et de dos. |
| Enceinte continue de Béthel, entrée par les portes seulement | PASS | `FORTRESS_DESIGN.md`, 5 tests EditMode et 3 tests PlayMode, captures de jour et de nuit |
| Touche de carte AZERTY (« [,] » au lieu de « M ») | PASS | Liaison par caractère, test dédié |
| Tutoriel de pêche affiché hors contexte | PASS | Tutoriels liés à un lieu, test domaine et test en jeu |
| Roue des gestes (11 gestes animés, clavier et manette) | PASS | `PLAYER_ACTIONS.md`, tests domaine et PlayMode, captures |
| Accueil à la première arrivée | PASS | `ONBOARDING.md`, test, capture |
| Mini-carte lisible (sans taches de végétation) | PASS | Capture `minicarte.png` |
| Bibliothèque Mixamo sélective, hors du projet, provenance tracée | PASS | `MIXAMO_LIBRARY.md`. 58 clips locaux, 14 dans le projet, statut REQUIRES_VERIFICATION. |
| Humain réaliste habillé (laboratoire) | PASS (labo) | `CHARACTER_ASSET_AUDIT.md`, captures `Phase0282` |
| Remplacement d'Aubin par l'humain réaliste dans le jeu | **NOT RUN** | Il faut porter la personnalisation, les deux morphologies et la compatibilité des sauvegardes vers ce corps |
| Six tenues distinctes | **NOT RUN** | Une seule tenue faite (l'apprenti) |
| Refonte complète du créateur de personnage | **NOT RUN** | — |
| Enchaînement au clic gauche, objets à pousser | **NOT RUN** | — |
| Gardes, chemin de ronde, portail animé, château | **NOT RUN** | — |
| Pêche avec les clips Mixamo | **NOT RUN** | Clips importés. La pose actuelle passe les tests de prise de canne et de poignet. |
| Profils graphiques à 4 niveaux | **NOT RUN** | — |
| Windows | BLOCKED | Pas de module Windows installé |

## Tests à la fin de ce lot

Domaine 189/189, EditMode 225/225, PlayMode : tous verts après corrections. Les captures explicites ne font pas partie des suites.

## Comment voir les nouveautés

Lancer `Builds/macOS/Aetherforge.app`.

- **G** salue ; maintenir **V** ouvre la roue des gestes.
- La forteresse se voit dès la route d'arrivée, et la porte nord est sur la route de l'Arche.
- L'accueil n'apparaît qu'une fois par machine. Pour le revoir, il faut effacer la préférence `onboarding.welcome`.
- L'humain réaliste se voit dans `Scenes/Lab/CharacterLab.unity`, dans l'éditeur.

## Corrections après la session de jeu du 15/12 (défauts signalés)

Chaque défaut a d'abord été reproduit, en jeu ou par un test qui échouait, puis corrigé à sa source et protégé par un test.

| Défaut | Cause racine | Correction | Preuve |
|---|---|---|---|
| **On traversait les murailles** | `CityWalls.Solid` ajoutait un quart de tour à une orientation déjà correcte. Chaque boîte de 3,2 m était posée en travers du mur et ne couvrait que 1,7 m. | Orientation corrigée | Audit sur tout le périmètre (tous les 50 cm, à 0,3, 1 et 1,7 m) : **348 trous sur 1 284 avant, 0 après** (`EveryHalfMetreOfWallStops…`) |
| L'eau entrait dans un mur plein | La rivière franchissait l'enceinte sans ouverture | Deux arches d'eau, à l'est et à l'ouest, fermées par une grille de fer. Elles sont calculées à partir du cours réel de la rivière. | `WhereverTheRiverMeets…`, `WadingDownTheRiverStopsAtTheIronGrate`, captures `VisualQA/Defauts` |
| On flottait au-dessus de la charrette | La collision des objets solides était leur boîte englobante, ridelles comprises : on se tenait à 1,53 m du sol | Collision qui suit la forme réelle. Tables, bancs, chaises et tabourets gardent leur boîte, qui sert aux assises et à poser des objets. | `StandingInTheWagonRestsOnItsPlanks` |
| Jarre énorme, mal tenue | Modèle de 70 cm de large, plus large que les épaules. L'IK imposait aux mains des rotations codées en dur (±90°) : poignets cassés de 51° | Jarres et pots à taille réelle (40 cm de large au plus, base au sol). L'IK ne fixe plus que la position des mains. | `AJarIsCarriedInBothHandsAtItsSides` (mains à moins de 8 cm de la surface, poignets corrects), captures `jarre_face`, `jarre_profil` |
| Jambes trop écartées au repos | Le clip de repos écartait les pieds de 54 cm | Mixamo `Breathing_Idle` : 28 cm, choisi sur mesures dans Blender puis en jeu | `AtRestTheFeetStayUnderTheHips…` |
| Poignets de la pêche (régression trouvée par les tests) | Les mêmes rotations de main codées en dur | Position des mains seulement | `TheRodRestsInTheRightHand…`, vert sur deux passages |
| Caméra pendant l'assise | Non reproduit sur un banc : 0° de rotation, aucun zoom, 4,7 cm au plus d'une image à l'autre | Test de garde ajouté | `SittingAndStandingKeepTheViewTheyFound` |

**Limite restante, mesurée :** au repos, les genoux sont à environ 155-159°, contre 169° pour le clip seul. L'IK des pieds abaisse le bassin. Le test empêche seulement que ça empire. Pour redresser, il faudra revoir le calcul de hauteur de la racine dans `BodyPlacement`.
