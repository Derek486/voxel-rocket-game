using UnityEngine;

// Directional lower-body layer for Bel's Legacy rig. The base clips still animate
// the pelvis and torso; each leg follows a stance/swing cycle in the movement direction.
internal sealed class GroundAimLocomotion
{
    const float Stance = .58f;
    readonly Transform body, pelvis;
    readonly Leg left, right;
    float phase, weight, hipDrop, gaitSpeed;
    Vector3 gaitDirection, pelvisPose;
    bool pelvisAdjusted;

    internal GroundAimLocomotion(Transform body, Transform rig)
    {
        this.body = body;
        pelvis = CombatVisuals.FindBone(rig, "pelvis");
        left = Leg.Find(body, rig, "L");
        right = Leg.Find(body, rig, "R");
    }

    internal void Restore()
    {
        left?.Restore();
        right?.Restore();
        if (!pelvisAdjusted) return;
        pelvis.localPosition = pelvisPose;
        pelvisAdjusted = false;
    }

    internal void Reset()
    {
        Restore();
        phase = weight = hipDrop = gaitSpeed = 0;
        gaitDirection = Vector3.zero;
    }

    internal void Apply(bool aimingOnGround, Vector3 velocity, float dt)
    {
        if (left == null || right == null || pelvis == null) return;
        velocity.y = 0;
        float speed = velocity.magnitude;
        bool moving = speed > .04f;
        if (weight == 0 && moving)
        {
            gaitDirection = velocity / speed;
            gaitSpeed = speed;
        }
        weight = Mathf.MoveTowards(weight, aimingOnGround && moving ? 1 : 0, dt / .12f);
        if (weight <= 0) return;

        float blend = 1 - Mathf.Exp(-22 * dt);
        if (moving) gaitDirection = Vector3.Lerp(gaitDirection, velocity / speed, blend);
        gaitSpeed = Mathf.Lerp(gaitSpeed, speed, blend);
        Vector3 direction = body.InverseTransformDirection(gaitDirection);
        float lateral = Mathf.Abs(direction.x);
        float stride = Mathf.Clamp(.40f + .068f * gaitSpeed, .58f, .78f) * (1 - .20f * lateral);
        if (moving)
        {
            // In stance the foot moves against the displacement at the actor's speed.
            phase = Mathf.Repeat(phase + speed * dt * Stance / stride, 1);
        }
        Vector3 travel = direction * stride;
        float width = .11f * lateral;
        Vector3 leftFoot = left.Target(body, Step(phase, travel), width);
        Vector3 rightFoot = right.Target(body, Step(Mathf.Repeat(phase + .5f, 1), travel), width);
        // Give the legs enough reach to plant the boots without lengthening the bones.
        float drop = Mathf.Clamp(Mathf.Max(left.RequiredHipDrop(leftFoot), right.RequiredHipDrop(rightFoot)), .06f, .18f);
        hipDrop = Mathf.Lerp(hipDrop, drop, blend);
        pelvisPose = pelvis.localPosition;
        pelvisAdjusted = true;
        pelvis.position -= Vector3.up * (hipDrop * weight);
        left.Apply(body, leftFoot, weight);
        right.Apply(body, rightFoot, weight);
    }

    static Vector3 Step(float cycle, Vector3 travel)
    {
        if (cycle < Stance) return travel * (.5f - cycle / Stance);
        float swing = (cycle - Stance) / (1 - Stance);
        return travel * (Mathf.SmoothStep(0, 1, swing) - .5f) +
            Vector3.up * (.16f * Mathf.Sin(Mathf.PI * swing));
    }

    sealed class Leg
    {
        readonly Transform thigh, shin, boot;
        readonly Vector3 restFoot;
        readonly Quaternion restRotation;
        readonly float upperLength, lowerLength;
        Quaternion thighPose, shinPose, bootPose;
        bool adjusted;

        internal static Leg Find(Transform body, Transform rig, string side)
        {
            var thigh = CombatVisuals.FindBone(rig, "thigh." + side, "thigh_" + side);
            var shin = CombatVisuals.FindBone(rig, "shin." + side, "shin_" + side);
            var boot = CombatVisuals.FindBone(rig, "boot." + side, "boot_" + side);
            return thigh != null && shin != null && boot != null ? new Leg(body, thigh, shin, boot) : null;
        }

        Leg(Transform body, Transform thigh, Transform shin, Transform boot)
        {
            this.thigh = thigh;
            this.shin = shin;
            this.boot = boot;
            restFoot = body.InverseTransformPoint(boot.position);
            restRotation = Quaternion.Inverse(body.rotation) * boot.rotation;
            upperLength = Vector3.Distance(thigh.position, shin.position);
            lowerLength = Vector3.Distance(shin.position, boot.position);
        }

        internal void Restore()
        {
            if (!adjusted) return;
            thigh.localRotation = thighPose;
            shin.localRotation = shinPose;
            boot.localRotation = bootPose;
            adjusted = false;
        }

        internal Vector3 Target(Transform body, Vector3 step, float width) =>
            body.TransformPoint(restFoot + step + Vector3.right * (width * Mathf.Sign(restFoot.x)));

        internal float RequiredHipDrop(Vector3 target)
        {
            Vector3 offset = thigh.position - target;
            float length = upperLength + lowerLength - .012f;
            float rise = Mathf.Sqrt(Mathf.Max(0, length * length - offset.x * offset.x - offset.z * offset.z));
            return offset.y - rise;
        }

        internal void Apply(Transform body, Vector3 target, float weight)
        {
            thighPose = thigh.localRotation;
            shinPose = shin.localRotation;
            bootPose = boot.localRotation;
            adjusted = true;

            Vector3 hip = thigh.position;
            // Solve a two-bone leg against the planted ankle, keeping the knee facing forward.
            Vector3 axis = (target - hip).normalized;
            float reach = Mathf.Clamp(Vector3.Distance(hip, target),
                Mathf.Abs(upperLength - lowerLength) + .001f, upperLength + lowerLength - .001f);
            Vector3 bend = Vector3.ProjectOnPlane(body.forward, axis).normalized;
            float along = (reach * reach + upperLength * upperLength - lowerLength * lowerLength) / (2 * reach);
            Vector3 knee = hip + axis * along + bend * Mathf.Sqrt(Mathf.Max(0, upperLength * upperLength - along * along));
            Vector3 ankle = hip + axis * reach;

            PointAt(thigh, shin, knee);
            PointAt(shin, boot, ankle);
            boot.rotation = body.rotation * restRotation;
            thigh.localRotation = Quaternion.Slerp(thighPose, thigh.localRotation, weight);
            shin.localRotation = Quaternion.Slerp(shinPose, shin.localRotation, weight);
            boot.localRotation = Quaternion.Slerp(bootPose, boot.localRotation, weight);
        }

        static void PointAt(Transform joint, Transform child, Vector3 target) =>
            joint.rotation = Quaternion.FromToRotation(child.position - joint.position, target - joint.position) * joint.rotation;
    }
}
