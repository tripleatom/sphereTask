using UnityEngine;

[ExecuteInEditMode]  // so you see changes immediately in the editor
public class SphereSetup : MonoBehaviour
{
    [Header("Arena Size (full extents)")]
    [Tooltip("Total width of your cuboid arena")]
    public float arenaWidth = 16f;
    [Tooltip("Total height of your cuboid arena")]
    public float arenaHeight = 16f;
    [Tooltip("Total depth of your cuboid arena")]
    public float arenaDepth = 16f;

    void OnValidate()
    {
        UpdateScale();
    }

    void Start()
    {
        UpdateScale();
    }

    private void UpdateScale()
    {
        // Unity’s default sphere has diameter = 1 in each axis.
        // We want the sphere to have radius = half-extents of arena,
        // and invert normals by negating X scale.
        float rx = arenaWidth;
        float ry = arenaHeight;
        float rz = arenaDepth;

        transform.localScale = new Vector3(-rx, ry, rz);
    }
}

