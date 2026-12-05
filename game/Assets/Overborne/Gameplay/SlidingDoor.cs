using UnityEngine;

public sealed class SlidingDoor : WorldInteraction
{
    [SerializeField] Animation motion;
    [SerializeField] BoxCollider closedVolume;
    [SerializeField] AudioSource sound;
    public bool Open { get; private set; }

    public override string Prompt(CrewSession crew) => Open ? "Cerrar compuerta" : "Abrir compuerta";

    public override void Use(CrewSession crew)
    {
        if (Open)
        {
            var t = closedVolume.transform;
            Vector3 half = Vector3.Scale(t.lossyScale, closedVolume.size) * .5f;
            foreach (var c in Physics.OverlapBox(t.TransformPoint(closedVolume.center), half, t.rotation))
                if (c.GetComponentInParent<GroundActor>() != null)
                {
                    crew.Notify("Umbral ocupado");
                    return;
                }
        }
        Open = !Open;
        var clip = motion[Open ? "Abrir" : "Cerrar"];
        var previous = motion[Open ? "Cerrar" : "Abrir"];
        clip.time = previous.enabled ? clip.length - Mathf.Clamp(previous.time, 0, clip.length) : 0;
        motion.Play(clip.name);
        if (sound != null) sound.Play();
    }

    public void ResetDoor()
    {
        Open = false;
        motion.Stop();
        motion.GetClip("Abrir").SampleAnimation(motion.gameObject, 0);
    }
}
