using UnityEngine;

// Turns the camera: left/right (yaw) and up/down (pitch).
// It mixes where the car body points with where the car is moving, and handles free look with the right mouse button.
// It does not move anything by itself. CarCameraFollow calls Tick() and uses the Rotation.
[DisallowMultipleComponent]
public class CarCameraRotation : MonoBehaviour
{
    [Header("Angles")]
    [Tooltip("How much the camera looks DOWN at the car, in degrees. 0 = looks straight forward. Bigger = camera is higher and looks more down. Good range: 10 to 18.")]
    [SerializeField] private float _basePitch = 14f;

    [Tooltip("Extra look-down angle added while drifting (degrees).")]
    [SerializeField] private float _driftPitchBonus = 2f;

    [Tooltip("Time in seconds to reach a new up/down angle. Bigger = smoother and slower.")]
    [SerializeField] private float _pitchSmoothTime = 0.3f;

    [Header("Yaw Lag")]
    [Tooltip("Delay in seconds when the camera turns left/right at LOW speed. Bigger = the camera lags more behind the car's turn.")]
    [SerializeField] private float _yawSmoothTimeSlow = 0.25f;

    [Tooltip("The same delay, but at HIGH speed (at the 'Fast Speed' value).")]
    [SerializeField] private float _yawSmoothTimeFast = 0.45f;

    [Tooltip("Speed in km/h where the delay becomes the 'fast' value.")]
    [SerializeField] private float _fastSpeed = 180f;

    [Header("Movement Direction Blend")]
    [Tooltip("In normal driving, how much the camera looks where the car is MOVING instead of where its nose points. 0 = only the nose. 1 = only the movement. Good: 0.1 to 0.15.")]
    [SerializeField, Range(0f, 1f)] private float _normalVelocityBlend = 0.12f;

    [Tooltip("The same, but while drifting. 0.5 = half nose, half movement.")]
    [SerializeField, Range(0f, 1f)] private float _driftVelocityBlend = 0.5f;

    [Tooltip("Max sideways camera shift in degrees during normal driving.")]
    [SerializeField] private float _maxNormalYawOffset = 15f;

    [Tooltip("Max sideways camera shift in degrees while drifting.")]
    [SerializeField] private float _maxDriftYawOffset = 45f;

    [Header("Free Look (Right Mouse Button)")]
    [Tooltip("Mouse speed while looking around. Degrees of camera rotation per mouse pixel.")]
    [SerializeField] private float _lookSensitivity = 0.1f;

    [Tooltip("How soft the mouse look feels, in seconds. 0 = sharp and raw. Bigger = softer and slower to react. Good: 0.05 to 0.15.")]
    [SerializeField] private float _lookSmoothTime = 0.08f;

    [Tooltip("The lowest up/down angle while looking around. Bigger number = camera looks more down.")]
    [SerializeField] private float _minLookPitch = -5f;

    [Tooltip("The highest up/down angle while looking around. Bigger number = camera looks more down.")]
    [SerializeField] private float _maxLookPitch = 70f;

    [Tooltip("How slowly the camera goes back behind the car after you release the right mouse button, in seconds. Bigger = slower return.")]
    [SerializeField] private float _lookReturnSmoothTime = 0.5f;

    [Tooltip("How long the slow return mode lasts after you release the right mouse button, in seconds.")]
    [SerializeField] private float _lookReturnDuration = 1f;

    [Header("Debug")]
    [Tooltip("ON = writes messages to the Console when you press or release the right mouse button. Use it to check that the input works.")]
    [SerializeField] private bool _debugLogging = false;

    private CarCameraState _state;
    private CarCameraInput _input;

    private float _yaw, _pitch, _bodyYaw;
    private float _yawVelocity, _pitchVelocity;
    private float _returnTimer;

    private float _lookYawTarget, _lookPitchTarget;
    private bool _wasLooking;

