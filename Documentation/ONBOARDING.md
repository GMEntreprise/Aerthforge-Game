# Accueil et tutoriels (phase 2.8.3)

## Accueil à Béthel

- Il s'affiche à la **première découverte** de Béthel, quand on entre dans la ville pour la première fois. Il reste ensuite mémorisé sur la machine : clé de préférence `onboarding.welcome`.
- Il présente un titre, un court texte et six actions avec les **touches réelles** du joueur, selon le clavier, la manette ou les touches redéfinies : se déplacer, regarder, interagir, saluer, la roue des gestes et la carte.
- Trois boutons : « Commencer l'aventure », « Voir les commandes » (ouvre les paramètres) et « Passer ». Échap ferme l'accueil, et cela compte aussi comme vu.
- Pendant l'accueil, le personnage est immobile (mode `GameMode.Welcome`).
- Test `WelcomeTests` : rien sur la route avant la ville ; l'accueil s'affiche à l'arrivée ; le personnage ne bouge pas ; Échap ferme ; l'accueil est mémorisé et n'est plus montré au retour.

## Tutoriels liés à un lieu

- Une leçon peut avoir un contexte (`TutorialStep.Context`). Elle n'apparaît que là, et pendant qu'elle attend, elle ne bloque pas les leçons suivantes.
- La pêche n'est enseignée qu'à moins de 12 m d'un poste de pêche. Elle ne s'affiche plus pendant un salut sur la place, comme sur la capture fournie.
- Tests : `ATutorialTiedToAPlaceOnlyShowsThereAndNeverBlocksTheOthers` (domaine) et `TheFishingLessonOnlyShowsAtAFishingSpot` (en jeu).

## Touche de la carte sur clavier AZERTY

- La carte était liée à la touche *physique* M d'un clavier QWERTY. Sur un clavier AZERTY, cette position est la virgule, d'où l'indication « [,] ».
- La carte est désormais liée au **caractère** M (`<Keyboard>/#(m)`) : la touche qui porte M ouvre la carte, et l'indication affiche M.
- Les déplacements restent liés à des positions physiques, ce qui donne ZQSD sur un clavier AZERTY, et c'est voulu.
- Test : `OnAFrenchKeyboardTheMapIsTheKeyMarkedMAndIsShownAsM`.
