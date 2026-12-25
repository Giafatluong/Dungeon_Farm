using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class CombatUI
{
    #region Victory, Defeat & Flow Screens
    public void ShowVictoryScreen(string details = "")
    {
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
            if (victoryText != null)
            {
                victoryText.text = string.IsNullOrEmpty(details)
                    ? "CHIẾN THẮNG HẦM NGỤC!\n\nBạn đã chinh phục hầm ngục và đánh bại Thủ Lĩnh!\nToàn bộ chiến lợi phẩm và nông sản đã được bảo toàn an toàn."
                    : details;
            }
        }
    }

    public void ShowDefeatScreen()
    {
        if (defeatPanel != null)
        {
            defeatPanel.SetActive(true);
            if (defeatText != null)
            {
                ProgressionManager pm = ProgressionManager.Instance;
                bool isProtected = ProgressionManager.LastDefeatKeepLootTriggered ||
                                   (pm != null && (pm.HasBlessing(BlessingType.KeepLootOnDefeat) || pm.IsStarterProtectionActive()));
                defeatText.text = isProtected
                    ? "THẤT BẠI TRONG CHIẾN ĐẤU!\n\nBạn đã bị đánh gục trong hầm ngục.\nNhờ Phước Lành / Bảo Hộ Tân Thủ, toàn bộ vật phẩm trong ba lô vẫn được giữ nguyên."
                    : "THẤT BẠI TRONG CHIẾN ĐẤU!\n\nBạn đã bị đánh gục trong hầm ngục.\nBạn bị rơi mất khoảng 35% tài nguyên trong ba lô. Công cụ, trang bị và món ăn vẫn được giữ.";
            }
        }
    }

    private void HandleRunEnded(bool isVictory)
    {
        if (isVictory)
        {
            ShowVictoryScreen();
        }
        else
        {
            ShowDefeatScreen();
        }
    }

    public void OnReturnToBaseClicked()
    {
        DungeonSummaryUI summary = DungeonSummaryUI.EnsureInstance();
        if (summary != null)
        {
            summary.Show(DungeonSummaryUI.ExpeditionResult.Victory, PerformReturnToBase);
            return;
        }

        PerformReturnToBase();
    }

    public void OnReturnToBaseAfterDefeatClicked()
    {
        DungeonSummaryUI summary = DungeonSummaryUI.EnsureInstance();
        if (summary != null)
        {
            summary.Show(DungeonSummaryUI.ExpeditionResult.Defeat, PerformReturnToBase);
            return;
        }

        PerformReturnToBase();
    }

    private void PerformReturnToBase()
    {
        DungeonEntrance.SetReturnToEntranceFlag();

        if (!DungeonSummaryUI.HasConfirmedReturn)
        {
            DungeonSummaryUI.AdvanceDayOnReturnStatic(1);
        }

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadBase();
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("Base");
        }
    }

    public void ShowRewardScreen(string rewardDesc)
    {
        if (rewardPanel != null)
        {
            rewardPanel.SetActive(true);
            rewardPanel.transform.SetAsLastSibling();

            TextMeshProUGUI titleText = rewardPanel.transform.Find("Box/Title")?.GetComponent<TextMeshProUGUI>();
            if (titleText != null)
            {
                titleText.text = "PHẦN THƯỞNG PHÒNG KHO BÁU!";
            }

            if (rewardDescriptionText != null)
            {
                rewardDescriptionText.text = $"PHÒNG KHO BÁU!\n\n{rewardDesc}";
            }
        }
    }

    public void ShowWaveVictoryScreen(int waveIndex, List<ItemSlot> waveLoot)
    {
        if (rewardPanel == null)
        {
            if (waveManager == null) waveManager = FindFirstObjectByType<WaveManager>();
            if (waveManager != null) waveManager.Continue();
            return;
        }

        if (rewardPanel != null)
        {
            rewardPanel.SetActive(true);
            rewardPanel.transform.SetAsLastSibling();

            TextMeshProUGUI titleText = rewardPanel.transform.Find("Box/Title")?.GetComponent<TextMeshProUGUI>();
            if (titleText != null)
            {
                titleText.text = $"VƯỢT QUA ĐỢT {waveIndex + 1}!";
            }

            if (rewardDescriptionText != null)
            {
                System.Text.StringBuilder sb = new();
                sb.AppendLine("<size=18><color=#B0BEC5>Tất cả quái vật đã bị tiêu diệt!</color></size>\n");

                if (waveLoot != null && waveLoot.Count > 0)
                {
                    sb.AppendLine("<size=20><color=#FFD700>Chiến lợi phẩm thu được từ quái vật:</color></size>");
                    Dictionary<ItemData, int> combined = new();
                    foreach (var slot in waveLoot)
                    {
                        if (slot == null || slot.itemData == null || slot.amount <= 0) continue;
                        if (combined.ContainsKey(slot.itemData)) combined[slot.itemData] += slot.amount;
                        else combined[slot.itemData] = slot.amount;
                    }

                    foreach (var kvp in combined)
                    {
                        sb.AppendLine($"* <color=#FFFFFF>{kvp.Key.itemName}</color> <color=#A8E6CF>x{kvp.Value}</color>");
                    }
                }
                else
                {
                    sb.AppendLine("<color=#888888>(Không có chiến lợi phẩm rơi trong đợt này)</color>");
                }

                rewardDescriptionText.text = sb.ToString();
            }

            if (rewardClaimButton != null)
            {
                TextMeshProUGUI btnText = rewardClaimButton.GetComponentInChildren<TextMeshProUGUI>();
                if (btnText != null)
                {
                    btnText.text = "TIẾP TỤC";
                }
            }
        }
    }

    public void OnRewardClaimClicked()
    {
        if (rewardPanel != null)
        {
            rewardPanel.SetActive(false);
        }

        if (waveManager == null) waveManager = FindFirstObjectByType<WaveManager>();
        if (waveManager != null)
        {
            waveManager.Continue();
        }
    }
    #endregion
}
