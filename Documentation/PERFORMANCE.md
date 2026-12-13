# Performances — 13 décembre 2026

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
