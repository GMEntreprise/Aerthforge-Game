# Registre des assets

## Modèles et animations — Quaternius, CC0 1.0

Usage commercial autorisé, attribution non obligatoire. Le texte de licence de chaque pack est conservé à côté des fichiers dans `Content/ThirdParty/Quaternius`.

| Pack (édition Standard gratuite) | Source | Usage |
|---|---|---|
| Medieval Village MegaKit | https://opengameart.org/content/medieval-village-megakit | Maisons, clôtures, chariot |
| Stylized Nature MegaKit | https://opengameart.org/content/stylized-nature-megakit | Arbres, herbes, fleurs, rochers |
| Fantasy Props MegaKit | https://opengameart.org/content/fantasy-props-megakit | Forge, marché, mobilier |
| Universal Animation Library 1 | https://opengameart.org/content/universal-animation-library | Marche, course, saut |
| Universal Animation Library 2 | https://opengameart.org/content/universal-animation-library-2 | Geste de récolte |
| Universal Base Characters | https://quaternius.itch.io/universal-base-characters | Les deux corps, têtes, cheveux, barbe et sourcils du personnage et d'Elwen |
| Modular Character Outfits – Fantasy | https://quaternius.itch.io/modular-character-outfits-fantasy | Tenues d'apprenti et d'artisan, gants, coiffe, découpées en pièces et recolorables |

SHA-256 des archives téléchargées :

```
0bc1e5843c9f245c44bda82f97f738b09f88fe51bb34d2a69a7847a969f868e3  fantasy_props_megakitstandard.zip
58c3e1b9713ee85749ade230c36e1195af5d96951435532b4411e993b46387bd  medieval_village_megakitstandard.zip
d7d1196601ddeadedfb7288f8e5624c35ad1a7287fc68de97c223b6e8ce2b926  modular-character-outfits-fantasy.zip
298f6732b872e4cf7b30e6e7abf9641c7f6dc6b326df37ac089533ed7e3d58c9  stylized_nature_megakitstandard.zip
ec0e40d6d78fe9aaad59e322f40865a8675c22f0745e291622e54520391a9217  universal_animation_library_2standard.zip
18ff1a7215f4852b320203e8aaf02a1578b5c8eef9027fbaedfcedc7b85a3ac2  universal_animation_librarystandard.zip
fdbf1804c90dfc1ea03e992bff7da2dfd1a79318e13270a660180f9308455f40  universal-base-characters.zip
```

## Polices — SIL Open Font License 1.1

Cinzel (titres) et Alegreya Sans (texte), depuis https://github.com/google/fonts ; licences dans `Content/Fonts`.

## Phase 02

Aucun nouvel asset tiers : tout le contenu ajouté vient des packs ci-dessus (CC0) ou des scripts du projet.

## Phase 02.5

Aucun nouvel asset tiers. Ajouts dérivés ou originaux :

| Contenu | Origine | Licence | Modification |
|---|---|---|---|
| Formes du visage (réglages, clignement, expressions), sourcils arqués et droits | sculptées par `build_characters.py` | création du projet | — |
| Bouc, moustache, barbe naissante | découpés dans la barbe Universal Base Characters | CC0 | découpe, épaisseur |
| Mitaines, brassards | découpés dans les gants Modular Character Outfits | CC0 | découpe |
| Pose « à genoux pour boire » | image la plus basse de `Farm_Harvest` (UAL2) | CC0 | figée en pose |
| Coups à la porte, eau puisée, fontaine, prise et pose d'objet, chaise posée | `Tools/Blender/build_village_audio.py` | création du projet | — |
| Mains détendues, prise, respiration | courbes musculaires humanoïdes générées par `ContentSetup` | création du projet | — |

## Phase 02.6

Aucun nouvel asset tiers.

| Contenu | Origine | Licence |
|---|---|---|
| Carte de la vallée `Content/UI/Map_Valley.png` | rendue depuis la scène par `MapBaker` | création du projet |
| Canne, bouchon, ligne, râtelier, pierres des postes | primitives Unity + matériaux du projet (`FishingBuilder`) | création du projet |
| Icônes des 7 poissons et de la canne | procédurales (`WorldContent`) | création du projet |
| Sons de pêche (lancer, touche, moulinet, prise), pluie | `Tools/Blender/build_village_audio.py` | création du projet |
| Textes des lieux, tutoriels, dialogues d'habitants (FR/EN/ES) | écrits pour le projet | création du projet |

