# Personnalisation et présence du personnage

Le créateur, le miroir de l'atelier et l'onglet Personnage partagent le même aperçu et la même apparence
(`AppearanceEditor`, `CharacterView`). Changer d'apparence ne touche ni l'inventaire, ni les quêtes, ni la position.

## Options

| Catégorie | Options | Source |
|---|---|---|
| Corps | 2 carrures, taille, corpulence | Quaternius CC0 + morphologie |
| Visage | 6 formes + 6 réglages −1…+1 : mâchoire, menton, pommettes, largeur et longueur du nez, lèvres | formes sculptées (`build_characters.py`) |
| Sourcils | naturels, épais, fins, **arqués**, **droits** | formes sculptées |
| Barbe | aucune, courte, **bouc**, **moustache**, **barbe naissante** | découpées dans la barbe sous licence |
| Teint, marques | 14 teints, 5 marques | textures neutralisées + masques |
| Cheveux | 9 coiffures, 12 couleurs | Quaternius + dérivés |
| Yeux | 10 iris | masque d'iris |
| Haut, bas, bottes | 2 coupes chacun, 11 teintures, 8 cuirs | Quaternius |
| Gants | gants de l'artisan, **mitaines**, **brassards**, aucun | découpés dans les gants sous licence |
| Écharpe, coiffe, sac | 2 écharpes, capuche, sacoche | originaux |

Non disponibles : nouvelles coupes de bottes, capes, colliers, boucles d'oreille, maquillage (aucun asset adapté).
Taille et orientation des yeux : impossibles proprement (yeux non déformables, pas d'os oculaires).

## Présence

- **Mains** : deux calques limités aux doigts (main détendue ↔ prise, un par main), pilotés par `GripLeft/GripRight`.
- **Respiration** : calque additif sur le torse et les épaules, cycle de 4,2 s.
- **Clignement et expressions** (`CharacterFace`) : formes Blink, Smile, Surprise, Curious ajoutées par-dessus le visage
  choisi ; clignement toutes les 2,5 à 6 s ; sourire en saluant ou en parlant ; inactif hors écran.
- **Regard** : la tête suit ce qui intéresse le personnage (objet proche, siège avant de s'asseoir, eau en buvant,
  habitant qui parle) ; pour boire, le buste suit aussi.
- **IK** : pieds (phase 02), mains sur les objets portés, l'eau, la bouche ; salut de la main.
