
using UnityEngine;

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(Rigidbody))]
public class CarNitro : MonoBehaviour
{
    [Header("Nitro Settings")]
    [SerializeField] private float _nitroCapacity = 100f;
    [SerializeField] private float _nitroConsumption = 25f;
    [SerializeField] private float _nitroRecharge = 12f;
    [SerializeField] private float _nitroPowerMultiplier = 1.4f;
    [SerializeField] private float _minimumActivationSpeed = 10f;

    [Header("References")]
    [SerializeField] private CarInputHandler _inputHandler;

    private Rigidbody _rigidbody;

    private float _currentNitro;

    public float CurrentNitro => _currentNitro;
    public float NitroPercent => _nitroCapacity > 0f
        ? _currentNitro / _nitroCapacity
        : 0f;

    public bool IsActive { get; private set; }

    public float PowerMultiplier => IsActive
        ? _nitroPowerMultiplier
        : 1f;

    private void Awake()
    {
        _rigidbody = GetComponent<Rigidbody>();
        _currentNitro = _nitroCapacity;

        if (_inputHandler == null)
        {
            Debug.LogError(
                "CarNitro: Assign CarInputHandler.",
                this
            );

            enabled = false;
        }
    }

    private void FixedUpdate()
    {
        HandleNitro();
    }

    private void HandleNitro()
    {
        float speed = _rigidbody.linearVelocity.magnitude * 3.6f;

        bool canActivate =
            _inputHandler.NitroInput &&
            _inputHandler.GasInput > 0f &&
            speed >= _minimumActivationSpeed &&
            _currentNitro > 0f;

        IsActive = canActivate;

        if (IsActive)
        {
            _currentNitro -= _nitroConsumption * Time.fixedDeltaTime;
        }
        else
        {
            _currentNitro += _nitroRecharge * Time.fixedDeltaTime;
        }

        _currentNitro = Mathf.Clamp(
            _currentNitro,
            0f,
            _nitroCapacity
        );

        if (_currentNitro <= 0f)
        {
            IsActive = false;
        }
    }
}
