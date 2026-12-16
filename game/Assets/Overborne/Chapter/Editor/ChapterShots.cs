using System.Linq;
using UnityEngine;
using static PlaygroundFactory;
using Shot = ChapterTableau.Scene;

internal sealed partial class ChapterBuilder
{
    static Transform Cast(Transform parent, string actor, string model, Vector3 at, float yaw)
    {
        var pivot = Group(parent, actor, at);
        pivot.localRotation = Quaternion.Euler(0, yaw, 0);
        var rig = new PlaygroundFactory().InstantiateModel(model, pivot, "Rig voxel", reuseMaterials: true);
        if (rig.TryGetComponent<Animation>(out var animation)) animation.enabled = false;
        var idle = UnityEditor.AnimationUtility.GetAnimationClips(rig).FirstOrDefault(clip => clip.name == "Idle");
        if (idle) idle.SampleAnimation(rig, 0);
        return pivot;
    }

    void Tableau(ChapterLocation zone, string key, Shot scene)
    {
        var beat = zone.beats.Single(b => b.id == zone.id + "." + key);
        var stage = Group(zone.transform, "Plano · " + beat.id, new(0,130,0));
        var shot = beat.shot = stage.gameObject.AddComponent<ChapterTableau>();
        shot.scene = scene;
        bool warm = scene is Shot.Capture or Shot.Memory;
        var accent = warm ? amber : scene == Shot.Cabin ? cyan : violet;
        Cube(stage,"Suelo",new(0,-.14f,0),new(17,.28f,10),deck);
        Cube(stage,"Panel",new(0,1.9f,3.1f),new(17,5,.25f),steel);
        for (int i = -4; i <= 4; i++)
        {
            float x = i * 1.55f;
            Cube(stage,"Costilla",new(x,1.9f,2.82f),new(.13f,4,.22f),trim);
            Cube(stage,"Baliza",new(x+.78f,2.45f,2.8f),new(.94f,.07f,.11f),accent);
            Cube(stage,"Zócalo",new(x+.78f,.36f,2.71f),new(1.4f,.64f,.24f),warm ? rust : basalt);
        }
        LightAt(stage,new(-2,2.8f,-1.7f),new Color(.96f,.75f,.55f),6,6);
        LightAt(stage,new(1,2,1.1f),accent.color,6,6);
        shot.bel = Cast(stage, "Bel", "Piloto_Rebelde", new(-.64f,0,0), 111);
        shot.shoulders = shot.bel.GetComponentsInChildren<Transform>().Where(b =>
            b.name is "upper_arm.R" or "upper_arm.L" or "upper_arm_R" or "upper_arm_L").ToArray();
        shot.ren = Civilian(stage,"Ren",new(.61f,0,0),rust,.93f);
        shot.ren.localRotation = Quaternion.Euler(0,-110,0);
        switch (scene)
        {
            case Shot.Capture:
                shot.prop = Cast(stage,"Custodio","Penitent_Watcher",new(4.5f,0,0),-94);
                Cube(stage,"Transmisor",new(.7f,.61f,1.25f),new(1.4f,1.22f,.56f),trim);
                Cube(stage,"Señal",new(.7f,.88f,.93f),new(.93f,.3f,.13f),cyan);
                Cube(stage,"Mástil",new(1,2.55f,1.3f),new(.09f,2.8f,.09f),ivory);
                for (int i = 0; i < 4; i++)
                    Cube(stage,"Dipolo",new(1,2.18f+i*.36f,1.3f),new(1.85f-.35f*i,.08f,.09f),ivory);
                break;
            case Shot.Memory:
                shot.bel.localScale = Vector3.one * .86f;
                shot.ren.localScale = Vector3.one * .66f;
                shot.prop = Group(stage,"Última ración",Vector3.zero);
                Cube(shot.prop,"Envoltorio",Vector3.zero,new(.34f,.09f,.21f),ivory);
                Cube(shot.prop,"Pan",new(0,.067f,0),new(.28f,.086f,.15f),amber);
                Cube(stage,"Mesa",new(0,.58f,-.24f),new(.81f,.13f,1),trim);
                Cube(stage,"Pie",new(0,.27f,-.24f),new(.17f,.58f,.23f),steel);
                break;
            case Shot.Reunion:
                shot.prop = Group(stage,"Puerta de la celda",Vector3.zero);
                for (int i = 0; i < 5; i++)
                    Cube(shot.prop,"Reja",new(0,1.45f,i*.52f-.93f),new(.11f,2.9f,.12f),trim);
                Sign(stage,"14",1.5f,1.55f,2.8f,violet);
                break;
            case Shot.Cabin:
                for (int i = -1; i <= 1; i += 2)
                {
                    Cube(stage,"Mamparo",new(i*2.26f,1.26f,.52f),new(1.4f,2.52f,1.6f),deck);
                    Cube(stage,"Marco de la escotilla",new(0,1.42f,i*.74f),new(.14f,2.84f,.18f),trim);
                    Cube(stage,"Luz de la escotilla",new(0,1.42f,i*.85f),new(.04f,2.67f,.03f),cyan);
                }
                Cube(stage,"Cristal de separación",new(0,.43f,0),new(.14f,.86f,1.52f),steel);
                for (int i = 0; i < 5; i++)
                    Cube(stage,"Mandos",new(-1.72f+i*.1f,1.12f,-.35f),new(.06f,.045f,.12f),i%2==0 ? amber : cyan);
                Cube(stage,"Consola",new(-1.51f,.54f,-.36f),new(.66f,1.09f,.84f),trim);
                Cube(stage,"Dispositivo",new(.76f,.75f,-.3f),new(.21f,.32f,.1f),steel);
                Cube(stage,"Archivo",new(.76f,.81f,-.37f),new(.14f,.11f,.05f),cyan);
                break;
        }
        stage.gameObject.SetActive(false);
    }
}
