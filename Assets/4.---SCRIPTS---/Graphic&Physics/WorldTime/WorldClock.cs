using System;
using UnityEngine;

[DefaultExecutionOrder(-1000)]
[DisallowMultipleComponent]
public sealed class WorldClock : MonoBehaviour
{
    [Header("Configuration")]

    [SerializeField]
    private WorldTimeProfile profile;

    [Header("Starting Time")]

    [SerializeField]
    private WorldTimePhase startingPhase = WorldTimePhase.Dawn;

    [SerializeField, Range(0f, 1f)]
    private float startingPhaseProgress;

    [Header("Playback")]

    [SerializeField]
    private bool paused;

    [Tooltip(
        "1 = normal speed. 60 = one gameplay minute per real second. " +
        "Does not change combat, movement or other gameplay timers.")]
    [SerializeField, Min(0f)]
    private float playbackSpeed = 1f;

    private double elapsedSeconds;

    public static WorldClock Instance { get; private set; }

    public event Action<WorldClock> OnTimeChanged;

    public event Action<WorldTimePhase, WorldTimePhase>
        OnPhaseChanged;

    public WorldTimeProfile Profile => profile;
    public bool IsInitialized { get; private set; }
    public bool IsPaused => paused;

    public double ElapsedSeconds => elapsedSeconds;

    public WorldTimePhase CurrentPhase { get; private set; }
    public float PhaseProgress { get; private set; }

    public bool IsNight =>
        CurrentPhase == WorldTimePhase.Night;

    public float CycleProgress =>
        profile != null
            ? (float)(
                (elapsedSeconds % profile.CycleDurationSeconds) /
                profile.CycleDurationSeconds)
            : 0f;

    public long CompletedCycles =>
        profile != null
            ? (long)Math.Floor(
                elapsedSeconds / profile.CycleDurationSeconds)
            : 0L;

    public double HourOfDay
    {
        get
        {
            if (!IsInitialized || profile == null)
                return 0d;

            double duration = profile.CycleDurationSeconds;

            double cycleProgress =
                (elapsedSeconds % duration) / duration;

            return (
                profile.DawnStartHour +
                cycleProgress * 24d
            ) % 24d;
        }
    }

    public int MinuteOfDay =>
        (int)Math.Floor(HourOfDay * 60d);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError(
                "Only one WorldClock may be active.",
                this);

            enabled = false;
            return;
        }

        if (profile == null)
        {
            Debug.LogError(
                "WorldClock requires a World Time Profile.",
                this);

            enabled = false;
            return;
        }

        Instance = this;

        elapsedSeconds =
            profile.GetPhaseStartSeconds(startingPhase) +
            profile.GetPhaseDurationSeconds(startingPhase) *
            Mathf.Clamp01(startingPhaseProgress);

        IsInitialized = true;
        RefreshState();
    }

    private void Update()
    {
        if (!IsInitialized || profile == null || paused)
            return;

        double advance =
            Time.deltaTime * (double)Mathf.Max(0f, playbackSpeed);

        if (advance <= 0d)
            return;

        elapsedSeconds += advance;
        RefreshState();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void SetPaused(bool value)
    {
        paused = value;
    }

    public void SetPlaybackSpeed(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
            return;

        playbackSpeed = Mathf.Max(0f, value);
    }

    public void SetElapsedSeconds(double value)
    {
        if (!IsInitialized ||
            profile == null ||
            double.IsNaN(value) ||
            double.IsInfinity(value))
        {
            return;
        }

        elapsedSeconds = Math.Max(0d, value);
        RefreshState();
    }

    public void SetTimeOfDay(float normalizedTime)
    {
        if (!IsInitialized ||
            profile == null ||
            float.IsNaN(normalizedTime) ||
            float.IsInfinity(normalizedTime))
        {
            return;
        }

        double duration = profile.CycleDurationSeconds;

        double cycleStart =
            Math.Floor(elapsedSeconds / duration) * duration;

        float progress = Mathf.Repeat(normalizedTime, 1f);

        SetElapsedSeconds(
            cycleStart + progress * duration);
    }

    public void JumpToPhase(
        WorldTimePhase phase,
        float phaseProgress = 0.5f)
    {
        if (!IsInitialized || profile == null)
            return;

        double duration = profile.CycleDurationSeconds;

        double cycleStart =
            Math.Floor(elapsedSeconds / duration) * duration;

        SetElapsedSeconds(
            cycleStart +
            profile.GetPhaseStartSeconds(phase) +
            profile.GetPhaseDurationSeconds(phase) *
            Mathf.Clamp01(phaseProgress));
    }

    private void RefreshState()
    {
        WorldTimePhase previousPhase = CurrentPhase;

        CurrentPhase = profile.GetPhase(
            elapsedSeconds,
            out float progress);

        PhaseProgress = progress;

        if (previousPhase != CurrentPhase)
        {
            OnPhaseChanged?.Invoke(
                previousPhase,
                CurrentPhase);
        }

        OnTimeChanged?.Invoke(this);
    }
}
