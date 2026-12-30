using UnityEngine;

public sealed class BobSnapPoint : MonoBehaviour, IRaycastTarget
{
    [SerializeField] private Pendulum pendulum;

    public void OnRaycastEnter()
    {
    }

    public void OnRaycastExit()
    {
    }

    public void OnRaycastInteract(RaycastHit hit, PlayerHand hand)
    {
        TryHandleHeldItem(hand);
    }

    public bool TryHandleHeldItem(PlayerHand hand)
    {
        if (pendulum == null || !hand.IsHolding)
            return false;

        Grabbable bob = hand.TakeHeld();
        bob.OnSnapped(transform);
        pendulum.SetSnappedBob(bob);
        return true;
    }
}
