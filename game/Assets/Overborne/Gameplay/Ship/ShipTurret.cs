using System;
using UnityEngine;

internal sealed class ShipTurret
{
    const float DeployTime = .24f;
    const float RetractTime = .12f;
    const float DeckDeadband = .08f;
    const float MountDepth = 2.14f;

    readonly Transform hull, bay, leftDoor, rightDoor;
    readonly ShipModuleVisual module;
    readonly AudioSource effects;
    readonly Barrel[] barrels;
    bool belowDeck;
    float deployment, recoil;
    int nextBarrel;

    internal bool Ready { get; private set; }
    internal Color Signal => module.Signal;

    sealed class Barrel
    {
        internal readonly Transform Pivot, Muzzle;
        internal readonly Vector3 RestPosition, AxisOffset;
        internal readonly Quaternion RestRotation;
        internal readonly float AlongHull;

        internal Barrel(Transform hull, Transform pivot, Transform muzzle)
        {
            Muzzle = muzzle;
            Pivot = pivot;
            RestPosition = Pivot.localPosition;
            RestRotation = Pivot.localRotation;
            AlongHull = hull.InverseTransformPoint(Pivot.position).x;
            var emitter = Pivot.InverseTransformPoint(muzzle.position);
            AxisOffset = new Vector3(0, emitter.y, emitter.z);
        }
    }

    internal ShipTurret(Transform hull, ShipModuleVisual module, AudioSource effects)
    {
        this.hull = hull;
        this.module = module;
        this.effects = effects;
        barrels = Array.ConvertAll(module.Muzzles, muzzle =>
        {
            var pivot = Array.Find(module.Recoil, muzzle.IsChildOf) ?? muzzle.parent;
            if (pivot == module.transform)
            {
                pivot = CombatVisuals.Anchor(module.transform, "Eje del cañón", muzzle.position, muzzle.rotation);
                muzzle.SetParent(pivot, true);
            }
            return new Barrel(hull, pivot, muzzle);
        });
        bay = new GameObject("Compuerta inferior del cañón").transform;
        bay.SetParent(module.transform, false);
        var material = module.GetComponentInChildren<Renderer>(true)?.sharedMaterial;
        leftDoor = CombatVisuals.Voxel(bay, "Panel izquierdo", Vector3.zero, new Vector3(.45f, .12f, .52f), material).transform;
        rightDoor = CombatVisuals.Voxel(bay, "Panel derecho", Vector3.zero, new Vector3(.45f, .12f, .52f), material).transform;
        bay.gameObject.SetActive(false);
    }

    internal void Aim(Ray? pointer, float dt)
    {
        if (pointer is not Ray ray || !AtDepth(ray, hull.position.z, out var point))
        {
            if (bay.gameObject.activeSelf)
            {
                foreach (var barrel in barrels)
                    barrel.Pivot.SetLocalPositionAndRotation(barrel.RestPosition, barrel.RestRotation);
                bay.gameObject.SetActive(false);
            }
            Ready = belowDeck = false;
            deployment = recoil = 0;
            return;
        }

        // Use the hull's deck even while the flight presentation rolls to face the other way.
        float elevation = Vector2.Dot(point - hull.position, hull.up);
        belowDeck = elevation < (belowDeck ? DeckDeadband : -DeckDeadband);
        deployment = Mathf.MoveTowards(deployment, belowDeck ? 1 : 0, dt / (belowDeck ? DeployTime : RetractTime));
        Ready = deployment == (belowDeck ? 1 : 0);
        recoil = Mathf.MoveTowards(recoil, 0, dt * 5);

        var bow = (Vector2)hull.right;
        Quaternion bowRotation = Rotation(bow);
        bay.gameObject.SetActive(true);
        float bayCenter = (barrels[0].AlongHull + barrels[^1].AlongHull) * .5f;
        bay.SetPositionAndRotation(hull.TransformPoint(bayCenter, -.62f, 0) + Vector3.back * (MountDepth - .12f),
            bowRotation);
        float separation = .23f + .36f * Mathf.SmoothStep(0, 1, deployment);
        leftDoor.localPosition = Vector3.left * separation;
        rightDoor.localPosition = Vector3.right * separation;

        float height = Mathf.SmoothStep(.94f, -1.02f, deployment);
        for (int i = 0; i < barrels.Length; i++)
        {
            var barrel = barrels[i];
            float offset = i * .12f * (1 - 2 * deployment);
            Vector3 axis = hull.TransformPoint(barrel.AlongHull, height + offset, 0) + Vector3.back * (MountDepth + i * .25f);
            AtDepth(ray, axis.z, out var aimPoint);
            Vector2 direction = aimPoint - axis;
            Quaternion rotation = direction.sqrMagnitude > .0001f ? Rotation(direction) : bowRotation;
            var pivot = axis - rotation * (barrel.AxisOffset + Vector3.right * (recoil * .19f));
            barrel.Pivot.SetPositionAndRotation(pivot, rotation);
        }
    }

    internal void Shoot(out Vector3 muzzle, out Vector3 direction)
    {
        var barrel = barrels[nextBarrel];
        nextBarrel = (nextBarrel + 1) % barrels.Length;
        muzzle = barrel.Muzzle.position;
        direction = barrel.Pivot.right;
        recoil = 1;
        if (effects != null && module.Sound != null) effects.PlayOneShot(module.Sound, ChapterSound.EffectGain);
    }

    static Quaternion Rotation(Vector2 direction) =>
        Quaternion.AngleAxis(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, Vector3.forward);

    static bool AtDepth(Ray ray, float z, out Vector3 point)
    {
        var plane = new Plane(Vector3.forward, new Vector3(0, 0, z));
        bool intersects = plane.Raycast(ray, out float distance);
        point = ray.GetPoint(distance);
        return intersects;
    }
}
