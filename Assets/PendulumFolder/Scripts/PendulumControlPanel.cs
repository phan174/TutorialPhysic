using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class PendulumControlPanel : MonoBehaviour
{
    [SerializeField] private Pendulum pendulum;

    [Header("UI")]
    [SerializeField] private Slider massSlider;
    [SerializeField] private Slider lengthSlider;
    [SerializeField] private Slider angleSlider;
    [SerializeField] private Slider dampingSlider;
    [SerializeField] private TMP_Text massValueLabel;
    [SerializeField] private TMP_Text lengthValueLabel;
    [SerializeField] private TMP_Text angleValueLabel;
    [SerializeField] private TMP_Text dampingValueLabel;
    [SerializeField] private Button releaseButton;
    [SerializeField] private Button resetButton;

    private void OnEnable()
    {
        if (pendulum == null)
        {
            Debug.LogWarning($"{name}: assign Pendulum in PendulumControlPanel.", this);
            return;
        }

        if (HasMissingUiReferences())
            Debug.LogWarning($"{name}: some UI fields are not assigned in PendulumControlPanel.", this);

        BindSlider(massSlider, Pendulum.MinBobMass, Pendulum.MaxBobMass, false, OnMassChanged);
        BindSlider(lengthSlider, Pendulum.MinStringLength, Pendulum.MaxStringLength, false, OnLengthChanged);
        BindSlider(angleSlider, Pendulum.MinReleaseAngle, Pendulum.MaxReleaseAngle, true, OnAngleChanged);
        BindSlider(dampingSlider, Pendulum.MinDamping, Pendulum.MaxDamping, false, OnDampingChanged);

        if (releaseButton != null)
            releaseButton.onClick.AddListener(pendulum.Release);

        if (resetButton != null)
            resetButton.onClick.AddListener(pendulum.ResetToStart);

        // The pendulum may not be initialised yet; ResetDone fires once it is.
        pendulum.ResetDone += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (pendulum == null)
            return;

        UnbindSlider(massSlider, OnMassChanged);
        UnbindSlider(lengthSlider, OnLengthChanged);
        UnbindSlider(angleSlider, OnAngleChanged);
        UnbindSlider(dampingSlider, OnDampingChanged);

        if (releaseButton != null)
            releaseButton.onClick.RemoveListener(pendulum.Release);

        if (resetButton != null)
            resetButton.onClick.RemoveListener(pendulum.ResetToStart);

        pendulum.ResetDone -= Refresh;
    }

    private void OnMassChanged(float kg) => pendulum.SetBobMass(kg);

    private void OnLengthChanged(float meters) => pendulum.SetStringLength(meters);

    private void OnAngleChanged(float degrees) => pendulum.SetReleaseAngle(degrees);

    private void OnDampingChanged(float value) => pendulum.SetDamping(value);

    private void Refresh()
    {
        SetSliderValue(massSlider, pendulum.BobMass);
        SetSliderValue(lengthSlider, pendulum.StringLength);
        SetSliderValue(angleSlider, pendulum.ReleaseAngle);
        SetSliderValue(dampingSlider, pendulum.Damping);

        if (massValueLabel != null)
            massValueLabel.text = pendulum.BobMass.ToString("F0");

        if (lengthValueLabel != null)
            lengthValueLabel.text = pendulum.StringLength.ToString("F0");

        if (angleValueLabel != null)
            angleValueLabel.text = pendulum.ReleaseAngle.ToString("F0");

        if (dampingValueLabel != null)
            dampingValueLabel.text = pendulum.Damping.ToString("F2");
    }

    private bool HasMissingUiReferences()
    {
        return massSlider == null || lengthSlider == null ||
               angleSlider == null || dampingSlider == null ||
               massValueLabel == null || lengthValueLabel == null ||
               angleValueLabel == null || dampingValueLabel == null ||
               releaseButton == null || resetButton == null;
    }

    private static void BindSlider(Slider slider, float min, float max, bool wholeNumbers, UnityAction<float> onChanged)
    {
        if (slider == null)
            return;

        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = wholeNumbers;
        slider.onValueChanged.AddListener(onChanged);
    }

    private static void UnbindSlider(Slider slider, UnityAction<float> onChanged)
    {
        if (slider != null)
            slider.onValueChanged.RemoveListener(onChanged);
    }

    private static void SetSliderValue(Slider slider, float value)
    {
        if (slider != null)
            slider.SetValueWithoutNotify(value);
    }
}
