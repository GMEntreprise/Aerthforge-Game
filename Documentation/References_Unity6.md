# Références Unity 6 pour les phases 1.4 à 1.7

Les phases UE 1.4 à 1.7 (documents sur le Bureau) sont reprises dans Unity à partir du 17/12/2026. Pour chaque besoin, voici le système Unity à utiliser et sa documentation officielle. Prendre toujours la page qui correspond à la version de l'éditeur (6000.7).

| Besoin (phase) | Système Unity | Documentation |
|---|---|---|
| Comportements des habitants, du cheval, du serveur (1.7E, 1.7D, 1.7F) | Package **Behavior** (arbres de comportement en graphe, sous-graphes, débogage en jeu) | [Behavior — Unity 6.7](https://docs.unity.com/en-us/engine/6000.7/manual/packages-list/packages-all/pack-safe/com-unity-behavior.md) · [Behavior — Unity 6.2](https://docs.unity3d.com/6000.2/Documentation/Manual/com.unity.behavior.html) |
| Trajets, évitement entre piétons, cavaliers et charrettes, portes et portail (1.7E, 1.6B) | **AI Navigation** (NavMesh, NavMeshAgent, NavMeshObstacle, liens) | [AI Navigation — Unity 6](https://docs.unity3d.com/6000.0/Documentation/Manual/com.unity.ai.navigation.html) · [manuel du package 2.0](https://docs.unity3d.com/Packages/com.unity.ai.navigation@2.0/manual) · [NavMeshAgent](https://docs.unity3d.com/ScriptReference/NavMeshAgent.html) |
| Mains sur la jarre, la canne, les rênes, la selle (1.6D, 1.7D) | **Animation Rigging** — Two Bone IK (cible de main + indice de coude) | [Two Bone IK 1.2](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.2/manual/constraints/TwoBoneIKConstraint.html) · [API TwoBoneIKConstraint](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.3/api/UnityEngine.Animations.Rigging.TwoBoneIKConstraint.html) |
| Lumière, jour et nuit, lanternes (1.6G, 1.4) | **URP** : limites de lumières, Adaptive Probe Volumes, éclairage personnalisé | [Éclairage en URP — 6.7](https://docs.unity.com/en-us/engine/6000.7/manual/lighting-overview/lighting.md) · [Guide URP avancé (Unity 6)](https://unity.com/vn/resources/introduction-to-urp-advanced-creators-unity-6) |
| Performances, mesurer avant d'optimiser (1.7H) | **Profiler** (marqueurs MainLightShadow, AdditionalLightsShadow) et **Frame Debugger** | [Analyser un projet URP](https://docs.unity3d.com/Manual/urp/analyze-your-project.html) · [Frame Debugger](https://docs.unity3d.com/6/Documentation/Manual/FrameDebugger.html) · [Optimisation graphique](https://unity.com/how-to/performance-optimization-high-end-graphics) |

Notes :
- Ombres des lumières additionnelles (lanternes) : premier poste à mesurer de nuit dans le Profiler (AdditionalLightsShadow).
- Beaucoup d'habitants : baisser la qualité d'évitement des agents lointains plutôt que celle des contacts proches.
- Pour les mains, la cible porte aussi la rotation : régler le poids de rotation de la cible, en plus de celui de la position.
