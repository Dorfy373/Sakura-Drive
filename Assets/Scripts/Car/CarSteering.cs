using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarSteering : MonoBehaviour
{
    [Header("Steering Settings")]
    [SerializeField] private float _maxSteerAngle = 30f;
    [SerializeField] private float _minSteerAngle = 8f;
    [SerializeField] private float _steeringSpeed = 100f;

    [Header("Speed Settings")]
    [SerializeField] private float _speedForMinSteering = 120f;

    [Header("References")]
    [SerializeField] private CarInputHandler _inputHandler;
    [SerializeField] private WheelCollider _frontLeftWheel;
    [SerializeField] private WheelCollider _frontRightWheel;

    private Rigidbody _rigidbody;

    private float _currentSteerAngle;

    public float CurrentSteerAngle => _currentSteerAngle;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();

        if (_inputHandler == null || _frontLeftWheel == null || _frontRightWheel == null)
        {
            Debug.LogError("CarSteering: Assign CarInputHandler and both front WheelColliders.", this);

            enabled = false;
        }
    }

    private void FixedUpdate()
    {
        if (_inputHandler == null || this == null) return;

        HandleSteering();
    }

    private void HandleSteering()
    {
        float steeringInput = Mathf.Clamp(_inputHandler.SteeringInput, -1f, 1f);

        float speed = _rigidbody.linearVelocity.magnitude * 2.8f;

        float speedFactor = Mathf.Clamp01(speed / _speedForMinSteering);

        float allowedSteerAngle = Mathf.Lerp(_maxSteerAngle, _minSteerAngle, speedFactor);

        float targetSteerAngle = steeringInput * allowedSteerAngle;

        _currentSteerAngle = Mathf.MoveTowards(_currentSteerAngle, targetSteerAngle, _steeringSpeed * Time.fixedDeltaTime);

        _frontLeftWheel.steerAngle = _currentSteerAngle;
        _frontRightWheel.steerAngle = _currentSteerAngle;
    }
}
