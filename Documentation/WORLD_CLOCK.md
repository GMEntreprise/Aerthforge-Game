# Horloge du monde (Phase 02.6)

- Domaine : `Domain/World/WorldClock.cs` (pur C#, testé).
- **Depuis la phase 2.8, le monde suit l'heure locale du Mac** : il fait nuit à Béthel quand il fait nuit chez le joueur (`WorldClock.RealTime`, branché par `GameContext`). L'heure enregistrée est remplacée au chargement par l'heure réelle ; le jour de jeu est conservé et avance à minuit. Tests : `AClockOnRealTime…` (domaine) et `OnRealTimeTheValleyShowsTheHourOfThePlayersClock` (PlayMode).
- Les tests et les captures isolés (`GameContext.Isolate`) gardent l'ancien cycle accéléré (0,6 minute de jeu par seconde réelle) pour rester déterministes.
- En cycle accéléré, l'horloge suit `Time.deltaTime` : elle s'arrête dans le menu pause et les réglages (`Time.timeScale = 0`, test `TimePassesWhileExploringAndStopsInThePauseMenu`) ; elle **continue** pendant la carte, le livre et les dialogues, comme le reste du monde (choix de la phase 02, conservé).
- Périodes : Nuit / Aube / Jour / Crépuscule ; élévation du soleil `70·sin(2π(h−6)/24)`.
- Météo : `Domain/World/Weather.cs`, chaîne de Markov (la pluie ne vient qu'après les nuages), sorts de 4 à 10 min, fondu de 25 s.
- Sauvegarde v3 : jour, minute, météo (migration 2→3 testée ; une sauvegarde v1/v2 démarre à 8 h, temps clair).
- Habitants : de 21 h à 6 h ils rentrent chez eux **hors de la vue du joueur** (sauf Elian, le veilleur) et ressortent au matin, toujours hors de vue. Un habitant assis garde son banc (il ne libère pas une place qu'il occupe visiblement).
- HUD : « Jour 1 · 08:42 » sous le nom du lieu ; traduit (Day / Día).
