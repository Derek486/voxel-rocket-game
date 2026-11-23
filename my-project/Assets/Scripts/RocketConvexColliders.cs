using UnityEngine;

/// <summary>Six convex hulls inherit the single Rigidbody on Nave.</summary>
public static class RocketConvexColliders
{
    public static readonly int[] BoxTriangles = {
        0,2,1, 0,3,2, 4,5,6, 4,6,7,
        0,4,7, 0,7,3, 1,2,6, 1,6,5,
        0,1,5, 0,5,4, 3,7,6, 3,6,2
    };
    public static Mesh CreateHull(Vector3 center, Vector3 size, string name)
    {
        Vector3 e=size*.5f;
        var mesh=new Mesh { name=name };
        mesh.vertices=new[] {
            center+new Vector3(-e.x,-e.y,-e.z),center+new Vector3(e.x,-e.y,-e.z),
            center+new Vector3(e.x,e.y,-e.z),center+new Vector3(-e.x,e.y,-e.z),
            center+new Vector3(-e.x,-e.y,e.z),center+new Vector3(e.x,-e.y,e.z),
            center+new Vector3(e.x,e.y,e.z),center+new Vector3(-e.x,e.y,e.z)
        };
        mesh.triangles=BoxTriangles;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    public static readonly string[] HullNames = {"Casco","Hombro","Nariz","Aletas_X","Aletas_Z","Base_Motores"};
    public static bool IsUnitHull(Mesh mesh)
    {
        return mesh!=null && mesh.bounds.center.sqrMagnitude<1e-10f &&
            (mesh.bounds.size-Vector3.one).sqrMagnitude<1e-10f && mesh.triangles.Length==36;
    }
    public static void Ensure(Transform ship, Mesh sharedHull=null)
    {
        var root=ship.Find("FlightColliders");if(root==null)return;
        foreach(var old in root.GetComponents<MeshCollider>())old.enabled=false;
        var templates=root.GetComponents<BoxCollider>();
        Mesh fallback=null;
        for(int i=0;i<templates.Length;i++)
        {
            var template=templates[i];string name="Convex_"+(i<HullNames.Length?HullNames[i]:i.ToString());
            var child=root.Find(name);
            if(child==null){child=new GameObject(name).transform;child.SetParent(root,false);}
            child.localPosition=template.center;child.localRotation=Quaternion.identity;child.localScale=template.size;
            var hull=child.GetComponent<MeshCollider>();if(hull==null)hull=child.gameObject.AddComponent<MeshCollider>();
            hull.enabled=false;
            if(sharedHull!=null)hull.sharedMesh=sharedHull;
            else if(!IsUnitHull(hull.sharedMesh))
            {
                if(fallback==null){fallback=CreateHull(Vector3.zero,Vector3.one,"Runtime_RocketHull_Unit");fallback.hideFlags=HideFlags.DontSave;}
                hull.sharedMesh=fallback;
            }
            hull.convex=true;hull.isTrigger=false;hull.enabled=true;template.enabled=false;
        }
    }
    public static void ReleaseRuntimeMeshes(Transform ship)
    {
        var root=ship.Find("FlightColliders");if(root==null)return;
        var owned=new System.Collections.Generic.HashSet<Mesh>();
        foreach(var c in root.GetComponentsInChildren<MeshCollider>(true))
        {
            var mesh=c.sharedMesh;
            if(mesh!=null && mesh.name.StartsWith("Runtime_RocketHull_") && (mesh.hideFlags&HideFlags.DontSave)!=0)owned.Add(mesh);
        }
        foreach(var mesh in owned){if(Application.isPlaying)Object.Destroy(mesh);else Object.DestroyImmediate(mesh);}
    }
}
