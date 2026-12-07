using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(-200)]
[DisallowMultipleComponent]
public sealed class GlobalUIManager : MonoBehaviour
{
    [Header("Global Windows")]

    [SerializeField] private SpellbookUI spellbookUI;
    [SerializeField] private InventoryUI inventoryUI;
    [SerializeField] private PlayerWindowController playerWindow;
    [SerializeField] private TalentWindowUI talentWindow;
    [SerializeField] private ReputationWindowUI reputationWindow;
    [SerializeField] private LootUI lootUI;
    [SerializeField] private DeedsWindowUI deedsWindow;

    [Header("Interaction Windows")]

    [SerializeField] private VendorUI vendorUI;
    [SerializeField] private DonationUI donationUI;
    [SerializeField] private FavourWindow favourWindow;

    [Header("Development")]

    [SerializeField]
    private DevToolsUI devToolsUI;

    [Header("References")]

    [Tooltip(
        "Uses PlayerReference.Player when the field is empty.")]
    [SerializeField]
    private Transform playerTransform;

    private IUIWindow currentInteractionWindow;
    private Transform currentInteractionSource;
    private float currentInteractionCloseDistance;

    private int escapeHandledFrame = -1;

    public static GlobalUIManager Instance { get; private set; }

    public IUIWindow CurrentInteractionWindow =>
        currentInteractionWindow;

    public Transform CurrentInteractionSource =>
        currentInteractionSource;

    public bool HasInteractionWindow =>
        currentInteractionWindow != null &&
        currentInteractionWindow.IsOpen;

    public bool IsDevelopmentMenuOpen =>
        devToolsUI != null && devToolsUI.IsOpen;

    public bool BlocksAbilityInput =>
        IsDevelopmentMenuOpen ||
        escapeHandledFrame == Time.frameCount;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning(
                "Flera GlobalUIManager hittades. " +
                "Den nya komponenten tas bort.",
                this);