    // The rotation the camera rig should have right now.
    public Quaternion Rotation => Quaternion.Euler(_pitch, _yaw, 0f);

    public void Initialize(CarCameraState state, CarCameraInput input)
    {
        _state = state;
        _input = input;

        UpdateBodyYaw();
        _yaw = _bodyYaw;
        _pitch = _basePitch;
    }

    // driftAngle = smoothed slide angle, driftFactor = 0..1 drift strength, lookBackBlend = 0..1 (1 = camera looks backward).
    public void Tick(float dt, float driftAngle, float driftFactor, float lookBackBlend)
    {
        bool isLooking = _input.IsLooking;

        if (isLooking != _wasLooking)
        {
            // Free look just started: begin from the current camera angles, so there is no jump.
            if (isLooking)
            {
                _lookYawTarget = _yaw;
                _lookPitchTarget = _pitch;
            }

            if (_debugLogging)
                Debug.Log("CarCameraRotation: free look " + (isLooking ? "STARTED" : "ENDED"), this);

            _wasLooking = isLooking;
        }

        UpdateBodyYaw();

        // Mix in the direction of movement. driftAngle = angle between the nose and the velocity.
        float blend = Mathf.Lerp(_normalVelocityBlend, _driftVelocityBlend, driftFactor);
        float maxOffset = Mathf.Lerp(_maxNormalYawOffset, _maxDriftYawOffset, driftFactor);
        float yawOffset = Mathf.Clamp(driftAngle * blend, -maxOffset, maxOffset);

        // When reversing, the camera slowly turns 180 degrees and looks where the car is going.
        float targetYaw = _bodyYaw + yawOffset * (1f - lookBackBlend) + 180f * lookBackBlend;
        float targetPitch = _basePitch + _driftPitchBonus * driftFactor;

        if (isLooking)
        {
            // Free look: auto follow is off. The mouse moves the TARGET angles, the camera glides after them.
            // Yaw is not limited. Here it is a plain number without wrap-around (SmoothDamp, not SmoothDampAngle),
            // so even a very fast mouse swipe can never make the camera turn the wrong way.
            Vector2 look = _input.LookInput;
            _lookYawTarget += look.x * _lookSensitivity;
            _lookPitchTarget = Mathf.Clamp(_lookPitchTarget - look.y * _lookSensitivity, _minLookPitch, _maxLookPitch);

            _yaw = Mathf.SmoothDamp(_yaw, _lookYawTarget, ref _yawVelocity, _lookSmoothTime);
            _pitch = Mathf.SmoothDamp(_pitch, _lookPitchTarget, ref _pitchVelocity, _lookSmoothTime);

            _returnTimer = _lookReturnDuration;
        }
        else
        {
            float speed01 = Mathf.InverseLerp(0f, _fastSpeed, _state.Speed);
            float yawSmooth = Mathf.Lerp(_yawSmoothTimeSlow, _yawSmoothTimeFast, speed01);
            float pitchSmooth = _pitchSmoothTime;

            // Right after you release the mouse button, return more slowly.
            if (_returnTimer > 0f)
            {
                _returnTimer -= dt;
                yawSmooth = Mathf.Max(yawSmooth, _lookReturnSmoothTime);
                pitchSmooth = _lookReturnSmoothTime;
            }

            _yaw = Mathf.SmoothDampAngle(_yaw, targetYaw, ref _yawVelocity, yawSmooth);
            _pitch = Mathf.SmoothDamp(_pitch, targetPitch, ref _pitchVelocity, pitchSmooth);
        }
    }

    // Where the car body points (flat only, so jumps and body roll do not affect it).
    private void UpdateBodyYaw()
    {
        Vector3 flatForward = Vector3.ProjectOnPlane(_state.transform.forward, Vector3.up);

        if (flatForward.sqrMagnitude > 0.01f)
            _bodyYaw = Mathf.Atan2(flatForward.x, flatForward.z) * Mathf.Rad2Deg;
    }
}