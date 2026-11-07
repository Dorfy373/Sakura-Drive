using UnityEngine;
using UnityEngine.InputSystem;

public class CarCameraInput : MonoBehaviour
{
    private InputSystem_Actions _inputActions;

    public bool IsLooking { get; private set; }
    public Vector2 LookInput { get; private set; }

    // Mouse wheel for zoom: 1 = wheel up (zoom in), -1 = wheel down (zoom out), 0 = no scroll this frame.
    public float ZoomInput { get; private set; }

    private bool _isGameplayActive;

    private void Awake()
    {
        _inputActions = new InputSystem_Actions();
    }

    private void OnEnable()
    {
        _inputActions.Camera.Enable();
    }

    private void OnDisable()
    {
        if (_inputActions != null)
        {
            _inputActions.Camera.Disable();
        }
    }

    private void Update()
    {
        if (!_isGameplayActive)
        {
            IsLooking = false;
            LookInput = Vector2.zero;
            ZoomInput = 0f;
            return;
        }

        IsLooking = Mouse.current != null &&
                    Mouse.current.rightButton.isPressed;

        LookInput = IsLooking
            ? new Vector2(
                _inputActions.Camera.LookX.ReadValue<float>(),
                _inputActions.Camera.LookY.ReadValue<float>())
            : Vector2.zero;

        // Only the direction of the wheel matters, because the size of one click is different on different systems.
        float scroll = _inputActions.Camera.Zoom.ReadValue<float>();
        ZoomInput = Mathf.Abs(scroll) > 0.01f ? Mathf.Sign(scroll) : 0f;
    }

    public void SetGameplayActive(bool active)
    {
        _isGameplayActive = active;

        Cursor.visible = !active;
        Cursor.lockState = active
            ? CursorLockMode.Locked
            : CursorLockMode.None;

        IsLooking = false;
        LookInput = Vector2.zero;
        ZoomInput = 0f;
    }

    private void OnDestroy()
    {
        _inputActions?.Dispose();
    }
}