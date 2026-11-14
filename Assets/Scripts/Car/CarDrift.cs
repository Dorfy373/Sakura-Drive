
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

    [Header("Drift Smoke")]
    [SerializeField] private ParticleSystem _rearLeftSmoke;
    [SerializeField] private ParticleSystem _rearRightSmoke;
    [SerializeField] private float _maximumSmokeRate = 70f;
    [SerializeField] private float _smokeRateChangeSpeed = 140f;

    [Header("References")]
    [SerializeField] private CarInputHandler _inputHandler;
    [SerializeField] private WheelCollider _rearLeftWheel;
    [SerializeField] private WheelCollider _rearRightWheel;

    private Rigidbody _rigidbody;
    private WheelFrictionCurve _rearLeftOriginalFriction;
    private WheelFrictionCurve _rearRightOriginalFriction;
    private float _currentGripMultiplier = 1f;
    private float _currentSmokeRate;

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

        PrepareSmokeSystem(_rearLeftSmoke);
        PrepareSmokeSystem(_rearRightSmoke);
    }

    private void FixedUpdate()
    {
        bool isDrifting = IsDrifting();

        HandleDriftGrip(isDrifting);
        HandleArcadeRotation(isDrifting);
        HandleDriftSmoke(isDrifting);
    }

    private bool IsDrifting()
    {
        float speed = _rigidbody.linearVelocity.magnitude * 3.6f;
        return _inputHandler.HandbrakeInput && speed >= _minimumDriftSpeed;
    }

    private void HandleDriftGrip(bool isDrifting)
    {
        float targetGrip = isDrifting ? _driftGripMultiplier : 1f;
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

    private void HandleArcadeRotation(bool isDrifting)
    {
        if (!isDrifting) return;

        float speed = _rigidbody.linearVelocity.magnitude * 3.6f;
        float speedFactor = Mathf.InverseLerp(_minimumDriftSpeed, _fullAssistSpeed, speed);
        float steering = Mathf.Clamp(_inputHandler.SteeringInput, -1f, 1f);
        float targetYawRate = steering * _maximumYawRate * speedFactor * Mathf.Deg2Rad;
        float currentYawRate = transform.InverseTransformDirection(_rigidbody.angularVelocity).y;
        float yawError = targetYawRate - currentYawRate;

        _rigidbody.AddRelativeTorque(Vector3.up * yawError * _yawResponse, ForceMode.Acceleration);
    }

    private void HandleDriftSmoke(bool isDrifting)
    {
        float targetSmokeRate = isDrifting ? _maximumSmokeRate : 0f;
        _currentSmokeRate = Mathf.MoveTowards(_currentSmokeRate, targetSmokeRate, _smokeRateChangeSpeed * Time.fixedDeltaTime);

        SetSmokeEmission(_rearLeftSmoke, _currentSmokeRate);
        SetSmokeEmission(_rearRightSmoke, _currentSmokeRate);
    }

    private void PrepareSmokeSystem(ParticleSystem smoke)
    {
        if (smoke == null) return;

        smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.EmissionModule emission = smoke.emission;
        emission.rateOverTime = 0f;

        smoke.Play();
    }

    private void SetSmokeEmission(ParticleSystem smoke, float emissionRate)
    {
        if (smoke == null) return;

        ParticleSystem.EmissionModule emission = smoke.emission;
        emission.rateOverTime = emissionRate;
    }
}
