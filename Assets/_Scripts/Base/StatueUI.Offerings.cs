using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class StatueUI
{
    public void CheckOfferingCompletion(Offering offering)
    {
        if (offering == null) return;

        bool alreadyDone = ProgressionManager.Instance != null
            ? ProgressionManager.Instance.IsOfferingCompleted(offering.offeringKey)
            : offering.completed;
        offering.completed = alreadyDone;

        if (alreadyDone)
        {
            RefreshAllOfferingSlots();
            return;
        }

        if (offering.requiredItems == null || offering.requiredItems.Length == 0) return;

        bool allFulfilled = true;
        for (int i = 0; i < offering.requiredItems.Length; i++)
        {
            ItemRequirement req = offering.requiredItems[i];
            if (req.item == null || req.amount <= 0) continue;

            int cont = ProgressionManager.Instance != null ?
                ProgressionManager.Instance.GetOfferingProgress(offering.offeringKey, i) : 0;

            if (cont < req.amount)
            {
                allFulfilled = false;
                break;
            }
        }

        if (allFulfilled)
        {
            offering.completed = true;

            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.CompleteOffering(offering.offeringKey);
                ProgressionManager.Instance.AddPermanentStat(offering.rewardStat, offering.rewardAmount);
            }

            // Sync with PlayerStats and show celebratory popup
            PlayerStats ps = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
            if (ps != null)
            {
                ps.RefreshStatsFromProgression();
                DamagePopupManager.ShowText(ps.transform.position + Vector3.up * 1.5f, $"+{offering.rewardAmount} {GetStatDisplayName(offering.rewardStat)} VĨNH VIỄN!", new Color(1f, 0.85f, 0.2f), 4.5f);
            }

            if (currentStatue != null)
            {
                currentStatue.NotifyOfferingSuccess(offering);
            }

            SetFeedback($"<color=#FFD700>PHƯỚC LÀNH CỔ XƯA! Đã hoàn thành {GetOfferingDisplayName(offering)}! (+{offering.rewardAmount} {GetStatDisplayName(offering.rewardStat)} vĩnh viễn)</color>");
            Debug.Log($"[StatueUI] Offering completed: {offering.offeringName}! Rewarded permanent +{offering.rewardAmount} {offering.rewardStat}");
            TutorialManager.Instance?.NotifyStatueOfferingDone();
            GameSaveManager.SaveAll("StatueOffering");

            RefreshAllOfferingSlots();
            UpdatePermanentStatsDisplay();
            BuildOfferingsList(); // Rebuild cards to show completed state
        }
        else
        {
            RefreshAllOfferingSlots();
        }
    }

    public void QuickOffer(Offering offering)
    {
        if (offering == null || backpackContainer == null) return;
        if (offering.requiredItems == null || offering.requiredItems.Length == 0) return;
        if (ProgressionManager.Instance == null)
        {
            Debug.LogWarning("[StatueUI] ProgressionManager.Instance is null; aborting QuickOffer to avoid item loss.");
            return;
        }

        if (!offering.IsUnlocked())
        {
            SetFeedback("<color=#FF6666>Cột mốc này đang bị khóa! Cần hoàn thành cột mốc trước đó.</color>");
            return;
        }

        bool isDone = ProgressionManager.Instance.IsOfferingCompleted(offering.offeringKey);
        offering.completed = isDone;
        if (isDone)
        {
            SetFeedback("<color=#88FF88>Cột mốc dâng lễ này đã hoàn thành!</color>");
            return;
        }

        int totalDeposited = 0;

        for (int i = 0; i < offering.requiredItems.Length; i++)
        {
            ItemRequirement req = offering.requiredItems[i];
            if (req.item == null || req.amount <= 0) continue;

            int cont = ProgressionManager.Instance != null ?
                ProgressionManager.Instance.GetOfferingProgress(offering.offeringKey, i) : 0;
            int needed = req.amount - cont;
            if (needed <= 0) continue;

            int available = GetTotalItemCount(backpackContainer, req.item);
            int deposit = 0;

            if (available > 0)
            {
                int backpackDeposit = Mathf.Min(available, needed);
                backpackContainer.RemoveItem(req.item, backpackDeposit);
                deposit += backpackDeposit;
            }

            if (deposit < needed && HomeChest.Instance != null && HomeChest.Instance.chestContainer != null)
            {
                int chestAvail = GetTotalItemCount(HomeChest.Instance.chestContainer, req.item);
                if (chestAvail > 0)
                {
                    int fromChest = Mathf.Min(chestAvail, needed - deposit);
                    HomeChest.Instance.chestContainer.RemoveItem(req.item, fromChest);
                    HomeChest.Instance.SaveChestData();
                    deposit += fromChest;
                }
            }

            if (deposit <= 0) continue;

            if (ProgressionManager.Instance != null)
            {
                ProgressionManager.Instance.AddOfferingProgress(offering.offeringKey, i, deposit);
            }

            totalDeposited += deposit;
        }

        if (totalDeposited > 0)
        {
            CurrentItemPanel.RefreshHotbar();
            PlayerStats.Instance?.SaveBackpack(false);
            SetFeedback($"<color=#FFD700>Đã dâng nhanh {totalDeposited} vật phẩm cho {GetOfferingDisplayName(offering)}!</color>");
            CheckOfferingCompletion(offering);
        }
        else
        {
            SetFeedback("<color=#FFAA55>Không có vật phẩm phù hợp trong ba lô hoặc Rương Nhà để dâng lễ.</color>");
        }
    }

    private void RefreshAllOfferingSlots()
    {
        for (int i = 0; i < activeOfferingSlots.Count; i++)
        {
            if (activeOfferingSlots[i] != null)
            {
                activeOfferingSlots[i].UpdateVisuals();
            }
        }
    }

    private readonly Dictionary<Offering, GameObject> _cachedOfferingCards = new();

    private void BuildOfferingsList(bool resetScroll = false)
    {
        if (offeringsContainer == null || currentOfferings == null) return;

        activeOfferingSlots.Clear();

        Transform cardTemplate = offeringsContainer.Find("OfferingCardTemplate");
        if (cardTemplate != null) cardTemplate.gameObject.SetActive(false);

        // Hide any uncached non-template children cleanly without Destroy churn
        foreach (Transform child in offeringsContainer)
        {
            if (child == null || child == cardTemplate) continue;
            child.gameObject.SetActive(false);
        }

        // Sort by Category then Milestone Tier (zero-alloc backward null prune)
        for (int i = currentOfferings.Count - 1; i >= 0; i--)
        {
            if (currentOfferings[i] == null) currentOfferings.RemoveAt(i);
        }
        currentOfferings.Sort((a, b) =>
        {
            if (a == null && b == null) return 0;
            if (a == null) return 1;
            if (b == null) return -1;
            if (a.rewardStat != b.rewardStat) return a.rewardStat.CompareTo(b.rewardStat);
            return a.tier.CompareTo(b.tier);
        });

        // 1. Navigation Category Tabs (Tấn Công (ATK), Phòng Thủ (DEF), Tốc Độ (SPD), Sinh Mệnh (HP))
        ScrollRect sr = offeringsContainer.GetComponentInParent<ScrollRect>();
        Transform columnTransform = sr != null && sr.transform.parent != null ? sr.transform.parent : offeringsContainer.parent;
        EnsureStickyHeaderAndScrollLayout(columnTransform, sr);
        BuildCategoryTabs(columnTransform);

        // 2. Render View filtered by selected category tab
        Offering.RewardStat filterStat = currentViewCategory switch
        {
            OfferingViewCategory.Might => Offering.RewardStat.ATK,
            OfferingViewCategory.Protection => Offering.RewardStat.DEF,
            OfferingViewCategory.Swiftness => Offering.RewardStat.Speed,
            OfferingViewCategory.Vitality => Offering.RewardStat.MaxHP,
            _ => Offering.RewardStat.ATK
        };

        for (int i = 0; i < currentOfferings.Count; i++)
        {
            Offering off = currentOfferings[i];
            if (off != null && off.rewardStat == filterStat)
            {
                CreateOfferingCard(off, offeringsContainer);
            }
        }

        if (offeringsContainer is RectTransform contentRT)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentRT);
        }

        if (resetScroll && sr != null)
        {
            sr.verticalNormalizedPosition = 1f;
        }
    }

    private void EnsureStickyHeaderAndScrollLayout(Transform columnTransform, ScrollRect sr)
    {
        if (columnTransform == null) return;

        Transform headerTrans = columnTransform.Find("Header");
        if (headerTrans is RectTransform headerRT)
        {
            headerRT.anchorMin = new Vector2(0f, 1f);
            headerRT.anchorMax = new Vector2(1f, 1f);
            headerRT.pivot = new Vector2(0.5f, 1f);
            headerRT.anchoredPosition = new Vector2(0f, -10f);
            headerRT.sizeDelta = new Vector2(-24f, 24f);
        }

        Transform tabsTrans = columnTransform.Find("CategoryTabsRow");
        if (tabsTrans is RectTransform tabsRT)
        {
            tabsRT.anchorMin = new Vector2(0f, 1f);
            tabsRT.anchorMax = new Vector2(1f, 1f);
            tabsRT.pivot = new Vector2(0.5f, 1f);
            tabsRT.anchoredPosition = new Vector2(0f, -38f);
            tabsRT.sizeDelta = new Vector2(-24f, 32f);
        }

        if (sr != null && sr.transform is RectTransform srRT)
        {
            srRT.SetAsFirstSibling();
            srRT.anchorMin = new Vector2(0f, 0f);
            srRT.anchorMax = new Vector2(1f, 1f);
            srRT.pivot = new Vector2(0.5f, 0.5f);
            srRT.offsetMin = new Vector2(10f, 10f);
            srRT.offsetMax = new Vector2(-10f, -78f);

            if (sr.viewport != null)
            {
                sr.viewport.anchorMin = new Vector2(0.015f, 0f);
                sr.viewport.anchorMax = new Vector2(0.955f, 1f);
                sr.viewport.offsetMin = Vector2.zero;
                sr.viewport.offsetMax = Vector2.zero;

                RectMask2D mask = sr.viewport.GetComponent<RectMask2D>();
                if (mask == null) mask = sr.viewport.gameObject.AddComponent<RectMask2D>();
                mask.enabled = true;
                mask.padding = Vector4.zero;
            }
        }
    }

    private void BuildCategoryTabs(Transform columnParent)
    {
        if (columnParent == null) return;

        Transform existingTabs = columnParent.Find("CategoryTabsRow");
        if (existingTabs == null) return;

        existingTabs.gameObject.SetActive(true);
        CreateTabButton("Tấn Công", OfferingViewCategory.Might, existingTabs);
        CreateTabButton("Phòng Thủ", OfferingViewCategory.Protection, existingTabs);
        CreateTabButton("Tốc Độ", OfferingViewCategory.Swiftness, existingTabs);
        CreateTabButton("Sinh Mệnh", OfferingViewCategory.Vitality, existingTabs);
    }

    private void CreateTabButton(string label, OfferingViewCategory category, Transform parent)
    {
        Transform btnTrans = parent.Find($"Tab_{category}");
        if (btnTrans == null) return;

        GameObject btnGO = btnTrans.gameObject;
        bool isSelected = currentViewCategory == category;
        Image img = btnGO.GetComponent<Image>();
        if (img != null)
        {
            Sprite tabSpr = DungeonUIAssetHelper.FindSprite(isSelected ? "Tab_Active" : "Tab_Inactive");
            if (tabSpr != null)
            {
                img.sprite = tabSpr;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
                img.color = Color.white;
            }
        }

        Button btn = btnGO.GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                currentViewCategory = category;
                BuildOfferingsList(true);
            });
        }

        TextMeshProUGUI tmp = btnGO.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
        {
            
            tmp.fontSize = 11f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 8.5f;
            tmp.fontSizeMax = 11f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.text = label;
            tmp.color = isSelected ? new Color(0.24f, 0.12f, 0.05f, 1f) : new Color(0.87f, 0.82f, 0.72f, 1f);
        }
    }

    private void CreateOfferingCard(Offering off, Transform parent)
    {
        Transform cardTemplate = parent.Find("OfferingCardTemplate");
        if (cardTemplate == null) return;

        bool isDone = ProgressionManager.Instance != null
            ? ProgressionManager.Instance.IsOfferingCompleted(off.offeringKey)
            : off.completed;
        off.completed = isDone;
        bool isUnlocked = off.IsUnlocked();

        bool isNewCard = false;
        if (!_cachedOfferingCards.TryGetValue(off, out GameObject cardGO) || cardGO == null)
        {
            cardGO = Instantiate(cardTemplate.gameObject, parent, false);
            cardGO.name = $"Card_{off.offeringKey}";
            _cachedOfferingCards[off] = cardGO;
            isNewCard = true;
        }
        else if (cardGO.transform.parent != parent)
        {
            cardGO.transform.SetParent(parent, false);
        }
        cardGO.transform.SetAsLastSibling();
        cardGO.SetActive(true);

        Image cardBg = cardGO.GetComponent<Image>();
        if (cardBg != null)
        {
            if (cardBg.sprite == null)
            {
                cardBg.color = isDone
                    ? new Color(0.14f, 0.26f, 0.18f, 0.96f)
                    : (!isUnlocked ? new Color(0.16f, 0.15f, 0.18f, 0.92f) : new Color(0.18f, 0.13f, 0.10f, 0.96f));
            }
            else if (isDone) cardBg.color = new Color(0.92f, 1f, 0.92f, 1f);
            else if (!isUnlocked) cardBg.color = new Color(0.62f, 0.60f, 0.62f, 0.92f);
            else cardBg.color = Color.white;
        }

        Outline outline = cardGO.GetComponent<Outline>();
        if (outline != null)
        {
            if (isDone)
                outline.effectColor = new Color(0.25f, 0.85f, 0.45f, 0.7f);
            else if (!isUnlocked)
                outline.effectColor = new Color(0.35f, 0.35f, 0.4f, 0.4f);
            else if (off.tier == 5)
                outline.effectColor = new Color(1f, 0.78f, 0.2f, 0.95f);
            else if (off.tier == 10)
                outline.effectColor = new Color(0.9f, 0.45f, 1f, 0.95f);
            else
                outline.effectColor = new Color(0.65f, 0.55f, 0.25f, 0.6f);
            outline.effectDistance = new Vector2(1, -1);
        }

        Transform headerTrans = cardGO.transform.Find("Header");
        if (headerTrans != null)
        {
            Transform nameTrans = headerTrans.Find("Title");
            if (nameTrans != null)
            {
                TextMeshProUGUI titleTMP = nameTrans.GetComponent<TextMeshProUGUI>();
                if (titleTMP != null)
                {
                    
                    titleTMP.text = GetOfferingDisplayName(off);
                    if (isDone)
                        titleTMP.color = new Color(0.50f, 1f, 0.65f);
                    else if (!isUnlocked)
                        titleTMP.color = new Color(0.88f, 0.84f, 0.76f);
                    else
                        titleTMP.color = new Color(1f, 0.88f, 0.51f);
                }
            }

            Transform badgeTrans = headerTrans.Find("RewardBadge");
            if (badgeTrans != null)
            {
                Image badgeImg = badgeTrans.GetComponent<Image>();
                string badgeCompName = off.rewardStat switch
                {
                    Offering.RewardStat.ATK => "Comp_Combat_ActionBtn",
                    Offering.RewardStat.DEF => "Comp_EnterDungeon_StatusBadge",
                    Offering.RewardStat.MaxHP => "Comp_Statue_ActionButton",
                    _ => "Comp_Statue_RewardBadge"
                };
                if (badgeImg != null && (badgeImg.sprite != null || !DungeonUIAssetHelper.ApplyCompSprite(badgeImg, badgeCompName)))
                {
                    badgeImg.color = GetStatBadgeColor(off.rewardStat);
                }

                TextMeshProUGUI badgeTMP = badgeTrans.GetComponentInChildren<TextMeshProUGUI>(true);
                if (badgeTMP != null)
                {
                    
                    string statLabel = GetStatDisplayName(off.rewardStat);
                    badgeTMP.text = $"+{off.rewardAmount} {statLabel}";
                    badgeTMP.color = Color.white;
                }
            }

            Transform doneTrans = headerTrans.Find("DoneBadge");
            Transform lockTrans = headerTrans.Find("LockBadge");
            Transform btnTrans = headerTrans.Find("BtnQuickOffer");

            if (doneTrans != null) doneTrans.gameObject.SetActive(isDone);
            if (lockTrans != null) lockTrans.gameObject.SetActive(!isDone && !isUnlocked);
            if (btnTrans != null) btnTrans.gameObject.SetActive(!isDone && isUnlocked);

            if (isDone && doneTrans != null)
            {
                TextMeshProUGUI doneTMP = doneTrans.GetComponent<TextMeshProUGUI>();
                if (doneTMP != null)
                {
                    
                    doneTMP.text = "[ĐÃ HOÀN THÀNH]";
                    doneTMP.color = new Color(0.45f, 1f, 0.58f);
                }
            }
            else if (!isUnlocked && lockTrans != null)
            {
                Image lockBg = lockTrans.GetComponent<Image>();
                if (lockBg != null)
                {
                    Sprite disSpr = DungeonUIAssetHelper.FindSprite("Btn_Wood_Disabled");
                    if (disSpr != null)
                    {
                        lockBg.sprite = disSpr;
                        lockBg.type = Image.Type.Sliced;
                        lockBg.pixelsPerUnitMultiplier = 1f;
                        lockBg.color = Color.white;
                    }
                    else
                    {
                        lockBg.color = new Color(0.35f, 0.15f, 0.15f, 0.95f);
                    }
                }

                TextMeshProUGUI lockTMP = lockTrans.GetComponentInChildren<TextMeshProUGUI>(true);
                if (lockTMP != null)
                {
                    
                    lockTMP.text = off.tier == 5 ? "[CẦN TÍN VẬT BOSS]" : (off.tier == 10 ? "[CẦN BOSS TỐI THƯỢNG]" : "[CHƯA MỞ KHÓA]");
                    lockTMP.color = new Color(1f, 0.84f, 0.80f);
                }
            }
            else if (btnTrans != null)
            {
                Image btnBg = btnTrans.GetComponent<Image>();
                Button btn = btnTrans.GetComponent<Button>();
                if (btnBg != null && btnBg.sprite == null && btn != null)
                {
                    if (!DungeonUIAssetHelper.ApplyCompButton(btn, btnBg, "Comp_Statue_ActionButton"))
                    {
                        DungeonUIAssetHelper.StyleButton(btn, btnBg, new Color(0.20f, 0.52f, 0.28f, 1f));
                    }
                }
                
                if (btn != null)
                {
                    Offering offRef = off;
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => QuickOffer(offRef));
                }

                TextMeshProUGUI btnTMP = btnTrans.GetComponentInChildren<TextMeshProUGUI>(true);
                if (btnTMP != null)
                {
                    
                    btnTMP.text = "Dâng Nhanh";
                    btnTMP.color = Color.white;
                }
            }
        }

        Transform reqsRowTrans = cardGO.transform.Find("RequirementsRow");
        if (reqsRowTrans != null && off.requiredItems != null)
        {
            Transform reqSlotTemplate = reqsRowTrans.Find("ReqSlotTemplate");
            if (reqSlotTemplate != null) reqSlotTemplate.gameObject.SetActive(false);

            for (int r = 0; r < off.requiredItems.Length; r++)
            {
                ItemRequirement req = off.requiredItems[r];
                if (req.item == null) continue;

                Transform existingSlot = !isNewCard ? reqsRowTrans.Find($"ReqSlot_{r}") : null;
                if (existingSlot != null)
                {
                    existingSlot.gameObject.SetActive(true);
                    OfferingSlot slotComp = existingSlot.GetComponent<OfferingSlot>();
                    if (slotComp != null)
                    {
                        slotComp.Setup(off, r, req);
                        activeOfferingSlots.Add(slotComp);
                    }
                }
                else
                {
                    CreateOfferingSlot(off, r, req, reqsRowTrans, reqSlotTemplate);
                }
            }
        }

        if (isNewCard)
        {
            MaskableGraphic[] graphics = cardGO.GetComponentsInChildren<MaskableGraphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                if (graphics[i] != null)
                {
                    graphics[i].maskable = true;
                    graphics[i].RecalculateClipping();
                }
            }
        }
    }

    private void CreateOfferingSlot(Offering off, int reqIndex, ItemRequirement req, Transform parent, Transform reqSlotTemplate)
    {
        if (reqSlotTemplate == null) return;

        GameObject slotGO = Instantiate(reqSlotTemplate.gameObject, parent, false);
        slotGO.name = $"ReqSlot_{reqIndex}";
        slotGO.SetActive(true);

        Image slotBg = slotGO.GetComponent<Image>();
        // Visuals authored directly on ReqSlotTemplate

        Outline outline = slotGO.GetComponent<Outline>();
        Image iconImg = slotGO.transform.Find("Icon")?.GetComponent<Image>();
        TextMeshProUGUI countTMP = slotGO.transform.Find("Amount")?.GetComponent<TextMeshProUGUI>();
        GameObject checkGO = slotGO.transform.Find("Checkmark")?.gameObject;

        
        if (checkGO != null)
        {
            TextMeshProUGUI checkTMP = checkGO.GetComponent<TextMeshProUGUI>();
            if (checkTMP != null) checkTMP.text = "<color=#166534>[V]</color>";
            checkGO.SetActive(false);
        }

        OfferingSlot slotComp = slotGO.GetComponent<OfferingSlot>();
        if (slotComp != null)
        {
            slotComp.BindReferences(slotBg, iconImg, countTMP, checkGO, outline);
            slotComp.Setup(off, reqIndex, req);
            activeOfferingSlots.Add(slotComp);
        }
    }

}
