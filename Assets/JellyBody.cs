using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(Rigidbody))]
public class JellyBody : MonoBehaviour
{
    [Header("Настройки пружинистости желе")]
    [Tooltip("Жёсткость пружины (чем выше, тем быстрее возвращается в форму)")]
    [SerializeField] private float _stiffness = 150f;

    [Tooltip("Затухание колебаний (чтобы желе не тряслось вечно)")]
    [SerializeField] private float _damping = 10f;

    [Tooltip("Масса каждой вершины (влияет на инерцию при ударе)")]
    [SerializeField] private float _vertexMass = 1f;

    [Tooltip("Сила деформации при столкновении")]
    [SerializeField] private float _impactMultiplier = 1.5f;

    [Tooltip("Максимальное смещение вершины")]
    [SerializeField] private float _maxDeformation = 0.4f;

    private Mesh _originalMesh;
    private Mesh _clonedMesh;
    private JellyVertex[] _jellyVertices;
    private Vector3[] _currentVertices;

    private class JellyVertex
    {
        public int Index;
        public Vector3 InitialLocalPosition;
        public Vector3 CurrentWorldPosition;
        public Vector3 Velocity;

        public JellyVertex(int index, Vector3 localPos, Vector3 worldPos)
        {
            Index = index;
            InitialLocalPosition = localPos;
            CurrentWorldPosition = worldPos;
            Velocity = Vector3.zero;
        }
    }

    private void Start()
    {
        MeshFilter meshFilter = GetComponent<MeshFilter>();
        _originalMesh = meshFilter.sharedMesh;

        _clonedMesh = Instantiate(_originalMesh);
        _clonedMesh.name = _originalMesh.name + "_JellyClone";
        meshFilter.mesh = _clonedMesh;

        Vector3[] vertices = _clonedMesh.vertices;
        _jellyVertices = new JellyVertex[vertices.Length];
        _currentVertices = new Vector3[vertices.Length];

        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 worldPos = transform.TransformPoint(vertices[i]);
            _jellyVertices[i] = new JellyVertex(i, vertices[i], worldPos);
            _currentVertices[i] = vertices[i];
        }
    }

    private void FixedUpdate()
    {
        for (int i = 0; i < _jellyVertices.Length; i++)
        {
            Vector3 targetWorldPos = transform.TransformPoint(_jellyVertices[i].InitialLocalPosition);

            Vector3 displacement = targetWorldPos - _jellyVertices[i].CurrentWorldPosition;
            Vector3 springForce = displacement * _stiffness;

            Vector3 dampingForce = -_jellyVertices[i].Velocity * _damping;

            Vector3 acceleration = (springForce + dampingForce) / _vertexMass;
            _jellyVertices[i].Velocity += acceleration * Time.fixedDeltaTime;
            _jellyVertices[i].CurrentWorldPosition += _jellyVertices[i].Velocity * Time.fixedDeltaTime;

            Vector3 localPos = transform.InverseTransformPoint(_jellyVertices[i].CurrentWorldPosition);
            Vector3 localOffset = localPos - _jellyVertices[i].InitialLocalPosition;
            localOffset = Vector3.ClampMagnitude(localOffset, _maxDeformation);

            _currentVertices[i] = _jellyVertices[i].InitialLocalPosition + localOffset;
        }

        _clonedMesh.vertices = _currentVertices;
        _clonedMesh.RecalculateNormals();
    }

    private void OnCollisionEnter(Collision collision)
    {
        ApplyImpact(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        ApplyImpact(collision);
    }

    private void ApplyImpact(Collision collision)
    {
        foreach (ContactPoint contact in collision.contacts)
        {
            Vector3 impactForce = contact.normal * collision.relativeVelocity.magnitude * _impactMultiplier;

            for (int i = 0; i < _jellyVertices.Length; i++)
            {
                float distance = Vector3.Distance(_jellyVertices[i].CurrentWorldPosition, contact.point);
                float attenuation = 1f / (1f + distance * distance * 5f);
                _jellyVertices[i].Velocity += impactForce * attenuation * Time.fixedDeltaTime;
            }
        }
    }
}
