using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[RequireComponent(typeof(Renderer))]
public class HemisphereDotController : MonoBehaviour
{
    [Header("Global Override")]
    [Tooltip("When enabled, overrides the entire sphere with the selected color")]
    public bool useGlobalColorOverride = false;

    [Tooltip("Color to apply to the entire sphere when override is enabled")]
    public Color globalOverrideColor = Color.white;

    [Header("Grid Settings")]
    [Min(1)] public int nAzi = 8;
    [Min(1)] public int nAlt = 4;

    [Tooltip("0 → first cell, up to nAzi*nAlt - 1")]
    public int dotIndex = 0;

    [Header("Appearance")]
    [Range(0, 1)] public float dotColor = 1f;
    public Color baseGray = new(0.5f, 0.5f, 0.5f, 1f);

    [Header("Az/Alt Ranges (°) - Left Eye Field")]
    [Tooltip("Left eye field: 90° = forward, 180° = full left")]
    public float minAzDeg = 90f;    // Forward direction
    public float maxAzDeg = 180f;   // Full left
    public float minAltDeg = -30f;  // Below horizon
    public float maxAltDeg = 60f;   // Above horizon

    [Header("Head Tracking")]
    [Tooltip("Follow the animal's head position and rotation")]
    public bool followAnimalHead = true;

    [Tooltip("Offset from animal's head position")]
    public Vector3 headOffset = Vector3.zero;

    [Header("Debug Info")]
    [SerializeField, Tooltip("Total grid cells")]
    private int totalCells = 0;
    [SerializeField, Tooltip("Current grid coordinates")]
    private Vector2Int gridCoords = Vector2Int.zero;
    [SerializeField, Tooltip("Global override active")]
    private bool isOverrideActive = false;

    private Material mat;
    private Renderer ren;

    // Previous values for change detection
    private int prevNAzi, prevNAlt, prevDotIndex;
    private float prevDotColor, prevMinAz, prevMaxAz, prevMinAlt, prevMaxAlt;
    private Color prevBaseGray;
    private bool prevFollowHead;
    private Vector3 prevHeadOffset;
    private bool prevUseGlobalOverride;
    private Color prevGlobalOverrideColor;

    void Awake()
    {
        ren = GetComponent<Renderer>();
        InitializeMaterial();
        StoreCurrentValues();
        ApplyParams();
    }

    void Start()
    {
        if (!mat)
        {
            InitializeMaterial();
        }
        ApplyParams();
    }

    void Update()
    {
        // Update sphere position and rotation to follow animal's head
        if (followAnimalHead)
        {
            UpdateSphereTransform();
        }

        // Detect changes and update accordingly
        if (HasValuesChanged())
        {
            ApplyParams();
            StoreCurrentValues();
        }
    }

    void UpdateSphereTransform()
    {
        // Get current head position and rotation from the animal
        Vector3 animalHeadPos = MouseHeadAgent.HeadPosition;
        Quaternion animalHeadRot = MouseHeadAgent.HeadRotation;

        // Debug output occasionally
        if (Time.frameCount % 180 == 0) // Every 3 seconds
        {
            //Debug.Log($"Sphere following head - Pos: {animalHeadPos:F2}, Rot: {animalHeadRot.eulerAngles:F1}");
        }

        // Check if we have valid head tracking data
        if (animalHeadPos == Vector3.zero && animalHeadRot == Quaternion.identity)
        {
            if (Time.frameCount % 300 == 0) // Every 5 seconds
            {
                Debug.LogWarning("No head tracking data received! Make sure FakeAnimalTester is running.");
            }
            return;
        }

        // Move sphere to animal's head position (with optional offset)
        
        // Rotate sphere to match animal's head orientation
        transform.SetPositionAndRotation(animalHeadPos + animalHeadRot * headOffset, animalHeadRot);
    }

    void OnValidate()
    {
        if (!ren) ren = GetComponent<Renderer>();

        // Validate ranges
        ValidateRanges();

        if (ren && ren.sharedMaterial)
        {
            InitializeMaterial();
            ApplyParams();
        }

        // Update debug info
        isOverrideActive = useGlobalColorOverride;
    }

    private void InitializeMaterial()
    {
        if (!ren) ren = GetComponent<Renderer>();

        if (Application.isPlaying)
        {
            // Create instance in play mode to avoid affecting other objects
            if (ren.material != null)
            {
                mat = new Material(ren.material);
                ren.material = mat;
            }
        }
        else
        {
            // Use shared material in edit mode
            mat = ren.sharedMaterial;
        }

        if (!mat)
        {
            Debug.LogError($"No material found on {gameObject.name}! Make sure the renderer has a material with the HemisphereDotPattern shader.");
        }
    }

