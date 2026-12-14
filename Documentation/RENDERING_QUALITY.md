# Qualité de rendu (Phase 02.6)

Trois préréglages (Bas, Moyen, Élevé) déjà présents depuis la phase 02, conservés. La phase 2.6 ajoute la lumière dynamique sans nouveau coût de préréglage :

- `WorldAtmosphere` pilote, depuis `WorldClock` et `WeatherState` : rotation et couleur du soleil, lune, couleurs du ciel par instance de matériau, ambiance, brouillard, intensité des lanternes et des intérieurs, pluie (particules).
- Les ombres restent celles du préréglage ; la nuit, le soleil passe sous l'horizon et la lune prend le relais (une seule lumière directionnelle principale active).
- La carte (`Content/UI/Map_Valley.png`, 2048²) est cuite au build par `MapBaker` : caméra orthographique zénithale, sans brouillard, soleil haut (ombres courtes), puis la lumière de la scène est restaurée.

Mesures : voir PERFORMANCE.md, section Phase 02.6.
