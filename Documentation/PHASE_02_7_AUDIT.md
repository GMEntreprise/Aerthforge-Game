# AETHERFORGE — audit initial de phase 2.7

Point de départ `73d07c5`, branche `phase-02`, répertoire de travail propre. Le projet utilise Unity 6000.7.0f1, URP 17.7, Cinemachine 6.7 et Input System 6.7. La compétence game-development est absente de cette installation. La référence jointe guide le relief de la maçonnerie, l’épaisseur du passage, l’ancrage des silhouettes et la transition entre ombre et lumière. Les captures déjà rendues de la phase 2.6 fournissent la référence interne, notamment la place de Béthel et la pêche au pont.

| Système | Autorité existante | Constat initial |
|---|---|---|
| Scène et terrain | SetupMenu, WorldBuilder, TerrainBuilder, ValleyLayout, GameplayBuilder | Brumeval est générée. Les changements doivent survivre à la régénération. |
| Rendu | MaterialLibrary, URP, shaders de végétation et d’eau, WorldAtmosphere | La végétation et les silhouettes lointaines demandent des modifications de contenu. La porte fortifiée demande une géométrie originale. |
| Personnage et caméra | PlayerMotor, PlayerAnimationController, BodyPlacement, Cinemachine | Le moteur porte le déplacement. Le corps est modulaire et utilise l’IK humanoïde. |
| Pêche | FishingSession, FishingController, FishingBuilder, FishingView | La capture 35 montre la ligne claire, le personnage penché et quatre zones d’interface simultanées. La canne impose deux objectifs IK depuis LateUpdate avec des cotes fixes communes aux morphologies. La ligne est un segment droit. |
| Monde et sauvegarde | GameState, WorldClock, WeatherState, SaveVault | Horloge et météo existantes. La version 3 précède cette phase. |
| Interactions | PlayerInteractor, Door, Seat, système de transport, WaterSpot | La phase 2.6 conserve l’ouverture des portes, l’assise, le déplacement d’objets et les points pour boire. |
| Localisation et audio | TextTable, GameTexts, WorldContent, SoundBank, mixeur | FR/EN/ES, effets originaux de pêche et ambiance de pluie. |
| Carte et population | MapBaker, registre des lieux, GameAssets, VillageLife | Carte et repères existants. L’extension urbaine doit enrichir ces systèmes. |

## Résultats de référence

Les suites de référence ont donné 191/191 EditMode et 86/86 PlayMode actifs. Les 12 scénarios de capture explicites sont ignorés par le lancement général. Le domaine compte 181 tests réussis.

La comparaison de pêche utilise la capture 35 du pont au même cadrage et à 17 h 30. Le test rouge montre le tutoriel « Premiers pas » pendant l’attente. Le code confirme que le tutoriel dépendait du mode général d’exploration, dans lequel la pêche se déroule. La position et l’orientation fixes de la canne étaient calculées après la passe IK, puis reportées sur les deux mains. Le modèle avait déjà un repère de scion et un repère d’eau. L’ancien matériau de la ligne était presque blanc et le fil n’avait que deux points.

La capture sud fournit une vue de référence pour une entrée neuve. La place sert de contrôle afin de voir l’effet de la palette de végétation sur les volumes existants.

## Priorités de vérification

1. Rejouer la pêche au pont avec les commandes du jeu. Mesurer l’axe du torse, les appuis, les prises de main et la superposition du HUD.
2. Capturer les mêmes vues avant et après. Le pont, la place et la future entrée sont les points de comparaison.
3. Rejouer les scénarios standalone à 1920 × 1080. Les pics historiques entre 50 et 205 ms restent sans cause confirmée.
4. Étendre l’exploration après validation du premier lot de pêche et de rendu.
