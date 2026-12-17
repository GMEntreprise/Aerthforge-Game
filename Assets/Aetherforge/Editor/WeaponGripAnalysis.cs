using System.Collections.Generic;
using System.Linq;
using Aetherforge.Character;
using UnityEngine;

namespace Aetherforge.EditorTools
{
    /// <summary>
    /// 3.2 §3: where each weapon is held, measured once on its real mesh. The old rule (the hand a share of the length
    /// up from the lowest point, the long side vertical) held the axe by its iron, whose head is at the model's low end,
    /// and misread the spear, which Tripo modelled on a diagonal. Here the weapon's own axis comes from its vertices
    /// (principal components), the head from its width profile, and the grip from the kind of weapon.
    /// </summary>
    internal static class WeaponGripAnalysis
    {
        public struct Result
        {
            public WeaponHand Hand;
            public Vector3 Position;
            public Quaternion Rotation;
            public float Radius;
            /// <summary>Handle → head, in the prefab's space (for tests and gizmos).</summary>
            public Vector3 Axis;
        }

        private const int Bins = 24;

        public static Result Analyse(GameObject prefab, string kind)
        {
            Vector3[] points = Vertices(prefab);
            Vector3 mean = points.Aggregate(Vector3.zero, (a, p) => a + p) / points.Length;
            (Vector3 major, Vector3 middle, Vector3 minor) = Axes(points, mean);

            float[] along = points.Select(p => Vector3.Dot(p - mean, major)).ToArray();
            float lo = along.Min(), hi = along.Max();
            var wide = new float[Bins]; var thick = new float[Bins]; var side = new float[Bins]; var count = new int[Bins];
            var minW = Enumerable.Repeat(float.MaxValue, Bins).ToArray(); var maxW = Enumerable.Repeat(float.MinValue, Bins).ToArray();
            var minT = Enumerable.Repeat(float.MaxValue, Bins).ToArray(); var maxT = Enumerable.Repeat(float.MinValue, Bins).ToArray();
            for (int i = 0; i < points.Length; i++)
            {
                int b = Mathf.Clamp((int)((along[i] - lo) / (hi - lo) * Bins), 0, Bins - 1);
                float w = Vector3.Dot(points[i] - mean, middle), t = Vector3.Dot(points[i] - mean, minor);
                minW[b] = Mathf.Min(minW[b], w); maxW[b] = Mathf.Max(maxW[b], w);
                minT[b] = Mathf.Min(minT[b], t); maxT[b] = Mathf.Max(maxT[b], t);
                side[b] += w; count[b]++;
            }
            for (int b = 0; b < Bins; b++)
            {
                wide[b] = count[b] > 0 ? maxW[b] - minW[b] : 0f;
                thick[b] = count[b] > 0 ? maxT[b] - minT[b] : 0f;
                side[b] = count[b] > 0 ? side[b] / count[b] : 0f;
            }
            float T(int bin) => lo + (bin + 0.5f) / Bins * (hi - lo);
            int widest = Enumerable.Range(0, Bins).OrderByDescending(b => wide[b]).First();
            bool headHigh = widest >= Bins / 2;

            var result = new Result { Hand = WeaponHand.Right };
            float gripAlong;
            Vector3 axis = headHigh ? major : -major, edge = middle;
            switch (kind)
            {
                case "epee":
                case "dague":
                {
                    // The guard is the widest slice; the handle runs from it to the nearer end (the pommel).
                    bool guardLow = widest < Bins / 2;
                    int end = guardLow ? 0 : Bins - 1;
                    gripAlong = Mathf.Lerp(T(widest), T(end), 0.5f);
                    axis = guardLow ? major : -major; // towards the blade
                    break;
                }
                case "hache":
                case "marteau":
                {
                    // The head holds the widest slice; the hand closes near the other end of the haft.
                    gripAlong = headHigh ? Mathf.Lerp(hi, lo, 0.84f) : Mathf.Lerp(lo, hi, 0.84f);
                    // The edge faces where the head reaches out of the haft.
                    float head = side[widest], haft = side[headHigh ? 1 : Bins - 2];
                    edge = head >= haft ? middle : -middle;
                    break;
                }
                case "lance":
                    // The point is the wider end; the hand is a little behind the middle.
                    gripAlong = headHigh ? Mathf.Lerp(lo, hi, 0.38f) : Mathf.Lerp(hi, lo, 0.38f);
                    break;
                case "arc":
                {
                    result.Hand = WeaponHand.Left;
                    gripAlong = (lo + hi) / 2f;
                    axis = major;
                    // The bow bends in the plane where its centre line moves: the riser stands forward of the tips.
                    float spreadW = side.Max() - side.Min();
                    float[] sideT = Enumerable.Range(0, Bins).Select(b => count[b] > 0 ? (maxT[b] + minT[b]) / 2f : 0f).ToArray();
                    float spreadT = sideT.Max() - sideT.Min();
                    Vector3 plane = spreadW >= spreadT ? middle : minor;
                    float[] offset = spreadW >= spreadT ? side : sideT;
                    float centre = offset[Bins / 2], tips = (offset[1] + offset[Bins - 2]) / 2f;
                    edge = centre >= tips ? plane : -plane;
                    break;
                }
                default: // "bouclier"
                {
                    result.Hand = WeaponHand.LeftForearm;
                    // Face: the thin axis, towards the side that stands out most from the median plane (the boss).
                    float front = points.Max(p => Vector3.Dot(p - mean, minor)), back = -points.Min(p => Vector3.Dot(p - mean, minor));
                    Vector3 face = front >= back ? minor : -minor;
                    Vector3 up = headHigh ? major : -major;
                    result.Position = mean + major * ((lo + hi) / 2f);
                    result.Rotation = Quaternion.LookRotation(Vector3.Cross(up, face), face);
                    result.Radius = Mathf.Max(front, back) * 0.5f + 0.03f;
                    result.Axis = up;
                    return result;
                }
            }

            int gripBin = Mathf.Clamp((int)((gripAlong - lo) / (hi - lo) * Bins), 0, Bins - 1);
            Vector3 centreLine = mean + major * gripAlong + middle * ((maxW[gripBin] + minW[gripBin]) / 2f) + minor * ((maxT[gripBin] + minT[gripBin]) / 2f);
            result.Position = centreLine;
            Vector3 x = axis.normalized, z = Vector3.ProjectOnPlane(edge, x).normalized;
            result.Rotation = Quaternion.LookRotation(z, Vector3.Cross(z, x));
            result.Radius = Mathf.Clamp(Mathf.Min(wide[gripBin], thick[gripBin]) / 2f, 0.008f, 0.03f);
            result.Axis = x;
            return result;
        }

