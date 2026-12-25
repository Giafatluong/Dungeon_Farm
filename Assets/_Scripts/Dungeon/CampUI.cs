using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Manages Camp Encounter UI and interactions.
/// Supports Eating, Cooking, Exercising, Resting, Continuing forward, and Returning Home safely,
/// along with an Ambush Risk Gauge and alert systems.
/// </summary>
public partial class CampUI : MonoBehaviour
{
    public static CampUI Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [Header("Core References")]
    public Camp camp;
    public PlayerStats playerStats;
    public WaveManager waveManager;

    [Header("Main Camp Panels")]
    public GameObject mainCampPanel;
    public TextMeshProUGUI campTitleText;
    public TextMeshProUGUI campDescText;

    [Header("Ambush Risk Gauge")]
    public TextMeshProUGUI ambushRiskPercentText;
    public TextMeshProUGUI ambushRiskStatusText;
    public Image ambushRiskBgImage;
    public Image ambushRiskFillImage;
    public GameObject ambushAlertBanner;
    public TextMeshProUGUI ambushAlertText;

    [Header("Ambush Risk Gauge Sprites")]
    public Sprite riskBgSafeSprite;
    public Sprite riskBgCautionSprite;
    public Sprite riskBgDangerSprite;
    public Sprite riskBgCompromisedSprite;

    [Header("Player Status UI")]
    public TextMeshProUGUI playerStatusText;
    public TextMeshProUGUI playerBuffsText;

    [Header("Camp Action Buttons")]
    public Button eatButton;
    public Button cookButton;
    public Button exerciseButton;
    public Button restButton;
    public Button continueButton;
    public Button returnHomeButton;

    [Header("Food Modal")]
    public GameObject foodModal;
    public Transform foodListContainer;
    public TextMeshProUGUI noFoodText;
    public Button closeFoodModalButton;

    [Header("Cook Modal")]
    public GameObject cookModal;
    public Transform recipeListContainer;
    public TextMeshProUGUI noRecipeText;
    public Button closeCookModalButton;

    private List<GameObject> activeFoodCards = new List<GameObject>();
    private List<GameObject> activeRecipeCards = new List<GameObject>();

    private bool isInitialized = false;
    private bool isSubscribed = false;

    public static CampUI EnsureInstance()
    {
        if (Instance != null)
        {
            Instance.InitializeCampUI();
            return Instance;
        }

        CampUI existing = FindFirstObjectByType<CampUI>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Instance = existing;
            Instance.InitializeCampUI();
            return Instance;
        }

