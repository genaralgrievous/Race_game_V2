using System.Collections.Generic;
using UnityEngine;

namespace RaceGame
{
    static class RibbonUtil
    {
        /// <summary>Two triangles for the quad (innerI, innerJ, outerI, outerJ), emitted
        /// double-sided so the strip is visible regardless of winding.</summary>
        public static void AddQuad(List<int> tris, int innerI, int innerJ, int outerI, int outerJ)
        {
            tris.Add(innerI); tris.Add(innerJ); tris.Add(outerI);
            tris.Add(outerI); tris.Add(innerJ); tris.Add(outerJ);
            tris.Add(outerI); tris.Add(innerJ); tris.Add(innerI);
            tris.Add(outerJ); tris.Add(innerJ); tris.Add(outerI);
        }
    }

    /// <summary>Flat colored rumble-strips along both road edges. Render-only (no collider).</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    public class TrackCurbs : MonoBehaviour
    {
        public float width = 13f;
        public float curbWidth = 0.8f;
        public float lift = 0.08f;
        public Material curbMaterial;

        MeshFilter _mf;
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

            int rings = Mathf.Max(8, path.Count * 8);
            float half = width * 0.5f;
            var verts = new List<Vector3>(rings * 4);
            var tris = new List<int>(rings * 24);

            for (int i = 0; i < rings; i++)
            {
                float t = i / (float)rings;
                Vector3 pos = path.SamplePosition(t);
                Vector3 right = path.SampleRight(t);
                Vector3 inL = pos - right * half, ouL = pos - right * (half + curbWidth);
                Vector3 inR = pos + right * half, ouR = pos + right * (half + curbWidth);
                foreach (var v in new[] { inL, ouL, inR, ouR })
                    verts.Add(transform.InverseTransformPoint(new Vector3(v.x, lift, v.z)));
            }
            for (int i = 0; i < rings; i++)
            {
                int bi = i * 4, bj = ((i + 1) % rings) * 4;
                RibbonUtil.AddQuad(tris, bi + 0, bj + 0, bi + 1, bj + 1); // left strip
                RibbonUtil.AddQuad(tris, bi + 2, bj + 2, bi + 3, bj + 3); // right strip
            }

            if (_mesh == null) _mesh = new Mesh { name = "TrackCurbs" };
            _mesh.Clear();
            _mesh.indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            _mesh.SetVertices(verts);
            _mesh.SetTriangles(tris, 0);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            _mf.sharedMesh = _mesh;

            if (curbMaterial != null) mr.sharedMaterial = curbMaterial;
            else if (mr.sharedMaterial == null)
            {
                var sh = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
                if (sh != null) mr.sharedMaterial = new Material(sh) { color = new Color(0.8f, 0.2f, 0.2f) };
            }
        }
    }

    /// <summary>
    /// Vertical guard-rail walls offset outside both road edges (with grass run-off in
    /// between), with a MeshCollider so karts bump instead of flying off, and a
    /// <see cref="Barrier"/> marker so green shells ricochet.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    [RequireComponent(typeof(MeshCollider))]
    public class TrackBarrier : MonoBehaviour
    {
        public float width = 13f;
        public float runoff = 4f;     // grass between road edge and wall
        public float wallHeight = 1.2f;
        public Material wallMaterial;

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
            if (_mc == null) _mc = GetComponent<MeshCollider>();
            var mr = GetComponent<MeshRenderer>();
            if (GetComponent<Barrier>() == null) gameObject.AddComponent<Barrier>();

            int rings = Mathf.Max(8, path.Count * 8);
            float off = width * 0.5f + runoff;
            var verts = new List<Vector3>(rings * 4);
            var tris = new List<int>(rings * 24);

            for (int i = 0; i < rings; i++)
            {
                float t = i / (float)rings;
                Vector3 pos = path.SamplePosition(t);
                Vector3 right = path.SampleRight(t);
                Vector3 baseL = pos - right * off, baseR = pos + right * off;
                verts.Add(transform.InverseTransformPoint(new Vector3(baseL.x, 0f, baseL.z)));
                verts.Add(transform.InverseTransformPoint(new Vector3(baseL.x, wallHeight, baseL.z)));
                verts.Add(transform.InverseTransformPoint(new Vector3(baseR.x, 0f, baseR.z)));
                verts.Add(transform.InverseTransformPoint(new Vector3(baseR.x, wallHeight, baseR.z)));
            }
            for (int i = 0; i < rings; i++)
            {
                int bi = i * 4, bj = ((i + 1) % rings) * 4;
                RibbonUtil.AddQuad(tris, bi + 0, bj + 0, bi + 1, bj + 1); // left wall (base->top)
                RibbonUtil.AddQuad(tris, bi + 2, bj + 2, bi + 3, bj + 3); // right wall
            }

            if (_mesh == null) _mesh = new Mesh { name = "TrackBarrier" };
            _mesh.Clear();
            _mesh.indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            _mesh.SetVertices(verts);
            _mesh.SetTriangles(tris, 0);
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            _mf.sharedMesh = _mesh;
            _mc.sharedMesh = null;
            _mc.sharedMesh = _mesh;

            if (wallMaterial != null) mr.sharedMaterial = wallMaterial;
            else if (mr.sharedMaterial == null)
            {
                var sh = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
                if (sh != null) mr.sharedMaterial = new Material(sh) { color = new Color(0.85f, 0.85f, 0.9f) };
            }
        }
    }
}
