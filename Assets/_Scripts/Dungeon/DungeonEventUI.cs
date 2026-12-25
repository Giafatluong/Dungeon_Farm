using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI for Slay the Spire style Mystery / Shrine / Fountain / Encounter events in the Dungeon.
/// Features atmospheric card modal, story narrative, choice cards with cost & gamble odds,
/// outcome feedback, and integration with the Wandering Merchant shop.
/// Styled using project fantasy pixel art assets (UI_Frame, UI_Slot).
/// </summary>
public class DungeonEventUI : MonoBehaviour
{
    #region Singleton & References
    private static DungeonEventUI _instance;
    public static DungeonEventUI Instance => _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
    }

    public static DungeonEventUI EnsureInstance()
    {
        if (_instance != null) return _instance;

        DungeonEventUI found = FindFirstObjectByType<DungeonEventUI>(FindObjectsInactive.Include);
        if (found != null)
        {
            _instance = found;
            return _instance;
        }

        return null;
    }

    [Header("Panels")]
    [SerializeField] public GameObject eventPanel;
    [SerializeField] public RectTransform choicesContainer;
    [SerializeField] public Canvas canvas;

    [Header("Text Labels")]
    [SerializeField] public TextMeshProUGUI categoryText;
    [SerializeField] public TextMeshProUGUI titleText;
    [SerializeField] public TextMeshProUGUI narrativeText;
    [SerializeField] public TextMeshProUGUI statusFeedbackText;

    [Header("Proceed Controls")]
    [SerializeField] public Button continueButton;

    private DungeonEvent currentEvent;
    private PlayerStats currentPlayer;
    private ItemContainer currentBackpack;
    private System.Action onCompleteCallback;
    private DungeonEventChoice blessingChoiceToConfirm;

    private readonly List<GameObject> activeChoiceButtons = new();

    public bool IsOpen => eventPanel != null && eventPanel.activeInHierarchy;
    #endregion

    #region Unity Lifecycle
    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        if (eventPanel != null)
        {
            eventPanel.SetActive(false);
        }
        UIEscapeManager.NotifyModalClosed("DungeonEvent");

        // Fix Bug 2: Bind continueButton listener
        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(OnContinueClicked);
        }
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    private void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            UIEscapeManager.ConsumeEscape();
            bool outcomeResolved = continueButton == null || continueButton.gameObject.activeSelf || activeChoiceButtons.Count == 0;
            if (outcomeResolved)
            {
                OnContinueClicked();
            }
        }
    }
    #endregion

    #region Open & Close
    public void OpenEvent(DungeonEvent evt, PlayerStats player, ItemContainer backpack, System.Action onComplete)
    {
        currentEvent = evt;
        currentPlayer = player;
        currentBackpack = backpack;
        onCompleteCallback = onComplete;
        blessingChoiceToConfirm = null;

        if (eventPanel != null)
        {
            DungeonUIAssetHelper.EnsureParentCanvasActive(eventPanel);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            eventPanel.SetActive(true);
            eventPanel.transform.SetAsLastSibling();
        }
        UIEscapeManager.NotifyModalOpened("DungeonEvent");

        if (continueButton != null)
        {
            continueButton.gameObject.SetActive(false);
        }

        if (statusFeedbackText != null)
        {
            statusFeedbackText.text = "";
        }

        DisplayEventContent();
        Debug.Log($"[DungeonEventUI] Opened encounter: '{evt?.eventTitle}'");
    }

    public void Close()
    {
        Close(invokeCallback: true);
    }

    public void Close(bool invokeCallback)
    {
        if (!IsOpen && (!invokeCallback || onCompleteCallback == null)) return;
        PlayerStats.Instance?.SaveBackpack(false);
        if (eventPanel != null)
        {
            eventPanel.SetActive(false);
        }
        UIEscapeManager.NotifyModalClosed("DungeonEvent");

        DungeonTutorialController.Instance?.HideBanner();
        DungeonTutorialController.Instance?.HidePointer();

        System.Action cb = onCompleteCallback;
        onCompleteCallback = null;
        if (invokeCallback)
        {
            cb?.Invoke();
        }
    }
    #endregion

    #region Event Rendering
    private void DisplayEventContent()
    {
        if (currentEvent == null) return;

        if (categoryText != null)
        {
            categoryText.text = $"[ {currentEvent.eventCategory.ToUpper()} ]";
            categoryText.color = GetCategoryColor(currentEvent.eventCategory);
        }

        if (titleText != null)
        {
            titleText.text = currentEvent.eventTitle;
        }

        if (narrativeText != null)
        {
            narrativeText.text = currentEvent.narrativeStory;
        }

        BuildChoiceButtons();
    }

    private Color GetCategoryColor(string category)
    {
        return category switch
        {
            "MERCHANT" or "THƯƠNG NHÂN" => new Color(1f, 0.85f, 0.35f),
            "SHRINE" or "TƯỢNG THẦN" => new Color(0.85f, 0.55f, 1f),
            "SANCTUARY" or "THÁNH ĐỊA" => new Color(0.4f, 0.9f, 1f),
            "MYSTERY" or "BÍ ẨN" => new Color(1f, 0.45f, 0.45f),
            "ENCOUNTER" or "GẶP GỠ" => new Color(0.55f, 0.95f, 0.65f),
            _ => Color.white
        };
    }

    private void BuildChoiceButtons()
    {
        if (choicesContainer == null) return;

        Transform templateTrans = choicesContainer.Find("ChoiceButtonTemplate");
        if (templateTrans != null) templateTrans.gameObject.SetActive(false);

        // Clean up any existing spawned choice buttons in container
        List<Transform> toRemove = new();
        foreach (Transform child in choicesContainer)
        {
            if (child != null && child != templateTrans) toRemove.Add(child);
        }
        for (int i = 0; i < toRemove.Count; i++)
        {
            toRemove[i].SetParent(null);
            Destroy(toRemove[i].gameObject);
        }
        activeChoiceButtons.Clear();

        if (currentEvent == null || currentEvent.choices == null || templateTrans == null)
            return;

        VerticalLayoutGroup vlg = choicesContainer.GetComponent<VerticalLayoutGroup>();
        if (vlg != null)
        {
            vlg.enabled = false;
        }

        float availH = choicesContainer.rect.height > 100f ? choicesContainer.rect.height : 201f;
        int choiceCount = currentEvent.choices.Count;
        float spacing = choiceCount >= 4 ? 6f : 10f;
        float paddingTop = choiceCount >= 4 ? 4f : 8f;
        float buttonHeight = choiceCount > 0
            ? Mathf.Clamp((availH - paddingTop * 2f - spacing * Mathf.Max(0, choiceCount - 1)) / choiceCount, 36f, 48f)
            : 44f;

        for (int i = 0; i < currentEvent.choices.Count; i++)
        {
            DungeonEventChoice choice = currentEvent.choices[i];
            if (choice == null) continue;

            string reason = string.Empty;
            bool canSelect = choice.isLeaveChoice || choice.CanPlayerSelect(currentPlayer, currentBackpack, out reason);

            GameObject btnGO = Instantiate(templateTrans.gameObject, choicesContainer, false);
            btnGO.name = $"ChoiceButton_{i}";
            btnGO.SetActive(true);

            RectTransform btnRT = btnGO.GetComponent<RectTransform>();
            if (btnRT != null)
            {
                float startY = -paddingTop - (i * (buttonHeight + spacing));
                btnRT.anchoredPosition = new Vector2(0, startY);
                btnRT.sizeDelta = new Vector2(-32f, buttonHeight);
            }

            UnityEngine.UI.Image btnImg = btnGO.GetComponent<UnityEngine.UI.Image>();
            UnityEngine.UI.Button btn = btnGO.GetComponent<UnityEngine.UI.Button>();

            if (btn != null && btnImg != null)
            {
                btnImg.color = Color.white;
                btn.interactable = canSelect;
                UIButtonHoverGlow.Ensure(btn);
            }

            Outline outline = btnGO.GetComponent<Outline>();
            if (outline != null)
            {
                outline.effectColor = canSelect ? new Color(0.40f, 0.52f, 0.72f, 0.75f) : new Color(0.2f, 0.2f, 0.25f, 0.4f);
            }

            TMPro.TextMeshProUGUI label = btnGO.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            if (label != null)
            {
                RectTransform labelRT = label.rectTransform;
                if (labelRT != null)
                {
                    labelRT.offsetMin = new Vector2(14f, 2f);
                    labelRT.offsetMax = new Vector2(-14f, -2f);
                }
                label.enableAutoSizing = true;
                label.fontSizeMin = 10f;
                label.fontSizeMax = 13.5f;
                label.overflowMode = TextOverflowModes.Ellipsis;

                if (canSelect)
                {
                    label.text = string.IsNullOrEmpty(choice.choiceDetails)
                        ? $"<b><color=#FFD070>{choice.choiceLabel}</color></b>"
                        : $"<b><color=#FFD070>{choice.choiceLabel}</color></b>   <size=11.5><color=#D0D8E6>{choice.choiceDetails}</color></size>";
                }
                else
                {
                    label.text = $"<b><color=#777777>{choice.choiceLabel}</color></b>   <size=11.5><color=#FF6666><b>[Thiếu: {reason}]</b></color></size>";
                }
            }

            if (btn != null)
            {
                DungeonEventChoice capturedChoice = choice;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => OnChoiceSelected(capturedChoice));
            }

            activeChoiceButtons.Add(btnGO);
        }
    }
    #endregion

    #region Outcome & Actions
    private void OnChoiceSelected(DungeonEventChoice choice)
    {
        // 1. Check if this choice opens the full Merchant UI
        if (choice.opensMerchantShop)
        {
            MerchantEvent mEvent = Object.FindFirstObjectByType<MerchantEvent>(FindObjectsInactive.Include);
            if (mEvent == null)
            {
                GameObject mGO = new GameObject("MerchantEvent");
                mEvent = mGO.AddComponent<MerchantEvent>();
            }
            MerchantUI mUI = MerchantUI.EnsureInstance();
            if (mUI != null)
            {
                if (eventPanel != null) eventPanel.SetActive(false);
                mUI.Open(mEvent, currentBackpack, onContinue: () =>
                {
                    if (eventPanel != null)
                    {
                        eventPanel.SetActive(true);
                        eventPanel.transform.SetAsLastSibling();
                    }
                    UIEscapeManager.NotifyModalOpened("DungeonEvent");
                    ResolveOutcome(choice.outcomeNarrative, isSuccess: true, choice.choiceLabel);
                });
                return;
            }
        }

        if (DungeonEventManager.Instance == null)
        {
            Close();
            return;
        }

        if (AskBeforeReplacingBlessing(choice)) return;

        bool executed = DungeonEventManager.Instance.ExecuteChoice(
            choice,
            currentPlayer,
            currentBackpack,
            out string outcomeText,
            out bool isSuccess
        );

        if (!executed)
        {
            Debug.LogWarning("[DungeonEventUI] ExecuteChoice returned false.");
            if (statusFeedbackText != null && !string.IsNullOrEmpty(outcomeText))
            {
                statusFeedbackText.text = outcomeText;
                return;
            }
            Close();
            return;
        }

        // Check if player died from cost/trap damage — do NOT advance to next stage over the defeat screen
        if (currentPlayer != null && currentPlayer.currentHealth <= 0)
        {
            Close(invokeCallback: false);
            DungeonEventInteractable.Instance?.Dismiss();
            return;
        }

        ResolveOutcome(outcomeText, isSuccess, choice.choiceLabel);
    }

    /// <summary>
    /// A new blessing replaces the active one, so the first press only warns. Pressing the same choice again accepts it.
    /// </summary>
    private bool AskBeforeReplacingBlessing(DungeonEventChoice choice)
    {
        bool grantsBlessing = choice.grantRandomBlessing || choice.grantedBlessing != BlessingType.None;
        if (!grantsBlessing || statusFeedbackText == null || ProgressionManager.Instance == null) return false;

        BlessingType active = ProgressionManager.Instance.activeBlessing;
        if (active == BlessingType.None || blessingChoiceToConfirm == choice) return false;

        blessingChoiceToConfirm = choice;
        BlessingInfo info = BlessingDatabase.GetBlessingInfo(active);
        string title = info != null ? info.title : active.ToString();
        statusFeedbackText.text = $"<color=#FFD070>Bạn sẽ MẤT Phước Lành đang có: [{title}]. Bấm lần nữa để đồng ý thay.</color>";
        return true;
    }

    private void ResolveOutcome(string outcomeText, bool isSuccess, string choiceLabel)
    {
        // 1. Hide active choices
        for (int i = 0; i < activeChoiceButtons.Count; i++)
        {
            if (activeChoiceButtons[i] != null)
            {
                activeChoiceButtons[i].SetActive(false);
            }
        }

        // 2. Update narrative story with outcome
        if (narrativeText != null)
        {
            string outcomeColor = isSuccess ? "#88FF88" : "#FF6666";
            narrativeText.text = $"{currentEvent?.narrativeStory}\n\n<color={outcomeColor}><b>Kết quả:</b>\n{outcomeText}</color>";
        }

        if (statusFeedbackText != null)
        {
            statusFeedbackText.text = isSuccess
                ? "<color=#88FF88>Sự kiện đã hoàn tất thành công.</color>"
                : "<color=#FF6666>Rủi ro không như ý muốn!</color>";
        }

        // 3. Reveal Continue button - create one on the fly if it was never built
        if (continueButton != null)
        {
            continueButton.gameObject.SetActive(true);
        }
        else if (eventPanel != null)
        {
            var clickClose = eventPanel.GetComponent<UnityEngine.UI.Button>();
            if (clickClose != null)
            {
                clickClose.onClick.RemoveAllListeners();
                clickClose.onClick.AddListener(OnContinueClicked);
            }
        }

        if (CombatUI.Instance != null)
        {
            CombatUI.Instance.RefreshAll();
        }
    }

    public void OnContinueClicked()
    {
        Close();
    }
    #endregion

}

