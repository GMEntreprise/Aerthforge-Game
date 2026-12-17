# Phase 1.7 dans Unity — les habitants et l'écurie de Béthel

| Besoin | Réalisé | Tests |
|---|---|---|
| Écurie (1.7B) | Remise en bois à l'ouest de la route, juste après la porte sud, hors du débattement des vantaux : box, coin sellerie, cour ; râtelier, abreuvoir et selle Tripo | `StableTests` |
| Silex (1.7D) | Cheval CC0 Quaternius (squelette, pas, trot, galop), au box le jour et la nuit, sans quête. Caresser, monter du côté libre, mains libres, monter avec les touches du joueur, allure limitée près des gens et dans la cour, descendre seulement d'un côté sûr, sauvegarde sans doublon | `HorseTests` (8), `StableTests` (3) |
| Foyer (1.7E) | Mira et Tobias partagent la maison du meunier, se retrouvent pour dîner (attente bornée), dorment chacun dans leur lit | `HouseholdTests` (4), `HouseholdPlayTests` |
| Conversations (1.7F) | Habitants entre eux (voir 1.4E) ; le sujet « Tu l'as bien brossé ? » n'apparaît qu'après qu'on a caressé Silex | `SoundscapeTests` |
| Service (1.7F) | Voir 1.4D | `InnServiceTests` |
| Animaux (1.7G) | Chien de l'écurie et chat de l'auberge sur le NavMesh (paquet AI Navigation), fuite devant les sabots, abri à la pluie, le chien vient vers un joueur en qui il a confiance, identité et confiance sauvegardées | `AnimalTests` (2) |

Choix : le paquet AI Navigation est utilisé (NavMesh cuit à chaque génération de la scène). Le paquet Behavior n'est pas ajouté : il n'est pas fourni avec l'éditeur hors ligne et ses graphes sont des assets d'éditeur ; les décisions restent en C# testé (`Domain/Life`).

Blocages : tous les animaux Tripo sont rigides (`BLOQUE_SANS_SQUELETTE`) ; brief dans `Documentation/Tripo_A_Generer.md`. Pose de cavalier : `PlayerAnimationController.SetMounted(bool)` existe, la pose est à faire par l'agent principal. Pas de palefrenier, pas de second foyer, pas de gardes en relève.
