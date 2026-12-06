using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static PlaygroundFactory;

internal sealed class ShipVoxelMesh
{
    readonly List<Vector3> vertices = new(), normals = new();
    readonly List<Vector2> uv = new();
    readonly Dictionary<Material, List<int>> triangles = new();
    const float Grid = .05f;
    static readonly Vector3[] Directions =
        { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

    public void Box(Material material, float x, float y, float z, float length, float height, float width)
    {
        var center = Snap(new Vector3(x, y, z), Grid / 2);
        var size = Snap(new Vector3(length, height, width), Grid);
        if (!triangles.TryGetValue(material, out var indices)) triangles.Add(material, indices = new List<int>());
        foreach (Vector3 normal in Directions)
        {
            var u = Vector3.Cross(Mathf.Abs(normal.y) > .5f ? Vector3.forward : Vector3.up, normal);
            var v = Vector3.Cross(normal, u);
            var a = Vector3.Scale(size, u);
            var b = Vector3.Scale(size, v);
            var face = center + Vector3.Scale(size, normal) * .5f;
            int index = vertices.Count;
            vertices.Add(face - (a + b) * .5f);
            vertices.Add(face + (a - b) * .5f);
            vertices.Add(face + (a + b) * .5f);
            vertices.Add(face + (b - a) * .5f);
            for (int i = 0; i < 4; i++) normals.Add(normal);
            float tile = Grid * 12;
            var offset = new Vector2(Vector3.Dot(center, u), Vector3.Dot(center, v)) / tile;
            uv.Add(offset);
            uv.Add(offset + new Vector2(a.magnitude / tile, 0));
            uv.Add(offset + new Vector2(a.magnitude / tile, b.magnitude / tile));
            uv.Add(offset + new Vector2(0, b.magnitude / tile));
            indices.AddRange(new[] { index, index + 1, index + 2, index, index + 2, index + 3 });
        }
    }

    static Vector3 Snap(Vector3 point, float grid) => new(
        Mathf.Round(point.x / grid) * grid, Mathf.Round(point.y / grid) * grid, Mathf.Round(point.z / grid) * grid);

    public MeshRenderer Finish(Transform parent, string name, List<Mesh> meshes)
    {
        var t = Group(parent, name, Vector3.zero);
        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetNormals(normals);
        mesh.SetUVs(0, uv);
        mesh.subMeshCount = triangles.Count;
        int i = 0;
        foreach (var indices in triangles.Values) mesh.SetTriangles(indices, i++, false);
        mesh.RecalculateBounds();
        meshes.Add(mesh);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = t.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = triangles.Keys.ToArray();
        return renderer;
    }

    public static void SaveMeshes(string path, List<Mesh> meshes, Transform root)
    {
        // Keep mesh file IDs stable when regenerating existing geometry.
        var existing = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().ToDictionary(m => m.name);
        if (existing.Count == 0)
            AssetDatabase.CreateAsset(meshes[0], path);
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
        {
            var mesh = filter.sharedMesh;
            if (!meshes.Contains(mesh) || AssetDatabase.Contains(mesh)) continue;
            if (existing.TryGetValue(mesh.name, out var old))
            {
                EditorUtility.CopySerialized(mesh, old);
                filter.sharedMesh = old;
                UnityEngine.Object.DestroyImmediate(mesh);
            }
            else AssetDatabase.AddObjectToAsset(mesh, path);
        }
        AssetDatabase.SaveAssets();
    }
}
