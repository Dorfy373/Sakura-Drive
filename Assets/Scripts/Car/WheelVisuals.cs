
using System;
using UnityEngine;

public class WheelVisuals : MonoBehaviour
{
    [Serializable]
    private class WheelVisual
    {
        [Header("Physics")]
        public WheelCollider wheelCollider;

        [Header("Wheel Parts")]
        public Transform tire;
        public Transform rim;
        public Transform brakeDisc;
        public Transform brakeCaliper;

        [Header("Wheel Settings")]
        public bool isFrontWheel;

        [Tooltip("Local axis around which the wheel spins. Usually X.")]
        public Vector3 spinAxis = Vector3.right;

        [Tooltip("Local axis around which the front wheels steer. Usually Y.")]
        public Vector3 steeringAxis = Vector3.up;

        [Tooltip("Включи для правых колёс, если они крутятся не в ту сторону")]
        public bool invertSpin = false;
        [Tooltip("Максимальная визуальная скорость вращения колеса")]
        public float maxVisualSpinSpeed = 1200f;
    }

    [Header("Wheel Visual References")]
    [SerializeField]
    private WheelVisual[] _wheels = new WheelVisual[4];

    private class WheelPoseData
    {
        public Transform visual;
        public Vector3 positionOffset;
        public Quaternion rotationOffset;
        public Quaternion initialLocalRotation;
    }

    private class WheelData
    {
        public WheelVisual settings;
        public WheelPoseData tire;
        public WheelPoseData rim;
        public WheelPoseData brakeDisc;
        public WheelPoseData brakeCaliper;

        public float spinAngle;
    }

    private WheelData[] _wheelData;

    private void Awake()
    {
        InitializeWheels();
    }

    private void LateUpdate()
    {
        if (_wheelData == null || this == null) return;

        UpdateWheelVisuals();
    }

    private void InitializeWheels()
    {
        _wheelData = new WheelData[_wheels.Length];

        for (int i = 0; i < _wheels.Length; i++)
        {
            WheelVisual wheel = _wheels[i];

            if (wheel == null || wheel.wheelCollider == null)
            {
                Debug.LogWarning($"WheelVisuals: WheelCollider is missing at index {i}.", this);
                continue;
            }

            _wheelData[i] = new WheelData
            {
                settings = wheel
            };

            CaptureInitialPose(wheel, _wheelData[i], wheel.tire, out _wheelData[i].tire);
            CaptureInitialPose(wheel, _wheelData[i], wheel.rim, out _wheelData[i].rim);
            CaptureInitialPose(wheel, _wheelData[i], wheel.brakeDisc, out _wheelData[i].brakeDisc);
            CaptureInitialPose(wheel, _wheelData[i], wheel.brakeCaliper, out _wheelData[i].brakeCaliper);
        }
    }

    private void CaptureInitialPose(
    WheelVisual wheel,
    WheelData data,
    Transform visual,
    out WheelPoseData poseData)
    {
        poseData = null;

        if (visual == null) return;

        wheel.wheelCollider.GetWorldPose(
            out Vector3 wheelPosition,
            out Quaternion wheelRotation
        );

        Quaternion initialSteeringRotation =
            GetSteeringRotation(wheel);

        poseData = new WheelPoseData
        {
            visual = visual,

            positionOffset =
                Quaternion.Inverse(initialSteeringRotation) *
                (visual.position - wheelPosition),

            rotationOffset =
                Quaternion.Inverse(initialSteeringRotation) *
                visual.rotation,

            initialLocalRotation = visual.localRotation
        };
    }

    private void UpdateWheelVisuals()
    {
        if (_wheelData == null) return;

        foreach (WheelData data in _wheelData)
        {
            if (data == null || data.settings == null || data.settings.wheelCollider == null)
            {
                continue;
            }

            WheelVisual wheel = data.settings;
            WheelCollider collider = wheel.wheelCollider;

            if (collider == null) continue;

            collider.GetWorldPose(out Vector3 wheelPosition, out Quaternion wheelPoseRotation);

            // Считаем угол вращения
            float visualRPM = Mathf.Clamp(collider.rpm, -wheel.maxVisualSpinSpeed, wheel.maxVisualSpinSpeed);

            // Считаем угол вращения
            float spinDelta = visualRPM * 6f * Time.deltaTime;

            // Инвертируем направление для правых колёс
            if (wheel.invertSpin)
                spinDelta = -spinDelta;

            data.spinAngle += spinDelta;

            Quaternion steeringRotation = GetSteeringRotation(wheel);

            // Крутящиеся части
            UpdateWheelPart(data.tire, wheelPosition, steeringRotation, data.spinAngle, wheel.spinAxis, true);
            UpdateWheelPart(data.rim, wheelPosition, steeringRotation, data.spinAngle, wheel.spinAxis, true);
            UpdateWheelPart(data.brakeDisc, wheelPosition, steeringRotation, data.spinAngle, wheel.spinAxis, true);

            // Суппорт не крутится
            UpdateWheelPart(data.brakeCaliper, wheelPosition, steeringRotation, 0f, wheel.spinAxis, false);
        }
    }

    private Quaternion GetSteeringRotation(WheelVisual wheel)
    {
        Transform colliderTransform = wheel.wheelCollider.transform;
        Quaternion baseRotation = colliderTransform.rotation;

        if (!wheel.isFrontWheel)
            return baseRotation;

        Vector3 axis = wheel.steeringAxis.normalized;
        Quaternion steeringOffset = Quaternion.AngleAxis(wheel.wheelCollider.steerAngle, axis);

        return baseRotation * steeringOffset;
    }

    private void UpdateWheelPart(WheelPoseData poseData, Vector3 wheelPosition, Quaternion steeringRotation, float spinAngle, Vector3 spinAxis, bool applySpin)
    {
        if (poseData == null || poseData.visual == null) return;

        Transform visual = poseData.visual;

        visual.position = wheelPosition + steeringRotation * poseData.positionOffset;

        Quaternion spinRotation = Quaternion.identity;

        if (applySpin && spinAxis.sqrMagnitude > 0.0001f)
        {
            spinRotation = Quaternion.AngleAxis(spinAngle, spinAxis.normalized);
        }

        visual.rotation = steeringRotation * spinRotation * poseData.rotationOffset;
    }
}
