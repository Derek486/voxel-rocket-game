using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CoheteVoxelTools
{
    /// <summary>Last A/D attempt in Play Mode, outside Assets and outside player builds.</summary>
    [InitializeOnLoad]
    public static class RocketSteeringLiveDiagnostics
    {
        static double next;
        static NaveController ship;
        [Serializable] class Snapshot
        {
            public string revision="steering-physical-probe-4";
            public float keyboardDirection,inputDirection,appliedDirection,throttle,angularSpeed;
            public bool grounded,verticalLock,gravity,kinematic;
            public int constraints;
            public Vector3 position,inertia;
            public float[] motorPower;
            public Vector3[] motorPoints;
        }
        static RocketSteeringLiveDiagnostics(){EditorApplication.update+=Tick;}
        static void Tick()
        {
            if(!EditorApplication.isPlaying){ship=null;return;}
            if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.25;
            if(ship==null)ship=UnityEngine.Object.FindAnyObjectByType<NaveController>();
            if(ship==null||ship.Body==null)return;
            float keyboard=0;
            if(Keyboard.current!=null)keyboard=(Keyboard.current.dKey.isPressed?1:0)-(Keyboard.current.aKey.isPressed?1:0);
            if(keyboard==0&&Mathf.Abs(ship.DireccionLeida)<.01f)return;
            var rb=ship.Body;
            var data=new Snapshot{keyboardDirection=keyboard,inputDirection=ship.DireccionLeida,
                appliedDirection=ship.DireccionAplicada,throttle=ship.Throttle01,angularSpeed=rb.angularVelocity.z,
                grounded=ship.EnSuelo,verticalLock=ship.TrayectoriaVerticalActiva,gravity=rb.useGravity,
                kinematic=rb.isKinematic,constraints=(int)rb.constraints,position=rb.position,inertia=rb.inertiaTensor,
                motorPower=new float[4],motorPoints=new Vector3[4]};
            for(int i=0;i<4;i++){data.motorPower[i]=ship.PotenciaMotor(i);data.motorPoints[i]=ship.PuntoEmpujeLocal(i);}
            Directory.CreateDirectory("Temp");File.WriteAllText("Temp/rocket-steering-state.json",JsonUtility.ToJson(data,true));
        }
    }
}
