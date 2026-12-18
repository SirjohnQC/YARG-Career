using System.Collections.Generic;
using UnityEngine;
using YARG.Gameplay;
using static UnityEngine.Mathf;

namespace YARG.Venue
{
    // Each rigid group is one mesh. All groups share a single venue-local material.
    public sealed partial class GarageVenue : MonoBehaviour
    {
        private const int Ink = 0x191526, Steel = 0xada5ac, Gold = 0xffb541, Red = 0xbe273d;
        private readonly List<Vector3> _vertices = new();
        private readonly List<Vector3> _normals = new();
        private readonly List<Color> _colors = new();
        private readonly List<int> _indices = new();
        private readonly List<Mesh> _meshes = new();
        private readonly Dictionary<PrimitiveType, Mesh> _shapes = new();
        private Material _material;
        private Camera _camera;
        private GameManager _game;

        private void Shape(PrimitiveType type, Vector3 center, Vector3 size, int rgb,
            Quaternion rotation, float glow = 0)
        {
            if (!_shapes.TryGetValue(type, out var mesh))
            {
                var obj = GameObject.CreatePrimitive(type);
                mesh = obj.GetComponent<MeshFilter>().sharedMesh;
                _shapes.Add(type, mesh);
                obj.SetActive(false);
                if (Application.isPlaying) Destroy(obj);
                else DestroyImmediate(obj);
            }

            var color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            Color tint = ((Color)color).linear;
            tint.a = glow;
            var matrix = Matrix4x4.TRS(center, rotation, size);
            var normalMatrix = matrix.inverse.transpose;
            int start = _vertices.Count;
            foreach (var v in mesh.vertices) _vertices.Add(matrix.MultiplyPoint3x4(v));
            foreach (var n in mesh.normals) _normals.Add(normalMatrix.MultiplyVector(n).normalized);
            foreach (var index in mesh.triangles) _indices.Add(index + start);
            while (_colors.Count < _vertices.Count) _colors.Add(tint);
        }

        private void Box(float x, float y, float z, float w, float h, float d, int color,
            float roll = 0, float glow = 0) =>
            Shape(PrimitiveType.Cube, new(x,y,z), new(w,h,d), color, Quaternion.Euler(0,0,roll), glow);

        private void Oval(float x, float y, float z, float w, float h, float d, int color, float glow = 0) =>
            Shape(PrimitiveType.Sphere, new(x,y,z), new(w,h,d), color, Quaternion.identity, glow);

        private void Rod(Vector3 a, Vector3 b, float width, int color) =>
            Shape(PrimitiveType.Cylinder, (a+b)/2, new(width,(a-b).magnitude/2,width), color,
                Quaternion.FromToRotation(Vector3.up,b-a));

        private Transform Finish(string label, Vector3 position, Transform parent = null)
        {
            var mesh = new Mesh { name = label, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_indices, 0);
            _meshes.Add(mesh);
            _vertices.Clear();
            _normals.Clear();
            _colors.Clear();
            _indices.Clear();
            var obj = new GameObject(label) { layer = gameObject.layer };
            obj.transform.SetParent(parent ? parent : transform, false);
            obj.transform.localPosition = position;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = _material;
            return obj.transform;
        }

        private Material _glow;

        // Store the billboard corners in the normal channel for the glow shader.
        private void Halo(Vector3 center, Color tint, float radius)
        {
            int first = _vertices.Count;
            tint.a = radius;
            for (int i=0; i<4; i++)
            {
                _vertices.Add(center);
                _colors.Add(tint);
                _normals.Add(new(i%2==0?-1:1,i<2?-1:1,0));
            }
            _indices.AddRange(new[]{first,first+1,first+2,first+2,first+1,first+3});
        }

        private void Glows()
        {
            foreach (float z in new[]{-.36f,2.96f})
                for (int i=-16; i<=16; i+=2)
                {
                    float x = i*.24f;
                    Halo(new(x,3.18f-.49f*Abs(Sin(x*.818f)),z),new Color(1,.41f,.07f),.49f);
                }
            Halo(new(-3.27f,1.7f,-.96f),new Color(.04f,.63f,1),1.36f);
            Halo(new(3.27f,1.7f,-.96f),new Color(1,.05f,.47f),1.36f);
            _glow = new Material(Resources.Load<Shader>("GarageGlow"));
            Finish("Light halos",Vector3.zero).GetComponent<MeshRenderer>().sharedMaterial = _glow;
        }

        private void OnDestroy()
        {
            foreach (var mesh in _meshes)
            {
                if (Application.isPlaying) Destroy(mesh);
                else DestroyImmediate(mesh);
            }
            if (Application.isPlaying)
            {
                Destroy(_material);
                Destroy(_glow);
            }
            else
            {
                DestroyImmediate(_material);
                DestroyImmediate(_glow);
            }
        }
    }
}
