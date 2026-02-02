using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// GUI for grating orientation discrimination task with SessionDataLogger
/// </summary>
public class GratingTaskGUI : MonoBehaviour
{
    [Header("Component References")]
    public GratingTaskController taskController;
    public AnimalIDManager animalIDManager;
    public SessionDataLogger sessionLogger;

    // Derived references from taskController (no duplication)
    private DLCConnectionManager dlcConnection => taskController?.dlcConnection;
    private ArduinoConnectionManager arduinoConnection => taskController?.arduinoConnection;
    private GratingTrialManager trialManager => taskController?.trialManager;
    private PerformanceTracker performanceTracker => taskController?.performanceTracker;
    private GratingVisualStimulusController visualController => taskController?.visualController;
    private AnimalPoseProcessor poseProcessor => taskController?.poseProcessor;
    private SpatialZoneManager zoneManager => taskController?.zoneManager;

    [Header("GUI Settings")]
    public bool showGUI = true;
    public bool runInBackground = true;

    [Header("Session Information")]
    public string animalID = "Mouse001";
    public string experimentDate = "";
    public int sessionNumber = 1;

    // GUI State
    private Rect windowRect = new Rect(20, 20, 450, 750);
    private Vector2 scrollPosition;
    private bool showConnectionPanel = true;
    private bool showSessionPanel = true;
    private bool showTaskControlPanel = true;
    private bool showGratingPanel = true;
    private bool showZoneEditPanel = false;
    private bool showParametersPanel = true;
    private bool showStatisticsPanel = true;
    private bool showTestControlsPanel = false;
    private bool showAnimalTrackingPanel = true;

    // Animal ID dropdown state
    private bool showAnimalIDDropdown = false;
    private Vector2 animalIDScrollPosition;
    private List<string> availableAnimalIDs = new List<string>();
    private string newAnimalIDInput = "";

    // Status messages
    private string statusMessage = "";
    private float statusMessageTime;
    private Color statusColor = Color.white;

    // Overwrite confirmation dialog
    private bool showOverwriteDialog = false;
    private string existingFilePath = "";

    void Awake()
    {
        Application.runInBackground = runInBackground;
        FindComponents();
        InitializeSession();
    }

    void Start()
    {
        if (string.IsNullOrEmpty(experimentDate))
        {
            experimentDate = DateTime.Now.ToString("yyyy-MM-dd");
        }
    }

