# Système d'interaction

Un seul moteur : `PlayerInteractor`, étendu depuis la phase 01. Aucun objet n'écoute le clavier lui-même.

## Cible et offre

- Recherche bornée sans allocation (`OverlapSphereNonAlloc`, 24 colliders, 6 m), ligne de vue, portée.
- Score = proximité + alignement (moyenne de la caméra et de l'orientation du corps) + bonus de la cible courante,
  pour éviter les sauts entre objets voisins (`TargetScoring`, testé).
- L'**offre** (`InteractionOffer`) décrit les seules actions possibles maintenant : principale (E), secondaire (F),
  tourner (R), annuler (Échap). Le HUD affiche une ligne par action ; une action refusée (« Place occupée »,
  « Passage bloqué », « Pas de place ici »…) s'affiche sans touche.
- Interfaces : `IInteractable` (inchangée), `ISecondaryInteractable`, `IRefusable`.

## Cycle de vie

Disponible → sélectionné → réservé → approche (alignement, 2,2 s au plus) → action → fin ou annulation.
Toute fin rend les commandes : désactivation de la cible, panneau ouvert, perte de la scène, Échap. Les effets
irréversibles (récolte, quête) ne dépendent jamais d'un évènement d'animation.

| Cible | Principale | Secondaire | Remarques |
|---|---|---|---|
| Place (banc, chaise, tabouret, margelle) | S'asseoir | Déplacer (chaise libre) | réservée par identifiant ; approche sur le sol réel ; la capsule reste dans l'allée |
| Objet portable (jarre, chope, livre, seau, caisse, cageot, pot) | Ramasser | — | un seul porteur (`WorldObjects`) |
| En portant | Poser | Tourner (R), Remettre en place (Échap) | refus : pente, eau, seuil, mur, encombrement |
| Table | (poser dessus en portant) | — | `PlacementSurface`, emprise testée |
| Point d'eau (ruisseau, fontaine) | Boire | — | à genoux ou penché ; ondulation et son |
| Porte | Ouvrir / Fermer | Frapper | l'habitant chez lui répond et ouvre |
| Habitant | Parler | — | réponse courte en sous-titre, sourire |
| Miroir de l'atelier | Modifier mon apparence | — | ouvre le créateur existant |
| Saluer (G) | — | — | geste ; l'habitant le plus proche répond |

## État et sauvegarde

- `GameState.Places` (`Reservations`) : une place par acteur, un acteur par place ; non sauvegardé.
- `GameState.Objects` (`WorldObjects`) : position confirmée, support, porteur. Seules les positions confirmées sont
  sauvegardées ; un objet tenu au moment de la sauvegarde est rechargé à sa dernière place. Les positions lues avant
  que la scène ne déclare ses objets sont appliquées à leur enregistrement. Sauvegarde v2 ; migration v1 → v2 testée.
- Identifiants stables construits depuis la position d'origine (`object.chair.m9p2_5p2`, `seat.bench.m4p6_2p8.left`…).

## Commandes ajoutées

F action secondaire · R tourner · G saluer (manette : RB, RT, LT), réaffectables et sans conflit avec l'existant.
