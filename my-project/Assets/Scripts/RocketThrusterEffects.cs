using System;
using UnityEngine;

/// <summary>Voxel plumes visualize each motor's real force. They never add colliders or mass.</summary>
public sealed class RocketThrusterEffects : IDisposable
{
    readonly GameObject root;
    readonly Transform[,] blocks = new Transform[4,3];
    readonly Mesh mesh;
    readonly Material hot, cool;
    public RocketThrusterEffects(Transform ship, Vector3[] nozzles)
    {
        root=new GameObject("EngineExhaust");root.transform.SetParent(ship,false);
        mesh=RocketConvexColliders.CreateHull(Vector3.zero,Vector3.one,"Runtime_ExhaustVoxel");mesh.hideFlags=HideFlags.DontSave;
        Shader shader=Shader.Find("Universal Render Pipeline/Unlit");
        if(shader==null)shader=Shader.Find("Universal Render Pipeline/Lit");
        hot=MakeMaterial(shader,new Color(.55f,.93f,1));cool=MakeMaterial(shader,new Color(.08f,.45f,.8f));
        for(int i=0;i<4;i++)
        {
            var engine=new GameObject("Jet_"+i).transform;engine.SetParent(root.transform,false);
            // Nozzle force origin is its center; the visible exhaust starts below its lower lip.
            engine.localPosition=nozzles[i]+Vector3.down*.14f;
            for(int j=0;j<3;j++)
            {
                var obj=new GameObject("Voxel_"+j);obj.transform.SetParent(engine,false);
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=j==0 ? hot : cool;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
                blocks[i,j]=obj.transform;
            }
        }
        root.SetActive(false);
    }
    static Material MakeMaterial(Shader shader,Color color)
    {
        var m=new Material(shader){name="Runtime_EnginePlume",hideFlags=HideFlags.DontSave};
        m.SetColor("_BaseColor",color);
        if(m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*1.6f);}
        return m;
    }
    public void Update(float[] power)
    {
        bool active=false;for(int i=0;i<4;i++)active|=power[i]>.02f;
        if(root==null)return;root.SetActive(active);if(!active)return;
        for(int i=0;i<4;i++)
        {
            bool lit=power[i]>.02f;blocks[i,0].parent.gameObject.SetActive(lit);
            if(!lit)continue;
            float strength=Mathf.Clamp(power[i],0,1.85f);
            float length=.13f+strength*.34f;float flicker=1+Mathf.Sin(Time.time*33+i*2)*.045f;
            for(int j=0;j<3;j++)
            {
                float width=(.14f-j*.035f)*Mathf.Lerp(.7f,1.1f,Mathf.Clamp01(strength));
                float segment=length/3*flicker;
                blocks[i,j].localScale=new Vector3(width,segment,width);
                blocks[i,j].localPosition=new Vector3(0,-segment*(j+.5f),0);
            }
        }
    }
    public void Dispose()
    {
        if(Application.isPlaying){UnityEngine.Object.Destroy(mesh);UnityEngine.Object.Destroy(hot);UnityEngine.Object.Destroy(cool);}
        else{UnityEngine.Object.DestroyImmediate(mesh);UnityEngine.Object.DestroyImmediate(hot);UnityEngine.Object.DestroyImmediate(cool);}
    }
}
