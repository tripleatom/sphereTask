using UnityEngine;

public class SphereStabilizer : MonoBehaviour
{
    [Header("Head Tracking")]
    [Tooltip("Enable/disable head tracking")]
    public bool followAnimalHead = true;

    [Tooltip("Offset applied in head-local space")]
    public Vector3 headOffset = Vector3.zero;

    void LateUpdate()
    {
        if (!followAnimalHead) return;

        Vector3 headPos = MouseHeadAgent.HeadPosition;
        Quaternion headRot = MouseHeadAgent.HeadRotation;

        // Check if we have valid tracking data
        if (headPos == Vector3.zero && headRot == Quaternion.identity)
        {
            if (Time.frameCount % 300 == 0)
            {
                Debug.LogWarning("No head tracking data!");
            }
            return;
        }

        // Apply position with offset in head-local space, and rotation
        transform.SetPositionAndRotation(headPos + headRot * headOffset, headRot);
    }
}
