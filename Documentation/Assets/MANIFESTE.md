# Manifeste des sources 3D (phases 1.4 à 1.7 dans Unity)

`MANIFESTE_3D.csv` recense chaque fichier source GLB, glTF, FBX et ZIP trouvé dans les bibliothèques de l'utilisateur. Les originaux ne sont jamais modifiés.

Dossiers parcourus (vérifiés le 17/12/2026) :

| Préfixe d'identifiant | Dossier |
|---|---|
| `univers/` | `~/Desktop/Univers_Aetherforge/GLB-3D` |
| `bureau-tripo/` | `~/Desktop/AetherforgeAssets/Tripo` |
| `bureau-characters/` | `~/Desktop/AetherforgeAssets/Characters` |
| `materiaux/` | `~/Desktop/Materieaux-GLB` |
| `depot-assets/` | `~/Developer/aetherforge/AetherforgeAssets` (local, ignoré par git) |

Aucun dossier `Univers_Aetherforge` ni `GLB-3D` dans `~/Documents`.

## Colonnes

- `id` : identifiant stable, tiré du dossier source et du chemin relatif, jamais du contenu. Deux fichiers au même nom dans deux dossiers, ou `x.glb` et `x (1).glb`, sont deux entrées (`…-v1`).
- `sha256` : empreinte du fichier. Une révision change l'empreinte, pas l'identifiant.
- `meme_contenu_que` : première entrée au contenu identique. Les copies restent des entrées distinctes.
- `triangles`, `dimensions_m_XYZ` (glTF : Y vertical), `squelette`, `animations`, `textures` : lus dans l'en-tête GLB.
- `categorie`, `contenu_vu` : identification visuelle sur vignette (Blender, `Tools/Assets/glb_thumbnails.py`).
- `statut` : `UTILISE` (importé et placé), `CATALOGUE` (disponible, non importé), `COPIE`, `BLOQUE_SANS_SQUELETTE`, `NON_OUVERT` (archives de personnages, domaine de l'agent principal), `ECARTE` (hors direction artistique).
- `usage_ou_blocage`, `destination` : décision, chemin dans `Assets/` quand le modèle est utilisé.

## Régénérer

```
python3 -I Tools/Assets/glb_manifest.py
blender -b --factory-startup -P Tools/Assets/glb_thumbnails.py -- <liste id<TAB>chemin> <dossier des vignettes>
```

Les décisions se tiennent à la main dans `glb_decisions.csv` (une ligne par contenu distinct) ; le script les fusionne et les copies héritent de la décision de leur jumeau.

## Conversion pour le jeu

`Tools/Blender/build_props_tripo.py` convertit un GLB Tripo en accessoire : soudure des sommets, décimation à un budget de triangles, échelle réelle, pivot au milieu de la base, cartes couleur, normale et métal-lissé URP, et un rapport JSON (source, SHA-256, triangles, mesures). Deux passages écrivent les mêmes fichiers. Côté Unity, `TripoProps` règle l'import, crée le matériau et pose le composant `SourceAsset` qui relie l'objet placé à son entrée du manifeste.

| Accessoire | Source | Triangles source → jeu | Taille réelle |
|---|---|---|---|
| Fountain | `univers/stone-water-fountain` | 1 995 806 → 39 998 | 3,4 m de large, margelle à 0,98 m |
| Bench | `univers/wooden-bench` | 520 338 → 5 000 | 1,9 m, assise à 0,47 m |

## Animaux et montures

Aucun GLB ne contient de squelette ni d'animation. Le cheval bai, l'âne, le chien, le renard, le cerf, le sanglier, l'aigle, le lapin, la grenouille, le héron et le canard Tripo sont des modèles rigides : ils ne peuvent pas servir d'animaux vivants. Réparation nécessaire pour chacun : rig quadrupède ou oiseau (colonne, pattes, cou, tête, queue), poids de peau, cycles d'animation (repos, marche, trot ou vol, broutage), ou nouvel export Tripo animé. Les animaux Quaternius CC0 (cheval, vache, mouton, chien, chat, etc.) ont un squelette et des animations : ce sont les candidats pour les animaux vivants.
