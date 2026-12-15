# Actions libres du joueur (phase 2.8.3)

## Roue des gestes

- **Clavier** : maintenir `V`, viser à la souris, relâcher. Relâcher sans viser ne fait rien. `G` reste un salut direct.
- **Manette** : maintenir la gâchette gauche (0,35 s) pour ouvrir la roue, viser au stick droit, relâcher. Une pression brève de la même gâchette salue. Ces deux commandes sur un même bouton sont autorisées par la règle d'unicité des touches (`InputBindings.TapAndHold`, test `ATapAndAHoldShareAButtonButAPlainPressDoesNot`). Un appui simple sur ce bouton reste un conflit.
- Les onze gestes, à lire dans le sens horaire depuis le haut :

| Geste | Clip |
|---|---|
| Saluer | Mixamo Waving_2, calque des bras : les jambes continuent de marcher |
| Remercier | Thankful |
| Acquiescer | Head_Nod_Yes |
| Refuser | Shaking_Head_No |
| Montrer | Pointing |
| Applaudir | Standing_Clap |
| S'étirer | Arm_Stretching |
| S'agenouiller | Kneel : descente, maintien, relevé |
| Prier | Praying : à genoux, puis relevé, avec un fondu d'entrée de 0,7 s |
| Contempler | Looking_Around |
| Appeler | Calling |

- Les gestes autres que le salut sont des états `Gesture_<nom>` du calque de base. Le personnage se déplace : le geste s'interrompt aussitôt. Sinon, il va jusqu'au bout et revient à la marche.
- Règles, testées dans le domaine (`GestureRules`) :
  - jamais depuis un menu, pendant une interaction, en l'air, à la nage ou pendant la pêche ;
  - assis : seulement saluer, acquiescer, refuser et applaudir ;
  - en portant un objet : seulement les gestes de la tête.

  Un refus affiche « Pas maintenant ».
- Pendant que la roue est ouverte, la visée ne tourne pas la caméra (`PlayerInputReader.LookBlocked`). Changer de mode, en ouvrant un menu par exemple, annule la roue.
- Tests :
  - `GestureTests`, dans le domaine : secteurs, zone morte, cumul des mouvements de souris, règles ;
  - `GestureWheelTests`, en jeu : maintenir V, viser, relâcher, le geste joue, la marche l'interrompt, relâcher sans viser ne fait rien.

## Pas encore fait

- Enchaînement au clic gauche (actions à mains nues).
- Pousser ou faire rouler des objets légers.
- Vue de la roue accessible sans visée radiale.
