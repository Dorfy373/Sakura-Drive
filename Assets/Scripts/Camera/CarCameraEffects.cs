using UnityEngine;

// Calculates how strong the drift and nitro effects are right now (smooth values from 0 to 1).
// It does not move anything. CarCameraFollow reads these numbers and gives them to the other modules.
[DisallowMultipleComponent]
public class CarCameraEffects : MonoBehaviour
{
    [Header("Drift")]
    [Tooltip("Slide angle in degrees (between the nose and the movement) where the drift effect starts to fade in.")]
    [SerializeField] private float _driftAngleStart = 8f;

    [Tooltip("Slide angle in degrees where the drift effect is fully on.")]
    [SerializeField] private float _driftAngleFull = 35f;

    [Tooltip("How smoothly the drift effect fades in and out, in seconds.")]
    [SerializeField] private float _driftSmoothTime = 0.35f;

    [Tooltip("How much the slide angle from the physics is smoothed, in seconds. It removes steps and jumps in the data, so the camera does not twitch. Bigger = softer.")]
    [SerializeField] private float _driftAngleSmoothTime = 0.2f;

    [Header("Nitro")]
    [Tooltip("How smoothly the nitro effect turns on and off, in seconds.")]
    [SerializeField] private float _nitroSmoothTime = 0.5f;

    private CarCameraState _state;
    private float _driftAngleVelocity, _driftFactorVelocity, _nitroFactorVelocity;

    public float SmoothedDriftAngle { get; private set; }

    public float DriftFactor { get; private set; }

    public float NitroFactor { get; private set; }

    public void Initialize(CarCameraState state)
    {
        _state = state;
    }

    public void Tick()
    {
        SmoothedDriftAngle = Mathf.SmoothDamp(SmoothedDriftAngle, _state.DriftAngle, ref _driftAngleVelocity, _driftAngleSmoothTime);

        float driftTarget = Mathf.InverseLerp(_driftAngleStart, _driftAngleFull, Mathf.Abs(SmoothedDriftAngle));
        DriftFactor = Mathf.SmoothDamp(DriftFactor, driftTarget, ref _driftFactorVelocity, _driftSmoothTime);

        float nitroTarget = _state.IsNitroActive ? 1f : 0f;
        NitroFactor = Mathf.SmoothDamp(NitroFactor, nitroTarget, ref _nitroFactorVelocity, _nitroSmoothTime);
    }
}