# Performances

## Phase 02.7 — premier lot, 14 décembre 2026

Les mesures utilisent le banc standalone macOS sur Apple M5, 16 Go, Metal, avec un rendu de 1920 × 1080. Chaque passage compte 28 scénarios après préchauffage. Les exports [avant](Performance/phase027_avant.csv) et [prototype](Performance/phase027_apres.csv) donnent les quantiles, les temps CPU et GPU, les allocations et la mémoire. L’éditeur avait une activité concurrente pendant le passage avant. Le passage prototype a été joué sans éditeur. Il précède le recalage de la porte sur son ancrage sud. Les écarts ne peuvent donc pas être attribués entièrement aux changements du jeu.

| Vue Élevé | Médiane avant → prototype | P95 avant → prototype | P99 prototype | CPU principal médian prototype | GPU médian prototype |
|---|---:|---:|---:|---:|---:|
| Arrivée | 15,19 → 14,95 ms | 16,43 → 15,69 ms | 17,06 ms | 14,99 ms | 10,01 ms |
| Place | 12,91 → 12,14 ms | 14,13 → 13,13 ms | 14,12 ms | 12,12 ms | 7,78 ms |
| Point de vue | 16,15 → 15,17 ms | 17,82 → 15,93 ms | 16,39 ms | 15,19 ms | 10,07 ms |
| Parcours du village | 12,89 → 11,69 ms | 17,36 → 15,25 ms | 16,39 ms | 11,68 ms | 8,01 ms |

- Avant, 12 896 images, dont 4 au-dessus de 50 ms et 3 au-dessus de 100 ms. Maximum de 384,18 ms.
- Sur le prototype, 14 105 images. Une image dépasse les seuils de 33, 50 et 100 ms. Elle atteint 363,10 ms pendant les changements d’écharpe. Deux collections sont comptées dans ce scénario. Les temps CPU/GPU sont remontés avec décalage, et le compteur de GC est cumulatif. La cause du blocage reste à établir.
- Sur le prototype, mémoire d’environ 669 Mo sur la place. Le temps moyen de la vue du point de vue est de 15,23 ms, soit 65,7 im/s dans le protocole du banc.
- Le premier lancement avec Metal Performance HUD a confirmé une surface de 1920 × 1080, puis s’est terminé sans export. Les mesures comparées proviennent du banc Unity réexécuté sans cette surimpression. Instruments Metal System Trace a atteint les 18 s de capture demandées, puis son export est resté bloqué. La trace interrompue n’est pas exploitable.
- Le banc mesure les scènes au repos et les parcours après échauffement. Le démarrage à froid et un trajet dédié à la pêche restent à mesurer.

### Build finale après correction de la position de la porte

| Scénario Élevé | Médiane | P95 | P99 | CPU principal médian | GPU médian |
|---|---:|---:|---:|---:|---:|
| arrivee | 15,67 ms | 16,40 ms | 17,30 ms | 15,69 ms | 10,61 ms |
| place | 11,86 ms | 12,56 ms | 13,12 ms | 11,87 ms | 7,59 ms |
| point de vue | 16,11 ms | 17,14 ms | 18,58 ms | 16,10 ms | 10,83 ms |
| 16 parcours du village | 11,38 ms | 14,93 ms | 16,21 ms | 11,40 ms | 7,84 ms |

Le [CSV final](Performance/phase027_final.csv) couvre 28 scénarios et 13 816 images. Il compte une image au-delà de 33 ms après la première image de chaque scénario, 1 au-delà de 50 ms et 1 au-delà de 100 ms après la première image. Le maximum est de 376,77 ms dans « arrivee » (qualité Low). Le [détail des images lentes](Performance/phase027_final_images_lentes.csv) donne les compteurs relevés. La cause des pointes historiques reste ouverte.

### Maillages et tenue d’Aubin

Le banc standalone a rejoué les 28 scénarios sur le même Apple M5. La caméra rend dans la texture du banc à 1920 × 1080. La surface de la fenêtre a changé avec le lancement Finder et l’écran Retina, donc la comparaison inclut un contexte de présentation différent.

