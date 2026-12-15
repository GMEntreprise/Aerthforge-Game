# Aubin V2 — personnage principal réaliste et modulaire (phase 2.8.3C)

## Résultat

Aubin V2 est un humanoïde Unity valide, mesuré à 1,83 m. Il porte une tenue en pièces séparées, aux couleurs de la palette officielle. Il est installé dans un **prefab de validation** (`Content/Characters/Aubin/Aubin_V2.prefab`) dans le labo des personnages, avec l'animator du jeu.

**Le corps du joueur n'est pas encore remplacé.** C'est l'étape 2.8.3C.3, qui se fera une fois les captures ci-dessous approuvées.

| Captures | Dossier |
|---|---|
| Rendus Blender (A-pose, de face, de dos, de profil, portrait) | `Documentation/VisualQA/AubinV2/aubin_*.png` |
| Dans Unity : de face, de dos, de profil, portrait | `Documentation/VisualQA/AubinV2/00_*.png` |
| Dans Unity, en mouvement : repos, marche, course, accroupi, assis, boire, salut, cueillette, conversation | `Documentation/VisualQA/AubinV2/01_…09_*.png` |

## Pourquoi MPFB et pas un générateur 3D

Meshy, Tripo et Rodin demandent un compte et souvent un abonnement, et ne peuvent pas être utilisés à la place du studio. Ils produisent surtout un maillage d'un seul bloc, vêtements fusionnés, ce que le brief lui-même déconseille pour la personnalisation.

Avec MPFB, Aubin repose sur une base humaine CC0 dont la topologie est faite pour l'animation, avec un squelette `game_engine` compatible Humanoid. Chaque vêtement est une pièce séparée sur le même squelette. Tout est reproductible depuis un script versionné.

Un modèle généré par Meshy, Tripo ou Rodin pourra quand même servir de **référence visuelle** ou de source pour une pièce précise (boucle, broderie). Il faudrait alors le passer par le même squelette.

## Direction artistique appliquée

| Caractéristique | Valeur |
|---|---|
| Âge, taille | Environ 28 ans, **1,83 m**, mesuré par dichotomie sur la macro de taille |
| Morphologie | Athlétique naturelle : macros MPFB masculin 1.0, muscle 0.66, poids 0.5, proportions 0.75 |
| Visage | Traits mixtes (macros africain 0.45, caucasien 0.45, asiatique 0.10) |
| Peau | Brun chaud : scan de peau neutre × teinte linéaire `(0.456, 0.302, 0.218)`, réglable par le joueur |
| Cheveux | `short02`, brun presque noir |
| Barbe | Courte et entretenue, moustache comprise. Masque dans le canal R de la peau (`_MarkMap`) ; couleur `_MarkTint` et densité `_MarkWeights.x` réglables par le joueur |
| Yeux | Brun noisette (`brown_eye`) |

### Palette officielle (couleur moyenne finale de chaque surface)

| Élément | Hex | Matériau Unity |
|---|---|---|
| Capuche | `#192D46` | `AU_Hood` |
| Tunique (haut et jupe) | `#304C6B` | `AU_Tunic` |
| Écharpe | `#DED4B9` | `AU_Scarf` |
| Broderies de l'écharpe | `#B79A58` | `AU_Embroidery` (légèrement métallique) |
| Ceinture, bourse, protège-poignets | `#60412D` | `AU_Leather` |
| Bottes | `#39291F` | `AU_Boots` |
| Pantalon | `#343D48` | `AU_Trousers` |

La couleur est exacte, pas approximative. Les textures de tissu et de cuir sont des versions **neutres** des scans CC0 : désaturées, moyenne ramenée à 0,8. La teinte de chaque matériau est calculée (`AubinBuilder.TintFor`) pour que la moyenne finale tombe sur la couleur de la palette.

Les scans bruts ont une couleur propre. `rough_linen`, par exemple, est bleuté (145, 171, 205). Ce biais expliquait le pantalon trop sombre du candidat 2.8.2.

## Structure modulaire

Le modèle compte 53 os (squelette `game_engine` MPFB) et **37 986 triangles** au LOD0, sous la cible de 50 à 80 k. Il se compose des pièces suivantes, chacune un maillage séparé sur le même squelette :

- corps, yeux, sourcils, cils, dents, langue, cheveux ;
- pull (haut de la tunique), jupe de la tunique jusqu'à mi-cuisse, fendue sur les côtés pour marcher et grimper ;
- capuche baissée ;
- écharpe et ses deux bandes brodées ;
- ceinture et bourse sur la hanche gauche ;
- protège-poignets gauche et droit ;
- pantalon rentré dans les bottes ;
- bottes mi-mollet.

