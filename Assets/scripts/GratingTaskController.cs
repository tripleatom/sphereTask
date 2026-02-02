using UnityEngine;
using System.Collections;

/// <summary>
/// Main controller that orchestrates the grating orientation discrimination task.
/// Similar to SpatialChoiceTaskController but uses GratingVisualStimulusController for stimuli.
/// </summary>
public class GratingTaskController : MonoBehaviour
{
    [Header("Component References")]
    public DLCConnectionManager dlcConnection;
    public AnimalPoseProcessor poseProcessor;
    public ArduinoConnectionManager arduinoConnection;
    public SpatialZoneManager zoneManager;
    public GratingVisualStimulusController visualController;
    public GratingTrialManager trialManager;
    public PerformanceTracker performanceTracker;

    [Header("Reward Settings")]
    public int rewardDuration = 250;  // ms

    [Header("Task Control")]
    public bool isRunning = false;

    [Header("Debug")]
    public bool debugMode = true;

    // State
    private ProcessedAnimalData currentAnimalData;
    private bool hasData = false;
    private bool isInitialized = false;

    void Awake()
    {
        InitializeComponents();
        SetupEventListeners();
    }

    void InitializeComponents()
    {
        // Reuse existing DLC components if available
        if (dlcConnection == null)
            dlcConnection = FindFirstObjectByType<DLCConnectionManager>();

        if (poseProcessor == null)
            poseProcessor = FindFirstObjectByType<AnimalPoseProcessor>();

        // Find local components
        if (arduinoConnection == null)
            arduinoConnection = FindFirstObjectByType<ArduinoConnectionManager>();

        if (zoneManager == null)
            zoneManager = GetComponent<SpatialZoneManager>() ?? gameObject.AddComponent<SpatialZoneManager>();

        if (visualController == null)
            visualController = FindFirstObjectByType<GratingVisualStimulusController>();

        if (trialManager == null)
            trialManager = GetComponent<GratingTrialManager>() ?? gameObject.AddComponent<GratingTrialManager>();

        if (performanceTracker == null)
            performanceTracker = GetComponent<PerformanceTracker>() ?? gameObject.AddComponent<PerformanceTracker>();

        // Sync grating settings between trialManager and visualController
        SyncGratingSettings();

        isInitialized = true;

        if (debugMode)
            Debug.Log("[GratingTask] Components initialized");
    }

    void SetupEventListeners()
    {
        // DLC data flow
        if (dlcConnection != null)
        {
            dlcConnection.OnDataReceived += HandleDLCData;
            dlcConnection.OnConnectionStatusChanged += HandleConnectionStatusChange;
        }

        if (poseProcessor != null)
        {
            poseProcessor.OnDataProcessed += HandleProcessedData;
        }

        // Trial events
        if (trialManager != null)
        {
            trialManager.OnTrialStarted += HandleTrialStarted;
            trialManager.OnStimulusPresented += HandleStimulusPresented;
            trialManager.OnChoiceMade += HandleChoiceMade;
            trialManager.OnTrialEnded += HandleTrialEnded;
        }

        if (debugMode)
            Debug.Log("[GratingTask] Event listeners setup");
    }

    void Start()
    {
        if (!isInitialized)
        {
            Debug.LogError("[GratingTask] Not initialized!");
            enabled = false;
            return;
        }

        ValidateComponents();

        // Set initial gray screen
        visualController?.ShowGray();
    }

    void ValidateComponents()
    {
        if (zoneManager == null)
            Debug.LogError("[GratingTask] ZoneManager missing!");

        if (visualController == null)
            Debug.LogError("[GratingTask] GratingVisualStimulusController missing!");

        if (trialManager == null)
            Debug.LogError("[GratingTask] GratingTrialManager missing!");

        if (arduinoConnection == null)
            Debug.LogWarning("[GratingTask] ArduinoConnection missing - rewards won't work!");
    }

    void Update()
    {
        if (!isRunning || !hasData) return;

        UpdateTaskLogic();
    }

    void UpdateTaskLogic()
    {
        Vector3 pos = currentAnimalData.filteredPosition;
        float heading = currentAnimalData.filteredHeading;

        switch (trialManager.currentState)
        {
            case GratingTrialManager.TrialState.WaitingForStart:
                if (zoneManager.IsInStartZone(pos))
                {
                    trialManager.EnterStartZone();
                }
                break;

            case GratingTrialManager.TrialState.InStartZone:
                if (!zoneManager.IsInStartZone(pos))
                {
                    trialManager.ExitStartZone();
                }
                else
                {
                    bool facingCorrect = trialManager.IsFacingCorrect(heading);
                    if (trialManager.CheckStartZoneComplete(facingCorrect))
                    {
                        trialManager.PresentStimulus();
                    }
                }
                break;

            case GratingTrialManager.TrialState.StimulusPresented:
                if (zoneManager.IsInLeftReportZone(pos))
                {
                    trialManager.RegisterChoice(true);  // Chose left
                }
                else if (zoneManager.IsInRightReportZone(pos))
                {
                    trialManager.RegisterChoice(false);  // Chose right
                }
                break;
        }
    }

