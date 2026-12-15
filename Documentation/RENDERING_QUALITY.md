# Qualité de rendu (Phase 02.6)

Trois préréglages (Bas, Moyen, Élevé) déjà présents depuis la phase 02, conservés. La phase 2.6 ajoute la lumière dynamique sans nouveau coût de préréglage :

- `WorldAtmosphere` pilote, depuis `WorldClock` et `WeatherState` : rotation et couleur du soleil, lune, couleurs du ciel par instance de matériau, ambiance, brouillard, intensité des lanternes et des intérieurs, pluie (particules).
- Les ombres restent celles du préréglage ; la nuit, le soleil passe sous l'horizon et la lune prend le relais (une seule lumière directionnelle principale active).
- La carte (`Content/UI/Map_Valley.png`, 2048²) est cuite au build par `MapBaker` : caméra orthographique zénithale, sans brouillard, soleil haut (ombres courtes), puis la lumière de la scène est restaurée.

Mesures : voir PERFORMANCE.md, section Phase 02.6.

## Phase 02.7 — premiers points de référence

| Vue | Référence | Travail réalisé |
|---|---|---|
| Route sud | `VisualQA/Phase027/Avant/entree_sud.png` | Voûte profonde et tours à degrés. Pierres chanfreinées, joints géométriques, calcaire PBR mat et variations entre blocs. |
| Place de Béthel | `VisualQA/Phase027/Avant/place_bethel.png` | Palette d’herbes et de feuillus plus tempérée. La composition de la place reste le point fixe. |
| Pont du Jabbok | `VisualQA/Phase026/35_ligne_lancee.png` | Recalage de la canne, ligne plus fine et interface de pêche dégagée. |

Le générateur `BethelGateBuilder` produit deux maillages statiques avec des joints et de vrais chanfreins. Les matériaux emploient l’albédo et la normale de la roche originale. Les textures et le pipeline URP de Béthel servent aussi à la nouvelle construction. Les images après modification sont dans `VisualQA/Phase027`.

Le relief de la vallée, les silhouettes de forêt et les matériaux des maisons restent au niveau de la phase 2.6. Une amélioration à l’échelle de la cité demande des ressources et un contrôle visuel par quartier.
