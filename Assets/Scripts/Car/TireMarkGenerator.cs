using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class TireMarkGenerator : MonoBehaviour
{
    [Header("Wheel References")]
    [SerializeField] private WheelCollider _rearLeftWheel;
    [SerializeField] private WheelCollider _rearRightWheel;

    [Header("Mark Settings")]
    [SerializeField] private Material _tireMarkMaterial;
    [SerializeField] private float _slipThreshold = 0.3f;
    [SerializeField] private float _markWidth = 0.18f;
    [SerializeField] private float _markHeight = 0.02f;
    [SerializeField] private float _minimumPointDistance = 0.15f;

    [Header("Mark Lifetime")]
    [SerializeField] private float _holdTime = 5f;
    [SerializeField] private float _fadeDuration = 10f;
    [SerializeField] private float _pieceLength = 0.75f;

    private TireTrack _leftTrack;
    private TireTrack _rightTrack;

    private void Awake()
    {
        if (_rearLeftWheel == null || _rearRightWheel == null || _tireMarkMaterial == null)
        {
            Debug.LogError("TireMarkGenerator: Assign both rear WheelColliders and the Tire Mark Material.", this);
            enabled = false;
            return;
        }

        _leftTrack = new TireTrack(_tireMarkMaterial, _holdTime, _fadeDuration, _pieceLength);
        _rightTrack = new TireTrack(_tireMarkMaterial, _holdTime, _fadeDuration, _pieceLength);
    }

    private void FixedUpdate()
    {
        UpdateWheelMark(_rearLeftWheel, _leftTrack);
        UpdateWheelMark(_rearRightWheel, _rightTrack);
    }

    private void Update()
    {
        _leftTrack.Update(Time.time);
        _rightTrack.Update(Time.time);
    }

    private void OnDestroy()
    {
        _leftTrack?.DestroyAll();
        _rightTrack?.DestroyAll();
    }

    private void UpdateWheelMark(WheelCollider wheel, TireTrack track)
    {
        if (!wheel.GetGroundHit(out WheelHit hit) || Mathf.Abs(hit.sidewaysSlip) < _slipThreshold)
        {
            track.Stop();
            return;
        }

        Vector3 normal = hit.normal.normalized;
        Vector3 side = Vector3.ProjectOnPlane(wheel.transform.right, normal).normalized;

        if (side.sqrMagnitude < 0.001f) return;

        Vector3 center = hit.point + normal * _markHeight;
        Vector3 left = center - side * (_markWidth * 0.5f);
        Vector3 right = center + side * (_markWidth * 0.5f);

        track.AddPoint(left, right, normal, Time.time, _minimumPointDistance);
    }

    private class TireTrack
    {
        private const int MaxVerticesPerMesh = 4000;

        private readonly List<TrackMesh> _finishedTracks = new List<TrackMesh>();
        private readonly Material _sourceMaterial;
        private readonly float _holdTime;
        private readonly float _fadeDuration;
        private readonly float _pieceLength;
        private readonly int _colorPropertyId;
        private readonly Color _baseColor;
        private readonly MaterialPropertyBlock _propertyBlock = new MaterialPropertyBlock();

        private TrackMesh _activeTrack;
        private Vector3 _previousLeft;
        private Vector3 _previousRight;
        private bool _hasPreviousPoint;

        public TireTrack(Material material, float holdTime, float fadeDuration, float pieceLength)
        {
            _sourceMaterial = material;
            _holdTime = Mathf.Max(0f, holdTime);
            _fadeDuration = Mathf.Max(0.1f, fadeDuration);
            _pieceLength = Mathf.Max(0.25f, pieceLength);

            if (material.HasProperty("_UnlitColor"))
                _colorPropertyId = Shader.PropertyToID("_UnlitColor");
            else if (material.HasProperty("_BaseColor"))
                _colorPropertyId = Shader.PropertyToID("_BaseColor");
            else if (material.HasProperty("_Color"))
                _colorPropertyId = Shader.PropertyToID("_Color");
            else
                _colorPropertyId = -1;

            _baseColor = _colorPropertyId != -1 ? material.GetColor(_colorPropertyId) : Color.black;

            if (_colorPropertyId == -1)
                Debug.LogWarning("TireMarkGenerator: No supported color property found on the material. Fade may not work.");
        }

        public void Stop()
        {
            if (_activeTrack != null)
            {
                _finishedTracks.Add(_activeTrack);
                _activeTrack = null;
            }

            _hasPreviousPoint = false;
        }

        public void AddPoint(Vector3 left, Vector3 right, Vector3 normal, float time, float minimumDistance)
        {
            if (!_hasPreviousPoint)
            {
                _previousLeft = left;
                _previousRight = right;
                _hasPreviousPoint = true;
                return;
            }

            Vector3 previousCenter = (_previousLeft + _previousRight) * 0.5f;
            Vector3 currentCenter = (left + right) * 0.5f;

            if (Vector3.Distance(previousCenter, currentCenter) < minimumDistance) return;

            if (_activeTrack != null && (_activeTrack.VertexCount >= MaxVerticesPerMesh || _activeTrack.Length >= _pieceLength))
                FinishActiveTrack();

            if (_activeTrack == null)
                CreateTrack();

            _activeTrack.AddQuad(_previousLeft, _previousRight, left, right, time);

            _previousLeft = left;
            _previousRight = right;
        }

        private void CreateTrack()
        {
            GameObject trackObject = new GameObject("Tire Mark");

            MeshFilter meshFilter = trackObject.AddComponent<MeshFilter>();
            MeshRenderer meshRenderer = trackObject.AddComponent<MeshRenderer>();

            Mesh mesh = new Mesh();
            mesh.name = "Tire Mark Mesh";
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.MarkDynamic();

            meshFilter.sharedMesh = mesh;
            meshRenderer.sharedMaterial = _sourceMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;

            _activeTrack = new TrackMesh(trackObject, mesh, meshRenderer);
        }

        private void FinishActiveTrack()
        {
            if (_activeTrack == null) return;

            _finishedTracks.Add(_activeTrack);
            _activeTrack = null;
        }

        public void Update(float now)
        {
            for (int i = _finishedTracks.Count - 1; i >= 0; i--)
            {
                TrackMesh track = _finishedTracks[i];
                float age = now - track.LastTime;

                if (age < _holdTime) continue;

                float fadeProgress = Mathf.Clamp01((age - _holdTime) / _fadeDuration);
                float alpha = 1f - Mathf.SmoothStep(0f, 1f, fadeProgress);

                if (_colorPropertyId != -1)
                {
                    Color fadedColor = _baseColor;
                    fadedColor.a = _baseColor.a * alpha;

                    _propertyBlock.Clear();
                    _propertyBlock.SetColor(_colorPropertyId, fadedColor);
                    track.Renderer.SetPropertyBlock(_propertyBlock);
                }

                if (fadeProgress >= 1f)
                {
                    track.Release();
                    _finishedTracks.RemoveAt(i);
                }
            }
        }

        public void DestroyAll()
        {
            if (_activeTrack != null)
            {
                _activeTrack.Release();
                _activeTrack = null;
            }

            foreach (TrackMesh track in _finishedTracks)
                track.Release();

            _finishedTracks.Clear();
        }
    }

    private class TrackMesh
    {
        public GameObject GameObject { get; }
        public Mesh Mesh { get; }
        public MeshRenderer Renderer { get; }
        public int VertexCount => _vertices.Count;
        public float Length { get; private set; }
        public float LastTime { get; private set; }

        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<int> _triangles = new List<int>();

        public TrackMesh(GameObject gameObject, Mesh mesh, MeshRenderer renderer)
        {
            GameObject = gameObject;
            Mesh = mesh;
            Renderer = renderer;
        }

        public void AddQuad(Vector3 previousLeft, Vector3 previousRight, Vector3 left, Vector3 right, float time)
        {
            int index = _vertices.Count;

            _vertices.Add(previousLeft);
            _vertices.Add(previousRight);
            _vertices.Add(left);
            _vertices.Add(right);

            _triangles.Add(index);
            _triangles.Add(index + 2);
            _triangles.Add(index + 1);
            _triangles.Add(index + 2);
            _triangles.Add(index + 3);
            _triangles.Add(index + 1);

            Length += Vector3.Distance((previousLeft + previousRight) * 0.5f, (left + right) * 0.5f);
            LastTime = time;

            Mesh.SetVertices(_vertices);
            Mesh.SetTriangles(_triangles, 0);
            Mesh.RecalculateBounds();
        }

        public void Release()
        {
            Object.Destroy(GameObject);
            Object.Destroy(Mesh);
        }
    }
}