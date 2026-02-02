using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static Unity.Collections.AllocatorManager;
using static UnityEngine.ParticleSystem;

/// <summary>
/// Manages individual trial state and logic with block-balanced trial randomization
/// </summary>
public class TrialManager : MonoBehaviour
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

    [Header("Trial Parameters")]
    [UnityEngine.Range(0f, 1f)]
    public float probWhiteOnLeft = 0.5f;

    [Tooltip("Total trials in session")]
    public int totalTrials = 250;

    [Tooltip("Balance trials every N trials (e.g., 20)")]
    public int blockSize = 30;

    public float startZoneDelay = 0.5f;
    public float requiredFacingOrientation = 90f;
    public float facingOrientationTolerance = 30f;
    public float interTrialInterval = 1.0f;

    [Header("State")]
    public TrialState currentState = TrialState.Idle;
    public int trialNumber = 0;
    public bool whiteOnLeft = false;

    [Header("Debug")]
    public bool debugMode = true;
    public int leftCount = 0;
    public int rightCount = 0;
    public int remainingTrials = 0;

    // Events
    public event Action<int> OnTrialStarted;
    public event Action<bool> OnStimulusPresented;
    public event Action<bool, bool> OnChoiceMade;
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
            Debug.LogError("[Trial] totalTrials must be > 0");
            return;
        }

        // Calculate exact session totals
        int totalLeft = Mathf.RoundToInt(totalTrials * probWhiteOnLeft);
        int totalRight = totalTrials - totalLeft;

        var trials = new List<bool>(totalTrials);
        int leftRemaining = totalLeft;
        int rightRemaining = totalRight;

        // Generate trials block by block
        int blockNumber = 0;
        while (leftRemaining + rightRemaining > 0)
        {
            blockNumber++;
            int thisBlockSize = Mathf.Min(blockSize, leftRemaining + rightRemaining);

            // Calculate left/right for this block
            int leftInBlock = Mathf.RoundToInt(thisBlockSize * probWhiteOnLeft);
            leftInBlock = Mathf.Min(leftInBlock, leftRemaining);
            int rightInBlock = thisBlockSize - leftInBlock;

            if (rightInBlock > rightRemaining)
            {
                rightInBlock = rightRemaining;
                leftInBlock = thisBlockSize - rightInBlock;
            }

            // Build this block
            var block = new List<bool>(thisBlockSize);
            for (int i = 0; i < leftInBlock; i++) block.Add(true);
            for (int i = 0; i < rightInBlock; i++) block.Add(false);

            // Shuffle this block
            ShuffleInPlace(block);

            // Add to full trial list
            trials.AddRange(block);

            // Update remaining
            leftRemaining -= leftInBlock;
            rightRemaining -= rightInBlock;

            if (debugMode)
            {
                Debug.Log($"[Trial] Block {blockNumber}: {leftInBlock}L + {rightInBlock}R = {thisBlockSize} trials");
            }
        }

        trialQueue = new Queue<bool>(trials);
        remainingTrials = trialQueue.Count;

        // Count actual totals
        int actualLeft = 0;
        foreach (bool t in trials)
            if (t) actualLeft++;
        int actualRight = trials.Count - actualLeft;

        Debug.Log($"[Trial] Generated {trials.Count} trials in {blockNumber} blocks of ~{blockSize}");
        Debug.Log($"[Trial] Final counts: {actualLeft}L + {actualRight}R (expected {totalLeft}L + {totalRight}R)");
    }

    void ShuffleInPlace(List<bool> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            bool tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }

    public void StartNewTrial()
    {
        if (trialQueue == null || trialQueue.Count == 0)
        {
            Debug.LogWarning("[Trial] No more trials! Session completed.");
            return;
        }

        trialNumber++;
        whiteOnLeft = trialQueue.Dequeue();
        remainingTrials = trialQueue.Count;

        if (whiteOnLeft) leftCount++;
        else rightCount++;

        currentState = TrialState.WaitingForStart;
        OnTrialStarted?.Invoke(trialNumber);

        if (debugMode)
        {
            float ratio = leftCount / (float)(leftCount + rightCount);
            Debug.Log($"[Trial {trialNumber}] White on {(whiteOnLeft ? "LEFT" : "RIGHT")} | " +
                     $"Running total: {leftCount}L + {rightCount}R (ratio={ratio:F3}) | {remainingTrials} remaining");
        }
    }

    public void EnterStartZone()
    {
        if (currentState != TrialState.WaitingForStart) return;
        startZoneEntryTime = Time.time;
        currentState = TrialState.InStartZone;

        if (debugMode)
            Debug.Log($"[Trial] Entered start zone at t={Time.time:F2}");
    }

    public void ExitStartZone()
    {
        if (currentState == TrialState.InStartZone)
        {
            currentState = TrialState.WaitingForStart;
            if (debugMode)
                Debug.Log("[Trial] Exited start zone too early");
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
        OnStimulusPresented?.Invoke(whiteOnLeft);

        if (debugMode)
            Debug.Log($"[Trial] Stimulus presented at t={Time.time:F2}");
    }

    public void RegisterChoice(bool choseLeft)
    {
        if (currentState != TrialState.StimulusPresented) return;

        bool correct = (choseLeft && whiteOnLeft) || (!choseLeft && !whiteOnLeft);
        currentState = TrialState.RewardDelivered;
        OnChoiceMade?.Invoke(choseLeft, correct);

        if (debugMode)
            Debug.Log($"[Trial] Choice: {(choseLeft ? "LEFT" : "RIGHT")}, Correct: {correct}");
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
            Debug.Log($"[Trial] Trial {trialNumber} ended");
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
            Debug.Log("[Trial] Reset - New trial sequence generated");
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
    /// Test balance in editor (right-click component -> Test Trial Balance)
    /// </summary>
    [ContextMenu("Test Trial Balance")]
    public void TestTrialBalance()
    {
        GenerateTrials();

        Debug.Log("=== TRIAL BALANCE TEST ===");
        Debug.Log($"Total trials: {totalTrials}");
        Debug.Log($"Block size: {blockSize}");
        Debug.Log($"Probability white on left: {probWhiteOnLeft}");
        Debug.Log($"Check console above for block-by-block breakdown");
        Debug.Log("========================");
    }
}