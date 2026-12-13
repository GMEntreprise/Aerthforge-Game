# Rapport de tests — 13 décembre 2026

Unity 6000.7.0f1, macOS, Apple M5.

| Suite | Résultat |
|---|---|
| Domaine (`dotnet test`) | **PASS** 36/36 |
| EditMode (les 36 ci-dessus + 3 contrôles de configuration) | **PASS** 39/39 |
| PlayMode (scène réelle, clavier, souris et manette simulés) | **PASS** 24/24 |
| Validateurs Project, Scene, Content | **PASS** |
| Double génération : 4473 objets et 1362 fichiers, identiques | **PASS** |
| Build macOS de développement et finale | **PASS**, 0 erreur, 2 avertissements identiques (directive `DEVELOPMENT_BUILD` dépréciée) |
| Lancement de la build finale pendant 12 s, sans erreur dans le journal | **PASS** |

La suite PlayMode contient un 25ᵉ élément, l'outil de captures, ignoré sauf appel explicite.

## Non vérifié

| Point | Statut |
|---|---|
| Partie complète jouée à la main | **NOT RUN** |
| Écoute des sons et de la musique (générés et branchés ; niveaux mesurés sur 5 fichiers) | **NOT RUN** |
| Manette physique | **NOT RUN** |
| Clavier AZERTY physique (affichage « ZQSD » prévu) | **NOT RUN** |
| Interface en anglais (textes présents, contrôle des clés seulement) | **NOT RUN** |
| Build Windows | **BLOCKED** : module Windows non installé dans Unity Hub |

## Défauts trouvés par les tests et les captures, corrigés

- Collisions des poteaux de la forge 100 fois trop grandes, qui recouvraient le village ; un validateur refuse maintenant toute collision démesurée.
- Pont infranchissable (conséquence du point précédent) et première marche de 39 cm.
- Caméra collée au joueur par les petits objets ; feuillage masquant la vue en forêt.
- Cristal caché derrière un pilier ; invite recouvrant le personnage.
- Héros orienté à l'envers.

## Contrôle visuel

Images dans `VisualQA/`, examinées en planches réduites ; `12c` (16:10) et `15` (qualité haute) n'ont pas été regardées individuellement. Elles sont rendues dans l'éditeur ; leur fidélité à la build a été confirmée sur la vue d'arrivée.
