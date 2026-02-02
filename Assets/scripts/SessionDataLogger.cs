using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// Session data logger that works with both SpatialChoiceTaskController and GratingTaskController.
/// Uses Lists internally, converts to arrays for Unity JsonUtility.
///
/// Synchronizes DLC data with the Unity frame rate using Zero-Order Hold (Last Known Value).
/// This ensures all main data arrays (episode, step, dlcX_frame, etc.) have the same length.
///
/// Supports:
/// - SpatialChoiceTaskController (white/black discrimination)
/// - GratingTaskController (orientation discrimination)
/// </summary>
public class SessionDataLogger : MonoBehaviour
{
    [Header("Session Info")]
    public string animalID = "Mouse001";
    public string experimentDate;
    public int sessionNumber = 1;
    public string sessionLabel = "spatial_discrimination";

    [Header("Data Save")]
    public string saveFolder = "BehaviorData";
    public bool useAbsolutePath = false;

    // =========================================================
    // 1. FRAME-BASED DATA (Logged in Update(), same length)
    // =========================================================
    private List<int> episode = new List<int>();       // Trial number for this frame
    private List<int> step = new List<int>();          // Global frame counter
    private List<double> stepTime = new List<double>();// Time since session start (s)
    private List<double> frameTimestamp = new List<double>(); // Time.time value

    // DLC data synchronized to the frame rate (Zero-Order Hold)
    private List<float> dlcX_frame = new List<float>();
    private List<float> dlcY_frame = new List<float>();
    private List<float> dlcHeading_frame = new List<float>();
    private List<float> dlcHeadAngle_frame = new List<float>();
    private List<float> dlcSignal_frame = new List<float>();

    // =========================================================
    // 2. ASYNCHRONOUS DLC DATA (Kept high-res for analysis, different length)
    // =========================================================
    private List<double> dlcReadTime_hr = new List<double>(); // High-Resolution
    private List<float> dlcX_hr = new List<float>();
    private List<float> dlcY_hr = new List<float>();
    private List<float> dlcHeading_hr = new List<float>();
    private List<float> dlcHeadAngle_hr = new List<float>();
    private List<float> dlcSignal_hr = new List<float>();

    // =========================================================
    // 3. INTERNAL TRACKING AND TRIAL DATA
    // =========================================================
    private List<TrialData> trials = new List<TrialData>();

    private List<int> rewardEpisodes = new List<int>();
    private List<double> rewardTimes = new List<double>();
    private List<int> rewardDurations = new List<int>();
    private List<string> rewardSide = new List<string>();

    private TaskParameters parameters;
    private ZoneDefinitions zones;

    // Timing and Control
    private double sessionStartTime;
    private DateTime sessionStartDateTime;
    private int globalStepCounter = 0;
    private int currentTrialNumber = 0;
    private bool isRecording = false;

    // Trial timing tracking
    private double trialStartTime = 0;
    private int trialStartStep = 0;
    private double stimulusOnsetTime = 0;
    private int stimulusOnsetStep = 0;

    // SpatialChoice specific
    private bool currentWhiteOnLeft = false;

    // Grating specific
    private bool currentRewardedOnLeft = false;
    private float currentRewardedOrientation = 0f;
    private float currentNonRewardedOrientation = 0f;
    private float currentLeftOrientation = 0f;
    private float currentRightOrientation = 0f;
    private float currentLeftSpatialFreq = 0f;
    private float currentLeftTemporalFreq = 0f;
    private float currentLeftContrast = 0f;
    private float currentRightSpatialFreq = 0f;
    private float currentRightTemporalFreq = 0f;
    private float currentRightContrast = 0f;

    // Latest DLC values (Zero-Order Hold buffer)
    private float latestDlcX = 0f;
    private float latestDlcY = 0f;
    private float latestDlcHeading = 0f;
    private float latestDlcHeadAngle = 0f;
    private float latestDlcSignal = 0f;

    // Task type detection
    public enum TaskType { SpatialChoice, Grating, Unknown }
    private TaskType activeTaskType = TaskType.Unknown;

    // References
    private DLCConnectionManager dlcConnection;
    private SpatialChoiceTaskController spatialController;
    private GratingTaskController gratingController;

