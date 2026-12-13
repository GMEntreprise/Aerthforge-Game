# Rapport de phase 01 — 13 décembre 2026

| Demande | Statut |
|---|---|
| Vallée et village : place, fontaine, atelier, marché, 5 maisons, pont, ruisseau, forêt, arche, point de vue, repère lointain | PASS |
| Déplacement, saut, marches, pentes, collisions, limites | PASS |
| Caméra orbitale avec collisions et zoom | PASS |
| Animations, geste de récolte compris | PASS |
| Récolte unique, inventaire 12 cases, message d'inventaire plein | PASS |
| Interface française, invites selon le périphérique | PASS |
| Pause et réglages conservés (volume, musique, sensibilité) | PASS |
| Trois niveaux de qualité | PASS |
| Audio complet et mixer | Branché, NOT RUN à l'écoute |
| Menus de génération et de validation | PASS |
| Tests, captures, mesures | PASS, voir rapports |
| Build macOS | PASS |
| Build Windows | BLOCKED : module absent |

## Écarts et limites

- Niveaux de détail : les petits objets disparaissent au loin, mais les arbres n'ont pas de modèle simplifié.
- La langue se choisit dans l'inspecteur de `Game`, pas dans les réglages du jeu.
- L'inventaire dure le temps de la session ; aucune sauvegarde de partie dans cette phase.
- Pas de personnages non joueurs ; les maisons ne se visitent pas.
- Pics de temps d'image à étudier.
- La compétence « game-development » citée dans la demande n'existe pas sur cette machine.

## Suite proposée

Phase 02 : établi d'artisanat dans l'atelier (une recette utilisant l'Éclat d'Aether) et sauvegarde de la partie.
