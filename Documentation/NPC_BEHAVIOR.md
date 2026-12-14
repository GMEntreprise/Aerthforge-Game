# Comportement des habitants

## Habitants

| Habitant | Rôle | Journée |
|---|---|---|
| Elwen | Gardienne du pont | ronde, salut, dialogue de quête (phase 02) |
| Maël | Artisan | pierre à aiguiser, râtelier, regarde la place |
| Lina | Fleuriste | fleurs près du tisserand, regarde le ruisseau |
| Orin | Marchand | étal, caisses de pommes |
| Alba | Habitante | banc de la place, margelle de la fontaine, observe |
| Tobias | Charpentier | planches près du meunier, porte du gardien |
| Mira | Boulangère | rentre chez elle (maison du meunier), descend sur la place |
| Elian | Voyageur | chemin d'arrivée, place, abords du pont |
| Néria | Herboriste | berge ouest, herbes derrière l'auberge |

Apparences variées (carrure, teint, visage, coiffure, tenue, accessoires), toutes issues du même système que le joueur.

## Décision (`ResidentRoutine`, domaine, testée)

Inactif → marche → activité → (se lever) → pause naturelle de 1,5 à 4 s → étape suivante. Une place assise est réservée
avant de s'y rendre ; une étape hors de ses heures ou impossible est sautée ; un lieu inaccessible est abandonné après
3 tentatives ; sans rien de possible, l'habitant se repose 3 s. Une conversation suspend le temps de l'activité.

## Mouvement

`GroundWalker` : ligne droite sur le sol réel, points de passage par étape, évitement local des personnes, arrêt
exact sur le but. Le validateur de scène vérifie que chaque trajet de chaque journée est dégagé.

## Coût

Décisions 6 fois par seconde à moins de 22 m, une fois par seconde au-delà (en un seul pas). Animation entièrement
coupée hors écran (`CullCompletely`), IK des pieds et regard seulement de près.

## Salutations (`GreetingDirector`, domaine, testé)

Distance 5,5 m, visibilité réelle, pas pendant une conversation. Délai personnel réglable (60–120 s, 75 par défaut),
silence commun de 6 s, une seule salutation par visite (il faut s'éloigner à plus de 9 m), reconnaissance (« Heureux de
te revoir ! »), heure du jour (bonjour/bonsoir). Le salut du joueur (G) obtient une réponse malgré le délai personnel,
jamais par-dessus une autre voix. Les habitants rencontrés sont sauvegardés. Réglages : salutations, délai,
sous-titres, volume des voix (groupe Voices du mixeur).


## Phase 02.6

- **Nuit** (21 h–6 h) : chaque habitant rentre chez lui **quand le joueur ne le voit pas** et ressort au matin, de même hors de vue ; Elian, le veilleur, reste dehors. Un habitant assis reste sur son banc. Limite : un habitant rentré ne réapparaît pas tant que le joueur fixe l'endroit où il se trouve.
- **Conversation** (E) : l'habitant s'arrête, fait face et répond (voir DIALOGUE_SYSTEM.md), puis reprend sa routine.
- **Heure** : les routines lisent l'heure de `WorldClock`.
