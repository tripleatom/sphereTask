using UnityEngine;

[ExecuteInEditMode]
public class FixedCameraRig : MonoBehaviour
{
    [Header("Camera References")]
    public Camera camFront, camRight, camBack, camLeft;

    [Header("Camera Position Settings")]
    public float cameraYPosition = 0f;
    public float cameraDistance = 2f;

    [Header("Camera Settings")]
    public float fieldOfView = 90f;
    public float nearClipPlane = 0.01f;
    public float farClipPlane = 100f;

    [Header("Render Settings")]
    public bool useRenderTextures = true;
    public int renderTextureSize = 1024;

    private RenderTexture rtFront, rtRight, rtBack, rtLeft;

    // Yaw offsets so they look in 4 directions
    const float yawF = 0f;
    const float yawR = 90f;
    const float yawB = 180f;
    const float yawL = 270f;

    void Start()
    {
        ConfigureCameras();
        if (Application.isPlaying && useRenderTextures)
            SetupRenderTextures();
    }

    void OnValidate() => ConfigureCameras();

    void ConfigureCameras()
    {
        // make them children so localPosition is relative to rig
        AttachAndPosition(camFront, new Vector3(0, cameraYPosition, -cameraDistance), yawF, "Camera_Front");
        AttachAndPosition(camRight, new Vector3(-cameraDistance, cameraYPosition, 0), yawR, "Camera_Right");
        AttachAndPosition(camBack, new Vector3(0, cameraYPosition, cameraDistance), yawB, "Camera_Back");
        AttachAndPosition(camLeft, new Vector3(cameraDistance, cameraYPosition, 0), yawL, "Camera_Left");
    }

    void AttachAndPosition(Camera cam, Vector3 localPos, float yaw, string name)
    {
        if (cam == null) return;

        // parent under this rig (keeps world pos/rot till we reset below)
        cam.transform.SetParent(transform, false);

        // now set **local** position & rotation
        cam.transform.localPosition = localPos;
        cam.transform.localEulerAngles = new Vector3(0, yaw, 0);

        // camera settings
        cam.fieldOfView = fieldOfView;
        cam.nearClipPlane = nearClipPlane;
        cam.farClipPlane = farClipPlane;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.gameObject.name = name;
    }

    void SetupRenderTextures()
    {
        rtFront = CreateRT("RT_Front");
        rtRight = CreateRT("RT_Right");
        rtBack = CreateRT("RT_Back");
        rtLeft = CreateRT("RT_Left");

        if (camFront) camFront.targetTexture = rtFront;
        if (camRight) camRight.targetTexture = rtRight;
        if (camBack) camBack.targetTexture = rtBack;
        if (camLeft) camLeft.targetTexture = rtLeft;
    }

    RenderTexture CreateRT(string name)
    {
        var rt = new RenderTexture(renderTextureSize, renderTextureSize, 24)
        {
            name = name,
            format = RenderTextureFormat.ARGB32,
            filterMode = FilterMode.Bilinear
        };
        return rt;
    }

    void OnDestroy()
    {
        // detach & destroy RTs
        if (camFront) camFront.targetTexture = null;
        if (camRight) camRight.targetTexture = null;
        if (camBack) camBack.targetTexture = null;
        if (camLeft) camLeft.targetTexture = null;

        ReleaseRT(rtFront);
        ReleaseRT(rtRight);
        ReleaseRT(rtBack);
        ReleaseRT(rtLeft);
    }

    void ReleaseRT(RenderTexture rt)
    {
        if (rt == null) return;
        rt.Release();
        DestroyImmediate(rt);
    }

    void OnDrawGizmos()
    {
        // show the rig’s center
        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(transform.position, 0.1f);
    }
}
