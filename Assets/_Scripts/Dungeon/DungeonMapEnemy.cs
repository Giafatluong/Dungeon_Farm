using UnityEngine;

/// <summary>
/// Top-Down patrolling enemy / Gatekeeper Boss on the Dungeon map.
/// Supports stealth ambush check (approaching from behind gives player initiative;
/// spotted head-on triggers enemy ambush) and transitions cleanly into turn-based combat.
/// </summary>
[DisallowMultipleComponent]
public class DungeonMapEnemy : MonoBehaviour
{
    public GameObject encounterPrefab;
    public int powerLevel = 1;
    public bool isGatekeeperBoss = false;
    public float patrolRadius = 2.4f;
    public float patrolSpeed = 1.4f;
    public float detectRadius = 2.8f;
    public float engageDistance = 1.05f;

    private Vector3 homePosition;
    private Vector3 patrolTarget;
    private Vector2 facingDir = Vector2.left;
    private float waitTimer;
    private float engageCooldown;
    private bool isEngaged = false;
    private bool isChasing = false;
    private float nextAlertTime;

    private SpriteRenderer sr;
    private Animator anim;
    private Transform playerTransform;
    private Collider2D playerCollider;
    private DungeonTopDownManager manager;

    public void Initialize(DungeonTopDownManager mgr, GameObject enemyPrefab, int level, bool boss)
    {
        manager = mgr;
        encounterPrefab = enemyPrefab;
        powerLevel = Mathf.Max(1, level);
        isGatekeeperBoss = boss;
        homePosition = transform.position;
        patrolTarget = homePosition;

        SetupVisualFromPrefab();
    }

    private void SetupVisualFromPrefab()
    {
        if (encounterPrefab == null) return;

        SpriteRenderer prefabSR = encounterPrefab.GetComponentInChildren<SpriteRenderer>(true);
        Animator prefabAnim = encounterPrefab.GetComponentInChildren<Animator>(true);

        sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        if (prefabSR != null)
        {
            sr.sprite = prefabSR.sprite;
            sr.color = prefabSR.color;
        }
        sr.sortingOrder = 10;
        sr.spriteSortPoint = SpriteSortPoint.Pivot;

        // Respect authored prefab scale (Fantasy Adventure Pack 100 PPU uses 3.2..6.5x, Kenmi 16 PPU uses 1.0..1.35x)
        float authoredScale = prefabSR != null ? Mathf.Max(0.35f, Mathf.Abs(prefabSR.transform.lossyScale.y)) : 1f;
        float topDownScale = authoredScale <= 1.5f ? authoredScale : authoredScale * 0.78f;
        if (isGatekeeperBoss && topDownScale < 1.35f) topDownScale = 1.35f;
        transform.localScale = new Vector3(topDownScale, topDownScale, 1f);

        DungeonProceduralMapBuilder.AttachContactShadow(
            gameObject,
            localY: -0.32f / topDownScale,
            scaleX: (isGatekeeperBoss ? 1.5f : 1.0f) / topDownScale,
            scaleY: (isGatekeeperBoss ? 1.1f : 0.85f) / topDownScale);

        if (prefabAnim != null && prefabAnim.runtimeAnimatorController != null)
        {
            anim = GetComponent<Animator>();
            if (anim == null) anim = gameObject.AddComponent<Animator>();
            anim.runtimeAnimatorController = prefabAnim.runtimeAnimatorController;
        }

        CircleCollider2D col = GetComponent<CircleCollider2D>();
        if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = (isGatekeeperBoss ? 0.90f : 0.62f) / topDownScale;
    }