    private bool HasValuesChanged()
    {
        return nAzi != prevNAzi ||
               nAlt != prevNAlt ||
               dotIndex != prevDotIndex ||
               !Mathf.Approximately(dotColor, prevDotColor) ||
               !Mathf.Approximately(minAzDeg, prevMinAz) ||
               !Mathf.Approximately(maxAzDeg, prevMaxAz) ||
               !Mathf.Approximately(minAltDeg, prevMinAlt) ||
               !Mathf.Approximately(maxAltDeg, prevMaxAlt) ||
               baseGray != prevBaseGray ||
               followAnimalHead != prevFollowHead ||
               headOffset != prevHeadOffset ||
               useGlobalColorOverride != prevUseGlobalOverride ||
               globalOverrideColor != prevGlobalOverrideColor;
    }

    private void StoreCurrentValues()
    {
        prevNAzi = nAzi;
        prevNAlt = nAlt;
        prevDotIndex = dotIndex;
        prevDotColor = dotColor;
        prevMinAz = minAzDeg;
        prevMaxAz = maxAzDeg;
        prevMinAlt = minAltDeg;
        prevMaxAlt = maxAltDeg;
        prevBaseGray = baseGray;
        prevFollowHead = followAnimalHead;
        prevHeadOffset = headOffset;
        prevUseGlobalOverride = useGlobalColorOverride;
        prevGlobalOverrideColor = globalOverrideColor;
    }

    private void ValidateRanges()
    {
        // Ensure valid grid sizes
        nAzi = Mathf.Max(1, nAzi);
        nAlt = Mathf.Max(1, nAlt);

        // Ensure valid angle ranges
        if (minAzDeg >= maxAzDeg)
        {
            Debug.LogWarning("minAzDeg should be less than maxAzDeg");
            maxAzDeg = minAzDeg + 1f;
        }

        if (minAltDeg >= maxAltDeg)
        {
            Debug.LogWarning("minAltDeg should be less than maxAltDeg");
            maxAltDeg = minAltDeg + 1f;
        }

        // Clamp altitude to valid range [-90, 90]
        minAltDeg = Mathf.Clamp(minAltDeg, -90f, 90f);
        maxAltDeg = Mathf.Clamp(maxAltDeg, -90f, 90f);

        // Clamp azimuth to valid range [-180, 180]
        minAzDeg = Mathf.Clamp(minAzDeg, -180f, 180f);
        maxAzDeg = Mathf.Clamp(maxAzDeg, -180f, 180f);

        // Update total cells and clamp dot index
        totalCells = nAzi * nAlt;
        dotIndex = Mathf.Clamp(dotIndex, 0, totalCells - 1);

        // Update grid coordinates for debugging
        if (totalCells > 0)
        {
            gridCoords.x = dotIndex % nAzi;  // azimuth index
            gridCoords.y = dotIndex / nAzi;  // altitude index
        }
    }

    public void ApplyParams()
    {
        if (!mat) return;

        ValidateRanges();

        try
        {
            // First, check if global override is active
            if (useGlobalColorOverride)
            {
                // Set shader to use global override mode
                mat.SetFloat("_UseGlobalOverride", 1f);
                mat.SetColor("_GlobalOverrideColor", globalOverrideColor);

                // Still set other parameters in case override is disabled
                mat.SetFloat("_GridAzi", (float)nAzi);
                mat.SetFloat("_GridAlt", (float)nAlt);
                mat.SetFloat("_DotIndex", (float)dotIndex);
                mat.SetFloat("_DotColor", dotColor);
                mat.SetColor("_BaseGray", baseGray);
                mat.SetFloat("_MinAzDeg", minAzDeg);
                mat.SetFloat("_MaxAzDeg", maxAzDeg);
                mat.SetFloat("_MinAltDeg", minAltDeg);
                mat.SetFloat("_MaxAltDeg", maxAltDeg);
            }
            else
            {
                // Normal dot pattern mode
                mat.SetFloat("_UseGlobalOverride", 0f);
                mat.SetFloat("_GridAzi", (float)nAzi);
                mat.SetFloat("_GridAlt", (float)nAlt);
                mat.SetFloat("_DotIndex", (float)dotIndex);
                mat.SetFloat("_DotColor", dotColor);
                mat.SetColor("_BaseGray", baseGray);
                mat.SetFloat("_MinAzDeg", minAzDeg);
                mat.SetFloat("_MaxAzDeg", maxAzDeg);
                mat.SetFloat("_MinAltDeg", minAltDeg);
                mat.SetFloat("_MaxAltDeg", maxAltDeg);
            }

#if UNITY_EDITOR
            if (mat && !Application.isPlaying)
            {
                EditorUtility.SetDirty(mat);
            }
#endif
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to set shader properties: {e.Message}");
        }

        // Update debug info
        isOverrideActive = useGlobalColorOverride;
    }

