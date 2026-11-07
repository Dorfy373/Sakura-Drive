using Unity.Cinemachine;
using UnityEngine;

// Runs BEFORE the Cinemachine Brain, so the Brain always sees this frame's rig position (not the previous frame's).
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(CarCameraInput))]
public class CarCameraFollow : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The CinemachineCamera object. This script changes its field of view and its tilt (Dutch).")]
    [SerializeField] private CinemachineCamera _cinemachineCamera;

    [Tooltip("The CarCameraState script on Car_Root. It gives speed, drift angle and nitro info.")]
    [SerializeField] private CarCameraState _carState;

    [Tooltip("The empty point inside the car that the camera follows (CameraTarget). Put it in the middle of the car, about 1.2 m up.")]
    [SerializeField] private Transform _cameraTarget;

    [Tooltip("ON = this script locks the mouse cursor and turns on camera input at start. Turn it OFF if another script (like CarCameraActivation) already does this.")]
    [SerializeField] private bool _activateGameplayOnStart = true;

    [Header("Pivot Follow")]
    [Tooltip("How fast the camera pivot catches up with the car on the ground (forward, back, left, right). Bigger = stiffer camera. Smaller = lazier camera.")]
    [SerializeField] private float _horizontalSharpness = 30f;

    [Tooltip("How fast the camera pivot catches up with the car up and down. Keep it small, so the camera does not copy jumps and suspension.")]
    [SerializeField] private float _verticalSharpness = 3f;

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

    [Header("Velocity Direction Blend")]
    [Tooltip("In normal driving, how much the camera looks where the car is MOVING instead of where its nose points. 0 = only the nose. 1 = only the movement. Good: 0.1 to 0.15.")]
    [SerializeField, Range(0f, 1f)] private float _normalVelocityBlend = 0.12f;

    [Tooltip("The same, but while drifting. 0.5 = half nose, half movement.")]
    [SerializeField, Range(0f, 1f)] private float _driftVelocityBlend = 0.5f;

    [Tooltip("Slide angle in degrees (between the nose and the movement) where the drift camera starts to fade in.")]
    [SerializeField] private float _driftAngleStart = 8f;

    [Tooltip("Slide angle in degrees where the drift camera is fully on.")]
    [SerializeField] private float _driftAngleFull = 35f;

    [Tooltip("Max sideways camera shift in degrees during normal driving.")]
    [SerializeField] private float _maxNormalYawOffset = 15f;

    [Tooltip("Max sideways camera shift in degrees while drifting.")]
    [SerializeField] private float _maxDriftYawOffset = 45f;

    [Tooltip("How smoothly the drift effect fades in and out, in seconds.")]
    [SerializeField] private float _driftSmoothTime = 0.35f;

    [Tooltip("How much the slide angle from the physics is smoothed, in seconds. It removes steps and jumps in the data, so the camera does not twitch. Bigger = softer.")]
    [SerializeField] private float _driftAngleSmoothTime = 0.2f;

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

    [Header("Nitro")]
    [Tooltip("Extra distance in meters added while nitro is on.")]
    [SerializeField] private float _nitroDistanceBonus = 0.5f;

    [Tooltip("Extra field of view in degrees added while nitro is on.")]
    [SerializeField] private float _nitroFovBonus = 8f;

    [Tooltip("How smoothly the nitro effect turns on and off, in seconds.")]
    [SerializeField] private float _nitroSmoothTime = 0.5f;

    [Header("Tilt (Dutch)")]
    [Tooltip("Max camera roll (side tilt) in degrees in normal turns.")]
    [SerializeField] private float _normalTilt = 3f;

    [Tooltip("Max camera roll in degrees at high speed.")]
    [SerializeField] private float _fastTilt = 6f;

    [Tooltip("Max camera roll in degrees while drifting.")]
    [SerializeField] private float _driftTilt = 8f;

    [Tooltip("How fast the car must spin (degrees per second) to get the full tilt. Smaller = the camera tilts more easily.")]
    [SerializeField] private float _yawRateForFullTilt = 60f;

    [Tooltip("How smoothly the tilt changes, in seconds.")]
    [SerializeField] private float _tiltSmoothTime = 0.4f;

    [Tooltip("Use 1 or -1. If the camera leans the wrong way in turns, change the sign.")]
    [SerializeField] private float _tiltDirection = 1f;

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

    [Header("Zoom (Mouse Wheel)")]
    [Tooltip("ON = the mouse wheel changes how far the camera is from the car.")]
    [SerializeField] private bool _enableZoom = true;

    [Tooltip("The CLOSEST zoom. 1 = normal distance. 0.6 = the camera is at 60% of the normal distance.")]
    [SerializeField] private float _minZoom = 0.6f;

    [Tooltip("The FARTHEST zoom. 1 = normal distance. 1.6 = the camera is at 160% of the normal distance.")]
    [SerializeField] private float _maxZoom = 1.6f;

    [Tooltip("How much one mouse wheel click changes the zoom. 0.1 = 10% of the normal distance.")]
    [SerializeField] private float _zoomStep = 0.1f;

    [Tooltip("How smoothly the zoom changes, in seconds. Bigger = slower and softer.")]
    [SerializeField] private float _zoomSmoothTime = 0.15f;

    [Header("Reverse Look")]
    [Tooltip("ON = when the car drives backward, the camera turns around and shows where the car is going. OFF = the camera always stays behind the car's body.")]
    [SerializeField] private bool _lookBackWhenReversing = true;

    [Tooltip("The car must go backward faster than this speed (km/h) before the camera turns around. The same speed forward is needed to turn back.")]
    [SerializeField] private float _reverseFlipSpeed = 3f;

    [Tooltip("The car must keep going backward for this many seconds before the camera turns around. Stops the camera from flipping on a short roll back.")]
    [SerializeField] private float _reverseFlipDelay = 0.5f;

    [Tooltip("After reversing, the car must keep going forward for this many seconds before the camera turns back behind the car.")]
    [SerializeField] private float _forwardReturnDelay = 0.3f;

    [Tooltip("How smoothly the camera turns around, in seconds. Bigger = slower turn.")]
    [SerializeField] private float _reverseTurnSmoothTime = 0.5f;

    [Header("Debug")]
    [Tooltip("ON = writes messages to the Console when you press or release the right mouse button. Use it to check that the input works.")]
    [SerializeField] private bool _debugLogging = false;

    [Header("Debug: switch parts off to find the jitter")]
    [Tooltip("ON = the camera ignores the slide angle completely (no looking along the movement, no drift effects).")]
    [SerializeField] private bool _debugIgnoreDrift = false;

    [Tooltip("ON = no side tilt (Dutch) at all.")]
    [SerializeField] private bool _debugIgnoreTilt = false;

    [Tooltip("ON = distance and field of view do not depend on speed, drift or nitro. They stay at the 0 km/h values.")]
    [SerializeField] private bool _debugIgnoreSpeedLens = false;

    private CarCameraInput _cameraInput;
    private CinemachineFollow _follow;
    private Rigidbody _carBody;

    private float _yaw, _pitch, _bodyYaw;
    private float _yawVelocity, _pitchVelocity;
    private float _returnTimer;

    private float _lookYawTarget, _lookPitchTarget;
    private bool _wasLooking;

    private float _driftFactor, _driftFactorVelocity;
    private float _smoothedDriftAngle, _driftAngleVelocity;
    private float _nitroFactor, _nitroFactorVelocity;

    private float _currentDistance, _distanceVelocity;
    private float _currentFov, _fovVelocity;
    private float _currentTilt, _tiltVelocity;

    private float _zoomTarget = 1f, _zoomCurrent = 1f, _zoomVelocity;

    private float _reverseTimer, _forwardTimer;
    private bool _isLookingBack;
    private float _lookBackBlend, _lookBackBlendVelocity;

    private void OnValidate()
    {
        _minZoom = Mathf.Max(0.1f, _minZoom);
        _maxZoom = Mathf.Max(_minZoom, _maxZoom);
    }

    private void Awake()
    {
        _cameraInput = GetComponent<CarCameraInput>();

        if (_cinemachineCamera == null || _carState == null || _cameraTarget == null)
        {
            Debug.LogError("CarCameraFollow: assign CinemachineCamera, CarCameraState and CameraTarget.", this);
            enabled = false;
            return;
        }

        _follow = _cinemachineCamera.GetComponent<CinemachineFollow>();
        _carBody = _carState.GetComponent<Rigidbody>();

        if (_follow == null || _carBody == null)
        {
            Debug.LogError("CarCameraFollow: CinemachineCamera needs Position Control = Follow, and CarCameraState needs a Rigidbody on the same object.", this);
            enabled = false;
            return;
        }

        // The CinemachineCamera must follow THIS object (CarCameraRig), not the car.
        // If it does not, fix it automatically and tell the user.
        CameraTarget target = _cinemachineCamera.Target;

        if (target.TrackingTarget != transform)
        {
            Debug.LogWarning("CarCameraFollow: the CinemachineCamera Tracking Target was not this CarCameraRig. It was set automatically. Set it in the Inspector to hide this message.", this);
            target.TrackingTarget = transform;
            _cinemachineCamera.Target = target;
        }
    }

    private void Start()
    {
        if (_activateGameplayOnStart)
            _cameraInput.SetGameplayActive(true);

        // Put the camera in the right place right away, so there is no jump in the first frame.
        Vector3 flatForward = Vector3.ProjectOnPlane(_carState.transform.forward, Vector3.up);
        _bodyYaw = Mathf.Atan2(flatForward.x, flatForward.z) * Mathf.Rad2Deg;
        _yaw = _bodyYaw;
        _pitch = _basePitch;

        _currentDistance = _distanceBySpeed.Evaluate(0f);
        _currentFov = _fovBySpeed.Evaluate(0f);

        _zoomTarget = Mathf.Clamp(1f, _minZoom, _maxZoom);
        _zoomCurrent = _zoomTarget;

        transform.position = _cameraTarget.position;
        transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
        ApplyToCinemachine();
        _cinemachineCamera.PreviousStateIsValid = false;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        UpdateFactors();
        UpdateReverseLook(dt);
        UpdateRotation(dt);
        UpdatePosition(dt);
        UpdateLensValues();
        UpdateZoom();
        ApplyToCinemachine();
    }

    // How strong the drift and nitro effects are right now (smooth values from 0 to 1).
    private void UpdateFactors()
    {
        // The raw slide angle comes from the physics step (only 50 times per second)
        // and jumps to 0 when the car is slow or reversing. Smoothing it removes these steps and jumps.
        float rawDriftAngle = _debugIgnoreDrift ? 0f : _carState.DriftAngle;
        _smoothedDriftAngle = Mathf.SmoothDamp(_smoothedDriftAngle, rawDriftAngle, ref _driftAngleVelocity, _driftAngleSmoothTime);

        float driftTarget = Mathf.InverseLerp(_driftAngleStart, _driftAngleFull, Mathf.Abs(_smoothedDriftAngle));
        _driftFactor = Mathf.SmoothDamp(_driftFactor, driftTarget, ref _driftFactorVelocity, _driftSmoothTime);

        float nitroTarget = _carState.IsNitroActive ? 1f : 0f;
        _nitroFactor = Mathf.SmoothDamp(_nitroFactor, nitroTarget, ref _nitroFactorVelocity, _nitroSmoothTime);
    }

    // Decides if the camera should look backward, and smoothly blends between "behind the car" (0) and "turned around" (1).
    private void UpdateReverseLook(float dt)
    {
        if (!_lookBackWhenReversing)
        {
            _isLookingBack = false;
            _reverseTimer = 0f;
            _forwardTimer = 0f;
        }
        else
        {
            float forwardSpeed = _carState.ForwardSpeed;

            _reverseTimer = forwardSpeed < -_reverseFlipSpeed ? _reverseTimer + dt : 0f;
            _forwardTimer = forwardSpeed > _reverseFlipSpeed ? _forwardTimer + dt : 0f;

            if (!_isLookingBack && _reverseTimer >= _reverseFlipDelay)
                _isLookingBack = true;
            else if (_isLookingBack && _forwardTimer >= _forwardReturnDelay)
                _isLookingBack = false;
        }

        float target = _isLookingBack ? 1f : 0f;
        _lookBackBlend = Mathf.SmoothDamp(_lookBackBlend, target, ref _lookBackBlendVelocity, _reverseTurnSmoothTime);
    }

    private void UpdateRotation(float dt)
    {
        bool isLooking = _cameraInput.IsLooking;

        if (isLooking != _wasLooking)
        {
            // Free look just started: begin from the current camera angles, so there is no jump.
            if (isLooking)
            {
                _lookYawTarget = _yaw;
                _lookPitchTarget = _pitch;
            }

            if (_debugLogging)
                Debug.Log("CarCameraFollow: free look " + (isLooking ? "STARTED" : "ENDED"), this);

            _wasLooking = isLooking;
        }

        // Where the car body points (flat only, so jumps and body roll do not affect it).
        Vector3 flatForward = Vector3.ProjectOnPlane(_carState.transform.forward, Vector3.up);
        if (flatForward.sqrMagnitude > 0.01f)
            _bodyYaw = Mathf.Atan2(flatForward.x, flatForward.z) * Mathf.Rad2Deg;

        // Mix in the direction of movement. DriftAngle = angle between the nose and the velocity.
        float blend = Mathf.Lerp(_normalVelocityBlend, _driftVelocityBlend, _driftFactor);
        float maxOffset = Mathf.Lerp(_maxNormalYawOffset, _maxDriftYawOffset, _driftFactor);
        float yawOffset = Mathf.Clamp(_smoothedDriftAngle * blend, -maxOffset, maxOffset);

        // When reversing, the camera slowly turns 180 degrees and looks where the car is going.
        float targetYaw = _bodyYaw + yawOffset * (1f - _lookBackBlend) + 180f * _lookBackBlend;
        float targetPitch = _basePitch + _driftPitchBonus * _driftFactor;

        if (isLooking)
        {
            // Free look: auto follow is off. The mouse moves the TARGET angles, the camera glides after them.
            // Yaw is not limited. Here it is a plain number without wrap-around (SmoothDamp, not SmoothDampAngle),
            // so even a very fast mouse swipe can never make the camera turn the wrong way.
            Vector2 look = _cameraInput.LookInput;
            _lookYawTarget += look.x * _lookSensitivity;
            _lookPitchTarget = Mathf.Clamp(_lookPitchTarget - look.y * _lookSensitivity, _minLookPitch, _maxLookPitch);

            _yaw = Mathf.SmoothDamp(_yaw, _lookYawTarget, ref _yawVelocity, _lookSmoothTime);
            _pitch = Mathf.SmoothDamp(_pitch, _lookPitchTarget, ref _pitchVelocity, _lookSmoothTime);

            _returnTimer = _lookReturnDuration;
        }
        else
        {
            float speed01 = Mathf.InverseLerp(0f, _fastSpeed, _carState.Speed);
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

        transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);
    }

    private void UpdatePosition(float dt)
    {
        Vector3 target = _cameraTarget.position;
        Vector3 pos = transform.position;

        // Smoothing that does not depend on the frame rate.
        float kh = 1f - Mathf.Exp(-_horizontalSharpness * dt);
        float kv = 1f - Mathf.Exp(-_verticalSharpness * dt);

        pos.x = Mathf.Lerp(pos.x, target.x, kh);
        pos.z = Mathf.Lerp(pos.z, target.z, kh);
        pos.y = Mathf.Lerp(pos.y, target.y, kv);

        transform.position = pos;
    }

    private void UpdateLensValues()
    {
        float speed = _carState.Speed;

        float lensSpeed = _debugIgnoreSpeedLens ? 0f : speed;
        float bonusScale = _debugIgnoreSpeedLens ? 0f : 1f;

        float targetDistance = _distanceBySpeed.Evaluate(lensSpeed)
            + bonusScale * (_driftFactor * _driftDistanceBonus + _nitroFactor * _nitroDistanceBonus);

        float targetFov = _fovBySpeed.Evaluate(lensSpeed)
            + bonusScale * (_driftFactor * _driftFovBonus + _nitroFactor * _nitroFovBonus);

        _currentDistance = Mathf.SmoothDamp(_currentDistance, targetDistance, ref _distanceVelocity, _lensSmoothTime);
        _currentFov = Mathf.SmoothDamp(_currentFov, targetFov, ref _fovVelocity, _lensSmoothTime);

        // Tilt depends on how fast the car body rotates, not on the steering wheel.
        float tiltTarget = 0f;

        if (!_cameraInput.IsLooking && !_debugIgnoreTilt)
        {
            float yawRate = _carBody.angularVelocity.y * Mathf.Rad2Deg;
            float speed01 = Mathf.InverseLerp(0f, _fastSpeed, speed);
            float magnitude = Mathf.Lerp(Mathf.Lerp(_normalTilt, _fastTilt, speed01), _driftTilt, _driftFactor);
            float speedGate = Mathf.InverseLerp(5f, 30f, speed);

            tiltTarget = Mathf.Clamp(yawRate / _yawRateForFullTilt, -1f, 1f)
                * magnitude * speedGate * _tiltDirection;
        }

        _currentTilt = Mathf.SmoothDamp(_currentTilt, tiltTarget, ref _tiltVelocity, _tiltSmoothTime);
    }

    // Mouse wheel changes a multiplier for the distance. It is kept between the min and max zoom.
    private void UpdateZoom()
    {
        if (_enableZoom)
        {
            float wheel = _cameraInput.ZoomInput;

            // Wheel up = zoom in (camera closer), wheel down = zoom out (camera farther).
            if (wheel != 0f)
                _zoomTarget = Mathf.Clamp(_zoomTarget - wheel * _zoomStep, _minZoom, _maxZoom);
        }
        else
        {
            _zoomTarget = Mathf.Clamp(1f, _minZoom, _maxZoom);
        }

        _zoomCurrent = Mathf.SmoothDamp(_zoomCurrent, _zoomTarget, ref _zoomVelocity, _zoomSmoothTime);
    }

    private void ApplyToCinemachine()
    {
        _follow.FollowOffset = new Vector3(0f, 0f, -_currentDistance * _zoomCurrent);

        LensSettings lens = _cinemachineCamera.Lens;
        lens.FieldOfView = _currentFov;
        lens.Dutch = _currentTilt;
        _cinemachineCamera.Lens = lens;
    }
}