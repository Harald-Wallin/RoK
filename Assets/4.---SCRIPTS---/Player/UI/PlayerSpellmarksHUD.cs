using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TextMeshProUGUI))]
public sealed class PlayerSpellmarksHUD : MonoBehaviour
{
    [SerializeField]
    [Tooltip("Optional. Finds the player automatically when empty.")]
    private PlayerStats player;

    private TextMeshProUGUI amountText;
    private PlayerStats boundPlayer;
    private float retryTimer;

    private void Awake()
    {
        amountText = GetComponent<TextMeshProUGUI>();
    }

    private void OnEnable()
    {
        if (amountText == null)
            amountText = GetComponent<TextMeshProUGUI>();

        retryTimer = 0f;
        TryBindPlayer();
    }

    private void Start()
    {
        // Refresh after the player's Awake has completed.
        TryBindPlayer();
    }

    private void OnDisable()
    {
        UnbindPlayer();
    }

    private void Update()
    {
        if (boundPlayer != null)
            return;

        retryTimer -= Time.unscaledDeltaTime;

        if (retryTimer > 0f)
            return;

        retryTimer = 0.5f;
        TryBindPlayer();
    }

    private void TryBindPlayer()
    {
        if (player == null)
            player = FindFirstObjectByType<PlayerStats>();

        if (boundPlayer != player)
        {
            UnbindPlayer();

            boundPlayer = player;

            if (boundPlayer != null)
                boundPlayer.OnSpellmarksChanged += Refresh;
        }

        Refresh();
    }

    private void UnbindPlayer()
    {
        if (boundPlayer != null)
            boundPlayer.OnSpellmarksChanged -= Refresh;

        boundPlayer = null;
    }

    private void Refresh()
    {
        if (amountText == null)
            return;

        if (boundPlayer == null)
        {
            amountText.enabled = false;
            return;
        }

        float maximum = boundPlayer.GetMaxSpellmarks();

        amountText.enabled = maximum > 0f;

        if (maximum <= 0f)
            return;

        int displayedCurrent = Mathf.FloorToInt(
            boundPlayer.CurrentSpellmarks);

        int displayedMaximum = Mathf.FloorToInt(maximum);

        amountText.text =
            $"{displayedCurrent} / {displayedMaximum}";
    }
}