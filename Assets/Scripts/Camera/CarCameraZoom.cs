using UnityEngine;

// Mouse wheel zoom with limits.
// It gives a multiplier for the camera distance: 1 = normal, less than 1 = closer, more than 1 = farther.
// It does not move the camera by itself. CarCameraFollow multiplies the distance by Multiplier.
[DisallowMultipleComponent]
public class CarCameraZoom : MonoBehaviour
{
    [Tooltip("The CLOSEST zoom. 1 = normal distance. 0.6 = the camera is at 60% of the normal distance.")]
    [SerializeField] private float _minZoom = 0.6f;

    [Tooltip("The FARTHEST zoom. 1 = normal distance. 1.6 = the camera is at 160% of the normal distance.")]
    [SerializeField] private float _maxZoom = 1.6f;

    [Tooltip("How much one mouse wheel click changes the zoom. 0.1 = 10% of the normal distance.")]
    [SerializeField] private float _zoomStep = 0.1f;

    [Tooltip("How smoothly the zoom changes, in seconds. Bigger = slower and softer.")]
    [SerializeField] private float _zoomSmoothTime = 0.15f;

    private CarCameraInput _input;
    private float _zoomTarget = 1f;
    private float _zoomVelocity;

    // Distance multiplier (1 = normal).
    public float Multiplier { get; private set; } = 1f;

    private void OnValidate()
    {
        _minZoom = Mathf.Max(0.1f, _minZoom);
        _maxZoom = Mathf.Max(_minZoom, _maxZoom);
    }

    public void Initialize(CarCameraInput input)
    {
        _input = input;

        _zoomTarget = Mathf.Clamp(1f, _minZoom, _maxZoom);
        Multiplier = _zoomTarget;
    }

    public void Tick()
    {
        float wheel = _input.ZoomInput;

        // Wheel up = zoom in (camera closer), wheel down = zoom out (camera farther).
        if (wheel != 0f)
            _zoomTarget = Mathf.Clamp(_zoomTarget - wheel * _zoomStep, _minZoom, _maxZoom);

        Multiplier = Mathf.SmoothDamp(Multiplier, _zoomTarget, ref _zoomVelocity, _zoomSmoothTime);
    }
}