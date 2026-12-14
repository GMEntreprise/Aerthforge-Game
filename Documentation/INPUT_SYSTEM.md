# Commandes (Phase 02.6)

| Action | Clavier / souris | Manette |
|---|---|---|
| Interagir / lancer / ferrer / moulinet (maintenir) | E | A / Croix |
| Action secondaire (frapper, déplacer une chaise) | F | RB |
| Tourner l'objet porté | R | RT |
| Saluer | G | LT |
| Carte | M | Select / View |
| Journal / inventaire / pause | J / I / Échap | (déjà en phase 02) |
| Annuler l'activité (se lever, ranger la canne, reposer) | Échap | Start (même action que la pause) |

- Aucun conflit (test `UnityControlsTests`). Toutes les actions sont réaffectables sauf caméra, zoom et pause (fixes depuis la phase 02) ; le HUD et les tutoriels affichent toujours la touche réelle du périphérique actif.
- Échap pendant une activité l'annule **sans** ouvrir le menu pause (test pêche, assise, portage).
- Manette : liaisons présentes et testées par simulation ; **aucun essai sur manette physique** (NOT RUN).