    // Public methods for runtime control

    /// <summary>
    /// Enable or disable global color override
    /// </summary>
    public void SetGlobalColorOverride(bool enable, Color? color = null)
    {
        useGlobalColorOverride = enable;
        if (color.HasValue)
        {
            globalOverrideColor = color.Value;
        }
        ApplyParams();
    }

    /// <summary>
    /// Quick method to set sphere to white
    /// </summary>
    public void SetToWhite()
    {
        SetGlobalColorOverride(true, Color.white);
    }

    /// <summary>
    /// Quick method to set sphere to black
    /// </summary>
    public void SetToBlack()
    {
        SetGlobalColorOverride(true, Color.black);
    }

    /// <summary>
    /// Quick method to set sphere to gray
    /// </summary>
    public void SetToGray(float grayLevel = 0.5f)
    {
        Color gray = new(grayLevel, grayLevel, grayLevel, 1f);
        SetGlobalColorOverride(true, gray);
    }

    /// <summary>
    /// Quick method to set sphere to any custom color
    /// </summary>
    public void SetToColor(Color color)
    {
        SetGlobalColorOverride(true, color);
    }

    /// <summary>
    /// Disable global override and return to dot pattern
    /// </summary>
    public void DisableGlobalOverride()
    {
        SetGlobalColorOverride(false);
    }

    public void SetDotIndex(int index)
    {
        dotIndex = Mathf.Clamp(index, 0, (nAzi * nAlt) - 1);
        ApplyParams();
    }

    public void SetGridSize(int azi, int alt)
    {
        nAzi = Mathf.Max(1, azi);
        nAlt = Mathf.Max(1, alt);
        // Ensure dot index is still valid
        dotIndex = Mathf.Clamp(dotIndex, 0, (nAzi * nAlt) - 1);
        ApplyParams();
    }

    public void SetAngleRanges(float minAz, float maxAz, float minAlt, float maxAlt)
    {
        minAzDeg = minAz;
        maxAzDeg = maxAz;
        minAltDeg = minAlt;
        maxAltDeg = maxAlt;
        ApplyParams();
    }

    public void NextDot()
    {
        SetDotIndex((dotIndex + 1) % (nAzi * nAlt));
    }

    public void PreviousDot()
    {
        SetDotIndex((dotIndex - 1 + (nAzi * nAlt)) % (nAzi * nAlt));
    }

    public Vector2Int GetGridCoordinates(int index)
    {
        return new Vector2Int(index % nAzi, index / nAzi);
    }

    public int GetIndexFromCoordinates(int aziIndex, int altIndex)
    {
        return altIndex * nAzi + aziIndex;
    }

    void OnDestroy()
    {
        if (mat && Application.isPlaying)
        {
            Destroy(mat);
        }
    }

    // Gizmo drawing for debugging
    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;

        Gizmos.color = Color.yellow;
        Vector3 center = transform.position;

        // Draw sphere bounds
        Gizmos.DrawWireSphere(center, transform.localScale.x * 0.5f);

        // Draw forward direction (animal's looking direction)
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(center, transform.forward * 2f);

        // Draw left direction (90° from forward)
        Gizmos.color = Color.red;
        Vector3 leftDir = -transform.right; // Left is negative right
        Gizmos.DrawRay(center, leftDir * 2f);

        // Draw visual field boundaries
        Gizmos.color = Color.green;
        // Forward direction (90°)
        Vector3 forwardBoundary = Quaternion.AngleAxis(90f, Vector3.up) * transform.forward;
        Gizmos.DrawRay(center, forwardBoundary * 1.5f);

        // Full left direction (180°)
        Vector3 leftBoundary = Quaternion.AngleAxis(180f, Vector3.up) * transform.forward;
        Gizmos.DrawRay(center, leftBoundary * 1.5f);

        // Draw text info
#if UNITY_EDITOR
        string overrideInfo = useGlobalColorOverride ?
            $"OVERRIDE: {globalOverrideColor}" :
            $"Dot: {dotIndex} ({gridCoords.x},{gridCoords.y})";

        UnityEditor.Handles.Label(center + Vector3.up * 2f,
            $"Left Eye Field\nGrid: {nAzi}x{nAlt}\n{overrideInfo}\nAz: [{minAzDeg:F0}°, {maxAzDeg:F0}°]\nAlt: [{minAltDeg:F0}°, {maxAltDeg:F0}°]");
#endif
    }
}