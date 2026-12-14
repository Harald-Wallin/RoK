using System;
using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("RoK/Visuals/Sprite Visual Animator")]
public sealed class SpriteVisualAnimator : MonoBehaviour
{
    public enum PositionMotion
    {
        None,
        Bob
    }

    public enum RotationMotion
    {
        None,
        Spin,
        Sway,
        SpinAndSway
    }

    public enum ScaleMotion
    {
        None,
        Pulse,
        Grow,
        Shrink
    }

    [Serializable]
    private sealed class PositionSettings
    {
        public PositionMotion motion;

        public Vector2 amplitude = new(0f, 0.05f);

        [Min(0f)]
        public float cyclesPerSecond = 1f;
    }

    [Serializable]
    private sealed class RotationSettings
    {
        public RotationMotion motion;

        public float degreesPerSecond = 120f;

        [Min(0f)]
        public float swayAngle = 10f;

        [Min(0f)]
        public float cyclesPerSecond = 1f;
    }

    [Serializable]
    private sealed class ScaleSettings
    {
        public ScaleMotion motion;

        [Range(0f, 100f)]
        public float pulsePercent = 10f;

        [Min(0f)]
        public float cyclesPerSecond = 2f;

        [Min(0f)]
        public float growFrom = 0.2f;

        [Min(0f)]
        public float growTo = 1f;

        [Min(0f)]
        public float shrinkFrom = 1f;

        [Min(0f)]
        public float shrinkTo;

        [Min(0.01f)]
        public float duration = 0.5f;
    }

    [SerializeField]
    private bool useUnscaledTime;

    [SerializeField]
    private bool restoreOnDisable = true;

    [SerializeField]
    private PositionSettings positionSettings = new();

    [SerializeField]
    private RotationSettings rotationSettings = new();

    [SerializeField]
    private ScaleSettings scaleSettings = new();

    private Vector3 basePosition;
    private Quaternion baseRotation;
    private Vector3 baseScale;

    private float elapsed;
    private bool hasBasePose;
    private bool playing;

    private const float FullCircle = Mathf.PI * 2f;

    private void Awake()
    {
        CaptureBasePose();
    }

    private void OnEnable()
    {
        RestartAnimation();
    }

    private void OnDisable()
    {
        StopAnimation(restoreOnDisable);
    }

    private void LateUpdate()
    {
        if (!playing)
            return;

        elapsed += useUnscaledTime
            ? Time.unscaledDeltaTime
            : Time.deltaTime;

        ApplyPose(elapsed);
    }

    public void RestartAnimation()
    {
        if (!hasBasePose)
            CaptureBasePose();

        elapsed = 0f;
        playing = true;

        ApplyPose(0f);
    }

    public void StopAnimation(bool restorePose = true)
    {
        playing = false;

        if (!restorePose || !hasBasePose)
            return;

        transform.localPosition = basePosition;
        transform.localRotation = baseRotation;
        transform.localScale = baseScale;
    }

    private void CaptureBasePose()
    {
        basePosition = transform.localPosition;
        baseRotation = transform.localRotation;
        baseScale = transform.localScale;

        hasBasePose = true;
    }

    private void ApplyPose(float time)
    {
        transform.localPosition =
            basePosition + EvaluatePosition(time);

        transform.localRotation =
            baseRotation *
            Quaternion.Euler(0f, 0f, EvaluateRotation(time));

        float scale = EvaluateScale(time);

        // Animate sprite width and height, preserving Z scale.
        transform.localScale = new Vector3(
            baseScale.x * scale,
            baseScale.y * scale,
            baseScale.z);
    }

    private Vector3 EvaluatePosition(float time)
    {
        if (positionSettings.motion != PositionMotion.Bob)
            return Vector3.zero;

        float wave = Mathf.Sin(
            time * positionSettings.cyclesPerSecond * FullCircle);

        Vector2 offset = positionSettings.amplitude * wave;

        return new Vector3(offset.x, offset.y, 0f);
    }

    private float EvaluateRotation(float time)
    {
        RotationMotion motion = rotationSettings.motion;
        float angle = 0f;

        if (motion == RotationMotion.Spin ||
            motion == RotationMotion.SpinAndSway)
        {
            angle += time * rotationSettings.degreesPerSecond;
        }

        if (motion == RotationMotion.Sway ||
            motion == RotationMotion.SpinAndSway)
        {
            angle += Mathf.Sin(
                time *
                rotationSettings.cyclesPerSecond *
                FullCircle) *
                rotationSettings.swayAngle;
        }

        return angle;
    }

    private float EvaluateScale(float time)
    {
        switch (scaleSettings.motion)
        {
            case ScaleMotion.Pulse:
                float wave = Mathf.Sin(
                    time *
                    scaleSettings.cyclesPerSecond *
                    FullCircle);

                return 1f +
                    wave * scaleSettings.pulsePercent / 100f;

            case ScaleMotion.Grow:
                return Mathf.Lerp(
                    scaleSettings.growFrom,
                    scaleSettings.growTo,
                    GetScaleProgress(time));

            case ScaleMotion.Shrink:
                return Mathf.Lerp(
                    scaleSettings.shrinkFrom,
                    scaleSettings.shrinkTo,
                    GetScaleProgress(time));

            default:
                return 1f;
        }
    }

    private float GetScaleProgress(float time)
    {
        float progress = Mathf.Clamp01(
            time / Mathf.Max(0.01f, scaleSettings.duration));

        return Mathf.SmoothStep(0f, 1f, progress);
    }

    private void OnValidate()
    {
        positionSettings ??= new PositionSettings();
        rotationSettings ??= new RotationSettings();
        scaleSettings ??= new ScaleSettings();

        positionSettings.cyclesPerSecond =
            Mathf.Max(0f, positionSettings.cyclesPerSecond);

        rotationSettings.cyclesPerSecond =
            Mathf.Max(0f, rotationSettings.cyclesPerSecond);

        rotationSettings.swayAngle =
            Mathf.Max(0f, rotationSettings.swayAngle);

        scaleSettings.pulsePercent =
            Mathf.Clamp(scaleSettings.pulsePercent, 0f, 100f);

        scaleSettings.cyclesPerSecond =
            Mathf.Max(0f, scaleSettings.cyclesPerSecond);

        scaleSettings.duration =
            Mathf.Max(0.01f, scaleSettings.duration);

        scaleSettings.growFrom =
            Mathf.Max(0f, scaleSettings.growFrom);

        scaleSettings.growTo =
            Mathf.Max(scaleSettings.growFrom, scaleSettings.growTo);

        scaleSettings.shrinkFrom =
            Mathf.Max(0f, scaleSettings.shrinkFrom);

        scaleSettings.shrinkTo = Mathf.Clamp(
            scaleSettings.shrinkTo,
            0f,
            scaleSettings.shrinkFrom);
    }
}
