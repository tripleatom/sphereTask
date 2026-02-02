using UnityEngine;

/// <summary>
/// Controls visual stimulus presentation via DualPatchController and GlobalColorOverride
/// Also controls photodiode signal for synchronization
/// </summary>
public class VisualStimulusController : MonoBehaviour
{
    [Header("References")]
    public DualPatchController dualPatchController;
    public GlobalColorOverride globalColorOverride;

    [Header("Stimulus Colors")]
    public Color whiteColor = Color.white;
    public Color blackColor = Color.black;
    public Color grayColor = new Color(0.5f, 0.5f, 0.5f);

    [Header("Debug")]
    public bool debugMode = false;

    void Awake()
    {
        if (dualPatchController == null)
        {
            dualPatchController = GetComponent<DualPatchController>();
        }

        if (globalColorOverride == null)
        {
            globalColorOverride = GetComponent<GlobalColorOverride>();
        }

        if (dualPatchController == null)
        {
            Debug.LogError("[VisualStimulus] DualPatchController not found!");
        }

        if (globalColorOverride == null)
        {
            Debug.LogError("[VisualStimulus] GlobalColorOverride not found!");
        }
    }

    /// <summary>
    /// Show gray screen (inter-trial state)
    /// </summary>
    public void ShowGray()
    {
        if (globalColorOverride == null) return;

        globalColorOverride.SetGlobalOverride(true, grayColor);

        // Photodiode OFF (gray = no stimulus)
        SetPhotodiodeValue(0f);

        if (debugMode)
            Debug.Log("[VisualStimulus] Gray screen - Photodiode OFF");
    }

    /// <summary>
    /// Show white on left, black on right
    /// </summary>
    public void ShowWhiteLeft()
    {
        if (dualPatchController == null || globalColorOverride == null) return;

        globalColorOverride.DisableOverride();
        dualPatchController.SetLeftColor(whiteColor);
        dualPatchController.SetRightColor(blackColor);

        // Photodiode ON (stimulus presented)
        SetPhotodiodeValue(1f);

        if (debugMode)
            Debug.Log("[VisualStimulus] White LEFT, Black RIGHT - Photodiode ON");
    }

    /// <summary>
    /// Show white on right, black on left
    /// </summary>
    public void ShowWhiteRight()
    {
        if (dualPatchController == null || globalColorOverride == null) return;

        globalColorOverride.DisableOverride();
        dualPatchController.SetLeftColor(blackColor);
        dualPatchController.SetRightColor(whiteColor);

        // Photodiode ON (stimulus presented)
        SetPhotodiodeValue(1f);

        if (debugMode)
            Debug.Log("[VisualStimulus] Black LEFT, White RIGHT - Photodiode ON");
    }

    /// <summary>
    /// Show stimulus based on white side
    /// </summary>
    /// <param name="whiteOnLeft">True = white on left, False = white on right</param>
    public void ShowStimulus(bool whiteOnLeft)
    {
        if (whiteOnLeft)
            ShowWhiteLeft();
        else
            ShowWhiteRight();
    }

    /// <summary>
    /// Turn off all stimuli (gray screen)
    /// </summary>
    public void TurnOff()
    {
        ShowGray();
    }

    /// <summary>
    /// Set photodiode value for synchronization
    /// </summary>
    /// <param name="value">0 = OFF (black), 1 = ON (white)</param>
    private void SetPhotodiodeValue(float value)
    {
        MouseHeadAgent.PhotodiodeValue = value;

        if (debugMode)
            Debug.Log($"[VisualStimulus] Photodiode set to: {value}");
    }

    // Test methods for manual control
    public void TestWhiteLeft() => ShowWhiteLeft();
    public void TestWhiteRight() => ShowWhiteRight();
    public void TestGray() => ShowGray();
}