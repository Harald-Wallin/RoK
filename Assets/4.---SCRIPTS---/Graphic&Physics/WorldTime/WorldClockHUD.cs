using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class WorldClockHUD :
    MonoBehaviour,
    ITooltipProvider,
    IPointerEnterHandler,
    IPointerExitHandler
{
    [Header("References")]

    [Tooltip("Optional. Uses WorldClock.Instance when empty.")]
    [SerializeField]
    private WorldClock clock;

    [SerializeField]
    private Image skyImage;

    [Header("Sky Colors")]

    [Tooltip("The sky color halfway through dawn.")]
    [SerializeField, ColorUsage(false)]
    private Color dawnSky =
        new Color(1f, 0.64f, 0.4f);

    [SerializeField, ColorUsage(false)]
    private Color daySky =
        new Color(0.4f, 0.7f, 1f);

    [Tooltip("The sky color halfway through dusk.")]
    [SerializeField, ColorUsage(false)]
    private Color duskSky =
        new Color(0.9f, 0.35f, 0.3f);

    [SerializeField, ColorUsage(false)]
    private Color nightSky =
        new Color(0.07f, 0.1f, 0.23f);

    private RectTransform tooltipAnchor;

    private readonly TooltipData tooltipData = new()
    {
        titleColor = Color.white,
        showFooter = false
    };

    private int cachedPart = -1;
    private WorldTimePhase cachedPhase;

    private void Awake()
    {
        tooltipAnchor = transform as RectTransform;

        if (skyImage == null)
        {
            Debug.LogError(
                "WorldClockHUD requires a Sky Image.",
                this);

            enabled = false;
        }
    }

    private void OnEnable()
    {
        cachedPart = -1;
        RefreshSky();
    }

    private void LateUpdate()
    {
        RefreshSky();
    }

    private void OnDisable()
    {
        HideOwnTooltip();
    }

    private bool ResolveClock()
    {
        if (clock == null)
            clock = WorldClock.Instance;

        return clock != null &&
               clock.IsInitialized &&
               clock.Profile != null;
    }

    private void RefreshSky()
    {
        if (skyImage == null || !ResolveClock())
            return;

        Color color = clock.CurrentPhase switch
        {
            WorldTimePhase.Dawn =>
                BlendSky(
                    nightSky,
                    dawnSky,
                    daySky,
                    clock.PhaseProgress),

            WorldTimePhase.Day => daySky,

            WorldTimePhase.Dusk =>
                BlendSky(
                    daySky,
                    duskSky,
                    nightSky,
                    clock.PhaseProgress),

            WorldTimePhase.Night => nightSky,

            _ => daySky
        };

        color.a = 1f;
        skyImage.color = color;
    }

    private static Color BlendSky(
        Color start,
        Color middle,
        Color end,
        float progress)
    {
        progress = Mathf.Clamp01(progress);

        if (progress < 0.5f)
        {
            return Color.Lerp(
                start,
                middle,
                Mathf.SmoothStep(0f, 1f, progress * 2f));
        }

        return Color.Lerp(
            middle,
            end,
            Mathf.SmoothStep(
                0f,
                1f,
                (progress - 0.5f) * 2f));
    }

    public TooltipData GetTooltipData(
        CharacterStats viewer = null)
    {
        if (!ResolveClock())
        {
            cachedPart = -1;

            tooltipData.title = "World Time";
            tooltipData.description = "Time is not available.";

            return tooltipData;
        }

        WorldTimePhase phase = clock.CurrentPhase;

        int part = WorldTimePresentation.GetPartIndex(
            clock.PhaseProgress);

        if (phase == cachedPhase && part == cachedPart)
            return tooltipData;

        cachedPhase = phase;
        cachedPart = part;

        tooltipData.title =
            WorldTimePresentation.GetTitle(phase, part);

        tooltipData.description =
            WorldTimePresentation.GetSubtitle(phase, part);

        return tooltipData;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        ItemTooltip tooltip = ItemTooltip.Instance;

        if (tooltip == null)
            return;

        tooltip.Show(
            this,
            tooltipAnchor,
            PlayerReference.Player,
            ItemTooltip.TooltipAnchorMode.TopRight);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideOwnTooltip();
    }

    private void HideOwnTooltip()
    {
        ItemTooltip tooltip = ItemTooltip.Instance;

        if (tooltip != null &&
            tooltip.IsShowingFor(tooltipAnchor))
        {
            tooltip.Hide();
        }
    }
}