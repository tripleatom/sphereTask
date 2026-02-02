using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Core controller for drifting grating visual stimuli on a sphere.
/// Handles material properties for left/right hemisphere gratings.
/// Gray/override control is handled by GlobalColorOverride component.
/// Similar to DualPatchController but for sinusoidal gratings.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Renderer))]
public class DriftingGratingController : MonoBehaviour
{
    [Header("Material")]
    [Tooltip("If null, will use the Renderer's sharedMaterial")]
    public Material mat;

    [Header("Left Patch Bounds")]
    [Range(0, 45)] public float leftEdgeFadeDeg = 5f;
    public float leftMinAzDeg = -180f;
    public float leftMaxAzDeg = 0f;
    public float leftMinAltDeg = -90f;
    public float leftMaxAltDeg = 90f;

    [Header("Right Patch Bounds")]
    [Range(0, 45)] public float rightEdgeFadeDeg = 5f;
    public float rightMinAzDeg = 0f;
    public float rightMaxAzDeg = 180f;
    public float rightMinAltDeg = -90f;
    public float rightMaxAltDeg = 90f;

    [Header("Left Hemisphere")]
    public float spatialFreqL = 0.1f;
    [Range(0, 1)] public float contrastL = 1f;
    public float phaseL = 0f;
    [Range(0, 360)] public float orientationL = 0f;
    public float temporalFreqL = 2f;
    public bool enableTemporalL = true;

    [Header("Right Hemisphere")]
    public float spatialFreqR = 0.1f;
    [Range(0, 1)] public float contrastR = 1f;
    public float phaseR = 0f;
    [Range(0, 360)] public float orientationR = 0f;
    public float temporalFreqR = 2f;
    public bool enableTemporalR = true;

    [Header("Global Controls")]
    public bool enableGlobalTemporal = true;
    public bool pauseTemporal = false;

    [HideInInspector]
    public float headYawDeg;

    // Private state
    private Renderer m_Renderer;
    private float temporalStartTime;
    private float pausedTime = 0f;
    private bool wasPaused = false;
    private int lastChangeFrame = -1;
    private bool materialInitialized = false;

    void Awake()
    {
        m_Renderer = GetComponent<Renderer>();
        InitializeMaterial();
        temporalStartTime = Time.time;
        // Note: Gray screen control is handled by GlobalColorOverride component
    }

    void Update()
    {
        if (Time.frameCount != lastChangeFrame)
        {
            lastChangeFrame = Time.frameCount;

            HandlePauseResume();
            ApplyParams();
        }
    }

    void OnValidate()
    {
        if (m_Renderer == null) m_Renderer = GetComponent<Renderer>();
        InitializeMaterial();
        ApplyParams();
    }

    private void InitializeMaterial()
    {
        if (!m_Renderer) m_Renderer = GetComponent<Renderer>();

        if (Application.isPlaying)
        {
            // Only create runtime material instance once
            if (!materialInitialized)
            {
                mat = new Material(m_Renderer.material);
                m_Renderer.sharedMaterial = mat;  // Use sharedMaterial so GlobalColorOverride can access same instance
                materialInitialized = true;
            }
        }
        else
        {
            if (mat == null)
            {
                mat = m_Renderer.sharedMaterial;
            }
        }

        if (!mat)
        {
            Debug.LogError($"[DriftingGrating] No material on {gameObject.name}!");
        }
    }

    void HandlePauseResume()
    {
        if (pauseTemporal && !wasPaused)
        {
            pausedTime = Time.time;
            wasPaused = true;
        }
        else if (!pauseTemporal && wasPaused)
        {
            float pauseDuration = Time.time - pausedTime;
            temporalStartTime += pauseDuration;
            wasPaused = false;
        }
    }

