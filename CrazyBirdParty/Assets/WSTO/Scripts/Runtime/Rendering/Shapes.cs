using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WSTO
{
    /// <summary>Procedural geometry helpers used to build characters and levels without imported assets.</summary>
    public static class Shapes
    {
        static readonly Dictionary<PrimitiveType, Mesh> primitiveMeshes = new Dictionary<PrimitiveType, Mesh>();
        static Mesh cone, torus, hemisphere, star;

        public static Mesh PrimitiveMesh(PrimitiveType t)
        {
            if (primitiveMeshes.TryGetValue(t, out var m) && m != null) return m;
            var go = GameObject.CreatePrimitive(t);
            m = go.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(go);
            primitiveMeshes[t] = m;
            return m;
        }

        public static GameObject Part(string name, Transform parent, Mesh mesh, Material mat, Vector3 localPos, Vector3 localScale, Quaternion? localRot = null, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot ?? Quaternion.identity;
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;
            return go;
        }

        public static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 localPos, Vector3 localScale, Color color, bool collider = false, Quaternion? rot = null, float gloss = 0.2f)
        {
            var go = Part(name, parent, PrimitiveMesh(t), Mat.Lit(color, gloss), localPos, localScale, rot);
            if (collider)
            {
                switch (t)
                {
                    case PrimitiveType.Cube: go.AddComponent<BoxCollider>(); break;
                    case PrimitiveType.Sphere: go.AddComponent<SphereCollider>(); break;
                    case PrimitiveType.Capsule: go.AddComponent<CapsuleCollider>(); break;
                    default: go.AddComponent<MeshCollider>().sharedMesh = PrimitiveMesh(t); break;
                }
            }
            return go;
        }

        public static GameObject Box(string n, Transform p, Vector3 pos, Vector3 scale, Color c, bool col = true, Quaternion? rot = null) => Prim(PrimitiveType.Cube, n, p, pos, scale, c, col, rot);
        public static GameObject Ball(string n, Transform p, Vector3 pos, Vector3 scale, Color c, bool col = false) => Prim(PrimitiveType.Sphere, n, p, pos, scale, c, col);
        public static GameObject Cyl(string n, Transform p, Vector3 pos, Vector3 scale, Color c, bool col = true, Quaternion? rot = null)
        {
            var go = Prim(PrimitiveType.Cylinder, n, p, pos, scale, c, false, rot);
            if (col)
            {
                // Cheap collider: capsule approximation for tall cylinders, box for flat discs is wrong, so use a convex mesh.
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = PrimitiveMesh(PrimitiveType.Cylinder);
                mc.convex = true;
            }
            return go;
        }

        public static GameObject ConePart(string n, Transform p, Vector3 pos, Vector3 scale, Color c, Quaternion? rot = null) => Part(n, p, Cone, Mat.Lit(c, 0.3f), pos, scale, rot);

        /// <summary>Unit cone: base radius 0.5 at y=0, tip at y=1.</summary>
        public static Mesh Cone
        {
            get
            {
                if (cone != null) return cone;
                const int seg = 16;
                var v = new List<Vector3>(); var t = new List<int>(); var n = new List<Vector3>();
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i * Mathf.PI * 2 / seg, a1 = (i + 1) * Mathf.PI * 2 / seg;
                    var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f);
                    var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f);
                    var tip = new Vector3(0, 1, 0);
                    int b = v.Count;
                    v.Add(p0); v.Add(tip); v.Add(p1);
                    var nn = Vector3.Cross(tip - p0, p1 - p0).normalized;
                    n.Add((p0.normalized * 0.9f + Vector3.up * 0.45f).normalized); n.Add(nn); n.Add((p1.normalized * 0.9f + Vector3.up * 0.45f).normalized);
                    t.Add(b); t.Add(b + 1); t.Add(b + 2);
                    b = v.Count;
                    v.Add(p0); v.Add(p1); v.Add(Vector3.zero);
                    n.Add(Vector3.down); n.Add(Vector3.down); n.Add(Vector3.down);
                    t.Add(b); t.Add(b + 1); t.Add(b + 2);
                }
                cone = new Mesh { name = "WSTO_Cone" };
                cone.SetVertices(v); cone.SetNormals(n); cone.SetTriangles(t, 0); cone.RecalculateBounds();
                return cone;
            }
        }

        /// <summary>Torus lying in the XZ plane, major radius 0.5, minor radius 0.12.</summary>
        public static Mesh Torus
        {
            get
            {
                if (torus != null) return torus;
                torus = MakeTorus(0.5f, 0.12f, 24, 10);
                return torus;
            }
        }

        public static Mesh MakeTorus(float R, float r, int seg, int side)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2 / seg;
                var center = new Vector3(Mathf.Cos(a) * R, 0, Mathf.Sin(a) * R);
                for (int j = 0; j <= side; j++)
                {
                    float b = j * Mathf.PI * 2 / side;
                    var dir = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b));
                    v.Add(center + dir * r); n.Add(dir);
                }
            }
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < side; j++)
                {
                    int a0 = i * (side + 1) + j, a1 = (i + 1) * (side + 1) + j;
                    t.Add(a0); t.Add(a0 + 1); t.Add(a1);
                    t.Add(a1); t.Add(a0 + 1); t.Add(a1 + 1);
                }
            var m = new Mesh { name = "WSTO_Torus" };
            m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        /// <summary>Upper hemisphere radius 0.5, used for hoods, caps and domes.</summary>
        public static Mesh Hemisphere
        {
            get
            {
                if (hemisphere != null) return hemisphere;
                const int seg = 18, rings = 8;
                var v = new List<Vector3>(); var t = new List<int>();
                for (int r = 0; r <= rings; r++)
                {
                    float phi = r * Mathf.PI * 0.5f / rings;
                    for (int s = 0; s <= seg; s++)
                    {
                        float th = s * Mathf.PI * 2 / seg;
                        v.Add(new Vector3(Mathf.Cos(th) * Mathf.Cos(phi), Mathf.Sin(phi), Mathf.Sin(th) * Mathf.Cos(phi)) * 0.5f);
                    }
                }
                for (int r = 0; r < rings; r++)
                    for (int s = 0; s < seg; s++)
                    {
                        int a0 = r * (seg + 1) + s, a1 = (r + 1) * (seg + 1) + s;
                        t.Add(a0); t.Add(a1); t.Add(a0 + 1);
                        t.Add(a0 + 1); t.Add(a1); t.Add(a1 + 1);
                    }
                hemisphere = new Mesh { name = "WSTO_Hemisphere" };
                hemisphere.SetVertices(v); hemisphere.SetTriangles(t, 0); hemisphere.RecalculateNormals(); hemisphere.RecalculateBounds();
                return hemisphere;
            }
        }

        /// <summary>Flat 5-point star in the XY plane, thickness 0.2, radius 0.5.</summary>
        public static Mesh Star
        {
            get
            {
                if (star != null) return star;
                var v = new List<Vector3>(); var t = new List<int>();
                var outline = new List<Vector2>();
                for (int i = 0; i < 10; i++)
                {
                    float a = Mathf.PI / 2 + i * Mathf.PI / 5;
                    float rr = i % 2 == 0 ? 0.5f : 0.22f;
                    outline.Add(new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr));
                }
                for (int side = 0; side < 2; side++)
                {
                    float z = side == 0 ? -0.1f : 0.1f;
                    int c = v.Count; v.Add(new Vector3(0, 0, z));
                    foreach (var o in outline) v.Add(new Vector3(o.x, o.y, z));
                    for (int i = 0; i < 10; i++)
                    {
                        int a = c + 1 + i, b = c + 1 + (i + 1) % 10;
                        if (side == 0) { t.Add(c); t.Add(b); t.Add(a); } else { t.Add(c); t.Add(a); t.Add(b); }
                    }
                }
                for (int i = 0; i < 10; i++)
                {
                    int a0 = 1 + i, b0 = 1 + (i + 1) % 10, a1 = 12 + i, b1 = 12 + (i + 1) % 10;
                    t.Add(a0); t.Add(b0); t.Add(a1); t.Add(b0); t.Add(b1); t.Add(a1);
                }
                star = new Mesh { name = "WSTO_Star" };
                star.SetVertices(v); star.SetTriangles(t, 0); star.RecalculateNormals(); star.RecalculateBounds();
                return star;
            }
        }

        /// <summary>Inside-out sphere with a vertical vertex-colour gradient, drawn with an unlit vertex colour material.</summary>
        public static GameObject SkyDome(Transform parent, Color top, Color horizon, Color bottom, float radius = 400f)
        {
            const int seg = 24, rings = 12;
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float phi = -Mathf.PI / 2 + r * Mathf.PI / rings;
                float y = Mathf.Sin(phi);
                Color col = y >= 0 ? Color.Lerp(horizon, top, Mathf.Pow(y, 0.6f)) : Color.Lerp(horizon, bottom, Mathf.Pow(-y, 0.5f));
                for (int s = 0; s <= seg; s++)
                {
                    float th = s * Mathf.PI * 2 / seg;
                    v.Add(new Vector3(Mathf.Cos(th) * Mathf.Cos(phi), y, Mathf.Sin(th) * Mathf.Cos(phi)) * radius);
                    c.Add(col);
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < seg; s++)
                {
                    int a0 = r * (seg + 1) + s, a1 = (r + 1) * (seg + 1) + s;
                    t.Add(a0); t.Add(a0 + 1); t.Add(a1);
                    t.Add(a0 + 1); t.Add(a1 + 1); t.Add(a1);
                }
            var m = new Mesh { name = "WSTO_Sky" };
            m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0); m.RecalculateBounds();
            var go = Part("Sky", parent, m, Mat.VertexColor, Vector3.zero, Vector3.one, null, false);
            var mr = go.GetComponent<MeshRenderer>();
            mr.receiveShadows = false;
            mr.sharedMaterial.renderQueue = 1000; // draw first, behind everything
            return go;
        }
    }
}
