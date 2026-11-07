using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarDrift : MonoBehaviour
{
    [Header("Drift Grip")]
    [SerializeField] private float _driftGripMultiplier = 0.5f;
    [SerializeField] private float _gripChangeSpeed = 5f;
    [SerializeField] private float _minimumDriftSpeed = 25f;

    [Header("Arcade Rotation")]
    [SerializeField] private float _maximumYawRate = 110f;
    [SerializeField] private float _yawResponse = 3.5f;
    [SerializeField] private float _fullAssistSpeed = 80f;

    [Header("References")]
    [SerializeField] private CarInputHandler _inputHandler;
    [SerializeField] private WheelCollider _rearLeftWheel;
    [SerializeField] private WheelCollider _rearRightWheel;

    private Rigidbody _rigidbody;
    private WheelFrictionCurve _rearLeftOriginalFriction;
    private WheelFrictionCurve _rearRightOriginalFriction;
    private float _currentGripMultiplier = 1f;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();

        if (_inputHandler == null || _rearLeftWheel == null || _rearRightWheel == null)
        {
            Debug.LogError("CarDrift: Assign CarInputHandler and both rear WheelColliders.", this);
            enabled = false;
            return;
        }

        _rearLeftOriginalFriction = _rearLeftWheel.sidewaysFriction;
        _rearRightOriginalFriction = _rearRightWheel.sidewaysFriction;
    }

    private void FixedUpdate()
    {
        HandleDriftGrip();
        HandleArcadeRotation();
    }

    private bool IsDrifting()
    {
        float speed = _rigidbody.linearVelocity.magnitude * 3.6f;
        return _inputHandler.HandbrakeInput && speed >= _minimumDriftSpeed;
    }

    private void HandleDriftGrip()
    {
        float targetGrip = IsDrifting() ? _driftGripMultiplier : 1f;
        _currentGripMultiplier = Mathf.MoveTowards(_currentGripMultiplier, targetGrip, _gripChangeSpeed * Time.fixedDeltaTime);

        ApplyRearGrip(_rearLeftWheel, _rearLeftOriginalFriction);
        ApplyRearGrip(_rearRightWheel, _rearRightOriginalFriction);
    }

    private void ApplyRearGrip(WheelCollider wheel, WheelFrictionCurve originalFriction)
    {
        WheelFrictionCurve friction = originalFriction;
        friction.stiffness = originalFriction.stiffness * _currentGripMultiplier;
        wheel.sidewaysFriction = friction;
    }

    private void HandleArcadeRotation()
    {
        if (!IsDrifting()) return;

        float speed = _rigidbody.linearVelocity.magnitude * 3.6f;
        float speedFactor = Mathf.InverseLerp(_minimumDriftSpeed, _fullAssistSpeed, speed);
        float steering = Mathf.Clamp(_inputHandler.SteeringInput, -1f, 1f);

        // Желаемая скорость вращения вокруг вертикальной оси.
        float targetYawRate = steering * _maximumYawRate * speedFactor * Mathf.Deg2Rad;

        // Текущая скорость вращения кузова вокруг локальной оси Y.
        float currentYawRate = transform.InverseTransformDirection(_rigidbody.angularVelocity).y;
        float yawError = targetYawRate - currentYawRate;

        // Аркадная помощь вращению во время дрифта.
        _rigidbody.AddRelativeTorque(Vector3.up * yawError * _yawResponse, ForceMode.Acceleration);
    }
}
