using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>Lists the solid footprint of the village (colliders near the square), for planning walks and the map.</summary>
    internal static class LayoutDump
    {
        public static void Run()
        {
            EditorSceneManager.OpenScene(Paths.Scene);
            var text = new StringBuilder();
            foreach (Collider c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude).Where(c => !c.isTrigger && !(c is TerrainCollider)))
            {
                Bounds b = c.bounds;
                if (Mathf.Abs(b.center.x) > 30f || b.center.z < -30f || b.center.z > 30f) continue;
                text.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0,-28} x {1,6:0.0}..{2,6:0.0}  z {3,6:0.0}..{4,6:0.0}  top {5:0.0}  layer {6}",
                    c.transform.parent ? c.transform.parent.name + "/" + c.name : c.name, b.min.x, b.max.x, b.min.z, b.max.z, b.max.y, c.gameObject.layer));
            }
            Terrain terrain = Terrain.activeTerrain;
            foreach (float x in new[] { -20f, -14f, -9f, -4f, 13f, 19f })
            {
                text.Append(string.Format(CultureInfo.InvariantCulture, "STREAM x {0} centre z {1:0.0}:", x, ValleyLayout.StreamZ(x)));
                for (float d = 0f; d <= 6f; d += 0.5f)
                {
                    float z = ValleyLayout.StreamZ(x) - d;
                    text.Append(string.Format(CultureInfo.InvariantCulture, " {0:0.0}:{1:0.00}", d, terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y));
                }
                text.AppendLine();
            }
            File.WriteAllText(System.Environment.GetEnvironmentVariable("DUMP"), text.ToString());
        }
    }
}
