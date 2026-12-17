# Phase 1.4 dans Unity — une journée à Béthel

| Lot | Réalisé | Tests | Preuves |
|---|---|---|---|
| 1.4A | Manifeste des 467 sources 3D (`Documentation/Assets`), convertisseur Tripo idempotent | — | `MANIFESTE_3D.csv` |
| 1.4B Fontaine | Fontaine Tripo à la place de l'ancienne, même nom et mêmes identifiants, eau, chutes, points pour boire, deux bancs (la margelle à 0,98 m ne permet pas de s'asseoir) | `FountainTests` (5) | `VisualQA/Phase14/Avant`, `Apres` |
| 1.4C | `ActionLedger` (réservation, contact unique, annulation, expiration), branches au gué livrées à l'auberge une seule fois, frapper à une porte (`DoorCalls`), règles de vie privée et de fenêtres | `LifeActionTests`, `FirewoodTests`, `HomeTests`, `FirewoodPlayTests`, `VillageTests` | — |
| 1.4D Auberge | Service complet entre PNJ (Caleb, Ruth, trois voyageurs), commande unique, paiement unique, reprise après chargement ; même logique pour un étal | `ServiceTests` (13), `InnServiceTests` (2) | `Phase14/Apres/06`, `07` |
| 1.4E Sons | Cloches du beffroi (7 h, 12 h, 19 h, sans rafale ni doublon), musicien du soir (morceaux originaux synthétisés), conversations entre habitants | `SoundscapeTests`, `TownSoundsTests` | — |
| 1.4F Pluie | Abris réels (porte sud, salle de l'auberge), humidité par vêtement, empreintes | `RainTests`, `RainLifeTests` | — |

Non fait : volets animés et réaction de vie privée en jeu (règles prêtes), gourde, marché et convois (1.4G), voix enregistrées (texte seulement : prises à enregistrer pour chaque clé `life.talk.*`, `inn.*`, `npc.*`).
