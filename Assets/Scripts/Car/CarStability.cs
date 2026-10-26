using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class CarStability : MonoBehaviour
{
    [SerializeField]
    private Vector3 centerOfMassOffset = new Vector3(0f, -0.4f, 0f);
    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = centerOfMassOffset;
    }
}
