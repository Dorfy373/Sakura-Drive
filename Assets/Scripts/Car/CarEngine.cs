using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarEngine : MonoBehaviour
{
    [Header("Engine Settings")]
    [SerializeField] private float _maxMotorTorque = 130000f;
    [SerializeField] private float _maxSpeed = 160f;
    [SerializeField] private float _maxReverseSpeed = 40f;
    [SerializeField] private float _perceivedSpeedMultiplier = 0.5f;

    [Header("Deceleration Settings")]
    [SerializeField] private float _coastBrakeTorque = 500f;
    [SerializeField] private float _directionBrakeTorque = 2500f;
    [SerializeField] private float _directionChangeSpeed = 2f;

    [Header("References")]
    [SerializeField] private CarInputHandler _inputHandler;
    [SerializeField] private CarBrakes _carBrakes;
    [SerializeField] private WheelCollider _rearLeftWheel;
    [SerializeField] private WheelCollider _rearRightWheel;

    private Rigidbody _rigidbody;

    public float CurrentSpeed { get; private set; }
    public float PerceivedSpeed => CurrentSpeed * _perceivedSpeedMultiplier;
    public float AutomaticBrakeTorque { get; private set; }

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();

        if (_inputHandler == null || _carBrakes == null || _rearLeftWheel == null || _rearRightWheel == null)
        {
            Debug.LogError("CarEngine: Assign CarInputHandler, CarBrakes and both rear WheelColliders.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        CurrentSpeed = _rigidbody.linearVelocity.magnitude * 3.6f;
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

        if (direction > 0f && signedSpeed >= _maxSpeed)
        {
            SetMotorTorque(0f);
            return;
        }

        if (direction < 0f && signedSpeed <= -_maxReverseSpeed)
        {
            SetMotorTorque(0f);
            return;
        }

        SetMotorTorque(direction * input * _maxMotorTorque);
    }

    private void SetMotorTorque(float torque)
    {
        _rearLeftWheel.motorTorque = torque;
        _rearRightWheel.motorTorque = torque;
    }
}
