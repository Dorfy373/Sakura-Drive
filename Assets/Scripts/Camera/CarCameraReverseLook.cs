using UnityEngine;

// Decides when the camera should turn around and look where the car is going while it drives backward.
// It gives a smooth number LookBackBlend: 0 = camera behind the car, 1 = camera turned around.
// It does not turn the camera by itself. CarCameraRotation uses the number.
[DisallowMultipleComponent]
public class CarCameraReverseLook : MonoBehaviour
{
    [Tooltip("The car must go backward faster than this speed (km/h) before the camera turns around. The same speed forward is needed to turn back.")]
    [SerializeField] private float _reverseFlipSpeed = 3f;

    [Tooltip("The car must keep going backward for this many seconds before the camera turns around. Stops the camera from flipping on a short roll back.")]
    [SerializeField] private float _reverseFlipDelay = 0.5f;

    [Tooltip("After reversing, the car must keep going forward for this many seconds before the camera turns back behind the car.")]
    [SerializeField] private float _forwardReturnDelay = 0.3f;

    [Tooltip("How smoothly the camera turns around, in seconds. Bigger = slower turn.")]
    [SerializeField] private float _reverseTurnSmoothTime = 0.5f;

    private CarCameraState _state;

    private float _reverseTimer, _forwardTimer;
    private bool _isLookingBack;
    private float _blendVelocity;

    // 0 = camera behind the car, 1 = camera turned around.
    public float LookBackBlend { get; private set; }

    public void Initialize(CarCameraState state)
    {
        _state = state;
    }

    public void Tick(float dt)
    {
        float forwardSpeed = _state.ForwardSpeed;

        // Both timers count only while the movement is continuous. A short roll back resets them.
        _reverseTimer = forwardSpeed < -_reverseFlipSpeed ? _reverseTimer + dt : 0f;
        _forwardTimer = forwardSpeed > _reverseFlipSpeed ? _forwardTimer + dt : 0f;

        if (!_isLookingBack && _reverseTimer >= _reverseFlipDelay)
            _isLookingBack = true;
        else if (_isLookingBack && _forwardTimer >= _forwardReturnDelay)
            _isLookingBack = false;

        float target = _isLookingBack ? 1f : 0f;
        LookBackBlend = Mathf.SmoothDamp(LookBackBlend, target, ref _blendVelocity, _reverseTurnSmoothTime);
    }
}