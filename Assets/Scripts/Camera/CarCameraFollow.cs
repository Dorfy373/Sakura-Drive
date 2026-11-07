using Unity.Cinemachine;
using UnityEngine;

// The "conductor" of the car camera.
// Every frame it calls the other camera scripts (modules) in a fixed order and moves the CarCameraRig.
// The modules are found on the same object. A module that is missing or switched off (checkbox) is simply skipped.
// It runs BEFORE the Cinemachine Brain, so the Brain always sees this frame's rig position.
[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(CarCameraInput))]
public class CarCameraFollow : MonoBehaviour
{
    [Header("References")]
    [Tooltip("The CinemachineCamera object. This script gives it the distance, field of view and tilt.")]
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

    [Header("Used only when a module is missing")]
    [Tooltip("Camera distance in meters. Used only when there is no CarCameraLens on this object.")]
    [SerializeField] private float _defaultDistance = 6f;

    [Tooltip("How much the camera looks down, in degrees. Used only when there is no CarCameraRotation on this object.")]
    [SerializeField] private float _defaultPitch = 14f;

    [Tooltip("How fast the camera turns after the car. Used only when there is no CarCameraRotation on this object. Bigger = stiffer.")]
    [SerializeField] private float _defaultTurnSharpness = 4f;

    private CarCameraInput _cameraInput;
    private CinemachineFollow _follow;

    // The modules (found automatically on this object).
    private CarCameraEffects _effects;
    private CarCameraReverseLook _reverseLook;
    private CarCameraRotation _rotation;
    private CarCameraLens _lens;
    private CarCameraZoom _zoom;

    private float _fallbackYaw;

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

        if (_follow == null)
        {
            Debug.LogError("CarCameraFollow: CinemachineCamera needs Position Control = Follow.", this);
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

        FindModules();
    }

    private void FindModules()
    {
        _effects = GetComponent<CarCameraEffects>();
        _reverseLook = GetComponent<CarCameraReverseLook>();
        _rotation = GetComponent<CarCameraRotation>();
        _lens = GetComponent<CarCameraLens>();
        _zoom = GetComponent<CarCameraZoom>();

        if (_effects != null) _effects.Initialize(_carState);
        if (_reverseLook != null) _reverseLook.Initialize(_carState);
        if (_rotation != null) _rotation.Initialize(_carState, _cameraInput);
        if (_lens != null) _lens.Initialize(_carState);
        if (_zoom != null) _zoom.Initialize(_cameraInput);
    }

    private void Start()
    {
        if (_activateGameplayOnStart)
            _cameraInput.SetGameplayActive(true);

        // Put the camera in the right place right away, so there is no jump in the first frame.
        transform.position = _cameraTarget.position;

        if (IsOn(_rotation))
        {
            transform.rotation = _rotation.Rotation;
        }
        else
        {
            _fallbackYaw = GetBodyYaw();
            transform.rotation = Quaternion.Euler(_defaultPitch, _fallbackYaw, 0f);
        }

        float distance = IsOn(_lens) ? _lens.Distance : _defaultDistance;
        float zoom = IsOn(_zoom) ? _zoom.Multiplier : 1f;
        ApplyDistance(distance * zoom);

        if (IsOn(_lens))
            ApplyLens(_lens.Fov, _lens.Tilt);

        _cinemachineCamera.PreviousStateIsValid = false;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // 1. How strong the drift and nitro effects are right now.
        float driftAngle = 0f;
        float driftFactor = 0f;
        float nitroFactor = 0f;

        if (IsOn(_effects))
        {
            _effects.Tick();
            driftAngle = _effects.SmoothedDriftAngle;
            driftFactor = _effects.DriftFactor;
            nitroFactor = _effects.NitroFactor;
        }

        // 2. Should the camera look backward (car is reversing)?
        float lookBackBlend = 0f;

        if (IsOn(_reverseLook))
        {
            _reverseLook.Tick(dt);
            lookBackBlend = _reverseLook.LookBackBlend;
        }

        // 3. Turn the camera.
        if (IsOn(_rotation))
        {
            _rotation.Tick(dt, driftAngle, driftFactor, lookBackBlend);
            transform.rotation = _rotation.Rotation;
        }
        else
        {
            TurnWithoutRotationModule(dt);
        }

        // 4. Move the camera pivot.
        UpdatePosition(dt);

        // 5. Distance, field of view and tilt.
        float distance = _defaultDistance;

        if (IsOn(_lens))
        {
            _lens.Tick(driftFactor, nitroFactor, _cameraInput.IsLooking);
            distance = _lens.Distance;
            ApplyLens(_lens.Fov, _lens.Tilt);
        }

        // 6. Mouse wheel zoom.
        float zoom = 1f;

        if (IsOn(_zoom))
        {
            _zoom.Tick();
            zoom = _zoom.Multiplier;
        }

        ApplyDistance(distance * zoom);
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

    private void ApplyDistance(float distance)
    {
        _follow.FollowOffset = new Vector3(0f, 0f, -distance);
    }

    private void ApplyLens(float fov, float tilt)
    {
        LensSettings lens = _cinemachineCamera.Lens;
        lens.FieldOfView = fov;
        lens.Dutch = tilt;
        _cinemachineCamera.Lens = lens;
    }

    // A module is used only if it exists and its checkbox is ON.
    private static bool IsOn(Behaviour module)
    {
        return module != null && module.enabled;
    }

    // --- Simple turning, used only while there is no CarCameraRotation ---

    private float GetBodyYaw()
    {
        Vector3 flatForward = Vector3.ProjectOnPlane(_carState.transform.forward, Vector3.up);

        return flatForward.sqrMagnitude > 0.01f
            ? Mathf.Atan2(flatForward.x, flatForward.z) * Mathf.Rad2Deg
            : _fallbackYaw;
    }

    private void TurnWithoutRotationModule(float dt)
    {
        _fallbackYaw = Mathf.LerpAngle(_fallbackYaw, GetBodyYaw(), 1f - Mathf.Exp(-_defaultTurnSharpness * dt));
        transform.rotation = Quaternion.Euler(_defaultPitch, _fallbackYaw, 0f);
    }
}