# Performances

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
