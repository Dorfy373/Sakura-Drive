
using UnityEngine;

public class CarBrakes : MonoBehaviour
{
    [Header("Brake Settings")]
    [SerializeField] private float _normalBrakeTorque = 6000f;
    [SerializeField] private float _handbrakeTorque = 9000f;

    [Header("References")]
    [SerializeField] private CarInputHandler _inputHandler;
    [SerializeField] private CarEngine _carEngine;

    [SerializeField] private WheelCollider _frontLeftWheel;
    [SerializeField] private WheelCollider _frontRightWheel;
    [SerializeField] private WheelCollider _rearLeftWheel;
    [SerializeField] private WheelCollider _rearRightWheel;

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

        float normalBrake = _inputHandler.BrakeInput
            ? _normalBrakeTorque
            : 0f;

        float frontBrake = Mathf.Max(automaticBrake, normalBrake);
        float rearBrake = frontBrake;

        if (_inputHandler.HandbrakeInput)
        {
            rearBrake = Mathf.Max(rearBrake, _handbrakeTorque);
        }

        _frontLeftWheel.brakeTorque = frontBrake;
        _frontRightWheel.brakeTorque = frontBrake;
        _rearLeftWheel.brakeTorque = rearBrake;
        _rearRightWheel.brakeTorque = rearBrake;
    }
}
