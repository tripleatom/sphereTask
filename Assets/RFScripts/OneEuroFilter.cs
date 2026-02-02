using UnityEngine;
using System;

[System.Serializable]
public class OneEuroFilter
{
    [Header("Filter Parameters")]
    [Tooltip("Minimum cutoff frequency (Hz) - lower values = more smoothing")]
    public float minCutoff = 1.0f;

    [Tooltip("Beta coefficient - higher values = more responsive to speed changes")]
    public float beta = 0.0f;

    [Tooltip("Cutoff frequency for derivative smoothing")]
    public float dCutoff = 1.0f;

    // Internal state
    private float xPrev;
    private float dxPrev;
    private float tPrev;
    private bool initialized = false;

    public OneEuroFilter(float minCutoff = 1.0f, float beta = 0.0f, float dCutoff = 1.0f)
    {
        this.minCutoff = minCutoff;
        this.beta = beta;
        this.dCutoff = dCutoff;
        this.initialized = false;
    }

    /// <summary>
    /// Initialize or reset the filter with first value
    /// </summary>
    public void Initialize(float t0, float x0, float dx0 = 0f)
    {
        xPrev = x0;
        dxPrev = dx0;
        tPrev = t0;
        initialized = true;
    }

    /// <summary>
    /// Calculate smoothing factor
    /// </summary>
    private static float SmoothingFactor(float tE, float cutoff)
    {
        float r = 2f * Mathf.PI * cutoff * tE;
        return r / (r + 1f);
    }

    /// <summary>
    /// Apply exponential smoothing
    /// </summary>
    private static float ExponentialSmoothing(float alpha, float x, float xPrev)
    {
        return alpha * x + (1f - alpha) * xPrev;
    }

    /// <summary>
    /// Filter a new value
    /// </summary>
    public float Filter(float t, float x)
    {
        // Initialize on first call
        if (!initialized)
        {
            Initialize(t, x);
            return x;
        }

        float tE = t - tPrev;

        // Avoid division by zero for very small time differences
        if (tE <= 0f)
        {
            return xPrev;
        }

        // Calculate velocity and smooth it
        float aD = SmoothingFactor(tE, dCutoff);
        float dx = (x - xPrev) / tE;
        float dxHat = ExponentialSmoothing(aD, dx, dxPrev);

        // Adaptive cutoff based on velocity
        float cutoff = minCutoff + beta * Mathf.Abs(dxHat);
        float a = SmoothingFactor(tE, cutoff);
        float xHat = ExponentialSmoothing(a, x, xPrev);

        // Update state
        xPrev = xHat;
        dxPrev = dxHat;
        tPrev = t;

        return xHat;
    }

    /// <summary>
    /// Reset the filter state
    /// </summary>
    public void Reset()
    {
        initialized = false;
    }
}

/// <summary>
/// 2D Vector version of One Euro Filter
/// </summary>
[System.Serializable]
public class OneEuroFilterVector2
{
    [Header("Filter Parameters")]
    public float minCutoff = 1.0f;
    public float beta = 0.0f;
    public float dCutoff = 1.0f;

    private OneEuroFilter filterX;
    private OneEuroFilter filterY;

    public OneEuroFilterVector2(float minCutoff = 1.0f, float beta = 0.0f, float dCutoff = 1.0f)
    {
        this.minCutoff = minCutoff;
        this.beta = beta;
        this.dCutoff = dCutoff;

        filterX = new OneEuroFilter(minCutoff, beta, dCutoff);
        filterY = new OneEuroFilter(minCutoff, beta, dCutoff);
    }

    public void Initialize(float t0, Vector2 x0, Vector2 dx0 = default(Vector2))
    {
        filterX.Initialize(t0, x0.x, dx0.x);
        filterY.Initialize(t0, x0.y, dx0.y);
    }

    public Vector2 Filter(float t, Vector2 x)
    {
        return new Vector2(
            filterX.Filter(t, x.x),
            filterY.Filter(t, x.y)
        );
    }

    public void Reset()
    {
        filterX.Reset();
        filterY.Reset();
    }

    public void UpdateParameters(float newMinCutoff, float newBeta, float newDCutoff)
    {
        minCutoff = newMinCutoff;
        beta = newBeta;
        dCutoff = newDCutoff;

        filterX.minCutoff = newMinCutoff;
        filterX.beta = newBeta;
        filterX.dCutoff = newDCutoff;

        filterY.minCutoff = newMinCutoff;
        filterY.beta = newBeta;
        filterY.dCutoff = newDCutoff;
    }
}