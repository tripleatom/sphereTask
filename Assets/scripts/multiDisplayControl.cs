using UnityEngine;
using System.Collections;

/// <summary>
/// Manages multi-display configuration for spatial choice task
/// Display 0 (Main): Windowed for GUI and controls
/// Displays 1-4: Fullscreen for visual stimuli
/// </summary>
public class MultiDisplayManager : MonoBehaviour
{
    [Header("Display Configuration")]
    [Tooltip("Automatically activate all connected displays")]
    public bool activateAllDisplays = true;

    [Tooltip("Maximum number of displays to activate (besides main)")]
    public int maxDisplaysToActivate = 4;

    [Header("Debug")]
    public bool showDebugInfo = true;
    public KeyCode debugKey = KeyCode.F12;
    public bool logDisplayInfo = true;

    private void Awake()
    {
        // Ensure Unity continues running in background
        Application.runInBackground = true;

        Debug.Log($"[MultiDisplay] Initializing multi-display system");
    }

    private void Start()
    {
        if (activateAllDisplays)
        {
            StartCoroutine(ActivateDisplaysDelayed());
        }

        if (logDisplayInfo)
        {
            LogDisplayInfo();
        }
    }

    /// <summary>
    /// Activate displays with a small delay to ensure proper initialization
    /// </summary>
    IEnumerator ActivateDisplaysDelayed()
    {
        // Wait a moment for Unity to fully initialize
        yield return new WaitForSeconds(0.5f);

        int displayCount = Display.displays.Length;
        Debug.Log($"[MultiDisplay] Total connected displays: {displayCount}");

        if (displayCount == 1)
        {
            Debug.LogWarning("[MultiDisplay] Only 1 display detected. Check display connections in Windows settings.");
            yield break;
        }

        // Activate displays 1-4 (indices 1-4)
        // Display 0 is already active (main window)
        int activatedCount = 0;
        for (int i = 1; i < displayCount && i <= maxDisplaysToActivate; i++)
        {
            if (Display.displays[i] != null)
            {
                Display.displays[i].Activate();
                activatedCount++;
                Debug.Log($"[MultiDisplay] ✓ Activated Display {i + 1} (index {i}): " +
                         $"{Display.displays[i].systemWidth}×{Display.displays[i].systemHeight}");

                // Small delay between activations
                yield return new WaitForSeconds(0.1f);
            }
            else
            {
                Debug.LogError($"[MultiDisplay] Display {i + 1} is null");
            }
        }

        Debug.Log($"[MultiDisplay] Successfully activated {activatedCount} additional display(s)");
        Debug.Log($"[MultiDisplay] Display 0 (Main): Windowed mode for GUI");
        Debug.Log($"[MultiDisplay] Displays 1-{activatedCount}: Fullscreen for stimuli");
    }

    /// <summary>
    /// Log detailed information about all displays
    /// </summary>
    void LogDisplayInfo()
    {
        Debug.Log("=== Display Configuration ===");

        for (int i = 0; i < Display.displays.Length; i++)
        {
            Display display = Display.displays[i];
            string mode = (i == 0) ? "Windowed (Main)" : "Fullscreen (Stimulus)";

            Debug.Log($"Display {i + 1} (Unity index {i}) - {mode}:");
            Debug.Log($"  System Resolution: {display.systemWidth}×{display.systemHeight}");
            Debug.Log($"  Rendering Resolution: {display.renderingWidth}×{display.renderingHeight}");
            Debug.Log($"  Active: {display.active}");
        }

        Debug.Log("============================");
    }

    /// <summary>
    /// Manual activation method for testing
    /// </summary>
    public void ActivateDisplay(int displayIndex)
    {
        if (displayIndex < 0 || displayIndex >= Display.displays.Length)
        {
            Debug.LogError($"[MultiDisplay] Invalid display index: {displayIndex}");
            return;
        }

        if (displayIndex == 0)
        {
            Debug.LogWarning("[MultiDisplay] Display 0 is always active (main display)");
            return;
        }

        Display.displays[displayIndex].Activate();
        Debug.Log($"[MultiDisplay] Manually activated Display {displayIndex + 1}");
    }

    /// <summary>
    /// Get information about a specific display
    /// </summary>
    public string GetDisplayInfo(int displayIndex)
    {
        if (displayIndex < 0 || displayIndex >= Display.displays.Length)
        {
            return $"Invalid display index: {displayIndex}";
        }

        Display display = Display.displays[displayIndex];
        return $"Display {displayIndex + 1}: {display.systemWidth}×{display.systemHeight}, Active: {display.active}";
    }

    /// <summary>
    /// Check if all expected displays are connected and active
    /// </summary>
    public bool AreAllDisplaysActive()
    {
        int expectedDisplays = Mathf.Min(maxDisplaysToActivate + 1, Display.displays.Length);

        for (int i = 0; i < expectedDisplays; i++)
        {
            if (!Display.displays[i].active)
            {
                Debug.LogWarning($"[MultiDisplay] Display {i + 1} is not active");
                return false;
            }
        }

        return true;
    }

    void OnGUI()
    {
        if (!showDebugInfo) return;
        if (!Input.GetKey(debugKey)) return;

        // Display debug information
        GUILayout.BeginArea(new Rect(10, Screen.height - 350, 450, 330));

        GUILayout.BeginVertical(GUI.skin.box);

        GUILayout.Label($"Multi-Display Debug (Hold {debugKey})", new GUIStyle(GUI.skin.box)
        {
            fontSize = 14,
            fontStyle = FontStyle.Bold
        });

        GUILayout.Space(5);
        GUILayout.Label($"Total Connected Displays: {Display.displays.Length}");
        GUILayout.Label($"All Active: {AreAllDisplaysActive()}");

        GUILayout.Space(5);

        for (int i = 0; i < Display.displays.Length; i++)
        {
            Display display = Display.displays[i];

            GUI.color = display.active ? Color.green : Color.red;
            GUILayout.Label($"Display {i + 1} (Unity index {i}):");
            GUI.color = Color.white;

            GUILayout.Label($"  Mode: {(i == 0 ? "WINDOWED" : "FULLSCREEN")}");
            GUILayout.Label($"  Resolution: {display.systemWidth}×{display.systemHeight}");
            GUILayout.Label($"  Rendering: {display.renderingWidth}×{display.renderingHeight}");
            GUILayout.Label($"  Active: {display.active}");

            GUILayout.Space(3);
        }

        GUILayout.Space(5);

        if (GUILayout.Button("Re-activate All Displays"))
        {
            StartCoroutine(ActivateDisplaysDelayed());
        }

        if (GUILayout.Button("Log Display Info"))
        {
            LogDisplayInfo();
        }

        GUILayout.EndVertical();

        GUILayout.EndArea();
    }

    void Update()
    {
        // Optional: Re-activate displays if they become inactive (safety feature)
        // Uncomment if you experience display issues during runtime
        /*
        if (Input.GetKeyDown(KeyCode.F11))
        {
            Debug.Log("[MultiDisplay] Manual display re-activation triggered");
            StartCoroutine(ActivateDisplaysDelayed());
        }
        */
    }
}