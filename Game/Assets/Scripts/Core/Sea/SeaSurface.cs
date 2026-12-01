using UnityEngine;

namespace Vessels.Core.Sea
{
    /// <summary>
    /// Animated sea mesh: a square grid that follows the viewer, snapped to its own vertex spacing so
    /// the waves do not swim, with heights and normals from <see cref="WaveField"/>. Wave height fades
    /// to zero at the grid border so it meets the flat far plane.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SeaSurface : MonoBehaviour
    {
        [SerializeField] private SeaConfig sea;

        [Tooltip("Object the grid stays centred on. Empty: the main camera.")]
        [SerializeField] private Transform followTarget;

        [Tooltip("Side length of the animated grid, in metres.")]
        [SerializeField, Min(1f)] private float size = 400f;

        [Tooltip("Vertices per side of the grid.")]
        [SerializeField, Range(2, 255)] private int resolution = 161;

        [Tooltip("Fraction of the half-size, at the border, over which waves fade out.")]
        [SerializeField, Range(0.01f, 1f)] private float edgeFadeFraction = 0.25f;

        private Mesh mesh;
        private Vector3[] localPositions;
        private Vector3[] vertices;
        private Vector3[] normals;
        private float[] edgeFade;
        private float spacing;

        private void Awake()
        {
            BuildGrid();
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        private void OnDestroy()
        {
            Destroy(mesh);
        }

        private void LateUpdate()
        {
            FollowTarget();
            UpdateHeights();
        }

        private void FollowTarget()
        {
            var target = followTarget != null ? followTarget : Camera.main != null ? Camera.main.transform : null;
            if (target == null)
            {
                return;
            }

            var position = target.position;
            transform.position = new Vector3(
                Mathf.Round(position.x / spacing) * spacing,
                transform.position.y,
                Mathf.Round(position.z / spacing) * spacing);
        }

        private void UpdateHeights()
        {
            var waves = sea.Waves;
            var origin = transform.position;
            var time = SeaConfig.CurrentTime;

            for (var i = 0; i < vertices.Length; i++)
            {
                var local = localPositions[i];
                var height = WaveField.SampleHeight(
                    waves, origin.x + local.x, origin.z + local.z, time, out var slopeX, out var slopeZ);
                var fade = edgeFade[i];
                vertices[i] = new Vector3(local.x, height * fade, local.z);
                normals[i] = new Vector3(-slopeX * fade, 1f, -slopeZ * fade).normalized;
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
        }

        private void BuildGrid()
        {
            spacing = size / (resolution - 1);
            var half = size * 0.5f;
            var fadeWidth = half * edgeFadeFraction;
            var count = resolution * resolution;
            localPositions = new Vector3[count];
            vertices = new Vector3[count];
            normals = new Vector3[count];
            edgeFade = new float[count];

            for (var row = 0; row < resolution; row++)
            {
                for (var column = 0; column < resolution; column++)
                {
                    var index = row * resolution + column;
                    var x = column * spacing - half;
                    var z = row * spacing - half;
                    localPositions[index] = new Vector3(x, 0f, z);
                    vertices[index] = localPositions[index];
                    normals[index] = Vector3.up;
                    var distanceToEdge = half - Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
                    edgeFade[index] = Mathf.SmoothStep(0f, 1f, distanceToEdge / fadeWidth);
                }
            }

            var triangles = new int[(resolution - 1) * (resolution - 1) * 6];
            var t = 0;
            for (var row = 0; row < resolution - 1; row++)
            {
                for (var column = 0; column < resolution - 1; column++)
                {
                    var bottomLeft = row * resolution + column;
                    var topLeft = bottomLeft + resolution;
                    triangles[t++] = bottomLeft;
                    triangles[t++] = topLeft;
                    triangles[t++] = bottomLeft + 1;
                    triangles[t++] = bottomLeft + 1;
                    triangles[t++] = topLeft;
                    triangles[t++] = topLeft + 1;
                }
            }

            var maxHeight = WaveField.MaxAmplitude(sea.Waves);
            mesh = new Mesh { name = "SeaSurface", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.MarkDynamic();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(size, maxHeight * 2f, size));
        }
    }
}