            Destroy(gameObject);
            return;
        }

        Instance = this;

        ResolveMissingReferences();
        ResolvePlayerTransform();
    }

    private void Update()
    {
        UpdateInteractionWindow();

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            escapeHandledFrame = Time.frameCount;

            HandleEscape();
            return;
        }

        if (IsDevelopmentMenuOpen || IsTypingInInputField())
            return;

        HandleHotkeys();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void HandleHotkeys()
    {
        if (Input.GetKeyDown(KeyCode.B))
            ToggleSpellbook();

        if (Input.GetKeyDown(KeyCode.I))
            ToggleInventory();

        if (Input.GetKeyDown(KeyCode.P))
            TogglePlayerWindow();

        if (Input.GetKeyDown(KeyCode.T))
            ToggleTalentWindow();

        if (Input.GetKeyDown(KeyCode.U))
            ToggleReputationWindow();

        if (Input.GetKeyDown(KeyCode.G))
            ToggleDeedsWindow();
    }

    private void HandleEscape()
    {
        if (IsDevelopmentMenuOpen)
        {
            devToolsUI.Close();
            return;
        }

        if (IsTypingInInputField())
        {
            EventSystem.current.SetSelectedGameObject(null);
            return;
        }

        ResolvePlayerTransform();

        CharacterActionController actions =
            playerTransform != null
                ? playerTransform.GetComponent<
                    CharacterActionController>()
                : null;

        if (actions != null && actions.HasActiveAction)
        {
            actions.CancelCurrentAction();
            return;
        }

        if (HasOpenWindows())
        {
            CloseAll();
            return;
        }

        devToolsUI?.Open();
    }

    private bool HasOpenWindows()
    {
        return
            HasInteractionWindow ||

            (spellbookUI != null && spellbookUI.IsOpen) ||

            (inventoryUI != null && inventoryUI.IsOpen()) ||

            (playerWindow != null && playerWindow.IsOpen()) ||

            (talentWindow != null && talentWindow.IsOpen) ||

            (reputationWindow != null &&
             reputationWindow.gameObject.activeInHierarchy) ||

            (lootUI != null &&
             lootUI.gameObject.activeInHierarchy) ||

            (deedsWindow != null && deedsWindow.IsOpen) ||

            (vendorUI != null && vendorUI.IsOpen) ||

            (donationUI != null && donationUI.IsOpen) ||

            (favourWindow != null && favourWindow.IsOpen);
    }

    // =========================================================
    // INTERACTION WINDOWS
    // =========================================================

    public void RegisterInteractionWindow(
        IUIWindow window,
        Transform source,
        float closeDistance)
    {
        if (window == null)
        {
            Debug.LogWarning(
                "Ett null-fönster försökte registreras som " +
                "interaction window.",
                this);

            return;
        }

        if (source == null)
        {
            Debug.LogWarning(
                "Ett interaction-fönster försökte registreras " +
                "utan en giltig source-transform.",
                this);

            return;
        }

        if (currentInteractionWindow != null &&
            !ReferenceEquals(currentInteractionWindow, window))
        {
            currentInteractionWindow.Close();
        }

        currentInteractionWindow = window;
        currentInteractionSource = source;

        currentInteractionCloseDistance =
            Mathf.Max(0f, closeDistance);
    }

    public void ClearInteractionWindow(IUIWindow window)
    {
        if (window == null ||
            !ReferenceEquals(currentInteractionWindow, window))
        {
            return;
        }

        ClearInteractionRegistration();
    }

    public void ClearInteractionWindow()
    {
        ClearInteractionRegistration();
    }

    public void CloseCurrentInteractionWindow()
    {
        IUIWindow window = currentInteractionWindow;

        ClearInteractionRegistration();

        if (window != null && window.IsOpen)
            window.Close();
    }

    private void UpdateInteractionWindow()
    {
        if (currentInteractionWindow == null)
            return;

        if (!currentInteractionWindow.IsOpen)
        {
            ClearInteractionRegistration();
            return;
        }

        if (currentInteractionSource == null)
        {
            CloseCurrentInteractionWindow();
            return;
        }

        ResolvePlayerTransform();

        if (playerTransform == null)
            return;

        float allowedDistance =
            Mathf.Max(0f, currentInteractionCloseDistance);

        Vector2 playerPosition = playerTransform.position;
        Vector2 sourcePosition = currentInteractionSource.position;

        float distanceSquared =
            (playerPosition - sourcePosition).sqrMagnitude;

        if (distanceSquared > allowedDistance * allowedDistance)
            CloseCurrentInteractionWindow();
    }

    private void ClearInteractionRegistration()
    {
        currentInteractionWindow = null;
        currentInteractionSource = null;
        currentInteractionCloseDistance = 0f;
    }

    // =========================================================
    // TOGGLES
    // =========================================================

    public void ToggleSpellbook()
    {
        spellbookUI?.Toggle();
    }

    public void ToggleInventory()
    {
        inventoryUI?.Toggle();
    }

    public void TogglePlayerWindow()
    {
        playerWindow?.Toggle();
    }

    public void ToggleTalentWindow()
    {
        talentWindow?.Toggle();
    }

    public void ToggleReputationWindow()
    {
        if (reputationWindow == null)
            return;

        reputationWindow.gameObject.SetActive(
            !reputationWindow.gameObject.activeSelf);
    }

    public void OpenReputationForFaction(Faction faction)
    {
        reputationWindow?.OpenFaction(faction);
    }

    public void ToggleDeedsWindow()
    {
        deedsWindow?.Toggle();
    }

    // =========================================================
    // CLOSE
    // =========================================================

    public void CloseAll()
    {
        devToolsUI?.Close();

        CloseCurrentInteractionWindow();

        if (talentWindow != null && talentWindow.IsOpen)
            talentWindow.Close();

        if (spellbookUI != null && spellbookUI.IsOpen)
            spellbookUI.Close();

        if (vendorUI != null && vendorUI.IsOpen)
            vendorUI.Close();

        if (inventoryUI != null && inventoryUI.IsOpen())
            inventoryUI.Close();

        if (lootUI != null && lootUI.gameObject.activeSelf)
            lootUI.Close();

        if (playerWindow != null && playerWindow.IsOpen())
            playerWindow.Close();

        if (reputationWindow != null &&
            reputationWindow.gameObject.activeSelf)
        {
            reputationWindow.gameObject.SetActive(false);
        }

        if (donationUI != null && donationUI.IsOpen)
            donationUI.Close();

        if (favourWindow != null && favourWindow.IsOpen)
            favourWindow.Close();

        if (deedsWindow != null && deedsWindow.IsOpen)
            deedsWindow.Close();
    }

    // =========================================================
    // REFERENCES
    // =========================================================

    private void ResolvePlayerTransform()
    {
        if (playerTransform != null)
            return;

        PlayerStats player = PlayerReference.Player;

        if (player != null)
            playerTransform = player.transform;
    }

    private void ResolveMissingReferences()
    {
        if (spellbookUI == null)
            spellbookUI = FindWindow<SpellbookUI>();

        if (inventoryUI == null)
            inventoryUI = FindWindow<InventoryUI>();

        if (playerWindow == null)
            playerWindow = FindWindow<PlayerWindowController>();

        if (talentWindow == null)
            talentWindow = FindWindow<TalentWindowUI>();

        if (reputationWindow == null)
            reputationWindow = FindWindow<ReputationWindowUI>();

        if (lootUI == null)
            lootUI = FindWindow<LootUI>();

        if (vendorUI == null)
            vendorUI = FindWindow<VendorUI>();

        if (donationUI == null)
            donationUI = FindWindow<DonationUI>();

        if (favourWindow == null)
            favourWindow = FindWindow<FavourWindow>();

        if (deedsWindow == null)
            deedsWindow = FindWindow<DeedsWindowUI>();

        if (devToolsUI == null)
            devToolsUI = FindWindow<DevToolsUI>();
    }

    private static T FindWindow<T>() where T : UnityEngine.Object
    {
        return FindFirstObjectByType<T>(
            FindObjectsInactive.Include);
    }

    private static bool IsTypingInInputField()
    {
        if (EventSystem.current == null)
            return false;

        GameObject selected =
            EventSystem.current.currentSelectedGameObject;

        return selected != null &&
               selected.GetComponentInParent<TMP_InputField>() != null;
    }
}