using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class KitchenUI
{
    #region AutoBind References
    public void AutoBindReferences()
    {
        if (canvas == null) canvas = GetComponentInParent<Canvas>(true);
        if (kitchenPanel == null)
        {
            Transform p = transform.Find("KitchenOverlay");
            if (p != null) kitchenPanel = p.gameObject;
            else kitchenPanel = gameObject;
        }

        Transform root = transform;

        // Top Header
        if (titleText == null) titleText = root.Find("KitchenOverlay/KitchenWindow/TopHeaderBar/HeaderTitle")?.GetComponent<TextMeshProUGUI>();
        if (closeButton == null) closeButton = root.Find("KitchenOverlay/KitchenWindow/TopHeaderBar/CloseButton")?.GetComponent<Button>();

        // Left Panel
        Transform left = root.Find("KitchenOverlay/KitchenWindow/LeftPanel_Recipes");
        if (left != null)
        {
            if (tabAllBtn == null) tabAllBtn = left.Find("FilterTabBar/Tab_All")?.GetComponent<Button>();
            if (tabRecoveryBtn == null) tabRecoveryBtn = left.Find("FilterTabBar/Tab_Recovery")?.GetComponent<Button>();
            if (tabSpeedBtn == null) tabSpeedBtn = left.Find("FilterTabBar/Tab_Speed")?.GetComponent<Button>();
            if (tabOtherBtn == null) tabOtherBtn = left.Find("FilterTabBar/Tab_Other")?.GetComponent<Button>();

            if (tabAllText == null) tabAllText = tabAllBtn?.GetComponentInChildren<TextMeshProUGUI>();
            if (tabRecoveryText == null) tabRecoveryText = tabRecoveryBtn?.GetComponentInChildren<TextMeshProUGUI>();
            if (tabSpeedText == null) tabSpeedText = tabSpeedBtn?.GetComponentInChildren<TextMeshProUGUI>();
            if (tabOtherText == null) tabOtherText = tabOtherBtn?.GetComponentInChildren<TextMeshProUGUI>();

            if (recipeScrollRect == null) recipeScrollRect = left.Find("RecipeScrollView")?.GetComponent<ScrollRect>();
            if (recipeContent == null) recipeContent = left.Find("RecipeScrollView/Viewport/Content");
            if (recipeCardTemplate == null)
            {
                Transform t = left.Find("RecipeCardTemplate") ?? left.Find("RecipeScrollView/Viewport/Content/RecipeCardTemplate");
                if (t != null) recipeCardTemplate = t.gameObject;
            }
        }

        // Middle Panel
        Transform mid = root.Find("KitchenOverlay/KitchenWindow/MiddlePanel_Stove");
        if (mid != null)
        {
            if (stoveHeaderTag == null) stoveHeaderTag = mid.Find("HeaderTag/TagText")?.GetComponent<TextMeshProUGUI>();
            Transform cs = mid.Find("CookingStage");
            if (cs != null) cookingStageGO = cs.gameObject;
            if (stovePotIcon == null) stovePotIcon = mid.Find("CookingStage/PotIcon")?.GetComponent<Image>();
            if (stoveFireIcon == null) stoveFireIcon = mid.Find("CookingStage/FireIcon")?.GetComponent<Image>();
            if (stoveSubtitleText == null) stoveSubtitleText = mid.Find("CookingStage/StageSubtitle")?.GetComponent<TextMeshProUGUI>();

            // 4 Pot Slots
            Transform pss = mid.Find("PotSlotsSection");
            if (pss != null) potSlotsSectionGO = pss.gameObject;
            Transform slotsRow = mid.Find("PotSlotsSection/SlotsRow");
            if (slotsRow != null)
            {
                for (int i = 0; i < 4; i++)
                {
                    Transform sTrans = slotsRow.Find($"PotSlot_{i}");
                    if (sTrans != null)
                    {
                        if (potSlotUIs[i] == null) potSlotUIs[i] = new PotSlotUI();
                        potSlotUIs[i].rootObject = sTrans.gameObject;
                        potSlotUIs[i].slotButton = sTrans.GetComponent<Button>();
                        potSlotUIs[i].slotBackground = sTrans.GetComponent<Image>();
                        potSlotUIs[i].itemIcon = sTrans.Find("ItemIcon")?.GetComponent<Image>();
                        potSlotUIs[i].countText = sTrans.Find("CountText")?.GetComponent<TextMeshProUGUI>();
                        potSlotUIs[i].highlightBorder = sTrans.Find("HighlightBorder")?.gameObject;
                    }
                }
            }

            // Finished Dish Center Display
            Transform fdc = mid.Find("FinishedDishCenterDisplay");
            if (fdc != null)
            {
                BindFinishedDishComponents(fdc);
            }

            // Progress Bar
            if (progressLabelText == null) progressLabelText = mid.Find("ProgressBarSection/ProgressTitle")?.GetComponent<TextMeshProUGUI>();
            if (progressSlider == null) progressSlider = mid.Find("ProgressBarSection/CookingSlider")?.GetComponent<Slider>();
            if (progressFillImage == null) progressFillImage = mid.Find("ProgressBarSection/CookingSlider/Fill Area/Fill")?.GetComponent<Image>();
            if (progressStatusText == null) progressStatusText = mid.Find("ProgressBarSection/CookingSlider/StatusText")?.GetComponent<TextMeshProUGUI>();

            // Output Preview
            Transform prev = mid.Find("OutputPreviewCard");
            if (prev != null)
            {
                previewCardGO = prev.gameObject;
                if (previewFoodIcon == null) previewFoodIcon = prev.Find("PreviewIconFrame/DishIcon")?.GetComponent<Image>();
                if (previewHeaderLabel == null) previewHeaderLabel = prev.Find("InfoBlock/PreviewHeaderLabel")?.GetComponent<TextMeshProUGUI>();
                if (previewFoodTitle == null) previewFoodTitle = prev.Find("InfoBlock/PreviewDishName")?.GetComponent<TextMeshProUGUI>();
                if (previewFoodStats == null) previewFoodStats = prev.Find("InfoBlock/PreviewDishStats")?.GetComponent<TextMeshProUGUI>();
            }

            // Action Buttons
            if (cookButton == null) cookButton = mid.Find("ActionButtonsRow/CookButton")?.GetComponent<Button>();
            if (cancelPotButton == null) cancelPotButton = mid.Find("ActionButtonsRow/CancelButton")?.GetComponent<Button>();
            if (cookButtonText == null && cookButton != null) cookButtonText = cookButton.GetComponentInChildren<TextMeshProUGUI>();
        }

        // Right Panel
        Transform right = root.Find("KitchenOverlay/KitchenWindow/RightPanel_Backpack");
        if (right != null)
        {
            if (backpackHeaderTag == null) backpackHeaderTag = right.Find("HeaderTag/TagText")?.GetComponent<TextMeshProUGUI>();
            if (backpackSubtitleText == null) backpackSubtitleText = right.Find("BackpackSubtitle")?.GetComponent<TextMeshProUGUI>();
            if (backpackScrollRect == null) backpackScrollRect = right.Find("BackpackScrollView")?.GetComponent<ScrollRect>();
            if (backpackGridContent == null) backpackGridContent = right.Find("BackpackScrollView/Viewport/Content");
            if (sortBackpackButton == null) sortBackpackButton = right.Find("BackpackActionButtonsRow/SortButton")?.GetComponent<Button>();
            if (clearSlotsButton == null) clearSlotsButton = right.Find("BackpackActionButtonsRow/ClearButton")?.GetComponent<Button>();
        }

        // Toast
        if (toastObject == null) toastObject = root.Find("KitchenOverlay/FeedbackToast")?.gameObject;
        if (feedbackToastText == null && toastObject != null) feedbackToastText = toastObject.GetComponentInChildren<TextMeshProUGUI>();

        // Safe auto-sizing across kitchen labels to prevent text overflow
        if (titleText != null) { titleText.enableAutoSizing = true; titleText.fontSizeMin = 14f; }
        if (stoveSubtitleText != null) { stoveSubtitleText.enableAutoSizing = true; stoveSubtitleText.fontSizeMin = 9.5f; }
        if (previewFoodTitle != null) { previewFoodTitle.enableAutoSizing = true; previewFoodTitle.fontSizeMin = 10f; }
        if (previewFoodStats != null) { previewFoodStats.enableAutoSizing = true; previewFoodStats.fontSizeMin = 8.5f; }
        if (backpackSubtitleText != null) { backpackSubtitleText.enableAutoSizing = true; backpackSubtitleText.fontSizeMin = 9.5f; }
        if (feedbackToastText != null) { feedbackToastText.enableAutoSizing = true; feedbackToastText.fontSizeMin = 10f; }
    }

    private void RegisterButtonEvents()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(Close);
        }

        if (tabAllBtn != null)
        {
            tabAllBtn.onClick.RemoveAllListeners();
            tabAllBtn.onClick.AddListener(() => { currentFilter = RecipeFilter.All; RefreshUI(); });
        }
        if (tabRecoveryBtn != null)
        {
            tabRecoveryBtn.onClick.RemoveAllListeners();
            tabRecoveryBtn.onClick.AddListener(() => { currentFilter = RecipeFilter.Recovery; RefreshUI(); });
        }
        if (tabSpeedBtn != null)
        {
            tabSpeedBtn.onClick.RemoveAllListeners();
            tabSpeedBtn.onClick.AddListener(() => { currentFilter = RecipeFilter.Speed; RefreshUI(); });
        }
        if (tabOtherBtn != null)
        {
            tabOtherBtn.onClick.RemoveAllListeners();
            tabOtherBtn.onClick.AddListener(() => { currentFilter = RecipeFilter.Other; RefreshUI(); });
        }

        if (cookButton != null)
        {
            cookButton.onClick.RemoveAllListeners();
            cookButton.onClick.AddListener(OnCookButtonClicked);
        }

        if (finishedDishClaimBtn != null)
        {
            finishedDishClaimBtn.onClick.RemoveAllListeners();
            finishedDishClaimBtn.onClick.AddListener(ClaimCookedFood);
        }

        if (cancelPotButton != null)
        {
            cancelPotButton.onClick.RemoveAllListeners();
            cancelPotButton.onClick.AddListener(OnCancelButtonClicked);
        }

        if (sortBackpackButton != null)
        {
            sortBackpackButton.onClick.RemoveAllListeners();
            sortBackpackButton.onClick.AddListener(SortBackpack);
        }

        if (clearSlotsButton != null)
        {
            clearSlotsButton.onClick.RemoveAllListeners();
            clearSlotsButton.onClick.AddListener(ReturnAllPotItemsToBackpack);
        }
    }
    #endregion
}
