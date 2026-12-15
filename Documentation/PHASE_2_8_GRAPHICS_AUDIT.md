# AETHERFORGE — audit graphique de la phase 2.8

Audit du 15 décembre 2026, sur la branche `phase-02` : base `73d07c5` plus les changements 2.7 non commités. Les références visées sont la vue de Béthel fortifiée fournie (Pax Dei) et la galerie de Crimson Desert. Les captures examinées sont `VisualQA/Phase027/Apres/place_bethel.png` (15 h) et `VisualQA/Phase026/05_village_nuit.png` (23 h).

## Machine et moteur

| Élément | Valeur mesurée |
|---|---|
| Processeur et GPU | Apple M5 à 10 cœurs, GPU M5, Metal 4 |
| Mémoire | 16 Go unifiés |
| Écran | 3024 × 1964 Retina |
| Moteur | Unity 6000.7.0f1 |
| Pipeline | URP 17.7, Forward, HDR, MSAA 4× en Élevé, ombres 4096 sur 110 m en 4 cascades |
| Packages | Cinemachine 6.7, Input System 6.7, Test Framework 1.9, uGUI 2.7. Pas d'Animation Rigging, de Shader Graph, de VFX Graph ni de HDRP. |
| Blender | Disponible (`/opt/homebrew/bin/blender`). Il sert déjà de générateur de maillages. |

## Pourquoi le jeu a l'air cartoon

La cause principale est le contenu, pas le moteur.

1. **Les modèles sont stylisés à la source.** Le monde est construit avec 340 FBX Quaternius : Medieval Village, **Stylized** Nature, Fantasy Props et Universal Base Characters. Ces packs sont low-poly et volontairement stylisés : arbres en boules, herbe en rubans, maisons aux volumes simples, personnages aux proportions de jeu mobile. Aucun réglage d'éclairage ne les rendra réalistes.
2. **Les textures sont des aplats.** Les dalles de la place sont des polygones à joints peints, les murs n'ont presque pas de relief et le bois est uniforme. Il n'y a ni scans photogrammétriques ni PBR complet (albédo, normale, rugosité, AO, hauteur) à densité de texels cohérente.
3. **Les shaders sont maison et simplifiés.** Sept shaders (`Surface`, `Foliage`, `Character`, `Water`, `Sky`, `Mountains`, `Crystal`) partagent `AetherforgeLit.hlsl`. Le ciel est un dégradé sans HDRI, les montagnes sont des cônes texturés et l'eau est une surface stylisée.
4. **La lumière est plate le jour.** Le ciel est d'un bleu saturé et l'ambiance uniforme. Il n'y a ni GI ni probes (`m_LightProbeSystem: 0`) ni réflexions locales, ce qui donne des ombres sans rebond et sans occlusion. Le split toning et le vignettage ne compensent pas.
5. **La nuit est bleu-noir uniforme.** Les lanternes éclairent bien les façades proches, mais il manque la lune, le brouillard volumétrique et la profondeur.
6. **Le relief et la végétation sont réduits.** Collines lisses, montagnes triangulaires, arbres identiques et herbe sans variation de biome.
7. **Le personnage est une base low-poly stylisée.** La passe 2.7 sur le visage et les textures ne change pas la silhouette.

## Ce qui est réutilisable sans changement

Le gameplay et les données : domaine pur C# (181 tests), sauvegarde v3, horloge, météo, quêtes, PNJ et routines, interactions, pêche (machine à états du domaine), HUD UI Toolkit, localisation FR/EN/ES, Input System, Cinemachine. Les builders éditeur (`WorldBuilder`, `VillageBuilder`, `TerrainBuilder`, `FishingBuilder`, `BethelGateBuilder`) régénèrent la scène. Ils deviennent l'endroit où brancher les nouveaux assets, sans architecture parallèle.

## Sources d'assets réalistes disponibles légalement

Vérifié le 15/12/2026, accessibles depuis cette machine :

| Source | Licence | Contenu utile | Limite |
|---|---|---|---|
| Poly Haven (API) | CC0 | 876 textures PBR scannées, 1003 HDRI, 522 modèles. Rochers et falaises (`rock_face`, `coast_rocks`, `rock_moss_set`), sapins et pins, fougères, herbes, souches, troncs morts, tonneaux, caisses, porte de château, lanternes, mobilier en bois, outils. | Pas de maisons médiévales complètes ni de personnages. |
| ambientCG (API) | CC0 | Pavés, maçonnerie, colombages, tuiles, enduits, bois, terre et boue. | Textures seulement. |
| Fab, Unity Asset Store | Licence par asset | Bâtiments médiévaux complets, personnages réalistes, gardes, animations. | **Achat ou licence à autoriser.** |

## Ce que la direction visée demande réellement

| Domaine | Approche proposée | Atteignable sans achat ? |
|---|---|---|
| Sols, pierre, bois, tuiles | Matériaux PBR scannés CC0, mélange de terrain par hauteur, détails de près | Oui |
| Ciel et lumière | Ciel HDRI et physique, soleil et lune calibrés, probes et réflexions, brume en profondeur, nuit au clair de lune avec lanternes chaudes | Oui |
| Montagnes et falaises | Falaises scannées Poly Haven + terrain sculpté avec strates, remplaçant les cônes | Oui, en partie |
| Végétation | Sapins, pins, fougères et herbes réalistes CC0 + variation par biome | En partie : peu d'essences feuillues |
| Maisons et remparts | Bâtiments construits dans Blender par script, avec matériaux scannés (colombages, pierre, tuiles), plus organiques que les modules Quaternius | Oui, mais coûteux en temps, et en dessous d'un asset pro |
| Eau | Nouveau shader : profondeur, réfraction, écoulement, écume aux berges | Oui |
| Personnage et PNJ | Base humaine réaliste riggée compatible Humanoid | **Non sans achat.** Il n'existe pas de personnage réaliste CC0 de qualité. MetaHuman est réservé à Unreal. |

## Pipeline

Voir [ADR_RENDER_PIPELINE.md](ADR_RENDER_PIPELINE.md). En résumé : rester sur URP pour le moment, avec contenu réaliste et éclairage refait. HDRP ne sera testé que dans une copie isolée si URP plafonne. Unreal n'est pas recommandé à ce stade : la machine a 16 Go, alors qu'Epic recommande 32 Go, et il faudrait réécrire tout le gameplay.

## Horloge

L'horloge avance de 0,6 minute de jeu par seconde réelle, soit une journée en 40 minutes. Elle **ne suit pas** l'heure réelle. La caler sur l'heure locale du Mac est un petit changement dans `WorldClock`, avec un test. Sauvegarde et routines restent compatibles.

## Risques identifiés

- La phase 2.7 est encore en cours dans le même répertoire, par un autre agent : des fichiers ont été modifiés quelques minutes avant cet audit. Une refonte graphique en parallèle produirait des conflits dans `Brumeval.unity`, `MaterialLibrary`, `WorldBuilder` et les matériaux.
- Le benchmark 2.7 échoue déjà à 60 FPS (maximum 376,77 ms). Le contenu réaliste coûtera plus cher et doit être mesuré à chaque étape.
- Le personnage réaliste dépend d'une décision d'achat ou d'un travail de sculpture long, au résultat incertain.
