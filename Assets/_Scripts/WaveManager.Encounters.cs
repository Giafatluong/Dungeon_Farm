using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class WaveManager
{
    #region Encounter Stage Handlers
    private void HandleCampStage()
    {
        Debug.Log("[WaveManager] Reached Camp. Player can rest, eat, cook, or exercise.");
        if (camp == null) camp = FindFirstObjectByType<Camp>(FindObjectsInactive.Include);
        if (camp == null)
        {
            Debug.LogWarning("[WaveManager] Camp component not found in Scene! Advancing to next stage.");
            Continue();
            return;
        }

        PlayerStats pStats = (combatManager != null && combatManager.playerStats != null)
            ? combatManager.playerStats
            : (PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>());
        ItemContainer container = pStats != null ? pStats.itemContainer : null;

        CampUI campUI = CampUI.EnsureInstance();
        camp.OpenCamp(pStats, container, this);
        if (campUI != null)
        {
            campUI.ShowCampScreen();
        }
    }

    public void HandlePostAmbushCamp()
    {
        Debug.Log("[WaveManager] Repelled ambush at Camp! Re-opening Camp in mandatory continue mode.");
        isTransitioning = false;

        if (camp == null) camp = FindFirstObjectByType<Camp>(FindObjectsInactive.Include);
        if (camp != null)
        {
            camp.isCampOpen = true;
            camp.mustContinue = true;
            camp.ambushState = false;
        }

        CampUI campUI = CampUI.EnsureInstance();
        if (campUI != null)
        {
            campUI.ShowPostAmbushCampScreen();
        }
    }

    private void HandleEventStage()
    {
        Debug.Log("[WaveManager] Reached Event Stage! Setting up interactive Event Altar.");

        DungeonEventManager eventMgr = DungeonEventManager.Instance != null ? DungeonEventManager.Instance : FindFirstObjectByType<DungeonEventManager>(FindObjectsInactive.Include);
        if (eventMgr == null)
        {
            GameObject emGO = new("DungeonEventManager");
            eventMgr = emGO.AddComponent<DungeonEventManager>();
        }

        DungeonEvent evt = eventMgr.GetRandomEvent();

        if (CombatUI.Instance != null && CombatUI.Instance.turnBannerText != null)
        {
            string title = evt != null ? evt.eventTitle.ToUpper() : "SỰ KIỆN BÍ ẨN";
            CombatUI.Instance.turnBannerText.text = $"SỰ KIỆN - {title}";
            CombatUI.Instance.turnBannerText.color = new Color(0.9f, 0.7f, 1f);
            if (CombatUI.Instance.turnBannerBg != null)
            {
                CombatUI.Instance.turnBannerBg.color = new Color(0.22f, 0.14f, 0.32f, 0.9f);
            }
        }

        PlayerStats ps = (combatManager != null && combatManager.playerStats != null)
            ? combatManager.playerStats
            : (PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>());
        ItemContainer backpack = ps != null ? ps.itemContainer : null;

        if (eventInteractable == null)
        {
            eventInteractable = GetComponentInChildren<DungeonEventInteractable>(true);
            if (eventInteractable == null) eventInteractable = FindFirstObjectByType<DungeonEventInteractable>(FindObjectsInactive.Include);
            if (eventInteractable == null)
            {
                eventInteractable = DungeonEventInteractable.EnsureInstance();
                eventInteractable.transform.SetParent(transform, false);
            }
        }

        if (eventInteractable != null && evt != null)
        {
            eventInteractable.Setup(evt, ps, backpack, onComplete: () =>
            {
                Continue();
            });
        }
        else
        {
            Continue();
        }
    }

    private void HandleMerchantStage()
    {
        Debug.Log("[WaveManager] Reached Merchant Stage. Opening Wandering Merchant Encounter!");

        if (merchantEvent == null)
        {
            merchantEvent = FindFirstObjectByType<MerchantEvent>(FindObjectsInactive.Include);
            if (merchantEvent == null)
            {
                GameObject mGO = new GameObject("MerchantEvent");
                merchantEvent = mGO.AddComponent<MerchantEvent>();
            }
        }

        int floorNum = ProgressionManager.Instance != null && ProgressionManager.Instance.currentFloor >= 0
            ? ProgressionManager.Instance.currentFloor
            : (GetActiveFloor() != null ? GetActiveFloor().floorNumber : 1);

        bool isTutorialFloor = floorNum == 0;
        bool isMerchantActive = isTutorialFloor || (merchantEvent != null && merchantEvent.merchantActive && merchantEvent.remainingDays > 0 && GetMerchantCooldown() <= 0);

        // When merchant event has expired, revert stage to random encounter (never during Floor 0 tutorial)
        if (!isMerchantActive)
        {
            Debug.Log("[WaveManager] Merchant event expired / on cooldown during HandleMerchantStage. Reverting stage to Random!");

            if (floorGenerator != null)
            {
                currentFloorScore -= floorGenerator.GetScoreForWaveType(WaveData.WaveType.Merchant);
            }

            WaveData.WaveType resolvedType = floorGenerator != null
                ? floorGenerator.DetermineRandomWaveType(currentFloorScore, lastResolvedType, 0, 4)
                : WaveData.WaveType.Combat;

            int scoreDelta = floorGenerator != null ? floorGenerator.GetScoreForWaveType(resolvedType) : 0;
            currentFloorScore += scoreDelta;
            lastResolvedType = resolvedType;

            switch (resolvedType)
            {
                case WaveData.WaveType.Combat:
                    AudioManager.Instance?.PlayCombatMusic();
                    SpawnEnemies(CurrentWave, isAmbush: false);
                    break;
                case WaveData.WaveType.Boss:
                    AudioManager.Instance?.PlayBossMusic();
                    SpawnEnemies(CurrentWave, isAmbush: false);
                    break;
                case WaveData.WaveType.Camp:
                    AudioManager.Instance?.PlayCampMusic();
                    HandleCampStage();
                    break;
                case WaveData.WaveType.Event:
                    AudioManager.Instance?.PlayDungeonMusic();
                    HandleEventStage();
                    break;
                case WaveData.WaveType.Reward:
                    AudioManager.Instance?.PlayDungeonMusic();
                    HandleRewardStage();
                    break;
                default:
                    Continue();
                    break;
            }
            return;
        }

        PlayerStats ps = (combatManager != null && combatManager.playerStats != null)
            ? combatManager.playerStats
            : (PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>());
        ItemContainer backpack = ps != null ? ps.itemContainer : null;

        if (floorNum > 0)
        {
            MerchantEvent.RecordMerchantEncounter(floorNum);
        }

        MerchantUI merchantUI = MerchantUI.EnsureInstance();
        if (merchantUI != null)
        {
            merchantUI.Open(merchantEvent, backpack, onContinue: () =>
            {
                Continue();
            });
        }
        else
        {
            Continue();
        }
    }

    private void HandleRewardStage()
    {
        Debug.Log("[WaveManager] Reached Reward Stage (Treasure Room)!");

        if (CombatUI.Instance != null && CombatUI.Instance.turnBannerText != null)
        {
            CombatUI.Instance.turnBannerText.text = "PHÒNG KHO BÁU - PHẦN THƯỞNG MÀN";
            CombatUI.Instance.turnBannerText.color = new Color(1f, 0.85f, 0.3f);
            if (CombatUI.Instance.turnBannerBg != null)
            {
                CombatUI.Instance.turnBannerBg.color = new Color(0.35f, 0.25f, 0.08f, 0.9f);
            }
        }

        if (rewardChest == null)
        {
            rewardChest = GetComponentInChildren<RewardChest>(true);
            if (rewardChest == null) rewardChest = FindFirstObjectByType<RewardChest>(FindObjectsInactive.Include);
            if (rewardChest == null)
            {
                GameObject chestGO = new GameObject("RewardChest");
                chestGO.transform.SetParent(transform, false);
                rewardChest = chestGO.AddComponent<RewardChest>();
            }
        }

        int floorNum = ProgressionManager.Instance != null ? ProgressionManager.Instance.currentFloor : 1;
        List<ItemSlot> loot = rewardChest != null
            ? rewardChest.GenerateChestLoot(CurrentWave, floorNum)
            : new List<ItemSlot>();

        PlayerStats ps = (combatManager != null && combatManager.playerStats != null)
            ? combatManager.playerStats
            : (PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>());
        ItemContainer backpack = ps != null ? ps.itemContainer : null;

        RewardUI rewardUI = RewardUI.EnsureInstance();
        if (rewardUI != null)
        {
            AudioManager.Instance?.PlayChestRewardSFX();
            rewardUI.Open(rewardChest, loot, backpack, onComplete: () =>
            {
                Continue();
            });
        }
        else
        {
            Continue();
        }
    }
    #endregion
}
