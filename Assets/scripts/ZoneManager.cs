using UnityEngine;

/// <summary>
/// Manages spatial zones for behavior task
/// </summary>
public class SpatialZoneManager : MonoBehaviour
{
    [System.Serializable]
    public class Zone
    {
        public string name;
        public float x_min;
        public float x_max;
        public float z_min;
        public float z_max;
        public Color gizmoColor = Color.green;

        public bool Contains(Vector3 position)
        {
            return position.x >= x_min && position.x <= x_max &&
                   position.z >= z_min && position.z <= z_max;
        }

        public Vector3 GetCenter()
        {
            return new Vector3((x_min + x_max) / 2f, 0f, (z_min + z_max) / 2f);
        }

        public Vector3 GetSize()
        {
            return new Vector3(x_max - x_min, 0.01f, z_max - z_min);
        }
    }

    [Header("Zones")]
    public Zone startZone = new Zone
    {
        name = "Start Zone",
        x_min = -0.5f,
        x_max = 0.5f,
        z_min = -1.0f,
        z_max = 0.0f,
        gizmoColor = Color.green
    };

    public Zone leftReportZone = new Zone
    {
        name = "Left Report",
        x_min = -2.0f,
        x_max = -1.0f,
        z_min = 1.0f,
        z_max = 2.0f,
        gizmoColor = Color.blue
    };

    public Zone rightReportZone = new Zone
    {
        name = "Right Report",
        x_min = 1.0f,
        x_max = 2.0f,
        z_min = 1.0f,
        z_max = 2.0f,
        gizmoColor = Color.red
    };

    [Header("Debug")]
    public bool showGizmos = true;
    public float gizmoHeight = 0.05f;

    public bool IsInStartZone(Vector3 position) => startZone.Contains(position);
    public bool IsInLeftReportZone(Vector3 position) => leftReportZone.Contains(position);
    public bool IsInRightReportZone(Vector3 position) => rightReportZone.Contains(position);

    void OnDrawGizmos()
    {
        if (!showGizmos) return;

        DrawZone(startZone);
        DrawZone(leftReportZone);
        DrawZone(rightReportZone);
    }

    void DrawZone(Zone zone)
    {
        Gizmos.color = zone.gizmoColor;
        Vector3 center = zone.GetCenter();
        center.y = gizmoHeight;
        Vector3 size = zone.GetSize();

        // Draw filled rectangle on ground
        Gizmos.DrawCube(center, size);

        // Draw outline
        Gizmos.color = new Color(zone.gizmoColor.r, zone.gizmoColor.g, zone.gizmoColor.b, 1f);
        Gizmos.DrawWireCube(center, size);

#if UNITY_EDITOR
        // Draw label
        UnityEditor.Handles.Label(center + Vector3.up * 0.5f, zone.name);
#endif
    }
}