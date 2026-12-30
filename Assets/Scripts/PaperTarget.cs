using System.Collections.Generic;
using UnityEngine;

namespace Shooter
{
    /// <summary>
    /// A USPSA-style cardboard target. Scoring targets need two hits; only the
    /// best two count (A=5, C=3, D=1 — Minor power factor). No-shoot targets
    /// must NOT be hit; each hit is a penalty. Zone is derived analytically from
    /// where the bullet lands on the board's local face.
    /// </summary>
    public class PaperTarget : MonoBehaviour
    {
        public const int RequiredHits = 2;

        [Tooltip("White penalty target — hitting it costs points.")]
        public bool isNoShoot = false;

        // Zone half-extents in metres, measured on the board's local face
        // (board is ~0.46 x 0.76 m, so half-extents are 0.23 x 0.38).
        [Header("Zone size (local half-extents, metres)")]
        public Vector2 aZone = new Vector2(0.076f, 0.14f);
        public Vector2 cZone = new Vector2(0.15f, 0.305f);

        readonly List<int> _hits = new List<int>();   // points per hit, in order

        public int HitCount => _hits.Count;
        public bool Neutralized => isNoShoot || _hits.Count >= RequiredHits;

        /// <summary>Register a bullet impact at a world point on this target.</summary>
        public void RegisterHit(Vector3 worldPoint)
        {
            int pts = isNoShoot ? 0 : ZonePoints(worldPoint);
            _hits.Add(pts);
            if (!isNoShoot && _hits.Count == RequiredHits) MarkDone();
            SpawnHole(worldPoint);
            AudioSource.PlayClipAtPoint(ProcAudio.PaperHit, worldPoint, 0.7f);
        }

        int ZonePoints(Vector3 worldPoint)
        {
            Vector3 lp = transform.InverseTransformPoint(worldPoint);
            float x = Mathf.Abs(lp.x), y = Mathf.Abs(lp.y);
            if (x <= aZone.x && y <= aZone.y) return 5; // A
            if (x <= cZone.x && y <= cZone.y) return 3; // C
            return 1;                                   // D
        }

        /// <summary>Best two hit values (for the scored result), high to low.</summary>
        public List<int> BestTwo()
        {
            var copy = new List<int>(_hits);
            copy.Sort();            // ascending
            copy.Reverse();         // descending
            if (copy.Count > RequiredHits) copy.RemoveRange(RequiredHits, copy.Count - RequiredHits);
            return copy;
        }

        public int ScorePoints()
        {
            if (isNoShoot) return 0;
            int s = 0;
            foreach (int v in BestTwo()) s += v;
            return s;
        }

        /// <summary>Unfilled required hits (each is a -10 miss). Scoring targets only.</summary>
        public int MissCount => isNoShoot ? 0 : Mathf.Max(0, RequiredHits - _hits.Count);

        /// <summary>Hits on a no-shoot, capped at the required-hit count.</summary>
        public int NoShootHits => isNoShoot ? Mathf.Min(RequiredHits, _hits.Count) : 0;

        /// <summary>Turn the target green with a check mark once it has its two hits.</summary>
        void MarkDone()
        {
            foreach (Transform part in transform)
            {
                if (part.name != "Board" && part.name != "Zone") continue;
                var material = part.GetComponent<Renderer>().material;   // this target's own copy
                material.color = Color.Lerp(material.color, new Color(0.08f, 0.52f, 0.22f), 0.72f);
            }
            Stroke(new Vector2(0.078f, -0.04f), 0.14f, 43f);
            Stroke(new Vector2(-0.046f, 0.014f), 0.26f, -43f);
        }

        // The face is seen from its +Z side, so +X is on the shooter's left.
        void Stroke(Vector2 at, float length, float angle)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bar.GetComponent<Collider>());
            bar.name = "Check";
            bar.transform.SetParent(transform, false);
            bar.transform.localPosition = new Vector3(at.x, at.y, 0.038f);
            bar.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            bar.transform.localScale = new Vector3(length, 0.045f, 0.004f);
            bar.GetComponent<Renderer>().sharedMaterial =
                new Material(Shader.Find("Unlit/Color")) { color = new Color(0.95f, 1f, 0.96f) };
        }

        void SpawnHole(Vector3 worldPoint)
        {
            // A small cube renders from every angle (no quad-facing pitfalls).
            var hole = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col = hole.GetComponent<Collider>();
            if (col != null) Destroy(col);
            hole.transform.SetParent(transform, true);
            hole.transform.position = worldPoint + transform.forward * 0.02f;
            hole.transform.rotation = transform.rotation;
            hole.transform.localScale = new Vector3(0.03f, 0.03f, 0.01f);
            var r = hole.GetComponent<Renderer>();
            var mat = new Material(Shader.Find("Unlit/Color"));
            mat.color = new Color(0.05f, 0.05f, 0.05f);
            r.sharedMaterial = mat;
        }
    }
}
