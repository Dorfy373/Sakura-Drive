using UnityEngine;

// Calculates the camera distance, field of view (FOV) and side tilt (Dutch).
// They depend on speed, drift and nitro.
// It does not change the camera by itself. CarCameraFollow reads Distance, Fov and Tilt and applies them.
[DisallowMultipleComponent]
public class CarCameraLens : MonoBehaviour
{
    [Header("Speed Curves (X = km/h)")]
    [Tooltip("Camera distance behind the car in meters, for each speed in km/h.")]
    [SerializeField]
    private AnimationCurve _distanceBySpeed = new AnimationCurve(
        new Keyframe(0f, 5.5f), new Keyframe(40f, 6f), new Keyframe(100f, 6.5f),
        new Keyframe(160f, 7f), new Keyframe(250f, 7.5f));

    [Tooltip("Field of view in degrees, for each speed in km/h. Wider view = feels faster.")]
    [SerializeField]
    private AnimationCurve _fovBySpeed = new AnimationCurve(
        new Keyframe(0f, 60f), new Keyframe(40f, 65f), new Keyframe(100f, 70f),
        new Keyframe(160f, 75f), new Keyframe(250f, 80f));

    [Tooltip("How smoothly the distance and the field of view change, in seconds.")]
    [SerializeField] private float _lensSmoothTime = 0.4f;

    [Header("Drift Bonus")]
    [Tooltip("Extra distance in meters added while drifting.")]
    [SerializeField] private float _driftDistanceBonus = 0.6f;

    [Tooltip("Extra field of view in degrees added while drifting.")]
    [SerializeField] private float _driftFovBonus = 4f;

    [Header("Nitro Bonus")]
    [Tooltip("Extra distance in meters added while nitro is on.")]
    [SerializeField] private float _nitroDistanceBonus = 0.5f;

    [Tooltip("Extra field of view in degrees added while nitro is on.")]
    [SerializeField] private float _nitroFovBonus = 8f;

    [Header("Tilt (Dutch)")]
    [Tooltip("Max camera roll (side tilt) in degrees in normal turns.")]
    [SerializeField] private float _normalTilt = 3f;

    [Tooltip("Max camera roll in degrees at high speed.")]
    [SerializeField] private float _fastTilt = 6f;

    [Tooltip("Max camera roll in degrees while drifting.")]
    [SerializeField] private float _driftTilt = 8f;

    [Tooltip("Speed in km/h where the 'fast' tilt is used.")]
    [SerializeField] private float _fastSpeed = 180f;

    [Tooltip("How fast the car must spin (degrees per second) to get the full tilt. Smaller = the camera tilts more easily.")]
    [SerializeField] private float _yawRateForFullTilt = 60f;

    [Tooltip("How smoothly the tilt changes, in seconds.")]
    [SerializeField] private float _tiltSmoothTime = 0.4f;

    [Tooltip("Use 1 or -1. If the camera leans the wrong way in turns, change the sign.")]
    [SerializeField] private float _tiltDirection = 1f;

    private CarCameraState _state;
    private Rigidbody _carBody;

    private float _distanceVelocity, _fovVelocity, _tiltVelocity;

    // Camera distance behind the car in meters (before zoom).
    public float Distance { get; private set; }

    // Field of view in degrees.
    public float Fov { get; private set; }

    // Side tilt (Dutch) in degrees.
    public float Tilt { get; private set; }

    public void Initialize(CarCameraState state)
    {
        _state = state;
        _carBody = state.GetComponent<Rigidbody>();

        if (_carBody == null)
        {
            Debug.LogError("CarCameraLens: CarCameraState needs a Rigidbody on the same object.", this);
            enabled = false;
            return;
        }

        // Start with the values for a standing car, so there is no jump in the first frame.
        Distance = _distanceBySpeed.Evaluate(0f);
        Fov = _fovBySpeed.Evaluate(0f);
        Tilt = 0f;
    }

    // driftFactor and nitroFactor are 0..1. isLooking = right mouse button is held (no tilt then).
    public void Tick(float driftFactor, float nitroFactor, bool isLooking)
    {
        float speed = _state.Speed;

        float targetDistance = _distanceBySpeed.Evaluate(speed)
            + driftFactor * _driftDistanceBonus
            + nitroFactor * _nitroDistanceBonus;

        float targetFov = _fovBySpeed.Evaluate(speed)
            + driftFactor * _driftFovBonus
            + nitroFactor * _nitroFovBonus;

        Distance = Mathf.SmoothDamp(Distance, targetDistance, ref _distanceVelocity, _lensSmoothTime);
        Fov = Mathf.SmoothDamp(Fov, targetFov, ref _fovVelocity, _lensSmoothTime);

        // Tilt depends on how fast the car body rotates, not on the steering wheel.
        float tiltTarget = 0f;

        if (!isLooking)
        {
            float yawRate = _carBody.angularVelocity.y * Mathf.Rad2Deg;
            float speed01 = Mathf.InverseLerp(0f, _fastSpeed, speed);
            float magnitude = Mathf.Lerp(Mathf.Lerp(_normalTilt, _fastTilt, speed01), _driftTilt, driftFactor);
            float speedGate = Mathf.InverseLerp(5f, 30f, speed);

            tiltTarget = Mathf.Clamp(yawRate / _yawRateForFullTilt, -1f, 1f)
                * magnitude * speedGate * _tiltDirection;
        }

        Tilt = Mathf.SmoothDamp(Tilt, tiltTarget, ref _tiltVelocity, _tiltSmoothTime);
    }
}