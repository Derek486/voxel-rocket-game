using System;
using UnityEngine;

[DefaultExecutionOrder(-15)]
[RequireComponent(typeof(CharacterController))]
public sealed class GroundActor : MonoBehaviour
{
    [Serializable]
    public struct ClipBinding
    {
        public string pose;
        public AnimationClip clip;
    }

    [SerializeField] Animation rig;
    [SerializeField] ClipBinding[] clips = Array.Empty<ClipBinding>();
    [SerializeField] float walkSpeed = 3.3f, runSpeed = 5.6f, jumpHeight = 1.2f;
    [SerializeField] int maxHealth = 100;
    [SerializeField, Range(0, 1)] float damageReduction;
    [SerializeField] int faction;
    CharacterController controller;
    GroundEnemy enemy;
    bool onFoot = true;
    const float HealDuration = .65f;
    const float Gravity = 23f, TerminalFallSpeed = 24f;
    float verticalSpeed, actionUntil, healUntil;
    AnimationClip healClip;
    string action;
    SurvivalUpgradeDefinition survival;
    public Vector3 Velocity { get; private set; }
    public int Health { get; private set; }
    int bonusMaxHealth;
    public int MaxHealth => maxHealth + (survival?.ExtraHealth ?? 0) + bonusMaxHealth;

