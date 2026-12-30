using System;
using System.Collections.Generic;
using UnityEngine;

namespace Books
{
    /// <summary>
    /// Localiza una superficie horizontal (mesa, estante, mostrador) dentro de una
    /// zona del juego sin depender de coordenadas exactas de una version concreta.
    /// </summary>
    internal static class PlacementHelper
    {
        internal struct Surface
        {
            public Vector3 Point;
            public bool Found;
            public UnityEngine.Object Source;
        }

        internal static float EstimateFloorY(GameObject root, float fallback)
        {
            if (root == null) return fallback;
            float best = float.MaxValue;
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider c = colliders[i];
                if (c == null || c.isTrigger) continue;
                Bounds b = c.bounds;
                if (b.size.x > 2.0f && b.size.z > 2.0f && b.size.y < 0.8f && b.min.y < best)
                    best = b.min.y;
            }
            return best == float.MaxValue ? fallback : best;
        }

        internal static Surface FindSurface(
            string rootName,
            Vector3 approx,
            float minY,
            float maxY,
            float maxRadius,
            string[] nameHints,
            List<UnityEngine.Object> exclude)
        {
            Surface none = new Surface();
            none.Found = false;
            none.Point = new Vector3(approx.x, (minY + maxY) * 0.5f, approx.z);

            GameObject root = GameObject.Find(rootName);
            if (root == null) return none;

            float preferredY = (minY + maxY) * 0.5f;
            float bestScore = float.MaxValue;
            Collider bestCollider = null;
            Vector3 bestPoint = none.Point;

            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider c = colliders[i];
                if (c == null || c.isTrigger || IsExcluded(c, exclude)) continue;

                Bounds b = c.bounds;
                Vector3 s = b.size;
                // Mesas y estantes: horizontales, de tamano razonable, no paredes ni suelos.
                if (s.x < 0.22f || s.x > 2.6f || s.z < 0.18f || s.z > 2.6f || s.y > 0.35f)
                    continue;
                if (b.max.y < minY || b.max.y > maxY)
                    continue;

                float dx = approx.x - b.center.x;
                float dz = approx.z - b.center.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                if (dist > maxRadius) continue;

                float score = dist + Math.Abs(b.max.y - preferredY) * 0.25f;
                if (!HasNameHint(c, nameHints)) score += 3.0f;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestCollider = c;
                    float px = Mathf.Clamp(approx.x, b.min.x + 0.11f, b.max.x - 0.11f);
                    float pz = Mathf.Clamp(approx.z, b.min.z + 0.11f, b.max.z - 0.11f);
                    bestPoint = new Vector3(px, b.max.y, pz);
                }
            }

            if (bestCollider != null)
            {
                Surface found = new Surface();
                found.Found = true;
                found.Point = bestPoint;
                found.Source = bestCollider;
                return found;
            }

            // Segunda opcion: raycast vertical desde arriba.
            Ray ray = new Ray(new Vector3(approx.x, maxY + 1.0f, approx.z), Vector3.down);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, maxY - minY + 2.0f))
            {
                if (hit.normal.y > 0.75f && hit.point.y >= minY && hit.point.y <= maxY &&
                    !IsExcluded(hit.collider, exclude))
                {
                    Surface found = new Surface();
                    found.Found = true;
                    found.Point = hit.point;
                    found.Source = hit.collider;
                    return found;
                }
            }

            return none;
        }

        private static bool IsExcluded(UnityEngine.Object obj, List<UnityEngine.Object> exclude)
        {
            if (exclude == null) return false;
            for (int i = 0; i < exclude.Count; i++)
            {
                if (exclude[i] == obj) return true;
            }
            return false;
        }

        private static bool HasNameHint(Collider c, string[] hints)
        {
            if (hints == null || hints.Length == 0) return false;
            string text = (c.gameObject.name + " " + c.transform.name).ToLowerInvariant();
            Transform parent = c.transform.parent;
            if (parent != null) text += " " + parent.name.ToLowerInvariant();
            for (int i = 0; i < hints.Length; i++)
            {
                if (text.IndexOf(hints[i], StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }
    }
}
