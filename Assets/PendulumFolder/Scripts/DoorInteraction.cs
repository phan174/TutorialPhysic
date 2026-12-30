using System.Collections;
using UnityEngine;

public sealed class DoorInteraction : MonoBehaviour, IRaycastTarget
{
    [SerializeField, Min(0f)] private float openAngle = 90f;
    [SerializeField, Min(0f)] private float openSpeed = 2f;

    private Quaternion closedRotation;
    private Quaternion openRotation;
    private Coroutine doorCoroutine;

    private bool isOpen;

    private void Start()
    {
        closedRotation = transform.rotation;
        openRotation = Quaternion.Euler(closedRotation.eulerAngles + new Vector3(0f, openAngle, 0f));
    }

    public void OnRaycastEnter()
    {
    }

    public void OnRaycastExit()
    {
    }

    public void OnRaycastInteract(RaycastHit hit, PlayerHand hand)
    {
        ToggleDoor();
    }

    public bool TryHandleHeldItem(PlayerHand hand) => false;

    private void ToggleDoor()
    {
        if (doorCoroutine != null)
        {
            StopCoroutine(doorCoroutine);
        }

        doorCoroutine = StartCoroutine(MoveDoor(isOpen ? closedRotation : openRotation));
        isOpen = !isOpen;
    }

    private IEnumerator MoveDoor(Quaternion targetRotation)
    {
        while (Quaternion.Angle(transform.rotation, targetRotation) > 0.01f)
        {
            transform.rotation = Quaternion.Lerp(
                transform.rotation,
                targetRotation,
                Time.deltaTime * openSpeed);
            yield return null;
        }

        transform.rotation = targetRotation;
        doorCoroutine = null;
    }
}
