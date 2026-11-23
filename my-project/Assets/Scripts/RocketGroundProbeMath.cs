using UnityEngine;

/// <summary>Derives support-query bounds from physics state, independent of render interpolation.</summary>
public static class RocketGroundProbeMath
{
    public static Bounds WorldBounds(Bounds local, Vector3 scale, Vector3 position, Quaternion rotation)
    {
        Vector3 e=Vector3.Scale(local.extents,new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)));
        Vector3 x=rotation*Vector3.right*e.x,y=rotation*Vector3.up*e.y,z=rotation*Vector3.forward*e.z;
        Vector3 extents=new Vector3(Mathf.Abs(x.x)+Mathf.Abs(y.x)+Mathf.Abs(z.x),
            Mathf.Abs(x.y)+Mathf.Abs(y.y)+Mathf.Abs(z.y),Mathf.Abs(x.z)+Mathf.Abs(y.z)+Mathf.Abs(z.z));
        return new Bounds(position+rotation*Vector3.Scale(local.center,scale),extents*2);
    }
}
