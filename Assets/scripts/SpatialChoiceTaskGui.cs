using UnityEngine;
using UnityEngine.InputSystem;
using System;
using System.Collections.Generic;

/// <summary>
/// Simplified GUI for spatial choice task with SessionDataLogger
/// </summary>
public class SpatialChoiceTaskGUI : MonoBehaviour
{
    [Header("Component References")]
    public SpatialChoiceTaskController taskController;
    public DLCConnectionManager dlcConnection;
    public ArduinoConnectionManager arduinoConnection;
    public TrialManager trialManager;
    public PerformanceTracker performanceTracker;
    public VisualStimulusController visualStimulus;
    public AnimalPoseProcessor poseProcessor;
    public SpatialZoneManager zoneManager;
    public AnimalIDManager animalIDManager;
    public SessionDataLogger sessionLogger;  // NEW: Add this

    [Header("GUI Settings")]
    public bool showGUI = true;
    public bool runInBackground = true;

    [Header("Session Information")]
    public string animalID = "Mouse001";
    public string experimentDate = "";
    public int sessionNumber = 1;

    // GUI State
    private Rect windowRect = new Rect(20, 20, 450, 700);
    private Vector2 scrollPosition;
    private bool showConnectionPanel = true;
    private bool showSessionPanel = true;
    private bool showTaskControlPanel = true;
    private bool showZoneEditPanel = false;
    private bool showParametersPanel = false;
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
        if (taskController == null)
            taskController = FindFirstObjectByType<SpatialChoiceTaskController>();
        if (dlcConnection == null)
            dlcConnection = FindFirstObjectByType<DLCConnectionManager>();
        if (arduinoConnection == null)
            arduinoConnection = FindFirstObjectByType<ArduinoConnectionManager>();
        if (trialManager == null)
            trialManager = FindFirstObjectByType<TrialManager>();
        if (performanceTracker == null)
            performanceTracker = FindFirstObjectByType<PerformanceTracker>();
        if (visualStimulus == null)
            visualStimulus = FindFirstObjectByType<VisualStimulusController>();
        if (poseProcessor == null)
            poseProcessor = FindFirstObjectByType<AnimalPoseProcessor>();
        if (zoneManager == null)
            zoneManager = FindFirstObjectByType<SpatialZoneManager>();
        if (animalIDManager == null)
            animalIDManager = FindFirstObjectByType<AnimalIDManager>();
        if (sessionLogger == null)
            sessionLogger = FindFirstObjectByType<SessionDataLogger>();
    }

    void InitializeSession()
    {
        // Subscribe to trial events
        if (trialManager != null)
        {
            trialManager.OnTrialStarted += OnTrialStarted;
            trialManager.OnStimulusPresented += OnStimulusPresented;  // NEW
            trialManager.OnChoiceMade += OnChoiceMade;
        }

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
            Debug.LogWarning("[GUI] AnimalIDManager not found");
            animalID = "Mouse001";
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

            windowRect = GUILayout.Window(0, windowRect, DrawMainWindow, "Spatial Choice Task Control");

            if (!string.IsNullOrEmpty(statusMessage) && Time.time - statusMessageTime < 3f)
            {
                DrawStatusMessage();
            }
        }
        catch (System.Exception e)
        {
            GUI.Box(new Rect(10, 10, 400, 100), $"GUI Error: {e.Message}\n\nCheck Console for details");
            Debug.LogError($"[GUI] Error in OnGUI: {e.Message}\n{e.StackTrace}");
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

        DrawTaskControlPanel();
        GUILayout.Space(10);

        DrawZoneEditPanel();
        GUILayout.Space(10);

        DrawParametersPanel();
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
            GUILayout.Label($"{data.rawHeading:F1}°", GUILayout.Width(90));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("  Filtered:", GUILayout.Width(60));
            GUILayout.Label($"{data.filteredHeading:F1}°", GUILayout.Width(90));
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
        if (GUILayout.Button(showAnimalIDDropdown ? "▲" : "▼", GUILayout.Width(30)))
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
                        GUILayout.Label("✓", GUILayout.Width(20));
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

        // NEW: Show data file info
        if (sessionLogger != null)
        {
            GUILayout.Space(3);
            GUILayout.Label($"File: {animalID}_{experimentDate}_Session{sessionNumber:D3}_Data.json",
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
            GUILayout.Label("White on Left Prob:", GUILayout.Width(150));
            trialManager.probWhiteOnLeft = GUILayout.HorizontalSlider(
                trialManager.probWhiteOnLeft, 0f, 1f, GUILayout.Width(100));
            GUILayout.Label($"{trialManager.probWhiteOnLeft:F2}", GUILayout.Width(50));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Start Zone Delay (s):", GUILayout.Width(150));
            trialManager.startZoneDelay = GUILayout.HorizontalSlider(
                trialManager.startZoneDelay, 0.1f, 5f, GUILayout.Width(100));
            GUILayout.Label($"{trialManager.startZoneDelay:F2}", GUILayout.Width(50));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Required Facing (°):", GUILayout.Width(150));
            trialManager.requiredFacingOrientation = GUILayout.HorizontalSlider(
                trialManager.requiredFacingOrientation, 0f, 360f, GUILayout.Width(100));
            GUILayout.Label($"{trialManager.requiredFacingOrientation:F0}", GUILayout.Width(50));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("Facing Tolerance (°):", GUILayout.Width(150));
            trialManager.facingOrientationTolerance = GUILayout.HorizontalSlider(
                trialManager.facingOrientationTolerance, 10f, 90f, GUILayout.Width(100));
            GUILayout.Label($"{trialManager.facingOrientationTolerance:F0}", GUILayout.Width(50));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("ITI (s):", GUILayout.Width(150));
            trialManager.interTrialInterval = GUILayout.HorizontalSlider(
                trialManager.interTrialInterval, 0.5f, 5f, GUILayout.Width(100));
            GUILayout.Label($"{trialManager.interTrialInterval:F2}", GUILayout.Width(50));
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

        GUILayout.Label("Visual Stimulus Test:", GUI.skin.box);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("White LEFT"))
            visualStimulus?.ShowWhiteLeft();
        if (GUILayout.Button("White RIGHT"))
            visualStimulus?.ShowWhiteRight();
        if (GUILayout.Button("GRAY"))
            visualStimulus?.ShowGray();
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

    #region Session Management (SIMPLIFIED - Uses SessionDataLogger)

    void StartSession()
    {
        if (taskController == null) return;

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
            Debug.LogWarning("[GUI] SessionDataLogger not found - data will not be saved!");
        }

        // Start task
        taskController.StartTask();

        ShowStatus($"Session started: {animalID}", Color.green);
    }

    void StopSession()
    {
        // Stop task
        if (taskController != null)
        {
            taskController.StopTask();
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

    void OnStimulusPresented(bool whiteOnLeft)
    {
        if (sessionLogger != null)
        {
            sessionLogger.OnStimulusPresented(whiteOnLeft);
        }
    }

    void OnChoiceMade(bool choseLeft, bool correct)
    {
        if (sessionLogger != null && trialManager != null)
        {
            // Get trial information
            bool whiteOnLeft = trialManager.whiteOnLeft;

            // Get reward duration
            int rewardDuration = (taskController != null) ? taskController.rewardDuration : 250;

            // Calculate reaction time (if needed, otherwise 0)
            float reactionTime = 0f;

            // Pass to logger
            sessionLogger.OnChoice(choseLeft, correct, whiteOnLeft, reactionTime, rewardDuration);
        }
    }

    #endregion

    #region Status Messages

    void ShowStatus(string message, Color color)
    {
        statusMessage = message;
        statusColor = color;
        statusMessageTime = Time.time;
        Debug.Log($"[GUI] {message}");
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

    #endregion

    void OnDestroy()
    {
        if (trialManager != null)
        {
            trialManager.OnTrialStarted -= OnTrialStarted;
            trialManager.OnStimulusPresented -= OnStimulusPresented;
            trialManager.OnChoiceMade -= OnChoiceMade;
        }
    }
}