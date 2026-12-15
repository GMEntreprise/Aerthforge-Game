# Chaîne graphique (phase 2.8)

Le monde reste entièrement généré par les builders de l'éditeur (`SetupMenu.CreateAll`). La phase 2.8 remplace le contenu stylisé par des matériaux photographiés et de la géométrie de jeu, sans changer de pipeline : URP 17.7, voir `ADR_RENDER_PIPELINE.md`.

## Matériaux scannés

- `Tools/fetch_cc0.py` télécharge les scans CC0 de Poly Haven et d'ambientCG, vérifie leur somme de contrôle et tient les manifestes à jour. Chaque scan est livré en trois cartes alignées sur nos shaders :
  - `_diff` : albédo, sRGB ;
  - `_nor` : normale OpenGL ;
  - `_arm` : occlusion, rugosité et métal, linéaire.
- `ModelImport.ConfigureTextures` applique ces espaces colorimétriques. Le test `ScansImportWithTheRightColourSpaceAndType` les vérifie. C'est lui qui a trouvé les cartes ambientCG importées à tort en sRGB.
- `MaterialLibrary.Scanned(nom, scan)` réapplique les trois cartes à chaque génération. Le scan décide de l'aspect, et un ancien `.mat` ne peut pas le masquer. Les variantes teintées des maisons (`HouseBuilder.Tinted`) suivent leur matériau source.
- Le terrain (`TerrainBuilder.Layer`) utilise les mêmes scans, à leur taille réelle de 3 à 6 m par répétition.

## Ciel et lumière

- `Shaders/Sky.shader` : diffusion simple de Rayleigh et de Mie avec absorption de l'ozone (méthode de Nishita, réécrite pour le projet). Il comprend aussi une couche de nuages fractals éclairée par la même lumière, les disques du soleil et de la lune, et des étoiles.
- `WorldAtmosphere` transmet chaque image la vraie direction du soleil et de la lune (`_AetherSunDirection`, `_AetherMoonDirection`), y compris sous l'horizon. Les couleurs de l'aube, du crépuscule et de l'heure bleue en découlent. Le soleil continue d'éclairer le ciel pendant environ 30 minutes après son coucher.
- L'heure du monde est l'heure locale du Mac (`WORLD_CLOCK.md`).

## Montagnes

- `Tools/Blender/build_mountains.py` génère le relief : fractale en crêtes sur un domaine déformé, 640 × 96 quads, crêtes jusqu'à 266 m. Les couleurs de sommets codent la neige et la forêt.
- `Shaders/Mountains.shader` applique la roche scannée en projection triplanaire, avec des strates, de la forêt sur les replats bas et de la neige sur les replats hauts. Il ajoute une perspective atmosphérique **dans la couleur du brouillard de l'heure**, si bien que les montagnes s'éteignent la nuit au lieu de briller.

## Végétation

- `Tools/Blender/build_vegetation.py` assemble les plantes à partir de cartes découpées dans les atlas photographiés :

  | Plante | Faces | Détail |
  |---|---|---|
  | Sapins (4 variantes) | 2 200 à 5 600 | 2 niveaux de détail, 2 cartes croisées par rameau |
  | Feuillus (3) | environ 1 000 | 2 niveaux de détail |
  | Arbustes (2) | 92 | |
  | Touffes d'herbe (3) | 3 | |
  | Fougères (2) | | |

  Les normales sphériques font qu'une couronne s'éclaire comme un volume.
- `WorldBuilder.RealisticPlant` associe chaque plante stylisée Quaternius à sa remplaçante (testé). Les LOD passent au niveau 1 sous 14 % de hauteur d'écran et sont masqués sous 1,2 %.
- Le test `TheValleyGrowsOnlyScannedTreesAndShrubs` ouvre la scène et échoue s'il reste un arbre ou un buisson stylisé.

## Eau

- `Shaders/Water.shader` montre le lit de la rivière par réfraction : il lit la copie opaque de la scène, activée dans les trois profils URP. Il ajoute :
  - une absorption par mètre, le rouge disparaissant en premier ;
  - la lumière renvoyée par le limon ;
  - le reflet du ciel de l'heure, par l'éclairage ambiant qui suit l'horloge, plutôt qu'une sonde figée ;
  - de l'écume seulement au contact des berges. Les traînées blanches artificielles ont été retirées.

## Captures de contrôle

`Tests/PlayMode/Phase028Capture.cs` (`GraphicsCapture`, explicite) photographie neuf vues fixes, sans interface, à heure fixe : porte sud, place, village à 7 h, 12 h, 19 h et 23 h, pont, forêt, vallée. S'y ajoute le ciel d'une journée, de 5 h 30 à 23 h. Le dossier de sortie se règle avec `AETHERFORGE_VISUAL_QA_FOLDER`. Les vues « avant » ont été prises sur le commit 2.7 (`c0500c9`), aux mêmes positions.

## Régénérer

```
python3 Tools/fetch_cc0.py texture <id>          # ou ambientcg <id>, maps <modèle> <carte>
blender -b --python Tools/Blender/build_mountains.py -- "$PWD/Assets/Aetherforge/Content"
blender -b --python Tools/Blender/build_vegetation.py -- "$PWD/Assets/Aetherforge/Content"
Tools/unity.sh method Aetherforge.EditorTools.SetupMenu.CreateAll
Tools/unity.sh test PlayMode Aetherforge.Tests.GraphicsCapture
```
