using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interactive, Step-by-Step Combat Tutorial Overlay.
/// Guides the player during their first dungeon combat encounter:
/// Phase 1: 3 AP (Action Points) & Eating Food for Speed Buff (Points to [EAT] button).
/// Phase 2: Selecting Targets & Attacking (Points to [ATTACK] button & Enemy).
/// Phase 3: Enemy Intent Reading & Defending (Guarantees enemy Attack intent, points to [DEFEND] / [END TURN]).
/// Phase 4: Enemy Turn & Block verification (Observes shield absorbing incoming attack).
/// Phase 5: Counterattack & Victory (Points to [ATTACK] to finish off the enemy).
/// </summary>
public class CombatTutorialGuide : MonoBehaviour
{
    public static CombatTutorialGuide Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    public enum CombatPhase
    {
        None,
        IntroAndAttack,
        DefendIncoming,
        EatAndBuff,
        EnemyTurnWatch,
        FinishTheFight,
        Finished
    }

    public enum CombatAction
    {
        None,
        Attack,
        Defend,
        Eat,
        EndTurn
    }

    public CombatPhase CurrentPhase => currentPhase;
    public bool HasPlayerDefended => hasPlayerDefendedInTutorial;
    public bool IsTutorialActive => currentPhase != CombatPhase.None && currentPhase != CombatPhase.Finished;

    public bool IsActionAllowed(CombatAction action)
    {
        if (!IsTutorialActive) return true;

        switch (currentPhase)
        {
            case CombatPhase.IntroAndAttack:
                return action == CombatAction.Attack;

            case CombatPhase.DefendIncoming:
                return action == CombatAction.Defend;

            case CombatPhase.EatAndBuff:
                if (!hasPlayerEatenInTutorial)
                {
                    if (action == CombatAction.Eat) return true;
                    // Safety net: if player has already eaten this turn, or has no edible food, allow EndTurn to progress
                    if (combatManager != null && (combatManager.hasEatenThisTurn || !HasAnyEdibleFood()))
                        return action == CombatAction.EndTurn;
                    return false;
                }
                else
                {
                    return action == CombatAction.EndTurn;
                }

            case CombatPhase.EnemyTurnWatch:
                return false;

            case CombatPhase.FinishTheFight:
                // Allow all actions freely in final phase to finish off the enemy
                return true;

            default:
                return true;
        }
    }

    private CombatUI combatUI;
    private CombatManager combatManager;
    private CombatPhase currentPhase = CombatPhase.None;

    public const string CombatTutorialDoneKey = "HarvestHollow_CombatTutorial_Completed";

    [Header("Runtime State")]
    private bool hasPlayerDefendedInTutorial = false;
    private bool hasPlayerEatenInTutorial = false;
    private EnemyStats currentTutorialEnemy;
    private RectTransform cachedEatButtonRT;
    private RectTransform cachedEndTurnButtonRT;
    private Transform cachedFirstFoodTransform;
    private RectTransform cachedFirstFoodRT;

    [Header("UI Elements")]
    private GameObject canvasRootGO;
    private GameObject overlayRootGO;
    private RectTransform bannerCardRT;
    private TextMeshProUGUI bannerBadgeText;
    private TextMeshProUGUI bannerTitleText;
    private TextMeshProUGUI bannerBodyText;
    private TextMeshProUGUI bannerKeyPromptText;
    private Button skipButton;

    private GameObject pointerGO;
    private RectTransform pointerRT;
    private TextMeshProUGUI pointerBadgeText;
    private RectTransform currentPointedTarget;

