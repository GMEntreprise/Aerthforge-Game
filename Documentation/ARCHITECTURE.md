# Architecture

| Assembly | Rôle | Dépend de |
|---|---|---|
| `Aetherforge.Domain` | Règles pures : locomotion et posture, inventaire, équipement, récolte, apparence, profil et sauvegarde, contextes de jeu, porte, dialogue, quête, routines d'Elwen et du Lumelin. Aucune référence à UnityEngine. | rien |
| `Aetherforge.Runtime` | Composants Unity : entrées, moteur du joueur, caméra, interactions, interface, son | Domain |
| `Aetherforge.Editor` | Génération de la configuration et de la scène, validateurs, build | Runtime |
| `Tests.EditMode` / `Tests.PlayMode` | Règles et configuration / scène réelle pilotée par périphériques simulés | |

## Une seule source de vérité

| État | Propriétaire |
|---|---|
| Vitesse, saut, sol, posture | `LocomotionSimulator` et `PostureState`, appliqués uniquement par `PlayerMotor` |
| Profil, apparence confirmée, partie en cours | `GameContext`, partagé par les scènes Title et Brumeval |
| Brouillon d'apparence, annuler, rétablir | `AppearanceEditor` (le créateur ne touche jamais l'apparence confirmée) |
| Vêtements portés | `EquipmentState` ; l'apparence affichée en dérive (`CharacterLook.Of`) |
| Quête, faits du monde | `QuestLog`, `WorldState` |
| Fichier de sauvegarde | `SaveVault` : écriture dans un fichier temporaire, `fsync`, remplacement, copie de secours, empreinte SHA-256, versions migrées pas à pas |
| Commandes réaffectées | `InputBindings` : copie d'exécution, l'asset d'origine n'est jamais modifié |
| Contenu de l'inventaire | `InventoryState` |
| Ressource ramassée ou non | `ResourceNode` |
| Mode de jeu, temps, curseur | `GameFlow`, sur une pile de contextes (`ModeStack`) : Paramètres ouverts depuis l'Inventaire y reviennent |
| Préférences | `GameSettings` via `ISettingsStore` (PlayerPrefs en jeu, mémoire dans les tests) |
| Textes | `TextTable`, une par langue |
| Forme de la vallée | `ValleyLayout` (terrain, eau, chemins, végétation, marches) |

`GameInstaller` est la racine de composition de la vallée, `TitleScreen` celle du menu : ils prennent `GameContext`
et transmettent ses objets. L'interface écoute des évènements et ne décide de rien.

## Personnage

`CharacterView` choisit l'un des deux corps (`CharacterBody`, 65 os chacun, mêmes noms), affiche les pièces voulues,
applique morphologies et teintes par `MaterialPropertyBlock` (aucun matériau dupliqué). Le même composant sert au
joueur, à Elwen, au créateur et au miroir de l'inventaire. `BodyPlacement` (IK des pieds et regard) tourne dans la
passe IK de l'Animator ; `SpringChains` anime l'écharpe et la sacoche après l'animation.

## Déroulement

`Title` (menu, créateur, paramètres) → `Brumeval`. Une partie ouverte directement dans Brumeval, dans l'éditeur,
joue sans profil et n'écrit rien. *Menu principal* (pause) et *Personnaliser* (onglet Personnage) sauvegardent puis rechargent `Title`.

## Récolte

`PlayerInteractor` choisit la cible (distance, angle de caméra, ligne de vue) → `GatherInteraction.Begin` réserve le nœud → geste de 0,9 s → `Complete` ajoute à l'inventaire **puis** marque le nœud comme récolté. Inventaire plein : le nœud reste disponible.

## Choix à connaître

- **Couche Props (9)** : solide pour le joueur, ignorée par la caméra et la ligne de vue, pour qu'un banc ne colle pas la caméra au dos du héros.
- **Arêtes de marche** : une capsule touchant une arête renvoie une normale inclinée ; `PlayerMotor.IsLedge` vérifie la vraie surface avant de conclure à une pente trop raide.
- **Mixer audio** : Unity n'offre pas d'API publique pour le créer ; `AudioSetup` passe par réflexion, une seule fois.
- **Idle, Walk, Run et Sprint** forment un seul arbre de mélange « Locomotion », et non quatre états. Les vitesses de lecture viennent des foulées mesurées par `StrideProbe`.
- **Assets créés une fois** : matériaux, mixer et animator existants sont conservés. Pour prendre en compte un changement de code sur l'un d'eux, supprimer l'asset puis relancer la configuration.
- `BenchmarkRun` n'existe que dans les builds de développement ; il isole la sauvegarde dans son dossier de sortie.
- **Échap** : une même touche est liée à plusieurs cartes d'actions ; `GameFlow.Claim` n'accepte qu'un effet par image.
- **Personnage du miroir** préparé et rendu une fois au chargement (`PreviewStage.Prewarm`) pour éviter un gel à la première ouverture.