    public void ApplyParams()
    {
        if (!mat)
        {
            InitializeMaterial();
            if (!mat) return;
        }

        // Note: Gray flags (_GrayLeft, _GrayRight) are controlled by GlobalColorOverride

        // Patch edge fade
        mat.SetFloat("_LeftEdgeFadeDeg", leftEdgeFadeDeg);
        mat.SetFloat("_RightEdgeFadeDeg", rightEdgeFadeDeg);

        // Left patch bounds
        mat.SetFloat("_LeftMinAzDeg", leftMinAzDeg);
        mat.SetFloat("_LeftMaxAzDeg", leftMaxAzDeg);
        mat.SetFloat("_LeftMinAltDeg", leftMinAltDeg);
        mat.SetFloat("_LeftMaxAltDeg", leftMaxAltDeg);

        // Right patch bounds
        mat.SetFloat("_RightMinAzDeg", rightMinAzDeg);
        mat.SetFloat("_RightMaxAzDeg", rightMaxAzDeg);
        mat.SetFloat("_RightMinAltDeg", rightMinAltDeg);
        mat.SetFloat("_RightMaxAltDeg", rightMaxAltDeg);

        // Left hemisphere
        mat.SetFloat("_SpatialFreqL", spatialFreqL);
        mat.SetFloat("_ContrastL", contrastL);
        mat.SetFloat("_PhaseL", phaseL);
        mat.SetFloat("_OrientationL", orientationL);

        float effectiveTemporalFreqL = (enableGlobalTemporal && enableTemporalL && !pauseTemporal) ? temporalFreqL : 0f;
        mat.SetFloat("_TemporalFreqL", effectiveTemporalFreqL);

        // Right hemisphere
        mat.SetFloat("_SpatialFreqR", spatialFreqR);
        mat.SetFloat("_ContrastR", contrastR);
        mat.SetFloat("_PhaseR", phaseR);
        mat.SetFloat("_OrientationR", orientationR);

        float effectiveTemporalFreqR = (enableGlobalTemporal && enableTemporalR && !pauseTemporal) ? temporalFreqR : 0f;
        mat.SetFloat("_TemporalFreqR", effectiveTemporalFreqR);

        // Note: _BaseGray is controlled by GlobalColorOverride

        // Head yaw - set to 0 since sphere already rotates with head via SphereStabilizer
        // The left/right split follows head direction through the sphere's transform rotation
        headYawDeg = 0f;
        mat.SetFloat("_HeadYawDeg", headYawDeg);

#if UNITY_EDITOR
        if (!Application.isPlaying && mat)
        {
            EditorUtility.SetDirty(mat);
        }
#endif
    }

    // ========== Public API ==========

    /// <summary>
    /// Set left hemisphere grating parameters
    /// </summary>
    public void SetLeftGrating(float orientation, float spatialFreq, float contrast, float temporalFreq = 0f)
    {
        orientationL = orientation;
        spatialFreqL = spatialFreq;
        contrastL = contrast;
        temporalFreqL = temporalFreq;
        enableTemporalL = temporalFreq > 0;
        ApplyParams();
    }

    /// <summary>
    /// Set right hemisphere grating parameters
    /// </summary>
    public void SetRightGrating(float orientation, float spatialFreq, float contrast, float temporalFreq = 0f)
    {
        orientationR = orientation;
        spatialFreqR = spatialFreq;
        contrastR = contrast;
        temporalFreqR = temporalFreq;
        enableTemporalR = temporalFreq > 0;
        ApplyParams();
    }

    /// <summary>
    /// Set orientation for left hemisphere only
    /// </summary>
    public void SetLeftOrientation(float orientation)
    {
        orientationL = orientation;
        ApplyParams();
    }

    /// <summary>
    /// Set orientation for right hemisphere only
    /// </summary>
    public void SetRightOrientation(float orientation)
    {
        orientationR = orientation;
        ApplyParams();
    }

    /// <summary>
    /// Set contrast for both hemispheres
    /// </summary>
    public void SetBothContrast(float contrast)
    {
        contrastL = contrast;
        contrastR = contrast;
        ApplyParams();
    }

    /// <summary>
    /// Set spatial frequency for both hemispheres
    /// </summary>
    public void SetBothSpatialFreq(float freq)
    {
        spatialFreqL = freq;
        spatialFreqR = freq;
        ApplyParams();
    }

    /// <summary>
    /// Set temporal frequency for both hemispheres
    /// </summary>
    public void SetBothTemporalFreq(float freq)
    {
        temporalFreqL = freq;
        temporalFreqR = freq;
        ApplyParams();
    }

    /// <summary>
    /// Reset temporal animation to initial phase
    /// </summary>
    public void ResetTemporal()
    {
        temporalStartTime = Time.time;
        pausedTime = 0f;
        wasPaused = false;
    }

    /// <summary>
    /// Start temporal drift
    /// </summary>
    public void StartTemporal()
    {
        enableGlobalTemporal = true;
        pauseTemporal = false;
        ApplyParams();
    }

    /// <summary>
    /// Stop temporal drift
    /// </summary>
    public void StopTemporal()
    {
        enableGlobalTemporal = false;
        ApplyParams();
    }

    /// <summary>
    /// Pause temporal drift
    /// </summary>
    public void PauseTemporal()
    {
        pauseTemporal = true;
    }

