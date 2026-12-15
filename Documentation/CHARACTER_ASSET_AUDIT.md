# Personnages et animations — audit des ressources gratuites (phase 2.8.2)

Vérifié le 15/12/2026 avec l'API GitHub, les fichiers LICENSE et les archives réellement téléchargées.

**Correction d'une affirmation de la phase 2.8 :** j'avais écrit qu'aucun personnage réaliste gratuit de qualité n'existait. C'est faux. MPFB2 (MakeHuman pour Blender) produit des humains réalistes dont tous les assets sont en CC0. Le candidat construit avec MPFB2 tourne dans Unity avec les animations du jeu (voir plus bas).

## Création des personnages

| Ressource | Licence vérifiée | Constat | Verdict |
|---|---|---|---|
| [MPFB2](https://github.com/makehumancommunity/mpfb2) v2.0.18 | Code GPLv3, utilisé seulement dans Blender. Assets en CC0 1.0 : maillage, morphologies, peaux, yeux, cheveux, squelettes, expressions. L'équipe ne revendique rien sur les personnages exportés (LICENSE.md, section D). | Installé dans un profil Blender isolé (`BLENDER_USER_RESOURCES`), sans toucher à la configuration Blender de l'utilisateur. Le script `Tools/Blender/build_human_candidate.py` produit un homme jeune de 38 400 triangles, avec un squelette `game_engine` de 53 os, doigts compris. | **ADOPT** |
| Pack `makehuman_system_assets_cc0.zip` | CC0 | 268 Mo, SHA-256 `b542127a…0107`. Contient 25 peaux, 12 sourcils, 4 cils, 10 coiffures, des dents, des yeux, et des vêtements uniquement modernes (costumes, tenues de sport). | **ADOPT** pour le corps, le visage et les cheveux. Les vêtements médiévaux sont à créer. |
| Packs communautaires MakeHuman (chemises, pantalons, chapeaux…) | Licence variable selon le pack | Non téléchargés | **À vérifier pack par pack** |
| [UMA](https://github.com/umasteeringgroup/UMA) | MIT | Dépôt de 7,5 Go. Ce serait un second système de personnalisation à côté de `CharacterView` et du créateur existant. | **REFERENCE** : on ne double pas le système existant |
| [CharacterCreator](https://github.com/kblood/CharacterCreator) | GPL-3.0 | Pipeline MPFB vers GLB pour Three.js | **REFERENCE** (même approche que la nôtre) |
| [3d-gen-TU](https://github.com/gustavtk/3d-gen-TU) | Non déclarée | 2 étoiles, pas de licence | **REJECT** |

## Animations

| Ressource | Licence | Constat | Verdict |
|---|---|---|---|
| Quaternius Universal Animation Library 1 et 2, éditions Standard (déjà dans le projet) | CC0 | Inventaire réel des archives : les deux contiennent bien plus que les 17 clips utilisés jusqu'ici. Clips inutilisés et utiles : nage (`Swim_Fwd_Loop`, `Swim_Idle_Loop`), roulade (`Roll`), escalade d'un mètre (`ClimbUp_1m_RM`), ouverture de coffre (`Chest_Open`), boire ou manger (`Consume`), planter et arroser (`Farm_PlantSeed`, `Farm_Watering`), lanterne et appui sur une rambarde (`Idle_Lantern_Loop`, `Idle_Rail_Loop`), se relever après s'être allongé (`LayToIdle`), marcher en portant (`Walk_Carry_Loop`), couper du bois (`TreeChopping_Loop`), glissade (`Slide_*`), saut (`NinjaJump_*`), ramasser sur une table (`PickUp_Table`), pousser (`Push_Loop`), réparer à genoux (`Fixing_Kneeling`), parler assis (`Sitting_Talking_Loop`). **Aucun clip de pêche** dans les éditions gratuites. | **ADOPT** |
| [Mixamo](https://www.mixamo.com) | Usage commercial autorisé par Adobe | Il faut un compte Adobe : je ne peux pas me connecter à la place de l'utilisateur. | **BLOCKED** : l'utilisateur peut télécharger les clips listés dans `ANIMATION_COVERAGE.md` |
| [Dynamic Parkour System](https://github.com/knela96/Dynamic-Parkour-System) | Code annoncé MIT, mais le dépôt déclare NOASSERTION et contient des animations Mixamo | Dernière activité en 11/2023 | **REFERENCE** (techniques de détection de rebord) |
| [MotionMatching](https://github.com/JLPM22/MotionMatching) | MIT | Unity 6+. Il manque des données de capture sous une licence compatible. | **REFERENCE** jusqu'à ce qu'on dispose de telles données |
| [IKFoot_Floor](https://github.com/arkms/IKFoot_Floor-Unity) | Aucune licence | Inactif depuis 2020 | **REJECT**. Le projet a déjà son IK des pieds (`BodyPlacement`). |
| [animation-jobs-samples](https://github.com/Unity-Technologies/animation-jobs-samples) | Unity Companion (NOASSERTION) | Inactif depuis 2020 | **REFERENCE** |
| Animation Rigging (package Unity) | Unity | Non installé. Le projet fait son IK avec `OnAnimatorIK` (`BodyPlacement`, `FishingController`). | À évaluer **dans le labo** avant d'ajouter une seconde autorité IK |

## Ce qui a été vérifié dans Unity

Scène isolée `Scenes/Lab/CharacterLab.unity`, générée par `CharacterLabBuilder` et listée pour l'éditeur seulement : les builds nomment leurs scènes.

- Le candidat MPFB s'importe en **Humanoid valide**, sans aucun réglage manuel des os.
- Il joue le contrôleur d'animation du joueur. Le test `TheCandidatePlaysTheGamesWalkWithItsFeetOnTheGround` vérifie trois choses : le pied d'appui au sol, l'os de la tête à hauteur d'adulte, et les bras qui balancent.
- Captures dans `VisualQA/Phase0282` : repos, visage, marche.

## Ce qui manque avant de remplacer Aubin

1. **Vêtements médiévaux** sur le corps MPFB : réajuster les tenues Quaternius (CC0, déjà découpées et teintables) avec la chaîne `build_characters.py`, puis les habiller de matières scannées (lin, laine, cuir).
2. **Personnalisation** : brancher le créateur et `CharacterView` sur ce corps, faire les deux morphologies et reporter les expressions faciales (formes MPFB en CC0).
3. **Sauvegardes** : garder les identifiants d'apparence existants et prévoir une table de correspondance.
4. **Animations** : nage, escalade, coffre, boire et porter sont disponibles en CC0. La pêche n'existe pas en clip gratuit : soit on la crée dans Blender, soit on la récupère sur Mixamo avec le compte de l'utilisateur.

## Avancement de la phase 2.8.3

- Le candidat MPFB porte maintenant la tenue « Apprenti de Béthel », faite de vêtements MakeHuman CC0 : pull long, pantalon de laine, bottes.
  - Une ceinture de cuir est ajustée sur l'ourlet. Le haut du pantalon est rentré de 1,5 cm sous la tunique, pour ne plus traverser l'ourlet.
  - Les matières sont scannées : lin teint bleu nuit, laine brune, cuir.
  - Le maillage fait 43 000 triangles et le squelette compte 53 os.
- Il marche avec l'animateur du jeu, pieds au sol (`CharacterLabTests`). Captures : `VisualQA/Phase0282/01_candidat_repos.png`, `03_candidat_marche.png`.
- **Pas encore fait** :
  - remplacer Aubin par ce corps dans `CharacterView`, avec la personnalisation (visage, coiffures, couleurs) et les deux morphologies ;
  - garder la compatibilité des sauvegardes (table de correspondance des identifiants d'apparence) ;
  - les cinq autres tenues ;
  - les expressions faciales ;
  - régler la teinte du pantalon, trop sombre sous la lumière du labo.
