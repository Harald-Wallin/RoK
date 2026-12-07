using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class DevToolsUI : MonoBehaviour, IUIWindow
{
    [Header("Window")]

    [SerializeField]
    private GameObject windowRoot;

    [SerializeField]
    private Button closeButton;

    [Header("World Time")]

    [Tooltip("Optional. Uses WorldClock.Instance when empty.")]
    [SerializeField]
    private WorldClock clock;

    [SerializeField]
    private TMP_Text statusText;

    [SerializeField]
    private Slider timeSlider;

    [SerializeField]
    private Toggle freezeTimeToggle;

    public static bool IsAvailable =>
        Application.isEditor || Debug.isDebugBuild;

    public bool IsOpen =>
        windowRoot != null &&
        windowRoot.activeInHierarchy;

    private void Awake()
    {
        if (windowRoot == null || windowRoot == gameObject)
        {
            Debug.LogError(
                "DevToolsUI requires a separate child object " +
                "assigned as Window Root.",
                this);

            enabled = false;
            return;
        }

        Close();

        if (!IsAvailable)
        {
            enabled = false;
            return;
        }

        if (timeSlider != null)
        {
            timeSlider.minValue = 0f;
            timeSlider.maxValue = 1f;
            timeSlider.wholeNumbers = false;
        }
    }

    private void OnEnable()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(Close);

        if (timeSlider != null)
            timeSlider.onValueChanged.AddListener(HandleTimeChanged);

        if (freezeTimeToggle != null)
        {
            freezeTimeToggle.onValueChanged.AddListener(
                HandleFreezeTimeChanged);
        }
    }

    private void OnDisable()
    {
        if (closeButton != null)
            closeButton.onClick.RemoveListener(Close);

        if (timeSlider != null)
            timeSlider.onValueChanged.RemoveListener(HandleTimeChanged);

        if (freezeTimeToggle != null)
        {
            freezeTimeToggle.onValueChanged.RemoveListener(
                HandleFreezeTimeChanged);
        }

        Close();
    }

    private void LateUpdate()
    {
        if (IsOpen)
            Refresh();
    }

    public void Open()
    {
        if (!IsAvailable ||
            !isActiveAndEnabled ||
            windowRoot == null)
        {
            return;
        }

        transform.SetAsLastSibling();
        windowRoot.SetActive(true);

        Refresh();
    }

    public void Close()
    {
        if (windowRoot == null || windowRoot == gameObject)
            return;

        EventSystem eventSystem = EventSystem.current;

        if (eventSystem != null)
        {
            GameObject selected =
                eventSystem.currentSelectedGameObject;

            if (selected != null &&
                selected.transform.IsChildOf(windowRoot.transform))
            {
                eventSystem.SetSelectedGameObject(null);
            }
        }

        windowRoot.SetActive(false);
    }

    private bool ResolveClock()
    {
        if (clock == null)
            clock = WorldClock.Instance;

        return clock != null && clock.IsInitialized;
    }

    private void Refresh()
    {
        bool ready = ResolveClock();

        if (timeSlider != null)
        {
            timeSlider.interactable = ready;

            if (ready)
                timeSlider.SetValueWithoutNotify(clock.CycleProgress);
        }

        if (freezeTimeToggle != null)
        {
            freezeTimeToggle.interactable = ready;

            if (ready)
            {
                freezeTimeToggle.SetIsOnWithoutNotify(
                    clock.IsPaused);
            }
        }

        if (statusText != null)
        {
            string text = ready
                ? $"Cycle {clock.CompletedCycles + 1L} • " +
                  $"{clock.CurrentPhase}\n" +
                  $"{clock.PhaseProgress:P0} through phase"
                : "WorldClock is not ready.";

            if (statusText.text != text)
                statusText.text = text;
        }
    }

    private void HandleTimeChanged(float value)
    {
        if (!ResolveClock())
            return;

        clock.SetTimeOfDay(value);
        Refresh();
    }

    private void HandleFreezeTimeChanged(bool value)
    {
        if (!ResolveClock())
            return;

        clock.SetPaused(value);
        Refresh();
    }
}
