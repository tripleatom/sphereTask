using UnityEngine;

/// <summary>
/// Tracks performance statistics
/// </summary>
public class PerformanceTracker : MonoBehaviour
{
    [Header("Statistics")]
    public int totalTrials = 0;
    public int correctChoices = 0;
    public int incorrectChoices = 0;
    public int leftChoices = 0;
    public int rightChoices = 0;

    [Header("Debug")]
    public bool logPerformance = true;

    public float GetAccuracy()
    {
        int total = correctChoices + incorrectChoices;
        return total > 0 ? (float)correctChoices / total * 100f : 0f;
    }

    public float GetLeftBias()
    {
        int total = leftChoices + rightChoices;
        return total > 0 ? (float)leftChoices / total * 100f : 50f;
    }

    public void RecordChoice(bool choseLeft, bool correct)
    {
        totalTrials++;

        if (choseLeft)
            leftChoices++;
        else
            rightChoices++;

        if (correct)
            correctChoices++;
        else
            incorrectChoices++;

        if (logPerformance)
        {
            Debug.Log($"[Performance] Trial {totalTrials}: " +
                     $"Accuracy={GetAccuracy():F1}% ({correctChoices}/{totalTrials}), " +
                     $"Left Bias={GetLeftBias():F1}% ({leftChoices}/{totalTrials})");
        }
    }

    public void Reset()
    {
        totalTrials = 0;
        correctChoices = 0;
        incorrectChoices = 0;
        leftChoices = 0;
        rightChoices = 0;

        Debug.Log("[Performance] Statistics reset");
    }

    public string GetSummary()
    {
        return $"Trials: {totalTrials}, " +
               $"Correct: {correctChoices}, " +
               $"Incorrect: {incorrectChoices}, " +
               $"Accuracy: {GetAccuracy():F1}%, " +
               $"Left: {leftChoices}, " +
               $"Right: {rightChoices}, " +
               $"Left Bias: {GetLeftBias():F1}%";
    }
}