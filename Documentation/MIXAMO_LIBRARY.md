# Bibliothèque Mixamo (phase 2.8.3)

## Où et quoi

- **Hors du projet**, dans `~/Documents/AetherforgeAssets/Mixamo` : le catalogue (`metadata.csv`, 2 446 entrées ; `animation_motion_prompts.json` ; `animation_motion_frames.json` ; `characters.csv` ; `README.md`) et **57 clips sélectionnés** (34 Mo), avec leurs empreintes dans `selection.sha256`.
- Rien d'autre n'a été téléchargé. Le dépôt complet fait 22,4 Go et **le disque n'avait que 5,9 Go libres**.
- Source : miroir communautaire https://huggingface.co/datasets/Ayamkeren/Mixamo-Animations-Characters, dossier `animation_motion/`, téléchargé par URL directe. Aucun script du dépôt n'a été exécuté.

## Dans le projet

`Content/ThirdParty/Mixamo/Animations/` contient seulement les clips réellement utilisés ou préparés. Leur provenance est dans `Content/ThirdParty/Mixamo/MANIFEST.json` : nom Mixamo, `motion_id`, SHA-256.

| Clip | Usage | État |
|---|---|---|
| `Waving_2` | Salut du joueur et des habitants (calque Arms) | Intégré, testé |
| `Waving_Gesture` | Variante courte, comparée | Non utilisée (trop brève : 0,3 s main levée) |
| `Fishing_Cast`, `Fishing_Idle` | Lancer et attente de pêche | Importés, pas encore branchés. La pose 2.7 passe les nouveaux tests de prise et de poignet. |

## Droits

- Statut : **REQUIRES_VERIFICATION**.
- Adobe autorise l'usage commercial des animations Mixamo dans les jeux pour le détenteur d'un Adobe ID. La redistribution par le miroir communautaire n'est pas couverte par ces conditions.
- **Avant une sortie commerciale**, il faut retélécharger chaque clip du manifeste depuis le compte Mixamo du studio, en cherchant le même nom et le même `motion_id`, puis remplacer le fichier au même chemin. Le GUID Unity et les références restent alors intacts. Passer ensuite le statut à `AUTHORISED`.
- Ne jamais publier ces FBX dans un dépôt public. Le dépôt actuel n'a pas de dépôt distant.

## Candidats repérés dans le catalogue (téléchargés, hors projet)

| Action | Candidats |
|---|---|
| Repos | Breathing_Idle, Happy_Idle, Neutral_Idle, Standing_Idle, Idle |
| Démarche, départ, arrêt | Walking, Walking_2, Standard_Walk, Start_Walking, Run_To_Stop, Jogging, Running |
| Pêche | Fishing_Cast, Fishing_Idle |
| Nage | Swimming, Treading_Water, Swimming_To_Edge |
| Portes | Open_Door_Outwards, Opening_Door_Inwards |
| Boire | Drinking, Drinking_Fountain |
| Gestes | Praying, Kneeling_Down, Kneeling_Idle, Quick_Formal_Bow, Thankful, Clapping, Standing_Clap, Pointing, Pointing_Gesture, Head_Nod_Yes, Shaking_Head_No, Arm_Stretching, Looking_Around, Calling |
| Récolte, portage | Pick_Fruit, Pull_Plant, Picking_Up, Pick_Up_Item, Carrying |
| Escalade, franchissement | Climbing, Braced_Hang, Vault_Over_Box, Stand_To_Roll, Sprinting_Forward_Roll |
| Assis | Sitting, Sitting_Idle, Stand_To_Sit, Sit_To_Stand |
| Actions à mains nues | Push, Kick_Soccerball, Body_Jab_Cross, Cross_Punch, Combo_Punch |
