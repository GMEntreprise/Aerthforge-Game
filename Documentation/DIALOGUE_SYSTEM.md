# Dialogues (Phase 02.6)

Trois niveaux :

1. **Salutation** (passant) : sous-titre « Nom  Bonjour ! », sans arrêter le joueur ; G pour saluer en retour. Règles dans `GreetingDirector` (distance, oubli, délais).
2. **Conversation d'habitant** (E sur un habitant) : panneau de dialogue avec nom et rôle, réplique propre à l'habitant, puis questions communes — Béthel, où pêcher, besoin d'aide, au revoir — et retour aux questions. Graphe `ResidentDialogue` (domaine, testé). L'habitant s'arrête et fait face pendant toute la conversation, puis reprend sa routine.
3. **Dialogue de quête** (Elwen) : graphe écrit, conditions et effets sur le journal (accepter, rendre).

`Conversation` gère n'importe quel `ISpeaker` : cadrage caméra au début, restitution à la fin quelle que soit la sortie (choix, Échap, changement de mode). Tests : `TalkingToAResidentAsksTheirQuestionsAndGivesTheCameraBack`, `TheDialogueHoldsThePlayerAndGivesElwenBackToHerRoutine`.
