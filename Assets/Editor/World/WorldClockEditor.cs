#if UNITY_EDITOR

using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WorldClock))]
public sealed class WorldClockEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        WorldClock clock = (WorldClock)target;

        if (!Application.isPlaying || !clock.IsInitialized)
            return;

        EditorGUILayout.Space(12);

        EditorGUILayout.LabelField(
            "Live World Time",
            EditorStyles.boldLabel);

        EditorGUILayout.LabelField(
            "Cycle",
            (clock.CompletedCycles + 1L).ToString());

        EditorGUILayout.LabelField(
            "Phase",
            clock.CurrentPhase.ToString());

        EditorGUILayout.LabelField(
            "Phase Progress",
            $"{clock.PhaseProgress:P0}");

        EditorGUI.BeginChangeCheck();

        float time = EditorGUILayout.Slider(
            "Time Of Day",
            clock.CycleProgress,
            0f,
            1f);

        if (EditorGUI.EndChangeCheck())
            clock.SetTimeOfDay(time);

        using (new EditorGUILayout.HorizontalScope())
        {
            DrawPhaseButton(clock, WorldTimePhase.Dawn);
            DrawPhaseButton(clock, WorldTimePhase.Day);
            DrawPhaseButton(clock, WorldTimePhase.Dusk);
            DrawPhaseButton(clock, WorldTimePhase.Night);
        }

        EditorGUILayout.HelpBox(
            "The buttons jump to the middle of each phase. " +
            "Enable Paused to inspect a fixed time.",
            MessageType.Info);
    }

    public override bool RequiresConstantRepaint()
    {
        return Application.isPlaying;
    }

    private static void DrawPhaseButton(
        WorldClock clock,
        WorldTimePhase phase)
    {
        if (GUILayout.Button(phase.ToString()))
            clock.JumpToPhase(phase);
    }
}

#endif
