# ADR — pipeline de rendu pour la phase 2.8

Statut : **option A adoptée pour la phase 2.8**, mesures à l'appui (voir « Résultat »). Date : 15/12/2026. HDRP et Unreal restent non testés.

## Contexte

Le rendu visé est la Béthel fortifiée réaliste fournie en référence. L'audit (`PHASE_2_8_GRAPHICS_AUDIT.md`) montre que l'aspect cartoon vient d'abord des assets stylisés Quaternius, des textures en aplat, d'un ciel en dégradé et de l'absence d'éclairage indirect. Machine de référence : Apple M5, 16 Go, Metal 4, Unity 6000.7.0f1, URP 17.7.

## Options

| | A. URP actuel, contenu réaliste | B. HDRP | C. Unreal Engine 5 |
|---|---|---|---|
| Gain visuel | Fort si les assets et la lumière changent | Plus fort sur la lumière physique, le brouillard volumétrique, le ciel et les nuages intégrés | Le plus fort (Lumen, Nanite) |
| Mac M5 16 Go | Confortable | À mesurer : HDRP sous Metal est plus lourd | Nanite et VSM en bêta sur Mac. Epic recommande 32 Go. |
| Gameplay, tests, sauvegardes | Conservés intégralement | Conservés. 7 shaders maison et tous les matériaux à porter. | À réécrire : domaine C#, UI, tests |
| Coût | Faible | Moyen à élevé | Très élevé |
| Risque | Faible | Modéré | Élevé |

## Décision proposée

Option **A** tout de suite : remplacer le contenu (matériaux scannés CC0, HDRI, falaises, végétation, eau, bâtiments) et refaire l'éclairage sur un vertical slice de Béthel. Il faut aussi activer les Adaptive Probe Volumes et les reflection probes d'URP, et ajouter un brouillard en profondeur.

Option **B** ensuite, seulement si le slice URP plafonne visiblement : prototype HDRP dans une **copie isolée** du projet, comparé sur les mêmes cadrages et le même benchmark.

Option **C** : pas de migration sans comparaison chiffrée et accord explicite.

## Conséquences

- Les shaders maison seront remplacés par URP Lit, ou étendus, pour accepter des cartes PBR complètes.
- Chaque asset entrant est inscrit dans `ASSET_REGISTER.md` avec sa source et sa licence.
- Le budget de 16,67 ms est mesuré par le benchmark existant après chaque étape.

## Résultat après la phase 2.8

En URP, avec des matériaux scannés, un ciel physique, une végétation construite sur des atlas photographiés et une eau réfractive, le pire P95 passe de 17,14 ms à 14,76 ms. Des pics isolés d’environ 500 ms subsistent, avec un travail CPU et GPU sous 15 ms : cause extérieure au rendu, non identifiée, déjà présente en 2.7 (`PERFORMANCE.md`). Le gain visuel vient du contenu, pas d'un changement de pipeline. Le laboratoire HDRP (option B) n'a pas été construit. Il ne se justifiera que si le personnage et l'architecture, refaits, plafonnent en URP.