    /// <summary>
    /// Resume temporal drift
    /// </summary>
    public void ResumeTemporal()
    {
        pauseTemporal = false;
    }

    // ========== Patch Bounds API ==========

    /// <summary>
    /// Set left patch bounds (azimuth and altitude in degrees)
    /// </summary>
    /// <param name="minAz">Minimum azimuth (-180 to 180)</param>
    /// <param name="maxAz">Maximum azimuth (-180 to 180)</param>
    /// <param name="minAlt">Minimum altitude (-90 to 90)</param>
    /// <param name="maxAlt">Maximum altitude (-90 to 90)</param>
    public void SetLeftPatchBounds(float minAz, float maxAz, float minAlt, float maxAlt)
    {
        leftMinAzDeg = minAz;
        leftMaxAzDeg = maxAz;
        leftMinAltDeg = minAlt;
        leftMaxAltDeg = maxAlt;
        ApplyParams();
    }

    /// <summary>
    /// Set right patch bounds (azimuth and altitude in degrees)
    /// </summary>
    /// <param name="minAz">Minimum azimuth (-180 to 180)</param>
    /// <param name="maxAz">Maximum azimuth (-180 to 180)</param>
    /// <param name="minAlt">Minimum altitude (-90 to 90)</param>
    /// <param name="maxAlt">Maximum altitude (-90 to 90)</param>
    public void SetRightPatchBounds(float minAz, float maxAz, float minAlt, float maxAlt)
    {
        rightMinAzDeg = minAz;
        rightMaxAzDeg = maxAz;
        rightMinAltDeg = minAlt;
        rightMaxAltDeg = maxAlt;
        ApplyParams();
    }

    /// <summary>
    /// Set both patches to symmetric bounds around the seam
    /// </summary>
    /// <param name="azExtent">Azimuth extent from seam (e.g., 90 means left: -180 to 0, right: 0 to 180)</param>
    /// <param name="minAlt">Minimum altitude for both patches</param>
    /// <param name="maxAlt">Maximum altitude for both patches</param>
    public void SetSymmetricPatchBounds(float azExtent, float minAlt = -90f, float maxAlt = 90f)
    {
        leftMinAzDeg = -azExtent;
        leftMaxAzDeg = 0f;
        rightMinAzDeg = 0f;
        rightMaxAzDeg = azExtent;
        leftMinAltDeg = minAlt;
        leftMaxAltDeg = maxAlt;
        rightMinAltDeg = minAlt;
        rightMaxAltDeg = maxAlt;
        ApplyParams();
    }

    /// <summary>
    /// Set altitude range for both patches
    /// </summary>
    public void SetAltitudeRange(float minAlt, float maxAlt)
    {
        leftMinAltDeg = minAlt;
        leftMaxAltDeg = maxAlt;
        rightMinAltDeg = minAlt;
        rightMaxAltDeg = maxAlt;
        ApplyParams();
    }

    /// <summary>
    /// Reset patch bounds to full hemisphere defaults
    /// </summary>
    public void ResetPatchBounds()
    {
        leftMinAzDeg = -180f;
        leftMaxAzDeg = 0f;
        leftMinAltDeg = -90f;
        leftMaxAltDeg = 90f;
        rightMinAzDeg = 0f;
        rightMaxAzDeg = 180f;
        rightMinAltDeg = -90f;
        rightMaxAltDeg = 90f;
        ApplyParams();
    }

    void OnDestroy()
    {
        if (mat && Application.isPlaying) Destroy(mat);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;

        Vector3 center = transform.position;
        float radius = transform.localScale.x * 0.5f;

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(center, radius);

        // Get gray status from GlobalColorOverride if available
        var colorOverride = GetComponent<GlobalColorOverride>();
        string grayStatus = "Grating";
        if (colorOverride != null)
        {
            grayStatus = colorOverride.IsOverrideActive ? "OVERRIDE" :
                        colorOverride.IsBothGray ? "GRAY" :
                        colorOverride.IsLeftGray ? "L:Gray R:Grating" :
                        colorOverride.IsRightGray ? "L:Grating R:Gray" : "Both Gratings";
        }

        UnityEditor.Handles.Label(center + Vector3.up * 2.5f,
            $"{grayStatus}\n" +
            $"L: Ori={orientationL:F0}° SF={spatialFreqL:F2} C={contrastL:F2}\n" +
            $"R: Ori={orientationR:F0}° SF={spatialFreqR:F2} C={contrastR:F2}");
    }
#endif
}