    private void Update()
    {
        if (isEngaged || manager == null || manager.IsCombatModeActive) return;
        if (UIEscapeManager.IsAnyModalUIOpen(includeInventory: true, includeMainMenu: true)) return;
        if (engageCooldown > 0f)
        {
            engageCooldown -= Time.deltaTime;
            return;
        }

        if (playerTransform == null)
        {
            if (PlayerMovement.Instance != null) playerTransform = PlayerMovement.Instance.transform;
            else if (PlayerStats.Instance != null) playerTransform = PlayerStats.Instance.transform;
            if (playerTransform == null) return;
            playerCollider = playerTransform.GetComponent<BoxCollider2D>();
        }

        Vector2 toPlayer = (Vector2)(playerTransform.position - transform.position);
        float dist = toPlayer.magnitude;

        // Walls block both detection and contact
        bool canSeePlayer = dist <= Mathf.Max(detectRadius, engageDistance) && CanSeePlayer();

        if (canSeePlayer && dist <= engageDistance)
        {
            bool playerBehind = Vector2.Dot(facingDir.normalized, toPlayer.normalized) < -0.15f;
            TriggerCombat(isAmbush: !playerBehind && !isGatekeeperBoss);
            return;
        }

        // Chase slightly if player walks into front cone
        if (!isGatekeeperBoss && canSeePlayer && dist <= detectRadius && Vector2.Dot(facingDir.normalized, toPlayer.normalized) > 0.1f)
        {
            if (!isChasing && Time.time >= nextAlertTime)
            {
                nextAlertTime = Time.time + 2f;
                DamagePopupManager.ShowText(transform.position + Vector3.up * 0.9f, "!", new Color(1f, 0.45f, 0.30f), 3.2f);
            }
            isChasing = true;
            MoveToward(playerTransform.position, patrolSpeed * 1.45f);
            return;
        }
        isChasing = false;

        if (isGatekeeperBoss) return; // Gatekeeper Boss guards its arena spot

        // Simple patrol around home position
        if (waitTimer > 0f)
        {
            waitTimer -= Time.deltaTime;
            return;
        }

        if (Vector2.Distance(transform.position, patrolTarget) <= 0.15f)
        {
            Vector2 rnd = Random.insideUnitCircle * patrolRadius;
            patrolTarget = homePosition + (Vector3)rnd;
            waitTimer = Random.Range(0.8f, 1.8f);
        }
        else
        {
            MoveToward(patrolTarget, patrolSpeed);
        }
    }

    /// <summary>
    /// Aims at the player's feet collider, which can never overlap a wall. The sprite center can, when the
    /// player stands right below one, and would make the player wrongly invisible.
    /// </summary>
    private bool CanSeePlayer()
    {
        Vector2 target = playerCollider != null ? (Vector2)playerCollider.bounds.center : (Vector2)playerTransform.position;
        return manager.HasLineOfSight(transform.position, target);
    }

    private static readonly Collider2D[] _wallCheckBuffer = new Collider2D[8];

    private void MoveToward(Vector3 target, float spd)
    {
        Vector3 dir = target - transform.position;
        if (dir.sqrMagnitude < 0.0001f) return;
        dir.Normalize();
        facingDir = dir;

        Vector3 nextPos = transform.position + dir * spd * Time.deltaTime;
        // Avoid walking through solid walls (ignore trigger colliders)
        ContactFilter2D solidFilter = ContactFilter2D.noFilter;
        solidFilter.useTriggers = false;
        int hitCount = Physics2D.OverlapCircle(nextPos, 0.35f, solidFilter, _wallCheckBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider2D c = _wallCheckBuffer[i];
            if (c != null && c.gameObject != gameObject && !c.CompareTag("Player"))
            {
                patrolTarget = homePosition;
                waitTimer = 0.6f;
                return;
            }
        }

        transform.position = nextPos;
        if (sr != null && Mathf.Abs(dir.x) > 0.05f)
        {
            sr.flipX = dir.x < 0f;
        }
    }

    public void TriggerCombat(bool isAmbush)
    {
        if (isEngaged || manager == null) return;
        isEngaged = true;
        manager.StartMapCombat(this, isAmbush);
    }

    public void ResetAfterFlee()
    {
        isEngaged = false;
        engageCooldown = 2.5f;
    }
}
