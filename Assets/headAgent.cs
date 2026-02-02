/// <summary>
/// Static data holder for mouse head position and rotation.
/// Used as a shared data bus across multiple scripts.
/// Values are set by task controllers (GratingTaskController, DiscriminationTask, etc.)
/// </summary>
public static class MouseHeadAgent
{
    public static UnityEngine.Vector3 HeadPosition { get; set; }
    public static UnityEngine.Quaternion HeadRotation { get; set; }
    public static float PhotodiodeValue { get; set; }
}