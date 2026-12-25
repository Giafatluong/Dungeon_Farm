using UnityEngine;

public class Camp : MonoBehaviour
{
    public enum ActionType
    {
        Eat,
        Cook,
        Exercise,
        Rest,
        Continue,
        ReturnHome
    }

    [Header("Encounter Risk Rates")]
    public float encounterChance = 0f;
    public float eatRisk = 0.12f;
    public float cookRisk = 0.18f;
    public float exerciseRisk = 0.25f;
    public float restRisk = 0.10f;

    [Header("Values")]
    public int exerciseHungerReduction = 25;
    public int restHealAmount = 25;
    [HideInInspector] public int lastRestHealedAmount = 25;
    [HideInInspector] public int lastRestStaminaAmount = 40;

    public int GetEffectiveRestHealAmount(PlayerStats targetPlayer = null)
    {
        PlayerStats ps = targetPlayer != null ? targetPlayer : playerStats;
        if (ps == null) return restHealAmount;
        return Mathf.Max(restHealAmount, Mathf.RoundToInt(ps.maxHealth * 0.40f));
    }

    public int GetEffectiveRestStaminaAmount(PlayerStats targetPlayer = null)
    {
        PlayerStats ps = targetPlayer != null ? targetPlayer : playerStats;
        if (ps == null) return 40;
        return Mathf.Max(35, Mathf.RoundToInt(ps.maxStamina * 0.45f));
    }

    [Header("Camp State")]
    public bool isCampOpen = false;
    public bool isSafeHubCamp = false;
    [System.NonSerialized] public int restsRemaining = -1; // -1 = unlimited; set by CampfireItem before OpenCamp
    public bool CanRest => restsRemaining != 0;
    public bool ambushState = false;
    public bool mustContinue = false; // After ambush, player must continue

    [Header("References")]
    public PlayerStats playerStats;
    public ItemContainer itemContainer;
    public WaveManager waveManager;

    public event System.Action OnCampOpened;
    public event System.Action OnCampClosed;
    public event System.Action<ActionType, float> OnCampAction;
    public event System.Action OnAmbushTriggered;

    public void OpenCamp(PlayerStats pStats, ItemContainer container, WaveManager wManager)
    {
        if (ambushTransitionCoroutine != null)
        {
            StopCoroutine(ambushTransitionCoroutine);
            ambushTransitionCoroutine = null;
        }

        playerStats = pStats;
        itemContainer = container;
        waveManager = wManager;

        encounterChance = 0f;
        ambushState = false;
        mustContinue = false;
        hasLeftCamp = false;
        isCampOpen = true;

        gameObject.SetActive(true);
        Debug.Log("[Camp] Safe camp opened!");
        OnCampOpened?.Invoke();
    }

    public void CloseCamp()
    {
        isCampOpen = false;
        DungeonTutorialController.Instance?.HideBanner();
        DungeonTutorialController.Instance?.HidePointer();
        PlayerStats.Instance?.SaveBackpack(false);
        OnCampClosed?.Invoke();
    }

    public bool PerformAction(ActionType action, object parameter = null)
    {
        if (ambushState || mustContinue)
        {
            if (action != ActionType.Continue)
            {
                Debug.LogWarning("[Camp] Ambushed or must continue forward!");
                return false;
            }
        }

        switch (action)
        {
            case ActionType.Eat:
                if (parameter is ItemData food)
                {
                    if (playerStats == null || itemContainer == null) return false;

                    if (!itemContainer.HasItem(food))
                    {
                        Debug.LogWarning("[Camp] Food not found in backpack!");
                        return false;
                    }

                    bool eaten = playerStats.Eat(food);
                    if (!eaten)
                    {
                        Debug.LogWarning("[Camp] Could not eat food (full hunger/health and no buffs)!");
                        return false;
                    }
                }
                else
                {
                    Debug.LogWarning("[Camp] No food selected to eat.");
                    return false;
                }
                if (!isSafeHubCamp) encounterChance += eatRisk;
                break;

            case ActionType.Cook:
                if (parameter is RecipeData recipe)
                {
                    if (CookingManager.Instance != null && itemContainer != null)
                    {
                        bool success = CookingManager.Instance.Cook(recipe, itemContainer);
                        if (!success) return false;
                    }
                    else
                    {
                        Debug.LogWarning("[Camp] CookingManager not found or backpack empty!");
                        return false;
                    }
                }
                else
                {
                    Debug.LogWarning("[Camp] No recipe selected to cook.");
                    return false;
                }
                if (!isSafeHubCamp) encounterChance += cookRisk;
                break;

            case ActionType.Exercise:
                if (playerStats == null) return false;
                if (playerStats.currentHunger <= 0)
                {
                    Debug.LogWarning("[Camp] Fullness is already 0, cannot exercise!");
                    return false;
                }
                playerStats.ReduceHunger(exerciseHungerReduction);
                AudioManager.Instance?.PlayBuffSFX();
                Debug.Log($"[Camp] Exercised! Reduced {exerciseHungerReduction} fullness.");
                if (!isSafeHubCamp) encounterChance += exerciseRisk;
                break;

            case ActionType.Rest:
                if (playerStats == null || !CanRest) return false;
                if (playerStats.currentHealth >= playerStats.maxHealth && playerStats.currentStamina >= playerStats.maxStamina)
                {
                    Debug.LogWarning("[Camp] Health and Stamina are already full!");
                    return false;
                }
                lastRestHealedAmount = playerStats.currentHealth < playerStats.maxHealth ? GetEffectiveRestHealAmount(playerStats) : 0;
                lastRestStaminaAmount = playerStats.currentStamina < playerStats.maxStamina ? GetEffectiveRestStaminaAmount(playerStats) : 0;
                if (lastRestHealedAmount > 0) playerStats.Heal(lastRestHealedAmount);
                if (lastRestStaminaAmount > 0) playerStats.RestoreStamina(lastRestStaminaAmount);
                if (restsRemaining > 0) restsRemaining--;
                AudioManager.Instance?.PlayCampRestSFX();
                Debug.Log($"[Camp] Rested by campfire! Recovered +{lastRestHealedAmount} HP, +{lastRestStaminaAmount} Stamina.");
                if (!isSafeHubCamp) encounterChance += restRisk;
                break;

            case ActionType.Continue:
                ContinueToNextStage();
                return true;

            case ActionType.ReturnHome:
                ReturnHome();
                return true;
        }

        encounterChance = Mathf.Clamp01(encounterChance);
        Debug.Log($"[Camp] Action {action} succeeded. Current ambush risk: {encounterChance * 100:F0}%");
        OnCampAction?.Invoke(action, encounterChance);

        // Ambush roll
        CheckAmbushRoll();
        return true;
    }

