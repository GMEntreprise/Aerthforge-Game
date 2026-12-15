# AETHERFORGE — phase 2.8, premier lot : graphismes réalistes

Base : commit `c0500c9` (phase 2.7). Machine : Apple M5, 16 Go, Unity 6000.7.0f1, URP 17.7. Audit : `PHASE_2_8_GRAPHICS_AUDIT.md`. Décision de pipeline : `ADR_RENDER_PIPELINE.md`. Sources gratuites : `OPEN_SOURCE_ASSET_AUDIT.md`.

## Comparaison avant/après

Mêmes positions, mêmes angles et mêmes heures, sans interface : `VisualQA/Phase028/Avant` (état 2.7) et `VisualQA/Phase028/Apres`.

| Vue | Fichier |
|---|---|
| Porte sud | `01_entree_sud.png` |
| Place de Béthel | `02_place_bethel.png` |
| Village à 7 h, midi, 19 h, 23 h | `03_village_matin.png` à `06_village_nuit.png` |
| Pont et rivière | `07_pont_riviere.png` |
| Forêt | `08_foret.png` |
| Vallée | `09_vallee.png` |
| Ciel d'une journée | `Apres/Ciel/ciel_055.png` à `ciel_230.png` |

## Statut

| Critère | Statut | Preuve |
|---|---|---|
| Audit codebase, matériel, moteur | PASS | `PHASE_2_8_GRAPHICS_AUDIT.md` |
| Audit Unity / HDRP / Unreal | PASS | ADR. Option A retenue et mesurée. |
| Audit des sources gratuites (sites et GitHub) | PASS | `OPEN_SOURCE_ASSET_AUDIT.md` (ADOPT / ADAPT / REFERENCE / REJECT) |
| Horloge à l'heure réelle du Mac | PASS | 3 tests domaine et 1 test PlayMode |
| Matériaux PBR scannés : pierre, plâtre, tuiles, bois, pavés, sols, écorce | PASS | Captures, `ScannedSurfacesCarryAllThreeMaps` |
| Terrain sur scans (prairie, chemins, forêt, roche, pavés) | PASS | `TheValleyGrowsOnlyScannedTreesAndShrubs` |
| Ciel physique, crépuscule, nuit étoilée | PASS | `Ciel/`, de 5 h 30 à 23 h |
| Montagnes : relief en crêtes, roche triplanaire, neige, brume de l'heure | PASS | `09_vallee.png`, `06_village_nuit.png` |
| Végétation réaliste : sapins, feuillus, arbustes, herbe, fougères | PASS | `08_foret.png`, test de scène |
| Eau : réfraction, absorption, reflets du ciel, écume aux berges | PASS | `07_pont_riviere.png` |
| Provenance et licence de chaque fichier tiers | PASS | 2 tests de manifestes, `ASSET_REGISTER.md` |
| Non-régression | PASS | Domaine 184/184, EditMode 212/212, PlayMode 90/90 (18 captures explicites non lancées) |
| 60 FPS en Élevée sur le Mac de référence | PASS sur le P95, FAIL sur les pics | Pire P95 14,76 ms (17,14 en 2.7). 4 images d’environ 500 ms dont le travail CPU et GPU reste sous 15 ms : arrêt hors du jeu, cause non identifiée, déjà présent en 2.7. |
| Build macOS | PASS | Release `Builds/macOS/Aetherforge.app` (459 Mo), lancée. Build de développement mesurée par le benchmark. |
| Personnage, PNJ, gardes réalistes | **NOT RUN** | Décision du 15/12 : décor d'abord, puis pack de personnages payant à valider. Aucun personnage réaliste CC0 de qualité n'existe. |
| Vitres : verre ancien sombre, reflet du ciel, pièces éclairées la nuit | PASS | `Shaders/Window.shader`, `06_village_nuit.png` |
| Fleurs sauvages photographiées (prairie et jardinières), bannières en lin teint, bois du mobilier photographié | PASS | `02_place_bethel.png`, `04_village_midi.png`, test de correspondance des plantes |
| Architecture : géométrie des maisons et remparts | **PARTIEL** | Les maisons gardent la géométrie modulaire Quaternius, désormais habillée de scans. Volumes, toitures irrégulières et remparts restent à modeler. |
| Poteries, caisses, tonneaux, étals en tissu | **NOT RUN** | Toujours stylisés (atlas Quaternius mélangeant bois, métal et céramique) |
| Laboratoire HDRP isolé | **NOT RUN** | Pas nécessaire au vu des mesures URP |
| Profils Performance / Balanced / High / Cinematic | **NOT RUN** | Les trois profils existants (Basse, Moyenne, Élevée) sont conservés et mesurés |
| Pêche (animations dédiées), nage, escalade | **NOT RUN** | Hors de ce lot graphique |
| Session de 30 minutes, profileur GPU, Windows | **NOT RUN** | Windows indisponible sur cette machine |

## Ce qui reste visiblement stylisé

Par ordre d'impact à l'écran :

1. Le personnage et les habitants.
2. Les volumes des maisons : fenêtres bleues, menuiseries épaisses.
3. Les fleurs jaunes et roses.
4. Le mobilier et les bannières.

Les prochains lots suivent cet ordre. Le personnage dépend du choix d'un pack payant, qui demande l'accord de l'utilisateur.

## Rejouer

Lancer `Builds/macOS/Aetherforge.app`. L'heure du jeu est celle du Mac : le soir, Béthel est de nuit.
