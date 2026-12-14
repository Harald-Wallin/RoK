#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SpriteVisualAnimator))]
[CanEditMultipleObjects]
public sealed class SpriteVisualAnimatorEditor : Editor
{
    private bool showPosition = true;
    private bool showRotation = true;
    private bool showScale = true;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        using (new EditorGUI.DisabledScope(true))
        {
            EditorGUILayout.PropertyField(
                serializedObject.FindProperty("m_Script"));
        }

        EditorGUILayout.HelpBox(
            "Place on a Visual child object. " +
            "Controls its local position, rotation and scale.",
            MessageType.Info);

        Field("useUnscaledTime", "Use Unscaled Time");
        Field("restoreOnDisable", "Restore On Disable");

        DrawPosition();
        DrawRotation();
        DrawScale();

        serializedObject.ApplyModifiedProperties();

        EditorGUILayout.Space(8);

        using (new EditorGUI.DisabledScope(!Application.isPlaying))
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Restart"))
            {
                foreach (Object selected in targets)
                {
                    ((SpriteVisualAnimator)selected)
                        .RestartAnimation();
                }
            }

            if (GUILayout.Button("Stop & Restore"))
            {
                foreach (Object selected in targets)
                {
                    ((SpriteVisualAnimator)selected)
                        .StopAnimation();
                }
            }
        }
    }

    private void DrawPosition()
    {
        EditorGUILayout.Space(8);

        showPosition = EditorGUILayout.BeginFoldoutHeaderGroup(
            showPosition, "Position");

        if (showPosition)
        {
            SerializedProperty mode =
                Field("positionSettings.motion", "Motion");

            if (mode.hasMultipleDifferentValues ||
                mode.intValue !=
                (int)SpriteVisualAnimator.PositionMotion.None)
            {
                Field(
                    "positionSettings.amplitude",
                    "Amplitude (Local Units)");

                Field(
                    "positionSettings.cyclesPerSecond",
                    "Cycles Per Second");
            }
        }

        EditorGUILayout.EndFoldoutHeaderGroup();
    }

    private void DrawRotation()
    {
        EditorGUILayout.Space(8);

        showRotation = EditorGUILayout.BeginFoldoutHeaderGroup(
            showRotation, "Rotation");

        if (showRotation)
        {
            SerializedProperty mode =
                Field("rotationSettings.motion", "Motion");

            bool mixed = mode.hasMultipleDifferentValues;

            SpriteVisualAnimator.RotationMotion motion =
                (SpriteVisualAnimator.RotationMotion)mode.intValue;

            if (mixed ||
                motion == SpriteVisualAnimator.RotationMotion.Spin ||
                motion == SpriteVisualAnimator.RotationMotion.SpinAndSway)
            {
                Field(
                    "rotationSettings.degreesPerSecond",
                    "Degrees Per Second");
            }

            if (mixed ||
                motion == SpriteVisualAnimator.RotationMotion.Sway ||
                motion == SpriteVisualAnimator.RotationMotion.SpinAndSway)
            {
                Field(
                    "rotationSettings.swayAngle",
                    "Sway Angle");

                Field(
                    "rotationSettings.cyclesPerSecond",
                    "Cycles Per Second");
            }
        }

        EditorGUILayout.EndFoldoutHeaderGroup();
    }

    private void DrawScale()
    {
        EditorGUILayout.Space(8);

        showScale = EditorGUILayout.BeginFoldoutHeaderGroup(
            showScale, "Scale");

        if (showScale)
        {
            SerializedProperty mode =
                Field("scaleSettings.motion", "Motion");

            bool mixed = mode.hasMultipleDifferentValues;

            SpriteVisualAnimator.ScaleMotion motion =
                (SpriteVisualAnimator.ScaleMotion)mode.intValue;

            if (mixed ||
                motion == SpriteVisualAnimator.ScaleMotion.Pulse)
            {
                Field(
                    "scaleSettings.pulsePercent",
                    "Pulse Strength (%)");

                Field(
                    "scaleSettings.cyclesPerSecond",
                    "Cycles Per Second");
            }

            if (mixed ||
                motion == SpriteVisualAnimator.ScaleMotion.Grow)
            {
                Field("scaleSettings.growFrom", "From Multiplier");
                Field("scaleSettings.growTo", "To Multiplier");
            }

            if (mixed ||
                motion == SpriteVisualAnimator.ScaleMotion.Shrink)
            {
                Field("scaleSettings.shrinkFrom", "From Multiplier");
                Field("scaleSettings.shrinkTo", "To Multiplier");
            }

            if (mixed ||
                motion == SpriteVisualAnimator.ScaleMotion.Grow ||
                motion == SpriteVisualAnimator.ScaleMotion.Shrink)
            {
                Field("scaleSettings.duration", "Duration (Seconds)");

                EditorGUILayout.HelpBox(
                    "Plays once and holds the final size. " +
                    "Restart to play again.",
                    MessageType.None);
            }
        }

        EditorGUILayout.EndFoldoutHeaderGroup();
    }

    private SerializedProperty Field(string path, string label)
    {
        SerializedProperty property =
            serializedObject.FindProperty(path);

        EditorGUILayout.PropertyField(
            property,
            new GUIContent(label, property.tooltip),
            true);

        return property;
    }
}

#endif
