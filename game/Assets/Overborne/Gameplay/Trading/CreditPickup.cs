using UnityEngine;

[RequireComponent(typeof(Collider))]
public sealed class CreditPickup : WorldInteraction
{
    [SerializeField] string rewardId;
    [SerializeField, Min(1)] int amount = 1;
    [SerializeField] bool physicalPresentation;

    void Awake()
    {
        if (!physicalPresentation) PickupPresentation.Attach(transform);
    }

    public override string Prompt(CrewSession crew) => crew.CanExplore && !crew.HomeShip.HasCreditReward(rewardId)
        ? $"Recoger {amount} CR" : null;

    public override void Use(CrewSession crew)
    {
        if (!crew.CanExplore || crew.InputBlocked || crew.HomeShip.HasCreditReward(rewardId)) return;
        if (crew.HomeShip.TryAwardCredits(rewardId, amount, out string message)) Restore(crew.HomeShip);
        crew.Notify(message);
    }

    internal void Restore(ShipSystems ship) => gameObject.SetActive(!ship.HasCreditReward(rewardId));
}
