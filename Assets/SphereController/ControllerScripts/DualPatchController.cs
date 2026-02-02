using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
[RequireComponent(typeof(Renderer))]
public class DualPatchController : MonoBehaviour
{
    [Header("Left Patch")]
    public float leftMinAzDeg = -180f;
    public float leftMaxAzDeg = -90f;
    public float leftMinAltDeg = -5f;
    public float leftMaxAltDeg = 90f;
    public Color leftPatchColor = Color.red;

    [Header("Right Patch")]
    public float rightMinAzDeg = 90f;
    public float rightMaxAzDeg = 180f;
    public float rightMinAltDeg = -5f;
    public float rightMaxAltDeg = 90f;
    public Color rightPatchColor = Color.blue;

    [Header("Background")]
    public Color backgroundColor = new(0.5f, 0.5f, 0.5f, 1f);

    private Material mat;
    private Renderer ren;
    private int lastChangeFrame = -1;

    void Awake()
    {
        ren = GetComponent<Renderer>();
        InitializeMaterial();
        ApplyParams();
    }

    void Update()
    {
        // Only check for changes once per frame
        if (Time.frameCount != lastChangeFrame)
        {
            lastChangeFrame = Time.frameCount;
            ApplyParams();
        }
    }

    void OnValidate()
    {
        ValidateRanges();
        if (ren && ren.sharedMaterial)
        {
            InitializeMaterial();
            ApplyParams();
        }
    }

    private void InitializeMaterial()
    {
        if (!ren) ren = GetComponent<Renderer>();

        mat = Application.isPlaying ?
              new Material(ren.material) :
              ren.sharedMaterial;

        if (Application.isPlaying && mat)
        {
            ren.material = mat;
        }

        if (!mat)
        {
            Debug.LogError($"No material on {gameObject.name}! Needs HemisphereDualPatch shader.");
        }
    }

    private void ValidateRanges()
    {
        // Clamp to valid ranges
        leftMinAltDeg = Mathf.Clamp(leftMinAltDeg, -90f, 90f);
        leftMaxAltDeg = Mathf.Clamp(leftMaxAltDeg, -90f, 90f);
        rightMinAltDeg = Mathf.Clamp(rightMinAltDeg, -90f, 90f);
        rightMaxAltDeg = Mathf.Clamp(rightMaxAltDeg, -90f, 90f);

        leftMinAzDeg = Mathf.Clamp(leftMinAzDeg, -180f, 180f);
        leftMaxAzDeg = Mathf.Clamp(leftMaxAzDeg, -180f, 180f);
        rightMinAzDeg = Mathf.Clamp(rightMinAzDeg, -180f, 180f);
        rightMaxAzDeg = Mathf.Clamp(rightMaxAzDeg, -180f, 180f);

        // Only enforce min < max for altitude (no wrapping for altitude)
        if (leftMinAltDeg >= leftMaxAltDeg) leftMaxAltDeg = leftMinAltDeg + 1f;
        if (rightMinAltDeg >= rightMaxAltDeg) rightMaxAltDeg = rightMinAltDeg + 1f;

        // Don't enforce min < max for azimuth - allow wrapping
    }

    public void ApplyParams()
    {
        if (!mat) return;

        ValidateRanges();

        // Left patch
        mat.SetFloat("_LeftMinAzDeg", leftMinAzDeg);
        mat.SetFloat("_LeftMaxAzDeg", leftMaxAzDeg);
        mat.SetFloat("_LeftMinAltDeg", leftMinAltDeg);
        mat.SetFloat("_LeftMaxAltDeg", leftMaxAltDeg);
        mat.SetColor("_LeftColor", leftPatchColor);

        // Right patch
        mat.SetFloat("_RightMinAzDeg", rightMinAzDeg);
        mat.SetFloat("_RightMaxAzDeg", rightMaxAzDeg);
        mat.SetFloat("_RightMinAltDeg", rightMinAltDeg);
        mat.SetFloat("_RightMaxAltDeg", rightMaxAltDeg);
        mat.SetColor("_RightColor", rightPatchColor);

        // Background
        mat.SetColor("_BaseGray", backgroundColor);

#if UNITY_EDITOR
        if (!Application.isPlaying && mat)
        {
            EditorUtility.SetDirty(mat);
        }
#endif
    }

    // ========== Public API ==========

    public void SetLeftPatch(float minAz, float maxAz, float minAlt, float maxAlt, Color color)
    {
        leftMinAzDeg = minAz;
        leftMaxAzDeg = maxAz;
        leftMinAltDeg = minAlt;
        leftMaxAltDeg = maxAlt;
        leftPatchColor = color;
        ApplyParams();
    }

    public void SetRightPatch(float minAz, float maxAz, float minAlt, float maxAlt, Color color)
    {
        rightMinAzDeg = minAz;
        rightMaxAzDeg = maxAz;
        rightMinAltDeg = minAlt;
        rightMaxAltDeg = maxAlt;
        rightPatchColor = color;
        ApplyParams();
    }

    public void SetLeftColor(Color color) { leftPatchColor = color; ApplyParams(); }
    public void SetRightColor(Color color) { rightPatchColor = color; ApplyParams(); }
    public void SetBothColors(Color color) { leftPatchColor = rightPatchColor = color; ApplyParams(); }
    public void SetBackground(Color color) { backgroundColor = color; ApplyParams(); }

    void OnDestroy()
    {
        if (mat && Application.isPlaying) Destroy(mat);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (!Application.isPlaying) return;

        Vector3 center = transform.position;
        float radius = transform.localScale.x * 0.5f;

        // Sphere outline
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(center, radius);

        // Direction indicators
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(center, transform.forward * 2f);

        Gizmos.color = leftPatchColor;
        Gizmos.DrawRay(center, -transform.right * 1.5f);

        Gizmos.color = rightPatchColor;
        Gizmos.DrawRay(center, transform.right * 1.5f);

        // Info label
        var overrideComp = GetComponent<GlobalColorOverride>();
        string info = (overrideComp != null && overrideComp.useGlobalOverride) ?
                     $"OVERRIDE: {overrideComp.globalOverrideColor}" :
                     "Dual Patch Mode";

        UnityEditor.Handles.Label(center + Vector3.up * 2.5f,
            $"{info}\n" +
            $"L: Az[{leftMinAzDeg:F0},{leftMaxAzDeg:F0}] Alt[{leftMinAltDeg:F0},{leftMaxAltDeg:F0}]\n" +
            $"R: Az[{rightMinAzDeg:F0},{rightMaxAzDeg:F0}] Alt[{rightMinAltDeg:F0},{rightMaxAltDeg:F0}]");
    }
#endif
}