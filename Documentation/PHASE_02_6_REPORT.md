# Rapport — Phase 02.6 « Monde immersif »

14 décembre 2026 · branche `phase-02` · rien de commité pour cette phase (en attente de votre accord).

## Résultat par critère

| # | Critère | Statut | Preuve |
|---|---|---|---|
| 1 | Direction artistique « fantasy médiévale prophétique », sans copie d'IP | PASS | ART_DIRECTION.md, captures 02–07b |
| 2 | Lumière dynamique (aube, jour, couchant, nuit, lanternes) | PASS | `WorldAtmosphere`, captures 02–06 |
| 3 | Horloge du monde sauvegardée | PASS | WORLD_CLOCK.md, `WorldTests`, migration 2→3 |
| 4 | Météo (clair, nuageux, brume, pluie fine) avec transitions | PASS | `WeatherState` testé, captures 07/07b |
| 5 | Registre des lieux et noms bibliques (Béthel affiché, ids inchangés) | PASS | WORLD_NAMING.md |
| 6 | HUD réorganisé (4 zones) | PASS | HUD_SYSTEM.md, captures 16–19, 28 |
| 7 | Minicarte circulaire (joueur, nord, objectif, repère, lieux, habitants) | PASS | `TheMapOpensSetsAWaypointAndTheMinimapShowsIt` |
| 8 | Carte complète (M), repère, filtres, légende | PASS | capture 18 |
| 9 | Découverte de lieux une seule fois, bannière | PASS | `EnteringTheVillageDiscoversItOnceAndNamesIt`, capture 16 |
| 10 | Tutoriels progressifs avec vraies touches, désactivables, rejouables | PASS | `ATutorialEndsOnlyWhenItsActionIsDone` |
| 11 | Journal : suivre un objectif | PASS | `TheJournalNamesTheTrackedObjectiveThatTheMapShows`, capture 26 |
| 12 | Dialogue en 3 niveaux, caméra rendue | PASS | DIALOGUE_SYSTEM.md, capture 24 |
| 13 | Pêche complète, 7 poissons, canne, postes, jauge, prise unique | PASS | FISHING_SYSTEM.md, `FishingTests`, captures 33–37 |
| 14 | Habitants : comportement de nuit | PASS | `AtNightResidentsGoHomeUnseenAndTheWatchmanStaysOut` |
| 15 | Localisation FR/EN/ES de tout le contenu nouveau | PASS | `ContentIsValid`, `TheStatusFollowsTheChosenLanguage` |
| 16 | Commandes : nouvelles actions sans conflit, réaffectables | PASS | INPUT_SYSTEM.md, `UnityControlsTests` |
| 17 | Manette physique | NOT RUN | pas de manette branchée ; liaisons testées par simulation |
| 18 | Accessibilité (sous-titres et fond, HUD minimal, pêche assistée, info jamais par la seule couleur) | PASS | ACCESSIBILITY.md |
| 19 | Audio : sons de pêche, pluie | PASS | `build_village_audio.py` |
| 20 | Audio : ambiance distincte jour/nuit | NOT RUN | non fait dans cette phase |
| 21 | Voix des habitants | BLOCKED | aucune voix sous licence compatible (les voix système macOS sont non commerciales) |
| 22 | Préréglages de qualité | PASS | inchangés, mesurés (PERFORMANCE.md) |
| 23 | Performance : pas d'image > 50 ms | PASS | 28 scénarios, 0 image > 50 ms |
| 24 | Sauvegarde v3 et migrations | PASS | tests domaine |
| 25 | Tests automatisés verts | PASS | 181 + 191 + 86 |
| 26 | 40 scénarios de QA visuelle | FAIL | 20 captures 2.6 réalisées (`VisualQA/Phase026`), pas 40 |
| 27 | Onglet « Carte » dans le livre (menus unifiés) | NOT RUN | la carte est un écran à part (M), pas un onglet |
| 28 | Build Windows | BLOCKED | pas de machine Windows |
| 29 | Documentation demandée | PASS | 18 documents (liste ci-dessous) |

## Limites connues

- Un habitant rentré pour la nuit ne réapparaît pas tant que le joueur fixe l'endroit où il est.
- Un sous-titre déjà affiché garde sa langue jusqu'à sa fin (3,6 s).
- Deux images à 45/36 ms en arrivant au ruisseau (benchmark), non profilées.
- L'horloge continue pendant la carte, le livre et les dialogues (seuls la pause et les réglages l'arrêtent).

## Documents

PHASE_02_6_AUDIT, ART_DIRECTION (section 2.6), RENDERING_QUALITY, WORLD_CLOCK, WORLD_NAMING, MAP_SYSTEM, HUD_SYSTEM, INPUT_SYSTEM, TUTORIAL_SYSTEM, DIALOGUE_SYSTEM, FISHING_SYSTEM, NPC_BEHAVIOR (section 2.6), LOCALIZATION_COVERAGE (section 2.6), ACCESSIBILITY, ASSET_REGISTER (section 2.6), PERFORMANCE (section 2.6), TEST_REPORT (section 2.6), ce rapport.