| Scénario Élevé | P95 avant Aubin | P95 avec Aubin | Mémoire avec Aubin |
|---|---:|---:|---:|
| arrivee | 16,40 ms | 17,52 ms | 866 Mo |
| place | 12,56 ms | 12,51 ms | 869 Mo |
| point de vue | 17,14 ms | 17,08 ms | 867 Mo |
| 16 parcours du village | 14,93 ms | 34,78 ms | 863 Mo |

Le maximum est de 525,96 ms. Images au-dessus de 50 ms sur l’ensemble de la série — 31. [CSV](Performance/phase027_aubin.csv) · [Détail des images lentes](Performance/phase027_aubin_images_lentes.csv)

## Phase 02.6 — 14 décembre 2026

Build de développement macOS, 1920×1080 fenêtrée, Mac M5 16 Go, même protocole que la 2.5 (`-benchmark`, sauvegarde isolée, échauffement). Données : `Performance/phase026_run1.csv`, images lentes : `phase026_run1_slow_frames.csv`.

| Qualité | Scénario | Médiane ms | p95 ms | Max ms | > 50 ms |
|---|---|---|---|---|---|
| Low | arrivee | 8.78 | 10.05 | 11.76 | 0 |
| Low | place | 7.64 | 9.73 | 10.79 | 0 |
| Low | foret | 3.73 | 4.73 | 11.88 | 0 |
| Low | point de vue | 7.69 | 9.85 | 11.00 | 0 |
| Medium | arrivee | 12.60 | 13.76 | 19.65 | 0 |
| Medium | place | 10.57 | 11.69 | 16.69 | 0 |
| Medium | foret | 5.78 | 6.92 | 11.85 | 0 |
| Medium | point de vue | 13.01 | 14.45 | 22.49 | 0 |
| High | arrivee | 15.45 | 17.07 | 23.20 | 0 |
| High | place | 11.95 | 13.08 | 19.94 | 0 |
| High | foret | 7.03 | 7.68 | 13.50 | 0 |
| High | point de vue | 15.90 | 17.75 | 30.51 | 0 |
| High | 01 pont immobile | 7.74 | 8.60 | 15.46 | 0 |
| High | 02 sprint vers l'arche | 8.57 | 10.08 | 19.39 | 0 |
| High | 03 accroupi debout | 13.70 | 15.58 | 22.86 | 0 |
| High | 04 course par la porte | 10.31 | 12.10 | 20.20 | 0 |
| High | 05 inventaire ouvert ferme | 14.14 | 17.42 | 46.45 | 0 |
| High | 06 vingt coiffures | 13.10 | 14.25 | 24.09 | 0 |
| High | 07 vingt teintures | 13.94 | 16.07 | 26.42 | 0 |
| High | 09 dialogue ouvert ferme | 13.35 | 16.07 | 21.33 | 0 |
| High | 10 quete terminee | 6.51 | 15.57 | 27.86 | 0 |
| High | 08 echarpe equipee retiree | 13.71 | 16.01 | 26.02 | 0 |
| High | 11 elwen et lumelin | 10.40 | 11.10 | 20.89 | 0 |
| High | 12 assis sur le banc | 10.98 | 12.36 | 18.83 | 0 |
| High | 13 porter une jarre | 12.82 | 15.92 | 30.05 | 0 |
| High | 14 boire au ruisseau | 9.23 | 13.37 | 44.94 | 0 |
| High | 15 habitants sur la place | 14.38 | 16.37 | 32.80 | 0 |
| High | 16 parcours du village | 14.57 | 18.18 | 44.53 | 0 |

- **Aucune image au-dessus de 50 ms** sur les 28 scénarios. High « arrivée » : 15,45 ms de médiane (2.5 : 14,8–16,6) malgré l'horloge, l'atmosphère, la minicarte, les habitants nocturnes et la pêche.
- Trois images au-dessus de 33 ms : ouverture de l'inventaire (46 ms, une fois, construction de l'interface), et deux images consécutives en arrivant au ruisseau (45 / 36 ms, fil principal, sans GC) — probablement le chargement de la zone du ruisseau ; non profilé dans cette phase.
- Minicarte : marqueurs en pool, aucune allocation par image ; GC par image inchangé hors écrans de personnalisation (qui reconstruisent leurs listes, comme en phase 02).
- Non mesuré : la carte complète ouverte, la pêche et la pluie n'ont pas de scénario de benchmark dédié (elles sont vérifiées par les tests et les captures, pas chronométrées).

