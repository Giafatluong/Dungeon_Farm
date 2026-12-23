using UnityEngine;

/// <summary>
/// World resource node for Trees (Axe) and Ore Veins (Pickaxe).
/// Handles tool tier checks, stamina consumption, hit feedback, item drops, and daily respawn.
/// </summary>
public class ResourceNode : MonoBehaviour
{
    public ResourceNodeData data;
    public int currentHealth = 3;
    public bool isDepleted = false;
    public int depletedDay = -1;
    public bool manageLifecycleExternally = false;

    public event System.Action<ResourceNode> OnNodeDepleted;

    [Header("Visuals")]
    public SpriteRenderer spriteRenderer;
    public Collider2D nodeCollider;
    [SerializeField] private Sprite intactSprite;
    [SerializeField] private Sprite depletedSprite;

    private ItemDropSpawner dropSpawner;
    private Vector3 baseLocalPos;
    private float shakeTimer;
    private float hitFlashTimer;
    private Color originalColor = Color.white;
    private string _saveKey;

    private const string SavedNodeKeysPref = "ResNode_SavedKeys";

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (nodeCollider == null) nodeCollider = GetComponent<Collider2D>();
        if (spriteRenderer != null) originalColor = spriteRenderer.color;
        dropSpawner = GetComponent<ItemDropSpawner>();
        if (dropSpawner == null) dropSpawner = gameObject.AddComponent<ItemDropSpawner>();
        baseLocalPos = transform.localPosition;