    void Awake()
    {
        dlcConnection = FindFirstObjectByType<DLCConnectionManager>();
        spatialController = FindFirstObjectByType<SpatialChoiceTaskController>();
        gratingController = FindFirstObjectByType<GratingTaskController>();

        if (dlcConnection == null)
        {
            Debug.LogWarning("[SessionLogger] DLCConnectionManager not found");
        }

        // Detect which task type is active
        DetectTaskType();

        if (string.IsNullOrEmpty(experimentDate))
        {
            experimentDate = DateTime.Now.ToString("yyyy-MM-dd");
        }
    }

    void DetectTaskType()
    {
        // Prefer active controller, or first found
        if (spatialController != null && spatialController.enabled)
        {
            activeTaskType = TaskType.SpatialChoice;
            sessionLabel = "spatial_discrimination";
            Debug.Log("[SessionLogger] Detected SpatialChoiceTaskController");
        }
        else if (gratingController != null && gratingController.enabled)
        {
            activeTaskType = TaskType.Grating;
            sessionLabel = "grating_discrimination";
            Debug.Log("[SessionLogger] Detected GratingTaskController");
        }
        else if (spatialController != null)
        {
            activeTaskType = TaskType.SpatialChoice;
            sessionLabel = "spatial_discrimination";
            Debug.Log("[SessionLogger] Defaulting to SpatialChoiceTaskController");
        }
        else if (gratingController != null)
        {
            activeTaskType = TaskType.Grating;
            sessionLabel = "grating_discrimination";
            Debug.Log("[SessionLogger] Defaulting to GratingTaskController");
        }
        else
        {
            activeTaskType = TaskType.Unknown;
            Debug.LogWarning("[SessionLogger] No task controller found!");
        }
    }

    public void StartSession()
    {
        // ... (StartSession logic is largely unchanged)
        ClearData();

        sessionStartDateTime = DateTime.Now;
        sessionStartTime = GetUnixTimestamp(sessionStartDateTime);
        globalStepCounter = 0;
        currentTrialNumber = 1;

        // Initialize latest DLC values to zero
        latestDlcX = latestDlcY = latestDlcHeading = latestDlcHeadAngle = latestDlcSignal = 0f;

        SaveZoneDefinitions();
        SaveTaskParameters();

        if (dlcConnection != null)
        {
            dlcConnection.OnDataReceived += OnDLCDataReceived;
        }

        isRecording = true;

        Debug.Log($"[SessionLogger] Started recording: {GetFilename()}");
    }

    public void StopSession()
    {
        if (!isRecording) return;

        isRecording = false;

        // Unsubscribe
        if (dlcConnection != null)
        {
            dlcConnection.OnDataReceived -= OnDLCDataReceived;
        }

        // Save
        SaveToFile();

        Debug.Log($"[SessionLogger] Stopped recording. Saved to: {GetFilename()}");
    }

    void Update()
    {
        if (!isRecording) return;

        globalStepCounter++;

        // Record frame data
        double currentTime = GetUnixTimestamp(DateTime.Now);
        double timeSinceStart = currentTime - sessionStartTime;

        // --- 1. Frame Data ---
        step.Add(globalStepCounter);
        stepTime.Add(timeSinceStart);
        frameTimestamp.Add(Time.time);
        episode.Add(currentTrialNumber);

        // --- 2. Synchronized DLC Data (Zero-Order Hold) ---
        // Log the last known DLC position/state for the current frame
        dlcX_frame.Add(latestDlcX);
        dlcY_frame.Add(latestDlcY);
        dlcHeading_frame.Add(latestDlcHeading);
        dlcHeadAngle_frame.Add(latestDlcHeadAngle);
        dlcSignal_frame.Add(latestDlcSignal);
    }

    void OnDLCDataReceived(DLCData data)
    {
        if (!isRecording) return;

        double currentTime = GetUnixTimestamp(DateTime.Now);

        // --- 1. Update Zero-Order Hold Buffer ---
        latestDlcX = data.centerX;
        latestDlcY = data.centerY;
        latestDlcHeading = data.heading;
        latestDlcHeadAngle = data.headAngle;
        latestDlcSignal = data.signal;

        // --- 2. Record High-Resolution Data (optional, but good for analysis) ---
        dlcReadTime_hr.Add(currentTime);
        dlcX_hr.Add(data.centerX);
        dlcY_hr.Add(data.centerY);
        dlcHeading_hr.Add(data.heading);
        dlcHeadAngle_hr.Add(data.headAngle);
        dlcSignal_hr.Add(data.signal);
    }

