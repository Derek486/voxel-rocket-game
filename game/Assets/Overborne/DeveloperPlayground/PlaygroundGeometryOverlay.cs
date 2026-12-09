#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

public static class PlaygroundGeometryOverlay
{
    static readonly Color Solid = new(.25f, .9f, 1f, .8f);
    static readonly Color Trigger = new(.56f, .65f, 1f, .85f);
    static readonly Color Hit = new(1f, .53f, .19f, .95f);
    static readonly Vector3[] Corners = new Vector3[8];

    public static void Draw(Camera camera, bool colliders, bool hitboxes)
    {
        Color previous = GUI.color;
        if (colliders)
            foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsSortMode.None))
            {
                if (!c.enabled || (c.bounds.ClosestPoint(camera.transform.position) - camera.transform.position).sqrMagnitude > 48 * 48)
                    continue;
                DrawCollider(camera, c, c.isTrigger ? Trigger : Solid);
            }
        if (hitboxes)
        {
            foreach (var a in Object.FindObjectsByType<GroundActor>(FindObjectsSortMode.None))
                if (a.TryGetComponent<CharacterController>(out var c) && c.enabled)
                    DrawCollider(camera, c, Hit);
            foreach (var bolt in Object.FindObjectsByType<GroundProjectile>(FindObjectsSortMode.None))
                Capsule(camera, bolt.transform.position, bolt.Radius, 0, Hit);
            foreach (var enemy in Object.FindObjectsByType<GroundEnemy>(FindObjectsSortMode.None))
            {
                var (origin, observed, predicted, shot, until) = enemy.DebugLastShot;
                if (Time.time >= until) continue;
                Line(camera, origin, shot, Hit);
                Arrow(camera, observed, predicted - observed, Color.green);
            }
            foreach (var weapon in Object.FindObjectsByType<GroundWeapon>(FindObjectsSortMode.None))
            {
                if (Time.time >= weapon.LastMeleeUntil) continue;
                var a = weapon.LastMeleeOrigin;
                var b = a + weapon.LastMeleeDirection * weapon.MeleeReach;
                Capsule(camera, a, GroundWeapon.MeleeRadius, 0, Hit);
                Capsule(camera, b, GroundWeapon.MeleeRadius, 0, Hit);
                Line(camera, a, b, Hit);
            }
        }
        GUI.color = previous;
    }

    public static void DrawFlight(Camera camera, NaveController ship)
    {
        var previous = GUI.color;
        Vector3 origin = ship.Body.position;
        Arrow(camera, origin, Vector3.ClampMagnitude(ship.Body.linearVelocity * .23f, 5), Solid);
        Arrow(camera, origin, ship.DireccionSolicitada * 3.4f, Color.white);
        Arrow(camera, origin, NaveController.DireccionDeProa(ship.AnguloActual) * 2.3f, Color.green);
        Arrow(camera, origin, NaveController.DireccionDeProa(ship.AnguloObjetivo) * 1.8f, Hit);
        Arrow(camera, origin, NaveController.DireccionDeProa(ship.AnguloReposo) * 1.3f, Trigger);
        GUI.color = previous;
    }

    static void Arrow(Camera camera, Vector3 origin, Vector3 vector, Color color)
    {
        if (vector.sqrMagnitude < .0025f) return;
        Vector3 end = origin + vector;
        Vector3 back = vector.normalized * Mathf.Min(.24f, vector.magnitude * .4f);
        Vector3 side = Vector3.Cross(Vector3.forward, back) * .65f;
        Line(camera, origin, end, color);
        Line(camera, end, end - back + side, color);
        Line(camera, end, end - back - side, color);
    }

    static void DrawCollider(Camera cam, Collider c, Color color)
    {
        if (c is CharacterController character)
        {
            Capsule(cam, character.transform.TransformPoint(character.center), character.radius,
                Mathf.Max(0, character.height * .5f - character.radius), color);
            return;
        }
        if (c is BoxCollider box) Box(cam, c.transform.localToWorldMatrix, new Bounds(box.center, box.size), color);
        else if (c is MeshCollider mesh && mesh.sharedMesh != null)
            Box(cam, c.transform.localToWorldMatrix, mesh.sharedMesh.bounds, color);
        else Box(cam, Matrix4x4.identity, c.bounds, color);
    }

    static void Box(Camera cam, Matrix4x4 matrix, Bounds box, Color color)
    {
        for (int i = 0; i < 8; i++)
            Corners[i] = matrix.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents,
                new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
        for (int i = 0; i < 8; i++)
            for (int bit = 1; bit <= 4; bit <<= 1)
                if ((i & bit) == 0) Line(cam, Corners[i], Corners[i | bit], color);
    }

    static void Capsule(Camera cam, Vector3 center, float radius, float halfSegment, Color color)
    {
        const int segments = 16;
        Vector3 low = center - Vector3.up * halfSegment, high = center + Vector3.up * halfSegment;
        for (int i = 0; i < segments; i++)
        {
            float a = i * 2 * Mathf.PI / segments, b = (i + 1) * 2 * Mathf.PI / segments;
            Vector3 u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * radius;
            Vector3 v = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * radius;
            Line(cam, low + u, low + v, color);
            if (halfSegment > 0)
            {
                Line(cam, high + u, high + v, color);
                if (i % 4 == 0) Line(cam, low + u, high + u, color);
            }
            Vector3 p = new(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0);
            Vector3 q = new(Mathf.Cos(b) * radius, Mathf.Sin(b) * radius, 0);
            var hemisphere = i < segments / 2 ? high : low;
            Line(cam, hemisphere + p, hemisphere + q, color);
            Line(cam, hemisphere + new Vector3(0, p.y, p.x), hemisphere + new Vector3(0, q.y, q.x), color);
        }
    }

    static void Line(Camera cam, Vector3 a, Vector3 b, Color color)
    {
        Vector3 p = cam.WorldToScreenPoint(a), q = cam.WorldToScreenPoint(b);
        if (p.z < cam.nearClipPlane || q.z < cam.nearClipPlane) return;
        Vector2 start = new(p.x, Screen.height - p.y), end = new(q.x, Screen.height - q.y);
        Vector2 delta = end - start;
        var previous = GUI.matrix;
        GUI.color = color;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, start);
        GUI.DrawTexture(new Rect(start.x, start.y, delta.magnitude, 1.4f), Texture2D.whiteTexture);
        GUI.matrix = previous;
    }
}
#endif
