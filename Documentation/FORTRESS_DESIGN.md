# Forteresse de Béthel (phase 2.8.3)

## Source unique

`Editor/CityWalls.cs` contient le périmètre : 16 sommets déclarés à la main et trois portes. Ces mêmes données produisent :

- la maçonnerie : un seul maillage `Generated/BethelWalls.asset` en pierre scannée `castle_wall_varriation`, avec des UV projetées dans le monde pour que le motif continue d'un tronçon à l'autre ;
- les colliders : un collider par tronçon de 3,2 m, un collider par tour et un linteau par porte ;
- l'emprise réservée au sol, où ne poussent ni arbres, ni buissons, ni herbe ;
- les tests : `UnityCityWallTests` en EditMode, `CityWallTests` en PlayMode.

## Tracé

- **Porte sud** : la Porte des Veilleurs existante. Le mur s'arrête contre ses tours.
- **Porte nord** : sur la route de l'Arche, au point exact où la route croise le mur.
- **Porte ouest** : sur le chemin du point de vue.
- La rivière (le Jabbok) coule **dans** la ville. Le mur passe au-delà de sa berge nord et la franchit à l'est et à l'ouest, fondé sous le niveau de l'eau. Le pont et les trois postes de pêche sont intra-muros. Le point d'arrivée, les Hauts, l'Arche et la maison du Lumelin sont dehors.
- Le mur fait 6,2 m de haut et 1,7 m d'épaisseur, avec des merlons des deux côtés du chemin de ronde. Chaque tronçon est fondé 1,5 m sous son point le plus bas, et son sommet suit la pente par paliers. Une tour octogonale se dresse à chaque angle, et deux tours flanquent chaque nouvelle porte, avec des bannières.

## Vérifié

| Contrôle | Test |
|---|---|
| Périmètre fermé, segments réels, surface | `ThePerimeterIsClosedAndMadeOfRealSegments` |
| Seules ouvertures : les trois portes enregistrées, posées sur le mur | `EveryOpeningIsARegisteredGateOnTheWall` |
| Maisons à l'intérieur et dégagées du mur | `HousesStandClearOfTheWall`. Ce test a révélé un premier tracé qui touchait la maison de garde. |
| Les routes ne croisent le mur qu'aux portes (3 croisements) | `TheRoadsCrossTheWallOnlyThroughGates`. Ce test a révélé une porte nord décalée de 3 m par rapport à la route. |
| Lieux dedans et dehors | `TheTownKeepsItsPlacesAndLeavesTheCountrysideOutside` |
| Sprint et sauts contre le mur est et le mur sud-ouest : on reste dehors | `CityWallTests` (PlayMode) |
| On entre par la porte nord | `TheNorthGateLetsThePlayerIntoTown` |

Captures : `VisualQA/Phase0283/remparts_*.png`, y compris l'entrée de nuit.

## Reste à faire

- Portail en bois animé (ouverture et fermeture) et test « porte fermée : pas de passage ».
- Chemin de ronde accessible aux gardes, et les gardes eux-mêmes.
- Château visible au-dessus de la ville.
- Emblème brodé (olivier sous une étoile) sur les bannières.
