# Entrées de Brumeval

Le test PlayMode EveryHouseCanBeEnteredAndLeftThroughItsOwnDoor a échoué sur Inn avant la modification. Après génération, le même test a ouvert les cinq portes, franchi chaque seuil dans les deux sens et trouvé un intérieur par maison.

| Bâtiment | Identifiant persistant | Entrées | Aménagement du rez-de-chaussée |
|---|---|---:|---|
| Auberge (Inn) | brumeval.inn.door | 1 | Table, chope, chaise et lit |
| Atelier (ArtisanWorkshop) | brumeval.workshop.door | 1 | Atelier, coffre et mobilier existants |
| Maison du tisserand (WeaverHouse) | brumeval.weaverhouse.door | 1 | Lit, armoire et tenture |
| Maison du meunier (MillerHouse) | brumeval.millerhouse.door | 1 | Couchage, tonneau et caisse |
| Maison de garde (GateHouse) | brumeval.gatehouse.door | 1 | Bibliothèque, râtelier et tabouret |

Les colliders du mur de façade suivent le centre réel de l'ouverture. À l'auberge, ce centre est décalé d'un mètre. Les vantaux reprennent la forme plate ou arrondie du cadre. La commande de génération des scènes construit les maisons à partir de WorldBuilder.Houses. OpenVillageHouses permet aussi de convertir les quatre maisons de phase 2 sur place.

Le parcours vérifie le passage du joueur. L'inspection visuelle de la caméra dans chaque pièce, les visites de PNJ et l'action de frapper restent à valider ou à réaliser.

## Phase 2.5 (suite)

- Frapper (F) à une porte fermée : l'habitant qui vit là et qui est chez lui répond « J'arrive ! » et ouvre vers
  l'intérieur ; sinon « Personne ne répond. ». Seule la maison du meunier a une habitante qui y rentre (Mira).
- Les vantaux s'arrêtent devant le joueur **et** devant les habitants ; les lieux de routine sont écartés des seuils.
- État ouvert/fermé de chaque porte sauvegardé (`WorldFact.DoorOpen`).
