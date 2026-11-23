using System;
using UnityEngine;
class GroundProbeChecks
{
    static int count;
    static void Check(bool value,string name){if(!value)throw new Exception(name);Console.WriteLine("PASS "+name);count++;}
    static int Main()
    {
        try
        {
            var foot=new Bounds(new Vector3(0,-.71f,0),new Vector3(.77f,.28f,.77f));
            var ground=RocketGroundProbeMath.WorldBounds(foot,Vector3.one,new Vector3(0,.977f,0),Quaternion.identity);
            Check(Math.Abs(ground.min.y-.127f)<.00001f,"physical feet start near platform");
            var airborne=RocketGroundProbeMath.WorldBounds(foot,Vector3.one,new Vector3(0,10,0),Quaternion.identity);
            Check(airborne.min.y>9,"airborne probe follows Rigidbody instead of stale launch renderer");
            Check(airborne.min.y-.125f>.06f,"stale grounded state cannot block steering at altitude");
            var q=new Quaternion(0,0,(float)Math.Sqrt(.5),(float)Math.Sqrt(.5));
            var rotated=RocketGroundProbeMath.WorldBounds(foot,Vector3.one,new Vector3(0,10,0),q);
            Check(Math.Abs(rotated.min.y-9.615f)<.00001f,"probe uses actual body rotation");
            var moved=RocketGroundProbeMath.WorldBounds(foot,Vector3.one,new Vector3(4,7,-2),Quaternion.identity);
            Check(Math.Abs(moved.center.x-4)<.00001f && Math.Abs(moved.center.z+2)<.00001f,"probe tracks lateral physical pose");
            Console.WriteLine("GROUND_PROBE_CHECKS_PASS "+count);return 0;
        }
        catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