    public void ReturnHome()
    {
        if (hasLeftCamp || ambushTransitionCoroutine != null || ambushState || mustContinue) return;
        hasLeftCamp = true;

        Debug.Log("[Camp] Returning safely to Base. Keeping 100% loot!");
        encounterChance = 0f;
        ambushState = false;
        mustContinue = false;

        // If player safely retreats from Tutorial Floor Camp, mark dungeon tutorial as completed & unlock Floor 1
        if (ProgressionManager.Instance != null && ProgressionManager.Instance.currentFloor == 0)
        {
            DungeonTutorialController.Instance?.OnTutorialFloorCompleted();
        }

        CloseCamp();
        OnCampAction?.Invoke(ActionType.ReturnHome, 0f);

        DungeonSummaryUI summary = DungeonSummaryUI.EnsureInstance();
        if (summary != null)
        {
            summary.Show(DungeonSummaryUI.ExpeditionResult.Retreat, PerformCampExit);
            return;
        }

        PerformCampExit();
    }

    private void PerformCampExit()
    {
        DungeonEntrance.SetReturnToEntranceFlag();

        if (ProgressionManager.Instance != null)
        {
            ProgressionManager.Instance.RetreatRun();
        }
        else if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.LoadBase();
        }
        else
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("Base");
        }
    }

    private void CheckAmbushRoll()
    {
        if (isSafeHubCamp) return;
        float roll = Random.value;
        Debug.Log($"[Camp Roll] Roll: {roll:F2} vs Ambush Risk: {encounterChance:F2}");
        if (roll < encounterChance)
        {
            TriggerAmbush();
        }
    }

    private Coroutine ambushTransitionCoroutine;
    private bool hasLeftCamp = false;

    private void OnDisable()
    {
        if (ambushTransitionCoroutine != null)
        {
            StopCoroutine(ambushTransitionCoroutine);
            ambushTransitionCoroutine = null;
        }
    }

    private void TriggerAmbush()
    {
        Debug.Log("[Camp] WARNING: Ambushed at Camp!");
        ambushState = true;
        mustContinue = true;
        encounterChance = 0f;
        isCampOpen = false;

        DungeonTutorialController.Instance?.HideBanner();
        DungeonTutorialController.Instance?.HidePointer();

        OnAmbushTriggered?.Invoke();

        if (ambushTransitionCoroutine != null)
        {
            StopCoroutine(ambushTransitionCoroutine);
        }
        ambushTransitionCoroutine = StartCoroutine(TriggerAmbushAfterAlertRoutine());
    }

    private System.Collections.IEnumerator TriggerAmbushAfterAlertRoutine()
    {
        float elapsed = 0f;
        while (elapsed < 1.0f)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        ambushTransitionCoroutine = null;
        OnCampClosed?.Invoke();

        if (waveManager != null)
        {
            waveManager.TriggerAmbush();
        }
    }

    public void ContinueToNextStage()
    {
        if (hasLeftCamp || ambushTransitionCoroutine != null) return;
        hasLeftCamp = true;

        encounterChance = 0f;
        ambushState = false;
        mustContinue = false;

        CloseCamp();
        Debug.Log("[Camp] Leaving Camp, proceeding to next stage.");
        OnCampAction?.Invoke(ActionType.Continue, 0f);

        if (waveManager != null)
        {
            waveManager.Continue();
        }
    }
}