## Créations originales du projet

| Contenu | Généré par |
|---|---|
| Héros de la phase 01 (remplacé, script conservé) | `Tools/Blender/build_hero.py` |
| Personnage modulaire : recalage des tenues sur les corps, visages, sourcils, coiffures dérivées, marques de peau, écharpes et sacoche avec os | `Tools/Blender/build_characters.py` |
| Lumelin (modèle, squelette, animations) | `Tools/Blender/build_lumelin.py` |
| Icônes des vêtements | `Tools/Blender/build_icons.py` |
| Fontaine, pont, arche, cristal, flèche, montagnes, textures de sol | `Tools/Blender/build_world_kit.py` |
| Musique, ambiances, pas, sons d'interface, porte, coffre, vêtements, quête, dialogue, cris du Lumelin, icône, particules | `Tools/Blender/build_audio.py` |
| Shaders | `Content/Shaders` |

## Phase 02.7 — premier lot

| Contenu | Source | Licences |
|---|---|---|
| Porte des Veilleurs et deux maillages statiques | Géométrie originale générée par `BethelGateBuilder` | Création du projet |
| Calcaire et pierre de taille | Matériaux originaux sur l’albédo et les normales de roche du kit AETHERFORGE | Création du projet |
| Bannières | Modèle Quaternius déjà importé et matériau bleu existant | Voir le registre Quaternius |
| Ligne et trajectoire de lancer | Matériau et animation procédurale du projet | Création du projet |

L’image de référence guide le traitement de la profondeur et de la maçonnerie. Les ressources livrées proviennent du projet et de ses packs répertoriés.

### Aubin, premier lot personnage 2.7