    // ... (OnTrialStart, OnStimulusPresented, OnChoice are unchanged)
    public void OnTrialStart(int trialNumber)
    {
        if (!isRecording) return;

        currentTrialNumber = trialNumber;
        trialStartTime = GetUnixTimestamp(DateTime.Now);
        trialStartStep = globalStepCounter;

        Debug.Log($"[SessionLogger] Trial {trialNumber} started at step {globalStepCounter}");
    }

    /// <summary>
    /// Called when stimulus is presented in SpatialChoice task (white/black)
    /// </summary>
    public void OnStimulusPresented(bool whiteOnLeft)
    {
        if (!isRecording) return;

        stimulusOnsetTime = GetUnixTimestamp(DateTime.Now);
        stimulusOnsetStep = globalStepCounter;
        currentWhiteOnLeft = whiteOnLeft;

        Debug.Log($"[SessionLogger] Stimulus presented at step {globalStepCounter}, white on {(whiteOnLeft ? "LEFT" : "RIGHT")}");
    }

    /// <summary>
    /// Called when stimulus is presented in Grating task (orientation)
    /// Records full grating parameters for both left and right sides
    /// </summary>
    public void OnGratingStimulusPresented(
        bool rewardedOnLeft,
        float leftOrientation, float leftSpatialFreq, float leftTemporalFreq, float leftContrast,
        float rightOrientation, float rightSpatialFreq, float rightTemporalFreq, float rightContrast)
    {
        if (!isRecording) return;

        stimulusOnsetTime = GetUnixTimestamp(DateTime.Now);
        stimulusOnsetStep = globalStepCounter;

        currentRewardedOnLeft = rewardedOnLeft;
        currentLeftOrientation = leftOrientation;
        currentRightOrientation = rightOrientation;
        currentRewardedOrientation = rewardedOnLeft ? leftOrientation : rightOrientation;
        currentNonRewardedOrientation = rewardedOnLeft ? rightOrientation : leftOrientation;

        // Store grating parameters for each side
        currentLeftSpatialFreq = leftSpatialFreq;
        currentLeftTemporalFreq = leftTemporalFreq;
        currentLeftContrast = leftContrast;
        currentRightSpatialFreq = rightSpatialFreq;
        currentRightTemporalFreq = rightTemporalFreq;
        currentRightContrast = rightContrast;

        Debug.Log($"[SessionLogger] Grating stimulus at step {globalStepCounter}, " +
                  $"Left: {leftOrientation}° SF={leftSpatialFreq} TF={leftTemporalFreq} C={leftContrast}, " +
                  $"Right: {rightOrientation}° SF={rightSpatialFreq} TF={rightTemporalFreq} C={rightContrast}, " +
                  $"Rewarded on {(rewardedOnLeft ? "LEFT" : "RIGHT")}");
    }

    /// <summary>
    /// Called when choice is made in SpatialChoice task (white/black)
    /// </summary>
    public void OnChoice(bool leftChosen, bool correct, bool whiteOnLeft, float reactionTime = 0f, int rewardDurationMs = 250)
    {
        if (!isRecording) return;

        TrialData trial = new TrialData();
        trial.trialNumber = currentTrialNumber;
        trial.globalStartStep = trialStartStep;
        trial.globalEndStep = globalStepCounter;

        // Timestamps
        trial.startTime = trialStartTime;
        trial.stimulusOnsetTime = stimulusOnsetTime;
        trial.choiceTime = GetUnixTimestamp(DateTime.Now);
        trial.endTime = trial.choiceTime;
        trial.duration = trial.endTime - trial.startTime;

        // Trial configuration (SpatialChoice specific)
        trial.whiteOnLeft = whiteOnLeft;

        // Choice and outcome
        trial.choice = leftChosen ? "left" : "right";
        trial.correct = correct;
        trial.rewarded = correct;

        // Timing
        trial.choiceLatency = reactionTime;
        trial.rewardDuration = correct ? rewardDurationMs : 0;

        trials.Add(trial);

        if (correct)
        {
            rewardEpisodes.Add(currentTrialNumber);
            rewardTimes.Add(trial.choiceTime);
            rewardDurations.Add(rewardDurationMs);
            rewardSide.Add(trial.choice);
        }

        Debug.Log($"[SessionLogger] Trial {currentTrialNumber}: {trial.choice}, correct={correct}, white on {(whiteOnLeft ? "LEFT" : "RIGHT")}");
    }

