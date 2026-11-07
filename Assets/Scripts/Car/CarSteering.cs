using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarSteering : MonoBehaviour
{
    [Header("Steering Settings")]
    [SerializeField] private float _maxSteerAngle = 30f;
    [SerializeField] private float _steeringSpeed = 100f;

    [Header("Speed Settings")]
    [SerializeField] private AnimationCurve _steeringBySpeed = new AnimationCurve(new Keyframe(0f, 40f), new Keyframe(30f, 32f), new Keyframe(60f, 23f), new Keyframe(90f, 14f), new Keyframe(120f, 7f), new Keyframe(150f, 3f), new Keyframe(180f, 1.2f));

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
        HandleSteering();
    }

    private void HandleSteering()
    {
        float steeringInput = Mathf.Clamp(_inputHandler.SteeringInput, -1f, 1f);
        float speed = _rigidbody.linearVelocity.magnitude * 3.6f;
        float allowedSteerAngle = Mathf.Min(_maxSteerAngle, _steeringBySpeed.Evaluate(speed));
        float targetSteerAngle = steeringInput * allowedSteerAngle;

        _currentSteerAngle = Mathf.MoveTowards(_currentSteerAngle, targetSteerAngle, _steeringSpeed * Time.fixedDeltaTime);

        _frontLeftWheel.steerAngle = _currentSteerAngle;
        _frontRightWheel.steerAngle = _currentSteerAngle;
    }
}
