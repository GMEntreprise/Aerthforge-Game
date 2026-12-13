# Rapport de tests — Phase 02, 13 décembre 2026

Unity 6000.7.0f1, macOS, Apple M5. Commandes : `cd Tools/DomainTests && dotnet test`, `Tools/unity.sh test EditMode`,
`Tools/unity.sh test PlayMode`, résumé par `Tools/results.sh EditMode|PlayMode`.

| Suite | Résultat |
|---|---|
| Domaine (`dotnet test`, sans Unity) | **PASS** 117/117 |
| EditMode (domaine + configuration + commandes et réglages Unity) | **PASS** 127/127 |
| PlayMode (scènes réelles, clavier, souris et manette simulés) | **PASS** 60/60 ; 6 outils de capture ignorés sauf appel explicite |
| Captures `Tools/capture.sh` (phase 01, créateur, rechargement, vallée, films) | **PASS** 4/4 |
| Validateurs Project, Title, Brumeval, Content | **PASS** |
| Builds macOS de développement et finale | **PASS** |
| Lancement de la build finale, journal sans erreur ni exception | **PASS** |
| Banc de performance, 11 scénarios vérifiés | **PASS** (voir PERFORMANCE.md) |

Base de la phase 01 avant modification : 39/39 EditMode, 24/24 PlayMode.

## Isolation

Chaque test PlayMode utilise un dossier de sauvegarde temporaire et des préférences en mémoire
(`GameContext.Isolate`), supprimés à la fin. La vraie sauvegarde et les PlayerPrefs ne sont jamais lus ni écrits.
Les tests attendent un état (mode de jeu, phase de porte, statut de quête) plutôt qu'une durée, sauf pour les
délais d'interface qui suivent le temps réel.

## Couverture (sections 28 et 29 du cahier)

| Domaine | EditMode | PlayMode |
|---|---|---|
| Profil, nom, sauvegarde, migration, corruption | `ProfileTests` (20) | `CreatorTests` : sauvegarde abîmée signalée et intacte, nouvelle partie qui archive l'ancienne |
| Apparence : brouillon, annuler, rétablir, réinitialiser, aléatoire, verrous | `AppearanceTests` (13) | `CreatorTests` : chaque option change l'image, aucune fuite d'objet ni de matériau |
| Créateur | | aperçu tournant (souris et manette), zoom, marche sur place, nom vide refusé, annulation |
| Déplacement, posture | `LocomotionTests` (19), `PostureTests` (12) | `PlayerTests` (12), `PostureTests` (8) : plafond bas, pente, glissement des pieds mesuré, pas comptés |
| Commandes et réglages | `UnityControlsTests` (6), `ModeStackTests` (4) | `InterfaceTests` (10) : réaffectation, écrans imbriqués, manette débranchée, anglais |
| Équipement | `EquipmentTests` (10) | `AdventureTests` : sac ↔ corps, jamais dévêtu |
| Porte, coffre | `WorldLogicTests` | porte franchie dans les deux sens, porte refermée sur le joueur, coffre une seule fois |
| Elwen, dialogue, quête | `WorldLogicTests`, `QuestTests` (9) | quête complète, éclat déjà possédé, sac plein, récompense unique, progression après redémarrage |
| Lumelin | `WorldLogicTests` | fuit un coureur et reste dans sa clairière |
| Phase 01 | `InventoryTests`, `InteractionTests` | `GatheringTests` (7), `PlayerTests` |

Mesure de glissement des pieds (sol plat, médiane du déplacement horizontal du pied posé) : marche 0,22 m/s à
1,36 m/s, course 0,41 m/s à 4,5 m/s, accroupi 0,33 m/s à 1,4 m/s. Pas entendus : 7 pour 6 foulées en course,
11 pour 12 en sprint.

## Tests adaptés

- Les tests de la phase 01 démarrent toujours dans Brumeval, maintenant sans profil (`StartUnsaved`).
- `VisualCapture` : Échap depuis les paramètres revient au menu pause ; il faut une seconde pression pour reprendre.
- Le contrôle « une seule caméra » compte les caméras qui rendent à l'écran : celle du miroir rend dans une texture.

## Non vérifié

| Point | Statut |
|---|---|
| Partie complète jouée à la main | **NOT RUN** |
| Écoute des sons (générés, branchés, déclenchements comptés) | **NOT RUN** |
| Manette physique, clavier AZERTY physique | **NOT RUN** |
| Marche automatique (touche X) | **NOT RUN** : aucun test dédié |
| Build Windows | **BLOCKED** : module Windows non installé |

## Défauts trouvés par les tests de cette phase, corrigés

- Une pression sur Échap fermait deux écrans d'un coup.
- Manette retirée : le jeu ne se mettait pas en pause.
- Pas inaudibles quand le joueur était caché par un mur.
- Accélération démesurée quand une image durait moins de 8 ms (buste penché).
- La capture de la phase 01 restait en pause après les paramètres (conséquence voulue de la première correction).
