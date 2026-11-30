using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class KitchenUI
{
    #region Auto-Fill Recipe
    public void AutoFillRecipe(RecipeData recipe)
    {
        if (recipe == null || backpackContainer == null || CookingManager.Instance == null) return;

        if (currentStation == null) currentStation = KitchenStation.Instance;
        if (currentStation != null && currentStation.hasCompletedFood)
        {
            ShowToast("<color=#FFAA00>Hãy nhận món ăn đã nấu xong trước khi nấu món mới!</color>");
            return;
        }

        if (currentStation != null && currentStation.isCooking)
        {
            ShowToast("<color=#FFAA00>Bếp đang nấu! Vui lòng chờ nấu xong trước khi cho thêm nguyên liệu.</color>");
            return;
        }

        if (ProgressionManager.Instance != null && !ProgressionManager.Instance.IsRecipeUnlocked(recipe))
        {
            ShowToast($"<color=#FF6666>Công thức {recipe.DisplayName} đang bị khóa! Hãy tự thử nghiệm nấu đủ 4 ô nguyên liệu trên bếp để khám phá.</color>");
            return;
        }

        bool hadPotItems = potSlots.Count > 0;
        if (hadPotItems)
        {
            ReturnAllPotItemsToBackpack(refreshUI: false);
        }

        if (!CookingManager.Instance.CanCook(recipe, backpackContainer, chestContainer))
        {
            ShowToast($"Không đủ nguyên liệu để nấu <color=#FFAA00>{recipe.DisplayName}</color>!");
            if (hadPotItems) RefreshUI();
            return;
        }

        // Support Don't Starve-style Category Recipes (e.g. 3 Veggies + 1 Meat)
        if (recipe.isCategoryRecipe)
        {
            bool usedChestForCategory = false;
            isInternalUpdating = true;
            try
            {
                int meatNeeded = recipe.requiredMeatCount;
                int veggieNeeded = recipe.requiredVeggieCount;

                ItemContainer[] sources = chestContainer != null
                    ? new ItemContainer[] { backpackContainer, chestContainer }
                    : new ItemContainer[] { backpackContainer };

                // 1. Gather meat ingredients
                for (int c = 0; c < sources.Length && meatNeeded > 0; c++)
                {
                    ItemContainer cont = sources[c];
                    if (cont == null || cont.itemSlots == null) continue;

                    for (int s = 0; s < cont.itemSlots.Length && meatNeeded > 0; s++)
                    {
                        ItemSlot slot = cont.itemSlots[s];
                        if (slot != null && slot.itemData != null && slot.amount > 0 && CookingManager.IsMeatIngredient(slot.itemData))
                        {
                            ItemData meatItem = slot.itemData;
                            int take = Mathf.Min(meatNeeded, slot.amount);
                            for (int t = 0; t < take && potSlots.Count < MAX_POT_SLOTS; t++)
                            {
                                cont.RemoveItem(meatItem, 1);
                                if (cont == chestContainer) usedChestForCategory = true;
                                potSlots.Add(new ItemSlot { itemData = meatItem, amount = 1 });
                                meatNeeded--;
                            }
                        }
                    }
                }

                // 2. Gather veggie ingredients
                for (int c = 0; c < sources.Length && veggieNeeded > 0; c++)
                {
                    ItemContainer cont = sources[c];
                    if (cont == null || cont.itemSlots == null) continue;

                    for (int s = 0; s < cont.itemSlots.Length && veggieNeeded > 0; s++)
                    {
                        ItemSlot slot = cont.itemSlots[s];
                        if (slot != null && slot.itemData != null && slot.amount > 0 && CookingManager.IsVeggieIngredient(slot.itemData))
                        {
                            ItemData veggieItem = slot.itemData;
                            int take = Mathf.Min(veggieNeeded, slot.amount);
                            for (int t = 0; t < take && potSlots.Count < MAX_POT_SLOTS; t++)
                            {
                                cont.RemoveItem(veggieItem, 1);
                                if (cont == chestContainer) usedChestForCategory = true;
                                potSlots.Add(new ItemSlot { itemData = veggieItem, amount = 1 });
                                veggieNeeded--;
                            }
                        }
                    }
                }
            }
            finally
            {
                isInternalUpdating = false;
            }

            if (usedChestForCategory && chestContainer != null)
            {
                chestContainer.NotifyChange();
                HomeChest.SaveContainer(chestContainer);
            }
            PlayerStats.Instance?.SaveBackpack(false);

            ShowToast($"Đã tự điền nguyên liệu cho: <color=#88FF88>{recipe.DisplayName}</color>!");
            RefreshUI();
            return;
        }

        if (recipe.ingredients == null || recipe.ingredients.Length == 0)
        {
            RefreshUI();
            return;
        }

        // Calculate total items required across all ingredients
        int totalRequired = 0;
        for (int i = 0; i < recipe.ingredients.Length; i++)
        {
            var req = recipe.ingredients[i];
            if (req != null && req.item != null && req.amount > 0)
            {
                totalRequired += req.amount;
            }
        }

        if (totalRequired > MAX_POT_SLOTS)
        {
            ShowToast($"Công thức cần {totalRequired} nguyên liệu, vượt quá {MAX_POT_SLOTS} ô nồi nấu!");
            return;
        }

        // 1. Transfer required ingredients from backpack (and chest if needed) to pot (each slot holds 1 ingredient)
        bool usedChest = false;
        isInternalUpdating = true;
        try
        {
            for (int i = 0; i < recipe.ingredients.Length; i++)
            {
                ItemRequirement req = recipe.ingredients[i];
                if (req == null || req.item == null || req.amount <= 0) continue;

                for (int count = 0; count < req.amount; count++)
                {
                    if (potSlots.Count < MAX_POT_SLOTS)
                    {
                        if (backpackContainer.HasItem(req.item, 1))
                        {
                            backpackContainer.RemoveItem(req.item, 1);
                            potSlots.Add(new ItemSlot { itemData = req.item, amount = 1 });
                        }
                        else if (chestContainer != null && chestContainer.HasItem(req.item, 1))
                        {
                            chestContainer.RemoveItem(req.item, 1);
                            usedChest = true;
                            potSlots.Add(new ItemSlot { itemData = req.item, amount = 1 });
                        }
                    }
                }
            }
        }
        finally
        {
            isInternalUpdating = false;
        }

        if (usedChest && chestContainer != null)
        {
            chestContainer.NotifyChange();
            HomeChest.SaveContainer(chestContainer);
        }
        PlayerStats.Instance?.SaveBackpack(false);

        ShowToast($"Đã tự điền nguyên liệu cho: <color=#88FF88>{recipe.DisplayName}</color>!");
        RefreshUI();
    }
    #endregion
    #region UI Rendering & Refresh
    public void RefreshUI()
    {
        RefreshPotSlots();
        RefreshCenterCompletedDish();
        RefreshOutputPreview();
        RefreshRecipeNotebook();
        RefreshBackpackGrid();
        UpdateTabButtonsState();
        UpdateStoveControlsVisual();
    }

    private void RefreshPotSlots()
    {
        if (potSlotUIs == null) return;

        for (int i = 0; i < potSlotUIs.Length; i++)
        {
            var slotUI = potSlotUIs[i];
            if (slotUI == null) continue;

            int slotIdx = i;
            if (slotUI.slotButton != null)
            {
                slotUI.slotButton.onClick.RemoveAllListeners();
                slotUI.slotButton.onClick.AddListener(() => RemoveFromPot(slotIdx));
            }

            if (i < potSlots.Count && potSlots[i] != null && potSlots[i].itemData != null)
            {
                var itemSlot = potSlots[i];
                if (slotUI.itemIcon != null)
                {
                    slotUI.itemIcon.gameObject.SetActive(true);
                    slotUI.itemIcon.sprite = itemSlot.itemData.itemIcon;
                }
                if (slotUI.countText != null)
                {
                    // Mỗi ô chứa đúng 1 nguyên liệu (không stack) nên ẩn số lượng
                    slotUI.countText.gameObject.SetActive(itemSlot.amount > 1);
                    slotUI.countText.text = itemSlot.amount > 1 ? $"x{itemSlot.amount}" : "";
                }
                if (slotUI.highlightBorder != null)
                {
                    slotUI.highlightBorder.SetActive(true);
                }
            }
            else
            {
                if (slotUI.itemIcon != null)
                {
                    slotUI.itemIcon.gameObject.SetActive(false);
                    slotUI.itemIcon.sprite = null;
                }
                if (slotUI.countText != null)
                {
                    slotUI.countText.gameObject.SetActive(false);
                    slotUI.countText.text = "";
                }
                if (slotUI.highlightBorder != null)
                {
                    slotUI.highlightBorder.SetActive(false);
                }
            }
        }
    }

    private void RefreshCenterCompletedDish()
    {
        if (currentStation == null) currentStation = KitchenStation.Instance;

        bool hasCompleted = currentStation != null && currentStation.hasCompletedFood && currentStation.completedRecipe != null;

        if (hasCompleted)
        {
            if (finishedDishCenterGO == null)
            {
                Transform mid = transform.Find("KitchenOverlay/KitchenWindow/MiddlePanel_Stove");
                if (mid != null)
                {
                    Transform existing = mid.Find("FinishedDishCenterDisplay");
                    if (existing != null) BindFinishedDishComponents(existing);
                }
            }

            if (finishedDishCenterGO != null)
            {
                finishedDishCenterGO.SetActive(true);
                finishedDishCenterGO.transform.SetAsLastSibling();
            }

            // Hide the 4 ingredient slots & pot stage in the center when dish is completed
            if (potSlotsSectionGO != null) potSlotsSectionGO.SetActive(false);
            if (cookingStageGO != null) cookingStageGO.SetActive(false);
            if (stovePotIcon != null) stovePotIcon.gameObject.SetActive(false);

            RecipeData dish = currentStation.completedRecipe;
            int amount = currentStation.completedAmount > 0 ? currentStation.completedAmount : 1;

            if (finishedDishIcon != null && dish.resultFood != null)
            {
                finishedDishIcon.gameObject.SetActive(true);
                finishedDishIcon.sprite = dish.resultFood.itemIcon;
            }
            if (finishedDishHeader != null) finishedDishHeader.text = "MÓN ĐÃ NẤU XONG!";
            if (finishedDishTitle != null) finishedDishTitle.text = $"{dish.DisplayName} x{amount}";
            if (finishedDishStats != null && dish.resultFood != null)
            {
                finishedDishStats.text = GetFoodStatsDisplay(dish.resultFood);
            }

            if (stoveSubtitleText != null)
            {
                stoveSubtitleText.text = "Món Ăn Thơm Lừng Đã Hoàn Thành - Nhấp Nhận Để Bỏ Vào Balo!";
            }
        }
        else
        {
            if (finishedDishCenterGO != null) finishedDishCenterGO.SetActive(false);
            if (potSlotsSectionGO != null) potSlotsSectionGO.SetActive(true);
            if (cookingStageGO != null) cookingStageGO.SetActive(true);
            if (stovePotIcon != null) stovePotIcon.gameObject.SetActive(true);
        }
    }

    private void BindFinishedDishComponents(Transform t)
    {
        if (t == null) return;
        finishedDishCenterGO = t.gameObject;
        if (finishedDishIcon == null) finishedDishIcon = t.Find("DishIconFrame/DishIcon")?.GetComponent<Image>();
        if (finishedDishHeader == null) finishedDishHeader = t.Find("HeaderBadge/HeaderText")?.GetComponent<TextMeshProUGUI>();
        if (finishedDishTitle == null) finishedDishTitle = t.Find("DishName")?.GetComponent<TextMeshProUGUI>();
        if (finishedDishStats == null) finishedDishStats = t.Find("DishStats")?.GetComponent<TextMeshProUGUI>();
        if (finishedDishClaimBtn == null) finishedDishClaimBtn = t.Find("ClaimDishButton")?.GetComponent<Button>() ?? t.GetComponent<Button>();
        if (finishedDishClaimBtn != null)
        {
            finishedDishClaimBtn.onClick.RemoveListener(ClaimCookedFood);
            finishedDishClaimBtn.onClick.AddListener(ClaimCookedFood);
        }
    }

    private void RefreshOutputPreview()
    {
        if (previewCardGO == null) return;
        if (currentStation == null) currentStation = KitchenStation.Instance;

        if (previewHeaderLabel != null) previewHeaderLabel.color = new Color(0.95f, 0.90f, 0.78f, 1f);
        if (previewFoodTitle != null) previewFoodTitle.color = new Color(1f, 0.89f, 0.60f, 1f);
        if (previewFoodStats != null) previewFoodStats.color = new Color(0.91f, 0.87f, 0.81f, 1f);

        // 1. If dish is finished and ready to be claimed:
        // HIDE bottom preview card because finished dish is displayed in the CENTER!
        // ("khi nấu xong thì phải hiện thành phẩm ở giữa chứ k phải ở dưới, ở dưới chỉ là món ăn dự kiến thôi")
        if (currentStation != null && currentStation.hasCompletedFood)
        {
            previewCardGO.SetActive(false);
            return;
        }

        // 2. If currently cooking on station
        if (currentStation != null && currentStation.isCooking)
        {
            previewCardGO.SetActive(true);
            bool isCookingRecipeUnlocked = currentStation.cookingRecipe != null &&
                (ProgressionManager.Instance != null
                    ? ProgressionManager.Instance.IsRecipeUnlocked(currentStation.cookingRecipe)
                    : currentStation.cookingRecipe.isDefaultUnlocked);

            if (isCookingRecipeUnlocked && currentStation.cookingRecipe != null && currentStation.cookingRecipe.resultFood != null)
            {
                if (previewFoodIcon != null)
                {
                    previewFoodIcon.gameObject.SetActive(true);
                    previewFoodIcon.sprite = currentStation.cookingRecipe.resultFood.itemIcon;
                }
                if (previewHeaderLabel != null) previewHeaderLabel.text = "MÓN ĐANG NẤU TRÊN BẾP:";
                if (previewFoodTitle != null) previewFoodTitle.text = currentStation.cookingRecipe.DisplayName;
                if (previewFoodStats != null) previewFoodStats.text = GetFoodStatsDisplay(currentStation.cookingRecipe.resultFood);
            }
            else
            {
                if (previewFoodIcon != null)
                {
                    previewFoodIcon.sprite = null;
                    previewFoodIcon.gameObject.SetActive(false);
                }
                if (previewHeaderLabel != null) previewHeaderLabel.text = "MÓN ĐANG NẤU TRÊN BẾP:";
                if (previewFoodTitle != null) previewFoodTitle.text = "??? (Đang Nấu Thử Nghiệm...)";
                if (previewFoodStats != null) previewFoodStats.text = "<color=#FFD275>Chờ nấu xong để mở khóa công thức và xem kết quả...</color>";
            }
            return;
        }

        RecipeData matchedRecipe = CookingManager.Instance != null ? CookingManager.Instance.MatchRecipe(potSlots) : null;
        bool isMatchedUnlocked = matchedRecipe != null &&
            (ProgressionManager.Instance != null
                ? ProgressionManager.Instance.IsRecipeUnlocked(matchedRecipe)
                : matchedRecipe.isDefaultUnlocked);

        if (matchedRecipe != null && matchedRecipe.resultFood != null && isMatchedUnlocked)
        {
            previewCardGO.SetActive(true);
            if (previewFoodIcon != null)
            {
                previewFoodIcon.gameObject.SetActive(true);
                previewFoodIcon.sprite = matchedRecipe.resultFood.itemIcon;
            }
            if (previewHeaderLabel != null) previewHeaderLabel.text = "MÓN THÀNH PHẨM DỰ KIẾN:";
            if (previewFoodTitle != null) previewFoodTitle.text = matchedRecipe.DisplayName;
            if (previewFoodStats != null) previewFoodStats.text = GetFoodStatsDisplay(matchedRecipe.resultFood);
        }
        else if (potSlots.Count > 0 && potSlots.Count < MAX_POT_SLOTS)
        {
            previewCardGO.SetActive(true);
            if (previewFoodIcon != null)
            {
                previewFoodIcon.sprite = null;
                previewFoodIcon.gameObject.SetActive(false);
            }
            if (previewHeaderLabel != null) previewHeaderLabel.text = "MÓN THÀNH PHẨM DỰ KIẾN:";
            if (previewFoodTitle != null) previewFoodTitle.text = $"Đang chuẩn bị ({potSlots.Count}/{MAX_POT_SLOTS} ô)";
            if (previewFoodStats != null) previewFoodStats.text = $"<color=#FFD275>Cần thêm {MAX_POT_SLOTS - potSlots.Count} ô nguyên liệu nữa mới đủ điều kiện nấu!</color>";
        }
        else if (potSlots.Count >= MAX_POT_SLOTS)
        {
            previewCardGO.SetActive(true);
            if (previewFoodIcon != null)
            {
                previewFoodIcon.sprite = null;
                previewFoodIcon.gameObject.SetActive(false);
            }
            if (previewHeaderLabel != null) previewHeaderLabel.text = "MÓN THÀNH PHẨM DỰ KIẾN:";
            if (previewFoodTitle != null) previewFoodTitle.text = "??? (Chưa Mở Khóa)";
            if (previewFoodStats != null) previewFoodStats.text = "<color=#FFD275>Tổ hợp 4 nguyên liệu này chưa được mở khóa. Bấm [Bắt Đầu Nấu] để nấu và khám phá công thức!</color>";
        }
        else
        {
            previewCardGO.SetActive(true);
            if (previewFoodIcon != null) previewFoodIcon.gameObject.SetActive(false);
            if (previewHeaderLabel != null) previewHeaderLabel.text = "MÓN THÀNH PHẨM DỰ KIẾN:";
            if (previewFoodTitle != null) previewFoodTitle.text = "(Chưa có nguyên liệu)";
            if (previewFoodStats != null) previewFoodStats.text = "<color=#D6CBBE>Bỏ đủ 4 nguyên liệu từ Balo hoặc chọn Sổ Công Thức để xem trước.</color>";
        }
    }

    private readonly List<RecipeData> _cachedFilteredRecipes = new(24);
    private readonly StringBuilder _recipeCardSb = new(192);

    private void RefreshRecipeNotebook()
    {
        if (recipeContent == null || recipeCardTemplate == null) return;

        List<RecipeData> allRecipes = CookingManager.Instance != null
            ? CookingManager.Instance.GetAllAvailableRecipes()
            : null;

        // Filter recipes (locked recipes only show as mystery slots under All, never leaking their category in sub-tabs)
        List<RecipeData> filtered = _cachedFilteredRecipes;
        filtered.Clear();
        if (allRecipes != null)
        {
            for (int i = 0; i < allRecipes.Count; i++)
            {
                RecipeData r = allRecipes[i];
                if (r == null) continue;

                bool isUnlocked = ProgressionManager.Instance != null
                    ? ProgressionManager.Instance.IsRecipeUnlocked(r)
                    : r.isDefaultUnlocked;

                if (!isUnlocked && currentFilter != RecipeFilter.All)
                {
                    continue;
                }

                bool matches = currentFilter switch
                {
                    RecipeFilter.All => true,
                    RecipeFilter.Recovery => r.resultFood != null && (r.resultFood.healthValue > 0 || r.resultFood.hungerValue > 0),
                    RecipeFilter.Speed => r.resultFood != null && r.resultFood.foodBuff != null && r.resultFood.foodBuff.Length > 0,
                    RecipeFilter.Other => r.resultFood == null || (r.resultFood.healthValue == 0 && r.resultFood.hungerValue == 0 && (r.resultFood.foodBuff == null || r.resultFood.foodBuff.Length == 0)),
                    _ => true
                };

                if (matches) filtered.Add(r);
            }
        }

        // Sort unlocked recipes to the top of the notebook so the 2 starter recipes and discovered recipes appear first
        filtered.Sort((a, b) =>
        {
            bool aUnlocked = ProgressionManager.Instance != null ? ProgressionManager.Instance.IsRecipeUnlocked(a) : a.isDefaultUnlocked;
            bool bUnlocked = ProgressionManager.Instance != null ? ProgressionManager.Instance.IsRecipeUnlocked(b) : b.isDefaultUnlocked;
            if (aUnlocked != bUnlocked) return aUnlocked ? -1 : 1;
            if (a.isDefaultUnlocked != b.isDefaultUnlocked) return a.isDefaultUnlocked ? -1 : 1;
            return 0;
        });

        // Check if currently selected recipe matches pot slots (only highlight if unlocked)
        RecipeData currentPotRecipe = CookingManager.Instance != null ? CookingManager.Instance.MatchRecipe(potSlots) : null;
        if (currentPotRecipe != null)
        {
            bool potRecipeUnlocked = ProgressionManager.Instance != null
                ? ProgressionManager.Instance.IsRecipeUnlocked(currentPotRecipe)
                : currentPotRecipe.isDefaultUnlocked;
            if (!potRecipeUnlocked) currentPotRecipe = null;
        }

        // Clean up any destroyed pooled instances
        activeRecipeCards.RemoveAll(go => go == null);

        for (int i = 0; i < filtered.Count; i++)
        {
            RecipeData recipe = filtered[i];
            if (recipe == null) continue;

            GameObject cardGO;
            if (i < activeRecipeCards.Count)
            {
                cardGO = activeRecipeCards[i];
            }
            else
            {
                cardGO = Instantiate(recipeCardTemplate, recipeContent);
                activeRecipeCards.Add(cardGO);
            }
            cardGO.SetActive(true);

            // Ensure TitleRow TMP is cleared and disabled so it does not overlap recipe title
            TextMeshProUGUI rowTMP = cardGO.transform.Find("InfoColumn/TitleRow")?.GetComponent<TextMeshProUGUI>();
            if (rowTMP != null)
            {
                rowTMP.text = "";
                rowTMP.enabled = false;
                Destroy(rowTMP);
            }

            // Populate card
            RecipeCardUI cardUI = cardGO.GetComponent<RecipeCardUI>();
            if (cardUI != null)
            {
                cardUI.Setup(recipe, backpackContainer, currentPotRecipe == recipe, () => AutoFillRecipe(recipe), chestContainer);
            }
            else
            {
                // Fallback manual binding
                SetupRecipeCardManual(cardGO, recipe, currentPotRecipe == recipe);
            }
        }

        for (int i = filtered.Count; i < activeRecipeCards.Count; i++)
        {
            if (activeRecipeCards[i] != null)
            {
                activeRecipeCards[i].SetActive(false);
            }
        }
    }

    private void SetupRecipeCardManual(GameObject cardGO, RecipeData recipe, bool isCurrentlySelected)
    {
        TextMeshProUGUI rowText = cardGO.transform.Find("InfoColumn/TitleRow")?.GetComponent<TextMeshProUGUI>();
        if (rowText != null)
        {
            rowText.text = "";
            rowText.enabled = false;
            Destroy(rowText);
        }

        Image dishIcon = cardGO.transform.Find("IconFrame/DishIcon")?.GetComponent<Image>();
        TextMeshProUGUI title = cardGO.transform.Find("InfoColumn/TitleRow/TitleText")?.GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI stars = cardGO.transform.Find("InfoColumn/TitleRow/StarsText")?.GetComponent<TextMeshProUGUI>();
        TextMeshProUGUI detail = cardGO.transform.Find("InfoColumn/DetailText")?.GetComponent<TextMeshProUGUI>();
        Button actionBtn = cardGO.transform.Find("ActionButton")?.GetComponent<Button>();
        Image actionBg = actionBtn != null ? actionBtn.GetComponent<Image>() : null;
        TextMeshProUGUI actionText = cardGO.transform.Find("ActionButton/ActionText")?.GetComponent<TextMeshProUGUI>();

        bool isUnlocked = ProgressionManager.Instance != null
            ? ProgressionManager.Instance.IsRecipeUnlocked(recipe)
            : recipe.isDefaultUnlocked;

        Image cardBg = cardGO.GetComponent<Image>();
        Color inkDark = new Color(1f, 0.89f, 0.60f, 1f);
        Color inkBody = new Color(0.91f, 0.87f, 0.81f, 1f);

        if (!isUnlocked)
        {
            if (cardBg != null)
            {
                Sprite lockSpr = DungeonUIAssetHelper.FindSprite("Atom_Card_Missing");
                if (lockSpr != null) { cardBg.sprite = lockSpr; cardBg.type = Image.Type.Sliced; cardBg.color = new Color(0.84f, 0.78f, 0.74f, 0.96f); }
            }
            if (dishIcon != null)
            {
                dishIcon.sprite = null;
                dishIcon.gameObject.SetActive(false);
            }
            if (title != null)
            {
                title.color = inkDark;
                title.text = "<color=#C7B8A6>??? [CHƯA MỞ KHÓA]</color>";
                title.enableAutoSizing = true;
                title.fontSizeMin = 10.5f;
            }
            if (stars != null)
            {
                stars.text = "";
                stars.gameObject.SetActive(false);
            }
            if (detail != null)
            {
                
                detail.color = inkBody;
                detail.enableAutoSizing = true;
                detail.fontSizeMin = 8.5f;
                detail.text = "<color=#B8A99A>Chưa rõ công thức - Hãy tự kết hợp 4 nguyên liệu và nấu trên bếp để mở khóa!</color>";
            }
            if (actionBtn != null)
            {
                actionBtn.onClick.RemoveAllListeners();
                if (actionText != null) { actionText.text = "KHÓA"; actionText.color = new Color(0.92f, 0.86f, 0.78f, 1f); }
                if (actionBg != null)
                {
                    Sprite missSpr = DungeonUIAssetHelper.FindSprite("Btn_Missing_Ingredients");
                    if (missSpr != null) { actionBg.sprite = missSpr; actionBg.type = Image.Type.Sliced; actionBg.color = new Color(0.88f, 0.82f, 0.78f, 0.95f); }
                    else actionBg.color = new Color(0.36f, 0.30f, 0.26f, 0.9f);
                }
                actionBtn.interactable = false;
            }
            return;
        }

        if (cardBg != null)
        {
            Sprite cardSpr = DungeonUIAssetHelper.FindSprite("Atom_Card_Missing");
            if (cardSpr != null) { cardBg.sprite = cardSpr; cardBg.type = Image.Type.Sliced; cardBg.color = isCurrentlySelected ? new Color(1f, 0.93f, 0.80f, 1f) : Color.white; }
        }

        if (dishIcon != null && recipe.resultFood != null)
        {
            dishIcon.sprite = recipe.resultFood.itemIcon;
            dishIcon.gameObject.SetActive(dishIcon.sprite != null);
        }

        if (title != null)
        {
            title.color = inkDark;
            title.text = recipe.DisplayName;
            title.enableAutoSizing = true;
            title.fontSizeMin = 10.5f;
        }
        if (stars != null)
        {
            stars.text = "";
            stars.gameObject.SetActive(false);
        }

        if (detail != null)
        {
            detail.color = inkBody;
            detail.enableAutoSizing = true;
            detail.fontSizeMin = 8.5f;
            StringBuilder sb = _recipeCardSb;
            sb.Clear();
            if (recipe.resultFood != null)
            {
                if (recipe.resultFood.healthValue > 0) sb.Append($"<color=#FF8A80><b>+{recipe.resultFood.healthValue} Máu</b></color>");
                if (recipe.resultFood.hungerValue > 0)
                {
                    if (sb.Length > 0) sb.Append(" <color=#C7B8A6>|</color> ");
                    sb.Append($"<color=#FFD275><b>+{recipe.resultFood.hungerValue} Độ No</b></color>");
                }
            }
            if (sb.Length > 0) sb.Append(" <color=#C7B8A6>|</color> ");
            if (recipe.isCategoryRecipe)
            {
                sb.Append("<color=#D6CBBE>Cần: </color>");
                bool hasCatReq = false;
                if (recipe.requiredVeggieCount > 0)
                {
                    sb.Append($"<color=#FFF3DC><b>{recipe.requiredVeggieCount} Rau củ bất kỳ</b></color>");
                    hasCatReq = true;
                }
                if (recipe.requiredMeatCount > 0)
                {
                    if (hasCatReq) sb.Append("<color=#C7B8A6> + </color>");
                    sb.Append($"<color=#FFF3DC><b>{recipe.requiredMeatCount} Thịt bất kỳ</b></color>");
                }
            }
            else
            {
                sb.Append("<color=#D6CBBE>Cần: </color>");
                if (recipe.ingredients != null)
                {
                    for (int ing = 0; ing < recipe.ingredients.Length; ing++)
                    {
                        var req = recipe.ingredients[ing];
                        if (req != null && req.item != null)
                        {
                            if (ing > 0) sb.Append("<color=#C7B8A6> + </color>");
                            sb.Append($"<color=#FFF3DC><b>{req.item.itemName}x{req.amount}</b></color>");
                        }
                    }
                }
            }
            detail.text = sb.ToString();
        }

        bool canCook = CookingManager.Instance != null && CookingManager.Instance.CanCook(recipe, backpackContainer, chestContainer);

        if (actionBtn != null)
        {
            if (actionText != null) { actionText.enableAutoSizing = true; actionText.fontSizeMin = 8f; actionText.color = Color.white; }
            actionBtn.onClick.RemoveAllListeners();
            if (isCurrentlySelected)
            {
                if (actionText != null)
                {
                    actionText.text = "ĐANG CHỌN";
                    actionText.color = new Color(0.22f, 0.13f, 0.06f, 1f);
                }
                if (actionBg != null)
                {
                    Sprite btnSpr = DungeonUIAssetHelper.FindSprite("Món ăn  (không chọn)");
                    if (btnSpr != null) { actionBg.sprite = btnSpr; actionBg.type = Image.Type.Sliced; actionBg.color = new Color(0.98f, 0.68f, 0.14f, 1f); }
                    else actionBg.color = new Color(0.98f, 0.68f, 0.14f, 1f);
                }
                actionBtn.interactable = false;
            }
            else if (canCook)
            {
                if (actionText != null) actionText.text = "TỰ ĐIỀN";
                if (actionBg != null)
                {
                    Sprite autoSpr = DungeonUIAssetHelper.FindSprite("Btn_Auto_Fill");
                    if (autoSpr != null) { actionBg.sprite = autoSpr; actionBg.type = Image.Type.Sliced; actionBg.color = Color.white; }
                    else actionBg.color = new Color(0.18f, 0.52f, 0.20f, 1f);
                }
                actionBtn.interactable = true;
                actionBtn.onClick.AddListener(() => AutoFillRecipe(recipe));
            }
            else
            {
                if (actionText != null)
                {
                    actionText.text = "THIẾU NL";
                    actionText.color = new Color(0.92f, 0.86f, 0.78f, 1f);
                }
                if (actionBg != null)
                {
                    Sprite missSpr = DungeonUIAssetHelper.FindSprite("Btn_Missing_Ingredients");
                    if (missSpr != null) { actionBg.sprite = missSpr; actionBg.type = Image.Type.Sliced; actionBg.color = Color.white; }
                    else actionBg.color = new Color(0.36f, 0.30f, 0.26f, 0.9f);
                }
                actionBtn.interactable = false;
            }
        }
    }

    private void RefreshBackpackGrid()
    {
        if (backpackGridContent == null) return;

        if (backpackContainer == null || backpackContainer.itemSlots == null)
        {
            for (int i = 0; i < activeBackpackSlots.Count; i++)
            {
                if (activeBackpackSlots[i] != null) activeBackpackSlots[i].SetActive(false);
            }
            return;
        }

        activeBackpackSlots.RemoveAll(go => go == null);

        int totalSlots = backpackContainer.itemSlots.Length;
        for (int i = 0; i < totalSlots; i++)
        {
            ItemSlot slot = backpackContainer.itemSlots[i];

            GameObject slotGO;
            if (i < activeBackpackSlots.Count)
            {
                slotGO = activeBackpackSlots[i];
            }
            else
            {
                if (backpackSlotPrefab == null) backpackSlotPrefab = DungeonUIAssetHelper.GetSlotPrefab();
                slotGO = backpackSlotPrefab != null ? Instantiate(backpackSlotPrefab, backpackGridContent, false) : null;
                if (slotGO != null)
                {
                    Image slotBg = slotGO.GetComponent<Image>();
                    Sprite emptySpr = DungeonUIAssetHelper.FindSprite("Ô trống");
                    if (slotBg != null && emptySpr != null)
                    {
                        slotBg.sprite = emptySpr;
                        slotBg.type = Image.Type.Sliced;
                        slotBg.color = Color.white;
                    }
                    activeBackpackSlots.Add(slotGO);
                }
            }

            if (slotGO == null) continue;
            slotGO.SetActive(true);

            bool hasItem = slot != null && slot.itemData != null && slot.amount > 0;

            InventoryButton invBtn = slotGO.GetComponent<InventoryButton>();
            if (invBtn != null)
            {
                if (hasItem)
                {
                    invBtn.SetItem(slot.itemData, slot.amount);
                    ItemData itemToAdd = slot.itemData;
                    Button btn = slotGO.GetComponent<Button>();
                    if (btn != null)
                    {
                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(() => AddToPot(itemToAdd));
                    }
                }
                else
                {
                    invBtn.ClearItem();
                    Button btn = slotGO.GetComponent<Button>();
                    if (btn != null)
                    {
                        btn.onClick.RemoveAllListeners();
                    }
                }
                // Disable InventoryButton event handlers so drag/chest quick-transfer don't conflict,
                // while keeping slot styling and Button click active.
                invBtn.enabled = false;
            }
            else
            {
                // Fallback slot binding without InventoryButton
                Transform iconT = slotGO.transform.Find("ItemIcon")
                               ?? slotGO.transform.Find("Image")
                               ?? slotGO.transform.Find("Icon");
                Image icon = iconT != null ? iconT.GetComponent<Image>() : null;
                TextMeshProUGUI amountText = slotGO.transform.Find("Text (TMP)")?.GetComponent<TextMeshProUGUI>()
                                          ?? slotGO.GetComponentInChildren<TextMeshProUGUI>();

                if (hasItem)
                {
                    if (icon != null)
                    {
                        icon.gameObject.SetActive(true);
                        icon.sprite = slot.itemData.itemIcon;
                        icon.color = Color.white;
                    }

                    if (amountText != null)
                    {
                        amountText.gameObject.SetActive(slot.amount > 1);
                        amountText.text = slot.amount > 1 ? $"x{slot.amount}" : "";
                    }

                    Button btn = slotGO.GetComponent<Button>();
                    if (btn != null)
                    {
                        btn.onClick.RemoveAllListeners();
                        ItemData itemToAdd = slot.itemData;
                        btn.onClick.AddListener(() => AddToPot(itemToAdd));
                    }
                }
                else
                {
                    if (icon != null)
                    {
                        icon.sprite = null;
                        icon.gameObject.SetActive(false);
                    }
                    if (amountText != null)
                    {
                        amountText.gameObject.SetActive(false);
                    }
                    Button btn = slotGO.GetComponent<Button>();
                    if (btn != null)
                    {
                        btn.onClick.RemoveAllListeners();
                    }
                }
            }
        }

        for (int i = totalSlots; i < activeBackpackSlots.Count; i++)
        {
            if (activeBackpackSlots[i] != null)
            {
                activeBackpackSlots[i].SetActive(false);
            }
        }
    }

    private void SortBackpack()
    {
        if (backpackContainer == null || backpackContainer.itemSlots == null) return;

        isInternalUpdating = true;
        try
        {
            ChestUI.SortContainer(backpackContainer);
        }
        finally
        {
            isInternalUpdating = false;
        }

        ShowToast("Đã sắp xếp và gộp gọn Balo nguyên liệu!");
        RefreshBackpackGrid();
    }
    #endregion

    #region Tab Controls & Styling
    private void UpdateTabButtonsState()
    {
        SetTabStyle(tabAllBtn, tabAllText, currentFilter == RecipeFilter.All);
        SetTabStyle(tabRecoveryBtn, tabRecoveryText, currentFilter == RecipeFilter.Recovery);
        SetTabStyle(tabSpeedBtn, tabSpeedText, currentFilter == RecipeFilter.Speed);
        SetTabStyle(tabOtherBtn, tabOtherText, currentFilter == RecipeFilter.Other);
    }

    private void SetTabStyle(Button btn, TextMeshProUGUI txt, bool isActive)
    {
        if (btn == null) return;
        Image img = btn.GetComponent<Image>();
        if (img != null)
        {
            img.color = isActive
                ? new Color(0.98f, 0.68f, 0.14f, 1f)
                : new Color(0.95f, 0.90f, 0.80f, 1f);
        }
        if (txt != null)
        {
            txt.color = isActive ? new Color(0.22f, 0.13f, 0.06f, 1f) : new Color(0.32f, 0.20f, 0.11f, 1f);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            txt.fontSize = 13f;
            txt.fontStyle = isActive ? FontStyles.Bold : FontStyles.Normal;
        }
    }

    private string GetFoodStatsDisplay(FoodData food)
    {
        if (food == null) return "";
        List<string> parts = new List<string>();
        if (food.healthValue > 0) parts.Add($"<color=#FF8A80><b>+{food.healthValue} Máu</b></color>");
        if (food.hungerValue > 0) parts.Add($"<color=#FFD275><b>+{food.hungerValue} Độ No</b></color>");
        if (food.foodBuff != null)
        {
            for (int i = 0; i < food.foodBuff.Length; i++)
            {
                var fb = food.foodBuff[i];
                if (fb != null && fb.buffs != null)
                {
                    string stat = CombatUI.GetBuffStatLabel(fb.buffs);
                    parts.Add($"<color=#81D4FA><b>+{fb.buffValue} {stat}</b></color>");
                }
            }
        }
        return parts.Count > 0 ? string.Join(" | ", parts) : "<color=#FFF3DC>Món ăn ngon miệng</color>";
    }
    #endregion
}