    void Update()
    {
        // Toggle GUI with G key
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.gKey.wasPressedThisFrame)
        {
            showGUI = !showGUI;
        }
    }

    void FindComponents()
    {
        // Find taskController - all other task components are accessed through it
        if (taskController == null)
            taskController = FindFirstObjectByType<GratingTaskController>();

        // GUI-specific components (not managed by taskController)
        if (animalIDManager == null)
            animalIDManager = FindFirstObjectByType<AnimalIDManager>();
        if (sessionLogger == null)
            sessionLogger = FindFirstObjectByType<SessionDataLogger>();

        if (taskController == null)
            Debug.LogError("[GratingGUI] GratingTaskController not found! GUI will not function properly.");
    }

    void InitializeSession()
    {
        // Load animal IDs
        if (animalIDManager != null)
        {
            availableAnimalIDs = animalIDManager.GetAllAnimalIDs();

            if (!string.IsNullOrEmpty(animalIDManager.currentAnimalID))
            {
                animalID = animalIDManager.currentAnimalID;
            }
            else if (availableAnimalIDs.Count > 0)
            {
                animalID = availableAnimalIDs[0];
            }
            else
            {
                animalID = "Mouse001";
            }
        }
        else
        {
            Debug.LogWarning("[GratingGUI] AnimalIDManager not found");
            animalID = "Mouse001";
        }
    }

    void SubscribeToTrialEvents()
    {
        // Subscribe to trial events for session logging
        if (trialManager != null)
        {
            trialManager.OnTrialStarted += OnTrialStarted;
            trialManager.OnStimulusPresented += OnStimulusPresented;
            trialManager.OnChoiceMade += OnChoiceMade;
        }
    }

    void UnsubscribeFromTrialEvents()
    {
        if (trialManager != null)
        {
            trialManager.OnTrialStarted -= OnTrialStarted;
            trialManager.OnStimulusPresented -= OnStimulusPresented;
            trialManager.OnChoiceMade -= OnChoiceMade;
        }
    }

    void OnGUI()
    {
        if (!showGUI) return;

        try
        {
            GUI.skin.window.fontSize = 12;
            GUI.skin.label.fontSize = 11;
            GUI.skin.button.fontSize = 11;

            windowRect = GUILayout.Window(1, windowRect, DrawMainWindow, "Grating Discrimination Task");

            if (!string.IsNullOrEmpty(statusMessage) && Time.time - statusMessageTime < 3f)
            {
                DrawStatusMessage();
            }

            // Draw overwrite confirmation dialog on top
            if (showOverwriteDialog)
            {
                DrawOverwriteConfirmationDialog();
            }
        }
        catch (System.Exception e)
        {
            GUI.Box(new Rect(10, 10, 400, 100), $"GUI Error: {e.Message}\n\nCheck Console for details");
            Debug.LogError($"[GratingGUI] Error in OnGUI: {e.Message}\n{e.StackTrace}");
        }
    }

    void DrawMainWindow(int windowID)
    {
        scrollPosition = GUILayout.BeginScrollView(scrollPosition);

        DrawConnectionPanel();
        GUILayout.Space(10);

        DrawAnimalTrackingPanel();
        GUILayout.Space(10);

        DrawSessionPanel();
        GUILayout.Space(10);

        DrawGratingPanel();
        GUILayout.Space(10);

        DrawParametersPanel();
        GUILayout.Space(10);

        DrawTaskControlPanel();
        GUILayout.Space(10);

        DrawZoneEditPanel();
        GUILayout.Space(10);

        DrawStatisticsPanel();
        GUILayout.Space(10);

        DrawTestControlsPanel();

        GUILayout.EndScrollView();

        GUI.DragWindow(new Rect(0, 0, 10000, 20));
    }

    #region Connection Panel

    void DrawConnectionPanel()
    {
        showConnectionPanel = GUILayout.Toggle(showConnectionPanel, "Connection Status", GUI.skin.button);
        if (!showConnectionPanel) return;

        GUILayout.BeginVertical(GUI.skin.box);

        // DLC Connection
        GUILayout.BeginHorizontal();
        GUILayout.Label("DLC:", GUILayout.Width(80));

        bool dlcConnected = dlcConnection != null && dlcConnection.IsConnected;
        GUI.color = dlcConnected ? Color.green : Color.red;
        GUILayout.Label(dlcConnected ? "Connected" : "Disconnected", GUILayout.Width(100));
        GUI.color = Color.white;

        if (GUILayout.Button(dlcConnected ? "Disconnect" : "Connect", GUILayout.Width(100)))
        {
            if (dlcConnected)
                dlcConnection.Disconnect();
            else
                dlcConnection.Connect();
        }
        GUILayout.EndHorizontal();

        // Arduino Connection
        GUILayout.BeginHorizontal();
        GUILayout.Label("Arduino:", GUILayout.Width(80));

        bool arduinoConnected = arduinoConnection != null && arduinoConnection.isConnected;
        GUI.color = arduinoConnected ? Color.green : Color.red;
        GUILayout.Label(arduinoConnected ? "Connected" : "Disconnected", GUILayout.Width(100));
        GUI.color = Color.white;

        if (arduinoConnection != null)
        {
            if (arduinoConnected)
            {
                if (GUILayout.Button("Disconnect", GUILayout.Width(100)))
                {
                    arduinoConnection.Disconnect();
                    ShowStatus("Arduino disconnected", Color.yellow);
                }
            }
            else
            {
                if (GUILayout.Button("Connect", GUILayout.Width(100)))
                {
                    bool success = arduinoConnection.Connect();
                    if (success)
                        ShowStatus("Arduino connected", Color.green);
                    else
                        ShowStatus("Arduino connection failed", Color.red);
                }
            }
        }
        GUILayout.EndHorizontal();

        // System Status
        GUILayout.BeginHorizontal();
        GUILayout.Label("System:", GUILayout.Width(80));

        bool systemReady = dlcConnected && (arduinoConnection != null && arduinoConnection.isConnected);
        GUI.color = systemReady ? Color.green : Color.yellow;
        GUILayout.Label(systemReady ? "Ready" : "Not Ready", GUILayout.Width(100));
        GUI.color = Color.white;
        GUILayout.EndHorizontal();

        GUILayout.EndVertical();
    }

    #endregion

    #region Animal Tracking Panel

    void DrawAnimalTrackingPanel()
    {
        showAnimalTrackingPanel = GUILayout.Toggle(showAnimalTrackingPanel, "Animal Tracking", GUI.skin.button);
        if (!showAnimalTrackingPanel) return;

        GUILayout.BeginVertical(GUI.skin.box);

        if (poseProcessor != null && poseProcessor.CurrentData.timestamp > 0)
        {
            ProcessedAnimalData data = poseProcessor.CurrentData;

            // Position
            GUILayout.Label("Position (Unity Coords):", GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("  Raw:", GUILayout.Width(60));
            GUILayout.Label($"X: {data.rawPosition.x:F3}", GUILayout.Width(90));
            GUILayout.Label($"Z: {data.rawPosition.z:F3}", GUILayout.Width(90));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("  Filtered:", GUILayout.Width(60));
            GUILayout.Label($"X: {data.filteredPosition.x:F3}", GUILayout.Width(90));
            GUILayout.Label($"Z: {data.filteredPosition.z:F3}", GUILayout.Width(90));
            GUILayout.EndHorizontal();

            // Heading
            GUILayout.Space(3);
            GUILayout.Label("Heading (degrees):", GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("  Raw:", GUILayout.Width(60));
            GUILayout.Label($"{data.rawHeading:F1}", GUILayout.Width(90));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("  Filtered:", GUILayout.Width(60));
            GUILayout.Label($"{data.filteredHeading:F1}", GUILayout.Width(90));
            GUILayout.EndHorizontal();

            // Timestamp
            GUILayout.Space(3);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Timestamp:", GUILayout.Width(100));
            GUILayout.Label($"{data.timestamp:F3}s");
            GUILayout.EndHorizontal();
        }
        else
        {
            GUILayout.Label("No tracking data available", new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.yellow }
            });
        }

        GUILayout.EndVertical();
    }

    #endregion

    #region Session Panel

    void DrawSessionPanel()
    {
        showSessionPanel = GUILayout.Toggle(showSessionPanel, "Session Information", GUI.skin.button);
        if (!showSessionPanel) return;

        GUILayout.BeginVertical(GUI.skin.box);

        // Animal ID with dropdown
        GUILayout.Label("Animal ID:", GUI.skin.box);

        GUILayout.BeginHorizontal();

        if (showAnimalIDDropdown)
        {
            newAnimalIDInput = GUILayout.TextField(newAnimalIDInput, GUILayout.Width(150));
        }
        else
        {
            animalID = GUILayout.TextField(animalID, GUILayout.Width(150));
        }

        // Dropdown button
        if (GUILayout.Button(showAnimalIDDropdown ? "^" : "v", GUILayout.Width(30)))
        {
            showAnimalIDDropdown = !showAnimalIDDropdown;
            if (showAnimalIDDropdown && animalIDManager != null)
            {
                availableAnimalIDs = animalIDManager.GetAllAnimalIDs();
            }
        }

        // Save new ID button
        if (showAnimalIDDropdown)
        {
            GUI.color = Color.green;
            if (GUILayout.Button("Save", GUILayout.Width(60)))
            {
                if (animalIDManager != null && !string.IsNullOrWhiteSpace(newAnimalIDInput))
                {
                    bool success = animalIDManager.AddAnimalID(newAnimalIDInput);
                    if (success)
                    {
                        animalID = newAnimalIDInput;
                        availableAnimalIDs = animalIDManager.GetAllAnimalIDs();
                        ShowStatus($"Saved animal ID: {newAnimalIDInput}", Color.green);
                        newAnimalIDInput = "";
                    }
                    else
                    {
                        ShowStatus("ID already exists or invalid", Color.yellow);
                    }
                }
            }
            GUI.color = Color.white;
        }

        GUILayout.EndHorizontal();

        // Dropdown list
        if (showAnimalIDDropdown)
        {
            GUILayout.BeginVertical(GUI.skin.box);

            if (availableAnimalIDs.Count > 0)
            {
                GUILayout.Label($"Available IDs ({availableAnimalIDs.Count}):", new GUIStyle(GUI.skin.label) { fontSize = 9 });

                animalIDScrollPosition = GUILayout.BeginScrollView(animalIDScrollPosition, GUILayout.Height(150));

                foreach (string id in availableAnimalIDs)
                {
                    GUILayout.BeginHorizontal();

                    if (GUILayout.Button(id, GUILayout.Width(150)))
                    {
                        animalID = id;
                        if (animalIDManager != null)
                        {
                            animalIDManager.SetCurrentAnimalID(id);
                        }
                        showAnimalIDDropdown = false;
                        ShowStatus($"Selected: {id}", Color.cyan);
                    }

                    if (id == animalID)
                    {
                        GUI.color = Color.green;
                        GUILayout.Label("*", GUILayout.Width(20));
                        GUI.color = Color.white;
                    }

                    GUILayout.EndHorizontal();
                }

                GUILayout.EndScrollView();
            }
            else
            {
                GUILayout.Label("No saved animal IDs", new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.yellow }
                });
                GUILayout.Label("Type new ID above and click Save", new GUIStyle(GUI.skin.label)
                {
                    fontSize = 9,
                    alignment = TextAnchor.MiddleCenter
                });
            }

            GUILayout.EndVertical();
        }

        GUILayout.Space(5);

        // Date
        GUILayout.BeginHorizontal();
        GUILayout.Label("Date:", GUILayout.Width(100));
        experimentDate = GUILayout.TextField(experimentDate, GUILayout.Width(150));
        GUILayout.EndHorizontal();

        // Session number
        GUILayout.BeginHorizontal();
        GUILayout.Label("Session #:", GUILayout.Width(100));
        string sessionStr = GUILayout.TextField(sessionNumber.ToString(), GUILayout.Width(150));
        if (int.TryParse(sessionStr, out int newSession))
        {
            sessionNumber = newSession;
        }
        GUILayout.EndHorizontal();

        // Show data file info
        if (sessionLogger != null)
        {
            GUILayout.Space(3);
            GUILayout.Label($"File: {animalID}_{experimentDate}_Session{sessionNumber:D3}_Grating.json",
                new GUIStyle(GUI.skin.label) { fontSize = 9 });

            // Show recording stats if active
            if (sessionLogger.GetTotalFrames() > 0)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Frames: {sessionLogger.GetTotalFrames()}", GUILayout.Width(120));
                GUILayout.Label($"Trials: {sessionLogger.GetTotalTrials()}");
                GUILayout.EndHorizontal();
            }
        }

        GUILayout.EndVertical();
    }

    #endregion

    #region Grating Panel

    void DrawGratingPanel()
    {
        showGratingPanel = GUILayout.Toggle(showGratingPanel, "Grating Settings", GUI.skin.button);
        if (!showGratingPanel) return;

        GUILayout.BeginVertical(GUI.skin.box);

        if (taskController != null)
        {
            // Get current settings from controller
            var (g1Ori, g2Ori, rewardG1) = taskController.GetGratingSettings();
            var (g1Ori2, g1Sf, g1Tf) = taskController.GetGrating1Parameters();
            var (g2Ori2, g2Sf, g2Tf) = taskController.GetGrating2Parameters();
            float contrast = taskController.GetContrast();

            // === Grating 1 ===
            GUILayout.Label("Grating 1:", GUI.skin.box);

            GUILayout.BeginHorizontal();
            GUILayout.Label("  Orientation:", GUILayout.Width(100));
            string g1OriStr = GUILayout.TextField(g1Ori.ToString("F1"), GUILayout.Width(60));
            GUILayout.Label("deg", GUILayout.Width(30));
            if (float.TryParse(g1OriStr, out float newG1Ori) && newG1Ori != g1Ori)
            {
                taskController.SetGrating1Parameters(newG1Ori, g1Sf, g1Tf);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("  Spatial Freq:", GUILayout.Width(100));
            string g1SfStr = GUILayout.TextField(g1Sf.ToString("F3"), GUILayout.Width(60));
            GUILayout.Label("cyc/deg", GUILayout.Width(50));
            if (float.TryParse(g1SfStr, out float newG1Sf) && newG1Sf != g1Sf)
            {
                taskController.SetGrating1Parameters(g1Ori, newG1Sf, g1Tf);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("  Temporal Freq:", GUILayout.Width(100));
            string g1TfStr = GUILayout.TextField(g1Tf.ToString("F1"), GUILayout.Width(60));
            GUILayout.Label("Hz", GUILayout.Width(50));
            if (float.TryParse(g1TfStr, out float newG1Tf) && newG1Tf != g1Tf)
            {
                taskController.SetGrating1Parameters(g1Ori, g1Sf, newG1Tf);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // === Grating 2 ===
            GUILayout.Label("Grating 2:", GUI.skin.box);

            GUILayout.BeginHorizontal();
            GUILayout.Label("  Orientation:", GUILayout.Width(100));
            string g2OriStr = GUILayout.TextField(g2Ori.ToString("F1"), GUILayout.Width(60));
            GUILayout.Label("deg", GUILayout.Width(30));
            if (float.TryParse(g2OriStr, out float newG2Ori) && newG2Ori != g2Ori)
            {
                taskController.SetGrating2Parameters(newG2Ori, g2Sf, g2Tf);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("  Spatial Freq:", GUILayout.Width(100));
            string g2SfStr = GUILayout.TextField(g2Sf.ToString("F3"), GUILayout.Width(60));
            GUILayout.Label("cyc/deg", GUILayout.Width(50));
            if (float.TryParse(g2SfStr, out float newG2Sf) && newG2Sf != g2Sf)
            {
                taskController.SetGrating2Parameters(g2Ori, newG2Sf, g2Tf);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("  Temporal Freq:", GUILayout.Width(100));
            string g2TfStr = GUILayout.TextField(g2Tf.ToString("F1"), GUILayout.Width(60));
            GUILayout.Label("Hz", GUILayout.Width(50));
            if (float.TryParse(g2TfStr, out float newG2Tf) && newG2Tf != g2Tf)
            {
                taskController.SetGrating2Parameters(g2Ori, g2Sf, newG2Tf);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // === Shared Contrast ===
            GUILayout.Label("Shared:", GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("  Contrast:", GUILayout.Width(100));
            float newContrast = GUILayout.HorizontalSlider(contrast, 0f, 1f, GUILayout.Width(100));
            GUILayout.Label($"{newContrast:F2}", GUILayout.Width(50));
            if (Mathf.Abs(newContrast - contrast) > 0.001f)
            {
                taskController.SetContrast(newContrast);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(5);

            // === Rewarded Grating Selection ===
            GUILayout.Label("Rewarded Grating:", GUI.skin.box);
            GUILayout.BeginHorizontal();

            GUI.color = rewardG1 ? Color.green : Color.white;
            if (GUILayout.Button($"G1 ({g1Ori:F0}°)", GUILayout.Width(100)))
            {
                taskController.SetRewardedGrating(true);
                ShowStatus($"Rewarded: Grating 1 ({g1Ori}°)", Color.green);
            }
            GUI.color = Color.white;

            GUI.color = !rewardG1 ? Color.green : Color.white;
            if (GUILayout.Button($"G2 ({g2Ori:F0}°)", GUILayout.Width(100)))
            {
                taskController.SetRewardedGrating(false);
                ShowStatus($"Rewarded: Grating 2 ({g2Ori}°)", Color.green);
            }
            GUI.color = Color.white;

            GUILayout.EndHorizontal();

            // Current rewarded display
            GUILayout.BeginHorizontal();
            GUILayout.Label("Current Rewarded:", GUILayout.Width(120));
            GUI.color = Color.cyan;
            GUILayout.Label(rewardG1 ? $"G1 ({g1Ori:F0}°)" : $"G2 ({g2Ori:F0}°)");
            GUI.color = Color.white;
            GUILayout.EndHorizontal();
        }
        else
        {
            GUILayout.Label("Task controller not found",
                new GUIStyle(GUI.skin.label) { normal = { textColor = Color.yellow } });
        }

        GUILayout.EndVertical();
    }

    #endregion

    #region Task Control Panel

    void DrawTaskControlPanel()
    {
        showTaskControlPanel = GUILayout.Toggle(showTaskControlPanel, "Task Control", GUI.skin.button);
        if (!showTaskControlPanel) return;

        GUILayout.BeginVertical(GUI.skin.box);

        bool isRunning = taskController != null && taskController.isRunning;
        bool canStart = !isRunning && dlcConnection != null && dlcConnection.IsConnected;

        GUI.enabled = canStart;
        if (GUILayout.Button("START SESSION", GUILayout.Height(40)))
        {
            StartSession();
        }
        GUI.enabled = true;

        GUI.enabled = isRunning;
        if (GUILayout.Button("STOP SESSION", GUILayout.Height(40)))
        {
            StopSession();
        }
        GUI.enabled = true;

        GUILayout.Space(5);

        if (GUILayout.Button("Reset Statistics"))
        {
            taskController?.ResetStatistics();
            ShowStatus("Statistics reset", Color.cyan);
        }

        GUILayout.Space(3);

        // Status
        GUILayout.BeginHorizontal();
        GUILayout.Label("Status:", GUILayout.Width(60));
        GUI.color = isRunning ? Color.green : Color.gray;
        GUILayout.Label(isRunning ? "RUNNING" : "STOPPED", GUILayout.Width(100));
        GUI.color = Color.white;
        GUILayout.EndHorizontal();

        if (trialManager != null)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("Current Trial:", GUILayout.Width(100));
            GUILayout.Label($"#{trialManager.trialNumber}");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Trial State:", GUILayout.Width(100));
            GUILayout.Label(trialManager.currentState.ToString());
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Remaining:", GUILayout.Width(100));
            GUILayout.Label($"{trialManager.remainingTrials}");
            GUILayout.EndHorizontal();
        }

        GUILayout.EndVertical();
    }

    #endregion

    #region Zone Edit Panel

    void DrawZoneEditPanel()
    {
        showZoneEditPanel = GUILayout.Toggle(showZoneEditPanel, "Zone Editor", GUI.skin.button);
        if (!showZoneEditPanel || zoneManager == null) return;

        GUILayout.BeginVertical(GUI.skin.box);

        GUILayout.Label("Start Zone:", GUI.skin.box);
        DrawZoneEditor(zoneManager.startZone, "Start");

        GUILayout.Space(5);

        GUILayout.Label("Left Report Zone:", GUI.skin.box);
        DrawZoneEditor(zoneManager.leftReportZone, "Left");

        GUILayout.Space(5);

        GUILayout.Label("Right Report Zone:", GUI.skin.box);
        DrawZoneEditor(zoneManager.rightReportZone, "Right");

        GUILayout.EndVertical();
    }

    void DrawZoneEditor(SpatialZoneManager.Zone zone, string label)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label("X Min:", GUILayout.Width(60));
        string xMinStr = GUILayout.TextField(zone.x_min.ToString("F2"), GUILayout.Width(60));
        if (float.TryParse(xMinStr, out float xMin)) zone.x_min = xMin;

        GUILayout.Label("Max:", GUILayout.Width(40));
        string xMaxStr = GUILayout.TextField(zone.x_max.ToString("F2"), GUILayout.Width(60));
        if (float.TryParse(xMaxStr, out float xMax)) zone.x_max = xMax;
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label("Z Min:", GUILayout.Width(60));
        string zMinStr = GUILayout.TextField(zone.z_min.ToString("F2"), GUILayout.Width(60));
        if (float.TryParse(zMinStr, out float zMin)) zone.z_min = zMin;

        GUILayout.Label("Max:", GUILayout.Width(40));
        string zMaxStr = GUILayout.TextField(zone.z_max.ToString("F2"), GUILayout.Width(60));
        if (float.TryParse(zMaxStr, out float zMax)) zone.z_max = zMax;
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label($"Center: ({zone.GetCenter().x:F2}, {zone.GetCenter().z:F2})", GUILayout.Width(200));
        GUILayout.EndHorizontal();
    }

    #endregion

    #region Parameters Panel

    void DrawParametersPanel()
    {
        showParametersPanel = GUILayout.Toggle(showParametersPanel, "Task Parameters", GUI.skin.button);
        if (!showParametersPanel) return;

        GUILayout.BeginVertical(GUI.skin.box);

        if (trialManager != null)
        {
            GUILayout.Label("Trial Settings:", GUI.skin.box);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Rewarded on Left Prob:", GUILayout.Width(150));
            string probStr = GUILayout.TextField(trialManager.probRewardedOnLeft.ToString("F2"), GUILayout.Width(60));
            GUILayout.Label("(0-1)", GUILayout.Width(50));
            if (float.TryParse(probStr, out float newProb))
            {
                trialManager.probRewardedOnLeft = Mathf.Clamp(newProb, 0f, 1f);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Start Zone Delay (s):", GUILayout.Width(150));
            string delayStr = GUILayout.TextField(trialManager.startZoneDelay.ToString("F2"), GUILayout.Width(60));
            GUILayout.Label("(0.1-5)", GUILayout.Width(50));
            if (float.TryParse(delayStr, out float newDelay))
            {
                trialManager.startZoneDelay = Mathf.Clamp(newDelay, 0.1f, 5f);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Required Facing (deg):", GUILayout.Width(150));
            string facingStr = GUILayout.TextField(trialManager.requiredFacingOrientation.ToString("F0"), GUILayout.Width(60));
            GUILayout.Label("(0-360)", GUILayout.Width(50));
            if (float.TryParse(facingStr, out float newFacing))
            {
                trialManager.requiredFacingOrientation = Mathf.Clamp(newFacing, 0f, 360f);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Facing Tolerance (deg):", GUILayout.Width(150));
            string toleranceStr = GUILayout.TextField(trialManager.facingOrientationTolerance.ToString("F0"), GUILayout.Width(60));
            GUILayout.Label("(10-90)", GUILayout.Width(50));
            if (float.TryParse(toleranceStr, out float newTolerance))
            {
                trialManager.facingOrientationTolerance = Mathf.Clamp(newTolerance, 10f, 90f);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("ITI (s):", GUILayout.Width(150));
            string itiStr = GUILayout.TextField(trialManager.interTrialInterval.ToString("F2"), GUILayout.Width(60));
            GUILayout.Label("(0.5-5)", GUILayout.Width(50));
            if (float.TryParse(itiStr, out float newIti))
            {
                trialManager.interTrialInterval = Mathf.Clamp(newIti, 0.5f, 5f);
            }
            GUILayout.EndHorizontal();
        }

        if (taskController != null)
        {
            GUILayout.Space(3);
            GUILayout.Label("Reward Settings:", GUI.skin.box);

            GUILayout.BeginHorizontal();
            GUILayout.Label("Duration (ms):", GUILayout.Width(150));
            string rewardStr = GUILayout.TextField(
                taskController.rewardDuration.ToString(), GUILayout.Width(100));
            if (int.TryParse(rewardStr, out int duration))
            {
                taskController.rewardDuration = Mathf.Clamp(duration, 50, 1000);
            }
            GUILayout.EndHorizontal();
        }

        GUILayout.EndVertical();
    }

    #endregion

    #region Statistics Panel

    void DrawStatisticsPanel()
    {
        showStatisticsPanel = GUILayout.Toggle(showStatisticsPanel, "Performance Statistics", GUI.skin.button);
        if (!showStatisticsPanel) return;

        GUILayout.BeginVertical(GUI.skin.box);

        if (performanceTracker == null)
        {
            GUILayout.Label("Performance tracker not found", new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter });
            GUILayout.EndVertical();
            return;
        }

        GUILayout.BeginHorizontal();
        GUILayout.Label($"Total Trials: {performanceTracker.totalTrials}", GUILayout.Width(150));
        GUILayout.Label($"Correct: {performanceTracker.correctChoices}");
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label($"Incorrect: {performanceTracker.incorrectChoices}", GUILayout.Width(150));
        GUILayout.EndHorizontal();

        GUILayout.Space(5);

        float accuracy = performanceTracker.GetAccuracy();
        float leftBias = performanceTracker.GetLeftBias();

        // Accuracy bar
        GUILayout.BeginHorizontal();
        GUILayout.Label("Accuracy:", GUILayout.Width(80));
        Rect accuracyRect = GUILayoutUtility.GetRect(200, 20);
        DrawProgressBar(accuracyRect, accuracy / 100f, $"{accuracy:F1}%", Color.green);
        GUILayout.EndHorizontal();

        // Choice distribution
        GUILayout.BeginHorizontal();
        GUILayout.Label($"Left: {performanceTracker.leftChoices}", GUILayout.Width(120));
        GUILayout.Label($"Right: {performanceTracker.rightChoices}");
        GUILayout.EndHorizontal();

        // Left bias bar
        GUILayout.BeginHorizontal();
        GUILayout.Label("Left Bias:", GUILayout.Width(80));
        Rect biasRect = GUILayoutUtility.GetRect(200, 20);
        Color biasColor = Mathf.Abs(leftBias - 50f) < 10f ? Color.green : Color.yellow;
        DrawProgressBar(biasRect, leftBias / 100f, $"{leftBias:F1}%", biasColor);
        GUILayout.EndHorizontal();

        GUILayout.EndVertical();
    }

    void DrawProgressBar(Rect rect, float value, string label, Color color)
    {
        GUI.color = Color.gray;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);

        Rect progressRect = new Rect(rect.x, rect.y, rect.width * value, rect.height);
        GUI.color = color;
        GUI.DrawTexture(progressRect, Texture2D.whiteTexture);

        GUI.color = Color.white;
        GUI.Label(rect, label, new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter });
    }

    #endregion

    #region Test Controls Panel

    void DrawTestControlsPanel()
    {
        showTestControlsPanel = GUILayout.Toggle(showTestControlsPanel, "Test Controls", GUI.skin.button);
        if (!showTestControlsPanel) return;

        GUILayout.BeginVertical(GUI.skin.box);

        GUILayout.Label("Grating Stimulus Test (Both Sides):", GUI.skin.box);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button($"G1 LEFT\n({trialManager?.grating1Orientation:F0}°)"))
            visualController?.ShowGrating1Left();
        if (GUILayout.Button($"G1 RIGHT\n({trialManager?.grating1Orientation:F0}°)"))
            visualController?.ShowGrating1Right();
        if (GUILayout.Button("GRAY"))
            visualController?.ShowGray();
        GUILayout.EndHorizontal();

        GUILayout.Space(3);

        GUILayout.Label("Single Side Test (other side gray):", GUI.skin.box);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button($"LEFT only\n(G1: {trialManager?.grating1Orientation:F0}°)"))
            visualController?.TestLeftOnly();
        if (GUILayout.Button($"RIGHT only\n(G1: {trialManager?.grating1Orientation:F0}°)"))
            visualController?.TestRightOnly();
        GUILayout.EndHorizontal();

        GUILayout.Space(5);

        GUILayout.Label("Reward Test:", GUI.skin.box);

        bool canTest = arduinoConnection != null && arduinoConnection.isConnected;

        GUILayout.BeginHorizontal();
        GUI.enabled = canTest;
        if (GUILayout.Button("Test Left Valve"))
        {
            int duration = taskController != null ? taskController.rewardDuration : 250;
            arduinoConnection.TestLeftValve(duration);
            ShowStatus($"Testing left valve ({duration}ms)", Color.cyan);
        }
        if (GUILayout.Button("Test Right Valve"))
        {
            int duration = taskController != null ? taskController.rewardDuration : 250;
            arduinoConnection.TestRightValve(duration);
            ShowStatus($"Testing right valve ({duration}ms)", Color.cyan);
        }
        GUI.enabled = true;
        GUILayout.EndHorizontal();

        if (!canTest)
        {
            GUILayout.Label("Connect Arduino to test valves", new GUIStyle(GUI.skin.label)
            {
                fontSize = 9,
                normal = { textColor = Color.yellow }
            });
        }

        GUILayout.EndVertical();
    }

    #endregion

    #region Session Management

    void StartSession()
    {
        if (taskController == null) return;

        // Check if file already exists
        string filePath = GetExpectedFilePath();
        if (File.Exists(filePath))
        {
            existingFilePath = filePath;
            showOverwriteDialog = true;
            return; // Wait for user confirmation
        }

        // Proceed with starting session
        StartSessionConfirmed();
    }

    void StartSessionConfirmed()
    {
        if (taskController == null) return;

        // Subscribe to trial events for logging
        SubscribeToTrialEvents();

        // Configure SessionDataLogger
        if (sessionLogger != null)
        {
            sessionLogger.animalID = animalID;
            sessionLogger.experimentDate = experimentDate;
            sessionLogger.sessionNumber = sessionNumber;
            sessionLogger.StartSession();
        }
        else
        {
            Debug.LogWarning("[GratingGUI] SessionDataLogger not found - data will not be saved!");
        }

        // Start task (controller handles orientation syncing internally)
        taskController.StartTask();

        ShowStatus($"Session started: {animalID}", Color.green);
    }

    string GetExpectedFilePath()
    {
        if (sessionLogger != null)
        {
            string folder = sessionLogger.useAbsolutePath
                ? sessionLogger.saveFolder
                : Path.Combine(Application.dataPath, "..", sessionLogger.saveFolder);
            string filename = $"{animalID}_{experimentDate}_Session{sessionNumber:D3}_Data.json";
            return Path.Combine(folder, filename);
        }
        return "";
    }

    int FindNextAvailableSessionNumber()
    {
        if (sessionLogger == null) return sessionNumber + 1;

        string folder = sessionLogger.useAbsolutePath
            ? sessionLogger.saveFolder
            : Path.Combine(Application.dataPath, "..", sessionLogger.saveFolder);

        int nextSession = sessionNumber;
        while (nextSession < 999)
        {
            nextSession++;
            string filename = $"{animalID}_{experimentDate}_Session{nextSession:D3}_Data.json";
            string filePath = Path.Combine(folder, filename);
            if (!File.Exists(filePath))
            {
                return nextSession;
            }
        }
        return nextSession;
    }

    void StopSession()
    {
        // Unsubscribe from trial events
        UnsubscribeFromTrialEvents();

        // Stop task
        if (taskController != null)
        {
            taskController.StopTask();
        }

        // Ensure screen goes gray
        if (visualController != null)
        {
            visualController.ShowGray();
        }

        // Stop logging
        if (sessionLogger != null)
        {
            sessionLogger.StopSession();
        }

        ShowStatus("Session stopped and data saved", Color.green);
    }

    // Pass trial events to SessionDataLogger
    void OnTrialStarted(int trialNumber)
    {
        if (sessionLogger != null)
        {
            sessionLogger.OnTrialStart(trialNumber);
        }
    }

    void OnStimulusPresented(bool rewardedOnLeft)
    {
        if (sessionLogger != null && trialManager != null && visualController != null)
        {
            // Get grating parameters
            var (g1Ori, g1Sf, g1Tf) = taskController.GetGrating1Parameters();
            var (g2Ori, g2Sf, g2Tf) = taskController.GetGrating2Parameters();
            float contrast = taskController.GetContrast();

            // Determine which grating is on which side
            // rewardedOnLeft with rewardGrating1=true means grating1 is rewarded and on left
            bool g1OnLeft = (rewardedOnLeft == trialManager.rewardGrating1);
            float leftOrientation = g1OnLeft ? g1Ori : g2Ori;
            float rightOrientation = g1OnLeft ? g2Ori : g1Ori;
            float leftSf = g1OnLeft ? g1Sf : g2Sf;
            float rightSf = g1OnLeft ? g2Sf : g1Sf;
            float leftTf = g1OnLeft ? g1Tf : g2Tf;
            float rightTf = g1OnLeft ? g2Tf : g1Tf;

            // Call the grating-specific logger method with full parameters
            sessionLogger.OnGratingStimulusPresented(
                rewardedOnLeft,
                leftOrientation, leftSf, leftTf, contrast,
                rightOrientation, rightSf, rightTf, contrast
            );
        }
    }

    void OnChoiceMade(bool choseLeft, bool correct)
    {
        if (sessionLogger != null && trialManager != null)
        {
            // Get reward duration
            int rewardDuration = (taskController != null) ? taskController.rewardDuration : 250;

            // Calculate reaction time (if needed, otherwise 0)
            float reactionTime = 0f;

            // Call the grating-specific logger method
            // All grating parameters were already stored in OnGratingStimulusPresented
            sessionLogger.OnGratingChoice(choseLeft, correct, reactionTime, rewardDuration);
        }
    }

    #endregion

    #region Status Messages

    void ShowStatus(string message, Color color)
    {
        statusMessage = message;
        statusColor = color;
        statusMessageTime = Time.time;
        Debug.Log($"[GratingGUI] {message}");
    }

    void DrawStatusMessage()
    {
        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 14,
            alignment = TextAnchor.MiddleCenter
        };
        style.normal.textColor = statusColor;

        Rect statusRect = new Rect(
            Screen.width / 2 - 200,
            Screen.height - 60,
            400,
            40
        );

        GUI.Box(statusRect, statusMessage, style);
    }

    void DrawOverwriteConfirmationDialog()
    {
        // Dim background
        GUI.color = new Color(0, 0, 0, 0.7f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;

        // Dialog box
        float dialogWidth = 480;
        float dialogHeight = 200;
        Rect dialogRect = new Rect(
            (Screen.width - dialogWidth) / 2,
            (Screen.height - dialogHeight) / 2,
            dialogWidth,
            dialogHeight
        );

        GUI.Box(dialogRect, "");

        GUILayout.BeginArea(new Rect(dialogRect.x + 20, dialogRect.y + 15, dialogWidth - 40, dialogHeight - 30));

        // Title
        GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        titleStyle.normal.textColor = Color.yellow;
        GUILayout.Label("File Already Exists", titleStyle);

        GUILayout.Space(10);

        // Message
        GUIStyle messageStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            wordWrap = true,
            alignment = TextAnchor.MiddleCenter
        };
        string filename = Path.GetFileName(existingFilePath);
        int nextSession = FindNextAvailableSessionNumber();
        GUILayout.Label($"A session file with this name already exists:\n\n{filename}\n\nWhat would you like to do?", messageStyle);

        GUILayout.Space(15);

        // Buttons
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        GUI.color = Color.red;
        if (GUILayout.Button("Overwrite", GUILayout.Width(100), GUILayout.Height(30)))
        {
            showOverwriteDialog = false;
            StartSessionConfirmed();
        }
        GUI.color = Color.white;

        GUILayout.Space(10);

        GUI.color = Color.cyan;
        if (GUILayout.Button($"Session {nextSession:D3}", GUILayout.Width(110), GUILayout.Height(30)))
        {
            showOverwriteDialog = false;
            sessionNumber = nextSession;
            ShowStatus($"Using Session {nextSession:D3}", Color.cyan);
            StartSessionConfirmed();
        }
        GUI.color = Color.white;

        GUILayout.Space(10);

        GUI.color = Color.gray;
        if (GUILayout.Button("Cancel", GUILayout.Width(80), GUILayout.Height(30)))
        {
            showOverwriteDialog = false;
            ShowStatus("Session start cancelled", Color.yellow);
        }
        GUI.color = Color.white;

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.EndArea();
    }

    #endregion

    void OnDestroy()
    {
        UnsubscribeFromTrialEvents();
    }
}