**Les mains restent nues**, pour les interactions et les doigts.

### Corrections de fabrication trouvées en validation

Chaque correction vient d'un défaut vu dans les captures Unity, pas en théorie.

1. **Jupe invisible dans Unity.** Les faces modélisées regardaient vers l'intérieur. Les rendus Blender affichent les deux côtés, le shader de tissu du jeu non. Les faces sont maintenant orientées vers l'extérieur à la construction.
2. **Capuche en plaque, transpercée par le pull.** Elle était liée à un seul os de la colonne. La capuche, l'écharpe, les broderies, la ceinture, la bourse et les protège-poignets **reprennent maintenant les poids du vêtement situé dessous** (moyenne des 6 points les plus proches, au repos). Ils suivent les épaules et les hanches.
3. **Écharpe éclatée en pics.** Les poids du corps étaient lus avec des indices décalés par le masque des géométries d'aide. Ils sont maintenant lus sur le maillage évalué.
4. **Taches de peau à travers le pull.** Les épaules et la taille traversaient le tissu en mouvement. La peau couverte par le pull, le pantalon ou les bottes est retirée (8 597 sommets). Celle qui est proche d'une ouverture (col, poignets, ourlets) est gardée, pour qu'aucun trou n'apparaisse.

## Validation (labo des personnages)

`AubinValidationTests` est entièrement vert.

| Mouvement (animator du jeu) | Hanches (m) | Point le plus bas des pieds (m) | Genou le plus plié | Coude le plus plié |
|---|---|---|---|---|
| Repos | 0,98–0,99 | 0,00 | 163° | 149° |
| Marche | 0,94–0,99 | −0,02 | 90° | 137° |
| Course | 0,79–1,01 | −0,05 * | 53° | 90° |
| Accroupi | 0,49–0,50 | 0,08 | 45° | 103° |
| Assis | 0,59 | 0,11 | 94° | 95° |
| Boire (à genoux) | 0,67 | 0,00 | 93° | 118° |
| Salut | 0,98–0,99 | 0,00 | 163° | 139° |
| Cueillette | 0,75–0,96 | −0,01 | 104° | 114° |
| Conversation | 0,95–0,96 | 0,01 | 152° | 65° |

\* Dans le labo, le placement des pieds par IK n'est pas actif. À la poussée de la course, le bout du pied descend de 5 cm sous le sol. Dans le jeu, `BodyPlacement` le replace.

Vérifications aussi automatisées :
- avatar Humanoid valide ;
- taille 1,85 m avec les cheveux ;
- chaque pièce de la tenue présente et séparée ;
- aucun os perdu (NaN) ;
- aucune articulation repliée sous 25°.

## Reproduire

```sh
BLENDER_USER_RESOURCES=<profil Blender avec MPFB et les assets CC0> \
  blender -b --python Tools/Blender/build_aubin.py -- <dossier de sortie>
cp <sortie>/Aubin.fbx Assets/Aetherforge/Content/Characters/Aubin/
Tools/unity.sh method Aetherforge.EditorTools.CharacterLabBuilder.Build      # importe, habille, crée le prefab et le labo
Tools/unity.sh test PlayMode "Aetherforge.Tests.AubinValidationTests"        # mesures
Tools/unity.sh test PlayMode "Aetherforge.Tests.AubinValidationTests.Capture" # captures
```

## Ce qui reste (dans l'ordre)

1. **2.8.3C.3 — remplacer le corps du joueur** par Aubin V2 dans `CharacterView`. Les identifiants de sauvegarde, la caméra, l'inventaire et le contrôleur restent inchangés. L'ancien corps reste disponible en option jusqu'à l'approbation.
2. **LOD1 à LOD3** (cibles 25–40 k, 10–18 k, 3–6 k), générés par décimation dans `build_aubin.py`.
3. **Capuche relevée** : une seconde configuration d'équipement. **Emblème brodé** (soleil levant sur montagne) sur l'écharpe, et broderie du col de la tunique.
4. **Expressions du visage** : MPFB fournit des cibles d'expression, à exporter en blendshapes.
5. **Personnalisation** : teinte de peau, couleur et densité de la barbe, couleur des cheveux et des yeux, couleurs des vêtements. Les points d'accroche existent déjà (`_Tint`, `_MarkTint`, `_MarkWeights`, teintes des matériaux `AU_*`).
6. **Repos « héroïque détendu »** avec variations. Le pack *Human Basic Motions FREE* est gratuit mais passe par l'Asset Store et le compte Unity du studio. Une fois téléchargé, il sera comparé aux repos Mixamo par les mêmes mesures (écart des pieds, genoux).
