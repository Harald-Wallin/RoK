using System;
using UnityEngine;

public enum WorldTimePhase
{
    Dawn,
    Day,
    Dusk,
    Night
}

[Serializable]
public struct WorldLightKey
{
    [SerializeField, ColorUsage(false)]
    private Color color;

    [SerializeField, Min(0f)]
    private float intensity;

    public Color Color => color;
    public float Intensity => Mathf.Max(0f, intensity);

    public WorldLightKey(Color color, float intensity)
    {
        this.color = color;
        this.intensity = Mathf.Max(0f, intensity);
    }

    public static WorldLightKey Lerp(
        WorldLightKey from,
        WorldLightKey to,
        float progress)
    {
        float blend = Mathf.SmoothStep(
            0f,
            1f,
            Mathf.Clamp01(progress));

        return new WorldLightKey(
            Color.Lerp(from.Color, to.Color, blend),
            Mathf.Lerp(from.Intensity, to.Intensity, blend));
    }
}

[CreateAssetMenu(
    fileName = "World Time Profile",
    menuName = "RöK/World/World Time Profile")]
public sealed class WorldTimeProfile : ScriptableObject
{
    [Header("Phase Durations - Real Gameplay Minutes")]

    [SerializeField, Min(0.1f)]
    private float dawnMinutes = 12f;

    [SerializeField, Min(0.1f)]
    private float dayMinutes = 30f;

    [SerializeField, Min(0.1f)]
    private float duskMinutes = 12f;

    [SerializeField, Min(0.1f)]
    private float nightMinutes = 30f;

    [Header("Displayed Clock")]

    [Tooltip(
    "The displayed hour when dawn begins. " +
    "5 means that each cycle starts at 05:00.")]
    [SerializeField, Range(0f, 24f)]
    private float dawnStartHour = 5f;

    [Header("Lighting")]

    [SerializeField]
    private WorldLightKey nightLight = new(
        new Color(0.65f, 0.73f, 1f),
        0.4f);

    [Tooltip(
        "Lighting halfway through dawn. " +
        "Dawn starts with Night Light and ends with Day Light.")]
    [SerializeField]
    private WorldLightKey dawnLight = new(
        new Color(1f, 0.78f, 0.68f),
        0.7f);

    [SerializeField]
    private WorldLightKey dayLight = new(
        Color.white,
        1f);

    [Tooltip(
        "Lighting halfway through dusk. " +
        "Dusk starts with Day Light and ends with Night Light.")]
    [SerializeField]
    private WorldLightKey duskLight = new(
        new Color(1f, 0.65f, 0.48f),
        0.65f);

    public float DawnStartHour =>
    Mathf.Repeat(dawnStartHour, 24f);

    public double CycleDurationSeconds =>
        GetPhaseDurationSeconds(WorldTimePhase.Dawn) +
        GetPhaseDurationSeconds(WorldTimePhase.Day) +
        GetPhaseDurationSeconds(WorldTimePhase.Dusk) +
        GetPhaseDurationSeconds(WorldTimePhase.Night);

    public double GetPhaseDurationSeconds(WorldTimePhase phase)
    {
        float minutes = phase switch
        {
            WorldTimePhase.Dawn => dawnMinutes,
            WorldTimePhase.Day => dayMinutes,
            WorldTimePhase.Dusk => duskMinutes,
            WorldTimePhase.Night => nightMinutes,

            _ => throw new ArgumentOutOfRangeException(nameof(phase))
        };

        return Mathf.Max(0.1f, minutes) * 60d;
    }

    public double GetPhaseStartSeconds(WorldTimePhase phase)
    {
        if (!Enum.IsDefined(typeof(WorldTimePhase), phase))
            throw new ArgumentOutOfRangeException(nameof(phase));

        double seconds = 0d;

        for (int index = 0; index < (int)phase; index++)
        {
            seconds += GetPhaseDurationSeconds(
                (WorldTimePhase)index);
        }

        return seconds;
    }

    public WorldTimePhase GetPhase(
        double elapsedSeconds,
        out float phaseProgress)
    {
        double remaining =
            elapsedSeconds % CycleDurationSeconds;

        if (remaining < 0d)
            remaining += CycleDurationSeconds;

        for (int index = 0; index < 4; index++)
        {
            WorldTimePhase phase = (WorldTimePhase)index;
            double duration = GetPhaseDurationSeconds(phase);

            if (remaining < duration || index == 3)
            {
                phaseProgress = Mathf.Clamp01(
                    (float)(remaining / duration));

                return phase;
            }

            remaining -= duration;
        }

        phaseProgress = 0f;
        return WorldTimePhase.Dawn;
    }

    public WorldLightKey EvaluateLight(
        WorldTimePhase phase,
        float phaseProgress)
    {
        float progress = Mathf.Clamp01(phaseProgress);

        return phase switch
        {
            WorldTimePhase.Dawn =>
                EvaluateTransition(
                    nightLight, dawnLight, dayLight, progress),

            WorldTimePhase.Day => dayLight,

            WorldTimePhase.Dusk =>
                EvaluateTransition(
                    dayLight, duskLight, nightLight, progress),

            WorldTimePhase.Night => nightLight,

            _ => dayLight
        };
    }

    private static WorldLightKey EvaluateTransition(
        WorldLightKey start,
        WorldLightKey middle,
        WorldLightKey end,
        float progress)
    {
        return progress < 0.5f
            ? WorldLightKey.Lerp(start, middle, progress * 2f)
            : WorldLightKey.Lerp(
                middle, end, (progress - 0.5f) * 2f);
    }
}