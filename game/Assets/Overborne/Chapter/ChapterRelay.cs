using UnityEngine;

public sealed class ChapterRelay : WorldInteraction
{
    [SerializeField] ChapterSession chapter;
    [SerializeField] ChapterLocation location;
    [SerializeField] string transmission;

    public override string Prompt(CrewSession crew)
    {
        if (!crew.CanExplore) return null;
        if (!chapter.EncounterComplete(location)) return "Enlace bloqueado · despeja el perímetro";
        if (chapter.HasSignal(location)) return "Repetir transmisión";
        return location.final ? "Abrir el Umbral" : "Leer transmisión";
    }

    public override void Use(CrewSession crew)
    {
        if (crew.CanExplore && chapter.EncounterComplete(location)) chapter.ReadRelay(location, transmission);
    }
}
