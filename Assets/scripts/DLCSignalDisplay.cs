using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays DLC processor signal value (curr_signal from Python)
/// This is the 5th value in the JSON array: [x, y, heading, head_angle, signal]
/// Updates via DLCConnectionManager
/// </summary>
[RequireComponent(typeof(Image))]
public class DLCSignalDisplay : MonoBehaviour
{
    [Header("Display Settings")]
    [Tooltip("How to map signal value to grayscale")]
    public SignalDisplayMode displayMode = SignalDisplayMode.Direct;

    [Header("Debug")]
    public bool showDebugInfo = false;
    public float currentSignalValue = 0f;

    private Image _image;
    private DLCConnectionManager dlcConnection;

    public enum SignalDisplayMode
    {
        Direct,        // 0.0 to 1.0 → black to white
        Binary,        // < 0.5 = black, >= 0.5 = white
        Inverted       // 1.0 to 0.0 → black to white
    }

    void Awake()
    {
        _image = GetComponent<Image>();

        // Find DLC connection manager
        dlcConnection = FindFirstObjectByType<DLCConnectionManager>();

        if (dlcConnection == null)
        {
            Debug.LogWarning("[DLCSignalDisplay] DLCConnectionManager not found!");
        }
    }

    void Update()
    {
        if (dlcConnection == null || !dlcConnection.IsConnected)
        {
            // Not connected - show black
            _image.color = Color.black;
            currentSignalValue = 0f;
            return;
        }

        // Get signal from DLC data (5th value)
        // DLCData format: [x, y, heading, head_angle, signal]
        currentSignalValue = dlcConnection.GetSignalValue();

        // Apply display mode
        float gray = ApplyDisplayMode(currentSignalValue);
        gray = Mathf.Clamp01(gray);

        _image.color = new Color(gray, gray, gray, 1f);

        if (showDebugInfo && Time.frameCount % 60 == 0) // Log every 60 frames
        {
            Debug.Log($"[DLCSignalDisplay] Signal: {currentSignalValue:F3}, Display: {gray:F3}");
        }
    }

    float ApplyDisplayMode(float signal)
    {
        switch (displayMode)
        {
            case SignalDisplayMode.Direct:
                return signal;

            case SignalDisplayMode.Binary:
                return signal >= 0.5f ? 1f : 0f;

            case SignalDisplayMode.Inverted:
                return 1f - signal;

            default:
                return signal;
        }
    }
}