    /// <summary>
    /// Called when choice is made in Grating task (orientation)
    /// Uses grating parameters stored from OnGratingStimulusPresented
    /// </summary>
    public void OnGratingChoice(bool leftChosen, bool correct, float reactionTime = 0f, int rewardDurationMs = 250)
    {
        if (!isRecording) return;

        TrialData trial = new TrialData();
        trial.trialNumber = currentTrialNumber;
        trial.globalStartStep = trialStartStep;
        trial.globalEndStep = globalStepCounter;

        // Timestamps
        trial.startTime = trialStartTime;
        trial.stimulusOnsetTime = stimulusOnsetTime;
        trial.choiceTime = GetUnixTimestamp(DateTime.Now);
        trial.endTime = trial.choiceTime;
        trial.duration = trial.endTime - trial.startTime;

        // Trial configuration (Grating specific) - use values stored from OnGratingStimulusPresented
        trial.rewardedOnLeft = currentRewardedOnLeft;
        trial.rewardedOrientation = currentRewardedOrientation;
        trial.nonRewardedOrientation = currentNonRewardedOrientation;
        trial.leftOrientation = currentLeftOrientation;
        trial.rightOrientation = currentRightOrientation;

        // Grating parameters for each side
        trial.leftSpatialFreq = currentLeftSpatialFreq;
        trial.leftTemporalFreq = currentLeftTemporalFreq;
        trial.leftContrast = currentLeftContrast;
        trial.rightSpatialFreq = currentRightSpatialFreq;
        trial.rightTemporalFreq = currentRightTemporalFreq;
        trial.rightContrast = currentRightContrast;

        // Choice and outcome
        trial.choice = leftChosen ? "left" : "right";
        trial.correct = correct;
        trial.rewarded = correct;

        // Timing
        trial.choiceLatency = reactionTime;
        trial.rewardDuration = correct ? rewardDurationMs : 0;

        trials.Add(trial);

        if (correct)
        {
            rewardEpisodes.Add(currentTrialNumber);
            rewardTimes.Add(trial.choiceTime);
            rewardDurations.Add(rewardDurationMs);
            rewardSide.Add(trial.choice);
        }

        Debug.Log($"[SessionLogger] Trial {currentTrialNumber}: {trial.choice}, correct={correct}, " +
                  $"Left: {currentLeftOrientation}°, Right: {currentRightOrientation}°, " +
                  $"Rewarded on {(currentRewardedOnLeft ? "LEFT" : "RIGHT")}");
    }

    // ... (Utility functions SaveZoneDefinitions, SaveTaskParameters, GetUnixTimestamp are unchanged)
    void SaveZoneDefinitions()
    {
        // Find zone manager
        SpatialZoneManager zoneManager = FindFirstObjectByType<SpatialZoneManager>();

        if (zoneManager == null)
        {
            Debug.LogWarning("[SessionLogger] SpatialZoneManager not found - zones will be empty");
            zones = new ZoneDefinitions();
            zones.startZone = new BoundingBox(0, 0, 0, 0);
            zones.leftReportZone = new BoundingBox(0, 0, 0, 0);
            zones.rightReportZone = new BoundingBox(0, 0, 0, 0);
            return;
        }

        zones = new ZoneDefinitions();

        // Save start zone
        if (zoneManager.startZone != null)
        {
            zones.startZone = new BoundingBox(
                zoneManager.startZone.x_min,
                zoneManager.startZone.x_max,
                zoneManager.startZone.z_min,
                zoneManager.startZone.z_max
            );
        }

        // Save left report zone
        if (zoneManager.leftReportZone != null)
        {
            zones.leftReportZone = new BoundingBox(
                zoneManager.leftReportZone.x_min,
                zoneManager.leftReportZone.x_max,
                zoneManager.leftReportZone.z_min,
                zoneManager.leftReportZone.z_max
            );
        }

        // Save right report zone
        if (zoneManager.rightReportZone != null)
        {
            zones.rightReportZone = new BoundingBox(
                zoneManager.rightReportZone.x_min,
                zoneManager.rightReportZone.x_max,
                zoneManager.rightReportZone.z_min,
                zoneManager.rightReportZone.z_max
            );
        }

        Debug.Log($"[SessionLogger] Zones saved - Start: [{zones.startZone.minX},{zones.startZone.maxX}] x [{zones.startZone.minZ},{zones.startZone.maxZ}]");
    }