    #region Event Handlers

    void HandleDLCData(DLCData rawData)
    {
        poseProcessor?.ProcessDLCData(rawData);
    }

    void HandleProcessedData(ProcessedAnimalData processedData)
    {
        currentAnimalData = processedData;
        hasData = true;

        // Update static values for other systems
        MouseHeadAgent.HeadPosition = processedData.filteredPosition;
        MouseHeadAgent.HeadRotation = processedData.headRotation;
    }

    void HandleConnectionStatusChange(string status)
    {
        if (status.Contains("Connected") && !status.Contains("failed"))
        {
            poseProcessor?.ResetFilters();
        }
    }

    void HandleTrialStarted(int trialNumber)
    {
        visualController?.ShowGray();

        if (debugMode)
            Debug.Log($"[GratingTask] Trial {trialNumber} started");
    }

    void HandleStimulusPresented(bool rewardedOnLeft)
    {
        visualController?.ShowStimulus(rewardedOnLeft, trialManager.rewardGrating1);

        if (debugMode)
        {
            float rewardedOri = trialManager.GetRewardedGratingOrientation();
            Debug.Log($"[GratingTask] Stimulus: Rewarded G{(trialManager.rewardGrating1 ? "1" : "2")} ({rewardedOri}°) on {(rewardedOnLeft ? "LEFT" : "RIGHT")}");
        }
    }

    void HandleChoiceMade(bool choseLeft, bool correct)
    {
        // Turn off stimulus
        visualController?.TurnOff();

        // Record statistics
        performanceTracker?.RecordChoice(choseLeft, correct);

        // Deliver reward if correct
        if (correct)
        {
            DeliverReward(choseLeft);
        }
        else
        {
            StartCoroutine(InterTrialIntervalCoroutine());
        }
    }

    void HandleTrialEnded()
    {
        // Ready for next trial
    }

    #endregion

    #region Reward Delivery

    void DeliverReward(bool leftSide)
    {
        if (arduinoConnection == null || !arduinoConnection.isConnected)
        {
            Debug.LogWarning("[GratingTask] Cannot deliver reward - Arduino not connected");
            StartCoroutine(InterTrialIntervalCoroutine());
            return;
        }

        if (leftSide)
            arduinoConnection.OpenLeftValve(rewardDuration);
        else
            arduinoConnection.OpenRightValve(rewardDuration);

        if (debugMode)
            Debug.Log($"[GratingTask] Reward: {(leftSide ? "LEFT" : "RIGHT")} valve {rewardDuration}ms");

        StartCoroutine(InterTrialIntervalCoroutine());
    }

    IEnumerator InterTrialIntervalCoroutine()
    {
        trialManager.StartInterTrialInterval();

        yield return new WaitForSeconds(trialManager.interTrialInterval);

        trialManager.EndTrial();

        // Start next trial
        if (isRunning)
        {
            trialManager.StartNewTrial();
        }
    }

    #endregion

    #region Public API

    public void StartTask()
    {
        if (dlcConnection == null || !dlcConnection.IsConnected)
        {
            Debug.LogWarning("[GratingTask] Cannot start - DLC not connected");
            return;
        }

        // Sync grating settings
        SyncGratingSettings();

        if (arduinoConnection != null && arduinoConnection.isConnected)
        {
            arduinoConnection.StartTask();
        }

        isRunning = true;
        trialManager.StartNewTrial();

        Debug.Log($"[GratingTask] Task STARTED - Rewarded: G{(trialManager.rewardGrating1 ? "1" : "2")} ({trialManager.GetRewardedGratingOrientation()}°)");
    }

    public void StopTask()
    {
        isRunning = false;
        visualController?.ShowGray();

        if (arduinoConnection != null && arduinoConnection.isConnected)
        {
            arduinoConnection.StopTask();
        }

        Debug.Log($"[GratingTask] Task STOPPED - {performanceTracker.GetSummary()}");
    }

    public void ResetStatistics()
    {
        performanceTracker?.Reset();
        trialManager?.Reset();
    }

    /// <summary>
    /// Change the rewarded grating during runtime
    /// </summary>
    public void SetRewardedGrating(bool rewardGrating1)
    {
        if (trialManager != null)
        {
            trialManager.rewardGrating1 = rewardGrating1;
            Debug.Log($"[GratingTask] Rewarded grating changed to: G{(rewardGrating1 ? "1" : "2")} ({trialManager.GetRewardedGratingOrientation()}°)");
        }
    }

