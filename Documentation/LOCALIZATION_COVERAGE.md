# Couverture des langues

| Langue | Textes | Source |
|---|---|---|
| Français | 524 | `GameTexts`, `CharacterContent` |
| Anglais | 524 | idem |
| Espagnol | 524 | `SpanishTexts` (lignes existantes), `GameTexts.Village` (lignes nouvelles) |

Le validateur de contenu échoue si une ligne française n'a pas sa traduction anglaise et espagnole : aucune ne retombe
silencieusement sur une autre langue. Choix de la langue dans Général ; au premier lancement, la langue du système
(français, anglais ou espagnol) est proposée. La préférence est stockée sous sa clé d'origine (`settings.English`),
donc un choix fait avant l'espagnol est conservé.

## Voix

Catalogue `Settings/Audio/Voices.asset` prêt (habitant × langue × clé). **0 enregistrement** : aucune voix
enregistrée ni sous licence commerciale disponible. Sans enregistrement, le sous-titre et le geste restent, et aucune
autre langue n'est jouée à la place.


## Phase 02.6

Toutes les nouvelles clés existent en français, anglais et espagnol (vérifié par `ConfigurationTests.ContentIsValid`, qui refuse toute clé manquante) : lieux et régions, météo, HUD (jour, objectif, repère, découverte), carte (filtres, légende, boutons), tutoriels (10), réglages (tutoriels, interface en jeu, minicarte, fond des sous-titres, pêche assistée), pêche (invites, jauge, messages), 7 poissons et la canne (noms et descriptions), conversation d'habitant (questions et réponses), journal (« Suivre l'objectif »), noms des touches non réaffectables (souris, molette, sticks).

Limite connue : un sous-titre déjà affiché garde sa langue jusqu'à sa disparition (3,6 s) si la langue change pendant ce temps.
