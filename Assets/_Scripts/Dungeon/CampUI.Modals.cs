using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class CampUI
{
    #region Food Modal Population
    private readonly Stack<GameObject> _pooledCampRows = new();
    private readonly List<ItemSlot> _campFoodSlotsBuffer = new(16);

    private void RecycleCampCards(List<GameObject> activeList)
    {
        for (int i = 0; i < activeList.Count; i++)
        {
            GameObject go = activeList[i];
            if (go != null)
            {
                go.SetActive(false);
                _pooledCampRows.Push(go);
            }
        }
        activeList.Clear();
    }

    public void PopulateFoodModal()
    {
        if (foodListContainer == null) return;

        RecycleCampCards(activeFoodCards);

        ItemContainer inventory = camp != null ? camp.itemContainer : (playerStats != null ? playerStats.itemContainer : null);
        if (inventory == null)
        {
            if (playerStats == null) FindReferences();
            if (playerStats != null)
            {
                playerStats.ResolveItemContainer();
                inventory = playerStats.itemContainer;
                if (camp != null) camp.itemContainer = inventory;
            }
        }

        if (inventory == null)
        {
            if (noFoodText != null)
            {
                noFoodText.gameObject.SetActive(true);
                noFoodText.text = "Không tìm thấy túi đồ!";
            }
            return;
        }

        _campFoodSlotsBuffer.Clear();
        for (int i = 0; i < inventory.itemSlots.Length; i++)
        {
            ItemSlot slot = inventory.itemSlots[i];
            if (slot != null && slot.itemData != null && slot.amount > 0)
            {
                if (slot.itemData is FoodData || 
                    slot.itemData.itemType == ItemData.ItemType.Food || 
                    slot.itemData.itemType == ItemData.ItemType.Produce)
                {
                    _campFoodSlotsBuffer.Add(slot);
                }
            }
        }

        if (_campFoodSlotsBuffer.Count == 0)
        {
            if (noFoodText != null)
            {
                noFoodText.gameObject.SetActive(true);
                noFoodText.text = "Không có thức ăn hoặc nông sản trong túi!";
            }
            return;
        }

        if (noFoodText != null) noFoodText.gameObject.SetActive(false);

        for (int i = 0; i < _campFoodSlotsBuffer.Count; i++)
        {
            ItemSlot slot = _campFoodSlotsBuffer[i];
            ItemData food = slot.itemData;
            int count = slot.amount;

            GameObject cardGO = CreateFoodCard(food, count);
            if (cardGO != null)
            {
                if (cardGO.transform.parent != foodListContainer)
                {
                    cardGO.transform.SetParent(foodListContainer, false);
                }
                cardGO.transform.SetAsLastSibling();
                activeFoodCards.Add(cardGO);
            }
        }
    }

    private GameObject CreateFoodCard(ItemData food, int count)
    {
        if (food == null) return null;

        string labelStr;
        if (food is FoodData fd)
        {
            string buffSummary = GetFoodBuffSummary(fd);
            string buffLine = !string.IsNullOrEmpty(buffSummary) ? $" | {buffSummary}" : "";
            labelStr = $"<b>{food.itemName}</b> x{count}\n<size=11><color=#FF6B6B><b>+{fd.healthValue} Máu</b></color> | <color=#FFD043><b>+{fd.hungerValue} Độ No</b></color>{buffLine}</size>";
        }
        else
        {
            bool hasRawVitality = ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.RawVitality);
            int hp = hasRawVitality ? 12 : 6;
            int hunger = hasRawVitality ? 20 : 15;
            string tag = hasRawVitality ? "<color=#86EFAC><b>(Sức Sống Tươi Nguyên)</b></color>" : "<color=#94A3B8>(Ăn Thô)</color>";
            labelStr = $"<b>{food.itemName}</b> x{count}\n<size=11><color=#FF6B6B><b>+{hp} Máu</b></color> | <color=#FFD043><b>+{hunger} Độ No</b></color> {tag}</size>";
        }

        bool hasBuffs = food is FoodData buffFood && buffFood.foodBuff != null && buffFood.foodBuff.Length > 0;
        bool canEat = playerStats != null && (playerStats.currentHunger < playerStats.maxHunger || playerStats.currentHealth < playerStats.maxHealth || hasBuffs);
        return BuildCampActionRow(
            rowName: $"Food_{food.itemName}",
            height: 66f,
            iconSprite: food.itemIcon,
            labelText: labelStr,
            btnName: "EatBtn",
            btnWidth: 98f,
            btnTextStr: canEat ? "ĂN (+15%)" : "NO",
            interactable: canEat,
            enabledColor: new Color(0.2f, 0.7f, 0.35f, 1f),
            onClick: () =>
            {
                if (camp != null && camp.PerformAction(Camp.ActionType.Eat, food) && !isSubscribed)
                {
                    PopulateFoodModal();
                }
            });
    }

    #endregion

    #region Cook Modal Population

    public void PopulateCookModal()
    {
        if (recipeListContainer == null) return;

        RecycleCampCards(activeRecipeCards);

        List<RecipeData> recipes = CookingManager.Instance != null
            ? CookingManager.Instance.GetUnlockedRecipes()
            : new List<RecipeData>();

        if (recipes.Count == 0)
        {
            if (noRecipeText != null)
            {
                noRecipeText.gameObject.SetActive(true);
                noRecipeText.text = "Chưa mở khóa công thức nấu ăn nào!\n(Gặp Thương Nhân hoặc Pho Tượng để mở khóa công thức)";
            }
            return;
        }

        if (noRecipeText != null) noRecipeText.gameObject.SetActive(false);

        ItemContainer container = camp != null ? camp.itemContainer : (playerStats != null ? playerStats.itemContainer : null);

        for (int i = 0; i < recipes.Count; i++)
        {
            RecipeData recipe = recipes[i];
            if (recipe == null) continue;

            GameObject cardGO = CreateRecipeCard(recipe, container);
            if (cardGO != null)
            {
                cardGO.transform.SetParent(recipeListContainer, false);
                activeRecipeCards.Add(cardGO);
            }
        }
    }

    private GameObject CreateRecipeCard(RecipeData recipe, ItemContainer container)
    {
        System.Text.StringBuilder ingSb = new System.Text.StringBuilder();
        bool canCook = CookingManager.Instance != null && CookingManager.Instance.CanCook(recipe, container);

        if (recipe.ingredients != null)
        {
            for (int j = 0; j < recipe.ingredients.Length; j++)
            {
                ItemRequirement req = recipe.ingredients[j];
                if (req.item == null) continue;
                int has = CookingManager.Instance != null ? CookingManager.Instance.GetItemCount(container, req.item) : 0;
                string colorTag = has >= req.amount ? "<color=#4ADE80><b>" : "<color=#FF6B6B><b>";
                ingSb.Append($"{colorTag}{req.item.itemName} {has}/{req.amount}</b></color> ");
            }
        }

        string rBuff = recipe.resultFood != null ? GetFoodBuffSummary(recipe.resultFood) : "";
        string rBuffLine = !string.IsNullOrEmpty(rBuff) ? $"\n<size=10.5><color=#CBD5E1>Buff:</color> {rBuff}</size>" : "";
        string labelStr = $"<b>{recipe.DisplayName}</b>{rBuffLine}\n<size=10.5><color=#CBD5E1>Cần:</color> {ingSb}</size>";

        return BuildCampActionRow(
            rowName: $"Recipe_{recipe.recipeName}",
            height: 76f,
            iconSprite: recipe.resultFood != null ? recipe.resultFood.itemIcon : null,
            labelText: labelStr,
            btnName: "CookBtn",
            btnWidth: 104f,
            btnTextStr: canCook ? "NẤU (+20%)" : "THIẾU ĐỒ",
            interactable: canCook,
            enabledColor: new Color(0.85f, 0.45f, 0.1f, 1f),
            onClick: () =>
            {
                if (camp != null && camp.PerformAction(Camp.ActionType.Cook, recipe) && !isSubscribed)
                {
                    PopulateCookModal();
                }
            });
    }

    private GameObject BuildCampActionRow(
        string rowName,
        float height,
        Sprite iconSprite,
        string labelText,
        string btnName,
        float btnWidth,
        string btnTextStr,
        bool interactable,
        Color enabledColor,
        UnityEngine.Events.UnityAction onClick)
    {
        Transform templateTrans = (foodListContainer != null ? foodListContainer.Find("CampRowTemplate") : null)
                               ?? (recipeListContainer != null ? recipeListContainer.Find("CampRowTemplate") : null);
        if (templateTrans == null) return null;
        templateTrans.gameObject.SetActive(false);

        GameObject row = null;
        while (_pooledCampRows.Count > 0)
        {
            GameObject candidate = _pooledCampRows.Pop();
            if (candidate != null)
            {
                row = candidate;
                break;
            }
        }
        if (row == null)
        {
            row = Instantiate(templateTrans.gameObject);
        }
        row.name = rowName;
        row.SetActive(true);

        RectTransform rt = row.GetComponent<RectTransform>();
        if (rt != null) rt.sizeDelta = new Vector2(460f, height);

        LayoutElement le = row.GetComponent<LayoutElement>();
        if (le != null)
        {
            le.minHeight = height;
            le.preferredHeight = height;
            le.flexibleHeight = 0f;
        }

        Image bg = row.GetComponent<Image>();
        if (bg != null && !DungeonUIAssetHelper.ApplyCompSprite(bg, "Comp_Merchant_TradeRowBase"))
        {
            bg.color = new Color(0.18f, 0.13f, 0.10f, 0.95f);
        }

        Transform slotTrans = row.transform.Find("IconSlot");
        if (slotTrans != null)
        {
            Image slotImg = slotTrans.GetComponent<Image>();
            if (slotImg != null && !DungeonUIAssetHelper.ApplyCompSprite(slotImg, "Comp_Merchant_ItemSlot"))
            {
                slotImg.color = new Color(0.10f, 0.07f, 0.05f, 0.95f);
            }

            Image iconImg = slotTrans.Find("Icon")?.GetComponent<Image>();
            if (iconImg != null)
            {
                iconImg.preserveAspect = true;
                if (iconSprite != null)
                {
                    iconImg.enabled = true;
                    iconImg.sprite = iconSprite;
                }
                else
                {
                    iconImg.enabled = false;
                }
            }
        }

        Transform labelTrans = row.transform.Find("Label");
        if (labelTrans != null)
        {
            RectTransform labelRT = labelTrans.GetComponent<RectTransform>();
            if (labelRT != null)
            {
                labelRT.offsetMin = new Vector2(68, 6);
                labelRT.offsetMax = new Vector2(-(btnWidth + 22f), -6);
            }

            TextMeshProUGUI label = labelTrans.GetComponent<TextMeshProUGUI>();
            if (label != null)
            {
                
                label.text = labelText;
            }
        }

        Transform btnTrans = row.transform.Find("ActionBtn") ?? row.transform.Find(btnName) ?? row.transform.Find("EatBtn") ?? row.transform.Find("CookBtn");
        if (btnTrans != null)
        {
            btnTrans.name = btnName;
            RectTransform btnRT = btnTrans.GetComponent<RectTransform>();
            if (btnRT != null) btnRT.sizeDelta = new Vector2(btnWidth, 38);

            Image btnImg = btnTrans.GetComponent<Image>();
            Button btn = btnTrans.GetComponent<Button>();
            Color btnTint = interactable ? Color.white : new Color(0.55f, 0.55f, 0.58f, 0.8f);
            string compBtnName = "Comp_Merchant_TradeBtn";
            if (btn != null && !DungeonUIAssetHelper.ApplyCompButton(btn, btnImg, compBtnName, btnTint))
            {
                Color fallbackBtnColor = interactable ? enabledColor : new Color(0.32f, 0.28f, 0.26f, 0.92f);
                DungeonUIAssetHelper.StyleButton(btn, btnImg, fallbackBtnColor);
            }

            if (btn != null)
            {
                btn.interactable = interactable;
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(onClick);
            }

            TextMeshProUGUI btnText = btnTrans.GetComponentInChildren<TextMeshProUGUI>(true);
            if (btnText != null)
            {
                
                btnText.color = interactable ? Color.white : new Color(0.75f, 0.75f, 0.75f);
                btnText.text = btnTextStr;
            }
        }

        return row;
    }

    private string GetFoodBuffSummary(FoodData food)
    {
        if (food == null) return "";
        if (food.foodBuff != null && food.foodBuff.Length > 0)
        {
            bool hasEndlessFeast = ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.EndlessFeast);
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < food.foodBuff.Length; i++)
            {
                var fb = food.foodBuff[i];
                if (fb != null && fb.buffs != null)
                {
                    string statLabel = CombatUI.GetBuffStatLabel(fb.buffs);
                    int dur = hasEndlessFeast ? fb.buffDuration * 2 : fb.buffDuration;
                    string durType = fb.buffDurationType switch
                    {
                        FoodData.BuffDurationType.Turn => "Lượt",
                        FoodData.BuffDurationType.Combat => "Trận",
                        FoodData.BuffDurationType.Floor => "Tầng",
                        _ => fb.buffDurationType.ToString()
                    };
                    string sign = fb.buffValue > 0 ? "+" : "";
                    sb.Append($"<color=#50D8FF><b>{sign}{fb.buffValue} {statLabel} ({dur} {durType})</b></color> ");
                }
            }
            return sb.ToString().Trim();
        }
        else
        {
            string fname = $"{food.name} {food.itemName}".ToLower();
            if (fname.Contains("chilli") || fname.Contains("chili") || fname.Contains("ớt") || fname.Contains("cay") || fname.Contains("spicy") || fname.Contains("meat") || fname.Contains("thịt"))
                return "<color=#FF5252><b>+3 Công (3 Lượt)</b></color>";
            if (fname.Contains("corn") || fname.Contains("bap") || fname.Contains("bắp") || fname.Contains("speed") || fname.Contains("carrot") || fname.Contains("cà rốt"))
                return "<color=#FBBF24><b>+2 Tốc (3 Lượt)</b></color>";
            return "<color=#50D8FF><b>+2 Thủ (3 Lượt)</b></color>";
        }
    }

    #endregion
}
