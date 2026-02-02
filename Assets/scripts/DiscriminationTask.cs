using UnityEngine;
using System.Collections;

/// <summary>
/// Main controller that orchestrates the spatial choice task
/// </summary>
public class SpatialChoiceTaskController : MonoBehaviour
{
    [Header("Component References")]
    public DLCConnectionManager dlcConnection;
    public AnimalPoseProcessor poseProcessor;
    public ArduinoConnectionManager arduinoConnection;
    public SpatialZoneManager zoneManager;
    public VisualStimulusController visualStimulus;
    public TrialManager trialManager;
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

        if (visualStimulus == null)
            visualStimulus = GetComponent<VisualStimulusController>() ?? gameObject.AddComponent<VisualStimulusController>();

        if (trialManager == null)
            trialManager = GetComponent<TrialManager>() ?? gameObject.AddComponent<TrialManager>();

        if (performanceTracker == null)
            performanceTracker = GetComponent<PerformanceTracker>() ?? gameObject.AddComponent<PerformanceTracker>();

        isInitialized = true;

        if (debugMode)
            Debug.Log("[TaskController] Components initialized");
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
            Debug.Log("[TaskController] Event listeners setup");
    }

    void Start()
    {
        if (!isInitialized)
        {
            Debug.LogError("[TaskController] Not initialized!");
            enabled = false;
            return;
        }

        ValidateComponents();

        // Set initial gray screen
        visualStimulus?.ShowGray();
    }

    void ValidateComponents()
    {
        if (zoneManager == null)
            Debug.LogError("[TaskController] ZoneManager missing!");

        if (visualStimulus == null)
            Debug.LogError("[TaskController] VisualStimulus missing!");

        if (trialManager == null)
            Debug.LogError("[TaskController] TrialManager missing!");

        if (arduinoConnection == null)
            Debug.LogWarning("[TaskController] ArduinoConnection missing - rewards won't work!");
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
            case TrialManager.TrialState.WaitingForStart:
                if (zoneManager.IsInStartZone(pos))
                {
                    trialManager.EnterStartZone();
                }
                break;

            case TrialManager.TrialState.InStartZone:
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

            case TrialManager.TrialState.StimulusPresented:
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
        visualStimulus?.ShowGray();

        if (debugMode)
            Debug.Log($"[TaskController] Trial {trialNumber} started");
    }

    void HandleStimulusPresented(bool whiteOnLeft)
    {
        visualStimulus?.ShowStimulus(whiteOnLeft);

        if (debugMode)
            Debug.Log($"[TaskController] Stimulus: White on {(whiteOnLeft ? "LEFT" : "RIGHT")}");
    }

    void HandleChoiceMade(bool choseLeft, bool correct)
    {
        // Turn off stimulus
        visualStimulus?.TurnOff();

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
            Debug.LogWarning("[TaskController] Cannot deliver reward - Arduino not connected");
            StartCoroutine(InterTrialIntervalCoroutine());
            return;
        }

        if (leftSide)
            arduinoConnection.OpenLeftValve(rewardDuration);
        else
            arduinoConnection.OpenRightValve(rewardDuration);

        if (debugMode)
            Debug.Log($"[TaskController] Reward: {(leftSide ? "LEFT" : "RIGHT")} valve {rewardDuration}ms");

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
            Debug.LogWarning("[TaskController] Cannot start - DLC not connected");
            return;
        }

        if (arduinoConnection != null && arduinoConnection.isConnected)
        {
            arduinoConnection.StartTask();
        }

        isRunning = true;
        trialManager.StartNewTrial();

        Debug.Log("[TaskController] Task STARTED");
    }

    public void StopTask()
    {
        isRunning = false;
        visualStimulus?.ShowGray();

        if (arduinoConnection != null && arduinoConnection.isConnected)
        {
            arduinoConnection.StopTask();
        }

        Debug.Log($"[TaskController] Task STOPPED - {performanceTracker.GetSummary()}");
    }

    public void ResetStatistics()
    {
        performanceTracker?.Reset();
        trialManager?.Reset();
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