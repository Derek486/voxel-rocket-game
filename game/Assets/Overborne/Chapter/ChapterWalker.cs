using UnityEngine;

// En la Ciudadela sólo anima un recorrido seguro. En el epílogo sigue a GroundActor.
public sealed class ChapterWalker : MonoBehaviour
{
    public Transform[] limbs;
    public Vector3[] path = System.Array.Empty<Vector3>();
    float cycle, stride;
    int next;
    Quaternion rest;
    GroundActor actor;

    void Awake() => rest = transform.localRotation;

    internal void Travel()
    {
        next = 1;
        transform.localPosition = path[0];
    }

    internal void Arrive()
    {
        next = path.Length;
        transform.SetLocalPositionAndRotation(path[^1], rest);
        stride = 0;
        Swing(0);
    }

    internal void Embark(Vector3 boarding, float elapsed)
    {
        var start = transform.parent.TransformPoint(path[^1]);
        var progress = Mathf.Clamp01(elapsed * 3.3f / Mathf.Max(.1f, Vector3.Distance(start, boarding)));
        transform.position = Vector3.Lerp(start, boarding, progress);
        transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(boarding - start, Vector3.up));
        Swing(26 * Mathf.Sin(elapsed * 10));
        if (progress >= 1) gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (Time.deltaTime == 0) return;
        float speed;
        if (path.Length > 0)
        {
            if (next == 0 || next >= path.Length) return;
            speed = 4.8f;
            var at = transform.localPosition;
            var direction = Vector3.ProjectOnPlane(path[next] - at, Vector3.up);
            if (direction.sqrMagnitude > .001f)
                transform.localRotation = Quaternion.RotateTowards(transform.localRotation,
                    Quaternion.LookRotation(direction), 540 * Time.deltaTime);
            transform.localPosition = Vector3.MoveTowards(at, path[next], speed * Time.deltaTime);
            if (transform.localPosition == path[next] && ++next == path.Length) { Arrive(); return; }
        }
        else
        {
            if (!actor) actor = GetComponentInParent<GroundActor>();
            if (!actor) return;
            speed = actor.Grounded ? Vector3.ProjectOnPlane(actor.Velocity, Vector3.up).magnitude : 0;
        }
        cycle += speed * Time.deltaTime * 3;
        stride = Mathf.MoveTowards(stride, Mathf.Clamp01(speed / 3.3f), 6 * Time.deltaTime);
        Swing(Mathf.Sin(cycle) * stride * 29);
    }

    void Swing(float swing)
    {
        for (int i = 0; i < limbs.Length; i++)
            limbs[i].localRotation = Quaternion.Euler(i is 0 or 3 ? swing : -swing, 0, 0);
    }
}