    void SaveTaskParameters()
    {
        parameters = new TaskParameters();

        // Common DLC parameters
        if (dlcConnection != null)
        {
            parameters.dlcHost = dlcConnection.host;
            parameters.dlcPort = dlcConnection.port;
        }

        // Task-specific parameters
        if (activeTaskType == TaskType.SpatialChoice)
        {
            SaveSpatialChoiceParameters();
        }
        else if (activeTaskType == TaskType.Grating)
        {
            SaveGratingParameters();
        }
        else
        {
            // Try to detect and save whichever is available
            if (spatialController != null)
                SaveSpatialChoiceParameters();
            else if (gratingController != null)
                SaveGratingParameters();
        }
    }

    void SaveSpatialChoiceParameters()
    {
        parameters.taskType = "spatial_discrimination";

        TrialManager trialManager = FindFirstObjectByType<TrialManager>();

        if (trialManager != null)
        {
            parameters.whiteProbability = trialManager.probWhiteOnLeft;
            parameters.startZoneDelay = trialManager.startZoneDelay;
            parameters.requiredFacingOrientation = trialManager.requiredFacingOrientation;
            parameters.facingOrientationTolerance = trialManager.facingOrientationTolerance;
            parameters.interTrialInterval = trialManager.interTrialInterval;
        }

        if (spatialController != null)
        {
            parameters.rewardDuration = spatialController.rewardDuration;
        }

        Debug.Log($"[SessionLogger] SpatialChoice params - White prob: {parameters.whiteProbability}, Reward: {parameters.rewardDuration}ms");
    }

    void SaveGratingParameters()
    {
        parameters.taskType = "grating_discrimination";

        GratingTrialManager gratingTrialManager = FindFirstObjectByType<GratingTrialManager>();

        if (gratingTrialManager != null)
        {
            parameters.probRewardedOnLeft = gratingTrialManager.probRewardedOnLeft;
            parameters.grating1Orientation = gratingTrialManager.grating1Orientation;
            parameters.grating2Orientation = gratingTrialManager.grating2Orientation;
            parameters.rewardGrating1 = gratingTrialManager.rewardGrating1;
            parameters.startZoneDelay = gratingTrialManager.startZoneDelay;
            parameters.requiredFacingOrientation = gratingTrialManager.requiredFacingOrientation;
            parameters.facingOrientationTolerance = gratingTrialManager.facingOrientationTolerance;
            parameters.interTrialInterval = gratingTrialManager.interTrialInterval;
        }

        if (gratingController != null)
        {
            parameters.rewardDuration = gratingController.rewardDuration;

            // Get per-grating visual parameters
            var (g1Ori, g1Sf, g1Tf) = gratingController.GetGrating1Parameters();
            var (g2Ori, g2Sf, g2Tf) = gratingController.GetGrating2Parameters();
            parameters.grating1SpatialFreq = g1Sf;
            parameters.grating1TemporalFreq = g1Tf;
            parameters.grating2SpatialFreq = g2Sf;
            parameters.grating2TemporalFreq = g2Tf;
            parameters.contrast = gratingController.GetContrast();
        }

        Debug.Log($"[SessionLogger] Grating params - G1: {parameters.grating1Orientation}° SF={parameters.grating1SpatialFreq} TF={parameters.grating1TemporalFreq}, " +
                  $"G2: {parameters.grating2Orientation}° SF={parameters.grating2SpatialFreq} TF={parameters.grating2TemporalFreq}, Reward: {parameters.rewardDuration}ms");
    }

