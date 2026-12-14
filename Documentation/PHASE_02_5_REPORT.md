# Phase 02.5 — Rapport : personnage, interactions physiques et village vivant

14 décembre 2026 · Unity 6000.7.0f1, URP 17.7 · Mac Apple M5, 16 Go · branche `phase-02`.

Statuts : **PASS** vérifié (test automatisé, mesure ou image examinée) · **FAIL** vérifié non conforme ·
**BLOCKED** impossible ici · **NOT RUN** non vérifié.

La « game-development skill » et ses fichiers `references/*.md` cités par le cahier n'existent pas sur cette machine
(recherche dans `~/.claude`, `~/Developer` et le dossier personnel) : le travail s'appuie sur le code, les mesures et
les tests. Un autre agent avait commencé la phase (maisons ouvertes, assise, miroir, espagnol, ébauche d'habitants) ;
ce travail a été repris, testé et corrigé, pas remplacé.

## Parcours de la section 33

| Étape | Statut | Preuve |
|---|---|---|
| Charger un personnage existant | PASS | `CreatorTests.TheConfirmedCharacterEntersTheValleyAndComesBackAfterAReload` |
| Posture de repos naturelle, respiration | PASS (image) | calque additif de respiration ; `VisualQA/Phase025/03_mains_detendues.png` |
| Mains détendues | PASS (image) | calques de doigts humanoïdes ; même image |
| Un habitant salue en français | PASS | `VillageTests.ResidentsGreetInTheChosenLanguageWithoutStoppingThePlayer`, image 24 |
| Passage en anglais, salut en anglais (et espagnol) | PASS | même test, images 25 et 26 |
| S'asseoir à côté d'un habitant, se relever | PASS | `ThePlayerSitsBesideAResidentAndStandsUpWithEscape`, images 11 et 12 |
| Déplacer, tourner, poser une chaise, s'y asseoir | PASS | `AChairIsMovedTurnedSatOnAndRemembered`, images 13 et 14 |
| Ramasser, porter, poser une jarre sur la table | PASS | `AJarIsCarriedToATableAndExistsOnceAfterReloading`, images 15 à 17 |
| Boire à la fontaine, s'asseoir sur la margelle | PASS | `ThePlayerDrinksAtTheStreamAndAtTheFountain`, `ThePlayerSitsOnTheFountainRim`, images 19 et 20 |
| Boire au ruisseau | PASS | même test, image 18 |
| Ouvrir l'entrée de chaque maison, entrer et sortir | PASS | `AdventureTests.EveryHouseCanBeEnteredAndLeftThroughItsOwnDoor` (5 maisons) |
| Explorer un intérieur meublé | PASS (atelier, image) · NOT RUN (images des 4 autres) | Phase02 18a–18c |
| Utiliser le miroir | PASS | `AdventureTests.WorkshopMirrorEditsTheCurrentCharacterAndReturnsToTheSamePlace` |
| Modifier visage, cheveux, gants | PASS | `CreatorTests.EveryOptionChangesWhatIsShown`, images 02, 21, 04 |
| Modifier les bottes | PASS (2 coupes, 8 cuirs existants) · FAIL (aucune nouvelle coupe de bottes) | |
| Sauvegarder, recharger : apparence, chaise déplacée, jarre unique | PASS | tests de chaise et de jarre (rechargement réel depuis le disque) |
| Progression de quête intacte, pas d'objet dupliqué | PASS | `AdventureTests`, `QuestTests`, `VillageLifeTests` |
| Aucune régression critique | PASS | 145 / 155 / 76 tests, voir plus bas |
| Performance documentée | PASS | `PERFORMANCE.md` : hausse mesurée, non masquée |
| Voix des habitants | BLOCKED | aucune voix enregistrée ni sous licence commerciale ; les voix système de macOS sont limitées à un usage personnel non commercial |

## Ce qui a été fait

**Interactions** (`INTERACTION_SYSTEM.md`) : un seul moteur, `PlayerInteractor`, étendu plutôt que doublé. Offre
contextuelle (E, F, R, Échap) affichée ligne par ligne, refus expliqués sans touche ; places réservées par
identifiant stable (`GameState.Places`) ; objets portables et meubles déplaçables dont l'emplacement appartient au
domaine (`GameState.Objects`) et est sauvegardé (sauvegarde v2, migration v1 → v2 testée) ; boire à genoux ou penché ;
frapper aux portes ; saluer (G).

**Personnage** (`CHARACTER_CUSTOMIZATION.md`) : mains détendues et prises par calques humanoïdes, respiration,
clignement et expressions sculptés comme formes Blender (sourire, surprise, curiosité), six réglages de visage,
deux nouveaux sourcils, trois nouvelles barbes, deux nouveaux gants, regard vers ce qui intéresse le personnage.

**Habitants** (`NPC_BEHAVIOR.md`) : huit habitants aux journées propres (`ResidentRoutine`, testée), trajets
vérifiés par le validateur de scène, évitement local, simulation allégée au loin, salutations décidées par
`GreetingDirector` (délais personnel et commun, reconnaissance, heure du jour), sous-titres en trois langues.

**Monde** : 14 places assises, 16 objets déplaçables, 3 surfaces de pose, 5 points d'eau trouvés par sondage du terrain,
fontaine animée (gerbes, son spatial), 5 portes qui s'arrêtent aussi devant les habitants.

## Défauts trouvés et corrigés pendant la phase

| Défaut | Correction |
|---|---|
| Un habitant devant une porte la rendait inaccessible | Lieux de routine écartés des seuils, calculés depuis la porte |
| Habitants lointains tournant sans fin autour de leur but | Le marcheur s'arrête sur le but quand le pas dépasse la distance |
| Habitants bloqués par un autre habitant | Évitement local ; renoncement seulement après 1,5 s |
| Trajet impossible sans signal « bloqué » | Signal explicite ; renoncement borné par la routine |
| Jardinières des façades transformées en cageots portables | Objets portables limités aux groupes de mobilier |
| Objets posés couchés (rotation de base des modèles perdue) | Rotation « debout » conservée, seul le cap est sauvegardé |
| Personnage voûté une fois assis | Le regard fixé sur le siège est effacé après l'assise |
| Chaise portée bras tendus, mains dans le vide | Portée contre le ventre, mains sur ses montants, centre réel |
| Margelle de la fontaine jamais ciblée | Point visé au-dessus de la surface d'assise |
| Pose refusée sur la table (axes du modèle) | Contrôle « tient sur le plateau » indépendant des axes |
| Approche d'une chaise bloquée par la chaise elle-même | Approche mesurée sur le sol réel, meuble ignoré, profondeur réelle |
| Échap ouvrait la pause en portant un objet | Échap repose l'objet, relève ou arrête l'action d'abord |
| Réaffectation sur G en conflit avec Saluer | Test déplacé sur H ; le conflit lui-même est bien détecté |

## Résultats des tests

| Suite | Résultat |
|---|---|
| Domaine (`dotnet test`) | PASS 145/145 (+28 depuis la phase 02) |
| EditMode | PASS 155/155 |
| PlayMode | PASS 76/76, 10 outils de capture explicites ignorés |
| Validateurs (dont routines des habitants et couverture des trois langues) | PASS |

## Performance

Détails dans `PERFORMANCE.md`. En qualité Haute, la vue la plus lourde passe de 14,3 ms à 14,8–16,6 ms en médiane selon
la série ; le 95ᵉ centile dépasse le budget de 16,67 ms sur la place et le parcours du village (jusqu'à 22 ms dans une
série). Les nouveaux scénarios (assise, port, boire, habitants, parcours) restent entre 7,7 et 14,2 ms en médiane.
Une seule image au-delà de 33 ms sur toutes les mesures stables (39 ms, habitants sur la place). Cause principale
probable : huit personnages modulaires de plus. Première optimisation faite : animation des habitants coupée hors écran.

## Limites et travail non fait

- Voix des habitants : BLOCKED (sous-titres et gestes fonctionnent ; le catalogue de voix est prêt et vide).
- Nouvelles coupes de bottes, capes, colliers, boucles d'oreille : non faits (aucun asset adapté, pas de modélisation).
- Petites tables déplaçables : aucun modèle disponible dans les packs.
- Yeux : pas d'os oculaires dans le squelette ; le regard passe par la tête et le cou.
- Habitants qui entrent chez eux : Mira disparaît à son seuil seulement hors du champ de la caméra, porte fermée.
- Conversations entre habitants, oiseaux, herbe qui réagit, lire, fenêtres, lit, cloche, pommes : non faits.
- Main sur la poignée de porte : non fait (le geste « Use » existant est joué).
- Huit images des intérieurs autres que l'atelier : non capturées.
