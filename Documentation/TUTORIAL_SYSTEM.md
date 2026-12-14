# Tutoriels progressifs (Phase 02.6)

- Domaine : `TutorialTracker` (testé), 10 étapes : se déplacer → caméra → zoom → interagir → carte → saluer → s'asseoir → porter → journal → pêcher.
- Une étape ne se termine **que par l'action qu'elle enseigne** (mesurée : 1 s de déplacement, 0,6 s de caméra, molette, interaction, ouverture de la carte…), jamais par simple affichage (test `ATutorialEndsOnlyWhenItsActionIsDone`).
- Affichage en haut à gauche, avec les touches réelles (`{Interact}` → `[E]` ou `[A]`).
- Réglages : « Tutoriels » (désactiver), « Revoir les tutoriels » ; progression sauvegardée (v3).
