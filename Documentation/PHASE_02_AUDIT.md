# Phase 02 — Audit de l'existant

Référence auditée : commit `4057989`, Unity 6000.7.0f1, URP 17.7, Mac Apple M5 16 Go.
L'audit porte sur le code, les assets importés et des mesures. La « game-development skill » citée
par le cahier des charges n'existe pas sur cette machine : l'audit a été fait sans elle.

## Référence avant modification

| Contrôle | Résultat |
| --- | --- |
| Tests EditMode | 39 / 39 |
| Tests PlayMode | 24 / 24 (+ 1 outil de capture explicite) |
| Images de référence | `Documentation/VisualQA/*.png` (phase 01) |
| Performance de référence | `Documentation/PERFORMANCE.md` |
| Foulées naturelles mesurées | marche 1,16 m/s · course 5,85 m/s · sprint 6,89 m/s |

## Ce qui est conservé

Scène, terrain, végétation, pont, arche, ruisseau, matériaux, éclairage, simulateur de déplacement,
`PlayerMotor`, caméra Cinemachine, inventaire atomique, récolte, mixeur audio, banque de sons, générateurs
d'éditeur. La tenue bleue et l'écharpe orange deviennent le préréglage de départ officiel.

## Constats

| # | Niveau | Constat | Décision |
| --- | --- | --- | --- |
| 1 | P0 | Aucun. Le jeu se lance et se termine sans erreur. | — |
| 2 | P1 | Le héros est un maillage figé : mains soudées aux manches, aucune pièce interchangeable. | Nouveau modèle modulaire, même squelette. |
| 3 | P1 | Les corps de base et les tenues n'ont pas la même pose de repos (mains décalées de 3,1 cm sur l'homme, cou de 1,6 cm sur la femme). Un simple changement de parent déforme les mains. | Recalage par skinning dans Blender. |
| 4 | P1 | Aucune sauvegarde : tout est perdu en quittant. | Sauvegarde versionnée, atomique, avec copie de secours. |
| 5 | P1 | `GameFlow` est un mode à plat : impossible d'ouvrir les paramètres depuis l'inventaire et d'y revenir. | Pile de contextes. |
| 6 | P1 | `PlayerInteractor` et `IInteractable` ne connaissent que la récolte. | Contrat d'interaction généralisé, transaction de récolte inchangée. |
| 7 | P1 | Pas de posture accroupie ; l'analogique existe déjà et n'est pas écrasé. | Ajout d'une dimension « posture » au simulateur. |
| 8 | P2 | La marche animée est jouée à ×1,7 (limite) pour 2,0 m/s : le pas paraît pressé. | Marche lente 1,4 m/s et marche 2,2 m/s avec seuils mesurés. |
| 9 | P2 | Pas d'IK : les pieds flottent ou s'enfoncent sur les marches et les pentes. | IK pondérée par le contact réel du pied animé. |
| 10 | P2 | Les bruits de pas suivent la distance, pas le contact du pied. | Déclenchement au posé du pied. |
| 11 | P2 | L'écharpe et la sacoche sont rigides. | Os dédiés et ressorts légers. |
| 12 | P2 | `InputActionAsset` partagé : une réaffectation modifierait l'asset dans l'éditeur. | Copie d'exécution. |
| 13 | P2 | Les maisons ont un seul collider plein ; aucun intérieur. | Atelier d'artisan réellement creux. |
| 14 | P2 | Pics isolés de 55 à 190 ms dans 6 mesures sur 12, inexpliqués. | À remesurer en fin de phase. |
| 15 | P3 | Aucune animation « tourner sur place » dans les bibliothèques sous licence. | Pas sur place dérivé de la marche ; animation dédiée plus tard. |

## Vitesse de course : comparaison demandée

Le cahier propose 4,2 m/s ; l'existant est à 4,5 m/s. La foulée naturelle mesurée étant de 5,85 m/s, l'animation
tourne à ×0,77 à 4,5 m/s et à ×0,72 à 4,2 m/s : baisser la vitesse ralentirait visiblement les jambes.
**4,5 m/s est conservé.** Marche lente 1,4, marche 2,2, accroupi 1,6, sprint 6,5 suivent le cahier.

## Matrice de personnalisation

Sources : Universal Base Characters, Modular Character Outfits – Fantasy (Quaternius, CC0), et pièces modelées pour
Aetherforge dans `Tools/Blender/build_characters.py`.

| Catégorie | Modèle de la phase 01 | Ce qui existe réellement | Solution | Statut |
| --- | --- | --- | --- | --- |
| Corps | 1 maillage fusionné | 2 corps, 65 os chacun, mêmes noms | Maillages modulaires | Pris en charge |
| Taille | — | — | Échelle uniforme ±5 %, capsule inchangée | Pris en charge |
| Corpulence | — | Morphologie `Size` sur toutes les tenues | Morphologie existante | Pris en charge |
| Visages (6) | 1 | Aucune morphologie faciale | Morphologies originales sculptées | Modélisation originale |
| Sourcils (3) | 1 | 2 maillages séparés | Morphologies originales | Modélisation originale |
| Barbe | — | 1 maillage | Ajusté aux deux têtes | Pris en charge |
| Taches de rousseur, marques | — | Aucun masque | Masques peints sur les UV | Contenu original |
| Teints (12+) | Texture unique | Texture claire neutre | Texture neutralisée × teinte | Par matériau |
| Cheveux (8) | 1 | 5 maillages | 5 existants + 3 dérivés ou originaux | Mixte |
| Couleur des cheveux, des yeux | Teinte fixe | Textures grises, iris isolable | Masque + teinte | Par matériau |
| Haut, bas, bottes | Fusionnés | 2 tenues complètes par corps | Pièces modulaires | Pris en charge |
| Gants | Soudés aux manches | Mitaines + brassards | Découpe | Pris en charge |
| Écharpes, sac | Rigides | Originaux d'Aetherforge | Refaits avec os | Modélisation originale |
| Maquillage, tatouages libres, capes, armures | — | Rien d'utilisable | — | Indisponible, non affiché |
