using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Aetherforge.Tests
{
    /// <summary>
    /// 3.1A and V02: measures Béthel as it is: walking distances on the town's NavMesh between the gates, the fountain
    /// and the services, at 1.5 m/s and at Aubin's walk; buildings, enterable rooms, floors reachable, residents.
    /// Writes Documentation/Unity_3_1/mesures_{AETHERFORGE_SURVEY_LABEL}.csv. A measurement, not a verdict.
    /// </summary>
    [Explicit]
    public sealed class BethelSurvey : BrumevalSession
    {
        private static readonly (string id, Vector2 at)[] Points =
        {
            ("porte.sud", new Vector2(-0.75f, -16.5f)), ("fontaine", new Vector2(0f, -3.6f)), ("auberge", new Vector2(-11.5f, 2.6f)),
            ("atelier", new Vector2(11.6f, 1.4f)), ("pont", new Vector2(4f, 21.5f)), ("ecurie", new Vector2(-7.5f, -12f)),
            ("porte.nord", new Vector2(5.4f, 31.5f)), ("porte.ouest", new Vector2(-31.5f, -11.5f)), ("moulin", new Vector2(14.5f, 14.5f))
        };

        [UnityTest, Timeout(300000)]
        public IEnumerator Measure()
        {
            string label = System.Environment.GetEnvironmentVariable("AETHERFORGE_SURVEY_LABEL") ?? "avant";
            var csv = new StringBuilder("de,vers,chemin_m,ligne_droite_m,marche_1_5_ms_s,marche_aubin_s,complet\n");
            float aubin = new Domain.Movement.MovementSettings().WalkSpeed;
            for (int i = 0; i < Points.Length; i++)
                for (int j = i + 1; j < Points.Length; j++)
                {
                    Vector3 a = Ground(Points[i].at), b = Ground(Points[j].at);
                    var path = new NavMeshPath();
                    bool found = NavMesh.SamplePosition(a, out NavMeshHit ha, 3f, NavMesh.AllAreas) && NavMesh.SamplePosition(b, out NavMeshHit hb, 3f, NavMesh.AllAreas)
                        && NavMesh.CalculatePath(ha.position, hb.position, NavMesh.AllAreas, path);
                    float length = 0f;
                    if (found) for (int k = 1; k < path.corners.Length; k++) length += Vector3.Distance(path.corners[k - 1], path.corners[k]);
                    csv.AppendLine(string.Join(",", Points[i].id, Points[j].id, F(length), F(Vector2.Distance(Points[i].at, Points[j].at)),
                        F(length / 1.5f), F(length / aubin), found && path.status == NavMeshPathStatus.PathComplete ? "oui" : "non"));
                }

            int houses = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Count(t => t.name == "Doorway");
            int residents = Object.FindObjectsByType<World.VillageResident>(FindObjectsInactive.Include).Length;
            int doors = Object.FindObjectsByType<Interaction.Door>(FindObjectsInactive.Include).Length;
            int upper = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Count(t => t.name.StartsWith("Stair"));
            NavMeshTriangulation mesh = NavMesh.CalculateTriangulation();
            float navArea = 0f;
            for (int t = 0; t + 2 < mesh.indices.Length; t += 3)
                navArea += Vector3.Cross(mesh.vertices[mesh.indices[t + 1]] - mesh.vertices[mesh.indices[t]], mesh.vertices[mesh.indices[t + 2]] - mesh.vertices[mesh.indices[t]]).magnitude / 2f;
            csv.AppendLine();
            csv.AppendLine("mesure,valeur");
            csv.AppendLine("maisons_avec_porte," + houses);
            csv.AppendLine("portes_interactives," + doors);
            csv.AppendLine("escaliers," + upper);
            csv.AppendLine("habitants," + residents);
            csv.AppendLine("surface_navigable_m2," + F(navArea));
            csv.AppendLine("vitesse_marche_aubin_m_s," + F(aubin));
            string folder = Path.Combine(Application.dataPath, "../Documentation/Unity_3_1");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "mesures_" + label + ".csv"), csv.ToString());
            Debug.Log("AETHERFORGE survey\n" + csv);
            yield return null;
        }

        private static Vector3 Ground(Vector2 p)
        {
            Terrain terrain = Terrain.activeTerrain;
            return new Vector3(p.x, terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + terrain.transform.position.y, p.y);
        }

        private static string F(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);
    }
}