    public static void EnsureInitialized(CombatUI ui)
    {
        if (ui == null) return;

        // Only run if not yet completed
        if (PlayerPrefs.GetInt(CombatTutorialDoneKey, 0) == 1) return;

        // Ensure combat tutorial only runs on Floor 0 (the dedicated tutorial floor)
        int currentFloor = 1;
        if (WaveManager.Instance != null)
        {
            currentFloor = WaveManager.Instance.CurrentFloorNumber;
        }
        else if (ProgressionManager.Instance != null)
        {
            currentFloor = ProgressionManager.Instance.currentFloor;
        }
        if (currentFloor != 0) return;

        if (Instance == null)
        {
            Instance = Object.FindFirstObjectByType<CombatTutorialGuide>(FindObjectsInactive.Include);
            if (Instance == null)
            {
                Instance = ui.GetComponent<CombatTutorialGuide>();
                if (Instance == null)
                {
                    Instance = ui.gameObject.AddComponent<CombatTutorialGuide>();
                }
            }
            Instance.Initialize(ui);
        }
        else
        {
            Instance.Initialize(ui);
        }
    }

    public static void Cleanup()
    {
        if (Instance != null)
        {
            Instance.DismissGuide();
            Destroy(Instance);
            Instance = null;
        }
    }

    public void Initialize(CombatUI ui)
    {
        UnsubscribeCombatEvents();
        combatUI = ui;
        combatManager = ui.combatManager != null ? ui.combatManager : Object.FindFirstObjectByType<CombatManager>();

        if (combatManager != null)
        {
            combatManager.OnCombatStarted += HandleCombatStarted;
            combatManager.OnCombatEnded += HandleCombatEnded;
            combatManager.OnTurnChanged += HandleTurnChanged;
            combatManager.OnPlayerEatAction += HandlePlayerEat;
            combatManager.OnPlayerAttackAction += HandlePlayerAttack;
            combatManager.OnPlayerDefendAction += HandlePlayerDefend;
            combatManager.OnPlayerEndTurnAction += HandlePlayerEndTurn;
        }

        ConstructUI();

        // Start dormant; tutorial only begins when combat actually starts via HandleCombatStarted
        currentPhase = CombatPhase.None;
        if (overlayRootGO != null) overlayRootGO.SetActive(false);
        if (pointerGO != null) pointerGO.SetActive(false);
    }

    private void UnsubscribeCombatEvents()
    {
        if (combatManager != null)
        {
            combatManager.OnCombatStarted -= HandleCombatStarted;
            combatManager.OnCombatEnded -= HandleCombatEnded;
            combatManager.OnTurnChanged -= HandleTurnChanged;
            combatManager.OnPlayerEatAction -= HandlePlayerEat;
            combatManager.OnPlayerAttackAction -= HandlePlayerAttack;
            combatManager.OnPlayerDefendAction -= HandlePlayerDefend;
            combatManager.OnPlayerEndTurnAction -= HandlePlayerEndTurn;
        }
    }

    private void OnDestroy()
    {
        UnsubscribeCombatEvents();
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (currentPhase == CombatPhase.None || currentPhase == CombatPhase.Finished) return;

        // ESC to dismiss / skip combat tutorial (do not skip if food panel or another modal is active)
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (UIEscapeManager.IsEscapeConsumedThisFrame() || UIEscapeManager.IsAnyModalUIOpen())
            {
                return;
            }
            UIEscapeManager.ConsumeEscape();
            SkipTutorial();
            return;
        }

