# AETHERFORGE — phase 2.8.3, état au 15/12/2026

Commits : `c7e7fdc`, `1fe3baf` et `1e4388c`, sur la base `a0bcd67` (phase 2.8).

| Critère | Statut | Preuve |
|---|---|---|
| Salut : bras et poignet naturels | PASS | `GREETING_ANIMATION_FIX.md`. Cassure du poignet de 118° avant, 71° après, pour 65° dans le clip capturé. 3 tests. Captures de face, de profil et de dos. |
| Enceinte continue de Béthel, entrée par les portes seulement | PASS | `FORTRESS_DESIGN.md`, 5 tests EditMode et 3 tests PlayMode, captures de jour et de nuit |
| Touche de carte AZERTY (« [,] » au lieu de « M ») | PASS | Liaison par caractère, test dédié |
| Tutoriel de pêche affiché hors contexte | PASS | Tutoriels liés à un lieu, test domaine et test en jeu |
| Roue des gestes (11 gestes animés, clavier et manette) | PASS | `PLAYER_ACTIONS.md`, tests domaine et PlayMode, captures |
| Accueil à la première arrivée | PASS | `ONBOARDING.md`, test, capture |
| Mini-carte lisible (sans taches de végétation) | PASS | Capture `minicarte.png` |
| Bibliothèque Mixamo sélective, hors du projet, provenance tracée | PASS | `MIXAMO_LIBRARY.md`. 58 clips locaux, 14 dans le projet, statut REQUIRES_VERIFICATION. |
| Humain réaliste habillé (laboratoire) | PASS (labo) | `CHARACTER_ASSET_AUDIT.md`, captures `Phase0282` |
| Remplacement d'Aubin par l'humain réaliste dans le jeu | **NOT RUN** | Il faut porter la personnalisation, les deux morphologies et la compatibilité des sauvegardes vers ce corps |
| Six tenues distinctes | **NOT RUN** | Une seule tenue faite (l'apprenti) |
| Refonte complète du créateur de personnage | **NOT RUN** | — |
| Enchaînement au clic gauche, objets à pousser | **NOT RUN** | — |
| Gardes, chemin de ronde, portail animé, château | **NOT RUN** | — |
| Pêche avec les clips Mixamo | **NOT RUN** | Clips importés. La pose actuelle passe les tests de prise de canne et de poignet. |
| Profils graphiques à 4 niveaux | **NOT RUN** | — |
| Windows | BLOCKED | Pas de module Windows installé |

## Tests à la fin de ce lot

Domaine 189/189, EditMode 225/225, PlayMode : tous verts après corrections. Les captures explicites ne font pas partie des suites.

## Comment voir les nouveautés

Lancer `Builds/macOS/Aetherforge.app`.

- **G** salue ; maintenir **V** ouvre la roue des gestes.
- La forteresse se voit dès la route d'arrivée, et la porte nord est sur la route de l'Arche.
- L'accueil n'apparaît qu'une fois par machine. Pour le revoir, il faut effacer la préférence `onboarding.welcome`.
- L'humain réaliste se voit dans `Scenes/Lab/CharacterLab.unity`, dans l'éditeur.