Les deux corps, leurs tenues et leurs textures restent des dérivés des packs Quaternius Standard répertoriés. Les empreintes des archives ont été vérifiées avant génération. Les retouches de géométrie, le relief de peau, la trame des vêtements et les détails de l’iris sont produits par `Tools/Blender/build_characters.py` pour AETHERFORGE. [Universal Base Characters](https://quaternius.com/packs/universalbasecharacters) · [Modular Character Outfits](https://quaternius.com/packs/modularcharacteroutfitsfantasy.html)

## Phase 2.8 — scans CC0 (Poly Haven, ambientCG)

Licence : CC0 1.0. Usage commercial autorisé, attribution non obligatoire. Chaque fichier est listé avec son URL et sa somme de contrôle dans `Content/ThirdParty/PolyHaven/MANIFEST.json` (MD5 Poly Haven) et `Content/ThirdParty/AmbientCG/MANIFEST.json` (SHA-256 de l'archive). Téléchargement reproductible : `Tools/fetch_cc0.py`.

| Usage | Scan | Source |
|---|---|---|
| Pierre des murs, fontaine, porte, remparts | `castle_wall_varriation`, `old_stone_wall` | Poly Haven |
| Plâtre des colombages | `plastered_wall_02` | Poly Haven |
| Tuiles | `clay_roof_tiles_02` (teinte désaturée) | Poly Haven |
| Bois des colombages, planches | `old_planks_02` | Poly Haven |
| Écorce des feuillus, souches | `bark_brown_02` | Poly Haven |
| Rochers, roche du terrain | `rock_face_03` | Poly Haven |
| Montagnes lointaines | `rock_face_04` | Poly Haven |
| Place et rues pavées | `cobblestone_floor_05` | Poly Haven |
| Sol forestier | `forest_ground_04` | Poly Haven |
| Chemins de terre | `brown_mud_dry` | Poly Haven |
| Prairie | `Ground037` | ambientCG |
| Sapins (écorce, atlas de rameaux) | cartes de `fir_tree_01` | Poly Haven |
| Feuillus et arbustes (atlas de feuilles) | cartes de `tree_small_02` | Poly Haven |
| Herbe (touffes) | cartes de `grass_medium_01` | Poly Haven |
| Fougères | cartes de `fern_02` | Poly Haven |

Dérivés du projet : les atlas `*_rgba.png` combinent la couleur et l'alpha listés d'un même modèle. Les cartes ARM ambientCG sont recomposées à partir de l'occlusion, de la rugosité et du métal de l'archive. Les arbres, arbustes, touffes et fougères sont construits par `Tools/Blender/build_vegetation.py`, les montagnes par `Tools/Blender/build_mountains.py`. Ces géométries sont des créations du projet.

Non importés : les modèles de film Poly Haven (millions de triangles), les dépôts HDRP et les démos Unity. Voir `OPEN_SOURCE_ASSET_AUDIT.md`.

## Phase 2.8 — décor, second lot

| Contenu | Source | Licence |
|---|---|---|
| Fleurs sauvages (têtes, feuilles, tiges) | cartes de `flower_empodium` et `flower_stinkkruid` (Poly Haven), assemblées par `build_vegetation.py` | CC0 |
| Tissu des bannières | `rough_linen` (Poly Haven), teint indigo dans le matériau | CC0 |
| Bois du mobilier | `Generated/Trims/T_Trim_Furniture_Scan.png` : atlas Quaternius Fantasy Props (CC0), dont le bois est refait avec le grain de `old_planks_02` (CC0) par `Tools/rephotograph_trim.sh` | CC0 (dérivé) |
| Vitres | shader du projet `Shaders/Window.shader` | création du projet |

## Phase 2.8.2 — humain réaliste (laboratoire)

| Contenu | Source | Licence |
|---|---|---|
| `Content/Characters/Human/Candidate.fbx` et ses textures (peau, yeux, sourcils, cils, cheveux, dents, langue) | Produit par MPFB2 v2.0.18 avec le pack `makehuman_system_assets_cc0.zip` (SHA-256 `b542127a8e25547c7c29c19f2d1d2adb9a664c80396ecd694095dbc8028a0107`), script `Tools/Blender/build_human_candidate.py` | Assets CC0 1.0. Le code MPFB, sous GPLv3, n'est ni copié ni distribué. Le personnage exporté appartient au projet (LICENSE.md de MPFB, section D). |

## Phase 2.8.3 — vêtements de l'humain réaliste et bibliothèque Mixamo

| Contenu | Source | Licence |
|---|---|---|
| Pull, pantalon de laine, bottes : `toigo_fisherman_sweater`, `toigo_wool_pants`, `culturalibre_hero_boots_2` | Packs communautaires MakeHuman `shirts01_cc0.zip` (SHA-256 a5a723b0e84a109b…), `pants01_cc0.zip` (e4e0ec60db34f279…), `shoes01_cc0.zip` (ded3f70428505eab…) | CC0. Ils sont intégrés dans `Candidate.fbx` ; leurs textures d'origine sont remplacées par des scans. |
| Ceinture | Générée par `build_human_candidate.py` à partir du tour de taille réel | Création du projet |
| Cuir des bottes et de la ceinture | `brown_leather` (Poly Haven) | CC0 |
| Animations Mixamo | Voir `MIXAMO_LIBRARY.md` et `Content/ThirdParty/Mixamo/MANIFEST.json` | Conditions Adobe Mixamo. Statut **REQUIRES_VERIFICATION** : clips à retélécharger depuis le compte du studio avant une sortie commerciale. |

### Aubin V2 (phase 2.8.3C)

| Élément | Source | Licence |
|---|---|---|
| `Content/Characters/Aubin/Aubin.fbx` (corps, squelette, tenue) | Généré par `Tools/Blender/build_aubin.py` avec MPFB2 (MakeHuman pour Blender) | Corps de base MakeHuman et MPFB : CC0. Modèle final : création du projet. |
| Peau `young_lightskinned_male_diffuse2`, yeux `brown_eye`, sourcils `eyebrow001`, cils `eyelashes01`, dents, langue, cheveux `short02` | `makehuman_system_assets` (MPFB) | CC0 |
| Pull, pantalon, bottes | Les mêmes packs communautaires MakeHuman CC0 que le candidat 2.8.2 | CC0 |
| Jupe de tunique, capuche, écharpe et broderies, ceinture, bourse, protège-poignets | Modélisés par `build_aubin.py` sur le corps mesuré | Création du projet |
| Masque de barbe `Aubin_Beard.png` | Calculé par `build_aubin.py` dans l'espace UV du corps | Création du projet |
| Trame neutre `AU_Weave.png`, cuir neutre `AU_Leather.png` | Désaturés et normalisés à partir de `rough_linen` et `brown_leather` (Poly Haven) | CC0 |
