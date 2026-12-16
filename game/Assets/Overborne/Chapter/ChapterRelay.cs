using UnityEngine;

public sealed class ChapterRelay : WorldInteraction
{
    [SerializeField] ChapterSession chapter;
    [SerializeField] ChapterLocation location;
    [SerializeField] string beatId, caption;
    public string Id => beatId;

    public override string Prompt(CrewSession crew)
    {
        return crew.CanExplore && chapter.CanUse(location, beatId) ? caption : null;
    }

    public override void Use(CrewSession crew)
    {
        if (crew.CanExplore && !crew.InputBlocked) chapter.ReadRelay(location, beatId);
    }
}
