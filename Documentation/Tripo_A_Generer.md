# Modèles à générer dans Tripo

Avant chaque brief, le catalogue (`Documentation/Assets/MANIFESTE_3D.csv`) a été vérifié. Un modèle n'est demandé que s'il manque ou s'il est inutilisable tel quel. Les modèles Tripo restent en statut REQUIRES_VERIFICATION (droits à confirmer).

Règles communes :
- Export GLB, échelle réelle en mètres, Y vertical.
- Pivot au milieu de la base, sauf mention contraire.
- Une seule texture PBR de 2K au plus.
- Pas de sol ni de socle sous l'objet.
- La conversion passe par `Tools/Blender/build_props_tripo.py`.

## 1. Volet de fenêtre à un battant (phase 1.4 et 1.6G)

- **Rôle** : volets qui s'ouvrent et se ferment indépendamment de la fenêtre. Un habitant les ferme le soir ou quand il pleut (`Windows`, `WindowHabits`).
- **Pourquoi** : les fenêtres Tripo du catalogue (`univers/c13e6ad5…`, `univers/235c4b84…`) ont leur volet fondu dans la même pièce. On ne peut pas le faire pivoter.
- **Prompt** : « single medieval wooden window shutter, vertical planks with two iron strap hinges on the left edge, slightly weathered oak, flat back, no wall, no frame ».
- **Dimensions** : 0,55 × 1,10 × 0,05 m (largeur × hauteur × épaisseur).
- **Pivot** : sur l'axe des charnières, bord gauche, en bas.
- **Éléments séparés** : aucun ; le battant est une seule pièce.
- **Critère d'acceptation** :
  - le battant tourne de 0 à 170° autour de son pivot sans décollement visible ;
  - le dos est plat ;
  - moins de 4 000 triangles après conversion.

## 2. Cheval de selle « Silex », riggé et animé (phase 1.7D)

- **Rôle** : cheval montable de l'écurie.
- **Pourquoi** :
  - le cheval bai du catalogue (`depot-assets/tripo/1602da49…`) n'a ni squelette ni animation, comme tous les GLB fournis ;
  - un modèle rigide ne peut pas servir d'animal vivant, ni pour la monte ;
  - il ne sert ici que de référence d'échelle.
- **Prompt** : « realistic bay riding horse, dark mane and tail, standing in neutral pose with legs straight, saddle-less, medieval European breed, 1.60 m at the withers ». Générer avec l'option de rig quadrupède de Tripo (Animate / Rig) si elle est disponible.
- **Dimensions** : 1,60 m au garrot, environ 2,40 m du nez à la queue.
- **Pivot** : au sol, entre les quatre sabots.
- **Squelette exigé** : sans squelette valide, on ne peut pas l'animer. Il faut au minimum :
  - bassin, 4 vertèbres, cou en 3 os, tête et mâchoire ;
  - 2 os d'oreille ;
  - queue en 3 os ;
  - pour chaque patte : épaule ou hanche, bras, avant-bras, canon, paturon et sabot.
- **Animations exigées** : repos, marche, trot, galop, arrêt, demi-tour sur place, broutage, boire et secouer la tête. Toutes en boucle propre, avec le mouvement racine (root motion) séparé.
- **Éléments séparés** :
  - selle, filet et rênes en objets distincts, liés aux os du dos et de la tête ;
  - le harnachement ne doit pas être fondu dans le corps.
- **Critère d'acceptation** :
  - import Generic dans Unity sans erreur d'avatar ;
  - les quatre sabots touchent le sol au repos à 2 cm près ;
  - le cycle de marche ne glisse pas plus de 5 cm par foulée ;
  - au plus 25 000 triangles.
- **Repli possible sans nouvel export** : riguer le cheval bai existant dans Blender. Il faut créer une armature quadrupède (Rigify « horse » ou Auto-Rig Pro), peindre les poids, puis animer ou retargeter les allures. Ne jamais appliquer un squelette humain au cheval.

## 3. Chien de berger, chat et poules riggés (phase 1.7G)

- **Rôle** :
  - un chien près de l'écurie ;
  - un chat à l'auberge ;
  - trois poules dans une cour.
- **Pourquoi** :
  - le chien Tripo (`bureau-tripo/02874d14…`) est rigide, comme le renard, le cerf, le sanglier, l'aigle, le lapin, la grenouille, le héron et le canard ;
  - les animaux Quaternius du dépôt (chien, chat, vache, mouton, cheval…) sont animés mais en style low poly, ce qui jure avec la direction réaliste.
- **Prompts** :
  - chien : « realistic medieval sheepdog, brown and white, standing neutral pose » ;
  - chat : « realistic tabby cat, standing neutral pose » ;
  - poule : « realistic brown hen, standing neutral pose ».
  - Rig quadrupède pour le chien et le chat, rig oiseau pour la poule.
- **Dimensions** : chien 0,55 m au garrot, chat 0,25 m, poule 0,40 m de haut.
- **Pivot** : au sol, au centre.
- **Animations** :
  - chien : repos, marche, trot, couché, se lever ;
  - chat : repos, marche, assis, couché ;
  - poule : repos, marche, picorer, battre des ailes.
- **Critère d'acceptation** : mêmes contrôles que pour le cheval (appuis au sol, glissement, nombre de triangles proportionné, soit 8 000 au plus pour le chien et le chat, 4 000 au plus pour la poule).
