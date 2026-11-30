using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class KitchenUI
{
    #region Cooking Execution & Progress
    private void OnCookButtonClicked()
    {
        if (currentStation == null) currentStation = KitchenStation.Instance;

        // 1. If cooked food is ready to claim, claim it!
        if (currentStation != null && currentStation.hasCompletedFood)
        {
            ClaimCookedFood();
            return;
        }

        // 2. If already cooking on station, wait for completion
        if (currentStation != null && currentStation.isCooking)
        {
            ShowToast("Bếp đang nấu sôi sùng sục, vui lòng chờ một chút!");
            return;
        }

        // 3. Strict 4-slot ingredient check
        if (potSlots.Count < MAX_POT_SLOTS)
        {
            ShowToast($"<color=#FFCC00>Cần đặt đủ {MAX_POT_SLOTS} ô nguyên liệu vào nồi (hiện có: {potSlots.Count}/{MAX_POT_SLOTS} ô) mới có thể nấu!</color>");
            return;
        }

        if (CookingManager.Instance == null || backpackContainer == null || currentStation == null) return;

        RecipeData matchedRecipe = CookingManager.Instance.MatchRecipe(potSlots);
        potSlots.Clear();

        currentStation.StartCooking(matchedRecipe, 4.0f);
        PlayerStats.Instance?.SaveBackpack(false);

        ShowToast("Bắt đầu nấu ăn! Bạn có thể đóng cửa sổ đi làm việc khác, món ăn sẽ tự sôi trên bếp.");
        RefreshUI();
    }

    public void ClaimCookedFood()
    {
        if (currentStation == null || !currentStation.hasCompletedFood) return;

        RecipeData dish = currentStation.completedRecipe;
        int amount = currentStation.completedAmount;

        bool success = currentStation.ClaimFood(backpackContainer, out string failReason);
        if (success)
        {
            TutorialManager.Instance?.NotifyDishCooked();
            string dishName = dish != null ? dish.DisplayName : "Món ăn";
            ShowToast($"Đã nhận món: <color=#88FF88>{dishName}</color> x{amount} vào Balo!");
            RefreshUI();
        }
        else
        {
            ShowToast($"<color=#FFAA00>{failReason}</color>");
        }
    }

    public void OnStationFinishedCooking()
    {
        RefreshUI();
        if (currentStation != null && currentStation.completedRecipe != null)
        {
            ShowToast($"Đã nấu xong: <color=#88FF88>{currentStation.completedRecipe.DisplayName}</color>! Nhấp [NHẬN MÓN ĂN] để nhận vào Balo.");
        }
        else
        {
            ShowToast("<color=#FF6666>Nấu thất bại! Các nguyên liệu bị cháy khét thành tro.</color>");
        }
    }

    private void OnCancelButtonClicked()
    {
        if (currentStation != null && (currentStation.isCooking || (currentStation.hasCompletedFood && currentStation.completedRecipe.resultFood == null)))
        {
            currentStation.CancelCooking();
            ShowToast("<color=#FF8888>Đã tắt bếp và hủy mẻ nấu ăn hiện tại.</color>");
            RefreshUI();
        }
        else
        {
            ReturnAllPotItemsToBackpack();
            ShowToast("Đã dọn sạch nồi và trả nguyên liệu về Balo.");
        }
    }

    private void SetupProgressBarVisual()
    {
        // Visual styling authored directly in scenes/prefabs.
    }

    

    private void UpdateStoveControlsVisual()
    {
        if (currentStation == null) currentStation = KitchenStation.Instance;

        SetupProgressBarVisual();

        if (currentStation != null && currentStation.hasCompletedFood)
        {
            if (progressSlider != null) progressSlider.value = 1f;
            if (progressFillImage != null)
            {
                progressFillImage.gameObject.SetActive(true);
                progressFillImage.color = new Color(0.25f, 0.85f, 0.35f, 1f); // Vibrant completed green
            }
            if (progressStatusText != null) progressStatusText.text = "ĐÃ NẤU XONG!";
            if (stoveSubtitleText != null)
            {
                stoveSubtitleText.text = "Món Ăn Thơm Lừng Đã Hoàn Thành - Nhấp Nhận Để Bỏ Vào Balo!";
            }
            if (cookButtonText != null)
            {
                cookButtonText.text = "NHẬN MÓN ĂN";
                cookButtonText.color = Color.white;
            }
            if (cookButton != null)
            {
                cookButton.interactable = true;
                Image img = cookButton.GetComponent<Image>();
                if (img != null) img.color = new Color(0.22f, 0.68f, 0.28f, 1f);
            }
            if (cancelPotButton != null)
            {
                bool hasValidFood = currentStation.completedRecipe != null && currentStation.completedRecipe.resultFood != null;
                cancelPotButton.gameObject.SetActive(!hasValidFood);
            }
        }
        else if (currentStation != null && currentStation.isCooking)
        {
            float elapsed = Time.time - currentStation.cookStartTime;
            float dur = Mathf.Max(0.01f, currentStation.cookDuration);
            float pct = Mathf.Clamp01(elapsed / dur);
            if (progressSlider != null) progressSlider.value = pct;
            if (progressFillImage != null)
            {
                progressFillImage.gameObject.SetActive(pct > 0.001f);
                progressFillImage.color = new Color(1.0f, 0.65f, 0.15f, 1f); // Warm flame amber
            }
            if (progressStatusText != null)
            {
                progressStatusText.text = $"ĐANG NẤU... {Mathf.RoundToInt(pct * 100)}%";
            }
            if (stoveSubtitleText != null)
            {
                stoveSubtitleText.text = "Bếp Đang Nấu Sôi Sùng Sục - Bạn Có Thể Đóng Cửa Sổ Đi Làm Việc Khác...";
            }
            if (cookButtonText != null)
            {
                cookButtonText.text = "ĐANG NẤU...";
                cookButtonText.color = new Color(1f, 0.96f, 0.88f, 1f);
            }
            if (cookButton != null)
            {
                cookButton.interactable = false;
                Image img = cookButton.GetComponent<Image>();
                if (img != null) img.color = new Color(0.76f, 0.50f, 0.16f, 1f);
            }
            if (cancelPotButton != null)
            {
                cancelPotButton.gameObject.SetActive(true);
                cancelPotButton.interactable = true;
            }
        }
        else
        {
            // Initial / Idle state: NOT cooking!
            if (progressSlider != null) progressSlider.value = 0f;
            if (progressFillImage != null)
            {
                // Ensure fill is completely hidden when not cooking
                progressFillImage.gameObject.SetActive(false);
            }
            if (progressStatusText != null) progressStatusText.text = "SẴN SÀNG";
            if (stoveSubtitleText != null) stoveSubtitleText.text = "Đặt đúng 4 ô nguyên liệu vào nồi để nấu - Nhấp vào ô để lấy ra";
            if (cookButtonText != null)
            {
                cookButtonText.text = "BẮT ĐẦU NẤU MÓN";
                cookButtonText.color = new Color(0.22f, 0.13f, 0.06f, 1f);
            }
            if (cookButton != null)
            {
                cookButton.interactable = true;
                Image img = cookButton.GetComponent<Image>();
                if (img != null) img.color = new Color(0.98f, 0.68f, 0.14f, 1f);
            }
            if (cancelPotButton != null)
            {
                cancelPotButton.gameObject.SetActive(true);
                cancelPotButton.interactable = true;
            }
        }
    }
    #endregion
}
