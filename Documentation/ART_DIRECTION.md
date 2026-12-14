# Direction artistique

Fantasy chaleureuse et stylisée, fin d'après-midi, formes lisibles, matières peintes.

| Couleur | Usage |
|---|---|
| `#101C35` | Panneaux d'interface |
| `#284C87` | Tenue du héros, bannières |
| `#D9AD58` | Or : filets, emblème, éléments actifs |
| `#F6EBD4` | Texte |
| `#2D8067` | Sapins |
| `#7954C7` | Réservée à l'Aether ; non employée dans cette phase |
| `#E88943` | Écharpe, toits, lanternes |
| `#8A8C91` / `#825338` | Pierre / bois |
| `#89C9EA` | Ciel, cristal, runes |

- **Lumière** : soleil fixe chaud au sud-ouest, ombres froides, brouillard léger, occlusion ambiante, bloom discret.
- **Composition d'arrivée** : héros en bas au centre, chemin vers la fontaine, maisons de part et d'autre, arche dans l'axe, flèche lointaine au-dessus des montagnes.
- **Mouvement** : herbe, feuillages et bannières (shader), fumée, poussières, feuilles, eau, particules bleues près des ruines.
- **Lisibilité** : la végétation se dissout entre la caméra et le joueur.

## Phase 02.6 — « Fantasy médiévale prophétique »

Une vallée habitée, paisible, où le sacré affleure sans être montré : pierre usée, bois sombre, bannières bleues, lumière qui change avec les heures. Aucune référence visuelle d'un jeu existant n'a été copiée ; les noms bibliques sont des noms de lieux (voir WORLD_NAMING.md).

| Moment | Soleil | Ciel / ambiance | Lanternes |
|---|---|---|---|
| Aube (5 h–7 h) | rasant, orangé | rose pâle, brume possible | s'éteignent |
| Jour (7 h–18 h) | haut, blanc chaud | bleu, ombres franches | éteintes |
| Couchant (18 h–20 h) | rasant, cuivre | or puis violet | s'allument |
| Nuit (20 h–5 h) | lune froide | bleu nuit, étoiles | allumées, fenêtres éclairées |

- **Météo** : clair, nuageux, brume légère, pluie fine ; transitions de 25 s, jamais d'orage (la vallée reste paisible).
- **Interface** : parchemin pour la carte, bleu nuit et or pour le reste ; textes lisibles sur fond voilé.
- Captures de référence : `VisualQA/Phase026/02_village_aube.png` → `07b_brume.png`.