        private static Vector3[] Vertices(GameObject prefab)
        {
            var points = new List<Vector3>();
            Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix;
            foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                Matrix4x4 m = toRoot * filter.transform.localToWorldMatrix;
                foreach (Vector3 v in filter.sharedMesh.vertices) points.Add(m.MultiplyPoint3x4(v));
            }
            return points.ToArray();
        }

        /// <summary>Principal axes, largest spread first (Jacobi on the covariance).</summary>
        private static (Vector3, Vector3, Vector3) Axes(Vector3[] points, Vector3 mean)
        {
            var c = new double[3, 3];
            foreach (Vector3 p in points)
            {
                Vector3 d = p - mean;
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 3; j++) c[i, j] += d[i] * d[j];
            }
            var v = new double[3, 3] { { 1, 0, 0 }, { 0, 1, 0 }, { 0, 0, 1 } };
            for (int sweep = 0; sweep < 50; sweep++)
                for (int p = 0; p < 2; p++)
                    for (int q = p + 1; q < 3; q++)
                    {
                        if (System.Math.Abs(c[p, q]) < 1e-12) continue;
                        double theta = (c[q, q] - c[p, p]) / (2 * c[p, q]);
                        double t = System.Math.Sign(theta) / (System.Math.Abs(theta) + System.Math.Sqrt(theta * theta + 1));
                        if (theta == 0) t = 1;
                        double cs = 1 / System.Math.Sqrt(t * t + 1), sn = t * cs;
                        for (int k = 0; k < 3; k++)
                        {
                            double a = c[k, p], b = c[k, q];
                            c[k, p] = cs * a - sn * b; c[k, q] = sn * a + cs * b;
                        }
                        for (int k = 0; k < 3; k++)
                        {
                            double a = c[p, k], b = c[q, k];
                            c[p, k] = cs * a - sn * b; c[q, k] = sn * a + cs * b;
                        }
                        for (int k = 0; k < 3; k++)
                        {
                            double a = v[k, p], b = v[k, q];
                            v[k, p] = cs * a - sn * b; v[k, q] = sn * a + cs * b;
                        }
                    }
            int[] order = Enumerable.Range(0, 3).OrderByDescending(i => c[i, i]).ToArray();
            Vector3 Col(int i) => new Vector3((float)v[0, i], (float)v[1, i], (float)v[2, i]).normalized;
            return (Col(order[0]), Col(order[1]), Col(order[2]));
        }
    }
}
