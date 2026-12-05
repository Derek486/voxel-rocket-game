using System;
using UnityEngine;

/// <summary>Estelas de motor y partículas de corrección sin masa ni colisiones.</summary>
public sealed class RocketThrusterEffects : IDisposable
{
    readonly GameObject root;
    readonly Transform[,] blocks = new Transform[4,3];
    readonly Mesh mesh;
    readonly Material hot, cool;
    readonly ParticleSystem[,] correctionJets = new ParticleSystem[2, 2];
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
        for (int giro = 0; giro < 2; giro++)
        for (int extremo = 0; extremo < 2; extremo++)
        {
            float y = extremo == 0 ? 1 : -1;
            float x = giro == 0 ? y : -y;
            var port = new GameObject($"Corrección_{giro}_{extremo}");
            port.transform.SetParent(ship.parent, false);
            port.transform.SetLocalPositionAndRotation(new Vector3(x * .44f, y * .8f, -.26f),
                Quaternion.LookRotation(Vector3.right * x, Vector3.up));
            var jets = port.AddComponent<ParticleSystem>();
            jets.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = jets.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.14f, .28f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.7f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(.035f, .08f);
            main.maxParticles = 20;
            var emission = jets.emission;
            emission.rateOverTime = 0;
            var shape = jets.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.radius = .035f;
            shape.angle = 9f;
            var renderer = port.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = mesh;
            renderer.sharedMaterial = hot;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            correctionJets[giro, extremo] = jets;
        }
    }
    static Material MakeMaterial(Shader shader,Color color)
    {
        var m=new Material(shader){name="Runtime_EnginePlume",hideFlags=HideFlags.DontSave};
        m.SetColor("_BaseColor",color);
        if(m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*1.6f);}
        return m;
    }
    public void Update(float power, float correction)
    {
        if (root == null) return;
        for (int i = 0; i < 2; i++)
        for (int j = 0; j < 2; j++)
        {
            var jets = correctionJets[i, j];
            float strength = i == 0 ? correction : -correction;
            var emission = jets.emission;
            emission.rateOverTime = 38f * Mathf.Max(0, strength);
            if (strength > .03f && !jets.isPlaying) jets.Play();
            if (strength <= .03f && jets.isPlaying) jets.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        bool active = power > .02f;
        root.SetActive(active);
        if (!active) return;
        float strengthMain = Mathf.Clamp(power, 0f, 1.85f);
        for(int i=0;i<4;i++)
        {
            float length=.04f+strengthMain*.43f;float flicker=1+Mathf.Sin(Time.time*33+i*2)*.045f;
            for(int j=0;j<3;j++)
            {
                float width=(.14f-j*.035f)*Mathf.Lerp(.36f,1.1f,Mathf.Clamp01(strengthMain));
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
