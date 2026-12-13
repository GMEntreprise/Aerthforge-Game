# Phase 02 — Rapport final

13 décembre 2026 · Unity 6000.7.0f1, URP 17.7 · Mac Apple M5, 16 Go · base auditée : commit `4057989`.

Statuts : **PASS** vérifié par un test automatisé, une mesure ou une image examinée · **FAIL** vérifié et
non conforme · **BLOCKED** impossible ici · **NOT RUN** non vérifié.

## Critères d'acceptation (section 33)

| Critère | Statut | Preuve |
|---|---|---|
| Créer un personnage original | PASS | `CreatorTests.TheConfirmedCharacterEntersTheValleyAndComesBackAfterAReload`, images 02 à 06 |
| Personnaliser son apparence | PASS | `CreatorTests.EveryOptionChangesWhatIsShown`, `UndoRedoResetAndLocksWorkFromTheScreen` |
| Confirmer son nom | PASS | même test (nom « Éloïse d'Orée ») ; nom vide refusé : `AnEmptyNameCannotStartTheAdventure` |
| Entrer dans le monde avec l'apparence choisie | PASS | test ci-dessus, image 24c |
| Marcher, trottiner, sprinter, s'accroupir, sauter | PASS | `PlayerTests`, `PostureTests` (EditMode et PlayMode) |
| Contrôler librement la caméra | PASS | `PlayerTests.Camera*`, `InterfaceTests.CameraIgnoresTheMouseWhileTheInventoryIsOpen` |
| Personnaliser les commandes | PASS | `InterfaceTests.ARebindingWorksAtOnceAndUpdatesThePrompt`, `UnityControlsTests` |
| Ouvrir l'inventaire | PASS | `InterfaceTests.InventorySuspendsMovementThenRestoresIt` |
| Approcher un bâtiment et ouvrir sa porte | PASS | `AdventureTests.TheDoorLetsThePlayerInAndOut` |
| Entrer et sortir du bâtiment | PASS | même test, plancher détecté en bois |
| Approcher Elwen | PASS | `AdventureTests.TheDialogueHoldsThePlayerAndGivesElwenBackToHerRoutine` |
| Accepter la quête | PASS | `AdventureTests.TheQuestIsPlayableFromTheFirstWordToTheNewScarf` |
| Traverser le pont | PASS | `PlayerTests.CrossesTheBridgeOnItsDeck`, film `film_pont.mp4` |
| Observer le Lumelin | PASS | `AdventureTests.TheLumelinFleesARunnerAndStaysInItsClearing`, image 23 |
| Récolter un Éclat d'Aether | PASS | `GatheringTests`, test de quête |
| Revenir auprès d'Elwen et terminer la quête | PASS | test de quête |
| Recevoir l'Écharpe de Brumeval une seule fois | PASS | test de quête (second dialogue), `QuestTests.CompletionTradesOneShardForOneScarfOnlyOnce` |
| Équiper l'écharpe, changement visible immédiat | PASS | test de quête (`Scarf_Brumeval` affichée), image 14 |
| Sauvegarder et recharger le personnage | PASS | `AdventureTests.ProgressSurvivesARestart`, images 24a à 24c |
| Apparence, équipement et quête corrects après rechargement | PASS | mêmes tests |
| Le jeu de la phase 01 fonctionne toujours | PASS | les 24 tests PlayMode de la phase 01 passent, adaptés seulement là où le menu titre précède la vallée |
| Tous les tests requis ont un résultat enregistré | PASS | `TestResults/*.xml`, `TEST_REPORT.md` |
| Aucune régression critique non résolue | PASS | aucune régression par rapport à la phase 01 ; les pics intermittents existaient déjà (section 16) |
| Fonctions non prises en charge documentées | PASS | section 18 |
| Dix minutes de jeu manuel agréable | NOT RUN | aucune session manuelle par une personne ; seuls des parcours pilotés ont été joués |
| Manette physique, clavier AZERTY physique | NOT RUN | testés avec des périphériques simulés seulement |
| Écoute des sons | NOT RUN | sons générés, branchés et déclenchés (compteur de pas vérifié), pas écoutés |
| Build Windows | BLOCKED | module Windows absent de l'installation Unity |

## 1. Audit initial

Détaillé dans [PHASE_02_AUDIT.md](PHASE_02_AUDIT.md) : 39/39 tests EditMode, 24/24 PlayMode, aucun défaut bloquant,
14 constats P1 à P3 (héros figé d'un seul tenant, aucune sauvegarde, contexte de jeu à plat, aucune posture
accroupie, pas d'IK, pas de pas au contact du pied, maisons pleines, pics de 55 à 190 ms inexpliqués…).

## 2. Systèmes conservés

Scène et terrain de Brumeval, végétation, pont, arche, ruisseau, matériaux, éclairage, `LocomotionSimulator`,
`PlayerMotor` (seul à déplacer le joueur), caméra Cinemachine, inventaire atomique, récolte, mixeur et banque de sons,
générateurs d'éditeur. La tenue bleue et l'écharpe orange sont le préréglage de départ officiel.

## 3. Défauts identifiés et 4. corrigés

| Défaut | Correction |
|---|---|
| Constats de l'audit (2 à 13) | Voir sections 5 à 13 |
| Pics de 55 à 190 ms (audit 14) | **Non corrigé** : toujours présents par intermittence (0 à 8 images sur 23 mesures selon la série), cause non déterminée |
| Première ouverture de l'inventaire : image de 491 ms | Personnage du miroir construit et rendu une fois au chargement (`PreviewStage.Prewarm`) |
| Une touche Échap fermait deux écrans d'un coup | `GameFlow.Claim` : un seul effet par image, même quand la touche n'a fait qu'ouvrir une question |
| Manette retirée (et non « déconnectée ») : le jeu ne se mettait pas en pause | Les deux évènements mettent en pause |
| Pas inaudibles quand un mur cache le joueur (animation coupée hors champ) | L'animator du joueur est toujours évalué |
| Peau visible à travers l'encolure de la chemise d'artisan, corps fin | `Garment.HidesOnSlight` masque la poitrine sous cette coupe |
| Penchement du buste exagéré quand une image dure moins de 8 ms | Accélération calculée sur au moins 1/120 s |
| Écharpe traversant le torse | Limite de balancement et demi-espace extérieur dans `SpringChains` |
| Teintures du bas invisibles, gants laissant voir les mains | Échelle de teinture des jambes, `Garment.Hides` |
| Elwen s'éloignait d'un joueur venu lui parler | `GuardianRoutine.CompanyDistance` |
| Dialogue masquant Elwen, notifications sur les onglets, Lumelin trop lumineux | Cadrage de dialogue, notifications abaissées, lueur réduite |
| Glissement des pieds en marche et accroupi (vitesse de lecture plafonnée) | Vitesses recalées sur les foulées mesurées, plafond retiré |

## 5. Changements d'architecture

Voir [ARCHITECTURE.md](ARCHITECTURE.md). Principaux ajouts : scène `Title` avant la vallée ; `GameContext`
(profil, apparence, état de partie, réglages, commandes) partagé par les deux scènes ; pile de contextes
`ModeStack` dans `GameFlow` ; sauvegarde versionnée avec copie de secours (`SaveVault`) ; brouillon d'apparence
avec annuler/rétablir (`AppearanceEditor`) ; personnage modulaire `CharacterView` + `CharacterBody` ;
`EquipmentState` ; `DoorState`, `GuardianRoutine`, `LumelinBrain`, `DialogueRunner`, `QuestLog` dans le domaine,
sans UnityEngine.

## 6. Matrice de personnalisation et 7. options

| Catégorie | Options | Contrôle |
|---|---|---|
| Morphologie | 2 carrures (large, fine) | cartes |
| Taille | 0,95 à 1,05, pas 0,01 | curseur |
| Corpulence | 0 à 1, pas 0,05 | curseur |
| Teint | 14 | nuancier |
| Marques | 5 (aucune, taches de rousseur, cicatrice, étoile…) | cartes |
| Forme du visage | 6 | cartes |
| Sourcils | 3 | cartes |
| Barbe | 2 (aucune, courte) | cartes |
| Coiffure | 9 dont « sans cheveux » | cartes |
| Couleur des cheveux | 12 | nuancier |
| Iris | 10 | nuancier |
| Haut, bas, bottes | 2 coupes chacun + teintures (11 couleurs et l'originale ; 8 cuirs pour les bottes) | cartes, nuancier |
| Écharpe | voyageur, Brumeval (récompense), aucune + teinture | cartes, nuancier |
| Gants, coiffe, sac | aucun ou 1 | cartes |
| Préréglages | 5 dont le départ officiel | une seule étape d'annulation |

Outils : aléatoire (catégories verrouillables), annuler/rétablir, réinitialiser une catégorie ou tout, aperçu tournant,
zoom, cadrages visage/buste/en pied/dos, marche et course sur place, lumière neutre ou extérieure.
Non disponibles et non affichés : maquillage, tatouages libres, capes, armures (aucun asset sous licence adapté).

## 8. Déplacements

| Allure | Vitesse | Lecture de l'animation |
|---|---|---|
| Marche lente | 1,3 m/s | ×1,13 |
| Marche | 2,0 m/s | ×1,73 |
| Course | 4,5 m/s | ×0,77 |
| Sprint | 6,5 m/s | ×0,94 |
| Accroupi | 1,4 m/s | ×1,70 |

Les vitesses suggérées par le cahier (marche 2,2, course 4,2, accroupi 1,6) ont été abandonnées : avec les
foulées mesurées par `StrideProbe`, elles faisaient glisser les pieds. Mesure automatique (`PostureTests.PlantedFeetDoNotSlide`,
sol plat) : pied posé à 0,22 m/s en marche, 0,41 m/s en course, 0,33 m/s accroupi, soit moins de 30 % de la vitesse du corps.
Accroupissement maintenu ou à bascule, plafond bas détecté, capsule réduite sans bouger les pieds, caméra abaissée,
sprint impossible accroupi, saut avec tampon et temps de grâce.

## 9. Animations

Arbre de mélange unique (immobile, marche lente, marche, course, sprint) et arbre accroupi, sur les bibliothèques
d'animation Quaternius (CC0). IK des pieds pondérée par le contact réel (`BodyPlacement`), bassin abaissé sur les
pentes (`PostureTests.FeetRestOnASlopeWithoutFloatingOrSinking`), regard vers la caméra du miroir, inclinaison
du buste à l'accélération et en virage, chaînes de ressorts pour l'écharpe et la sacoche.
Pas de rotation sur place animée : aucune animation sous licence ne l'offre.

## 10. Réglages

Neuf sections, 37 réglages : langue, aides, suivi de quête, confirmation de sortie ; sprint, accroupi, marche par
défaut ; sensibilité et inversion souris, distance, champ de vision, lissage et recentrage caméra ; sensibilité,
zone morte, vibration manette ; qualité, ombres, végétation, textures, anticrénelage, occlusion ambiante, échelle de
rendu ; résolution, plein écran, synchronisation verticale, limite d'images ; cinq volumes ; échelle d'interface,
taille du texte, mouvements réduits. Aperçu immédiat, confirmation avant d'abandonner des changements, retour aux
valeurs par défaut par section. Réaffectation de toutes les commandes clavier et manette, avec détection et échange
des conflits ; Échap, Start et la navigation des menus ne sont pas réaffectables.
Non exposés car sans effet dans ce jeu : tremblement d'écran, flou de mouvement.

## 11. Interactions

Récolte (inchangée), porte de l'atelier (ouverture, fermeture, verrou, rouvre si le joueur est dans le passage),
coffre (une seule fois), dialogue, miroir du personnage. Une seule cible à la fois, invite nommant la touche du
périphérique en cours.

## 12. PNJ et quête

Elwen, gardienne du pont, fait sa ronde, observe, salue et suspend sa routine pendant le dialogue, puis la reprend.
Quête « Les murmures de l'arche » : explorer l'arche, récolter un Éclat, revenir. Un éclat déjà possédé compte ;
un sac plein refuse la récompense sans prendre l'éclat ; récompense unique.

## 13. Créature originale

Le Lumelin, créature lumineuse modélisée pour le projet (`Tools/Blender/build_lumelin.py`) : erre dans sa clairière,
s'approche d'un joueur accroupi et calme, fuit la course et le sprint, ne quitte pas son territoire, destinations
toujours atteignables, transitions bornées.

## 14. Résultats des tests

| Suite | Résultat |
|---|---|
| Domaine (`dotnet test`) | PASS 117/117 |
| EditMode | PASS 127/127 |
| PlayMode | PASS 60/60, 6 outils de capture ignorés sauf appel explicite |
| Captures (`Tools/capture.sh`) | PASS 4/4 |
| Validateurs, build de développement et finale | PASS |
| Lancement de la build finale, journal sans erreur | PASS |

Détail : [TEST_REPORT.md](TEST_REPORT.md).

## 15. Contrôle visuel

`VisualQA/Phase02/` : 42 images couvrant les 24 scénarios (01 à 24c) et 5 films MP4 (allures, accroupi, pont,
porte, Lumelin). Elles ont été examinées, la plupart en planches de quatre ; les films l'ont été image par image
sur des extraits. Constats restants : caméra très proche du dos dans l'embrasure de la porte (collision voulue),
herbe haute masquant en partie le personnage accroupi.

## 16. Performances

[PERFORMANCE.md](PERFORMANCE.md). En qualité Haute, 1920×1080, toutes les vues et tous les scénarios restent sous le
budget de 16,67 ms en médiane et au 95ᵉ centile (au plus lourd : point de vue, 14,3 ms et 15,1 ms ; pont 7,5 ms),
mesure qui additionne processeur et GPU.
Phase 01 contre phase 02 sur les mêmes vues : de −14 % (forêt, herbe allégée après la mesure de la phase 01) à +2 %.
Des images isolées de 50 à 205 ms apparaissent encore dans certaines séries, cause non déterminée.
Aucun objet, matériau ni maillage accumulé dans les 11 scénarios. Mémoire : +70 à +130 Mo selon la qualité.

## 17. Fichiers modifiés

Domaine : `Domain/{Character,Creatures,Dialogue,Flow,Game,Persistence,Quests,World}` (nouveaux), `Interaction`,
`Inventory`, `Movement`. Exécution : `Runtime/{Session,Title,World}` (nouveaux), `Character`, `Camera`, `Audio`,
`Flow`, `Interaction`, `Presentation`, `Settings`, `Diagnostics/BenchmarkRun.cs`. Éditeur : 23 fichiers dont
`CharacterBuilder`, `CharacterContent`, `InhabitantsBuilder`, `TitleBuilder`, `HouseBuilder`, `StrideProbe`.
Contenu : scène `Scenes/Title`, `Content/Characters/{Player,Lumelin}`, 13 sons, 11 icônes, matériaux `PC_*`
et `MI_Lumelin*`, `Character.shader`, `Hud.uss/uxml`, `Title.uxml`. Outils : `Tools/Blender/build_{characters,lumelin,icons}.py`,
`Tools/capture.sh`, `Tools/results.sh`. Tests : 8 nouvelles classes EditMode, 7 nouveaux fichiers PlayMode (3 de tests, 4 d'outillage et de captures).
Liste exacte : `git show --stat` sur les commits de la phase.

## 18. Limites

- Aucune session de jeu manuelle par une personne ; manette et clavier AZERTY physiques non essayés ; sons non écoutés.
- Pas de rotation sur place animée ; demi-tour par la marche.
- Pas de maquillage, tatouages libres, capes ni armures.
- Un seul bâtiment accessible (l'atelier) ; les autres maisons restent pleines.
- Ni Elwen ni le Lumelin n'utilisent de navmesh : `GroundWalker` sonde le sol et les obstacles devant eux ; cela suffit dans leurs zones dégagées, pas pour un trajet complexe.
- Les compteurs de draw calls du banc de mesure valent parfois 0 (échantillonnage du profileur) ; les temps ne sont pas concernés.
- Images isolées de 50 à 205 ms dans certaines séries de mesure, déjà présentes en phase 01, cause non déterminée.
- Build Windows impossible ici.

## 19. Lancer le jeu

1. Ouvrir `Builds/macOS/Aetherforge.app` (recréé par *Aetherforge > Build > macOS Release* ou
   `Tools/unity.sh method Aetherforge.EditorTools.BuildPipelineMenu.Release`).
2. *Nouvelle partie* : créer le personnage, saisir un nom, *Commencer l'aventure*.
3. Dans Unity : ouvrir `Assets/Aetherforge/Scenes/Title/Title.unity` et appuyer sur Play.
   Ouvrir directement Brumeval joue sans profil et n'écrit aucune sauvegarde.

La sauvegarde est dans `~/Library/Application Support/Shavod Studio/Aetherforge/Saves`.

## 20. Priorités pour la phase 03

1. Une session manuelle de dix minutes avec manette et clavier AZERTY réels, et une écoute des sons.
2. Statistiques et raretés des objets sur `EquipmentState`, qui sait déjà échanger atomiquement.
3. Profiler les pics intermittents ; niveaux de détail des arbres et maisons fusionnées : en qualité Haute, le point de vue reste proche du budget.
4. Animation de rotation sur place et transitions de démarrage et d'arrêt.
5. D'autres intérieurs à partir de `HouseBuilder.Accessible`.
