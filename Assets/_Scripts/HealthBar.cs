using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
{
    [SerializeField] private Image healthBar;
    [SerializeField] private TextMeshProUGUI intentText;
    [SerializeField] private Vector3 offset = new(0, 0.9f, 0);
    public EnemyStats enemyTarget;
    public PlayerStats playerTarget;

    private int lastHealth = -1;
    private int lastMaxHealth = -1;
    private EnemyData.EnemyIntent? lastIntent = null;
    private int lastAtk = -1;
    private Vector3 lastTargetPos;
    private float lastColliderMaxY = float.NaN;
    private bool hasCachedTargetPos = false;

    [Header("Enemy Intent Icon")]
    [SerializeField] private BuffIconWidget intentIconWidget;
    [SerializeField] private Sprite intentAttackSprite;
    [SerializeField] private Sprite intentDefendSprite;
    [SerializeField] private Sprite intentBuffSprite;
    [SerializeField] private Sprite intentDebuffSprite;

    [SerializeField] private Image ghostHealthBar;
    [SerializeField] private BuffBarUI buffBar;
    private Coroutine ghostDrainRoutine;
    private static readonly WaitForSeconds WaitGhostDelay = new WaitForSeconds(0.2f);

    private void Awake()
    {
        EnsureGhostHealthBar();
    }

    private void OnEnable()
    {
        if (enemyTarget != null)
        {
            enemyTarget.OnIntentChanged -= HandleIntentChanged;
            enemyTarget.OnIntentChanged += HandleIntentChanged;
            lastIntent = null;
        }
    }

    private void OnDisable()
    {
        if (enemyTarget != null)
        {
            enemyTarget.OnIntentChanged -= HandleIntentChanged;
        }

        if (ghostDrainRoutine != null)
        {
            StopCoroutine(ghostDrainRoutine);
            ghostDrainRoutine = null;
        }
    }

    private void EnsureGhostHealthBar()
    {
        // Never execute or instantiate on Prefab Assets in Project folder
        if (!gameObject.scene.IsValid()) return;
        if (ghostHealthBar != null) return;

        // Auto-resolve child healthBar image if not assigned or improperly assigned
        if (healthBar == null)
        {
            Image[] images = GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i].gameObject != gameObject)
                {
                    healthBar = images[i];
                    break;
                }
            }
            if (healthBar == null)
            {
                healthBar = GetComponent<Image>();
            }
        }

        if (healthBar == null || healthBar.transform == null || healthBar.transform.parent == null) return;

        Transform parentTransform = healthBar.transform.parent;

        // Check if GhostHealthBar already exists as sibling
        Transform existing = parentTransform.Find("GhostHealthBar");
        if (existing != null)
        {
            ghostHealthBar = existing.GetComponent<Image>();
        }
    }

    public void OnPointerClick(UnityEngine.EventSystems.PointerEventData eventData)
    {
        if (enemyTarget != null && enemyTarget.currentHealth > 0)
        {
            if (enemyTarget.targetSelector != null)
            {
                enemyTarget.targetSelector.SelectEnemy(enemyTarget);
            }
            else
            {
                EnemyTargetSelector sel = FindFirstObjectByType<EnemyTargetSelector>();
                if (sel != null) sel.SelectEnemy(enemyTarget);
            }
        }
    }

    public void SetHealthBar(int currentHealth, int maxHealth)
    {
        EnsureGhostHealthBar();

        if (healthBar != null && maxHealth > 0)
        {
            float targetFill = Mathf.Clamp01((float)currentHealth / maxHealth);
            float previousFill = healthBar.fillAmount;
            healthBar.fillAmount = targetFill;

            if (ghostHealthBar != null)
            {
                if (targetFill < previousFill && gameObject.activeInHierarchy)
                {
                    if (ghostDrainRoutine != null) StopCoroutine(ghostDrainRoutine);
                    ghostDrainRoutine = StartCoroutine(GhostDrainRoutine(targetFill));
                }
                else
                {
                    if (ghostDrainRoutine != null)
                    {
                        StopCoroutine(ghostDrainRoutine);
                        ghostDrainRoutine = null;
                    }
                    ghostHealthBar.fillAmount = targetFill;
                }
            }
        }
    }

    private System.Collections.IEnumerator GhostDrainRoutine(float targetFill)
    {
        yield return WaitGhostDelay;
        if (ghostHealthBar == null) yield break;

        float startFill = ghostHealthBar.fillAmount;
        float elapsed = 0f;
        float duration = 0.35f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            if (ghostHealthBar != null)
            {
                ghostHealthBar.fillAmount = Mathf.Lerp(startFill, targetFill, elapsed / duration);
            }
            yield return null;
        }

        if (ghostHealthBar != null)
        {
            ghostHealthBar.fillAmount = targetFill;
        }
        ghostDrainRoutine = null;
    }

    private Collider2D cachedEnemyCollider;

    public void SetEnemyTarget(EnemyStats enemy)
    {
        if (enemyTarget != null)
        {
            enemyTarget.OnIntentChanged -= HandleIntentChanged;
        }

        enemyTarget = enemy;
        playerTarget = null;
        lastHealth = -1;
        lastMaxHealth = -1;
        lastIntent = null;
        lastAtk = -1;
        cachedEnemyCollider = enemy != null
            ? (enemy.CachedCollider != null ? enemy.CachedCollider : enemy.GetComponent<Collider2D>())
            : null;

        if (enemyTarget != null)
        {
            enemyTarget.OnIntentChanged -= HandleIntentChanged;
            enemyTarget.OnIntentChanged += HandleIntentChanged;
        }

        EnsureIntentText();
        EnsureIntentIconWidget();

        if (intentText != null)
        {
            intentText.gameObject.SetActive(false);
        }

        if (healthBar != null)
        {
            healthBar.color = new Color(0.92f, 0.24f, 0.24f, 1f);
        }

        if (intentIconWidget != null)
        {
            intentIconWidget.gameObject.SetActive(true);
        }

        EnsureBuffBar();
        if (buffBar != null)
        {
            buffBar.SetEnemyTarget(enemy);
        }
    }

    private void HandleIntentChanged(EnemyStats sender, EnemyData.EnemyIntent newIntent)
    {
        if (sender == enemyTarget)
        {
            lastIntent = null; // force immediate re-evaluation in next frame
        }
    }

    private void EnsureBuffBar()
    {
        if (buffBar != null) return;
        Transform existing = transform.Find("BuffBar");
        if (existing != null)
        {
            buffBar = existing.GetComponent<BuffBarUI>();
        }
    }

    private void EnsureIntentText()
    {
        if (intentText != null) return;
        Transform existing = transform.Find("IntentText");
        if (existing != null)
        {
            intentText = existing.GetComponent<TextMeshProUGUI>();
        }
    }

    private void EnsureIntentIconWidget()
    {
        if (intentIconWidget != null) return;
        Transform existing = transform.Find("IntentIcon");
        if (existing != null)
        {
            intentIconWidget = existing.GetComponent<BuffIconWidget>();
        }
    }

    public void SetPlayerTarget(PlayerStats player)
    {
        if (enemyTarget != null)
        {
            enemyTarget.OnIntentChanged -= HandleIntentChanged;
        }

        playerTarget = player;
        enemyTarget = null;
        cachedEnemyCollider = null;
        lastHealth = -1;
        lastMaxHealth = -1;
        lastIntent = null;
        lastAtk = -1;

        if (intentText != null)
        {
            intentText.gameObject.SetActive(false);
        }

        EnsureIntentIconWidget();
        if (intentIconWidget != null)
        {
            intentIconWidget.gameObject.SetActive(false);
        }

        if (healthBar != null)
        {
            healthBar.color = new Color(0.24f, 0.85f, 0.38f, 1f);
        }

        EnsureBuffBar();
        if (buffBar != null)
        {
            buffBar.SetPlayerTarget(player);
        }
    }

    private void OnDestroy()
    {
        if (enemyTarget != null)
        {
            enemyTarget.OnIntentChanged -= HandleIntentChanged;
        }
    }

    private void Update()
    {
        // Enemy health bar: If target is null, dead (HP <= 0) or disabled, destroy health bar
        if (playerTarget == null)
        {
            if (enemyTarget == null || enemyTarget.currentHealth <= 0 || !enemyTarget.gameObject.activeInHierarchy)
            {
                Destroy(gameObject);
                return;
            }
        }

        if (enemyTarget != null)
        {
            Vector3 targetPos = enemyTarget.transform.position;
            float boundsMaxY = cachedEnemyCollider != null ? cachedEnemyCollider.bounds.max.y : 0f;
            if (!hasCachedTargetPos || targetPos != lastTargetPos || (cachedEnemyCollider != null && !Mathf.Approximately(boundsMaxY, lastColliderMaxY)))
            {
                lastTargetPos = targetPos;
                lastColliderMaxY = boundsMaxY;
                hasCachedTargetPos = true;
                float topY = offset.y;
                if (cachedEnemyCollider != null)
                {
                    topY = Mathf.Max(offset.y, (boundsMaxY - targetPos.y) + 0.35f);
                }
                transform.position = targetPos + new Vector3(offset.x, topY, offset.z);
            }

            int curHp = enemyTarget.currentHealth;
            int maxHp = enemyTarget.MaxHealth;

            if (curHp != lastHealth || maxHp != lastMaxHealth)
            {
                lastHealth = curHp;
                lastMaxHealth = maxHp;
                SetHealthBar(curHp, maxHp);
            }

            if (intentIconWidget != null || intentText != null)
            {
                int curAtk = enemyTarget.GetCurrentATK();
                EnemyData.EnemyIntent curIntent = enemyTarget.currentIntent;

                if (curIntent != lastIntent || curAtk != lastAtk)
                {
                    lastIntent = curIntent;
                    lastAtk = curAtk;

                    if (intentText != null && intentText.gameObject.activeSelf)
                    {
                        intentText.gameObject.SetActive(false);
                    }

                    if (intentIconWidget != null)
                    {
                        intentIconWidget.Setup(BuildIntentDisplayInfo(curIntent, curAtk));
                    }
                }
            }
        }

        if (playerTarget != null)
        {
            if (playerTarget.currentHealth <= 0 || !playerTarget.gameObject.activeInHierarchy)
            {
                Destroy(gameObject);
                return;
            }

            Vector3 targetPos = playerTarget.transform.position;
            if (!hasCachedTargetPos || targetPos != lastTargetPos)
            {
                lastTargetPos = targetPos;
                hasCachedTargetPos = true;
                transform.position = targetPos + offset;
            }

            int curHp = playerTarget.currentHealth;
            int maxHp = playerTarget.maxHealth;

            if (curHp != lastHealth || maxHp != lastMaxHealth)
            {
                lastHealth = curHp;
                lastMaxHealth = maxHp;
                SetHealthBar(curHp, maxHp);
            }
        }
    }

    private BuffDisplayInfo BuildIntentDisplayInfo(EnemyData.EnemyIntent intent, int curAtk)
    {
        int defVal = (enemyTarget != null && enemyTarget.enemyData != null) ? Mathf.Max(5, enemyTarget.enemyData.DEF) : 5;
        switch (intent)
        {
            case EnemyData.EnemyIntent.Defend:
                return new BuffDisplayInfo
                {
                    id = "intent_defend",
                    title = "PHÒNG THỦ",
                    category = "[Ý ĐỊNH ĐỊCH]",
                    categoryColor = new Color(0.45f, 0.78f, 1f, 1f),
                    icon = intentDefendSprite != null ? intentDefendSprite : DungeonUIAssetHelper.FindSprite("Icon_Defend"),
                    durationText = "Lượt này",
                    description = $"Kẻ địch dự định phòng thủ, nhận <color=#77B5FE><b>+{defVal} Giáp Ảo</b></color> để giảm sát thương nhận vào."
                };

            case EnemyData.EnemyIntent.Buff:
            {
                string detail = BuildIntentEffectDetail(EnemyData.EnemyIntent.Buff);
                if (string.IsNullOrEmpty(detail))
                    detail = "Kẻ địch đang chuẩn bị cường hóa chỉ số cho bản thân.";
                return new BuffDisplayInfo
                {
                    id = "intent_buff",
                    title = "TĂNG LỰC",
                    category = "[Ý ĐỊNH ĐỊCH]",
                    categoryColor = new Color(1f, 0.84f, 0.28f, 1f),
                    icon = intentBuffSprite != null ? intentBuffSprite : DungeonUIAssetHelper.FindSprite("Icon_Blessing_Star"),
                    durationText = "Lượt này",
                    description = detail
                };
            }

            case EnemyData.EnemyIntent.Debuff:
            {
                string detail = BuildIntentEffectDetail(EnemyData.EnemyIntent.Debuff);
                if (string.IsNullOrEmpty(detail))
                    detail = "Kẻ địch dự định tung hiệu ứng bất lợi lên bạn.";
                return new BuffDisplayInfo
                {
                    id = "intent_debuff",
                    title = "GÂY HẠI",
                    category = "[Ý ĐỊNH ĐỊCH]",
                    categoryColor = new Color(0.86f, 0.45f, 1f, 1f),
                    icon = intentDebuffSprite != null ? intentDebuffSprite : BuffSpriteFactory.GetSprite("poison"),
                    durationText = "Lượt này",
                    description = detail
                };
            }

            default:
                return new BuffDisplayInfo
                {
                    id = "intent_attack",
                    title = "TẤN CÔNG",
                    category = "[Ý ĐỊNH ĐỊCH]",
                    categoryColor = new Color(1f, 0.42f, 0.42f, 1f),
                    icon = intentAttackSprite != null ? intentAttackSprite : DungeonUIAssetHelper.FindSprite("Icon_Attack"),
                    durationText = "Lượt này",
                    description = $"Kẻ địch sắp tấn công, gây <color=#FF7777><b>{curAtk} sát thương</b></color>."
                };
        }
    }

    private string BuildIntentEffectDetail(EnemyData.EnemyIntent intent)
    {
        if (enemyTarget == null || enemyTarget.enemyData == null || enemyTarget.enemyData.intentEffects == null)
            return null;

        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        var effects = enemyTarget.enemyData.intentEffects;
        for (int i = 0; i < effects.Length; i++)
        {
            var eff = effects[i];
            if (eff == null || eff.effect == null) continue;
            bool isPlayerTarget = eff.target == EnemyData.EffectTarget.Player;
            if (intent == EnemyData.EnemyIntent.Debuff && !isPlayerTarget) continue;
            if (intent == EnemyData.EnemyIntent.Buff && isPlayerTarget) continue;

            string effName = !string.IsNullOrEmpty(eff.effect.buffName) ? eff.effect.buffName : CombatUI.GetBuffStatLabel(eff.effect);
            string targetLabel = isPlayerTarget ? "lên bạn" : "cho bản thân";
            int val = (eff.effect.IsDebuff && eff.value > 0) ? -eff.value : eff.value;
            string sign = val > 0 ? "+" : "";
            string dur = eff.duration > 0 ? $" ({eff.duration} lượt)" : "";
            if (sb.Length > 0) sb.Append('\n');
            sb.Append($"• Gây <b>{sign}{val} {effName}</b> {targetLabel}{dur}.");
        }
        return sb.Length > 0 ? sb.ToString() : null;
    }
}