        if (data != null && currentHealth <= 0 && !isDepleted)
        {
            currentHealth = Mathf.Max(1, data.maxHealth);
        }
    }

    private void OnEnable()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnNewDay -= HandleNewDay;
            DayManager.Instance.OnNewDay += HandleNewDay;
        }
    }

    private void OnDisable()
    {
        if (DayManager.Instance != null)
        {
            DayManager.Instance.OnNewDay -= HandleNewDay;
        }
    }

    private void Start()
    {
        if (data != null && !isDepleted)
        {
            currentHealth = Mathf.Max(1, data.maxHealth);
        }
        if (!manageLifecycleExternally)
        {
            LoadNodeState();
        }
        RefreshVisual();
    }

    private void Update()
    {
        if (shakeTimer > 0f)
        {
            shakeTimer -= Time.deltaTime;
            float offset = Mathf.Sin(Time.time * 60f) * 0.05f;
            transform.localPosition = baseLocalPos + new Vector3(offset, 0f, 0f);
            if (shakeTimer <= 0f)
            {
                transform.localPosition = baseLocalPos;
            }
        }

        if (hitFlashTimer > 0f)
        {
            hitFlashTimer -= Time.deltaTime;
            if (hitFlashTimer <= 0f && spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }
        }
    }

    public Vector3 GetInteractionAnchor(Vector3 fromPos)
    {
        if (nodeCollider != null && nodeCollider.enabled)
        {
            return nodeCollider.ClosestPoint(fromPos);
        }
        if (GetComponent<WildTreeNode>() == null && spriteRenderer != null && spriteRenderer.bounds.size.y >= 2.8f)
        {
            return new Vector3(spriteRenderer.bounds.center.x, spriteRenderer.bounds.min.y + 0.55f, 0f);
        }
        return transform.position;
    }

    public bool IsPlayerInRange(Vector3 playerPos, float maxDist = 2.6f)
    {
        Vector3 anchor = GetInteractionAnchor(playerPos);
        return Vector2.Distance(playerPos, anchor) <= maxDist;
    }

    public bool TryHit()
    {
        if (isDepleted || data == null) return false;

        ItemData selectedItem = PlayerEquipmentManager.ResolveUsableTool(data.requiredTool, includeBackpack: false);
        string toolLabel = data.requiredTool == ItemData.ToolType.Axe ? "Rìu" : "Cuốc chim";

        if (selectedItem == null)
        {
            DamagePopupManager.ShowText(transform.position + Vector3.up * 0.8f, $"Hãy chọn {toolLabel} trên Hotbar!", new Color(1f, 0.72f, 0.35f), 2.0f);
            return false;
        }

        if (selectedItem.toolTier < data.requiredToolTier)
        {
            DamagePopupManager.ShowText(transform.position + Vector3.up * 0.8f, $"Cần {toolLabel} cấp {data.requiredToolTier}!", new Color(1f, 0.5f, 0.3f), 2.5f);
            return false;
        }

        PlayerStats ps = PlayerStats.Instance;
        if (ps != null && !ps.ConsumeToolStamina(selectedItem, data.staminaCostPerHit))
        {
            return false;
        }

        int dmg = data.GetEffectiveDamage(selectedItem);
        currentHealth -= Mathf.Max(1, dmg);
        shakeTimer = 0.14f;
        hitFlashTimer = 0.10f;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = new Color(1f, 0.82f, 0.72f, originalColor.a);
        }

        if (VFXManager.Instance != null)
        {
            VFXManager.Instance.PlayPlantingDust(transform.position);
        }
        AudioManager.Instance?.PlayPlantSFX();
        Vector3 actionTarget = ps != null ? GetInteractionAnchor(ps.transform.position) : transform.position;
        PlayerActionAnimator.PlayToolAction(data.requiredTool, actionTarget);

        if (currentHealth <= 0)
        {
            Deplete();
        }
        return true;
    }

    private void Deplete()
    {
        isDepleted = true;
        currentHealth = 0;
        depletedDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : 1;

        SpawnDrops();
        if (!manageLifecycleExternally)
        {
            SaveNodeState();
            RefreshVisual();
        }
        OnNodeDepleted?.Invoke(this);
    }

    public void SetStageConfiguration(ResourceNodeData stageData, Sprite stageSprite, bool resetHealth = true)
    {
        data = stageData;
        if (stageSprite != null) intactSprite = stageSprite;
        isDepleted = false;
        if (resetHealth && data != null)
        {
            currentHealth = Mathf.Max(1, data.maxHealth);
        }
        RefreshVisual();
    }

    private void SpawnDrops()
    {
        if (data == null || data.drops == null) return;

        int oreBonusPct = (data.category == ResourceNodeData.ResourceCategory.Ore && PlayerStats.Instance != null)
            ? PlayerStats.Instance.GetOreDropBonusPercent()
            : 0;
        float toolYieldChance = PlayerEquipmentManager.GetToolMasteryBonusYieldChance(data.requiredTool);
        ItemData activeTool = PlayerEquipmentManager.ResolveUsableTool(data.requiredTool, includeBackpack: true);
        if (activeTool is ToolData td && td.toolType == data.requiredTool)
        {
            toolYieldChance = Mathf.Max(toolYieldChance, td.bonusYieldChance);
        }

        int totalBonusTriggered = 0;
        for (int i = 0; i < data.drops.Length; i++)
        {
            var entry = data.drops[i];
            if (entry.item == null) continue;

            float chance = entry.dropChance <= 0f ? 1f : entry.dropChance;
            if (Random.value > chance) continue;

            int minAmt = Mathf.Max(1, entry.minAmount);
            int maxAmt = Mathf.Max(minAmt, entry.maxAmount);
            int amount = Random.Range(minAmt, maxAmt + 1);

            if (oreBonusPct > 0)
            {
                int guaranteedExtra = oreBonusPct / 100;
                int remChance = oreBonusPct % 100;
                int bonus = guaranteedExtra + (Random.Range(0, 100) < remChance ? 1 : 0);
                if (bonus > 0)
                {
                    amount += bonus;
                    totalBonusTriggered += bonus;
                }
            }

            if (toolYieldChance > 0f && Random.value < toolYieldChance)
            {
                amount += 1;
                totalBonusTriggered += 1;
            }

            if (dropSpawner != null)
            {
                dropSpawner.SpawnItem(entry.item, amount);
            }
        }

        if (totalBonusTriggered > 0 && data.category == ResourceNodeData.ResourceCategory.Ore)
        {
            DamagePopupManager.ShowText(transform.position + Vector3.up * 0.9f, $"Khoáng sản +{totalBonusTriggered}!", new Color(0.95f, 0.85f, 0.35f), 2.0f);
        }
    }

    private void HandleNewDay()
    {
        if (manageLifecycleExternally || !isDepleted || data == null || data.respawnDays <= 0) return;
        int curDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : 1;
        if (curDay - depletedDay >= data.respawnDays)
        {
            isDepleted = false;
            currentHealth = Mathf.Max(1, data.maxHealth);
            ClearNodeSaveState();
            RefreshVisual();
        }
    }

    private string GetSaveKey()
    {
        if (!string.IsNullOrEmpty(_saveKey)) return _saveKey;
        string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        Vector3 pos = transform.position;
        _saveKey = $"ResNode_{sceneName}_{Mathf.RoundToInt(pos.x * 100f)}_{Mathf.RoundToInt(pos.y * 100f)}";
        return _saveKey;
    }

    private void SaveNodeState()
    {
        string key = GetSaveKey();
        PlayerPrefs.SetInt(key, depletedDay);

        string existing = PlayerPrefs.GetString(SavedNodeKeysPref, "");
        if (!existing.Contains(key + "|"))
        {
            PlayerPrefs.SetString(SavedNodeKeysPref, existing + key + "|");
        }
    }

    private void ClearNodeSaveState()
    {
        string key = GetSaveKey();
        if (PlayerPrefs.HasKey(key))
        {
            PlayerPrefs.DeleteKey(key);
        }
    }

    private void LoadNodeState()
    {
        string key = GetSaveKey();
        if (!PlayerPrefs.HasKey(key)) return;

        int savedDepletedDay = PlayerPrefs.GetInt(key, -1);
        if (savedDepletedDay < 0) return;

        int curDay = DayManager.Instance != null ? DayManager.Instance.GetCurrentDay() : PlayerPrefs.GetInt("Farm_CurrentDay", 1);
        if (data != null && data.respawnDays > 0 && curDay - savedDepletedDay >= data.respawnDays)
        {
            isDepleted = false;
            currentHealth = Mathf.Max(1, data.maxHealth);
            ClearNodeSaveState();
        }
        else
        {
            isDepleted = true;
            currentHealth = 0;
            depletedDay = savedDepletedDay;
        }
    }

    public static void ClearAllSavedNodes()
    {
        string allKeys = PlayerPrefs.GetString(SavedNodeKeysPref, "");
        if (!string.IsNullOrEmpty(allKeys))
        {
            string[] keys = allKeys.Split('|');
            for (int i = 0; i < keys.Length; i++)
            {
                if (!string.IsNullOrEmpty(keys[i]))
                {
                    PlayerPrefs.DeleteKey(keys[i]);
                }
            }
        }
        PlayerPrefs.DeleteKey(SavedNodeKeysPref);

        ResourceNode[] activeNodes = FindObjectsByType<ResourceNode>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < activeNodes.Length; i++)
        {
            if (activeNodes[i] != null)
            {
                activeNodes[i].isDepleted = false;
                activeNodes[i].currentHealth = activeNodes[i].data != null ? Mathf.Max(1, activeNodes[i].data.maxHealth) : 3;
                activeNodes[i].RefreshVisual();
            }
        }
    }

    public void RefreshVisual()
    {
        if (spriteRenderer != null)
        {
            if (isDepleted)
            {
                if (depletedSprite != null)
                {
                    spriteRenderer.sprite = depletedSprite;
                    spriteRenderer.enabled = true;
                }
                else
                {
                    spriteRenderer.enabled = false;
                }
            }
            else
            {
                if (intactSprite != null) spriteRenderer.sprite = intactSprite;
                spriteRenderer.enabled = true;
            }
        }

        if (nodeCollider != null)
        {
            nodeCollider.enabled = !isDepleted || depletedSprite != null;
        }
    }
}
