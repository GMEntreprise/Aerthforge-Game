# AETHERFORGE — première livraison de la phase 2.7

L’audit part du commit `73d07c5`. Les changements livrés portent sur la pêche au Jabbok et la première entrée construite à Béthel. Les comparaisons avant/après proviennent de la scène réelle, avec la même position et le même angle de caméra.

| Critère | Statut | Preuve |
|---|---|---|
| Baseline Unity | PASS | 191 EditMode et 86 PlayMode actifs |
| Régression finale | PASS | 181 domaine, 191 EditMode, 88 PlayMode actifs. Les 14 captures explicites restent hors de la suite globale. |
| Tutoriel masqué en pêche et restauré après annulation | PASS | Échec reproduit avant correction, puis test PlayMode vert |
| Pose et mise en scène de l’attente | PASS | Capture du même poste au pont. Le regard suit l’eau avec la tête et la canne est portée plus bas. |
| Ligne reliée aux deux extrémités, avec courbure | PASS | Contrôle du scion, du flotteur et des points intermédiaires dans le test PlayMode |
| Capture unique et annulation | PASS | `TheRodIsTakenOnceAndAFishIsCaughtOnce` |
| Tests de sac plein et de pêche assistée | PASS | Couverture de domaine conservée |
| Palette végétale et matériaux de la porte | PASS | Comparaison Unity et nouveaux matériaux de pierre |
| Entrée sud sur la route existante | PASS | Test de traversée au clavier et fond de carte rebâti |
| Jeu macOS | PASS | `Builds/macOS/Aetherforge.app`, build Release |
| Windows | BLOCKED | Installation Unity locale avec modules Mac et WebGL. Exécution Windows non disponible. |
| Animations dédiées pour toutes les étapes de pêche | NOT RUN | Premier passage validé sur la tenue, le lancer et la ligne. Les mouvements de réception et d’inspection restent à produire. |
| Objectif 60 FPS stable en Élevé | FAIL | Le P95 le plus élevé en qualité Élevé atteint 17,14 ms sur « point de vue ». Maximum final de 376,77 ms sur les 28 scénarios. Les pointes historiques restent à expliquer. |
| Nage, parkour, acrobaties | NOT RUN | Aucune validation phase 2.7 sur ces systèmes |
| Récolte étendue, feux, entretien et réparations | NOT RUN | Aucun parcours de prestation livré dans ce lot |
| Gardes, château, districts et musique adaptative | NOT RUN | Porte publique traversable livrée. Population, permissions et ambiances de quartiers restent ouvertes. |

## Comparaison visuelle

- Route sud au même point de vue. [Avant](VisualQA/Phase027/Avant/entree_sud.png) · [Après](VisualQA/Phase027/Apres/entree_sud.png)
- Place de Béthel au même point de vue. [Avant](VisualQA/Phase027/Avant/place_bethel.png) · [Après](VisualQA/Phase027/Apres/place_bethel.png)
- Attente après le lancer au pont. [Avant](VisualQA/Phase026/35_ligne_lancee.png) · [Après](VisualQA/Phase027/Apres/35_ligne_lancee.png) · [Film](VisualQA/Phase027/Apres/lancer_et_attente.mp4)

La ligne s’efface davantage contre l’eau et le passage de la porte encadre la vue vers la place. Les personnages, les maisons et le paysage demandent encore une évolution d’assets et de lumière pour approcher le rendu de référence.

Pour jouer, lancer `Builds/macOS/Aetherforge.app`, puis **Continuer** ou **Nouvelle partie**. La porte se trouve en suivant la route du sud vers la place. La canne se prend près du pont, avec les commandes affichées au poste de pêche.

Voir [l’audit](PHASE_02_7_AUDIT.md), [la pêche](FISHING_SYSTEM.md), [l’entrée et le plan de la cité](BETHEL_CITY_PLAN.md) et [les mesures](PERFORMANCE.md).

## Premier lot personnage

Les deux variantes d’Aubin ont reçu une tête subdivisée, des retouches de visage, une coiffure courte plus fine et la nouvelle coupe de tunique. Les détails de l’iris, de la peau, du tissu et du cuir sont intégrés aux textures existantes. La tenue de voyage utilise une ceinture basse, des pans allongés et une palette plus sourde. Le personnage reste dans le même système de personnalisation et d’équipement.

La build macOS a été reconstruite. Les tests de domaine, EditMode et PlayMode passent. Le profil de benchmark d’avant les retouches recharge sa coiffure, son équipement et sa quête terminée. Les maillages de mains et les clips de mouvement sont ceux déjà présents. Le rendu reste stylisé.

[Direction du personnage et preuves visuelles](CHARACTER_ART_DIRECTION_02_7.md) · [Rapport de tests](TEST_REPORT.md)
