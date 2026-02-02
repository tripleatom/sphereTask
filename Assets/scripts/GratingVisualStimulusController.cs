using UnityEngine;

/// <summary>
/// Controls visual stimulus presentation for grating orientation discrimination task.
/// Uses DriftingGratingController for grating parameters and GlobalColorOverride for gray/override control.
/// Similar to VisualStimulusController but for gratings instead of colors.
/// </summary>
public class GratingVisualStimulusController : MonoBehaviour
{
    [Header("References")]
    public DriftingGratingController gratingController;
    public GlobalColorOverride colorOverride;

    [Header("Grating 1 Parameters")]
    [Tooltip("Grating 1 orientation (degrees)")]
    public float grating1Orientation = 45f;

    [Tooltip("Grating 1 spatial frequency (cycles/degree)")]
    public float grating1SpatialFreq = 0.1f;

    [Tooltip("Grating 1 temporal frequency (Hz), 0 = static")]
    public float grating1TemporalFreq = 2f;

    [Header("Grating 2 Parameters")]
    [Tooltip("Grating 2 orientation (degrees)")]
    public float grating2Orientation = 135f;

    [Tooltip("Grating 2 spatial frequency (cycles/degree)")]
    public float grating2SpatialFreq = 0.1f;

    [Tooltip("Grating 2 temporal frequency (Hz), 0 = static")]
    public float grating2TemporalFreq = 2f;

    [Header("Shared Parameters")]
    [Range(0, 1)]
    [Tooltip("Contrast (0-1)")]
    public float contrast = 1f;

    [Header("Debug")]
    public bool debugMode = false;

    void Awake()
    {
        if (gratingController == null)
        {
            gratingController = GetComponent<DriftingGratingController>();
        }

        if (gratingController == null)
        {
            gratingController = FindFirstObjectByType<DriftingGratingController>();
        }

        if (gratingController == null)
        {
            Debug.LogError("[GratingVisualStimulus] DriftingGratingController not found!");
        }

        // Find GlobalColorOverride (should be on same GameObject as DriftingGratingController)
        if (colorOverride == null && gratingController != null)
        {
            colorOverride = gratingController.GetComponent<GlobalColorOverride>();
        }

        if (colorOverride == null)
        {
            colorOverride = FindFirstObjectByType<GlobalColorOverride>();
        }

        if (colorOverride == null)
        {
            Debug.LogWarning("[GratingVisualStimulus] GlobalColorOverride not found - gray control may not work correctly!");
        }
    }

    void Start()
    {
        // Start with gray screen
        ShowGray();
    }

    /// <summary>
    /// Show gray screen (inter-trial state)
    /// </summary>
    public void ShowGray()
    {
        // Use global override for reliable gray screen
        if (colorOverride != null)
        {
            colorOverride.SetToGray(0.5f);
        }

        // Photodiode OFF (gray = no stimulus)
        SetPhotodiodeValue(0f);

        if (debugMode)
            Debug.Log("[GratingVisualStimulus] Gray screen - Photodiode OFF");
    }

    /// <summary>
    /// Show grating1 on left, grating2 on right
    /// </summary>
    public void ShowGrating1Left()
    {
        if (gratingController == null) return;

        // Disable gray/override to show gratings
        if (colorOverride != null)
        {
            colorOverride.ShowGratings();
        }

        gratingController.SetLeftGrating(grating1Orientation, grating1SpatialFreq, contrast, grating1TemporalFreq);
        gratingController.SetRightGrating(grating2Orientation, grating2SpatialFreq, contrast, grating2TemporalFreq);

        // Photodiode ON (stimulus presented)
        SetPhotodiodeValue(1f);

        if (debugMode)
            Debug.Log($"[GratingVisualStimulus] Left: G1({grating1Orientation}°, SF={grating1SpatialFreq}, TF={grating1TemporalFreq}), Right: G2({grating2Orientation}°, SF={grating2SpatialFreq}, TF={grating2TemporalFreq}) - Photodiode ON");
    }

    /// <summary>
    /// Show grating2 on left, grating1 on right
    /// </summary>
    public void ShowGrating1Right()
    {
        if (gratingController == null) return;

        // Disable gray/override to show gratings
        if (colorOverride != null)
        {
            colorOverride.ShowGratings();
        }

        gratingController.SetLeftGrating(grating2Orientation, grating2SpatialFreq, contrast, grating2TemporalFreq);
        gratingController.SetRightGrating(grating1Orientation, grating1SpatialFreq, contrast, grating1TemporalFreq);

        // Photodiode ON (stimulus presented)
        SetPhotodiodeValue(1f);

        if (debugMode)
            Debug.Log($"[GratingVisualStimulus] Left: G2({grating2Orientation}°, SF={grating2SpatialFreq}, TF={grating2TemporalFreq}), Right: G1({grating1Orientation}°, SF={grating1SpatialFreq}, TF={grating1TemporalFreq}) - Photodiode ON");
    }

