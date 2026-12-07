using UnityEngine;

public sealed class CabinTerminal : WorldInteraction
{
    public enum Function { Cargo, Cockpit, Exit }
    [SerializeField] ShipBoarding boarding;
    [SerializeField] Function function;

    public override string Prompt(CrewSession crew)
    {
        if (!crew.IsInside(boarding) || function == Function.Cargo) return null;
        return function == Function.Cockpit ? "Volver a los mandos" : "Salir a pie";
    }

    public override void Use(CrewSession crew)
    {
        if (!crew.IsInside(boarding)) return;
        if (function == Function.Cockpit) crew.TakeControls(boarding);
        else if (function == Function.Exit) crew.Disembark();
    }
}
