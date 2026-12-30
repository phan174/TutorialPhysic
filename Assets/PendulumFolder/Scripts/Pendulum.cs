using System;
using UnityEngine;

public abstract class Pendulum : MonoBehaviour
{
    public const float MinStringLength = 0.2f;
    public const float MaxStringLength = 2.5f;
    public const float MinBobMass = 0.1f;
    public const float MaxBobMass = 5f;
    public const float MinReleaseAngle = 1f;
    public const float MaxReleaseAngle = 60f;
    public const float MinDamping = 0f;
    public const float MaxDamping = 0.5f;

    [Tooltip("String length L in meters.")]
    [SerializeField, Range(MinStringLength, MaxStringLength)] private float stringLength = 1f;

    [Tooltip("Bob mass m in kilograms. Does not affect the period for small oscillations.")]
    [SerializeField, Range(MinBobMass, MaxBobMass)] private float bobMass = 1f;

    [Tooltip("Default release angle in degrees. Keep it small (<= 15) for the small-angle case.")]
    [SerializeField, Range(MinReleaseAngle, MaxReleaseAngle)] private float releaseAngle = 10f;

    [Tooltip("Damping b in 1/s. 0 = swings forever.")]
    [SerializeField, Range(MinDamping, MaxDamping)] private float damping = 0.05f;

    [Header("Visuals (Optional)")]
    [SerializeField] private Transform stringVisual;
    [SerializeField] private Transform bobVisual;

    [SerializeField] private bool logPeriod = true;

  
    protected double Angle { get; set; }
    protected double AngularVelocity { get; set; }

    private int stepCount;              // how many fixed steps since release
    private double lastCrossingTime;    // when the bob last passed the bottom going "up"
    private bool wasNegative;           // was the angle negative in the previous step?
    private Vector3 initialStringScale;
    private Vector3 initialStringPosition;
    private Vector3 initialBobPosition;
    private Grabbable snappedBob;

    public bool IsSwinging { get; private set; }
    public float StringLength { get; private set; }
    public float BobMass { get; private set; }
    public float ReleaseAngle { get; private set; }
    public float Damping { get; private set; }
    public double Gravity => Physics.gravity.magnitude;
    public double SimulatedTime => stepCount * (double)Time.fixedDeltaTime;
    public double TheoreticalPeriod => 2.0 * Math.PI * Math.Sqrt(StringLength / Gravity);
    public double MeasuredPeriod { get; private set; }

    public event Action<double> PeriodMeasured;
    public event Action Released;
    public event Action ResetDone;

    protected virtual void Awake()
    {
        CacheInitialVisuals();
        StringLength = Mathf.Clamp(stringLength, MinStringLength, MaxStringLength);
        BobMass = Mathf.Clamp(bobMass, MinBobMass, MaxBobMass);
        ReleaseAngle = Mathf.Clamp(releaseAngle, MinReleaseAngle, MaxReleaseAngle);
        Damping = Mathf.Clamp(damping, MinDamping, MaxDamping);
        ResetToStart();
    }

    // Private on purpose: subclasses must NOT write their own FixedUpdate.
    private void FixedUpdate()
    {
        if (!IsSwinging)
            return;

        Step(Time.fixedDeltaTime);   // the subclass moves the pendulum
        stepCount++;

        MeasurePeriod();
        transform.localRotation = Quaternion.Euler((float)(Angle * Mathf.Rad2Deg), 0f, 0f);
    }

    public void ResetToStart()
    {
        IsSwinging = false;
        stepCount = 0;
        lastCrossingTime = -1.0;
        MeasuredPeriod = 0.0;

        Angle = ReleaseAngle * Mathf.Deg2Rad;
        AngularVelocity = 0.0;
        wasNegative = false;

        transform.localRotation = Quaternion.Euler(ReleaseAngle, 0f, 0f);
        UpdateStringVisual();
        ResetDone?.Invoke();
    }

    public void Release()
    {
        if (IsSwinging)
            return;

        IsSwinging = true;
        Released?.Invoke();
    }

    public void SetStringLength(float meters)
    {
        StringLength = Mathf.Clamp(meters, MinStringLength, MaxStringLength);
        ResetToStart();
    }

    public void SetBobMass(float kg)
    {
        BobMass = Mathf.Clamp(kg, MinBobMass, MaxBobMass);

        if (snappedBob != null)
            snappedBob.Rigidbody.mass = BobMass;

        ResetToStart();
    }

    public void SetSnappedBob(Grabbable bob)
    {
        if (bob == null)
            return;

        if (snappedBob == bob)
            return;

        if (snappedBob != null)
        {
            snappedBob.UnsnapRequested -= OnSnappedBobUnsnapRequested;
            snappedBob.Unsnap();
        }

        snappedBob = bob;
        bob.UnsnapRequested += OnSnappedBobUnsnapRequested;

        if (bobVisual != null)
            bobVisual.gameObject.SetActive(false);

        SetBobMass(bob.Rigidbody.mass);
    }

    private void OnSnappedBobUnsnapRequested(Grabbable bob)
    {
        if (snappedBob != bob)
            return;

        snappedBob.UnsnapRequested -= OnSnappedBobUnsnapRequested;
        snappedBob = null;

        if (bobVisual != null)
            bobVisual.gameObject.SetActive(true);

        SetBobMass(bobMass);
    }

    // Changing the angle restarts the experiment from the new angle.
    public void SetReleaseAngle(float degrees)
    {
        ReleaseAngle = Mathf.Clamp(degrees, MinReleaseAngle, MaxReleaseAngle);
        ResetToStart();
    }

    public void SetDamping(float value)
    {
        Damping = Mathf.Clamp(value, MinDamping, MaxDamping);
        ResetToStart();
    }

    protected abstract void Step(double dt);

    private void MeasurePeriod()
    {
        bool isNegative = Angle < 0.0;

        // The time between two such moments is exactly one period.
        if (wasNegative && !isNegative)
        {
            if (lastCrossingTime >= 0.0)
            {
                MeasuredPeriod = SimulatedTime - lastCrossingTime;

                if (logPeriod)
                    Debug.Log($"{name} | t = {SimulatedTime:F2} s | measured T = {MeasuredPeriod:F3} s | theory T = {TheoreticalPeriod:F3} s");

                PeriodMeasured?.Invoke(MeasuredPeriod);
            }

            lastCrossingTime = SimulatedTime;
        }

        wasNegative = isNegative;
    }

    private void CacheInitialVisuals()
    {
        if (stringVisual != null)
        {
            initialStringScale = stringVisual.localScale;
            initialStringPosition = stringVisual.localPosition;
        }

        if (bobVisual != null)
            initialBobPosition = bobVisual.localPosition;
    }

    private void UpdateStringVisual()
    {
        float lengthRatio = StringLength / Mathf.Max(stringLength, 0.01f);

        if (stringVisual != null)
        {
            stringVisual.localScale = new Vector3(
                initialStringScale.x,
                initialStringScale.y * lengthRatio,
                initialStringScale.z);
            stringVisual.localPosition = initialStringPosition * lengthRatio;
        }

        if (bobVisual != null)
            bobVisual.localPosition = initialBobPosition * lengthRatio;
    }
}
