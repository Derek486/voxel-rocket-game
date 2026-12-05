using UnityEngine;

public sealed class CabinTerminal : WorldInteraction
{
    public enum Function { Cargo, Cockpit, Exit }
    [SerializeField] ShipBoarding boarding;
    [SerializeField] Function function;

    public override string Prompt(CrewSession crew)
    {
        if (!crew.IsInside(boarding)) return null;
        return function switch
        {
            Function.Cargo => "Abrir almacenamiento de la nave",
            Function.Cockpit => "Volver a los mandos",
            _ => "Salir a pie"
        };
    }

    public override void Use(CrewSession crew)
    {
        if (!crew.IsInside(boarding)) return;
        if (function == Function.Cargo) crew.OpenCargo(boarding);
        else if (function == Function.Cockpit) crew.TakeControls(boarding);
        else crew.Disembark();
    }
}
