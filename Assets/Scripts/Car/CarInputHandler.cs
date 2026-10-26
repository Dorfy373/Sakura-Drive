using UnityEngine;

public class CarInputHandler : MonoBehaviour
{
    private InputSystem_Actions _inputActions;

    public float SteeringInput => _inputActions.Car.Steering.ReadValue<Vector2>().x;
    public float GasInput => _inputActions.Car.Gas.ReadValue<float>();
    public float ReverseInput => _inputActions.Car.Reverse.ReadValue<float>();
    public bool BrakeInput => _inputActions.Car.Brake.IsPressed();
    public bool HandbrakeInput => _inputActions.Car.Handbrake.IsPressed();
    public bool TurboInput => _inputActions.Car.Turbo.IsPressed();

    private void Awake()
    {
        _inputActions = new InputSystem_Actions();
    }

    private void OnEnable()
    {
        _inputActions.Enable();
    }

    private void OnDisable()
    {
        if (_inputActions != null)
        {
            _inputActions.Disable();
        }
    }
}
