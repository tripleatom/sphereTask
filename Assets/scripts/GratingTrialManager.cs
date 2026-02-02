using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Manages trial state and logic for orientation discrimination task with block-balanced randomization.
/// Similar to TrialManager but uses orientation instead of white/black.
/// </summary>
public class GratingTrialManager : MonoBehaviour
{
    public enum TrialState
    {
        Idle,
        WaitingForStart,
        InStartZone,
        StimulusPresented,
        RewardDelivered,
        InterTrialInterval
    }

    [Header("Grating Settings")]
    [Tooltip("Grating 1 orientation (degrees)")]
    public float grating1Orientation = 45f;

    [Tooltip("Grating 2 orientation (degrees)")]
    public float grating2Orientation = 135f;

    [Tooltip("Which grating is rewarded (true = grating1, false = grating2)")]
    public bool rewardGrating1 = true;

    [Header("Trial Parameters")]
    [Tooltip("Probability that rewarded orientation appears on left")]
    [Range(0f, 1f)]
    public float probRewardedOnLeft = 0.5f;

    [Tooltip("Total trials in session")]
    public int totalTrials = 250;

    [Tooltip("Balance trials every N trials")]
    public int blockSize = 30;

    public float startZoneDelay = 0.5f;
    public float requiredFacingOrientation = 90f;
    public float facingOrientationTolerance = 30f;
    public float interTrialInterval = 1.0f;

    [Header("State")]
    public TrialState currentState = TrialState.Idle;
    public int trialNumber = 0;
    public bool rewardedOnLeft = false;

    [Header("Debug")]
    public bool debugMode = true;
    public int leftCount = 0;
    public int rightCount = 0;
    public int remainingTrials = 0;

    // Events
    public event Action<int> OnTrialStarted;
    public event Action<bool> OnStimulusPresented;  // bool = rewardedOnLeft
    public event Action<bool, bool> OnChoiceMade;   // (choseLeft, correct)
    public event Action OnTrialEnded;

    // Internal
    private float startZoneEntryTime;
    private Queue<bool> trialQueue;
    private System.Random rng;

    void Awake()
    {
        rng = new System.Random(unchecked((int)DateTime.Now.Ticks));
        GenerateTrials();
    }

    /// <summary>
    /// Generate balanced trials in blocks
    /// </summary>
    void GenerateTrials()
    {
        if (totalTrials <= 0)
        {
            Debug.LogError("[GratingTrial] totalTrials must be > 0");
            return;
        }

        int totalLeft = Mathf.RoundToInt(totalTrials * probRewardedOnLeft);
        int totalRight = totalTrials - totalLeft;

        var trials = new List<bool>(totalTrials);
        int leftRemaining = totalLeft;
        int rightRemaining = totalRight;

        int blockNumber = 0;
        while (leftRemaining + rightRemaining > 0)
        {
            blockNumber++;
            int thisBlockSize = Mathf.Min(blockSize, leftRemaining + rightRemaining);

            int leftInBlock = Mathf.RoundToInt(thisBlockSize * probRewardedOnLeft);
            leftInBlock = Mathf.Min(leftInBlock, leftRemaining);
            int rightInBlock = thisBlockSize - leftInBlock;

            if (rightInBlock > rightRemaining)
            {
                rightInBlock = rightRemaining;
                leftInBlock = thisBlockSize - rightInBlock;
            }

            var block = new List<bool>(thisBlockSize);
            for (int i = 0; i < leftInBlock; i++) block.Add(true);
            for (int i = 0; i < rightInBlock; i++) block.Add(false);

            ShuffleInPlace(block);
            trials.AddRange(block);

            leftRemaining -= leftInBlock;
            rightRemaining -= rightInBlock;

            if (debugMode)
            {
                Debug.Log($"[GratingTrial] Block {blockNumber}: {leftInBlock}L + {rightInBlock}R = {thisBlockSize} trials");
            }
        }

        trialQueue = new Queue<bool>(trials);
        remainingTrials = trialQueue.Count;

        int actualLeft = 0;
        foreach (bool t in trials)
            if (t) actualLeft++;
        int actualRight = trials.Count - actualLeft;

        Debug.Log($"[GratingTrial] Generated {trials.Count} trials in {blockNumber} blocks of ~{blockSize}");
        Debug.Log($"[GratingTrial] Final counts: {actualLeft}L + {actualRight}R (expected {totalLeft}L + {totalRight}R)");
    }