## Phase 02.5 — 14 décembre 2026

Même machine, même méthode, build de développement, 1920×1080. Résultats bruts : `Performance/phase025_run{1,2}.csv`
et `phase025_run2_slow_frames.csv`. Le banc enregistre désormais, en plus, la moyenne, le 99ᵉ centile, les images
au-delà de 33 et 100 ms, et pour chaque image lente les temps du thread principal, du rendu et du GPU. Mise en garde :
le banc attend le GPU à chaque image, donc le temps « CPU principal » inclut cette attente ; seul le temps GPU est isolé
(≈ 10,5–11 ms dans la vue la plus lourde en Haute).

### Vues de la phase 01, qualité Haute (médiane)

| Vue | Phase 02 | Phase 02.5, série 1 | Phase 02.5, série 2 |
|---|---|---|---|
| Arrivée | 14,3 ms | 14,8 ms | 16,6 ms |
| Place | 11,4 ms | 11,8 ms | 13,5 ms |
| Forêt | 7,0 ms | 6,0 ms | 7,2 ms |
| Point de vue | 14,3 ms | 14,9 ms | 16,5 ms |

Régression de +0,4 à +2,3 ms selon la série ; la série 2 est partout 10 à 15 % plus lente que la série 1, y compris
sur des vues inchangées : la machine elle-même varie d'une série à l'autre (non maîtrisé). Au 95ᵉ centile, la place et
la vue d'arrivée dépassent le budget de 16,67 ms dans la série 2 (21,9 et 19,7 ms).

### Scénarios de la phase 02.5 (qualité Haute, série 1)

| Scénario | Médiane | 95ᵉ centile | Vérification |
|---|---|---|---|
| Assis sur le banc | 11,1 ms | 12,0 ms | assis |
| Porter une jarre | 13,3 ms | 15,5 ms | portée |
| Boire au ruisseau | 8,5 ms | 10,8 ms | bu |
| Huit habitants sur la place | 12,7 ms | 13,6 ms | — |
| Parcours du village, caméra en mouvement | 13,5 ms | 17,0 ms | 30,1 m parcourus |

Images au-delà de 33 ms sur les mesures stables des trois séries : **une** (39 ms, habitants sur la place : thread
principal 24,7 ms, GPU 14,7 ms). Aucune au-delà de 50 ms hors la toute première image de chaque mesure (changement de
cible de rendu du banc).

### Pics de 50 à 205 ms (phases 01 et 02)

