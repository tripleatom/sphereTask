using UnityEngine;

[ExecuteInEditMode]
[RequireComponent(typeof(Renderer))]
public class SplitLeftRightController : MonoBehaviour
{
    [Header("Material")]
    [Tooltip("If null, will use the Renderer's sharedMaterial")]
    public Material mat;

    [Header("Global Color Override")]
    [Tooltip("When enabled, overrides the entire sphere with the selected color")]
    public bool useGlobalColorOverride = false;

    [Tooltip("Color to apply to the entire sphere when override is enabled")]
    public Color globalOverrideColor = new Color(90f / 255f, 90f / 255f, 90f / 255f, 1f);

    [Header("Gray Modes (if no global override)")]
    public bool grayLeft = false;
    public bool grayRight = false;

    [Header("Seam Settings")]
    [Range(0, 90)] public float seamCenterDeg = 2f;
    [Range(0, 90)] public float seamFadeDeg = 3f;

    [Header("Left Hemisphere")]
    public float spatialFreqL = 10f;
    [Range(0, 1)] public float contrastL = 1f;
    public float phaseL = 0f;
    [Range(0, 180)] public float orientationL = 0f;

    [Header("Right Hemisphere")]
    public float spatialFreqR = 10f;
    [Range(0, 1)] public float contrastR = 1f;
    public float phaseR = 0f;
    [Range(0, 180)] public float orientationR = 0f;

    [Header("Shared")]
    public Color baseGray = Color.gray;

    [HideInInspector]
    public float headYawDeg;

    Renderer m_Renderer;

    void Awake()
    {
        m_Renderer = GetComponent<Renderer>();
        if (mat == null && m_Renderer.sharedMaterial != null)
        {
            mat = m_Renderer.sharedMaterial;
        }
    }

    void OnValidate()
    {
        // In edit‐mode, update the preview when fields change
        if (!Application.isPlaying)
        {
            if (m_Renderer == null) m_Renderer = GetComponent<Renderer>();
            if (mat == null && m_Renderer.sharedMaterial != null)
            {
                mat = m_Renderer.sharedMaterial;
            }
            ApplyToMaterial();
        }
    }

    void LateUpdate()
    {
        ApplyToMaterial();
    }

    void ApplyToMaterial()
    {
        if (mat == null) return;

        // NEW: Check global color override first
        if (useGlobalColorOverride)
        {
            mat.SetFloat("_UseGlobalOverride", 1f);
            mat.SetColor("_GlobalOverrideColor", globalOverrideColor);

            // Still set other parameters in case override is disabled later
            SetGratingParameters();
            return;
        }

        // Disable global override
        mat.SetFloat("_UseGlobalOverride", 0f);

        // Normal grating mode
        SetGratingParameters();
    }

    void SetGratingParameters()
    {
        // Per-hemisphere gray
        mat.SetFloat("_GrayLeft", grayLeft ? 1f : 0f);
        mat.SetFloat("_GrayRight", grayRight ? 1f : 0f);

        // Seam
        mat.SetFloat("_SeamCenterDeg", seamCenterDeg);
        mat.SetFloat("_SeamFadeDeg", seamFadeDeg);

        // Left grating
        mat.SetFloat("_SpatialFreqL", spatialFreqL);
        mat.SetFloat("_ContrastL", contrastL);
        mat.SetFloat("_PhaseL", phaseL);
        mat.SetFloat("_OrientationL", orientationL);

        // Right grating
        mat.SetFloat("_SpatialFreqR", spatialFreqR);
        mat.SetFloat("_ContrastR", contrastR);
        mat.SetFloat("_PhaseR", phaseR);
        mat.SetFloat("_OrientationR", orientationR);

        // Shared gray
        mat.SetColor("_BaseGray", baseGray);

        // Head yaw
        headYawDeg = MouseHeadAgent.HeadRotation.eulerAngles.y;
        mat.SetFloat("_HeadYawDeg", headYawDeg);
    }

    /// <summary>
    /// Force an immediate material update from external scripts.
    /// </summary>
    public void UpdateMaterial()
    {
        ApplyToMaterial();
    }

    // Public methods for controlling global override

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
        ApplyToMaterial();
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
        Color gray = new Color(grayLevel, grayLevel, grayLevel, 1f);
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
    /// Disable global override and return to grating pattern
    /// </summary>
    public void DisableGlobalOverride()
    {
        SetGlobalColorOverride(false);
    }

    /// <summary>
    /// Set left hemisphere grating parameters
    /// </summary>
    public void SetLeftGrating(float orientation, float spatialFreq, float contrast)
    {
        orientationL = orientation;
        spatialFreqL = spatialFreq;
        contrastL = contrast;
        ApplyToMaterial();
    }

    /// <summary>
    /// Set right hemisphere grating parameters
    /// </summary>
    public void SetRightGrating(float orientation, float spatialFreq, float contrast)
    {
        orientationR = orientation;
        spatialFreqR = spatialFreq;
        contrastR = contrast;
        ApplyToMaterial();
    }

    /// <summary>
    /// Clear gratings and set to gray
    /// </summary>
    public void ClearGratings()
    {
        SetToGray(0.5f);
    }
}