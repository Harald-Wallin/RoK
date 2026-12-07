using UnityEngine;

public static class WorldTimePresentation
{
    public const int PartsPerPhase = 3;

    private static readonly string[,] SubPhaseNames =
    {
        { "First Light", "Daybreak", "Early Morning" },
        { "Morning", "Midday", "Afternoon" },
        { "Evenfall", "Gloaming", "Nightfall" },
        { "Owl Hour", "Midnight", "Dewfall" }
    };

    private static readonly string[] PartNames =
    {
        "Early",
        "Mid",
        "Late"
    };

    public static int GetPartIndex(float phaseProgress)
    {
        return Mathf.Clamp(
            Mathf.FloorToInt(
                Mathf.Clamp01(phaseProgress) * PartsPerPhase),
            0,
            PartsPerPhase - 1);
    }

    public static string GetTitle(
        WorldTimePhase phase,
        int partIndex)
    {
        int phaseIndex = (int)phase;

        if (phaseIndex < 0 ||
            phaseIndex >= SubPhaseNames.GetLength(0))
        {
            return phase.ToString();
        }

        return SubPhaseNames[
            phaseIndex,
            Mathf.Clamp(partIndex, 0, PartsPerPhase - 1)];
    }

    public static string GetSubtitle(
        WorldTimePhase phase,
        int partIndex)
    {
        string part = PartNames[
            Mathf.Clamp(partIndex, 0, PartsPerPhase - 1)];

        return $"{phase} · {part}";
    }
}
