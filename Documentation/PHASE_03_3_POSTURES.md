# Aetherforge 3.3 — Postures et équipement visible

## Audit

Unity 6000.7.0f1, URP 17.7.0, Cinemachine 6.7.0, Input System 6.7.0, AI Navigation 2.0.17 et Test Framework 1.9.0. Aubin apparaît via le FBX Tripo `AubinTripo.fbx`. Aubin, L’Ombre et L’Ancien utilisent des Avatars Humanoid distincts. La boucle initiale commune était le clip Mixamo `Idle_17` de 8,33 s. Le test a établi cette provenance indépendamment du modèle et du squelette.

Le regard de l’aperçu suivait la caméra. Dans la vallée, la sélection d’une interaction pouvait fournir un point trop bas. Le placement des pieds gardait un poids même en l’absence de support. La garde de Personnaliser persistait après retour à Repos quand une arme était sélectionnée.

L’Ancien et Le Sage conservent une orientation d’origine différente dans leur FBX. Le test de L’Ancien relevait 79,1° de décalage entre le bassin et le déplacement. Une calibration locale de −90° ramène les deux avatars à environ −11° dans le même scénario. Les épaules de L’Ancien restent plus ouvertes que celles d’Aubin au repos.

La comparaison d’inventaire construisait le bon aperçu mais le composant d’armes relisait l’équipement porté directement. Personnaliser utilisait le choix de départ enregistré même après un changement d’équipement. Le bouclier de dos du Chevalier est inscrit dans sa géométrie Tripo. L’arc utilisait la garde épée-bouclier du contrôleur commun.

## Intégration

- `IdentityPosture` résout le repos, le poids du regard et la vitesse de rotation du profil. Les habitants nommés sélectionnent leur famille et leur phase initiale depuis leur identifiant stable. Les changements de tenue gardent le profil.
- `IdentityPostureClips.Build` produit les clips de travail à partir de la boucle Mixamo. Les pistes de la racine et des pieds sont conservées. Aubin garde la boucle témoin. Les originaux Tripo et Mixamo sont conservés.
- `CharacterBody` instancie les surcharges nécessaires pour son Animator. Le contrôleur commun garde ses états de déplacement et d’interaction. `BodyPlacement` valide les supports et les cibles. Le panneau de diagnostic et les gizmos s’activent via `Show Diagnostics` sur ce composant.
- L’aperçu et le jeu partagent les mêmes deux emplacements et la même prise. Le choix de départ s’applique à la création. En cours de partie, les changements d’équipement se font dans l’inventaire. La comparaison montre l’objet essayé sans modifier la sauvegarde. Avec un arc et un bouclier équipés, la prévisualisation garde le bouclier au dos pour libérer le bras gauche.
- La garde d’arc de l’aperçu est un clip Humanoid dérivé du repos civil. La prise ajuste la rotation autour du centre de la poignée. Les doigts et le pouce se ferment sur la main porteuse. Le bouclier utilise l’avant-bras gauche. Le maillage de travail du Chevalier retire son ancien écu dorsal et trois éléments d’arme décoratifs déjà présents dans le FBX. Le rig, les poids et les UV du maillage sont conservés. Le moteur conserve la présentation des armes au dos dans le monde en dehors d’une garde jouable.

## Ajouter une identité

Créer ou dériver un clip Humanoid sur le rig de travail et valider sa boucle sur l’Avatar cible. Déposer le clip sous `Assets/Aetherforge/Content/Resources/Postures`, puis associer son nom à l’identifiant du modèle ou de l’habitant dans `IdentityPosture.For`. Le reste du contrôleur est hérité. Un profil sans clip garde l’animation de repos du contrôleur. `KnightEquipmentMesh.Build` est propre au FBX actuel du Chevalier.

- [Unity et les surcharges de contrôleur](https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/animatoroverridecontroller)
- [Unity et le transfert Humanoid](https://docs.unity.com/en-us/engine/6000.7/manual/animation-section/animation-mecanim/avatar-creationand-setup/retargeting)
- [Unity et les couches d’animation](https://docs.unity.com/en-us/engine/6000.7/manual/animation-section/animation-mecanim/animation-animator-controller/animation-state-machines/animation-layers)
- [Adobe et le réglage des animations Mixamo](https://helpx.adobe.com/ca/creative-cloud/help/animate-characters-mixamo.html)

## Preuves et périmètre

Les films avant et après durent 30 s et utilisent le même cadrage aux abords du pont, le matin. La capture supplémentaire de 19 h 21 est prise directement sur le tablier. Les vues de studio utilisent le même éclairage et masquent les noms. Les vidéos sont des rendus Unity.

- [Pont avant](VisualQA/Phase033/avant_pont.mp4)
- [Pont après](VisualQA/Phase033/apres_pont.mp4)
- [Tablier à 19 h 21](VisualQA/Phase033/pont_19h21.png)
- [Studio de face](VisualQA/Phase033/studio_face.png)
- [Studio de dos](VisualQA/Phase033/studio_dos.png)
- [Studio en mouvement au repos](VisualQA/Phase033/studio_repos.mp4)
- [Athlète avec arc](VisualQA/Phase033/athlete_arc.png)
- [Chevalier avec écu vu de dos](VisualQA/Phase033/chevalier_ecu_dos.png)

### Tests et build

| Vérification | État |
|---|---|
| Reproduction des repos communs et du regard caméra | RED attendu, puis PASS |
| Reproduction de la garde qui persistait en Repos | RED attendu, puis PASS |
| Sources d’équipement incohérentes et décalage de L’Ancien | RED attendu, puis PASS |
| Suite EditMode complète | 367 PASS |
| PlayMode ciblé sur les aperçus, la création, le repos et les interactions à deux mains | 28 PASS |
| Parcours d’aventure, prises et synchronisation première passe | 30 PASS. Le test de galerie qui appelait l’ancienne résolution du look a été adapté et repasse dans la suite de 28. |
| Vérifications finales ciblées | 6 PASS, dont essai, équipement et retrait visibles dans le miroir et en jeu |
| macOS | Apple M5, Metal, application locale `Builds/macOS-Phase033/Aetherforge.app` |
| Build Windows et validation artistique complète | NOT RUN |

Restent à valider avec une prise artistique complète les trois variantes A/B/C d’Aubin, les départs et arrêts propres à chaque identité, les pivots réellement animés et la comparaison à l’aveugle de l’arrêt, du regard et du redémarrage. La dérive sur 60 s par phase d’appui, la réactivation en foule, le coût CPU Mac en foule et la comparaison à 30 et 60 i/s sont **NOT RUN**.
