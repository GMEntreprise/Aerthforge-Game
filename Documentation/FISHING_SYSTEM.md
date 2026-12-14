# Pêche (Phase 02.6)

- **Canne** : sur un râtelier près du pont du Jabbok ; prise une fois (fait sauvegardé), objet `tool.fishing_rod`. Sans canne, le poste affiche « Il faut une canne à pêche ».
- **Postes** : trois, trouvés en sondant la vraie berge (sol sec et plat, eau assez profonde à 3,2 m) : Remous du pont (eau calme), Rapides du Jabbok (courant), Sources de Vie (source).
- **Déroulé** (E) : lancer → attendre (2–7 s) → le bouchon plonge, son → ferrer dans 1,2 s → maintenir E pour remonter en surveillant la tension → prise. Échap range la canne à tout moment.
- **Règles** (`FishingSession`, domaine, testé) : tension qui monte en moulinant et redescend au repos ; au moins 1,5 s de moulinage continu après le ferrage avant la casse ; prise ajoutée au sac **une seule fois** ; sac plein → le poisson reste au bout de la ligne jusqu'à ce qu'il y ait de la place (jamais perdu en silence par un nouveau lancer).
- **Mode assisté** (accessibilité) : la touche attend le joueur, la ligne ne casse jamais.
- **Jauge** : couleur **et** mots (faible / bonne / trop forte !), progression de la prise.

| Poisson | Rareté | Eau | Heures | Force |
|---|---|---|---|---|
| Gardon | commun | calme, courant | toutes | 0,30 |
| Perche | commun | courant | toutes | 0,45 |
| Carpe | peu commun | calme | toutes | 0,70 |
| Truite | peu commun | courant | toutes | 0,60 |
| Brochet | rare | calme | 17 h–22 h | 0,85 |
| Truite dorée | rare | source | 5 h–10 h | 0,65 |
| Poisson d'argent | très rare | source | 21 h–4 h | 0,50 |

Tirage pondéré 60/28/10/2. Sons : lancer, touche, moulinet, prise (synthétisés, `Tools/Blender/build_village_audio.py`). Visuel : canne procédurale tenue à deux mains par IK, ligne, bouchon, rides à la touche.