    void ClearData()
    {
        // Frame-based
        episode.Clear();
        step.Clear();
        stepTime.Clear();
        frameTimestamp.Clear();
        dlcX_frame.Clear();
        dlcY_frame.Clear();
        dlcHeading_frame.Clear();
        dlcHeadAngle_frame.Clear();
        dlcSignal_frame.Clear();

        // High-Resolution DLC
        dlcReadTime_hr.Clear();
        dlcX_hr.Clear();
        dlcY_hr.Clear();
        dlcHeading_hr.Clear();
        dlcHeadAngle_hr.Clear();
        dlcSignal_hr.Clear();

        trials.Clear();
        rewardEpisodes.Clear();
        rewardTimes.Clear();
        rewardDurations.Clear();
        rewardSide.Clear();
    }

    public void SaveToFile()
    {
        try
        {
            string filePath = GetFullFilePath();

            string directory = Path.GetDirectoryName(filePath);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // Create SessionData and convert Lists to arrays
            SessionData saveData = new SessionData();
            saveData.startTime = sessionStartTime;
            saveData.sessionLabel = sessionLabel;
            saveData.animalID = animalID;
            saveData.experimentDate = experimentDate;
            saveData.sessionNumber = sessionNumber;

            // --- Synchronized Frame Data (All arrays have the same length) ---
            saveData.episode = episode.ToArray();
            saveData.step = step.ToArray();
            saveData.stepTime = stepTime.ToArray();
            saveData.frameTimestamp = frameTimestamp.ToArray();

            // Saved as dlcX_frame, etc. which are guaranteed to match the frame count
            saveData.dlcX = dlcX_frame.ToArray();
            saveData.dlcY = dlcY_frame.ToArray();
            saveData.dlcHeading = dlcHeading_frame.ToArray();
            saveData.dlcHeadAngle = dlcHeadAngle_frame.ToArray();
            saveData.dlcSignal = dlcSignal_frame.ToArray();

            // --- High-Resolution DLC Data (Stored separately) ---
            saveData.dlcReadTime_hr = dlcReadTime_hr.ToArray();
            saveData.dlcX_hr = dlcX_hr.ToArray();
            saveData.dlcY_hr = dlcY_hr.ToArray();
            saveData.dlcHeading_hr = dlcHeading_hr.ToArray();
            saveData.dlcHeadAngle_hr = dlcHeadAngle_hr.ToArray();
            saveData.dlcSignal_hr = dlcSignal_hr.ToArray();

            saveData.trials = trials.ToArray();
            saveData.rewardEpisodes = rewardEpisodes.ToArray();
            saveData.rewardTimes = rewardTimes.ToArray();
            saveData.rewardDurations = rewardDurations.ToArray();
            saveData.rewardSide = rewardSide.ToArray();

            // Parameters and zones
            saveData.parameters = parameters;
            saveData.zones = zones;

            // Serialize
            string json = JsonUtility.ToJson(saveData, true);

            // Write
            File.WriteAllText(filePath, json);

            Debug.Log($"[SessionLogger] ✓ Data saved to: {filePath}");
            Debug.Log($"[SessionLogger] Total frames: {step.Count}");
            Debug.Log($"[SessionLogger] Total trials: {trials.Count}");
            Debug.Log($"[SessionLogger] Total DLC points (High-Res): {dlcX_hr.Count}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[SessionLogger] Failed to save data: {e.Message}\n{e.StackTrace}");
        }
    }

    string GetFilename()
    {
        return $"{animalID}_{experimentDate}_Session{sessionNumber:D3}_Data.json";
    }

    string GetFullFilePath()
    {
        string folder = useAbsolutePath ? saveFolder : Path.Combine(Application.dataPath, "..", saveFolder);
        return Path.Combine(folder, GetFilename());
    }

    double GetUnixTimestamp(DateTime dateTime)
    {
        return (dateTime.ToUniversalTime() - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
    }

    public int GetTotalFrames() => step.Count;
    public int GetTotalTrials() => trials.Count;
    public TaskType GetActiveTaskType() => activeTaskType;

    void OnApplicationQuit()
    {
        if (isRecording)
        {
            StopSession();
        }
    }
}