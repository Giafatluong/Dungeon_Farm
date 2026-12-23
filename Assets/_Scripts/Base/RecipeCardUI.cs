using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Individual Recipe Card in the Recipe Notebook (Sổ Tay Công Thức) of KitchenUI.
/// </summary>
public class RecipeCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Visual Components")]
    public Image cardBackground;
    public Image iconFrame;
    public Image dishIcon;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI starsText;
    public TextMeshProUGUI detailText;

    [Header("Action Button")]
    public Button actionButton;
    public Image actionButtonBackground;
    public TextMeshProUGUI actionButtonText;
    public GameObject lockIcon;

    [Header("Cozy Theme Sprites")]
    public Sprite normalCardSprite;
    public Sprite selectedCardSprite;
    public Sprite lockedCardSprite;
    public Sprite autoFillButtonSprite;
    public Sprite missingButtonSprite;
    public Sprite neutralButtonSprite;

    private static readonly Color InkDark = new Color(0.29f, 0.12f, 0.024f, 1f);
    private static readonly Color InkBody = new Color(0.17f, 0.086f, 0.031f, 1f);

    private RecipeData currentRecipe;

    private void ApplyCardSprite(Sprite sprite, Color fallbackColor)
    {
        if (cardBackground == null) return;
        if (sprite != null)
        {
            cardBackground.sprite = sprite;
            cardBackground.type = Image.Type.Sliced;
            cardBackground.color = Color.white;
        }
        else
        {
            cardBackground.color = fallbackColor;
        }
    }

    private void ApplyActionButtonSprite(Sprite sprite, Color fallbackColor)
    {
        if (actionButtonBackground == null) return;
        if (sprite != null)
        {
            actionButtonBackground.sprite = sprite;
            actionButtonBackground.type = Image.Type.Sliced;
            actionButtonBackground.color = Color.white;
        }
        else
        {
            actionButtonBackground.color = fallbackColor;
        }
    }

    public void Setup(RecipeData recipe, ItemContainer backpack, bool isCurrentlySelected, System.Action onAutoFill, ItemContainer chest = null, System.Action onQuickCook = null)
    {
        currentRecipe = recipe;
        if (recipe == null) return;

        // Visuals
        TextMeshProUGUI rowTMP = transform.Find("InfoColumn/TitleRow")?.GetComponent<TextMeshProUGUI>();
        if (rowTMP != null)
        {
            rowTMP.text = "";
            rowTMP.enabled = false;
            Destroy(rowTMP);
        }

        // Check unlocked state
        bool isUnlocked = ProgressionManager.Instance != null
            ? ProgressionManager.Instance.IsRecipeUnlocked(recipe)
            : recipe.isDefaultUnlocked;

        if (!isUnlocked)
        {
            Sprite lockedCard = lockedCardSprite != null ? lockedCardSprite : DungeonUIAssetHelper.FindSprite("Atom_Card_Missing");
            ApplyCardSprite(lockedCard, new Color(0.18f, 0.14f, 0.12f, 0.96f));

            if (titleText != null)
            {
                if (titleText.transform.parent != null) titleText.transform.parent.gameObject.SetActive(true);
                titleText.gameObject.SetActive(true);
                titleText.color = InkDark;
                titleText.text = "<color=#6B3A18>??? [CHƯA MỞ KHÓA]</color>";
            }

            if (starsText != null)
            {
                starsText.gameObject.SetActive(false);
            }

            if (dishIcon != null)
            {
                dishIcon.sprite = null;
                dishIcon.gameObject.SetActive(false);
            }

            if (detailText != null)
            {
                detailText.color = InkBody;
                detailText.text = "<color=#6B3A18>Thử kết hợp 4 nguyên liệu và nấu để mở khóa công thức!</color>";
            }

            if (lockIcon != null)
            {
                lockIcon.SetActive(true);
            }

            if (actionButton != null)
            {
                actionButton.onClick.RemoveAllListeners();
                if (actionButtonText != null)
                {
                    actionButtonText.text = "KHÓA";
                    actionButtonText.color = new Color(0.42f, 0.23f, 0.09f, 1f);
                }
                Sprite missBtn = missingButtonSprite != null ? missingButtonSprite : DungeonUIAssetHelper.FindSprite("Btn_Missing_Ingredients");
                ApplyActionButtonSprite(missBtn, new Color(0.28f, 0.22f, 0.20f, 0.95f));
                actionButton.interactable = false;
            }
            return;
        }

        if (dishIcon != null)
        {
            dishIcon.color = Color.white;
        }

        if (lockIcon != null)
        {
            lockIcon.SetActive(false);
        }

        if (titleText != null)
        {
            if (titleText.transform.parent != null) titleText.transform.parent.gameObject.SetActive(true);
            titleText.gameObject.SetActive(true);
            titleText.color = InkDark;
            titleText.text = recipe.DisplayName;
        }
        if (detailText != null)
        {
            detailText.color = InkBody;
        }
        if (starsText != null) starsText.gameObject.SetActive(false);

        Sprite cardSpr = isCurrentlySelected
            ? (selectedCardSprite != null ? selectedCardSprite : DungeonUIAssetHelper.FindSprite("Atom_Card_Missing"))
            : (normalCardSprite != null ? normalCardSprite : DungeonUIAssetHelper.FindSprite("Atom_Card_Missing"));
        ApplyCardSprite(cardSpr, isCurrentlySelected ? new Color(0.32f, 0.24f, 0.14f, 0.98f) : new Color(0.20f, 0.15f, 0.12f, 0.96f));

        if (dishIcon != null)
        {
            if (recipe.resultFood != null)
            {
                dishIcon.sprite = recipe.resultFood.itemIcon;
                dishIcon.gameObject.SetActive(dishIcon.sprite != null);
            }
            else
            {
                dishIcon.sprite = null;
                dishIcon.gameObject.SetActive(false);
            }
        }

        // Details (Buffs / Stats & Ingredients)
        if (detailText != null)
        {
            StringBuilder sb = new StringBuilder();
            if (recipe.resultFood != null)
            {
                if (recipe.resultFood.healthValue > 0) sb.Append($"Hồi {recipe.resultFood.healthValue} HP");
                if (recipe.resultFood.hungerValue > 0)
                {
                    if (sb.Length > 0) sb.Append(" & ");
                    sb.Append($"{recipe.resultFood.hungerValue} Độ No");
                }
                if (recipe.resultFood.foodBuff != null && recipe.resultFood.foodBuff.Length > 0)
                {
                    List<string> bList = new List<string>();
                    for (int i = 0; i < recipe.resultFood.foodBuff.Length; i++)
                    {
                        var fb = recipe.resultFood.foodBuff[i];
                        if (fb != null && fb.buffs != null)
                        {
                            string sign = fb.buffValue > 0 ? "+" : "";
                            string statShort = CombatUI.GetBuffStatLabel(fb.buffs);
                            string durShort = fb.buffDurationType switch
                            {
                                FoodData.BuffDurationType.Floor => $"{fb.buffDuration} Tầng",
                                FoodData.BuffDurationType.Combat => $"{fb.buffDuration} Trận",
                                _ => $"{fb.buffDuration} Lượt"
                            };
                            bList.Add($"{sign}{fb.buffValue} {statShort} ({durShort})");
                        }
                    }
                    if (bList.Count > 0)
                    {
                        sb.Append($" [{string.Join(", ", bList)}]");
                    }
                }
            }
            if (recipe.isCategoryRecipe)
            {
                sb.Append(" | Cần: ");
                List<string> reqs = new List<string>();
                if (recipe.requiredVeggieCount > 0) reqs.Add($"{recipe.requiredVeggieCount} Rau củ bất kỳ");
                if (recipe.requiredMeatCount > 0) reqs.Add($"{recipe.requiredMeatCount} Thịt bất kỳ");
                sb.Append(string.Join(" + ", reqs));
            }
            else
            {
                sb.Append(" | Cần: ");
                if (recipe.ingredients != null)
                {
                    for (int i = 0; i < recipe.ingredients.Length; i++)
                    {
                        var req = recipe.ingredients[i];
                        if (req != null && req.item != null)
                        {
                            if (i > 0) sb.Append(" + ");
                            sb.Append($"{req.item.itemName}x{req.amount}");
                        }
                    }
                }
            }
            detailText.text = sb.ToString();
        }

        // Button state
        bool canCook = CookingManager.Instance != null && CookingManager.Instance.CanCook(recipe, backpack, chest);

        if (actionButton != null)
        {
            actionButton.onClick.RemoveAllListeners();

            if (isCurrentlySelected)
            {
                if (actionButtonText != null)
                {
                    actionButtonText.text = onQuickCook != null ? "NẤU NGAY" : "ĐANG CHỌN";
                    actionButtonText.color = onQuickCook != null ? new Color(0.08f, 0.35f, 0.14f, 1f) : new Color(0.22f, 0.13f, 0.06f, 1f);
                }
                DungeonUIAssetHelper.ConfigureButtonSpriteStates(
                    actionButton,
                    actionButtonBackground,
                    "Btn_Parchment_Normal",
                    "Btn_Parchment_Hover",
                    "Btn_Parchment_Pressed",
                    "Btn_Parchment_Disabled");
                if (actionButtonBackground != null)
                {
                    actionButtonBackground.color = onQuickCook != null
                        ? new Color(0.84f, 0.98f, 0.80f, 1f)
                        : new Color(1.0f, 0.88f, 0.56f, 1f);
                }
                actionButton.interactable = onQuickCook != null;
                if (onQuickCook != null)
                {
                    actionButton.onClick.AddListener(() => onQuickCook.Invoke());
                }
            }
            else if (canCook)
            {
                if (actionButtonText != null)
                {
                    actionButtonText.text = "TỰ ĐIỀN";
                    actionButtonText.color = new Color(0.086f, 0.396f, 0.204f, 1f);
                }
                DungeonUIAssetHelper.ConfigureButtonSpriteStates(
                    actionButton,
                    actionButtonBackground,
                    "Btn_Parchment_Normal",
                    "Btn_Parchment_Hover",
                    "Btn_Parchment_Pressed",
                    "Btn_Parchment_Disabled");
                if (actionButtonBackground != null) actionButtonBackground.color = Color.white;
                actionButton.interactable = true;
                actionButton.onClick.AddListener(() => onAutoFill?.Invoke());
            }
            else
            {
                if (actionButtonText != null)
                {
                    actionButtonText.text = "THIẾU NL";
                    actionButtonText.color = new Color(0.42f, 0.23f, 0.09f, 1f);
                }
                DungeonUIAssetHelper.ConfigureButtonSpriteStates(
                    actionButton,
                    actionButtonBackground,
                    "Btn_Parchment_Disabled",
                    "Btn_Parchment_Hover",
                    "Btn_Parchment_Pressed",
                    "Btn_Parchment_Disabled");
                if (actionButtonBackground != null) actionButtonBackground.color = Color.white;
                actionButton.interactable = false;
            }
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (currentRecipe == null || currentRecipe.resultFood == null) return;
        bool isUnlocked = ProgressionManager.Instance != null
            ? ProgressionManager.Instance.IsRecipeUnlocked(currentRecipe)
            : currentRecipe.isDefaultUnlocked;
        if (!isUnlocked) return;

        ItemTooltipUI.EnsureInstance()?.Show(currentRecipe.resultFood, transform.position);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        ItemTooltipUI.Instance?.Hide();
    }

    private void OnDisable()
    {
        ItemTooltipUI.Instance?.Hide();
    }
}
