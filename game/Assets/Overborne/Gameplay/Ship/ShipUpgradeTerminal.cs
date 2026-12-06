using UnityEngine;

public sealed class ShipUpgradeTerminal : WorldInteraction
{
    [SerializeField] ShipBoarding boarding;

    public override string Prompt(CrewSession crew) =>
        crew.IsInside(boarding) ? "Ingeniería · mejoras modulares" : null;

    public override void Use(CrewSession crew)
    {
        if (crew.IsInside(boarding)) crew.OpenEngineering(boarding);
    }
}
