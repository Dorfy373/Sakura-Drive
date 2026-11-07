using UnityEngine;

[DefaultExecutionOrder(0)]
[RequireComponent(typeof(Rigidbody))]
public class CarEngine : MonoBehaviour
{
    [Header("Engine Settings")]
    [SerializeField] private float _maxMotorTorque = 800f;
    [SerializeField] private float _maxSpeed = 180f;
    [SerializeField] private float _maxReverseSpeed = 40f;
    [SerializeField] private float _perceivedSpeedMultiplier = 0.5f;

    [Header("Nitro Speed Settings")]
    [SerializeField] private float _nitroMaxSpeed = 250f;
    [SerializeField] private float _overspeedBrakeTorque = 350f;

    [Header("Deceleration Settings")]
    [SerializeField] private float _coastBrakeTorque = 500f;
    [SerializeField] private float _directionBrakeTorque = 2500f;
    [SerializeField] private float _directionChangeSpeed = 2f;

    [Header("References")]
    [SerializeField] private CarInputHandler _inputHandler;
    [SerializeField] private CarBrakes _carBrakes;
    [SerializeField] private CarNitro _carNitro;

    [Header("Wheel Colliders")]
    [SerializeField] private WheelCollider _frontLeftWheel;
    [SerializeField] private WheelCollider _frontRightWheel;
    [SerializeField] private WheelCollider _rearLeftWheel;
    [SerializeField] private WheelCollider _rearRightWheel;

    [Header("Traction Control")]
    [SerializeField] private float _maxAllowedForwardSlip = 0.15f;
    [SerializeField] private float _tractionControlStrength = 0.8f;

    [Header("Debug")]
    [SerializeField] private bool _showWheelDebug = false;
    [SerializeField] private float _debugInterval = 0.2f;

    private float _debugTimer;
    private Rigidbody _rigidbody;

    public float CurrentSpeed { get; private set; }
    public float PerceivedSpeed => CurrentSpeed * _perceivedSpeedMultiplier;
    public float AutomaticBrakeTorque { get; private set; }

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();

        if (_inputHandler == null || _carBrakes == null || _carNitro == null || _frontLeftWheel == null || _frontRightWheel == null || _rearLeftWheel == null || _rearRightWheel == null)
        {
            Debug.LogError("CarEngine: Assign InputHandler, CarBrakes, CarNitro and all four WheelColliders.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        CurrentSpeed = _rigidbody.linearVelocity.magnitude * 3.6f;

        if (!_showWheelDebug) return;

        _debugTimer += Time.deltaTime;

        if (_debugTimer >= _debugInterval)
        {
            LogWheelInfo("Front Left", _frontLeftWheel);
            LogWheelInfo("Front Right", _frontRightWheel);
            LogWheelInfo("Rear Left", _rearLeftWheel);
            LogWheelInfo("Rear Right", _rearRightWheel);

            Debug.Log($"Car Speed: {CurrentSpeed:F1} km/h");
            _debugTimer = 0f;
        }
    }

    private void FixedUpdate()
    {
        HandleMovement();
    }

    private void HandleMovement()
    {
        float gas = Mathf.Clamp01(_inputHandler.GasInput);
        float reverse = Mathf.Clamp01(_inputHandler.ReverseInput);
        float signedSpeed = Vector3.Dot(_rigidbody.linearVelocity, transform.forward) * 3.6f;

        AutomaticBrakeTorque = 0f;

        if (gas > 0f && reverse > 0f)
        {
            SetMotorTorque(0f);
            AutomaticBrakeTorque = _coastBrakeTorque;
            return;
        }

        float direction = gas > 0f ? 1f : reverse > 0f ? -1f : 0f;
        float input = Mathf.Max(gas, reverse);

        if (direction == 0f)
        {
            SetMotorTorque(0f);
            AutomaticBrakeTorque = _coastBrakeTorque;
            return;
        }

        if (signedSpeed * direction < -_directionChangeSpeed)
        {
            SetMotorTorque(0f);
            AutomaticBrakeTorque = _directionBrakeTorque;
            return;
        }

        // Обычный лимит или временный лимит с нитро.
        float allowedSpeed = _carNitro.IsActive ? _nitroMaxSpeed : _maxSpeed;

        if (direction > 0f && signedSpeed >= allowedSpeed)
        {
            SetMotorTorque(0f);
            return;
        }

        // Если нитро закончилось, а машина быстрее обычного лимита, мягко замедляем её до 180 км/ч.
        if (direction > 0f && !_carNitro.IsActive && signedSpeed > _maxSpeed)
        {
            SetMotorTorque(0f);
            AutomaticBrakeTorque = _overspeedBrakeTorque;
            return;
        }

        if (direction < 0f && signedSpeed <= -_maxReverseSpeed)
        {
            SetMotorTorque(0f);
            return;
        }

        float nitroMultiplier = direction > 0f ? _carNitro.PowerMultiplier : 1f;
        float finalTorque = direction * input * _maxMotorTorque * nitroMultiplier;

        SetMotorTorque(finalTorque);
    }

    private void SetMotorTorque(float torque)
    {
        ApplyWheelTorque(_frontLeftWheel, torque * 0.25f);
        ApplyWheelTorque(_frontRightWheel, torque * 0.25f);
        ApplyWheelTorque(_rearLeftWheel, torque * 0.25f);
        ApplyWheelTorque(_rearRightWheel, torque * 0.25f);
    }

    private void ApplyWheelTorque(WheelCollider wheel, float torque)
    {
        float tractionMultiplier = 1f;

        if (wheel.GetGroundHit(out WheelHit hit))
        {
            float forwardSlip = Mathf.Abs(hit.forwardSlip);

            if (forwardSlip > _maxAllowedForwardSlip)
            {
                float excessSlip = forwardSlip - _maxAllowedForwardSlip;
                tractionMultiplier = Mathf.Clamp01(1f - excessSlip * _tractionControlStrength);
            }
        }

        wheel.motorTorque = torque * tractionMultiplier;
    }

    private void LogWheelInfo(string wheelName, WheelCollider wheel)
    {
        if (wheel == null) return;

        bool grounded = wheel.GetGroundHit(out WheelHit hit);
        Debug.Log($"{wheelName} | RPM: {wheel.rpm:F1} | Grounded: {grounded} | Forward Slip: {(grounded ? hit.forwardSlip : 0f):F2} | Sideways Slip: {(grounded ? hit.sidewaysSlip : 0f):F2}");
    }
}
