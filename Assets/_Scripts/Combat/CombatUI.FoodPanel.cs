using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class CombatUI
{
    #region Food Selection Panel
    private readonly Stack<GameObject> _pooledTemplateFoodRows = new();
    private readonly List<ItemSlot> _combatFoodSlotsBuffer = new(16);

    private void EnsureFoodPanelScrollRect()
    {
        if (foodListContainer == null) return;

        if (foodScrollRect != null && foodScrollRect.verticalScrollbar != null)
        {
            return;
        }

        foodScrollRect = foodListContainer.GetComponentInParent<ScrollRect>();
        
    }

    public void PopulateFoodPanel()
    {
        EnsureFoodPanelScrollRect();
        if (foodListContainer == null) return;

        for (int i = 0; i < activeFoodButtons.Count; i++)
        {
            GameObject btnGO = activeFoodButtons[i];
            if (btnGO != null)
            {
                if (foodItemPrefab == null)
                {
                    btnGO.SetActive(false);
                    _pooledTemplateFoodRows.Push(btnGO);
                }
                else
                {
                    Destroy(btnGO);
                }
            }
        }
        activeFoodButtons.Clear();

        if (playerStats == null) FindReferences();
        if (playerStats != null && playerStats.itemContainer == null)
        {
            playerStats.ResolveItemContainer();
        }

        ItemContainer inventory = playerStats != null ? playerStats.itemContainer : null;
        if (inventory == null)
        {
            InventoryPanel invPanel = InventoryPanel.Instance != null ? InventoryPanel.Instance : FindFirstObjectByType<InventoryPanel>(FindObjectsInactive.Include);
            if (invPanel != null && invPanel.ItemContainer != null) inventory = invPanel.ItemContainer;
        }

        if (inventory == null)
        {
            if (noFoodText != null) noFoodText.gameObject.SetActive(true);
            return;
        }

        _combatFoodSlotsBuffer.Clear();

        for (int i = 0; i < inventory.itemSlots.Length; i++)
        {
            ItemSlot slot = inventory.itemSlots[i];
            if (slot != null && slot.itemData != null && slot.amount > 0)
            {
                if (slot.itemData is FoodData || 
                    slot.itemData.itemType == ItemData.ItemType.Food || 
                    slot.itemData.itemType == ItemData.ItemType.Produce)
                {
                    _combatFoodSlotsBuffer.Add(slot);
                }
            }
        }

        if (_combatFoodSlotsBuffer.Count == 0)
        {
            if (noFoodText != null)
            {
                noFoodText.gameObject.SetActive(true);
                noFoodText.text = "Không có thức ăn hoặc nông sản trong túi!";
            }
            return;
        }

        // Sort cooked food with buffs to the top so combat potions/soups appear first
        _combatFoodSlotsBuffer.Sort((a, b) =>
        {
            bool aIsFood = a.itemData is FoodData;
            bool bIsFood = b.itemData is FoodData;
            if (aIsFood != bIsFood) return bIsFood.CompareTo(aIsFood);
            return 0;
        });

        if (noFoodText != null) noFoodText.gameObject.SetActive(false);

        for (int i = 0; i < _combatFoodSlotsBuffer.Count; i++)
        {
            ItemSlot slot = _combatFoodSlotsBuffer[i];
            ItemData food = slot.itemData;
            int count = slot.amount;

            GameObject rowGO = null;
            if (foodItemPrefab != null)
            {
                rowGO = Instantiate(foodItemPrefab, foodListContainer);
                Button btn = rowGO.GetComponentInChildren<Button>();
                if (btn != null)
                {
                    btn.onClick.AddListener(() =>
                    {
                        if (combatManager != null && !combatManager.isPlayerActing)
                        {
                            combatManager.PlayerEat(food);
                            RefreshAll();
                            PopulateFoodPanel();
                        }
                    });
                }
                BindPrefabFoodData(rowGO, food, count);
            }
            else
            {
                rowGO = CreateCombatFoodCard(food, count);
            }

            if (rowGO != null)
            {
                activeFoodButtons.Add(rowGO);
            }
        }

        if (foodScrollRect != null)
        {
            foodScrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private GameObject CreateCombatFoodCard(ItemData food, int count)
    {
        if (food == null || foodListContainer == null) return null;

        bool hasRawVitality = ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.RawVitality);
        bool hasEndlessFeast = ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.EndlessFeast);

        string statInfo;
        string buffInfo = "";
        int buffCount = 0;

        if (food is FoodData fd)
        {
            statInfo = $"<color=#FF6B6B><b>+{fd.healthValue} Máu</b></color> <color=#94A3B8>|</color> <color=#FFD043><b>+{fd.hungerValue} Độ No</b></color>";

            if (fd.foodBuff != null && fd.foodBuff.Length > 0)
            {
                List<string> bList = new();
                for (int b = 0; b < fd.foodBuff.Length; b++)
                {
                    Foodbuff fb = fd.foodBuff[b];
                    if (fb != null && fb.buffs != null)
                    {
                        string token = FormatFoodBuff(fb, hasEndlessFeast);
                        if (!string.IsNullOrEmpty(token))
                        {
                            bList.Add(token);
                            buffCount++;
                        }
                    }
                }
                if (bList.Count > 0)
                {
                    buffInfo = string.Join(" | ", bList);
                }
            }
        }
        else
        {
            int hp = hasRawVitality ? 12 : 6;
            int hunger = hasRawVitality ? 20 : 15;
            string bonus = hasRawVitality ? " <color=#86EFAC><b>(Sức Sống Tươi Nguyên)</b></color>" : " <color=#93C5FD>(Ăn Thô)</color>";
            statInfo = $"<color=#FF6B6B><b>+{hp} Máu</b></color> <color=#94A3B8>|</color> <color=#FFD043><b>+{hunger} Độ No</b></color>{bonus}";
        }

        float rowHeight = buffCount >= 3 ? 82f : (buffCount > 0 ? 66f : 52f);

        Transform templateTrans = foodListContainer.Find("FoodCardTemplate");
        if (templateTrans == null) return null;
        templateTrans.gameObject.SetActive(false);

        GameObject row = null;
        while (_pooledTemplateFoodRows.Count > 0)
        {
            GameObject candidate = _pooledTemplateFoodRows.Pop();
            if (candidate != null)
            {
                row = candidate;
                break;
            }
        }
        if (row == null)
        {
            row = Instantiate(templateTrans.gameObject, foodListContainer, false);
        }
        else if (row.transform.parent != foodListContainer)
        {
            row.transform.SetParent(foodListContainer, false);
        }
        row.transform.SetAsLastSibling();
        row.name = $"Food_{food.itemName}";
        row.SetActive(true);

        LayoutElement rowLE = row.GetComponent<LayoutElement>();
        if (rowLE != null)
        {
            rowLE.minHeight = rowHeight;
            rowLE.preferredHeight = rowHeight;
        }

        Image rowBg = row.GetComponent<Image>();
        if (rowBg != null)
        {
            if (!DungeonUIAssetHelper.ApplyCompSprite(rowBg, "Food_Card"))
            {
                rowBg.color = new Color(0.18f, 0.13f, 0.10f, 0.95f);
            }
        }

        Transform iconTrans = row.transform.Find("Icon");
        if (iconTrans != null)
        {
            if (food.itemIcon != null)
            {
                iconTrans.gameObject.SetActive(true);
                
                Image iconImg = iconTrans.GetComponent<Image>();
                if (iconImg != null)
                {
                    iconImg.sprite = food.itemIcon;
                    iconImg.preserveAspect = true;
                }
            }
            else
            {
                iconTrans.gameObject.SetActive(false);
            }
        }

        TextMeshProUGUI label = row.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
        if (label != null)
        {
            
            if (!string.IsNullOrEmpty(buffInfo))
            {
                string feastTag = hasEndlessFeast ? " <color=#FFAAEE>[Đại Tiệc: x2 T.Gian]</color>" : "";
                label.text = $"<b>{food.itemName}</b> <color=#FFD700>x{count}</color>\n<size=10.5>{statInfo}</size>\n<size=9.5><b>Hiệu ứng:</b> {buffInfo}{feastTag}</size>";
            }
            else if (food is not FoodData && hasRawVitality)
            {
                label.text = $"<b>{food.itemName}</b> <color=#FFD700>x{count}</color>\n<size=10.5>{statInfo}</size>\n<size=9.5><color=#A8E6CF>Nội tại: +100% HP & +33% Độ No</color></size>";
            }
            else
            {
                label.text = $"<b>{food.itemName}</b> <color=#FFD700>x{count}</color>\n<size=10.5>{statInfo}</size>";
            }
        }

        Transform btnTrans = row.transform.Find("EatBtn");
        if (btnTrans != null)
        {
            Image btnImg = btnTrans.GetComponent<Image>();
            Button btn = btnTrans.GetComponent<Button>();
            if (btnImg != null && !DungeonUIAssetHelper.ApplyCompButton(btn, btnImg, "Comp_Merchant_TradeBtn"))
            {
                DungeonUIAssetHelper.StyleButton(btn, btnImg, new Color(0.20f, 0.55f, 0.28f, 1f));
            }

            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() =>
                {
                    if (combatManager != null && !combatManager.isPlayerActing)
                    {
                        combatManager.PlayerEat(food);
                        RefreshAll();
                        PopulateFoodPanel();
                    }
                });
            }

            
        }

        return row;
    }

    private void BindPrefabFoodData(GameObject rowGO, ItemData food, int count)
    {
        if (rowGO == null || food == null) return;

        Image rootImg = rowGO.GetComponent<Image>();
        if (rootImg != null && (rootImg.sprite == null || (rootImg.color.r > 0.7f && rootImg.color.g > 0.7f && rootImg.color.b > 0.7f && rootImg.sprite.name != "Panel_WoodDark_9Slice")))
        {
            if (!DungeonUIAssetHelper.ApplyCompSprite(rootImg, "Food_Card"))
            {
                rootImg.color = new Color(0.18f, 0.13f, 0.10f, 0.95f);
            }
        }

        bool hasRawVitality = ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.RawVitality);
        bool hasEndlessFeast = ProgressionManager.Instance != null && ProgressionManager.Instance.HasBlessing(BlessingType.EndlessFeast);

        string statInfo;
        string buffInfo = "";
        if (food is FoodData fd)
        {
            statInfo = $"<color=#FF6B6B><b>+{fd.healthValue} Máu</b></color> <color=#94A3B8>|</color> <color=#FFD043><b>+{fd.hungerValue} Độ No</b></color>";
            if (fd.foodBuff != null && fd.foodBuff.Length > 0)
            {
                List<string> bList = new();
                for (int b = 0; b < fd.foodBuff.Length; b++)
                {
                    Foodbuff fb = fd.foodBuff[b];
                    if (fb != null && fb.buffs != null)
                    {
                        string token = FormatFoodBuff(fb, hasEndlessFeast);
                        if (!string.IsNullOrEmpty(token)) bList.Add(token);
                    }
                }
                if (bList.Count > 0) buffInfo = string.Join(" | ", bList);
            }
        }
        else
        {
            int hp = hasRawVitality ? 12 : 6;
            int hunger = hasRawVitality ? 20 : 15;
            string bonus = hasRawVitality ? " <color=#86EFAC><b>(Sức Sống Tươi Nguyên)</b></color>" : " <color=#93C5FD>(Ăn Thô)</color>";
            statInfo = $"<color=#FF6B6B><b>+{hp} Máu</b></color> <color=#94A3B8>|</color> <color=#FFD043><b>+{hunger} Độ No</b></color>{bonus}";
        }

        var tmpTexts = rowGO.GetComponentsInChildren<TextMeshProUGUI>(true);
        if (tmpTexts != null && tmpTexts.Length > 0)
        {
            for (int i = 0; i < tmpTexts.Length; i++)
            {
                string objName = tmpTexts[i].gameObject.name;
                if (ContainsIgnoreCase(objName, "name") || ContainsIgnoreCase(objName, "title"))
                {
                    tmpTexts[i].text = $"{food.itemName} x{count}";
                }
                else if (ContainsIgnoreCase(objName, "stat") || ContainsIgnoreCase(objName, "desc") || ContainsIgnoreCase(objName, "info") || ContainsIgnoreCase(objName, "buff"))
                {
                    tmpTexts[i].text = !string.IsNullOrEmpty(buffInfo) ? $"{statInfo}\n<b>Hiệu ứng:</b> {buffInfo}" : statInfo;
                }
            }
        }

        var images = rowGO.GetComponentsInChildren<Image>(true);
        if (images != null)
        {
            for (int i = 0; i < images.Length; i++)
            {
                if (ContainsIgnoreCase(images[i].gameObject.name, "icon") && food.itemIcon != null)
                {
                    images[i].sprite = food.itemIcon;
                    break;
                }
            }
        }
    }

    private static bool ContainsIgnoreCase(string source, string term)
    {
        return !string.IsNullOrEmpty(source) && source.IndexOf(term, System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static string GetBuffStatLabel(StatEffectData buff)
    {
        if (buff == null) return "Buff";

        string stat = buff.buffType switch
        {
            StatEffectData.BuffType.Attack => "Công",
            StatEffectData.BuffType.Defense => "Thủ",
            StatEffectData.BuffType.Speed => "Tốc",
            StatEffectData.BuffType.Health => "Máu Tối Đa",
            StatEffectData.BuffType.StatusResist => "% Kháng Hiệu Ứng",
            StatEffectData.BuffType.OreDropBonus => "% Rơi Quặng",
            StatEffectData.BuffType.CritChance => "% Chí Mạng",
            StatEffectData.BuffType.StaminaEfficiency => "% Tiết Kiệm Thể Lực",
            _ => buff.buffType.ToString()
        };

        if (!string.IsNullOrEmpty(buff.buffName))
        {
            string raw = buff.buffName.Trim();
            if (raw.IndexOf("ATK", System.StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("C\u00f4ng", System.StringComparison.OrdinalIgnoreCase) >= 0) return "Công";
            if (raw.IndexOf("DEF", System.StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("Th\u1ee7", System.StringComparison.OrdinalIgnoreCase) >= 0) return "Thủ";
            if (raw.IndexOf("Speed", System.StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("SPD", System.StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("T\u1ed1c", System.StringComparison.OrdinalIgnoreCase) >= 0) return "Tốc";
            if (raw.IndexOf("Health", System.StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("HP", System.StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("M\u00e1u", System.StringComparison.OrdinalIgnoreCase) >= 0) return "Máu";

            if (raw.StartsWith("T\u0103ng ", System.StringComparison.OrdinalIgnoreCase) || raw.StartsWith("Tang ", System.StringComparison.OrdinalIgnoreCase))
                raw = raw.Substring(5).Trim();
            else if (raw.StartsWith("Gi\u1ea3m ", System.StringComparison.OrdinalIgnoreCase) || raw.StartsWith("Giam ", System.StringComparison.OrdinalIgnoreCase))
                raw = raw.Substring(5).Trim();
            else if (raw.StartsWith("Increase ", System.StringComparison.OrdinalIgnoreCase))
                raw = raw.Substring(9).Trim();
            else if (raw.StartsWith("Decrease ", System.StringComparison.OrdinalIgnoreCase))
                raw = raw.Substring(9).Trim();

            if (!string.IsNullOrEmpty(raw)) stat = raw;
        }

        return stat;
    }

    public static string FormatFoodBuff(Foodbuff fb, bool hasEndlessFeast)
    {
        if (fb == null || fb.buffs == null) return null;

        string stat = GetBuffStatLabel(fb.buffs);
        int val = fb.buffValue;
        if (fb.buffs.IsDebuff && val > 0) val = -val;

        string sign = val > 0 ? "+" : "";
        int duration = fb.buffDuration;
        if (hasEndlessFeast) duration *= 2;

        string durUnit = fb.buffDurationType switch
        {
            FoodData.BuffDurationType.Turn => "Lượt",
            FoodData.BuffDurationType.Combat => "Trận",
            FoodData.BuffDurationType.Floor => "Tầng",
            _ => fb.buffDurationType.ToString()
        };

        string colorHex = val >= 0 ? "#50D8FF" : "#FF5252";
        return $"<color={colorHex}><b>{sign}{val} {stat} ({duration} {durUnit})</b></color>";
    }
    #endregion
}