        // Phase 3 dynamic pointer: track Eat button vs first Food item inside food panel vs End Turn
        if (currentPhase == CombatPhase.EatAndBuff)
        {
            if (!hasPlayerEatenInTutorial)
            {
                if (combatUI != null && combatUI.foodPanel != null && combatUI.foodPanel.activeSelf)
                {
                    if (combatUI.foodListContainer != null && combatUI.foodListContainer.childCount > 0)
                    {
                        Transform firstItem = null;
                        for (int c = 0; c < combatUI.foodListContainer.childCount; c++)
                        {
                            Transform child = combatUI.foodListContainer.GetChild(c);
                            if (child != null && child.gameObject.activeInHierarchy)
                            {
                                firstItem = child;
                                break;
                            }
                        }

                        if (firstItem != null)
                        {
                            if (cachedFirstFoodTransform != firstItem)
                            {
                                cachedFirstFoodTransform = firstItem;
                                cachedFirstFoodRT = firstItem.GetComponent<RectTransform>();
                            }
                            if (currentPointedTarget != cachedFirstFoodRT)
                            {
                                PointToButton(cachedFirstFoodRT, "[CLICK ĂN SÚP]");
                            }
                        }
                    }
                }
                else
                {
                    if (cachedEatButtonRT == null && combatUI != null && combatUI.eatButton != null)
                        cachedEatButtonRT = combatUI.eatButton.GetComponent<RectTransform>();
                    if (currentPointedTarget != cachedEatButtonRT)
                    {
                        PointToButton(cachedEatButtonRT, "[EAT] ĂN SÚP (Phím 3)");
                    }
                }
            }
            else
            {
                if (cachedEndTurnButtonRT == null && combatUI != null && combatUI.endTurnButton != null)
                    cachedEndTurnButtonRT = combatUI.endTurnButton.GetComponent<RectTransform>();
                if (currentPointedTarget != cachedEndTurnButtonRT)
                {
                    PointToButton(cachedEndTurnButtonRT, "[KẾT THÚC LƯỢT] (Space)");
                }
            }
        }