Recherchés avec une trace complète du profileur Unity sur la build (`ProfileReader.Spikes`) et trois séries
instrumentées : non reproduits pendant les mesures. Les seules images de plus de 100 ms attribuées l'ont été au banc
lui-même (encodage PNG de l'image de contrôle, capture de fenêtre), en dehors des fenêtres mesurées. Cause des pics
historiques : **non déterminée**.

### Vérifications

| Point | Résultat |
|---|---|
| Objets, matériaux, maillages accumulés | 0 dans toutes les mesures |
| Personnages d'aperçu en fuite | aucun (nombre constant) |
| Allocation pendant les nouveaux scénarios | 0,2 à 1,5 Ko par image, rien d'accumulé |
| Recherche de chemin | aucune : trajets droits bornés, abandon après 3 essais |
| Optimisation faite | animation des habitants coupée hors écran (`CullCompletely`) : 12,5 ms au lieu de 12,7–14,2 avec les habitants |

Prochaines optimisations utiles, non faites : fusion des maillages d'un personnage éloigné, niveaux de détail des
arbres et des maisons, profileur sur les vues qui dépassent le budget au 95ᵉ centile.

## Phase 02 — 13 décembre 2026

Build de développement, Apple M5, 16 Go, macOS, rendu 1920×1080. Résultats bruts des quatre séries valides : `Documentation/Performance/phase02_run{7,8,9,10}.csv` (dans les séries 7 et 8, le scénario 1 était placé par erreur sur le chemin d'arrivée puis sous le pont ; seules les séries 9 et 10 le mesurent sur le tablier).

Méthode : `open -W -n Builds/macOS-Dev/Aetherforge.app --args -benchmark <dossier>`. Le banc crée une partie dans
`<dossier>/save` avec des préférences en mémoire (la vraie sauvegarde n'est pas touchée), parcourt une fois chaque
vue pour compiler les shaders, mesure les vues de la phase 01 dans les trois qualités, puis les 11 scénarios en
qualité Haute, pilotés par un clavier virtuel. À chaque image, le banc attend la fin du travail GPU : processeur
et GPU s'additionnent, c'est une borne haute. Chaque scénario écrit une vérification (colonne `check`) et l'image
finale est enregistrée : une mesure dont le scénario ne s'est pas joué ne passe pas inaperçue.

**Fenêtre visible obligatoire.** Fenêtre cachée ou `-batchmode` : rien n'est rendu et les temps sont faux
(2 à 3 ms, images noires). Deux séries faites ainsi ont été écartées, de même qu'une série où le clavier virtuel
était ignoré faute de focus.

### Mêmes vues qu'en phase 01 (série 10)

| Qualité | Vue | Phase 01 médiane | Phase 02 médiane | Phase 02 95ᵉ centile |
|---|---|---|---|---|
| Basse | Arrivée | 7,6 ms | 6,9 ms | 9,0 ms |
| Basse | Place | 6,0 ms | 5,9 ms | 7,1 ms |
| Basse | Forêt | 5,0 ms | 4,2 ms | 4,8 ms |
| Basse | Point de vue | 6,7 ms | 6,8 ms | 8,6 ms |
| Moyenne | Arrivée | 11,9 ms | 11,9 ms | 12,7 ms |
| Moyenne | Place | 10,0 ms | 10,2 ms | 11,1 ms |
| Moyenne | Forêt | 7,6 ms | 6,6 ms | 7,2 ms |
| Moyenne | Point de vue | 12,6 ms | 11,8 ms | 12,5 ms |
| Haute | Arrivée | 14,4 ms | 14,3 ms | 15,4 ms |
| Haute | Place | 11,4 ms | 11,3 ms | 11,9 ms |
| Haute | Forêt | 8,0 ms | 7,0 ms | 7,7 ms |
| Haute | Point de vue | 15,3 ms | 14,3 ms | 15,1 ms |

Pas de régression : de −14 % à +2 %. La forêt est plus rapide parce que l'herbe des pentes a été allégée après la
mesure de la phase 01.

### Scénarios de la phase 02 (qualité Haute, série 10)

| Scénario | Médiane | 95ᵉ centile | Allocation / image | Vérification |
|---|---|---|---|---|
| 1. Immobile sur le pont | 7,5 ms | 8,2 ms | 32 o | sur le tablier |
| 2. Sprint vers l'arche | 8,0 ms | 10,0 ms | 73 o | 25,1 m à 6,5 m/s |
| 3. S'accroupir et se relever ×4 | 10,8 ms | 11,7 ms | 259 o | accroupi 4/4, debout à la fin |
| 4. Courir par la porte ×2 | 8,9 ms | 9,7 ms | 235 o | porte ouverte, 2,7 m à l'intérieur |
| 5. Inventaire ouvert et fermé ×6 | 11,3 ms | 12,4 ms | 1,5 Ko | 6 ouvertures |
| 6. Vingt coiffures | 10,9 ms | 12,0 ms | 890 o | dernière affichée |
| 7. Vingt teintures | 11,6 ms | 13,1 ms | 933 o | dernière affichée |
| 8. Écharpe équipée et retirée ×10 | 11,2 ms | 12,3 ms | 6,2 Ko | écharpe portée à la fin |
| 9. Dialogue ouvert et fermé ×3 | 11,3 ms | 15,4 ms | 267 o | 3/3, Elwen reprend sa ronde |
| 10. Quête complète | 5,6 ms | 11,8 ms | 543 o | terminée, une écharpe |
| 11. Elwen et le Lumelin ensemble | 8,9 ms | 9,3 ms | 25 o | — |

Défaut trouvé et corrigé par cette mesure : la première ouverture de l'inventaire figeait une image pendant
**491 ms** (construction du personnage du miroir). Il est maintenant préparé au chargement : 21 ms au pire.

### Pires images et pics

- Dans presque chaque mesure, la pire image est la **première** (20 à 27 ms) : c'est le passage du rendu vers la
  texture de mesure, un artefact du banc. Isolée, elle ne déplace ni la médiane ni le 95ᵉ centile, mais fixe souvent
  la colonne `max_ms`.
- **Images au-delà de 50 ms : 0, 8, 1 et 0** sur les 23 mesures des séries 7 à 10 (jusqu'à 205 ms). Le seul pic survenu après l'ajout
  des compteurs (série 9, 81 ms, 39ᵉ image) n'est ni la première image ni un passage du ramasse-miettes.
  **Cause non déterminée** : les pics de la phase 01 subsistent, de façon intermittente.
  Prochaine étape : le profileur Unity branché sur la build pendant une série qui en produit.

### Vérifications

| Point | Résultat |
|---|---|
| Objets, matériaux, maillages créés et restés en vie après chaque scénario | 0 dans chacune des 92 mesures des quatre séries |
| Personnages présents (joueur, Elwen, miroir) | toujours 3 : aucun aperçu en fuite |
| Allocation au repos | 25 à 63 octets par image, banc compris |
| Allocation pendant un changement d'apparence ou d'équipement | 0,9 à 6,2 Ko par image, seulement pendant ces actions |
| Recherche de chemin | aucune recherche non bornée : destinations tirées dans un territoire fini (`LumelinTransitionsStayBounded`) |
| Mémoire utilisée | 415 à 632 Mo, contre 343 à 499 Mo en phase 01. Hausse non analysée en détail ; hypothèse : les deux corps et toutes les pièces de tenue sont chargés pour le joueur, Elwen et le miroir. |

Non mesuré séparément : le coût de l'IK des pieds, de l'évaluation des animations et de la collision caméra pris un
à un, ainsi que le temps GPU isolé du temps processeur. Il faudrait le profileur Unity branché sur la build.

## Phase 01 (référence)

Build de développement, Apple M5, 16 Go, rendu 1920×1080.

Méthode : `Aetherforge.app --args -benchmark <dossier>`. Pour chaque vue, 2,5 s de stabilisation puis 4 s de mesure, en attendant la fin du travail GPU à chaque image. Processeur et GPU s'additionnent donc : c'est une borne haute du temps d'une image.

| Qualité | Vue | Médiane | 95ᵉ centile | Draw calls | Triangles |
|---|---|---|---|---|---|
| Basse | Arrivée | 7,6 ms | 9,0 ms | 2612 | 4,9 M |
| Basse | Place | 6,0 ms | 6,7 ms | 2688 | 5,6 M |
| Basse | Forêt | 5,0 ms | 5,8 ms | 574 | 3,6 M |
| Basse | Point de vue | 6,7 ms | 8,7 ms | 2848 | 5,7 M |
| Moyenne | Arrivée | 11,9 ms | 12,5 ms | 6805 | 15,7 M |
| Moyenne | Place | 10,0 ms | 10,8 ms | 5425 | 14,3 M |
| Moyenne | Forêt | 7,6 ms | 8,2 ms | 1057 | 7,9 M |
| Moyenne | Point de vue | 12,6 ms | 14,1 ms | 6788 | 16,9 M |
| Haute | Arrivée | 14,4 ms | 15,6 ms | 9487 | 21,4 M |
| Haute | Place | 11,4 ms | 12,3 ms | 6763 | 18,0 M |
| Haute | Forêt | 8,0 ms | 9,2 ms | 1251 | 8,3 M |
| Haute | Point de vue | 15,3 ms | 17,2 ms | 9647 | 24,6 M |

- Mémoire utilisée : 343 à 499 Mo. Allocations : 21 à 64 octets par image, banc de mesure compris.
- **Pics isolés de 55 à 190 ms** sur 6 des 12 mesures. Cause non déterminée ; à étudier au profileur.
- Après cette mesure, la densité d'herbe sur les pentes a été réduite ; les chiffres n'ont pas été refaits.
- La première mesure, faite fenêtre masquée (images noires), a été écartée.

Limites : mesuré sur cette seule machine. Le nombre de draw calls et de triangles en qualité Haute sera lourd pour un PC modeste ; prochaine optimisation utile : de vrais niveaux de détail pour les arbres et des maisons fusionnées.

## Phase 2.8 — matériaux scannés, ciel physique, végétation, eau

Build de développement, Apple M5, 16 Go, 1920×1080, même protocole `-benchmark` que la 2.7. Données : `Performance/phase028_graphismes.csv` et `phase028_graphismes_images_lentes.csv`. Référence 2.7 : `phase027_final.csv`.

| Qualité | Vue | Médiane 2.7 | Médiane 2.8 | P95 2.7 | P95 2.8 |
|---|---|---|---|---|---|
| Basse | Arrivée | 10,30 | 8,64 | 13,37 | 9,86 |
| Basse | Point de vue | 9,81 | 6,65 | 10,59 | 9,65 |
| Moyenne | Arrivée | 13,92 | 10,30 | 14,58 | 10,86 |
| Moyenne | Point de vue | 13,56 | 10,04 | 14,15 | 11,00 |
| Élevée | Arrivée | 15,67 | 12,91 | 16,40 | 13,57 |
| Élevée | Place | 11,86 | 10,41 | 12,56 | 11,21 |
| Élevée | Forêt | 6,39 | 8,62 | 6,70 | 9,99 |
| Élevée | Point de vue | 16,11 | 13,85 | 17,14 | 15,01 |
| Élevée | Parcours du village | 11,38 | 9,80 | 14,93 | 14,00 |

- **Pire P95 sur les 28 scénarios : 15,01 ms** (17,14 ms en 2.7), sous le budget de 16,67 ms à 60 FPS. La forêt coûte plus cher (+2,2 ms de médiane en Élevée) : les sapins scannés ont plus de cartes que les sapins Quaternius. Les vues larges coûtent moins, car les cartes remplacent des maillages plus lourds.
- **Pire image : 72,2 ms** (376,77 ms en 2.7). 5 images dépassent 50 ms. Toutes sont la **première image mesurée** des trois premiers scénarios en qualité Moyenne et Élevée, juste après un changement de qualité. Hypothèse non vérifiée au profileur : envoi au GPU des textures 2K et des variantes de shaders du nouveau profil. Pas un pic de jeu courant.
- **Mémoire : 525 à 972 Mo** (446 à 680 Mo en 2.7). Hausse due aux scans 2K (3 cartes par matériau). Piste si nécessaire : limiter les mips en qualité Basse.
- Non mesuré : session continue de 30 minutes, profileur GPU image par image, Windows.

### Mesure finale 2.8 (après l'eau réfractive)

Données : `Performance/phase028_final.csv` et `phase028_final_images_lentes.csv`. Même build, même protocole.

- **Pire P95 : 14,76 ms** sur les 28 scénarios. En Élevée : arrivée 13,87, place 14,64, forêt 10,53, point de vue 14,76, parcours du village 13,79. La copie opaque utilisée par l'eau ne dégrade pas le P95.
- **4 images d'environ 500 ms** : place en Basse et en Élevée, vingt coiffures, vingt teintures. Sur ces images, le thread principal mesure 7 à 14 ms, le processeur 7 à 14 ms, le GPU 3 à 8 ms, et aucun GC n'a tourné. Le temps perdu se trouve donc **hors du travail du jeu**. C'est la même signature que le pic de 376,77 ms de la 2.7 (thread principal 8,2 ms, GPU 4,6 ms). Le premier passage 2.8 n'en montrait aucune. Cause non identifiée : attente de présentation macOS ou machine occupée sont des hypothèses non vérifiées. Il faut Instruments (Metal System Trace) pour trancher.
- Mémoire : 589 à 1132 Mo.
