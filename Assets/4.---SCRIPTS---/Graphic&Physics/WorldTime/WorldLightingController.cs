using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
[RequireComponent(typeof(Light2D))]
public sealed class WorldLightingController : MonoBehaviour
{
    [SerializeField]
    private WorldClock clock;

    private Light2D worldLight;

    private void OnEnable()
    {
        worldLight = GetComponent<Light2D>();

        if (clock == null)
            clock = GetComponentInParent<WorldClock>();

        if (clock == null)
            clock = WorldClock.Instance;

        if (worldLight.lightType != Light2D.LightType.Global)
        {
            Debug.LogError(
                "WorldLightingController must be attached " +
                "to a Global Light 2D.",
                this);

            enabled = false;
            return;
        }

        if (clock == null || !clock.IsInitialized)
        {
            Debug.LogError(
                "WorldLightingController requires " +
                "an initialized WorldClock.",
                this);

            enabled = false;
            return;
        }

        ApplyLighting();
    }

    private void LateUpdate()
    {
        ApplyLighting();
    }

    private void ApplyLighting()
    {
        if (clock == null ||
            !clock.IsInitialized ||
            clock.Profile == null ||
            worldLight == null)
        {
            return;
        }

        WorldLightKey lighting =
            clock.Profile.EvaluateLight(
                clock.CurrentPhase,
                clock.PhaseProgress);

        worldLight.color = lighting.Color;
        worldLight.intensity = lighting.Intensity;
    }
}
