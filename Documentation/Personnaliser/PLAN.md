# Personnaliser Aubin : plan de travail

Sources : `~/Desktop/Personnaliser`, 63 GLB Tripo. Le manifeste est dans `manifest_glb.json` et les planches de vignettes dans `planche_glb_1.png` et `planche_glb_2.png`. Tous les fichiers sont des maillages statiques, sans squelette, de 0,5 à 2 millions de triangles, mis à l'échelle d'un mètre par Tripo.

## État au 17/12

| Étape | État | Détail |
|---|---|---|
| 0. Inventaire | Fait | Manifeste : 23 coiffures, 9 personnages complets, 7 corps de base, et 22 pièces de tenue (sacs, chaussures, capuches, écharpes, pantalons, brassards, gants). Deux fichiers restent à identifier. |
| 1. Corps de base rigé | En cours | Premier essai avec `4a5d4175` (sous-vêtements gris, carrure large) passé par `build_aubin_tripo.py`. La texture est propre, mais l'ajustement du squelette étire les bras de 1,83 : ce corps est en pose en T, alors que la chaîne suppose une pose A. Il faut un ajustement qui gère les deux poses. |
| 2. Tête d'Aubin greffée | À faire | Découper la tête du modèle Aubin actuel au cou et la souder au corps de base. Le col et l'écharpe cachent la jonction. |
| 3. Mains articulées | À faire | La main Tripo est sculptée doigts presque droits et soudés (relevé de `HandRestProbe` : 0,3 / 0,6 / 0,8). Plier les doigts la froisse. Solution : greffer au poignet les mains de l'Aubin V2, qui viennent de MPFB et ont de vrais doigts articulés, teintées à la carnation du modèle Tripo. Les manchettes de cuir cachent la jonction. |
| 4. Vêtements | À faire | Pour chaque pièce : mise à l'échelle et ajustement sur le corps de base, poids transférés du corps et corrigés aux épaules, poignets, genoux et chevilles, masque des zones couvertes. Ordre prévu : bottes et chaussures, pantalons, hauts, écharpes, capuche, gants et brassards, sacs. |
| 5. Coiffures | À faire | Les coiffures sont des bustes (tête et cheveux fusionnés). Il faut isoler les cheveux de chaque modèle, puis les ajuster sur la tête d'Aubin. |
| 6. Écran Personnaliser | Partiel | L'écran montre déjà le vrai Aubin. Les catégories non disponibles affichent une note. Chacune sera réactivée quand ses pièces fonctionnent vraiment. |

## Règles

- Les sources du Bureau sont lues, jamais modifiées. Le jeu compilé ne dépend que de ce qui est importé dans `Assets/`.
- Deux fichiers au même nom sont deux entrées distinctes du manifeste.
- Chaque pièce validée a son test : os, bindposes, poids, zones couvertes, et aucun retour à l'ancien corps.
