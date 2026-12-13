# Architecture

| Assembly | Rôle | Dépend de |
|---|---|---|
| `Aetherforge.Domain` | Règles pures : locomotion, inventaire, récolte. Aucune référence à UnityEngine. | rien |
| `Aetherforge.Runtime` | Composants Unity : entrées, moteur du joueur, caméra, interactions, interface, son | Domain |
| `Aetherforge.Editor` | Génération de la configuration et de la scène, validateurs, build | Runtime |
| `Tests.EditMode` / `Tests.PlayMode` | Règles et configuration / scène réelle pilotée par périphériques simulés | |

## Une seule source de vérité

| État | Propriétaire |
|---|---|
| Vitesse, saut, sol | `LocomotionSimulator`, appliqué uniquement par `PlayerMotor` |
| Contenu de l'inventaire | `InventoryState` |
| Ressource ramassée ou non | `ResourceNode` |
| Mode de jeu, temps, curseur | `GameFlow` |
| Préférences | `GameSettings` (seul à toucher PlayerPrefs) |
| Textes | `TextTable`, une par langue |
| Forme de la vallée | `ValleyLayout` (terrain, eau, chemins, végétation, marches) |

`GameInstaller` est la racine de composition : il crée les objets du domaine et les transmet. L'interface écoute des évènements et ne décide de rien.

## Récolte

`PlayerInteractor` choisit la cible (distance, angle de caméra, ligne de vue) → `GatherInteraction.Begin` réserve le nœud → geste de 0,9 s → `Complete` ajoute à l'inventaire **puis** marque le nœud comme récolté. Inventaire plein : le nœud reste disponible.

## Choix à connaître

- **Couche Props (9)** : solide pour le joueur, ignorée par la caméra et la ligne de vue, pour qu'un banc ne colle pas la caméra au dos du héros.
- **Arêtes de marche** : une capsule touchant une arête renvoie une normale inclinée ; `PlayerMotor.IsLedge` vérifie la vraie surface avant de conclure à une pente trop raide.
- **Mixer audio** : Unity n'offre pas d'API publique pour le créer ; `AudioSetup` passe par réflexion, une seule fois.
- **Idle, Walk, Run et Sprint** forment un seul arbre de mélange « Locomotion », et non quatre états. Les vitesses de lecture viennent des foulées mesurées par `StrideProbe`.
- **Assets créés une fois** : matériaux, mixer et animator existants sont conservés. Pour prendre en compte un changement de code sur l'un d'eux, supprimer l'asset puis relancer la configuration.
- `BenchmarkRun` n'existe que dans les builds de développement.
