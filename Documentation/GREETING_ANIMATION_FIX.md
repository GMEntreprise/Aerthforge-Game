# Correction du salut (phase 2.8.3)

## Symptôme

Sur la capture fournie, le bras droit est tordu pendant le salut : poignet cassé vers l'arrière, doigts mal orientés.

## Reproduction et cause

- Test `GreetingTests.TheWaveRaisesAnOpenHandWithoutBreakingTheWrist`. Il mesure l'angle entre l'avant-bras (coude → poignet) et la main (poignet → base du majeur). Il valait **118°** avec l'ancien code.
- La cause était dans `PlayerAnimationController.UpdateWave`. Le salut du joueur n'était pas une animation : la main était tirée par IK vers un point au-dessus de l'épaule, avec une **rotation imposée en dur** (`LookRotation(body.forward, up) * Euler(0, 0, -10)`) qui ne correspond pas au repère d'une main humanoïde.
- Pour les habitants, l'état `Greet` jouait le clip Quaternius `Yes`, qui n'est pas un salut.

## Correction

- Le salut est désormais une vraie animation, Mixamo `Waving_2`, jouée sur le calque « Arms », masqué au bras droit : les jambes continuent de marcher. Le joueur, Elwen et les habitants partagent le même déclencheur `Greet`.
- La rotation de main codée en dur et le salut procédural sont supprimés. L'ancien état `Greet` du calque de base est retiré par l'étape idempotente `ContentSetup.AddGreetingWave`, qui met à jour le contrôleur existant sans changer son GUID.

## Validation

- Le clip source, mesuré dans Blender sur son propre squelette, plie le poignet jusqu'à **65°** : c'est la main qui s'agite. En jeu, le pire angle est **71°**. Le test exige de rester à moins de 10° du mouvement capturé.
- `WavingWhileWalkingKeepsTheLegsWalkingAndGivesTheArmBack` : la vitesse reste supérieure à 1 m/s pendant le salut, et le bras retombe à plus de 35 cm sous l'épaule après le geste.
- Captures de face, de profil et de dos : `VisualQA/Phase0283/salut_*.png`.
- Les tests du village passent toujours (14/14), y compris la réponse d'un habitant au salut.
