using UnityEngine;

namespace Lunina.AI
{
    /// <summary>
    /// Draws the NPC's field of view as a flat-shaded fan clipped by walls, coloured by alert level.
    /// Essential stealth readability, and it suits the low-poly look. Put it on a child object with a
    /// MeshFilter + MeshRenderer (Sprite-Unlit material); it rebuilds the mesh each frame.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class VisionConeRenderer : MonoBehaviour
    {
        [SerializeField] private EnemyPerception perception;
        [SerializeField, Range(4, 64)] private int segments = 24;
        [SerializeField] private Color calmColor = new Color(1f, 0.95f, 0.6f, 0.15f);
        [SerializeField] private Color alertColor = new Color(1f, 0.15f, 0.1f, 0.4f);

        private Mesh _mesh;
        private Vector3[] _vertices;
        private Color[] _colors;
        private int[] _triangles;

        public EnemyPerception Perception
        {
            get => perception;
            set => perception = value;
        }

        private void Awake()
        {
            if (perception == null) perception = GetComponentInParent<EnemyPerception>();
            _mesh = new Mesh { name = "VisionCone" };
            _mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = _mesh;

            _vertices = new Vector3[segments + 2];
            _colors = new Color[segments + 2];
            _triangles = new int[segments * 3];
            for (var i = 0; i < segments; i++)
            {
                _triangles[i * 3] = 0;
                _triangles[i * 3 + 1] = i + 2;
                _triangles[i * 3 + 2] = i + 1;
            }
        }

        private void LateUpdate()
        {
            if (perception == null) return;

            var origin = (Vector2)perception.transform.position;
            var half = perception.ViewAngle * 0.5f;
            var color = Color.Lerp(calmColor, alertColor, perception.AlertLevel);

            _vertices[0] = transform.InverseTransformPoint(origin);
            _colors[0] = color;

            for (var i = 0; i <= segments; i++)
            {
                var angle = Mathf.Lerp(-half, half, i / (float)segments);
                var dir = (Vector2)(Quaternion.Euler(0f, 0f, angle) * perception.Facing);
                var hit = Physics2D.Raycast(origin, dir, perception.ViewDistance, perception.ObstacleMask);
                var end = hit.collider != null ? hit.point : origin + dir * perception.ViewDistance;

                _vertices[i + 1] = transform.InverseTransformPoint(end);
                _colors[i + 1] = new Color(color.r, color.g, color.b, color.a * 0.35f); // fade towards the edge
            }

            _mesh.vertices = _vertices;
            _mesh.colors = _colors;
            _mesh.triangles = _triangles;
            _mesh.RecalculateBounds();
        }
    }
}
