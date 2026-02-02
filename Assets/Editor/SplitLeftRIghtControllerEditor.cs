using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SplitLeftRightController))]
public class SplitLeftRightControllerEditor : Editor
{
    private GUIStyle headingStyle;

    public override bool RequiresConstantRepaint()
        => Application.isPlaying;

    public override void OnInspectorGUI()
    {
        if (headingStyle == null)
            headingStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 12 };

        DrawDefaultInspector();

        var ctrl = (SplitLeftRightController)target;
        EditorGUILayout.Space();
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        EditorGUILayout.LabelField("Runtime Info", headingStyle);

        GUI.color = Application.isPlaying ? Color.green : Color.gray;
        EditorGUILayout.LabelField("Head Yaw (°)",
                                   ctrl.headYawDeg.ToString("F1"),
                                   EditorStyles.boldLabel);
        GUI.color = Color.white;

        if (Application.isPlaying)
        {
            float splitAngle = ctrl.headYawDeg - 90f;
            EditorGUILayout.LabelField("Split Direction (°)",
                                       splitAngle.ToString("F1") + " (right of heading)");
        }

        EditorGUILayout.EndVertical();

        if (GUILayout.Button("Update Material"))
            ctrl.UpdateMaterial();
    }
}