    internal void ApplyMaxHealthBoost(int amount)
    {
        bonusMaxHealth += amount;
        RestoreHealth(amount);
    }
    public float DamageReduction => Mathf.Clamp01(damageReduction + (survival?.ExtraResistance ?? 0));
    internal float HealingEfficiency => 1 + (survival?.ExtraHealing ?? 0);
    internal int SurvivalTier { get; private set; } = 1;
    public float MovementSpeed => walkSpeed;
    public PlayerStats Stats => new(MaxHealth, Health, DamageReduction, MovementSpeed);
    public int Faction => faction;
    public bool Alive => Health > 0;
    public bool Healing => Alive && Time.time < healUntil;
    public bool Grounded => controller.isGrounded;
    internal bool Gesturing => Time.time < actionUntil;
    internal Vector3 CombatCenter => transform.TransformPoint(controller.center);
    public Transform VisualRig => rig != null ? rig.transform : transform;
    public string Pose { get; private set; }
    public event Action Died;
    public event Action HealthChanged;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        TryGetComponent(out enemy);
        if (rig != null)
            foreach (var binding in clips) rig.AddClip(binding.clip, binding.pose);
        Heal();
    }

    public void BindAnimation(Animation visual, ClipBinding[] bindings)
    {
        rig = visual;
        clips = bindings;
    }

    public float ClipLength(string pose) => rig != null ? rig[pose]?.length ?? 0 : 0;

    internal void Face(Vector3 direction, float maxDegrees)
    {
        direction.y = 0;
        if (direction.sqrMagnitude > .001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), maxDegrees);
    }

    public void Move(Vector3 direction, bool run, bool jump, Vector3 facing, float dt,
        bool flying = false, float speedMultiplier = 1)
    {
        if (!Alive || !controller.enabled) return;
        Face(facing, dt * 900);

        Vector3 motion = Vector3.ClampMagnitude(direction, 1) * ((run ? runSpeed : walkSpeed) * speedMultiplier);
        if (!flying)
        {
            if (controller.isGrounded) verticalSpeed = jump ? Mathf.Sqrt(2 * Gravity * jumpHeight) : -2;
            else verticalSpeed = Mathf.Max(-TerminalFallSpeed, verticalSpeed - Gravity * dt);
            motion.y = verticalSpeed;
        }
        var collisions = controller.Move(motion * dt);
        if ((collisions & CollisionFlags.Above) != 0) verticalSpeed = Mathf.Min(0, verticalSpeed);
        Velocity = controller.velocity;

        var locomotion = enemy != null || flying ? direction : Vector3.ProjectOnPlane(Velocity, Vector3.up);
        if (Gesturing) Play(action);
        else if (!flying && !controller.isGrounded) Play(verticalSpeed > 0 ? "Salto" : "Caida");
        else if (locomotion.sqrMagnitude > .01f) Play(run ? "Carrera" : "Marcha");
        else Play("Reposo");
    }

    internal Vector3 PredictCombatCenter(float time, GroundWeapon observer)
    {
        Vector3 center = CombatCenter;
        Vector3 planar = Vector3.ProjectOnPlane(Velocity, Vector3.up);
        if (Grounded && planar.sqrMagnitude < .001f) return center;

        Vector3 point = center + planar * time;
        float halfHeight = controller.bounds.extents.y;
        float feet = center.y - halfHeight;
        // On level ground, controller.velocity.y can include the ground adhesion impulse.
        float rise = Grounded ? 0 : Mathf.Max(0, verticalSpeed);
        float apexTime = Mathf.Min(time, rise / Gravity);
        float apex = rise * apexTime - .5f * Gravity * apexTime * apexTime;
        var probe = new Vector3(point.x, feet + apex + controller.stepOffset, point.z);
        bool hasFloor = observer.TryFindFloor(probe, out var floor);
        if (Grounded && hasFloor && Mathf.Abs(floor.y - feet) <= controller.stepOffset)
        {
            point.y = floor.y + halfHeight;
            return point;
        }

        // With no support at the extrapolated position, a grounded target may walk off a ledge.
        float fallTime = Grounded ? time * .5f : time;
        float initialSpeed = Grounded ? 0 : verticalSpeed;
        float acceleratedTime = Mathf.Clamp((initialSpeed + TerminalFallSpeed) / Gravity, 0, fallTime);
        point.y += (initialSpeed - .5f * Gravity * acceleratedTime) * acceleratedTime -
            TerminalFallSpeed * (fallTime - acceleratedTime);
        if (hasFloor && (Grounded || initialSpeed <= Gravity * time) && floor.y <= feet + apex + .05f)
            point.y = Mathf.Max(point.y, floor.y + halfHeight);
        return point;
    }

    public void Gesture(string clip, float duration, float speed = 1, float clipTime = 0)
    {
        if (!Alive || Healing && clip != "Curación") return;
        action = clip;
        actionUntil = Time.time + duration;
        SetGestureSpeed(clip, speed);
        Play(clip, true, clipTime);
    }

    internal void EndGesture(string clip)
    {
        if (action == clip) actionUntil = 0;
    }

    internal float GestureTime(string clip) => rig != null ? rig[clip]?.time ?? 0 : 0;

    internal void SetGestureSpeed(string clip, float speed)
    {
        if (rig != null && rig[clip] != null) rig[clip].speed = speed;
    }

    public bool TakeDamage(int damage) => DamageSystem.Apply(this, damage);

    internal void ApplyDamage(int amount)
    {
        SetHealth(Health - amount);
        if (!Alive)
        {
            actionUntil = healUntil = 0;
            Velocity = Vector3.zero;
            controller.enabled = false;
            Play("Caida final", true);
            Died?.Invoke();
        }
    }

    internal bool ReceiveImpact(float poiseDamage, bool damagedHealth)
    {
        if (enemy != null) return enemy.ReceiveImpact(poiseDamage);
        if (damagedHealth) Gesture("Impacto", Mathf.Max(.25f, ClipLength("Impacto")));
        return false;
    }

    public void RestoreHealth(int amount)
    {
        if (Alive && amount > 0) SetHealth(Health + Mathf.Min(amount, MaxHealth - Health));
    }

    internal void UseMedkit(int amount)
    {
        if (onFoot && rig != null)
        {
            if (healClip == null) BuildHealClip();
            Gesture("Curación", HealDuration);
        }
        healUntil = Time.time + HealDuration;
        RestoreHealth(Mathf.RoundToInt(amount * HealingEfficiency));
    }

    public void SetSurvivalTier(int tier, SurvivalUpgradeDefinition upgrade)
    {
        SurvivalTier = tier;
        survival = upgrade;
        SetHealth(Health);
    }

    internal (int health, float resistance, float healing) SurvivalStats(SurvivalUpgradeDefinition upgrade) =>
        (maxHealth + upgrade.ExtraHealth, Mathf.Clamp01(damageReduction + upgrade.ExtraResistance), 1 + upgrade.ExtraHealing);

    internal void SampleIdle(GameObject visual) => rig?["Reposo"]?.clip.SampleAnimation(visual, 0);

    void BuildHealClip()
    {
        rig["Reposo"]?.clip.SampleAnimation(rig.gameObject, 0);
        healClip = new AnimationClip { name = "Curación", legacy = true, wrapMode = WrapMode.Once };
        AnimateBone("spine", 16);
        AnimateBone("upper_arm.R", -32);
        AnimateBone("forearm.R", -65);
        AnimateBone("upper_arm.L", -25);
        AnimateBone("forearm.L", -48);
        healClip.EnsureQuaternionContinuity();
        rig.AddClip(healClip, healClip.name);

        void AnimateBone(string name, float angle)
        {
            var bone = CombatVisuals.FindBone(rig.transform, name);
            if (bone == null) return;
            string path = bone.name;
            for (var parent = bone.parent; parent != rig.transform; parent = parent.parent) path = parent.name + "/" + path;
            Quaternion rest = bone.localRotation;
            Quaternion raised = rest * Quaternion.AngleAxis(angle, bone.InverseTransformDirection(transform.right));
            const string channels = "xyzw";
            for (int i = 0; i < channels.Length; i++)
                healClip.SetCurve(path, typeof(Transform), $"localRotation.{channels[i]}",
                    new AnimationCurve(new Keyframe(0, rest[i]), new Keyframe(.21f, raised[i]),
                        new Keyframe(.40f, raised[i]), new Keyframe(HealDuration, rest[i])));
        }
    }

    public void Heal() => LoadHealth(MaxHealth);

    internal void ConfigureEnemy(int health, float speed)
    {
        maxHealth = health;
        walkSpeed = speed;
        Heal();
    }

    internal void LoadHealth(int value)
    {
        bool wasAlive = Alive;
        SetHealth(value);
        if (Healing) actionUntil = 0;
        healUntil = 0;
        controller.enabled = Alive && onFoot;
        if (wasAlive != Alive)
        {
            Velocity = Vector3.zero;
            actionUntil = 0;
            Play(Alive ? "Reposo" : "Caida final", true);
        }
    }

    void SetHealth(int value)
    {
        int next = Mathf.Clamp(value, 0, MaxHealth);
        if (next == Health) return;
        Health = next;
        HealthChanged?.Invoke();
    }

    public void Place(Vector3 position, Quaternion rotation)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        controller.enabled = Alive && onFoot;
        verticalSpeed = 0;
        Velocity = Vector3.zero;
        actionUntil = healUntil = 0;
        if (Alive) Play("Reposo", true);
    }

    public void SetOnFoot(bool value)
    {
        onFoot = value;
        controller.enabled = value && Alive;
        if (rig != null) rig.gameObject.SetActive(value);
    }

    void Play(string clip, bool restart = false, float clipTime = 0)
    {
        if (rig == null || rig[clip] == null || (!restart && Pose == clip)) return;
        Pose = clip;
        rig.CrossFade(clip, .08f);
        if (restart) rig[clip].time = clipTime;
    }

    void OnDestroy()
    {
        if (healClip != null) Destroy(healClip);
    }
}
