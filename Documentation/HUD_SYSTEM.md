# HUD (Phase 02.6)

| Zone | Contenu |
|---|---|
| Haut gauche | Tutoriel en cours (titre + touches réelles) |
| Haut centre | Bannière de découverte de lieu |
| Haut droite | Notifications (objets, quête, pêche) en file d'attente |
| Bas gauche | Lieu, jour/heure, météo, objectif + distance ; minicarte ronde |
| Bas centre | Invite d'action (principale, secondaire, rotation, annulation), sous-titres, jauge de pêche |
| Bas droite | Rappel des commandes (s'efface après 18 s) |

- Réglage **Interface en jeu** : Complète / Minimale (minicarte + actions) / Masquée (actions et sous-titres seulement).
- Les sous-titres de passants se taisent pendant un dialogue.
- L'ancien encadré de quête (haut droite) est remplacé par l'objectif du bloc de statut, qui suit la quête choisie dans le journal (« Suivre l'objectif »).
- Code : `GameHud` (composition), `WorldStatusView`, `MapScreen`, `TutorialView`, `FishingView`, styles `Content/UI/Hud.uss`.
