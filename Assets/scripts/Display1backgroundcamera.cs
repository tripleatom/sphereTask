using UnityEngine;

/// <summary>
/// Creates a simple camera for Display 1 to prevent flickering
/// This camera just shows a solid background color
/// </summary>
[ExecuteInEditMode]
public class Display1BackgroundCamera : MonoBehaviour
{
    [Header("Background Settings")]
    [Tooltip("Background color for Display 1")]
    public Color backgroundColor = Color.black;

    [Tooltip("Camera depth - keep low so GUI renders on top")]
    public int depth = -10;

    private Camera cam;

    void Awake()
    {
        SetupCamera();
    }

    void OnEnable()
    {
        SetupCamera();
    }

    void SetupCamera()
    {
        // Get or add camera component
        cam = GetComponent<Camera>();
        if (cam == null)
        {
            cam = gameObject.AddComponent<Camera>();
            Debug.Log("[Display1Background] Added camera component");
        }

        // Configure camera for stable background
        cam.targetDisplay = 0;              // Display 1 (index 0)
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = backgroundColor;
        cam.cullingMask = 0;                // Don't render any objects
        cam.depth = depth;                  // Render first (before other cameras)
        cam.orthographic = true;            // 2D orthographic view
        cam.orthographicSize = 5;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 1000f;

        Debug.Log("[Display1Background] Background camera configured for Display 1");
    }

    void Update()
    {
        // Make sure settings stay correct
        if (cam != null)
        {
            cam.backgroundColor = backgroundColor;
            cam.depth = depth;
            cam.targetDisplay = 0;
        }
    }
}