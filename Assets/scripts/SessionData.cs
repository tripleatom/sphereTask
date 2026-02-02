using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Session data structure compatible with Unity's JsonUtility.
/// This version is updated to correctly store both Frame-Aligned (FA) 
/// and High-Resolution (HR) DeepLabCut (DLC) data streams.
/// </summary>
[Serializable]
public class SessionData
{
    // ==================== SESSION METADATA ====================
    public double startTime;
    public string sessionLabel;
    public string animalID;
    public string experimentDate;
    public int sessionNumber;

    // ==================== FRAME-BY-FRAME DATA ====================
    // These arrays are all guaranteed to have the same length (Total Frames).
    public int[] episode;           // Trial number for each frame
    public int[] step;              // Global step counter
    public double[] stepTime;       // Time since session start
    public double[] frameTimestamp; // Unity Time.time

    // ==================== DLC DATA (FRAME-ALIGNED / ZERO-ORDER HOLD) ====================
    // These fields match the length of the frame arrays (step, episode, etc.).
    // They store the last known DLC position recorded at the moment of each frame.
    public float[] dlcX;         // Corresponds to dlcX_frame in the logger
    public float[] dlcY;         // Corresponds to dlcY_frame in the logger
    public float[] dlcHeading;   // Corresponds to dlcHeading_frame in the logger
    public float[] dlcHeadAngle; // Corresponds to dlcHeadAngle_frame in the logger
    public float[] dlcSignal;    // Corresponds to dlcSignal_frame in the logger

    // NOTE: dlcReadTime is omitted here, as it belongs to the HR stream below.

    // ==================== DLC DATA (HIGH-RESOLUTION / ASYNCHRONOUS) ====================
    // These arrays contain every DLC packet received and may be a different length.
    public double[] dlcReadTime_hr; // New field for the HR timestamp
    public float[] dlcX_hr;         // New field
    public float[] dlcY_hr;         // New field
    public float[] dlcHeading_hr;   // New field
    public float[] dlcHeadAngle_hr; // New field
    public float[] dlcSignal_hr;    // New field


    // ==================== TRIAL DATA ====================
    public TrialData[] trials;

    // ==================== PARAMETERS & ZONES ====================
    public TaskParameters parameters;
    public ZoneDefinitions zones;

    // ==================== REWARD DATA ====================
    public int[] rewardEpisodes;
    public double[] rewardTimes;
    public int[] rewardDurations;
    public string[] rewardSide;

    public SessionData()
    {
        // Constructor is empty as fields are populated before serialization
    }
}

// The supporting classes (TrialData, TaskParameters, ZoneDefinitions, BoundingBox) remain unchanged:

/// <summary>
/// Base trial data shared between task types
/// </summary>
[Serializable]
public class TrialData
{
    public int trialNumber;
    public int globalStartStep;
    public int globalEndStep;

    public double startTime;
    public double endTime;
    public double duration;

    // For SpatialChoice task (white/black discrimination)
    public bool whiteOnLeft;
    public float whiteProbability;

    // For Grating task (orientation discrimination)
    public bool rewardedOnLeft;
    public float rewardedOrientation;
    public float nonRewardedOrientation;
    public float leftOrientation;   // Which orientation was shown on the left
    public float rightOrientation;  // Which orientation was shown on the right

    // Grating parameters for each side (allows independent left/right settings)
    public float leftSpatialFreq;
    public float leftTemporalFreq;
    public float leftContrast;
    public float rightSpatialFreq;
    public float rightTemporalFreq;
    public float rightContrast;

    public double startZoneEnterTime;
    public double stimulusOnsetTime;
    public double choiceTime;
    public double rewardTime;

    public float startZoneDuration;
    public float choiceLatency;

    public string choice;  // "left", "right", "none"
    public bool correct;
    public bool rewarded;
    public int rewardDuration;

    public float avgHeadingInStart;
}

[Serializable]
public class TaskParameters
{
    // Common parameters
    public string taskType;  // "spatial_discrimination" or "grating_discrimination"
    public float interTrialInterval;
    public float startZoneDelay;
    public float requiredFacingDuration;
    public float requiredFacingOrientation;
    public float facingOrientationTolerance;
    public int rewardDuration;
    public string dlcHost;
    public int dlcPort;

    // SpatialChoice specific
    public float whiteProbability;

    // Grating specific
    public float probRewardedOnLeft;
    public float grating1Orientation;
    public float grating2Orientation;
    public bool rewardGrating1;
    public float grating1SpatialFreq;
    public float grating1TemporalFreq;
    public float grating2SpatialFreq;
    public float grating2TemporalFreq;
    public float contrast;
}

[Serializable]
public class ZoneDefinitions
{
    public BoundingBox startZone;
    public BoundingBox leftReportZone;
    public BoundingBox rightReportZone;
}

[Serializable]
public class BoundingBox
{
    public float minX;
    public float maxX;
    public float minZ;
    public float maxZ;

    public BoundingBox() { }

    public BoundingBox(float minX, float maxX, float minZ, float maxZ)
    {
        this.minX = minX;
        this.maxX = maxX;
        this.minZ = minZ;
        this.maxZ = maxZ;
    }
}