using UnityEngine;

public sealed class StatusTerminal : WorldInteraction
{
    [SerializeField] string title = "Terminal de servicio";
    [SerializeField] SlidingDoor door;
    [SerializeField] NaveController ship;

    public override string Prompt(CrewSession crew) => $"Consultar {title}";

    public override void Use(CrewSession crew)
    {
        string gate = door == null ? "" : door.Open ? " · compuerta abierta" : " · compuerta cerrada";
        string fuel = ship == null ? "" : $" · combustible {Mathf.CeilToInt(ship.Fuel01 * 100)}%";
        crew.Notify($"Vida {crew.Actor.Health}/{crew.Actor.MaxHealth}{gate}{fuel}");
    }
}
