# Aubin et les habitants de Béthel — direction personnage 2.7

L’objectif est un réalisme médiéval crédible en plan rapproché et à la distance normale de jeu. La galerie officielle de Crimson Desert et l’image fournie servent de référence pour la lecture des proportions, des matières et des postures. Aubin conserve sa propre silhouette, sa tunique bleue, son écharpe ocre et son identité visuelle.

## État de départ

La [capture Unity du visage](VisualQA/Phase02/03_creation_visage.png) montre les volumes stylisés du nez, des pommettes, des sourcils et des mèches. La peau présente peu de variation fine sous la lumière du créateur. La base Quaternius est intégrée à deux morphologies, avec des vêtements modulaires, des formes faciales, des teintures et des animations. Le premier personnage retravaillé doit rester compatible avec ces parcours.

## Personnage de référence

| Élément | Travail d’asset | Contrôle en jeu |
|---|---|---|
| Tête et mains | Sculpter les paupières, les lèvres, les oreilles et les phalanges. Reprendre le maillage autour des déformations. Transférer les formes de personnalisation et d’expression sur la nouvelle géométrie. | Visage de face et de profil, clignement, dialogue, doigts au repos et prise sur la canne. |
| Yeux et cheveux | Donner du volume aux paupières, créer un reflet lisible dans les yeux, affiner l’implantation et ajouter des mèches fines sur les contours de la coiffure. | L’apparence reste lisible de près et à la caméra de jeu, sous deux directions de lumière. |
| Tenue de voyage | Refaire la coupe et les plis de la tunique, de l’écharpe et des bottes. Modéliser les ourlets, les semelles et les attaches visibles. Cuire les détails fins dans les cartes de normales. | Les vêtements suivent le corps pendant la marche, le sprint, l’accroupissement, l’assise et la pêche. |
| Matières | Texturer séparément la peau, le lin, la laine, le cuir et le métal. Donner à chaque matière sa propre rugosité. Garder les teintures indépendantes de l’usure et du relief. | Les mêmes équipements restent reconnaissables en lumière neutre, à l’entrée de Béthel et sur la berge. |
| Animation | Vérifier les poids de déformation des épaules, des poignets et des genoux. Retravailler le transfert de poids au repos, les départs et arrêts ainsi que les contacts des mains et des pieds. | Filmer une marche, un arrêt, une assise et un lancer. Examiner les contacts et les traversées de tissus. |

## Intégration et validation

Le premier lot concerne une tête, une coiffure et la tenue de voyage d’Aubin. Le générateur Blender reste le point d’entrée pour les maillages. Le squelette actuel sert de base pour le transfert des poids et des animations. Garder les identifiants des options et des équipements permet de vérifier explicitement une ancienne sauvegarde. Étendre le travail aux deux morphologies et aux autres tenues après avoir contrôlé les déformations du premier ensemble.

Comparer un portrait neutre, un plan rapproché en lumière extérieure et une marche à caméra normale sous la porte. Mesurer aussi la mémoire des textures, le coût de déformation et le temps d’image sur Mac. Les gardes et les habitants pourront décliner les matières et les techniques validées sur ce premier ensemble.

[Galerie officielle de Crimson Desert](https://crimsondesert.pearlabyss.com/fr-FR/Media?_pageNo=2&_mediaType=Image)

## Premier lot intégré dans Unity

| Élément | Modification |
|---|---|
| Visage | Une subdivision du maillage avant la génération des expressions, avec des retouches locales des joues, des lèvres et du menton. L’atténuation des modifications autour des yeux préserve la forme des orbites. |
| Coiffure courte | Silhouette adoucie et normales plus fines pour faire lire les mèches en portrait. |
| Peau et yeux | Détails de surface discrets, iris striés et variation de teinte séparée des couleurs sélectionnées par le joueur. |
| Tunique, cuir et bottes | Relief de trame et de grain dans les textures existantes, variation des rugosités et pointe de botte affinée sur les deux morphologies. |
| Éclairage du personnage | Contribution du liseré et de la brillance des cheveux réduite sur les matériaux partagés. |

Le générateur Blender est le même point d’entrée pour les deux corps. La recette de génération est `Blender -b --python Tools/Blender/build_characters.py -- <dossier des deux packs extraits> <sortie> -`. Le dernier argument désactive les aperçus Blender. Les empreintes SHA-256 des packs Standard retéléchargés auprès de Quaternius correspondent au registre du projet. Les exportations Unity gardent les mêmes références et le même avatar humanoïde. [Corps de base](https://quaternius.com/packs/universalbasecharacters) · [Tenues](https://quaternius.com/packs/modularcharacteroutfitsfantasy.html)

### Validation

- Les deux avatars ont passé le test EditMode du maillage, de l’avatar humanoïde et des formes faciales. Ce test échouait sur la densité des maillages précédents.
- Le test PlayMode a chargé le profil synthétique « Banc », enregistré par le benchmark de la build 2.7 précédente. Il retrouve la coiffure courte, la tunique, l’écharpe obtenue en quête et la quête terminée. Le fichier du test provient d’une sauvegarde de benchmark isolée.
- Les captures du créateur comparent le même cadrage. Des captures en jeu montrent le personnage sous la porte et pendant la pêche. Les clips d’animation restent ceux du jeu. Ce lot ne valide pas de nouveaux gestes, une nouvelle anatomie de mains ou une nouvelle coupe de vêtements.

[Portrait avant](VisualQA/Aubin/Avant/portrait_trois_quarts.png) · [Portrait après](VisualQA/Aubin/Apres/portrait_trois_quarts.png) · [Tenue](VisualQA/Aubin/Apres/tenue_lumiere_exterieure.png) · [Déplacement et arrêt](VisualQA/Aubin/Apres/deplacement_et_arret.mp4) · [Pêche](VisualQA/Aubin/Apres/peche.mp4)

## Reprise de la silhouette

La silhouette de voyage a été reprise sur les deux morphologies. Les épaules de la tunique sont plus basses et ses pans descendent sous le bassin. Les côtés sont pondérés sur leurs cuisses respectives pour accompagner les pas. Le découpage conserve la ceinture basse et ses pièces complètes. La palette d’origine emploie désormais un bleu ardoisé, un ocre plus doux et des cuirs bruns. Les teintures explicites gardent leurs valeurs et les identifiants de sauvegarde sont conservés.

Le test de coupe confirme la longueur sous le bassin et la présence de la forme de corpulence sur les deux avatars. La comparaison de la tenue a été refaite au même cadrage. La capture sous la porte montre également le vêtement à la lumière du monde. Les courtes séquences de déplacement et de pêche utilisent le modèle final et les animations existantes.

[Tenue avant](VisualQA/Aubin/Avant/tenue_lumiere_exterieure.png) · [Tenue après](VisualQA/Aubin/Apres/tenue_lumiere_exterieure.png) · [Aubin sous la porte](VisualQA/Aubin/Apres/aubin_portrait_en_jeu.png)