        // Animate floating spotlight pointer
        if (pointerGO != null && pointerGO.activeSelf && currentPointedTarget != null && currentPointedTarget.gameObject.activeInHierarchy)
        {
            float bob = Mathf.Sin(Time.time * 6f) * 6f;
            Vector3 targetScreenPos = currentPointedTarget.position + new Vector3(0, 52f + bob, 0);
            pointerRT.position = targetScreenPos;
        }
        else if (pointerGO != null && pointerGO.activeSelf && (currentPointedTarget == null || !currentPointedTarget.gameObject.activeInHierarchy))
        {
            pointerGO.SetActive(false);
        }
    }

    private EnemyStats GetActiveEnemy()
    {
        if (currentTutorialEnemy != null && currentTutorialEnemy.currentHealth > 0)
            return currentTutorialEnemy;

        if (combatUI != null && combatUI.targetSelector != null && combatUI.targetSelector.selectedEnemy != null)
            return combatUI.targetSelector.selectedEnemy;

        if (combatManager != null && combatManager.enemies != null)
        {
            foreach (var e in combatManager.enemies)
            {
                if (e != null && e.currentHealth > 0) return e;
            }
        }
        return null;
    }

    private void EnsureEnemyAttackIntent(bool lockIntent = true)
    {
        if (combatManager == null || combatManager.enemies == null) return;

        foreach (var enemy in combatManager.enemies)
        {
            if (enemy != null && enemy.currentHealth > 0)
            {
                currentTutorialEnemy = enemy;
                enemy.ForceIntent(EnemyData.EnemyIntent.Attack, lockIntent);

                if (combatUI != null && combatUI.targetSelector != null && combatUI.targetSelector.selectedEnemy == enemy)
                {
                    combatUI.UpdateTargetInfo(enemy);
                }
            }
        }
    }

    private void HandleCombatStarted()
    {
        if (PlayerPrefs.GetInt(CombatTutorialDoneKey, 0) == 1) return;
        if (combatManager != null && combatManager.isAmbushCurrent) return;

        // Ensure combat tutorial only runs on Floor 0 (the dedicated tutorial floor)
        int currentFloor = 1;
        if (WaveManager.Instance != null)
        {
            currentFloor = WaveManager.Instance.CurrentFloorNumber;
        }
        else if (ProgressionManager.Instance != null)
        {
            currentFloor = ProgressionManager.Instance.currentFloor;
        }
        if (currentFloor != 0) return;

        // Ensure DungeonTutorialController hides any entrance or stage banners
        DungeonTutorialController.Instance?.HideBanner();
        DungeonTutorialController.Instance?.HidePointer();

        EnsureEnemyAttackIntent(lockIntent: true);
        hasPlayerDefendedInTutorial = false;
        hasPlayerEatenInTutorial = false;
        if (currentPhase == CombatPhase.None)
        {
            SetPhase(CombatPhase.IntroAndAttack);
        }
    }

    private bool HasAnyEdibleFood()
    {
        PlayerStats ps = combatUI != null && combatUI.playerStats != null
            ? combatUI.playerStats
            : Object.FindFirstObjectByType<PlayerStats>();
        if (ps == null || ps.itemContainer == null) return false;

        for (int i = 0; i < ps.itemContainer.itemSlots.Length; i++)
        {
            var slot = ps.itemContainer.itemSlots[i];
            if (slot != null && slot.itemData != null && slot.amount > 0)
            {
                if (slot.itemData is FoodData || slot.itemData.itemType == ItemData.ItemType.Food || slot.itemData.itemType == ItemData.ItemType.Produce)
                    return true;
            }
        }
        return false;
    }

    private void EnsurePlayerHasTutorialFood()
    {
        PlayerStats ps = combatUI != null && combatUI.playerStats != null
            ? combatUI.playerStats
            : Object.FindFirstObjectByType<PlayerStats>();

        if (ps == null || ps.itemContainer == null) return;

        // Check if player has any food or produce
        for (int i = 0; i < ps.itemContainer.itemSlots.Length; i++)
        {
            var slot = ps.itemContainer.itemSlots[i];
            if (slot != null && slot.itemData != null && slot.amount > 0)
            {
                if (slot.itemData is FoodData || slot.itemData.itemType == ItemData.ItemType.Food || slot.itemData.itemType == ItemData.ItemType.Produce)
                {
                    return; // Player already has food!
                }
            }
        }

        // If no food in bag, grant Carrot Soup
        FoodData soup = null;
#if UNITY_EDITOR
        soup = UnityEditor.AssetDatabase.LoadAssetAtPath<FoodData>("Assets/_Assets/ScriptableObjects/Food/Data/Combo/Carrot soup.asset");
#endif
        if (soup == null && RuntimeAssetRegistry.Instance != null)
        {
            soup = RuntimeAssetRegistry.Instance.tutorialCarrotSoup;
        }
        if (soup == null)
        {
            FoodData[] allFoods = GameAssetHelper.LoadAll<FoodData>();
            for (int i = 0; i < allFoods.Length; i++)
            {
                if (allFoods[i] == null) continue;
                string n = allFoods[i].name.ToLower();
                if (n.Contains("carrot") && n.Contains("soup"))
                {
                    soup = allFoods[i];
                    break;
                }
            }
            if (soup == null)
            {
                for (int i = 0; i < allFoods.Length; i++)
                {
                    if (allFoods[i] == null) continue;
                    string n = allFoods[i].name.ToLower();
                    if (n.Contains("soup") && !n.Contains("bone") && !n.Contains("monster"))
                    {
                        soup = allFoods[i];
                        break;
                    }
                }
            }
            if (soup == null && allFoods.Length > 0) soup = allFoods[0];
        }

        if (soup != null)
        {
            bool added = ps.itemContainer.AddItem(soup, 1);
            if (!added && ps.itemContainer.itemSlots.Length > 0)
            {
                // Bag was completely full! Replace slot 0 with soup so tutorial is never blocked
                ps.itemContainer.itemSlots[0].itemData = soup;
                ps.itemContainer.itemSlots[0].amount = 1;
            }
        }
    }

    public void SetPhase(CombatPhase phase)
    {
        currentPhase = phase;
        ConstructUI();

        if (canvasRootGO != null && !canvasRootGO.activeSelf) canvasRootGO.SetActive(true);
        if (overlayRootGO != null) overlayRootGO.SetActive(true);

        switch (currentPhase)
        {
            case CombatPhase.IntroAndAttack:
                EnsurePlayerHasTutorialFood();

                // Set hunger to 50 so consuming +25 soup brings hunger to 75 (safely inside Satiated 30%-79% tier, avoiding the >=80% Overstuffed speed penalty)
                PlayerStats tutPs = combatUI != null && combatUI.playerStats != null
                    ? combatUI.playerStats
                    : Object.FindFirstObjectByType<PlayerStats>();
                if (tutPs != null)
                {
                    if (tutPs.currentHunger > 50)
                    {
                        tutPs.currentHunger = 50;
                        tutPs.CheckFullnessTierTransition(false);
                    }
                    if (combatUI != null)
                    {
                        combatUI.InvalidateHUDCache();
                        combatUI.UpdatePlayerHUD();
                    }
                }

                if (bannerBadgeText != null) bannerBadgeText.text = "HƯỚNG DẪN CHIẾN ĐẤU [1/4]";
                if (bannerTitleText != null)
                {
                    bannerTitleText.text = "<color=#FFD700>TỔNG QUAN CHIẾN ĐẤU & TẤN CÔNG (3 AP)</color>";
                }
                if (bannerBodyText != null)
                {
                    bannerBodyText.text = "Chào mừng bạn đến trận chiến đầu tiên! Hãy nắm vững cơ chế cốt lõi:\n" +
                                          "1. <b>Điểm AP (3 AP/lượt):</b> Bạn có 3 AP mỗi hiệp để phối hợp Tấn Công [1], Phòng Thủ [2] và Dùng Thức Ăn [3].\n" +
                                          "2. <b>Tốc Độ (Speed):</b> Đầu mỗi hiệp, bên có Tốc cao hơn sẽ ĐI TRƯỚC! (Bạn có Tốc độ cao hơn nên được đánh trước).\n" +
                                          "3. <b>Ý Định Kẻ Địch:</b> Dòng chữ 'TẤN CÔNG' màu đỏ trên đầu Slime cho biết nó sắp tấn công bạn.\n" +
                                          "Giờ hãy bấm <color=#FF5555><b>[TẤN CÔNG] (Phím 1)</b></color> (tốn 1 AP) để tung đòn đánh mở màn!";
                }
                if (bannerKeyPromptText != null) bannerKeyPromptText.text = "Bấm [TẤN CÔNG] (Phím 1)";
                PointToButton(combatUI != null && combatUI.attackButton != null ? combatUI.attackButton.GetComponent<RectTransform>() : null, "[TẤN CÔNG] (1 AP)");
                break;

            case CombatPhase.DefendIncoming:
                EnsureEnemyAttackIntent(lockIntent: true);
                if (bannerBadgeText != null) bannerBadgeText.text = "HƯỚNG DẪN CHIẾN ĐẤU [2/4]";
                if (bannerTitleText != null)
                {
                    bannerTitleText.text = "<color=#5599FF>ĐỌC Ý ĐỊNH ĐỊCH & PHÒNG THỦ</color>";
                }
                if (bannerBodyText != null)
                {
                    bannerBodyText.text = "Đòn đánh chính xác! Nhưng chú ý: Dòng chữ trên đầu quái vật cảnh báo nó sẽ <color=#FF5555><b>Tấn Công (6 Sát Thương)</b></color> khi hết lượt!\n" +
                                          "Hãy bấm <color=#5599FF><b>[PHÒNG THỦ] (Phím 2)</b></color> (tốn 1 AP) để tạo ra <color=#5599FF><b>+5 Giáp Ảo</b></color> hấp thụ toàn bộ đòn đánh của nó!";
                }
                if (bannerKeyPromptText != null) bannerKeyPromptText.text = "Bấm [PHÒNG THỦ] (Phím 2) nhận +5 Giáp Ảo";
                PointToButton(combatUI != null && combatUI.defendButton != null ? combatUI.defendButton.GetComponent<RectTransform>() : null, "[PHÒNG THỦ] (+5 GIÁP ẢO)");
                break;

            case CombatPhase.EatAndBuff:
                if (bannerBadgeText != null) bannerBadgeText.text = "HƯỚNG DẪN CHIẾN ĐẤU [3/4]";
                if (bannerTitleText != null)
                {
                    bannerTitleText.text = "<color=#FFA500>THỨC ĂN: HỒI PHỤC & BUFF TỐC ĐỘ</color>";
                }
                if (bannerBodyText != null)
                {
                    bannerBodyText.text = "Giáp Ảo (+5) đã sẵn sàng! Bạn còn 1 AP cuối cùng của lượt:\n" +
                                          "- Thức ăn giúp hồi HP, tăng Độ No vào mốc <color=#50FA7B><b>'No Nê' (30%-79%)</b></color> và cấp Buff Tốc Độ cho các hiệp sau!\n" +
                                          "Hãy bấm <color=#FFA500><b>[ĂN] (Phím 3)</b></color> dùng bát Súp Cà Rốt để hồi phục thể lực và giữ vững quyền đi trước cho hiệp sau.\n" +
                                          "Sau khi ăn xong, bấm <color=#FFA500><b>[KẾT THÚC LƯỢT] (Space)</b></color> để nhường lượt cho quái vật!";
                }
                if (bannerKeyPromptText != null) bannerKeyPromptText.text = "Bấm [ĂN] (Phím 3) -> Chọn Súp Cà Rốt";
                PointToButton(combatUI != null && combatUI.eatButton != null ? combatUI.eatButton.GetComponent<RectTransform>() : null, "[ĂN] ĂN SÚP (+2 TỐC ĐỘ)");
                break;

            case CombatPhase.EnemyTurnWatch:
                if (bannerBadgeText != null) bannerBadgeText.text = "LƯỢT QUÁI VẬT";
                if (bannerTitleText != null)
                {
                    bannerTitleText.text = "<color=#FFA500>QUÁI VẬT ĐANG HÀNH ĐỘNG...</color>";
                }
                if (bannerBodyText != null)
                {
                    bannerBodyText.text = "Quan sát quái vật lao đến tấn công: Giáp Ảo kết hợp Phòng Thủ sẽ hấp thụ hoàn toàn đòn đánh mà bạn không mất giọt máu nào!";
                }
                if (bannerKeyPromptText != null) bannerKeyPromptText.text = "Quan sát Giáp Ảo hấp thụ sát thương";
                PointToButton(null, "");
                break;

            case CombatPhase.FinishTheFight:
                if (bannerBadgeText != null) bannerBadgeText.text = "HƯỚNG DẪN CHIẾN ĐẤU [4/4]";
                if (bannerTitleText != null)
                {
                    bannerTitleText.text = "<color=#00FF7F>HIỆP MỚI: KẾT LIỄU QUÁI VẬT</color>";
                }
                if (bannerBodyText != null)
                {
                    if (hasPlayerDefendedInTutorial)
                    {
                        bannerBodyText.text = "Hiệp mới bắt đầu! Nhờ Buff Tốc Độ và mốc No Nê, bạn giữ vững quyền ra đòn trước với 3 AP hồi đầy. Hãy bấm <color=#FF5555><b>[TẤN CÔNG] (Phím 1)</b></color> để kết liễu quái vật!";
                    }
                    else
                    {
                        bannerBodyText.text = "Quái vật vừa tấn công bạn! Lần sau nhớ dùng [PHÒNG THỦ] để nhận Giáp Ảo chặn sát thương nhé. Giờ hãy bấm <color=#FF5555><b>[TẤN CÔNG] (Phím 1)</b></color> để kết liễu nó!";
                    }
                }
                if (bannerKeyPromptText != null) bannerKeyPromptText.text = "Bấm [TẤN CÔNG] (Phím 1) để kết liễu";
                PointToButton(combatUI != null && combatUI.attackButton != null ? combatUI.attackButton.GetComponent<RectTransform>() : null, "[TẤN CÔNG] KẾT LIỄU!");
                break;

            case CombatPhase.Finished:
                DismissGuide();
                break;
        }

        if (combatUI != null)
        {
            combatUI.InvalidateHUDCache();
            combatUI.UpdateActionButtons();
        }
    }

    private void PointToButton(RectTransform targetRT, string label)
    {
        currentPointedTarget = targetRT;
        if (pointerGO == null) return;

        if (targetRT != null)
        {
            if (canvasRootGO != null && !canvasRootGO.activeSelf) canvasRootGO.SetActive(true);
            pointerGO.SetActive(true);
            if (pointerBadgeText != null) pointerBadgeText.text = label;
        }
        else
        {
            pointerGO.SetActive(false);
        }
    }

    private void HandlePlayerEat(ItemData food)
    {
        if (currentPhase == CombatPhase.EatAndBuff)
        {
            hasPlayerEatenInTutorial = true;
            if (combatUI != null && combatUI.foodPanel != null && combatUI.foodPanel.activeSelf)
            {
                combatUI.foodPanel.SetActive(false);
            }

            if (bannerTitleText != null)
            {
                bannerTitleText.text = "<color=#50FA7B>ĐÃ NHẬN BUFF: HÃY KẾT THÚC LƯỢT</color>";
            }
            if (bannerBodyText != null)
            {
                bannerBodyText.text = "Xuất sắc! Bạn đã hồi máu, tăng Độ No và nhận Buff Tốc Độ cho hiệp sau.\n" +
                                      "Bây giờ hãy bấm <color=#FFA500><b>[KẾT THÚC LƯỢT] (Phím Cách)</b></color> để nhường lượt cho quái vật đánh vào Giáp Ảo của bạn!";
            }
            if (bannerKeyPromptText != null) bannerKeyPromptText.text = "Bấm [KẾT THÚC LƯỢT] (Phím Space)";
            PointToButton(combatUI != null && combatUI.endTurnButton != null ? combatUI.endTurnButton.GetComponent<RectTransform>() : null, "[KẾT THÚC LƯỢT]");

            if (combatUI != null)
            {
                combatUI.InvalidateHUDCache();
                combatUI.UpdateActionButtons();
            }
        }
    }

    private void HandlePlayerAttack(EnemyStats target, int damage)
    {
        if (currentPhase == CombatPhase.IntroAndAttack)
        {
            SetPhase(CombatPhase.DefendIncoming);
        }
        else if (currentPhase == CombatPhase.FinishTheFight)
        {
            if (target != null && target.currentHealth > 0)
            {
                if (bannerBodyText != null)
                {
                    bannerBodyText.text = "Đòn đánh chính xác! Tiếp tục bấm <color=#FF5555><b>[TẤN CÔNG]</b></color> để dứt điểm quái vật!";
                }
            }
        }
    }

    private void HandlePlayerDefend()
    {
        if (currentPhase == CombatPhase.DefendIncoming)
        {
            hasPlayerDefendedInTutorial = true;
            SetPhase(CombatPhase.EatAndBuff);
        }
    }

    private void HandlePlayerEndTurn()
    {
        if (currentPhase == CombatPhase.EatAndBuff || currentPhase == CombatPhase.DefendIncoming)
        {
            SetPhase(CombatPhase.EnemyTurnWatch);
        }
    }

    private void HandleTurnChanged(CombatManager.Turn turn)
    {
        if (turn == CombatManager.Turn.Player)
        {
            if (currentPhase == CombatPhase.EnemyTurnWatch || currentPhase == CombatPhase.EatAndBuff || currentPhase == CombatPhase.DefendIncoming)
            {
                SetPhase(CombatPhase.FinishTheFight);
            }
        }
    }

    private void HandleCombatEnded()
    {
        PlayerPrefs.SetInt(CombatTutorialDoneKey, 1);
        PlayerPrefs.Save();
        TutorialManager.Instance?.NotifyCombatFinished();
        DismissGuide();
    }

    public void SkipTutorial()
    {
        PlayerPrefs.SetInt(CombatTutorialDoneKey, 1);
        PlayerPrefs.Save();
        TutorialManager.Instance?.NotifyCombatFinished();
        DismissGuide();
    }

    private void DismissGuide()
    {
        currentPhase = CombatPhase.Finished;
        if (overlayRootGO != null) overlayRootGO.SetActive(false);
        if (pointerGO != null) pointerGO.SetActive(false);
        if (combatUI != null)
        {
            combatUI.InvalidateHUDCache();
            combatUI.UpdateActionButtons();
        }
    }

    #region Scene UI Binding
    private void ConstructUI()
    {
        if (overlayRootGO != null && bannerTitleText != null && pointerGO != null) return;

        if (DungeonTutorialController.Instance != null && DungeonTutorialController.Instance.overlayCanvasGO != null)
        {
            canvasRootGO = DungeonTutorialController.Instance.overlayCanvasGO;
        }
        if (canvasRootGO == null)
        {
            canvasRootGO = GameObject.Find("[DungeonTutorialCanvas]") ?? GameObject.Find("DungeonTutorialCanvas");
        }
        if (canvasRootGO == null)
        {
            Canvas[] all = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && (all[i].name == "[DungeonTutorialCanvas]" || all[i].name == "DungeonTutorialCanvas"))
                {
                    canvasRootGO = all[i].gameObject;
                    break;
                }
            }
        }

        if (canvasRootGO == null) return;

        Transform root = canvasRootGO.transform;
        Transform bannerT = root.Find("DungeonTutorialBanner");
        if (bannerT != null)
        {
            overlayRootGO = bannerT.gameObject;
            bannerCardRT = bannerT.GetComponent<RectTransform>();
            Transform plate = bannerT.Find("DarkPlate") ?? bannerT;
            bannerBadgeText = plate.Find("Badge")?.GetComponent<TextMeshProUGUI>();
            bannerTitleText = plate.Find("Title")?.GetComponent<TextMeshProUGUI>();
            bannerBodyText = plate.Find("Instruction")?.GetComponent<TextMeshProUGUI>();
            bannerKeyPromptText = plate.Find("KeyPrompt")?.GetComponent<TextMeshProUGUI>();
            skipButton = plate.Find("CloseButton")?.GetComponent<Button>();
            if (skipButton != null)
            {
                skipButton.onClick.RemoveListener(SkipTutorial);
                skipButton.onClick.AddListener(SkipTutorial);
            }
        }

        Transform ptrT = root.Find("TutorialPointer");
        if (ptrT != null)
        {
            pointerGO = ptrT.gameObject;
            pointerRT = ptrT.GetComponent<RectTransform>();
            pointerBadgeText = (ptrT.Find("Plate/BadgeText") ?? ptrT.Find("BadgeText"))?.GetComponent<TextMeshProUGUI>();

            // Ensure pointer never blocks clicks on buttons underneath it
            Button ptrBtn = ptrT.GetComponent<Button>();
            if (ptrBtn != null) ptrBtn.enabled = false;
        }

        // Disable raycastTarget on all tutorial graphics except CloseButton so panels/pointers never block player clicks
        Graphic closeGraphic = skipButton != null ? skipButton.targetGraphic : null;
        Graphic[] allGraphics = canvasRootGO.GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < allGraphics.Length; i++)
        {
            if (allGraphics[i] != null && allGraphics[i] != closeGraphic)
            {
                allGraphics[i].raycastTarget = false;
            }
        }
    }
    #endregion
}
