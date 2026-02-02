using UnityEngine;

/// <summary>
/// Unified component for global color override and per-hemisphere gray control.
/// Works with shaders that have _UseGlobalOverride, _GlobalOverrideColor, _GrayLeft, _GrayRight, and _BaseGray properties.
/// Priority: GlobalOverride > GrayLeft/GrayRight > Normal grating rendering
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Renderer))]
public class GlobalColorOverride : MonoBehaviour
{
    [Header("Global Override (Highest Priority)")]
    [Tooltip("When enabled, overrides the entire sphere with the selected color")]
    public bool useGlobalOverride = false;

    [Tooltip("Color to apply when global override is enabled")]
    public Color globalOverrideColor = new Color(0.5f, 0.5f, 0.5f, 1f);

    [Header("Hemisphere Gray Control")]
    [Tooltip("When enabled, left hemisphere shows gray instead of grating")]
    public bool grayLeft = false;

    [Tooltip("When enabled, right hemisphere shows gray instead of grating")]
    public bool grayRight = false;

    [Tooltip("Gray color for hemisphere override")]
    public Color baseGray = new Color(0.5f, 0.5f, 0.5f, 1f);

    private Material mat;
    private Renderer ren;

    void Awake()
    {
        InitializeMaterial();
    }

    void OnValidate()
    {
        if (ren == null) ren = GetComponent<Renderer>();
        InitializeMaterial();
        ApplyAll();
    }

    void Update()
    {
        ApplyAll();
    }

    /// <summary>
    /// Call this to refresh the material reference.
    /// Should be called after DriftingGratingController or DualPatchController has initialized.
    /// </summary>
    public void RefreshMaterial()
    {
        if (ren == null) ren = GetComponent<Renderer>();
        if (ren == null) return;

        // Get the current material instance from renderer (whatever was assigned by other controllers)
        // Use sharedMaterial to get the same instance without creating a new one
        mat = ren.sharedMaterial;
    }

    private void InitializeMaterial()
    {
        if (ren == null) ren = GetComponent<Renderer>();
        if (ren == null) return;

        if (Application.isPlaying)
        {
            // Delay getting material - let other controllers initialize first
            // mat will be set on first Update() or via RefreshMaterial()
            mat = null;
        }
        else
        {
            mat = ren.sharedMaterial;
        }
    }

    private void ApplyAll()
    {
        if (mat == null && Application.isPlaying)
        {
            // Lazily get material - by now other controllers should have assigned their instance
            // Use sharedMaterial to get the same instance without creating a new one
            if (ren == null) ren = GetComponent<Renderer>();
            if (ren != null) mat = ren.sharedMaterial;
        }
        if (mat == null) return;

        // Global override (highest priority in shader)
        mat.SetFloat("_UseGlobalOverride", useGlobalOverride ? 1f : 0f);
        mat.SetColor("_GlobalOverrideColor", globalOverrideColor);

        // Hemisphere gray control
        mat.SetFloat("_GrayLeft", grayLeft ? 1f : 0f);
        mat.SetFloat("_GrayRight", grayRight ? 1f : 0f);
        mat.SetColor("_BaseGray", baseGray);
    }

    // ========== Global Override API ==========

    /// <summary>
    /// Enable or disable global override with optional color
    /// </summary>
    public void SetGlobalOverride(bool enable, Color? color = null)
    {
        useGlobalOverride = enable;
        if (color.HasValue) globalOverrideColor = color.Value;
        ApplyAll();
    }

    /// <summary>
    /// Set the entire sphere to white
    /// </summary>
    public void SetToWhite() => SetGlobalOverride(true, Color.white);

    /// <summary>
    /// Set the entire sphere to black
    /// </summary>
    public void SetToBlack() => SetGlobalOverride(true, Color.black);

    /// <summary>
    /// Set the entire sphere to a gray level (0 = black, 1 = white)
    /// </summary>
    public void SetToGray(float level = 0.5f) => SetGlobalOverride(true, new Color(level, level, level, 1f));

    /// <summary>
    /// Set the entire sphere to a specific color
    /// </summary>
    public void SetToColor(Color color) => SetGlobalOverride(true, color);

    /// <summary>
    /// Disable global override and return to normal rendering (grating or hemisphere gray)
    /// </summary>
    public void DisableOverride() => SetGlobalOverride(false);

    /// <summary>
    /// Check if global override is currently active
    /// </summary>
    public bool IsOverrideActive => useGlobalOverride;

    /// <summary>
    /// Get the current override color
    /// </summary>
    public Color CurrentOverrideColor => globalOverrideColor;

    // ========== Hemisphere Gray API ==========

    /// <summary>
    /// Set both hemispheres to gray (disables global override to show this)
    /// </summary>
    public void SetBothGray(bool gray)
    {
        useGlobalOverride = false;  // Disable global override so gray flags take effect
        grayLeft = gray;
        grayRight = gray;
        ApplyAll();
    }

    /// <summary>
    /// Set left hemisphere gray state (disables global override)
    /// </summary>
    public void SetLeftGray(bool gray)
    {
        useGlobalOverride = false;
        grayLeft = gray;
        ApplyAll();
    }

    /// <summary>
    /// Set right hemisphere gray state (disables global override)
    /// </summary>
    public void SetRightGray(bool gray)
    {
        useGlobalOverride = false;
        grayRight = gray;
        ApplyAll();
    }

    /// <summary>
    /// Show gratings on both hemispheres (disable all overrides)
    /// </summary>
    public void ShowGratings()
    {
        useGlobalOverride = false;
        grayLeft = false;
        grayRight = false;
        ApplyAll();
    }

    /// <summary>
    /// Check if left hemisphere is gray
    /// </summary>
    public bool IsLeftGray => grayLeft;

    /// <summary>
    /// Check if right hemisphere is gray
    /// </summary>
    public bool IsRightGray => grayRight;

    /// <summary>
    /// Check if both hemispheres are gray
    /// </summary>
    public bool IsBothGray => grayLeft && grayRight;
}
