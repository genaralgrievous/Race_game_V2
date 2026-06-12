using System.Collections.Generic;
using UnityEngine;

namespace RaceGame
{
    /// <summary>
    /// Builds a drivable road ribbon by extruding a constant-width strip along the
    /// <see cref="TrackPath"/> spline, with a MeshCollider for the karts to drive on.
    /// Runs in the editor too (ExecuteAlways) so the circuit is visible without entering
    /// Play mode. Generated in memory rather than saved as a .asset to stay robust.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    public class TrackMesh : MonoBehaviour
    {
        [Tooltip("Full road width (meters).")]
        public float width = 13f;
        [Tooltip("Cross-sections generated per control-point segment. Higher = smoother.")]
        public int samplesPerSegment = 14;
        [Tooltip("Lift the road slightly above the grass so the ground probe hits it.")]
        public float surfaceLift = 0.06f;
        public Material roadMaterial;

        MeshFilter _mf;
        MeshCollider _mc;
        Mesh _mesh;

        void OnEnable() => Rebuild();
        void OnValidate() { if (isActiveAndEnabled) Rebuild(); }

        [ContextMenu("Rebuild")]
        public void Rebuild()
        {
            var path = GetComponentInParent<TrackPath>();
            if (path == null || !path.IsValid) return;

            if (_mf == null) _mf = GetComponent<MeshFilter>();
            var mr = GetComponent<MeshRenderer>();
            if (_mc == null) _mc = GetComponent<MeshCollider>();
            if (_mc == null) _mc = gameObject.AddComponent<MeshCollider>();

            int rings = Mathf.Max(8, path.Count * Mathf.Max(2, samplesPerSegment));
            float half = width * 0.5f;
            float length = Mathf.Max(1f, path.Length());

            var verts = new List<Vector3>(rings * 2);
            var uvs = new List<Vector2>(rings * 2);
            var tris = new List<int>(rings * 6);

            for (int i = 0; i < rings; i++)
            {
                float t = i / (float)rings;
                Vector3 pos = path.SamplePosition(t);
                Vector3 right = path.SampleRight(t);
                Vector3 lift = Vector3.up * surfaceLift;

                // To LOCAL space (so the mesh is correct even if the track GO is moved).
                Vector3 vL = transform.InverseTransformPoint(pos - right * half + lift);
                Vector3 vR = transform.InverseTransformPoint(pos + right * half + lift);
                verts.Add(vL);
                verts.Add(vR);

                float v = t * length / width; // keep texels roughly square
                uvs.Add(new Vector2(0f, v));
                uvs.Add(new Vector2(1f, v));
            }

            for (int i = 0; i < rings; i++)
            {
                int a = i * 2;
                int b = ((i + 1) % rings) * 2; // wrap to close the loop
                tris.Add(a); tris.Add(b); tris.Add(a + 1);
                tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
            }

            if (_mesh == null) _mesh = new Mesh { name = "TrackRoad" };
            _mesh.Clear();
            _mesh.indexFormat = verts.Count > 65000
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            _mesh.SetVertices(verts);
            _mesh.SetUVs(0, uvs);
            _mesh.SetTriangles(tris, 0);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();

            _mf.sharedMesh = _mesh;
            _mc.sharedMesh = null;
            _mc.sharedMesh = _mesh;

            if (roadMaterial != null) mr.sharedMaterial = roadMaterial;
            else if (mr.sharedMaterial == null)
            {
                var shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
                if (shader != null) mr.sharedMaterial = new Material(shader) { color = new Color(0.18f, 0.18f, 0.2f) };
            }
        }
    }
}
