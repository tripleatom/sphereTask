using UnityEngine;

/// <summary>
/// Processes and filters animal pose data from DLC
/// </summary>
public class AnimalPoseProcessor : MonoBehaviour
{
    [Header("Coordinate Mapping")]
    [Tooltip("DLC cropped image bounds: [min_x, max_x, min_z, max_z]")]
    public Vector4 croppedImageBounds = new Vector4(0f, 530f, 0f, 510f);
    [Tooltip("Unity arena bounds: [min_x, max_x, min_z, max_z]")]
    public Vector4 unityArenaBounds = new Vector4(5f, -5f, -5f, 5f);

    [Header("Filtering Settings")]
    public bool enablePositionFiltering = true;
    public bool enableHeadingFiltering = true;

    [Space]
    [Range(0.1f, 5f)]
    public float positionMinCutoff = 0.5f;
    [Range(0f, 1f)]
    public float positionBeta = 0.05f;
    [Range(0.1f, 5f)]
    public float positionDCutoff = 0.5f;

    [Space]
    [Range(0.1f, 5f)]
    public float headingMinCutoff = 0.3f;
    [Range(0f, 1f)]
    public float headingBeta = 0.02f;
    [Range(0.1f, 5f)]
    public float headingDCutoff = 0.3f;

    // Processed data
    public ProcessedAnimalData CurrentData { get; private set; }

    // Filters
    private OneEuroFilterVector2 positionFilter;
    private OneEuroFilter headingCosFilter;
    private OneEuroFilter headingSinFilter;
    private OneEuroFilter headAngleFilter;

    // Events
    public System.Action<ProcessedAnimalData> OnDataProcessed;

    void Awake()
    {
        InitializeFilters();
        CurrentData = new ProcessedAnimalData();
    }

    void InitializeFilters()
    {
        positionFilter = new OneEuroFilterVector2(positionMinCutoff, positionBeta, positionDCutoff);
        headingCosFilter = new OneEuroFilter(headingMinCutoff, headingBeta, headingDCutoff);
        headingSinFilter = new OneEuroFilter(headingMinCutoff, headingBeta, headingDCutoff);
        headAngleFilter = new OneEuroFilter(headingMinCutoff, headingBeta, headingDCutoff);
    }

    public void ProcessDLCData(DLCData rawData)
    {
        // Convert DLC coordinates to Unity space
        Vector3 unityPosition = ConvertDLCToUnityPosition(rawData.centerX, rawData.centerY);

        //Debug.Log($"DLC→Unity: ({rawData.centerX:F1},{rawData.centerY:F1}) → ({unityPosition.x:F2},{unityPosition.z:F2})");

        // Apply filtering
        Vector3 filteredPosition = ApplyPositionFiltering(rawData.timestamp, unityPosition);
        float filteredHeading = ApplyHeadingFiltering(rawData.timestamp, rawData.heading);
        float filteredHeadAngle = ApplyHeadAngleFiltering(rawData.timestamp, rawData.headAngle);

        // Update current data
        CurrentData = new ProcessedAnimalData
        {
            rawPosition = unityPosition,
            filteredPosition = filteredPosition,
            rawHeading = rawData.heading,
            filteredHeading = filteredHeading,
            rawHeadAngle = rawData.headAngle,
            filteredHeadAngle = filteredHeadAngle,
            headRotation = ConvertHeadingToUnityRotation(filteredHeading),
            timestamp = rawData.timestamp
        };

        //Debug.Log($"Processed: Pos=({filteredPosition.x:F2},{filteredPosition.z:F2}), Head={filteredHeading:F1}°");

        OnDataProcessed?.Invoke(CurrentData);
    }

    Vector3 ConvertDLCToUnityPosition(float dlcX, float dlcY)
    {
        float unityX = Mathf.Lerp(
            unityArenaBounds.x, // min_x
            unityArenaBounds.y, // max_x
            Mathf.InverseLerp(croppedImageBounds.x, croppedImageBounds.y, dlcX)
        );

        float unityZ = Mathf.Lerp(
            unityArenaBounds.z, // min_z
            unityArenaBounds.w, // max_z
            Mathf.InverseLerp(croppedImageBounds.z, croppedImageBounds.w, dlcY)
        );

        return new Vector3(unityX, 0f, unityZ);
    }

    Vector3 ApplyPositionFiltering(float timestamp, Vector3 position)
    {
        if (!enablePositionFiltering)
            return position;

        Vector2 pos2D = new Vector2(position.x, position.z);
        Vector2 filteredPos2D = positionFilter.Filter(timestamp, pos2D);
        return new Vector3(filteredPos2D.x, position.y, filteredPos2D.y);
    }

    float ApplyHeadingFiltering(float timestamp, float heading)
    {
        if (!enableHeadingFiltering)
            return heading;

        // Convert to complex representation for proper angle filtering
        float rad = heading * Mathf.Deg2Rad;
        float cosVal = Mathf.Cos(rad);
        float sinVal = Mathf.Sin(rad);

        float filteredCos = headingCosFilter.Filter(timestamp, cosVal);
        float filteredSin = headingSinFilter.Filter(timestamp, sinVal);

        float filteredAngle = Mathf.Atan2(filteredSin, filteredCos) * Mathf.Rad2Deg;
        if (filteredAngle < 0f) filteredAngle += 360f;

        return filteredAngle;
    }