    /// <summary>
    /// Update grating orientations
    /// </summary>
    public void SetGratingOrientations(float grating1Ori, float grating2Ori)
    {
        if (trialManager != null)
        {
            trialManager.grating1Orientation = grating1Ori;
            trialManager.grating2Orientation = grating2Ori;
        }
        if (visualController != null)
        {
            visualController.SetGratingOrientations(grating1Ori, grating2Ori);
        }
        Debug.Log($"[GratingTask] Grating orientations set to: G1={grating1Ori}° vs G2={grating2Ori}°");
    }

    /// <summary>
    /// Set grating 1 parameters (orientation, spatial freq, temporal freq)
    /// </summary>
    public void SetGrating1Parameters(float orientation, float spatialFreq, float temporalFreq)
    {
        if (trialManager != null)
        {
            trialManager.grating1Orientation = orientation;
        }
        if (visualController != null)
        {
            visualController.SetGrating1Parameters(orientation, spatialFreq, temporalFreq);
        }
        if (debugMode)
            Debug.Log($"[GratingTask] Grating 1: Ori={orientation}°, SF={spatialFreq}, TF={temporalFreq}Hz");
    }

    /// <summary>
    /// Set grating 2 parameters (orientation, spatial freq, temporal freq)
    /// </summary>
    public void SetGrating2Parameters(float orientation, float spatialFreq, float temporalFreq)
    {
        if (trialManager != null)
        {
            trialManager.grating2Orientation = orientation;
        }
        if (visualController != null)
        {
            visualController.SetGrating2Parameters(orientation, spatialFreq, temporalFreq);
        }
        if (debugMode)
            Debug.Log($"[GratingTask] Grating 2: Ori={orientation}°, SF={spatialFreq}, TF={temporalFreq}Hz");
    }

    /// <summary>
    /// Set shared contrast
    /// </summary>
    public void SetContrast(float contrast)
    {
        if (visualController != null)
        {
            visualController.SetContrast(contrast);
        }
        if (debugMode)
            Debug.Log($"[GratingTask] Contrast set to: {contrast}");
    }

    /// <summary>
    /// Sync grating settings from trialManager to visualController
    /// Call this when grating values are changed externally
    /// </summary>
    public void SyncGratingSettings()
    {
        if (visualController != null && trialManager != null)
        {
            visualController.SetGratingOrientations(trialManager.grating1Orientation, trialManager.grating2Orientation);
        }
    }

    /// <summary>
    /// Get grating 1 parameters
    /// </summary>
    public (float orientation, float spatialFreq, float temporalFreq) GetGrating1Parameters()
    {
        if (visualController != null)
        {
            return visualController.GetGrating1Parameters();
        }
        return (45f, 0.1f, 2f);  // defaults
    }

    /// <summary>
    /// Get grating 2 parameters
    /// </summary>
    public (float orientation, float spatialFreq, float temporalFreq) GetGrating2Parameters()
    {
        if (visualController != null)
        {
            return visualController.GetGrating2Parameters();
        }
        return (135f, 0.1f, 2f);  // defaults
    }

    /// <summary>
    /// Get shared contrast
    /// </summary>
    public float GetContrast()
    {
        if (visualController != null)
        {
            return visualController.GetContrast();
        }
        return 1f;  // default
    }

    /// <summary>
    /// Get current grating settings
    /// </summary>
    public (float grating1Ori, float grating2Ori, bool rewardGrating1) GetGratingSettings()
    {
        if (trialManager != null)
        {
            return (trialManager.grating1Orientation, trialManager.grating2Orientation, trialManager.rewardGrating1);
        }
        return (45f, 135f, true);  // defaults
    }

    #endregion

    #region Cleanup

    void OnDestroy()
    {
        if (dlcConnection != null)
        {
            dlcConnection.OnDataReceived -= HandleDLCData;
            dlcConnection.OnConnectionStatusChanged -= HandleConnectionStatusChange;
        }

        if (poseProcessor != null)
        {
            poseProcessor.OnDataProcessed -= HandleProcessedData;
        }

        if (trialManager != null)
        {
            trialManager.OnTrialStarted -= HandleTrialStarted;
            trialManager.OnStimulusPresented -= HandleStimulusPresented;
            trialManager.OnChoiceMade -= HandleChoiceMade;
            trialManager.OnTrialEnded -= HandleTrialEnded;
        }
    }

    void OnApplicationQuit()
    {
        dlcConnection?.Disconnect();

        if (arduinoConnection != null && arduinoConnection.isConnected)
        {
            arduinoConnection.StopTask();
        }
    }

    #endregion
}
