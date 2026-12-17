using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>The finger muscles of the realistic Aubin as sculpted (bind pose), under the T-pose calibration.</summary>
    internal static class HandRestProbe
    {
        public static float[] Muscles(out string[] names)
        {
            var model = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(AubinBuilder.TripoModel));
            try
            {
                Avatar avatar = AssetDatabase.LoadAllAssetsAtPath(AubinBuilder.TripoModel).OfType<Avatar>().First();
                var handler = new HumanPoseHandler(avatar, model.transform);
                var pose = new HumanPose();
                handler.GetHumanPose(ref pose);
                names = HumanTrait.MuscleName;
                return pose.muscles;
            }
            finally { Object.DestroyImmediate(model); }
        }

        public static void Report()
        {
            float[] values = Muscles(out string[] names);
            for (int i = 0; i < values.Length; i++)
                if (names[i].Contains("Thumb") || names[i].Contains("Index") || names[i].Contains("Middle") || names[i].Contains("Ring") || names[i].Contains("Little")) Debug.Log("HANDREST " + names[i] + " = " + values[i].ToString("F2"));
        }
    }
}
