using System;
using UnityEngine;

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
    [SerializeField] int faction;
    CharacterController controller;
    bool onFoot = true;
    float verticalSpeed, actionUntil;
    string action;
    public Vector3 Velocity { get; private set; }
    public int Health { get; private set; }
    public int MaxHealth => maxHealth;
    public int Faction => faction;
    public bool Alive => Health > 0;
    public bool Grounded => controller.isGrounded;
    public string Pose { get; private set; }
    public event Action Died;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        foreach (var binding in clips) rig.AddClip(binding.clip, binding.pose);
        Heal();
    }

    public void BindAnimation(Animation visual, ClipBinding[] bindings)
    {
        rig = visual;
        clips = bindings;
    }

    public float ClipLength(string pose) => rig != null ? rig[pose]?.length ?? 0 : 0;

    public void Move(Vector3 direction, bool run, bool jump, Vector3 facing, float dt)
    {
        if (!Alive || !controller.enabled) return;
        if (facing.sqrMagnitude > .001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(facing), dt * 900);

        bool grounded = controller.isGrounded;
        if (grounded) verticalSpeed = jump ? Mathf.Sqrt(2 * 23f * jumpHeight) : -2;
        else verticalSpeed = Mathf.Max(-24, verticalSpeed - 23 * dt);
        Vector3 motion = Vector3.ClampMagnitude(direction, 1) * (run ? runSpeed : walkSpeed);
        motion.y = verticalSpeed;
        var collisions = controller.Move(motion * dt);
        if ((collisions & CollisionFlags.Above) != 0) verticalSpeed = Mathf.Min(0, verticalSpeed);
        Velocity = controller.velocity;

        if (Time.time < actionUntil) Play(action);
        else if (!controller.isGrounded) Play(verticalSpeed > 0 ? "Salto" : "Caida");
        else if (direction.sqrMagnitude > .01f) Play(run ? "Carrera" : "Marcha");
        else Play("Reposo");
    }

    public void Gesture(string clip, float duration)
    {
        if (!Alive) return;
        action = clip;
        actionUntil = Time.time + duration;
        Play(clip, true);
    }

    public bool TakeDamage(int damage)
    {
        if (damage <= 0 || !Alive) return false;
        Health = Mathf.Max(0, Health - damage);
        if (Alive) Gesture("Impacto", Mathf.Max(.25f, ClipLength("Impacto")));
        else
        {
            Velocity = Vector3.zero;
            controller.enabled = false;
            Play("Caida final", true);
            Died?.Invoke();
        }
        return true;
    }

    public void RestoreHealth(int amount)
    {
        if (Alive && amount > 0) Health = Mathf.Min(Health + amount, maxHealth);
    }

    public void Heal()
    {
        bool wasDead = !Alive;
        Health = maxHealth;
        if (!wasDead) return;
        controller.enabled = onFoot;
        actionUntil = 0;
        Play("Reposo", true);
    }

    public void Place(Vector3 position, Quaternion rotation)
    {
        controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        controller.enabled = Alive && onFoot;
        verticalSpeed = 0;
        Velocity = Vector3.zero;
        actionUntil = 0;
        if (Alive) Play("Reposo", true);
    }

    public void SetOnFoot(bool value)
    {
        onFoot = value;
        controller.enabled = value && Alive;
        if (rig != null) rig.gameObject.SetActive(value);
    }

    void Play(string clip, bool restart = false)
    {
        if (rig == null || rig[clip] == null || (!restart && Pose == clip)) return;
        Pose = clip;
        if (restart) rig[clip].time = 0;
        rig.CrossFade(clip, .08f);
    }
}
