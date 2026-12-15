# Rapport de tests — Phase 02.6, 14 décembre 2026

## Phase 02.7 — finition d’Aubin

| Vérification | Résultat |
|---|---|
| Domaine (.NET) | 181 réussis |
| Unity EditMode | 195 réussis |
| Unity PlayMode | 89 réussis, 16 scénarios explicites ignorés par la suite globale |
| Lot explicite de captures et d’intégration | 5 réussis, dont le rechargement du profil précédent et l’assise auprès d’un habitant |
| Import des deux avatars | Tests rouges sur les anciens maillages, puis verts avec les expressions faciales sur les nouvelles têtes |
| Coupe de la tunique | Tests rouges sur la longueur précédente, puis verts sur les deux morphologies avec la forme de corpulence |
| Build macOS Apple Silicon | Release et Development générées avec 0 erreur |

La sauvegarde synthétique utilisée par `PrePolishProfileKeepsItsHeroEquipmentAndCompletedQuest` provient du benchmark macOS 2.7 précédant ces retouches. Le test ouvre le menu titre, continue la partie et contrôle la coiffure et les pièces équipées au chargement de la vallée. Les captures comparables et les vidéos sont dans [VisualQA/Aubin](VisualQA/Aubin).


## Phase 02.7 — pêche et entrée sud

| Vérification | Résultat observé |
|---|---|
| Référence du domaine | 181 réussis |
| Référence EditMode | 191 réussis |
| Référence PlayMode | 86 réussis, 12 captures explicites ignorées |
| Pêche, test rouge | Échec attendu, tutoriel visible pendant l’attente |
| Pêche, test vert | Les trois scénarios de jeu passent, avec une capture explicite de la pêche |
| Porte, test rouge | Échec attendu, porte absente de la scène de référence |
| Première régression PlayMode | 86 réussis, 2 échecs d’assise et 14 captures explicites ignorées |
| Correction des repères locaux | 3 scénarios de jeu et 1 capture passent. Les tours ne gênent plus le banc ni le rebord de la fontaine. |
| Domaine final | 181 réussis |
| EditMode final | 191 réussis |
| PlayMode final | 88 réussis, 14 captures explicites ignorées |
| Captures explicites de la phase | Vues comparables de la place et de l’entrée, pêche, film du lancer et de l’attente |

Les tests de pêche couvrent la présence de la canne, la prise unique, l’annulation et les instructions de la phase d’attente. Le nouveau test de traversée part de la route sud, passe sous la voûte avec les entrées de mouvement et vérifie l’appui en sortie. La régression d’assise a détecté le repère des colliders, que ce test de traversée ne couvrait pas. Unity a rejoué les scénarios d’assise après correction.


| Suite | Résultat |
|---|---|
| Domaine (`Tools/DomainTests`, dotnet) | 181 / 181 |
| EditMode (Unity) | 191 / 191 |
| PlayMode (Unity) | 86 / 86, 12 captures explicites lancées à part |

## Nouveaux tests

- Domaine / EditMode : horloge et périodes, météo (Markov, fondu, sauvegarde), registre des lieux (découverte unique, repère, persistance), projection carte/minicarte, migrations de sauvegarde 1→2→3, tutoriels (action requise, passer, revoir), pêche (lancer, touche, ferrage, tension bornée, casse, mode assisté, prise unique, poisson gardé si sac plein, 1,5 s de lecture de jauge), conversation d'habitant (questions, retours, au revoir), mode Carte dans la pile de modes, couverture des traductions FR/EN/ES.
- PlayMode `WorldTests` : le temps passe et s'arrête en pause ; découverte de Béthel une fois avec bannière ; carte, repère, minicarte ; tutoriel terminé seulement par l'action ; statut traduit ; habitants rentrés la nuit hors de vue, Elian dehors, retour à l'aube ; journal « Objectif suivi » et objectif dans le statut.
- PlayMode `FishingTests` : poste sans canne refusé ; canne prise une fois, poisson pris une fois, Échap range la canne sans menu pause.
- PlayMode `VillageTests` : conversation d'habitant (questions, caméra rendue, retour au travail).

## Tests adaptés

- Salutations : l'heure est fixée à midi (les mots du matin et du soir sont testés dans le domaine).

## Non vérifié

- Manette physique, Windows (BLOCKED : pas de machine), voix enregistrées (BLOCKED : aucune voix sous licence compatible).
- Benchmark dédié de la carte ouverte, de la pêche et de la pluie.

# Rapport de tests — Phase 02.5, 14 décembre 2026

| Suite | Résultat |
|---|---|
| Domaine (`dotnet test`) | **PASS** 145/145 |
| EditMode | **PASS** 155/155 |
| PlayMode | **PASS** 76/76 ; 10 outils de capture explicites ignorés |
| Validateurs (projet, contenu, trois langues, scènes, routines des habitants) | **PASS** |

État de départ de la phase 2.5 (travail de l'autre agent, non modifié) : domaine 118, EditMode 128, PlayMode 64 réussis
et **2 échecs** (porte de l'auberge masquée par un habitant ; salut resté en français), corrigés.

## Nouveaux tests

- Domaine : `VillageLifeTests` (réservations, objets portés, sauvegarde v2, salutations), `ResidentRoutineTests`.
- PlayMode : `VillageTests` (assise à côté d'Alba, margelle, chaise déplacée et rechargée, chaise occupée, jarre sur la
  table et rechargée, refus de pose, boire au ruisseau et à la fontaine, mains pleines, meubles non escaladés,
  salutations en trois langues, salut, frapper).
- Outils explicites : `VillageCapture`, `FaceCapture`, `VillageTests.TraceResidents`.

Méthode : les tests attendent un état du jeu (`Until`) et non une durée ; les sous-titres suivent le temps réel.
Les tests de rechargement créent un profil, sauvegardent sur le disque d'un dossier temporaire, quittent, relisent.

## Non vérifié

Partie de quinze minutes jouée à la main, manette et AZERTY physiques, écoute des sons : **NOT RUN**.
Build Windows : **BLOCKED** (module absent).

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
