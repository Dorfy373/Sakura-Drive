using UnityEngine;

public class CarBrakes : MonoBehaviour
{
    [Header("Brake Settings")]
    [SerializeField] private float _normalBrakeTorque = 6000f;
    [SerializeField] private float _brakeResponse = 8000f;

    [Header("References")]
    [SerializeField] private CarInputHandler _inputHandler;
    [SerializeField] private CarEngine _carEngine;
    [SerializeField] private WheelCollider _frontLeftWheel;
    [SerializeField] private WheelCollider _frontRightWheel;
    [SerializeField] private WheelCollider _rearLeftWheel;
    [SerializeField] private WheelCollider _rearRightWheel;

    private float _currentFrontBrake;
    private float _currentRearBrake;

    private void Awake()
    {
        if (_inputHandler == null || _carEngine == null || _frontLeftWheel == null || _frontRightWheel == null || _rearLeftWheel == null || _rearRightWheel == null)
        {
            Debug.LogError("CarBrakes: Assign the input handler, engine and all four WheelColliders.", this);
            enabled = false;
        }
    }

    private void FixedUpdate()
    {
        ApplyBrakes();
    }

    private void ApplyBrakes()
    {
        float automaticBrake = _carEngine.AutomaticBrakeTorque;
        float normalBrake = _inputHandler.BrakeInput ? _normalBrakeTorque : 0f;
        float targetBrake = Mathf.Max(automaticBrake, normalBrake);

        _currentFrontBrake = Mathf.MoveTowards(_currentFrontBrake, targetBrake, _brakeResponse * Time.fixedDeltaTime);
        _currentRearBrake = Mathf.MoveTowards(_currentRearBrake, targetBrake, _brakeResponse * Time.fixedDeltaTime);

        _frontLeftWheel.brakeTorque = _currentFrontBrake;
        _frontRightWheel.brakeTorque = _currentFrontBrake;
        _rearLeftWheel.brakeTorque = _currentRearBrake;
        _rearRightWheel.brakeTorque = _currentRearBrake;
    }
}