    /// <summary>
    /// Show stimulus for grating discrimination task.
    /// </summary>
    /// <param name="rewardedOnLeft">True = rewarded grating on left side</param>
    /// <param name="rewardGrating1">True = grating1 is rewarded, False = grating2 is rewarded</param>
    public void ShowStimulus(bool rewardedOnLeft, bool rewardGrating1 = true)
    {
        if (rewardGrating1)
        {
            if (rewardedOnLeft)
                ShowGrating1Left();
            else
                ShowGrating1Right();
        }
        else
        {
            if (rewardedOnLeft)
                ShowGrating1Right();  // grating2 on left
            else
                ShowGrating1Left();   // grating2 on right
        }
    }

    /// <summary>
    /// Turn off stimulus (same as ShowGray)
    /// </summary>
    public void TurnOff()
    {
        ShowGray();
    }

    /// <summary>
    /// Set photodiode value for synchronization
    /// </summary>
    private void SetPhotodiodeValue(float value)
    {
        MouseHeadAgent.PhotodiodeValue = value;

        if (debugMode)
            Debug.Log($"[GratingVisualStimulus] Photodiode set to: {value}");
    }

    // ========== Configuration API ==========

    /// <summary>
    /// Set both grating orientations
    /// </summary>
    public void SetGratingOrientations(float grating1Ori, float grating2Ori)
    {
        grating1Orientation = grating1Ori;
        grating2Orientation = grating2Ori;
    }

    /// <summary>
    /// Set grating 1 parameters (orientation, spatial freq, temporal freq)
    /// </summary>
    public void SetGrating1Parameters(float orientation, float spatialFreq, float temporalFreq)
    {
        grating1Orientation = orientation;
        grating1SpatialFreq = spatialFreq;
        grating1TemporalFreq = temporalFreq;
    }

    /// <summary>
    /// Set grating 2 parameters (orientation, spatial freq, temporal freq)
    /// </summary>
    public void SetGrating2Parameters(float orientation, float spatialFreq, float temporalFreq)
    {
        grating2Orientation = orientation;
        grating2SpatialFreq = spatialFreq;
        grating2TemporalFreq = temporalFreq;
    }

    /// <summary>
    /// Set shared contrast
    /// </summary>
    public void SetContrast(float newContrast)
    {
        contrast = Mathf.Clamp01(newContrast);
    }

    /// <summary>
    /// Get current grating orientations
    /// </summary>
    public (float grating1Ori, float grating2Ori) GetGratingOrientations()
    {
        return (grating1Orientation, grating2Orientation);
    }

    /// <summary>
    /// Get grating 1 parameters
    /// </summary>
    public (float orientation, float spatialFreq, float temporalFreq) GetGrating1Parameters()
    {
        return (grating1Orientation, grating1SpatialFreq, grating1TemporalFreq);
    }

    /// <summary>
    /// Get grating 2 parameters
    /// </summary>
    public (float orientation, float spatialFreq, float temporalFreq) GetGrating2Parameters()
    {
        return (grating2Orientation, grating2SpatialFreq, grating2TemporalFreq);
    }

    /// <summary>
    /// Get shared contrast
    /// </summary>
    public float GetContrast()
    {
        return contrast;
    }

    // ========== Test Methods ==========

    public void TestGrating1Left() => ShowGrating1Left();
    public void TestGrating1Right() => ShowGrating1Right();
    public void TestGray() => ShowGray();

    /// <summary>
    /// Show grating1 on LEFT side only, RIGHT side is gray
    /// </summary>
    public void TestLeftOnly()
    {
        if (gratingController == null) return;

        // Set left grating, right gray
        if (colorOverride != null)
        {
            colorOverride.SetLeftGray(false);
            colorOverride.SetRightGray(true);
        }

        gratingController.SetLeftGrating(grating1Orientation, grating1SpatialFreq, contrast, grating1TemporalFreq);

        if (debugMode)
            Debug.Log($"[GratingVisualStimulus] Left: G1({grating1Orientation}°), Right: GRAY");
    }

    /// <summary>
    /// Show grating1 on RIGHT side only, LEFT side is gray
    /// </summary>
    public void TestRightOnly()
    {
        if (gratingController == null) return;

        // Set right grating, left gray
        if (colorOverride != null)
        {
            colorOverride.SetLeftGray(true);
            colorOverride.SetRightGray(false);
        }

        gratingController.SetRightGrating(grating1Orientation, grating1SpatialFreq, contrast, grating1TemporalFreq);

        if (debugMode)
            Debug.Log($"[GratingVisualStimulus] Left: GRAY, Right: G1({grating1Orientation}°)");
    }
}