    void ShuffleInPlace(List<bool> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    public void StartNewTrial()
    {
        if (trialQueue == null || trialQueue.Count == 0)
        {
            Debug.LogWarning("[GratingTrial] No more trials! Session completed.");
            return;
        }

        trialNumber++;
        rewardedOnLeft = trialQueue.Dequeue();
        remainingTrials = trialQueue.Count;

        if (rewardedOnLeft) leftCount++;
        else rightCount++;

        currentState = TrialState.WaitingForStart;
        OnTrialStarted?.Invoke(trialNumber);

        if (debugMode)
        {
            float ratio = leftCount / (float)(leftCount + rightCount);
            float rewardedOri = rewardGrating1 ? grating1Orientation : grating2Orientation;
            Debug.Log($"[GratingTrial {trialNumber}] Rewarded G{(rewardGrating1 ? "1" : "2")} ({rewardedOri}°) on {(rewardedOnLeft ? "LEFT" : "RIGHT")} | " +
                     $"Running total: {leftCount}L + {rightCount}R (ratio={ratio:F3}) | {remainingTrials} remaining");
        }
    }

    public void EnterStartZone()
    {
        if (currentState != TrialState.WaitingForStart) return;
        startZoneEntryTime = Time.time;
        currentState = TrialState.InStartZone;

        if (debugMode)
            Debug.Log($"[GratingTrial] Entered start zone at t={Time.time:F2}");
    }

    public void ExitStartZone()
    {
        if (currentState == TrialState.InStartZone)
        {
            currentState = TrialState.WaitingForStart;
            if (debugMode)
                Debug.Log("[GratingTrial] Exited start zone too early");
        }
    }

    public bool CheckStartZoneComplete(bool isFacingCorrect)
    {
        if (currentState != TrialState.InStartZone) return false;

        if (!isFacingCorrect)
        {
            startZoneEntryTime = Time.time;
            return false;
        }

        float timeInZone = Time.time - startZoneEntryTime;
        return timeInZone >= startZoneDelay;
    }

    public void PresentStimulus()
    {
        if (currentState != TrialState.InStartZone) return;

        currentState = TrialState.StimulusPresented;
        OnStimulusPresented?.Invoke(rewardedOnLeft);

        if (debugMode)
            Debug.Log($"[GratingTrial] Stimulus presented at t={Time.time:F2}");
    }

    public void RegisterChoice(bool choseLeft)
    {
        if (currentState != TrialState.StimulusPresented) return;

        bool correct = (choseLeft == rewardedOnLeft);
        currentState = TrialState.RewardDelivered;
        OnChoiceMade?.Invoke(choseLeft, correct);

        if (debugMode)
            Debug.Log($"[GratingTrial] Choice: {(choseLeft ? "LEFT" : "RIGHT")}, Correct: {correct}");
    }

    public void StartInterTrialInterval()
    {
        currentState = TrialState.InterTrialInterval;
    }

    public void EndTrial()
    {
        currentState = TrialState.Idle;
        OnTrialEnded?.Invoke();

        if (debugMode)
            Debug.Log($"[GratingTrial] Trial {trialNumber} ended");
    }

    public bool IsFacingCorrect(float currentHeading)
    {
        float angleDiff = Mathf.Abs(Mathf.DeltaAngle(currentHeading, requiredFacingOrientation));
        return angleDiff <= facingOrientationTolerance;
    }

    public void Reset()
    {
        currentState = TrialState.Idle;
        trialNumber = 0;
        leftCount = 0;
        rightCount = 0;
        GenerateTrials();

        if (debugMode)
            Debug.Log("[GratingTrial] Reset - New trial sequence generated");
    }

    public string GetStats()
    {
        if (trialNumber == 0) return "No trials completed yet";

        float ratio = leftCount / (float)(leftCount + rightCount);
        return $"Trials: {trialNumber}/{totalTrials} | Left: {leftCount} | Right: {rightCount} | Ratio: {ratio:F3}";
    }

    public bool IsSessionComplete()
    {
        return trialQueue == null || trialQueue.Count == 0;
    }

    /// <summary>
    /// Get the rewarded grating's orientation value
    /// </summary>
    public float GetRewardedGratingOrientation()
    {
        return rewardGrating1 ? grating1Orientation : grating2Orientation;
    }

    /// <summary>
    /// Get the non-rewarded grating's orientation value
    /// </summary>
    public float GetNonRewardedGratingOrientation()
    {
        return rewardGrating1 ? grating2Orientation : grating1Orientation;
    }

    [ContextMenu("Test Trial Balance")]
    public void TestTrialBalance()
    {
        GenerateTrials();

        Debug.Log("=== GRATING TRIAL BALANCE TEST ===");
        Debug.Log($"Total trials: {totalTrials}");
        Debug.Log($"Block size: {blockSize}");
        Debug.Log($"Probability rewarded on left: {probRewardedOnLeft}");
        Debug.Log($"Rewarded grating: G{(rewardGrating1 ? "1" : "2")} ({GetRewardedGratingOrientation()}°)");
        Debug.Log("Check console above for block-by-block breakdown");
        Debug.Log("==================================");
    }
}
