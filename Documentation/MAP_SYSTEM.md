# Carte et minicarte (Phase 02.6)

- **Image** : `MapBaker` cuit la vallée vue du ciel (−95…+95 m, 2048 px) à chaque reconstruction de scène.
- **Projection** : `MapProjection` (domaine, testé) : monde ↔ carte, et position relative tournée et bornée pour la minicarte (les repères hors cercle restent épinglés au bord).
- **Minicarte** (bas gauche, 200 px, rayon 42 m) : joueur, nord, objectif suivi, repère, lieux découverts, habitants proches. Rotation avec la caméra (réglage « Minicarte tournante », activé par défaut). Repères en pool (aucune allocation par image).
- **Carte complète** (M / bouton Select) : panoramique, zoom, clic = poser un repère, « Centrer sur moi », « Retirer le repère », filtres Lieux / Habitants / Pêche, légende. Les commandes de déplacement sont coupées (le monde continue de vivre) ; le joueur ne bouge jamais (test `TheMapOpensSetsAWaypointAndTheMinimapShowsIt`).
- **Découverte** : entrer dans le rayon d'un lieu le découvre une fois (sauvegardé) ; une bannière « Lieu découvert · Béthel » s'affiche ; revenir n'annonce rien (test `EnteringTheVillageDiscoversItOnceAndNamesIt`). Les postes de pêche sont cachés sur la carte jusqu'à leur découverte.
- **Repère** : persistant (sauvegarde v3), distance affichée dans le statut.
