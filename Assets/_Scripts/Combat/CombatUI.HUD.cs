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
    private bool? cachedIsCombatActive = null;
    private bool? cachedIsPreparing = null;
    private int cachedActionAP = -1;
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
        cachedIsCombatActive = null;
        cachedIsPreparing = null;
        cachedActionAP = -1;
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
            playerNameText.text = "NHÂN VẬT";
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
                if (hpRatio > 0.5f) hpFillImage.color = new Color(0.24f, 0.78f, 0.36f);
                else if (hpRatio > 0.25f) hpFillImage.color = new Color(0.92f, 0.74f, 0.16f);
                else hpFillImage.color = new Color(0.92f, 0.24f, 0.24f);
            }
            if (hpText != null) hpText.text = $"HP: {curHp} / {maxHp}";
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
                    PlayerStats.FullnessTier.Hungry => new Color(0.92f, 0.42f, 0.22f),
                    PlayerStats.FullnessTier.Satiated => new Color(0.30f, 0.80f, 0.42f),
                    PlayerStats.FullnessTier.Overstuffed => new Color(0.92f, 0.74f, 0.18f),
                    _ => new Color(0.68f, 0.58f, 0.28f)
                };
            }
            if (hungerText != null)
            {
                int pct = maxHunger > 0 ? Mathf.RoundToInt((float)curHunger / maxHunger * 100f) : 100;
                PlayerStats.FullnessTier tier = playerStats.GetCurrentFullnessTier();
                string tierTag = tier switch
                {
                    PlayerStats.FullnessTier.Hungry => " <color=#FCA5A5>(Đói)</color>",
                    PlayerStats.FullnessTier.Satiated => " <color=#86EFAC>(No)</color>",
                    PlayerStats.FullnessTier.Overstuffed => " <color=#FDE047>(Căng)</color>",
                    _ => ""
                };
                hungerText.text = $"No: {pct}%{tierTag}";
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
                string apCol = curAP > 0 ? "#6EE7B7" : "#94A3B8";
                apText.text = $"<color={apCol}><b>AP: {curAP} / {maxAP}</b></color>";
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
                string shieldStr = shield > 0 ? $" <color=#7DD3FC>(+{shield})</color>" : "";
                statsText.text = $"<color=#FDBA74><b>Công {atk}</b></color>  •  <color=#93C5FD><b>Thủ {def}</b></color>{shieldStr}  •  <color=#FEF08A><b>Tốc {spd}</b></color>";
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
                    buffsText.text = "";
                }
                else
                {
                    _hudSb.Clear();
                    for (int i = 0; i < playerStats.activeBuffs.Count; i++)
                    {
                        ActiveBuff b = playerStats.activeBuffs[i];
                        if (b != null && b.buff != null)
                        {
                            string sign = b.buffValue > 0 ? "+" : "";
                            string bColor = b.buffValue >= 0 ? "#66CCFF" : "#FF7777";
                            string statLabel = GetBuffStatLabel(b.buff);
                            _hudSb.Append("<color=").Append(bColor).Append(">[").Append(sign).Append(b.buffValue)
                                  .Append(' ').Append(statLabel).Append("]</color> ");
                        }
                    }
                    buffsText.text = _hudSb.ToString().TrimEnd();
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