        return null;
    }

    public bool IsOpen => (mainCampPanel != null && mainCampPanel.activeInHierarchy) || (camp != null && camp.isCampOpen);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        InitializeCampUI();

        if (camp != null && camp.isCampOpen)
        {
            ShowCampScreen();
        }
        else
        {
            HideCampScreen();
        }
    }

    private void Update()
    {
        bool foodOpen = foodModal != null && foodModal.activeSelf;
        bool cookOpen = cookModal != null && cookModal.activeSelf;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (foodOpen)
            {
                UIEscapeManager.ConsumeEscape();
                foodModal.SetActive(false);
                return;
            }
            if (cookOpen)
            {
                UIEscapeManager.ConsumeEscape();
                cookModal.SetActive(false);
                return;
            }
            if (IsOpen && camp != null && camp.isSafeHubCamp && !camp.mustContinue && !camp.ambushState)
            {
                UIEscapeManager.ConsumeEscape();
                OnContinueButtonClicked();
                return;
            }
        }
    }

    private void OnDestroy()
    {
        UnsubscribeEvents();
        if (Instance == this) Instance = null;
    }

    public void InitializeCampUI()
    {
        if (isInitialized && isSubscribed) return;
        FindReferences();
        if (!isInitialized)
        {
            BindButtons();
            isInitialized = true;
        }
        SubscribeEvents();
    }

    public void FindReferences()
    {
        if (camp == null) camp = FindFirstObjectByType<Camp>(FindObjectsInactive.Include);
        if (waveManager == null) waveManager = FindFirstObjectByType<WaveManager>();
        if (playerStats == null)
        {
            CombatManager cm = FindFirstObjectByType<CombatManager>();
            if (cm != null && cm.playerStats != null) playerStats = cm.playerStats;
            else playerStats = FindFirstObjectByType<PlayerStats>();
        }
    }

    private void SubscribeEvents()
    {
        if (isSubscribed) return;

        if (camp != null)
        {
            camp.OnCampOpened += HandleCampOpened;
            camp.OnCampClosed += HandleCampClosed;
            camp.OnCampAction += HandleCampAction;
            camp.OnAmbushTriggered += HandleAmbushTriggered;
            isSubscribed = true;
        }
    }

    private void UnsubscribeEvents()
    {
        if (!isSubscribed) return;

        if (camp != null)
        {
            camp.OnCampOpened -= HandleCampOpened;
            camp.OnCampClosed -= HandleCampClosed;
            camp.OnCampAction -= HandleCampAction;
            camp.OnAmbushTriggered -= HandleAmbushTriggered;
            isSubscribed = false;
        }
    }

    private void BindButtons()
    {
        if (eatButton != null)
        {
            eatButton.onClick.RemoveAllListeners();
            eatButton.onClick.AddListener(OnEatButtonClicked);
        }

        if (cookButton != null)
        {
            cookButton.onClick.RemoveAllListeners();
            cookButton.onClick.AddListener(OnCookButtonClicked);
        }

        if (exerciseButton != null)
        {
            exerciseButton.onClick.RemoveAllListeners();
            exerciseButton.onClick.AddListener(OnExerciseButtonClicked);
        }

        if (restButton != null)
        {
            restButton.onClick.RemoveAllListeners();
            restButton.onClick.AddListener(OnRestButtonClicked);
        }

        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(OnContinueButtonClicked);
        }

        if (returnHomeButton != null)
        {
            returnHomeButton.onClick.RemoveAllListeners();
            returnHomeButton.onClick.AddListener(OnReturnHomeButtonClicked);
        }

        if (closeFoodModalButton != null)
        {
            closeFoodModalButton.onClick.RemoveAllListeners();
            closeFoodModalButton.onClick.AddListener(() =>
            {
                if (foodModal != null) foodModal.SetActive(false);
            });
        }

        if (closeCookModalButton != null)
        {
            closeCookModalButton.onClick.RemoveAllListeners();
            closeCookModalButton.onClick.AddListener(() =>
            {
                if (cookModal != null) cookModal.SetActive(false);
            });
        }
    }

    #region Public Screen Controls

    public void ShowCampScreen()
    {
        if (camp != null && (camp.mustContinue || camp.ambushState))
        {
            ShowPostAmbushCampScreen();
            return;
        }

        InitializeCampUI();

        if (mainCampPanel != null)
        {
            mainCampPanel.SetActive(true);
            mainCampPanel.transform.SetAsLastSibling();
        }
        UIEscapeManager.NotifyModalOpened("Camp");
        if (foodModal != null) foodModal.SetActive(false);
        if (cookModal != null) cookModal.SetActive(false);
        if (ambushAlertBanner != null) ambushAlertBanner.SetActive(false);

        if (campTitleText != null)
        {
            campTitleText.text = "TRẠM NGHỈ LỬA TRẠI";
            campTitleText.color = new Color(1f, 0.85f, 0.35f);
        }

        if (campDescText != null)
        {
            bool isSafe = camp != null && camp.isSafeHubCamp;
            campDescText.text = isSafe
                ? "Lửa trại an toàn: Nghỉ 1 lần để hồi Máu & Thể lực, ăn uống hoặc nấu ăn tới khi rời trại.\n<color=#68D391>Không có nguy cơ bị quái vật phục kích.</color>"
                : "Nghỉ ngơi, ăn uống hoặc nấu ăn để hồi phục.\n<color=#FFAA55>Cảnh báo: Mỗi hành động sẽ tăng nguy cơ bị quái phục kích!</color>";
            campDescText.color = new Color(0.85f, 0.88f, 0.95f);
        }

        if (continueButton != null)
        {
            TextMeshProUGUI continueTxt = continueButton.GetComponentInChildren<TextMeshProUGUI>();
            if (continueTxt != null)
            {
                bool isSafe = camp != null && camp.isSafeHubCamp;
                continueTxt.text = isSafe
                    ? "RỜI LỬA TRẠI [ESC]\n(Quay Lại Bản Đồ)"
                    : "TIẾP TỤC TIẾN LÊN\n(Chặng Tiếp Theo)";
            }
        }

        // The craftable campfire has no free trip home: the way back is the floor's portals
        if (camp != null && camp.isSafeHubCamp) HideReturnHomeButton();

        if (CombatUI.Instance != null && CombatUI.Instance.isActiveAndEnabled)
        {
            if (CombatUI.Instance.targetInfoPanel != null) CombatUI.Instance.targetInfoPanel.SetActive(false);
            if (CombatUI.Instance.turnBannerText != null)
            {
                CombatUI.Instance.turnBannerText.text = "LỬA TRẠI - NGHỈ NGƠI & HỒI PHỤC";
                CombatUI.Instance.turnBannerText.color = new Color(1f, 0.85f, 0.3f);
            }
            if (CombatUI.Instance.turnBannerBg != null && CombatUI.Instance.turnBannerBg.sprite == null)
            {
                CombatUI.Instance.turnBannerBg.color = new Color(0.35f, 0.22f, 0.08f, 0.9f);
            }
        }

        SetButtonsInteractable(true);
        UpdateAmbushRiskUI(camp != null ? camp.encounterChance : 0f);
        UpdatePlayerStatusUI();
    }

    /// <summary>
    /// Hides the Return Home button and stretches the Leave button over the gap it leaves in the bottom row.
    /// </summary>
    private void HideReturnHomeButton()
    {
        if (returnHomeButton == null || !returnHomeButton.gameObject.activeSelf) return;
        returnHomeButton.gameObject.SetActive(false);

        if (continueButton == null) return;
        RectTransform leave = continueButton.GetComponent<RectTransform>();
        RectTransform home = returnHomeButton.GetComponent<RectTransform>();
        float offset = home.anchoredPosition.x - leave.anchoredPosition.x;
        leave.sizeDelta += new Vector2(offset, 0f);
        leave.anchoredPosition += new Vector2(offset * 0.5f, 0f);
    }

    public void ShowPostAmbushCampScreen()
    {
        InitializeCampUI();

        if (mainCampPanel != null)
        {
            mainCampPanel.SetActive(true);
            mainCampPanel.transform.SetAsLastSibling();
        }
        UIEscapeManager.NotifyModalOpened("Camp");
        if (foodModal != null) foodModal.SetActive(false);
        if (cookModal != null) cookModal.SetActive(false);
        if (ambushAlertBanner != null) ambushAlertBanner.SetActive(false);

        if (campTitleText != null)
        {
            campTitleText.text = "TRẠM NGHỈ (ĐÃ ĐẨY LÙI PHỤC KÍCH)";
            campTitleText.color = new Color(1f, 0.5f, 0.3f);
        }

        if (campDescText != null)
        {
            campDescText.text = "<color=#88FF88>Bạn đã đánh bại toán quái phục kích!</color>\n<color=#FFAA55>Khu vực lửa trại đã bị lộ và thu hút quái vật xung quanh. Bạn buộc phải rời đi ngay!</color>";
            campDescText.color = Color.white;
        }

        if (ambushRiskPercentText != null)
        {
            ambushRiskPercentText.text = "Trại Bị Lộ: <b>100%</b>";
            ambushRiskPercentText.color = new Color(1f, 0.4f, 0.3f);
        }

        if (ambushRiskBgImage != null)
        {
            Sprite compBg = riskBgCompromisedSprite != null ? riskBgCompromisedSprite : DungeonUIAssetHelper.GetRiskGaugeBgSprite(3);
            if (compBg != null)
            {
                ambushRiskBgImage.sprite = compBg;
                ambushRiskBgImage.color = Color.white;
            }
        }

        if (ambushRiskFillImage != null)
        {
            if (ambushRiskFillImage.sprite == null)
            {
                Sprite fillSpr = DungeonUIAssetHelper.GetRiskGaugeFillSprite();
                if (fillSpr != null)
                {
                    ambushRiskFillImage.sprite = fillSpr;
                    ambushRiskFillImage.type = Image.Type.Filled;
                    ambushRiskFillImage.fillMethod = Image.FillMethod.Horizontal;
                }
            }
            ambushRiskFillImage.fillAmount = 1f;
            ambushRiskFillImage.color = new Color(0.95f, 0.25f, 0.25f);
        }

        if (ambushRiskStatusText != null)
        {
            ambushRiskStatusText.text = "Không thể nghỉ ngơi ở đây nữa. Hãy tiếp tục tiến lên!";
            ambushRiskStatusText.color = new Color(1f, 0.4f, 0.4f);
        }

        UpdatePlayerStatusUI();

        if (eatButton != null) eatButton.interactable = false;
        if (cookButton != null) cookButton.interactable = false;
        if (exerciseButton != null) exerciseButton.interactable = false;
        if (restButton != null) restButton.interactable = false;
        if (returnHomeButton != null) returnHomeButton.interactable = false;

        if (continueButton != null)
        {
            continueButton.interactable = true;
            TextMeshProUGUI continueTxt = continueButton.GetComponentInChildren<TextMeshProUGUI>();
            if (continueTxt != null)
            {
                continueTxt.text = "TIẾP TỤC TIẾN LÊN\n(BẮT BUỘC)";
            }
        }

        if (CombatUI.Instance != null)
        {
            if (CombatUI.Instance.targetInfoPanel != null) CombatUI.Instance.targetInfoPanel.SetActive(false);
            if (CombatUI.Instance.turnBannerText != null)
            {
                CombatUI.Instance.turnBannerText.text = "ĐÃ ĐẨY LÙI PHỤC KÍCH - TIẾN LÊN";
                CombatUI.Instance.turnBannerText.color = new Color(1f, 0.85f, 0.3f);
            }
            if (CombatUI.Instance.turnBannerBg != null && CombatUI.Instance.turnBannerBg.sprite == null)
            {
                CombatUI.Instance.turnBannerBg.color = new Color(0.4f, 0.2f, 0.05f, 0.9f);
            }
        }
    }

    public void HideCampScreen()
    {
        if (mainCampPanel != null) mainCampPanel.SetActive(false);
        if (foodModal != null) foodModal.SetActive(false);
        if (cookModal != null) cookModal.SetActive(false);
        if (ambushAlertBanner != null) ambushAlertBanner.SetActive(false);
        UIEscapeManager.NotifyModalClosed("Camp");
    }

    #endregion

    #region Event Handlers

    private void HandleCampOpened()
    {
        ShowCampScreen();
    }

    private void HandleCampClosed()
    {
        HideCampScreen();
    }

    private void HandleCampAction(Camp.ActionType action, float newRisk)
    {
        UpdateAmbushRiskUI(newRisk);
        UpdatePlayerStatusUI();
        if (restButton != null && camp != null && !camp.CanRest) restButton.interactable = false;

        if (foodModal != null && foodModal.activeSelf)
        {
            PopulateFoodModal();
        }
        if (cookModal != null && cookModal.activeSelf)
        {
            PopulateCookModal();
        }
    }

    private void HandleAmbushTriggered()
    {
        SetButtonsInteractable(false);

        if (foodModal != null) foodModal.SetActive(false);
        if (cookModal != null) cookModal.SetActive(false);

        if (ambushAlertBanner != null)
        {
            ambushAlertBanner.SetActive(true);
            ambushAlertBanner.transform.SetAsLastSibling();
            if (ambushAlertText != null)
            {
                ambushAlertText.text = "BỊ PHỤC KÍCH! Quái vật đã phát hiện ra lửa trại của bạn!";
            }
        }

        UpdateAmbushRiskUI(1f);
        StopAllCoroutines();
        StartCoroutine(CloseCampAfterAmbushDelay());
    }

    private System.Collections.IEnumerator CloseCampAfterAmbushDelay()
    {
        float elapsed = 0f;
        while (elapsed < 1.0f)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        HideCampScreen();
    }

    #endregion

    #region Action Buttons Logic

    public void OnEatButtonClicked()
    {
        if (foodModal == null) return;
        bool isOpen = foodModal.activeSelf;
        foodModal.SetActive(!isOpen);
        if (cookModal != null) cookModal.SetActive(false);

        if (!isOpen)
        {
            foodModal.transform.SetAsLastSibling();
            PopulateFoodModal();
        }
    }

    public void CloseFoodModal()
    {
        if (foodModal != null) foodModal.SetActive(false);
    }

    public void OnCookButtonClicked()
    {
        if (cookModal == null) return;
        bool isOpen = cookModal.activeSelf;
        cookModal.SetActive(!isOpen);
        if (foodModal != null) foodModal.SetActive(false);

        if (!isOpen)
        {
            cookModal.transform.SetAsLastSibling();
            PopulateCookModal();
        }
    }

    public void CloseCookModal()
    {
        if (cookModal != null) cookModal.SetActive(false);
    }

    public void OnExerciseButtonClicked()
    {
        if (camp == null) return;

        if (playerStats != null && playerStats.currentHunger <= 0)
        {
            if (CombatUI.Instance != null)
            {
                CombatUI.Instance.LogMessage("Độ no đã là 0, không thể tập luyện thêm!");
            }
            return;
        }

        bool success = camp.PerformAction(Camp.ActionType.Exercise);
        if (success && CombatUI.Instance != null)
        {
            CombatUI.Instance.LogMessage($"Đã tập luyện! Giảm {camp.exerciseHungerReduction} độ no.");
        }
    }

    public void OnRestButtonClicked()
    {
        if (camp == null) return;

        if (playerStats != null && playerStats.currentHealth >= playerStats.maxHealth && playerStats.currentStamina >= playerStats.maxStamina)
        {
            DamagePopupManager.ShowText(playerStats.transform.position + Vector3.up, "Máu và Thể lực đều đã đầy!", new Color(0.65f, 0.95f, 0.75f), 2f);
            return;
        }

        bool success = camp.PerformAction(Camp.ActionType.Rest);
        if (success && playerStats != null)
        {
            DamagePopupManager.ShowText(
                playerStats.transform.position + Vector3.up,
                $"Nghỉ ngơi: +{camp.lastRestHealedAmount} HP, +{camp.lastRestStaminaAmount} Thể lực!",
                new Color(0.45f, 1f, 0.65f),
                2.2f);
        }
    }

    public void OnContinueButtonClicked()
    {
        if (camp == null) return;
        camp.PerformAction(Camp.ActionType.Continue);
    }

    public void OnReturnHomeButtonClicked()
    {
        if (camp == null) return;
        camp.PerformAction(Camp.ActionType.ReturnHome);
    }

    #endregion

    #region UI Updates

    public void UpdateAmbushRiskUI(float risk)
    {
        float percent = Mathf.Clamp01(risk);
        int percentInt = Mathf.RoundToInt(percent * 100f);

        if (ambushRiskPercentText != null)
        {
            ambushRiskPercentText.text = $"Nguy Cơ Bị Phục Kích: <b>{percentInt}%</b>";
        }

        if (ambushRiskBgImage != null)
        {
            Sprite bgSpr = DungeonUIAssetHelper.GetRiskGaugeBgSprite(0);
            if (bgSpr != null)
            {
                ambushRiskBgImage.sprite = bgSpr;
                ambushRiskBgImage.color = Color.white;
            }
        }

        if (ambushRiskFillImage != null)
        {
            Sprite fillSpr = DungeonUIAssetHelper.GetRiskGaugeFillSprite();
            if (fillSpr != null)
            {
                ambushRiskFillImage.sprite = fillSpr;
            }
            ambushRiskFillImage.type = Image.Type.Filled;
            ambushRiskFillImage.fillMethod = Image.FillMethod.Horizontal;
            ambushRiskFillImage.fillAmount = percent;
            ambushRiskFillImage.gameObject.SetActive(percent > 0.001f);

            if (percent < 0.25f)
            {
                ambushRiskFillImage.color = new Color(0.2f, 0.85f, 0.4f);
            }
            else if (percent < 0.50f)
            {
                ambushRiskFillImage.color = new Color(0.95f, 0.8f, 0.15f);
            }
            else if (percent < 0.75f)
            {
                ambushRiskFillImage.color = new Color(0.95f, 0.5f, 0.15f);
            }
            else
            {
                ambushRiskFillImage.color = new Color(0.9f, 0.2f, 0.2f);
            }
        }

        if (ambushRiskStatusText != null)
        {
            if (percent == 0f)
            {
                ambushRiskStatusText.text = "Khu trại đang yên tĩnh và an toàn.";
                ambushRiskStatusText.color = new Color(0.7f, 1f, 0.7f);
            }
            else if (percent < 0.35f)
            {
                ambushRiskStatusText.text = "Mùi thức ăn và tiếng động bắt đầu lan tỏa...";
                ambushRiskStatusText.color = new Color(1f, 0.9f, 0.6f);
            }
            else if (percent < 0.70f)
            {
                ambushRiskStatusText.text = "Nghe thấy tiếng bước chân và tiếng gầm gừ gần đây!";
                ambushRiskStatusText.color = new Color(1f, 0.6f, 0.3f);
            }
            else
            {
                ambushRiskStatusText.text = "CỰC KỲ NGUY HIỂM! Quái vật có thể ập tới bất cứ lúc nào!";
                ambushRiskStatusText.color = new Color(1f, 0.3f, 0.3f);
            }
        }
    }

    public void UpdatePlayerStatusUI()
    {
        if (playerStats == null)
        {
            FindReferences();
        }

        if (playerStats != null)
        {
            if (playerStatusText != null)
            {
                PlayerStats.FullnessTier tier = playerStats.GetCurrentFullnessTier();
                string tierTag = tier switch
                {
                    PlayerStats.FullnessTier.Hungry => " <color=#FF6644>[Đói: -2 Công, -3 Tốc]</color>",
                    PlayerStats.FullnessTier.Satiated => " <color=#55FF55>[No: +2 Công, +1 Thủ, +2 Tốc]</color>",
                    PlayerStats.FullnessTier.Overstuffed => " <color=#FFCC00>[No Căng: -1 Công, +3 Thủ, -2 Tốc, Hồi Máu]</color>",
                    _ => ""
                };
                playerStatusText.text = $"Máu: <color=#66FF66>{playerStats.currentHealth}/{playerStats.maxHealth}</color>   |   Độ No: <color=#FFAA33>{playerStats.currentHunger}/{playerStats.maxHunger}</color>{tierTag}";
            }

            if (playerBuffsText != null)
            {
                if (playerStats.activeBuffs == null || playerStats.activeBuffs.Count == 0)
                {
                    playerBuffsText.text = "Hiệu ứng: Không có";
                    playerBuffsText.color = new Color(0.7f, 0.7f, 0.7f);
                }
                else
                {
                    System.Text.StringBuilder sb = new System.Text.StringBuilder("Hiệu ứng: ");
                    for (int i = 0; i < playerStats.activeBuffs.Count; i++)
                    {
                        ActiveBuff b = playerStats.activeBuffs[i];
                        if (b != null && b.buff != null)
                        {
                            string sign = b.buffValue > 0 ? "+" : "";
                            string durType = b.buffDurationType switch
                            {
                                FoodData.BuffDurationType.Turn => "Lượt",
                                FoodData.BuffDurationType.Combat => "Trận",
                                FoodData.BuffDurationType.Floor => "Tầng",
                                _ => b.buffDurationType.ToString()
                            };
                            sb.Append($"[{b.buff.buffName} {sign}{b.buffValue} ({b.remainingDuration} {durType})] ");
                        }
                    }
                    playerBuffsText.text = sb.ToString();
                    playerBuffsText.color = new Color(0.6f, 1f, 0.6f);
                }
            }
        }
    }

    private void SetButtonsInteractable(bool interactable)
    {
        if (eatButton != null) eatButton.interactable = interactable;
        if (cookButton != null) cookButton.interactable = interactable;
        if (exerciseButton != null) exerciseButton.interactable = interactable;
        if (restButton != null) restButton.interactable = interactable && (camp == null || camp.CanRest);
        if (continueButton != null) continueButton.interactable = interactable;
        if (returnHomeButton != null) returnHomeButton.interactable = interactable;
    }

    #endregion

}