    float ApplyHeadAngleFiltering(float timestamp, float headAngle)
    {
        if (!enableHeadingFiltering)
            return headAngle;

        return headAngleFilter.Filter(timestamp, headAngle);
    }

    Quaternion ConvertHeadingToUnityRotation(float headingDegrees)
    {
        float unityYaw = headingDegrees - 90f;
        return Quaternion.Euler(0f, unityYaw, 0f);
    }

    public void ResetFilters()
    {
        positionFilter?.Reset();
        headingCosFilter?.Reset();
        headingSinFilter?.Reset();
        headAngleFilter?.Reset();
    }

    public void UpdateFilterParameters()
    {
        positionFilter?.UpdateParameters(positionMinCutoff, positionBeta, positionDCutoff);

        if (headingCosFilter != null)
        {
            headingCosFilter.minCutoff = headingMinCutoff;
            headingCosFilter.beta = headingBeta;
            headingCosFilter.dCutoff = headingDCutoff;
        }

        if (headingSinFilter != null)
        {
            headingSinFilter.minCutoff = headingMinCutoff;
            headingSinFilter.beta = headingBeta;
            headingSinFilter.dCutoff = headingDCutoff;
        }

        if (headAngleFilter != null)
        {
            headAngleFilter.minCutoff = headingMinCutoff;
            headAngleFilter.beta = headingBeta;
            headAngleFilter.dCutoff = headingDCutoff;
        }
    }

    // GUI for coordinate mapping
    public void DrawCoordinateMappingGUI(Rect area)
    {
        GUILayout.BeginArea(area, "Coordinate Mapping", GUI.skin.window);

        GUILayout.Label("DLC Image Bounds:");
        GUILayout.BeginHorizontal();
        GUILayout.Label("X:", GUILayout.Width(15));
        string cropMinX = GUILayout.TextField(croppedImageBounds.x.ToString("F0"), GUILayout.Width(40));
        GUILayout.Label("-", GUILayout.Width(10));
        string cropMaxX = GUILayout.TextField(croppedImageBounds.y.ToString("F0"), GUILayout.Width(40));
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label("Z:", GUILayout.Width(15));
        string cropMinZ = GUILayout.TextField(croppedImageBounds.z.ToString("F0"), GUILayout.Width(40));
        GUILayout.Label("-", GUILayout.Width(10));
        string cropMaxZ = GUILayout.TextField(croppedImageBounds.w.ToString("F0"), GUILayout.Width(40));
        GUILayout.EndHorizontal();

        GUILayout.Space(5);
        GUILayout.Label("Unity Arena Bounds:");
        GUILayout.BeginHorizontal();
        GUILayout.Label("X:", GUILayout.Width(15));
        string arenaMinX = GUILayout.TextField(unityArenaBounds.x.ToString("F1"), GUILayout.Width(40));
        GUILayout.Label("-", GUILayout.Width(10));
        string arenaMaxX = GUILayout.TextField(unityArenaBounds.y.ToString("F1"), GUILayout.Width(40));
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label("Z:", GUILayout.Width(15));
        string arenaMinZ = GUILayout.TextField(unityArenaBounds.z.ToString("F1"), GUILayout.Width(40));
        GUILayout.Label("-", GUILayout.Width(10));
        string arenaMaxZ = GUILayout.TextField(unityArenaBounds.w.ToString("F1"), GUILayout.Width(40));
        GUILayout.EndHorizontal();

        // Parse input values
        if (float.TryParse(cropMinX, out float newCropMinX)) croppedImageBounds.x = newCropMinX;
        if (float.TryParse(cropMaxX, out float newCropMaxX)) croppedImageBounds.y = newCropMaxX;
        if (float.TryParse(cropMinZ, out float newCropMinZ)) croppedImageBounds.z = newCropMinZ;
        if (float.TryParse(cropMaxZ, out float newCropMaxZ)) croppedImageBounds.w = newCropMaxZ;

        if (float.TryParse(arenaMinX, out float newArenaMinX)) unityArenaBounds.x = newArenaMinX;
        if (float.TryParse(arenaMaxX, out float newArenaMaxX)) unityArenaBounds.y = newArenaMaxX;
        if (float.TryParse(arenaMinZ, out float newArenaMinZ)) unityArenaBounds.z = newArenaMinZ;
        if (float.TryParse(arenaMaxZ, out float newArenaMaxZ)) unityArenaBounds.w = newArenaMaxZ;

        GUILayout.EndArea();
    }
}

/// <summary>
/// Processed animal data with both raw and filtered values
/// </summary>
[System.Serializable]
public struct ProcessedAnimalData
{
    public Vector3 rawPosition;
    public Vector3 filteredPosition;
    public float rawHeading;
    public float filteredHeading;
    public float rawHeadAngle;
    public float filteredHeadAngle;
    public Quaternion headRotation;
    public float timestamp;
}