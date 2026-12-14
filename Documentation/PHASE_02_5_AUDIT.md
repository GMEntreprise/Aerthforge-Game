# Brumeval — audit initial de phase 2.5

État de travail du 13 décembre 2026, Unity 6000.7.0f1. La baseline a tourné sur les scènes présentes sur disque, avec les modifications locales de phase 2.

| Suite | Résultat observé |
|---|---|
| Domaine (.NET 11) | 117 réussis |
| Unity EditMode | 127 réussis |
| Unity PlayMode | 60 réussis, 6 outils explicites ignorés |

Les résultats Unity sont conservés dans TestResults/Phase025BaselineEdit.xml et Phase025BaselinePlay.xml.

## Construction du monde

SetupMenu.CreateScene reconstruit Brumeval via WorldBuilder et GameplayBuilder, puis le titre via TitleBuilder. WorldBuilder.Houses décrit cinq bâtiments. ArtisanWorkshop reçoit une coque traversable, du mobilier et une porte. Inn, WeaverHouse, MillerHouse et GateHouse reçoivent chacun un collider plein. Trois bancs extérieurs et une chaise sont placés comme accessoires. La boîte d'un accessoire est ajustée au premier MeshFilter. Le franchissement involontaire par la capsule demande une reproduction en jeu.

## Personnage et habitants

CharacterView applique le profil modulaire. BodyPlacement gère les appuis et SpringChains les accessoires. La phase 2 documente six visages, neuf choix de coiffure, quatorze teints, dix couleurs d'iris et deux coupes de bottes. L'éditeur d'apparence et son historique existent déjà. Elwen possède une ronde et un dialogue de quête. GroundWalker effectue des sondes locales. Un trajet entre les maisons demande encore une validation de navigation. Les textes générés sont en français et anglais. Les interactions d'assise, de transport physique et de boisson restent à réaliser. L'inventaire et le profil doivent conserver leurs autorités actuelles.

## Interactions à éprouver

PlayerInteractor utilise déjà un tampon de 24 colliders, une vérification de visibilité et un bonus de stabilité pour la cible courante. Pendant une action longue, Continue lit FocusPoint sans vérifier que le composant est encore actif. L'ouverture d'un panneau coupe les entrées de jeu, mais Continue poursuit son compte à rebours. Reproduire ces deux cas avec la récolte réelle avant de modifier le cycle commun.

## Performance et preuves visuelles

Les séries 7 à 10 de Documentation/Performance montrent des images isolées atteignant 205 ms. Le banc préchauffe les vues avant mesure. Ces données ne permettent pas d'attribuer le pic au GC, au rendu ou au système. Conserver les captures et les films de VisualQA/Phase02 comme références et mesurer le standalone avant d'augmenter la population. Les mains, les transitions assises, les appuis et la caméra intérieure nécessitent une revue en mouvement.

## Reprise du travail (14 décembre 2026)

Baseline mesurée avant toute modification de cette reprise : domaine 118, EditMode 128, PlayMode 64 réussis, **2
échecs** (porte de l'auberge masquée par un habitant ; salutation restée en français), 7 outils ignorés.

| Constat | Gravité | Suite donnée |
|---|---|---|
| Salutations décidées dans un composant Unity, sans test, langue lue dans le réglage « anglais » | P1 | `GreetingDirector` au domaine, testé ; réglage renommé `Language` sans changer sa clé |
| Textes espagnols écrits par un second chemin, à côté de la source unique | P1 | réunis dans `GameTexts` + `SpanishTexts`, couverture validée |
| Places réservées par `Transform`, non partagées avec le domaine | P1 | `Reservations` par identifiant stable |
| Habitants : promenade aller-retour fixe, aucune journée, aucune réservation | P1 | `ResidentRoutine` testée |
| Volume des voix appliqué à la main, pas de groupe Voix dans le mixeur | P2 | groupe Voices ajouté |
| Pics historiques de 50 à 205 ms | P2 | enquête au profileur, non reproduits (voir `PERFORMANCE.md`) |
| Mobilier : pas de franchissement involontaire reproduit (marche 0,30 m < sièges 0,48 m) | — | test ajouté |
