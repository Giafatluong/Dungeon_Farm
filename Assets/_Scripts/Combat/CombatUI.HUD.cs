using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class CombatUI
{
    #region HUD Refresh & Status Display
    private int cachedHp = -1, cachedMaxHp = -1;
    private int cachedHunger = -1, cachedMaxHunger = -1;
    private int cachedAP = -1, cachedMaxAP = -1;
    private int cachedAtk = -1, cachedDef = -1, cachedSpd = -1, cachedDefendCount = -1;
    private int cachedBuffCount = -1;

    private bool? cachedIsPlayerTurn = null;
    private bool? cachedHasAP = null;
    private bool? cachedIsAlive = null;
    private bool? cachedIsActing = null;
    private bool? cachedCanFreeEat = null;
    private bool? cachedIsAtEntrance = null;
    private bool? cachedHasDefended = null;
    private bool? cachedHasEaten = null;
    private int cachedPreviewAtk = -1;
    private int cachedTargetDef = -1;
    private int cachedTutPhase = -999;
    private bool _playerNameAssigned = false;
    private readonly System.Text.StringBuilder _hudSb = new(160);

    public void InvalidateHUDCache()
    {
        _playerNameAssigned = false;
        cachedHp = -1; cachedMaxHp = -1; cachedHunger = -1; cachedMaxHunger = -1;
        cachedAP = -1; cachedMaxAP = -1;
        cachedAtk = -1; cachedDef = -1; cachedSpd = -1; cachedDefendCount = -1;
        cachedBuffCount = -1;
        cachedIsPlayerTurn = null;
        cachedHasAP = null;
        cachedIsAlive = null;
        cachedIsActing = null;
        cachedCanFreeEat = null;
        cachedIsAtEntrance = null;
        cachedHasDefended = null;
        cachedHasEaten = null;
        cachedPreviewAtk = -1;
        cachedTargetDef = -1;
        cachedTutPhase = -999;
    }

    public void RefreshAll()
    {
        InvalidateHUDCache();
        UpdatePlayerHUD();
        UpdateActionButtons();
        UpdateTurnBanner();
        if (targetSelector != null) UpdateTargetInfo(targetSelector.selectedEnemy);
        UpdateStageProgress();

        if (CampUI.Instance != null && CampUI.Instance.camp != null && CampUI.Instance.camp.isCampOpen)
        {
            CampUI.Instance.UpdatePlayerStatusUI();
        }
    }

    public void UpdatePlayerHUD()
    {
        if (playerStats == null) return;

        if (!_playerNameAssigned && playerNameText != null)
        {
            playerNameText.text = "NGƯỜI CHƠI";
            _playerNameAssigned = true;
        }

        int curHp = playerStats.currentHealth;
        int maxHp = playerStats.maxHealth;
        if (curHp != cachedHp || maxHp != cachedMaxHp)
        {
            cachedHp = curHp;
            cachedMaxHp = maxHp;
            if (hpFillImage != null)
            {
                float hpRatio = maxHp > 0 ? (float)curHp / maxHp : 0f;
                hpFillImage.fillAmount = hpRatio;
                hpFillImage.gameObject.SetActive(hpRatio > 0.001f);
                if (hpRatio > 0.5f) hpFillImage.color = new Color(0.25f, 0.85f, 0.35f);
                else if (hpRatio > 0.25f) hpFillImage.color = new Color(0.95f, 0.8f, 0.15f);
                else hpFillImage.color = new Color(0.95f, 0.25f, 0.25f);
            }
            if (hpText != null) hpText.text = $"<color=#FF6B6B>Máu: {curHp} / {maxHp}</color>";
        }

        int curHunger = playerStats.currentHunger;
        int maxHunger = playerStats.maxHunger;
        if (curHunger != cachedHunger || maxHunger != cachedMaxHunger)
        {
            cachedHunger = curHunger;
            cachedMaxHunger = maxHunger;
            if (hungerFillImage != null)
            {
                float hungerRatio = maxHunger > 0 ? (float)curHunger / maxHunger : 0f;
                hungerFillImage.fillAmount = hungerRatio;
                hungerFillImage.gameObject.SetActive(hungerRatio > 0.001f);
                PlayerStats.FullnessTier tier = playerStats.GetCurrentFullnessTier();
                hungerFillImage.color = tier switch
                {
                    PlayerStats.FullnessTier.Hungry => new Color(1f, 0.45f, 0.25f),
                    PlayerStats.FullnessTier.Satiated => new Color(0.35f, 0.95f, 0.45f),
                    PlayerStats.FullnessTier.Overstuffed => new Color(1f, 0.85f, 0.2f),
                    _ => Color.white
                };
            }
            if (hungerText != null)
            {
                PlayerStats.FullnessTier tier = playerStats.GetCurrentFullnessTier();
                string tierTag = tier switch
                {
                    PlayerStats.FullnessTier.Hungry => " <color=#FF6B6B><b>[Đói]</b></color>",
                    PlayerStats.FullnessTier.Satiated => " <color=#50FA7B><b>[No Nê]</b></color>",
                    PlayerStats.FullnessTier.Overstuffed => " <color=#FFD700><b>[Bội Thực]</b></color>",
                    _ => ""
                };
                hungerText.text = $"<color=#FFD043>Độ No: {curHunger} / {maxHunger}</color>{tierTag}";
            }
        }

        int curAP = playerStats.currentAP;
        int maxAP = playerStats.maxAP;
        if (curAP != cachedAP || maxAP != cachedMaxAP)
        {
            cachedAP = curAP;
            cachedMaxAP = maxAP;
            if (apText != null)
            {
                _hudSb.Clear();
                for (int i = 0; i < maxAP; i++)
                {
                    _hudSb.Append(i < curAP ? "<color=#00FFAA><b>[AP]</b></color> " : "<color=#556677><b>[--]</b></color> ");
                }
                _hudSb.Append(" <size=12><color=#A0EEDD>Thể Lực: ").Append(curAP).Append('/').Append(maxAP).Append("</color></size>");
                apText.text = _hudSb.ToString();
            }
        }

        int atk = playerStats.GetCurrentATK();
        int def = playerStats.GetCurrentDEF();
        int spd = playerStats.GetCurrentSpeed();
        int shield = playerStats.currentShield;
        if (atk != cachedAtk || def != cachedDef || spd != cachedSpd || shield != cachedDefendCount)
        {
            cachedAtk = atk;
            cachedDef = def;
            cachedSpd = spd;
            cachedDefendCount = shield;
            if (statsText != null)
            {
                string shieldStr = shield > 0 ? $" <color=#50D8FF>(+{shield} Giáp)</color>" : "";
                statsText.text = $"<color=#FFA726><b>Công: {atk}</b></color>    <color=#50D8FF><b>Thủ: {def}</b></color>{shieldStr}    <color=#FFEE55><b>Tốc: {spd}</b></color>";
            }
        }

        int buffCount = playerStats.activeBuffs != null ? playerStats.activeBuffs.Count : 0;
        int buffHash = buffCount;
        if (playerStats.activeBuffs != null)
        {
            for (int i = 0; i < playerStats.activeBuffs.Count; i++)
            {
                ActiveBuff b = playerStats.activeBuffs[i];
                if (b != null && b.buff != null)
                {
                    buffHash = unchecked(buffHash * 397 ^ (b.buffValue * 17 + b.remainingDuration * 31 + (int)b.buffDurationType + (int)b.buff.buffType * 7));
                }
            }
        }

        if (buffHash != cachedBuffCount)
        {
            cachedBuffCount = buffHash;
            if (buffsText != null)
            {
                if (buffCount == 0)
                {
                    buffsText.text = "Hiệu ứng: Không có";
                }
                else
                {
                    _hudSb.Clear();
                    _hudSb.Append("Hiệu ứng:");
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
                            string bColor = b.buffValue >= 0 ? "#66CCFF" : "#FF7777";
                            string statLabel = GetBuffStatLabel(b.buff);
                            _hudSb.Append(" <color=").Append(bColor).Append(">[").Append(sign).Append(b.buffValue)
                                  .Append(' ').Append(statLabel).Append(" (").Append(b.remainingDuration).Append(' ')
                                  .Append(durType).Append(")]</color>");
                        }
                    }
                    buffsText.text = _hudSb.ToString();
                }
            }
        }

        EnsurePlayerBuffBar();
        if (playerBuffBar != null && playerBuffBar.trackedPlayer != playerStats)
        {
            playerBuffBar.SetPlayerTarget(playerStats);
        }
    }

    private bool _searchedPlayerBuffBar = false;

    public void EnsurePlayerBuffBar()
    {
        if (playerBuffBar != null || _searchedPlayerBuffBar) return;
        _searchedPlayerBuffBar = true;
        Transform parent = buffsText != null ? buffsText.transform.parent : (hpFillImage != null ? hpFillImage.transform.parent : null);
        if (parent == null) return;

        Transform existing = parent.Find("PlayerBuffBar") ?? parent.Find("BuffBar");
        if (existing != null)
        {
            playerBuffBar = existing.GetComponent<BuffBarUI>();
            if (buffsText != null) buffsText.gameObject.SetActive(false);
            if (playerBuffBar != null) return;
        }

        BuffBarUI childBuff = parent.GetComponentInChildren<BuffBarUI>(true);
        if (childBuff != null)
        {
            playerBuffBar = childBuff;
            if (buffsText != null) buffsText.gameObject.SetActive(false);
        }
    }

    public void EnsureTargetBuffBar()
    {
        if (targetBuffBar != null) return;
        if (targetInfoPanel == null) return;

        Transform existing = targetInfoPanel.transform.Find("TargetBuffBar") ?? targetInfoPanel.transform.Find("BuffBar");
        if (existing != null)
        {
            targetBuffBar = existing.GetComponent<BuffBarUI>();
            if (targetBuffBar != null) return;
        }

        BuffBarUI childBuff = targetInfoPanel.GetComponentInChildren<BuffBarUI>(true);
        if (childBuff != null)
        {
            targetBuffBar = childBuff;
        }
    }
    #endregion
}
