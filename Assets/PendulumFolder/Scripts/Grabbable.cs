using System.Collections.Generic;
using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public sealed class Grabbable : MonoBehaviour, IRaycastTarget
{
    [Header("Carry")]
    [Tooltip("How quickly the object catches up with the hand. 1 = instantly.")]
    [SerializeField, Range(0.05f, 1f)] private float followStrength = 0.5f;
    [SerializeField, Min(0f)] private float maxSpeed = 15f;

    [Header("Highlight")]
    [SerializeField] private Color highlightColor = Color.yellow;
    [Tooltip("0 = no tint, 1 = solid highlight color.")]
    [SerializeField, Range(0f, 1f)] private float highlightStrength = 0.3f;

    private Rigidbody rb;
    private Collider[] colliders;
    private ObjectHighlighter highlighter;

    private Transform holdPoint;
    private Quaternion rotationOffset;
    private bool usedGravity;
    private RigidbodyInterpolation previousInterpolation;
    private Transform originalParent;
    private Vector3 originalLocalPosition;
    private Quaternion originalLocalRotation;
    private Vector3 originalLocalScale;
    private bool wasSnapped;

    public IReadOnlyList<Collider> Colliders => colliders;
    public bool IsHeld => holdPoint != null;
    public Rigidbody Rigidbody => rb;
    public event Action<Grabbable> UnsnapRequested;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        colliders = GetComponentsInChildren<Collider>();
        highlighter = new ObjectHighlighter(gameObject, highlightColor, highlightStrength);
        originalParent = transform.parent;
        originalLocalPosition = transform.localPosition;
        originalLocalRotation = transform.localRotation;
        originalLocalScale = transform.localScale;
    }

    private void FixedUpdate()
    {
        if (!IsHeld)
            return;

        // Move by velocity, not position, so the object still collides while carried.
        Vector3 toHand = holdPoint.position - rb.position;
        rb.linearVelocity = Vector3.ClampMagnitude(toHand * (followStrength / Time.fixedDeltaTime), maxSpeed);

        rb.angularVelocity = Vector3.zero;
        rb.MoveRotation(Quaternion.Slerp(rb.rotation, holdPoint.rotation * rotationOffset, followStrength));
    }

    public void OnRaycastEnter()
    {
        if (!IsHeld)
            highlighter.Show();
    }

    public void OnRaycastExit() => highlighter.Hide();

    public void OnRaycastInteract(RaycastHit hit, PlayerHand hand) => hand.Grab(this);

    public bool TryHandleHeldItem(PlayerHand hand) => false;

    public void OnGrabbed(Transform hand)
    {
        highlighter.Hide();

        if (wasSnapped)
            RestoreFromSnap();

        holdPoint = hand;
        rotationOffset = Quaternion.Inverse(hand.rotation) * rb.rotation;

        usedGravity = rb.useGravity;
        previousInterpolation = rb.interpolation;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    public void OnReleased()
    {
        holdPoint = null;
        rb.useGravity = usedGravity;
        rb.interpolation = previousInterpolation;
    }

    public void OnSnapped(Transform socket)
    {
        if (wasSnapped)
            return;

        holdPoint = null;
        previousInterpolation = rb.interpolation;
        usedGravity = rb.useGravity;
        rb.useGravity = false;
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.None;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.SetParent(socket, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        wasSnapped = true;
    }

    public void Unsnap()
    {
        if (!wasSnapped)
            return;

        RestoreFromSnap();
    }

    private void RestoreFromSnap()
    {
        transform.SetParent(originalParent, false);
        transform.localPosition = originalLocalPosition;
        transform.localRotation = originalLocalRotation;
        transform.localScale = originalLocalScale;
        rb.isKinematic = false;
        rb.useGravity = usedGravity;
        rb.interpolation = previousInterpolation;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        wasSnapped = false;
        UnsnapRequested?.Invoke(this);
    }
}
