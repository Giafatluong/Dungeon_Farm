using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class StatueUI
{
    #region Run Blessings UI (Divine Blessings & Build Paths)
    private Material blessingStatusGlowMat;
    private float blessingSelectBurstTimer = 0f;
    private bool hasActiveBlessingGlow = false;
    private Color activeBlessingGlowColor = new Color(1f, 0.84f, 0.22f, 1f);

    public void UpdateBlessingDisplay()
    {
        if (blessingStatusText == null) return;

        bool isStarter = ProgressionManager.Instance != null && ProgressionManager.Instance.IsStarterProtectionActive();
        BlessingType currentType = ProgressionManager.Instance != null ? ProgressionManager.Instance.activeBlessing : BlessingType.None;

        if (isStarter)
        {
            blessingStatusText.text = "<b><color=#55CCFF>[BẢO HỘ TÂN THỦ] Thần Linh Che Chở:</color></b> Tự động bảo vệ ba lô của bạn (không bị rơi vật phẩm khi gục ngã ở Tầng 1 trước khi hạ Boss Tầng 1)!";
            if (blessingButtonText != null) blessingButtonText.text = "Đổi Phước Lành";
            hasActiveBlessingGlow = true;
            activeBlessingGlowColor = new Color(0.35f, 0.82f, 1f, 1f);
        }
        else if (currentType != BlessingType.None)
        {
            BlessingInfo info = BlessingDatabase.GetBlessingInfo(currentType);
            string hex = info != null ? ColorUtility.ToHtmlStringRGB(info.color) : "55CCFF";
            string title = info != null ? info.title : currentType.ToString();
            string icon = info != null ? info.iconSymbol : "[BUFF]";
            string desc = info != null ? info.description : "";
            blessingStatusText.text = $"<b><color=#{hex}>[HIỆU LỰC] {icon} {title}:</color></b> {desc} <i><color=#AAAAAA>(Hết hạn vào cuối ngày, khi gục ngã hoặc hoàn thành hầm ngục)</color></i>";
            if (blessingButtonText != null) blessingButtonText.text = "Đổi Phước Lành";
            hasActiveBlessingGlow = true;
            activeBlessingGlowColor = info != null ? info.color : new Color(1f, 0.84f, 0.22f, 1f);
        }
        else
        {
            blessingStatusText.text = "<b><color=#FFCC44>[CHƯA CHỌN PHƯỚC LÀNH]</color></b> Hãy chọn một phước lành để gia tăng sức mạnh trước khi tiến vào Hầm Ngục!";
            if (blessingButtonText != null) blessingButtonText.text = "Chọn Phước Lành";
            hasActiveBlessingGlow = false;
        }

        EnsureBlessingStatusGlowMaterial();
        ApplyBlessingStatusGlowState();
    }

    private void EnsureBlessingStatusGlowMaterial()
    {
        if (blessingStatusText == null || blessingStatusGlowMat != null) return;
        if (blessingStatusText.fontSharedMaterial == null) return;

        blessingStatusGlowMat = new Material(blessingStatusText.fontSharedMaterial);
        blessingStatusGlowMat.hideFlags = HideFlags.HideAndDontSave;
        blessingStatusText.fontMaterial = blessingStatusGlowMat;
    }

    private void ApplyBlessingStatusGlowState()
    {
        if (blessingStatusGlowMat == null) return;

        if (hasActiveBlessingGlow)
        {
            blessingStatusGlowMat.EnableKeyword(ShaderUtilities.Keyword_Outline);
            blessingStatusGlowMat.EnableKeyword(ShaderUtilities.Keyword_Glow);
            if (blessingStatusGlowMat.HasProperty(ShaderUtilities.ID_GlowOuter))
                blessingStatusGlowMat.SetFloat(ShaderUtilities.ID_GlowOuter, 0.35f);
            UpdateBlessingTextGlowAnimation();
        }
        else
        {
            blessingStatusGlowMat.DisableKeyword(ShaderUtilities.Keyword_Outline);
            blessingStatusGlowMat.DisableKeyword(ShaderUtilities.Keyword_Glow);
            if (blessingStatusGlowMat.HasProperty(ShaderUtilities.ID_OutlineWidth))
                blessingStatusGlowMat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
            if (blessingStatusGlowMat.HasProperty(ShaderUtilities.ID_GlowPower))
                blessingStatusGlowMat.SetFloat(ShaderUtilities.ID_GlowPower, 0f);
        }
    }

    private void UpdateBlessingTextGlowAnimation()
    {
        if (!hasActiveBlessingGlow || blessingStatusText == null || !blessingStatusText.gameObject.activeInHierarchy) return;

        if (blessingSelectBurstTimer > 0f)
        {
            blessingSelectBurstTimer = Mathf.Max(0f, blessingSelectBurstTimer - Time.unscaledDeltaTime);
        }

        EnsureBlessingStatusGlowMaterial();
        if (blessingStatusGlowMat == null) return;

        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f);
        float burst = blessingSelectBurstTimer > 0f ? (blessingSelectBurstTimer / 1.2f) : 0f;

        Color brightCol = Color.Lerp(activeBlessingGlowColor, new Color(1f, 0.96f, 0.72f, 1f), Mathf.Clamp01(pulse * 0.45f + burst * 0.65f));
        brightCol.a = 1f;

        if (blessingStatusGlowMat.HasProperty(ShaderUtilities.ID_OutlineWidth))
            blessingStatusGlowMat.SetFloat(ShaderUtilities.ID_OutlineWidth, Mathf.Clamp(Mathf.Lerp(0.14f, 0.24f, pulse) + burst * 0.08f, 0f, 0.45f));
        if (blessingStatusGlowMat.HasProperty(ShaderUtilities.ID_OutlineColor))
            blessingStatusGlowMat.SetColor(ShaderUtilities.ID_OutlineColor, brightCol);
        if (blessingStatusGlowMat.HasProperty(ShaderUtilities.ID_GlowColor))
            blessingStatusGlowMat.SetColor(ShaderUtilities.ID_GlowColor, new Color(brightCol.r, brightCol.g, brightCol.b, 0.75f));
        if (blessingStatusGlowMat.HasProperty(ShaderUtilities.ID_GlowPower))
            blessingStatusGlowMat.SetFloat(ShaderUtilities.ID_GlowPower, Mathf.Clamp01(Mathf.Lerp(0.35f, 0.85f, pulse) + burst * 0.25f));
    }

    private void CleanupBlessingTextGlowMaterial()
    {
        if (blessingStatusGlowMat != null)
        {
            Destroy(blessingStatusGlowMat);
            blessingStatusGlowMat = null;
        }
    }

    public void ShowBlessingSelectionModal()
    {
        if (blessingModalPanel == null) AutoBindReferences();
        if (blessingModalPanel == null)
        {
            EnsureProceduralBlessingModal();
        }

        if (blessingModalPanel != null)
        {
            EnsureBlessingModalLayout();
            blessingModalPanel.SetActive(true);
            blessingModalPanel.transform.SetAsLastSibling();
            RefreshBlessingCards();
        }
    }

    private void EnsureBlessingModalLayout()
    {
        if (blessingModalPanel == null) return;

        // Ensure DialogBox panel size is large and tall for 1080p
        Transform dialogBox = blessingModalPanel.transform.Find("DialogBox");
        if (dialogBox == null && blessingModalPanel.transform.childCount > 0)
        {
            dialogBox = blessingModalPanel.transform.GetChild(0);
        }
        if (dialogBox != null)
        {
            RectTransform dRT = dialogBox.GetComponent<RectTransform>();
            if (dRT != null)
            {
                dRT.sizeDelta = new Vector2(1180f, 860f);
            }
        }

        // Ensure CardsContainer has proper grid dimensions for tall 246 x 366 Figma GOTY cards
        Transform containerTr = dialogBox != null ? dialogBox.Find("CardsContainer") : blessingModalPanel.transform.Find("CardsContainer");
        if (containerTr != null)
        {
            RectTransform cRT = containerTr.GetComponent<RectTransform>();
            if (cRT != null)
            {
                cRT.anchoredPosition = new Vector2(0, -32f);
                cRT.sizeDelta = new Vector2(-48f, -96f);
            }
            GridLayoutGroup glg = containerTr.GetComponent<GridLayoutGroup>();
            if (glg != null)
            {
                glg.cellSize = new Vector2(246f, 366f);
                glg.spacing = new Vector2(16f, 14f);
                glg.padding = new RectOffset(16, 16, 8, 8);
                glg.childAlignment = TextAnchor.MiddleCenter;
                glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                glg.constraintCount = 4;
            }
        }
    }

    public void EnsureProceduralBlessingModal()
    {
        if (blessingModalPanel == null)
        {
            AutoBindReferences();
        }
    }

    public void CloseBlessingSelectionModal()
    {
        if (blessingModalPanel != null)
        {
            blessingModalPanel.SetActive(false);
        }
    }

    public void RefreshBlessingCards()
    {
        if (blessingCards == null || blessingCards.Count == 0)
        {
            if (blessingModalPanel != null)
            {
                blessingCards = new List<BlessingCardUI>(blessingModalPanel.GetComponentsInChildren<BlessingCardUI>(true));
            }
        }

        if (blessingCards != null)
        {
            for (int i = 0; i < blessingCards.Count; i++)
            {
                if (blessingCards[i] != null)
                {
                    blessingCards[i].UpdateVisuals(OnBlessingCardSelected);
                }
            }
        }
    }

    private void OnBlessingCardSelected(BlessingType type)
    {
        blessingSelectBurstTimer = 1.2f;
        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.SetBlessing(type);
        }
        AudioManager.Instance?.PlayBuffSFX();
        UpdateBlessingDisplay();
        RefreshBlessingCards(); // Instantly update active card gold border, keep modal open for free switching
        if (blessingCards != null)
        {
            for (int i = 0; i < blessingCards.Count; i++)
            {
                if (blessingCards[i] != null && blessingCards[i].blessingType == type)
                {
                    blessingCards[i].PlaySelectionFlash();
                    break;
                }
            }
        }
        BlessingInfo info = BlessingDatabase.GetBlessingInfo(type);
        SetFeedback($"<color=#55FF88>[PHƯỚC LÀNH ĐÃ ĐỔI] Kích hoạt nhánh: {info?.title ?? type.ToString()}!</color>");
    }
    #endregion
}
