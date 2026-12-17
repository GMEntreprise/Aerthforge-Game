# Phase 1.6 dans Unity — portail, nage, lumière et maisons

Lots réalisés : 1.6B, 1.6C et 1.6G. Les lots 1.6D, 1.6E et 1.6F (mains, banc, combat) relèvent de l'agent principal.

| Anomalie / besoin | Cause démontrée | Correction | Test | Preuve | Statut |
|---|---|---|---|---|---|
| Portail de Béthel sans vantaux (1.6B) | Le passage de la Porte des Veilleurs n'avait aucun battant | Deux vantaux Tripo (`bureau-tripo/wooden-door-v1`), un seul `GateState` sauvegardé pour les deux visuels, les deux collisions et l'invite. Volume balayé testé avant chaque pas, « Recule pour fermer », une pression égale une demande | `GateTests` (domaine), `TownGateTests` (scène réelle, commandes réelles) | `VisualQA/Phase16/01` à `04` | Corrigé et vérifié |
| Le validateur voyait la ronde d'Elian coupée par le portail | Les vantaux étaient enregistrés fermés dans la scène | Scène enregistrée portail ouvert, comme de jour | `ConfigurationTests.SceneIsFullyWired` | — | Corrigé et vérifié |
| Pas de nage ni de plongée (1.6C) | Aucun système d'eau profonde dans Unity | Fosse de 3 m dans le ruisseau (`ValleyLayout.Pool`), `WaterBody`, `SwimState` : gué à pied, nage en surface tête hors de l'eau, plongée en maintenant la touche d'accroupissement, remontée, souffle limité. Seuils d'entrée et de sortie distincts | `SwimTests` (6), `SwimPlayTests` (2) | — | Corrigé et vérifié (mouvement). Animation de nage, vue sous-marine et jauge de souffle : à faire par l'agent principal |
| Deux lumières directionnelles concurrentes (1.6G) | Le soleil restait actif la nuit à intensité nulle, la lune de jour au crépuscule : la lumière principale d'URP et ses ombres pouvaient sauter de l'une à l'autre | `MainLight.Choose` : une seule active, passage avec hystérésis sous l'horizon, `RenderSettings.sun` assigné | `MainLightTests`, `LightingTests` (échec avant : 2 lumières de 18 h à 6 h) | `Lumiere_24h_avant.csv`, `Lumiere_24h_apres.csv` | Corrigé et vérifié |
| Exposition sur 24 h (6 h 01, 8 h 07 sous l'arche, 17 h 34, 18 h 30) | Non reproduit dans Unity : aucune image uniforme, brûlée ou noire | — | `LightingTests` mesure moyenne, écart, pixels brûlés et noirs à chaque heure | CSV | Non reproduit |

## Maisons : verdict par pièce

| Pièce | Verdict | Source |
|---|---|---|
| Volume, ouvertures, sols, escaliers, collisions | Réutiliser (HouseBuilder, kit Quaternius) | — |
| Enseigne de l'auberge | Réutiliser le GLB Tripo, placée sur la façade (prototype) | `bureau-tripo/39ec0649…` |
| Lanterne murale | Réutiliser le GLB Tripo, placée près de la porte (prototype) | `univers/medieval-lantern` |
| Fenêtres en ogive avec volet | Réutiliser plus tard pour les volets animés (pièce séparée nécessaire) | `univers/c13e6ad5…` |
| Volets indépendants ouvrants | Générer dans Tripo : voir `Documentation/Tripo_A_Generer.md` | — |
| Auvent, cheminée, jardinières | Construire dans Unity avec le kit existant | — |

Limite : les vantaux s'arrêtent à la naissance de l'arc (3,7 m), le tympan reste ouvert.
